using System;
using System.Drawing;
using System.IO;

using CapaNegocio;

namespace CapaPresentacion
{
    // Business branding (logo and name) and the colors derived from it
    internal static class Theme
    {
        private static readonly Color FallbackAccent = Color.FromArgb(30, 90, 168);

        public static readonly Color Surface = Color.White;
        public static readonly Color Background = Color.FromArgb(244, 246, 249);
        public static readonly Color Text = Color.FromArgb(33, 37, 41);
        public static readonly Color MutedText = Color.FromArgb(90, 98, 108);

        public static Color Accent { get; private set; } = FallbackAccent;

        // Light tint of the accent, readable with dark text
        public static Color AccentSoft => Blend(Accent, Color.White, 0.82);

        // Null when the business has no usable logo
        public static Image Logo { get; private set; }

        public static string BusinessName { get; private set; } = "Sistema de Ventas";

        public static void Load()
        {
            Image logo = null;
            string name = null;

            try
            {
                CN_Negocio business = new CN_Negocio();
                name = business.ObtenerDatos().Nombre;

                bool found;
                byte[] bytes = business.ObtenerLogo(out found);
                if (found && bytes != null && bytes.Length > 0)
                {
                    using (MemoryStream stream = new MemoryStream(bytes))
                    using (Image source = Image.FromStream(stream))
                    {
                        logo = new Bitmap(source);
                    }
                }
            }
            catch (Exception)
            {
                // Branding is cosmetic: an unreachable database or a corrupt image keeps the defaults
                logo = null;
            }

            // The previous image is not disposed because open windows may still be showing it
            Logo = logo;
            BusinessName = string.IsNullOrWhiteSpace(name) ? "Sistema de Ventas" : name.Trim();
            Accent = logo == null ? FallbackAccent : AccentFrom(logo);
        }

        // Most frequent saturated hue of the logo, darkened until white text is readable on it
        private static Color AccentFrom(Image logo)
        {
            const int Buckets = 12;
            int[] count = new int[Buckets];
            long[] red = new long[Buckets], green = new long[Buckets], blue = new long[Buckets];
            int sampled = 0;

            using (Bitmap small = new Bitmap(logo, 48, 48))
            {
                for (int x = 0; x < small.Width; x++)
                {
                    for (int y = 0; y < small.Height; y++)
                    {
                        Color c = small.GetPixel(x, y);
                        float light = c.GetBrightness();
                        if (c.A < 200 || c.GetSaturation() < 0.35f || light < 0.15f || light > 0.85f)
                            continue;

                        int i = (int)(c.GetHue() / (360 / Buckets)) % Buckets;
                        count[i]++;
                        red[i] += c.R;
                        green[i] += c.G;
                        blue[i] += c.B;
                        sampled++;
                    }
                }
            }

            // Black, white or gray logos have no color to take
            if (sampled < 20)
                return FallbackAccent;

            int best = 0;
            for (int i = 1; i < Buckets; i++)
            {
                if (count[i] > count[best])
                    best = i;
            }

            Color accent = Color.FromArgb((int)(red[best] / count[best]),
                                          (int)(green[best] / count[best]),
                                          (int)(blue[best] / count[best]));

            // 4.6:1 against white also keeps black text above 4.5:1
            while (1.05 / (Luminance(accent) + 0.05) < 4.6)
                accent = Blend(accent, Color.Black, 0.05);

            return accent;
        }

        private static Color Blend(Color from, Color to, double amount)
        {
            return Color.FromArgb((int)(from.R + (to.R - from.R) * amount),
                                  (int)(from.G + (to.G - from.G) * amount),
                                  (int)(from.B + (to.B - from.B) * amount));
        }

        // WCAG relative luminance
        private static double Luminance(Color c)
        {
            return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
        }

        private static double Channel(byte value)
        {
            double v = value / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
    }
}
