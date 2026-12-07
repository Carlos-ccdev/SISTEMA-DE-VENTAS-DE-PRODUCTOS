using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TheArtOfDev.HtmlRenderer.PdfSharp;

namespace CapaPresentacion.Utilidades
{
    public static class PdfExporter
    {
        private const int Margin = 25;
        private const double LogoBox = 60;

        // Opening tag of every paragraph and of the first cell of every table row
        private static readonly Regex Blocks = new Regex(@"<tr\b[^>]*>\s*<(t[dh])\b|<(p)\b", RegexOptions.IgnoreCase);

        private class Block
        {
            public bool IsHeader;
            public XRect Bounds;
        }

        // Renders the HTML on A4 pages and draws the logo (if any) on the top left of the first one
        public static void Save(string path, string html, byte[] logo)
        {
            using (PdfDocument document = new PdfDocument())
            {
                AddPages(document, html);

                if (logo != null && logo.Length > 0)
                    DrawLogo(document.Pages[0], logo);

                document.Save(path);
            }
        }

        // HtmlRenderer cuts the page wherever it ends, even through a line of text,
        // so the pages are painted here, breaking only between table rows or paragraphs
        private static void AddPages(PdfDocument document, string html)
        {
            int count = 0;
            html = Blocks.Replace(html, match => match.Value + " id=\"block" + count++ + "\"");

            XSize paper = PageSizeConverter.ToSize(PageSize.A4);
            double width = paper.Width - 2 * Margin;
            double height = paper.Height - 2 * Margin;

            using (HtmlContainer container = new HtmlContainer())
            {
                container.Location = new XPoint(Margin, Margin);
                container.MaxSize = new XSize(width, 0);
                container.MarginLeft = Margin - 1;
                container.SetHtml(html);

                using (XGraphics measure = XGraphics.CreateMeasureContext(paper, XGraphicsUnit.Point, XPageDirection.Downwards))
                    container.PerformLayout(measure);

                List<Block> blocks = new List<Block>();
                int index = 0;
                foreach (Match match in Blocks.Matches(html))
                {
                    // The ids are already in the HTML, in the same order they were added
                    XRect? bounds = container.GetElementRectangle("block" + index++);
                    if (bounds.HasValue)
                        blocks.Add(new Block { IsHeader = match.Groups[1].Value.ToLower() == "th", Bounds = bounds.Value });
                }

                // The first header row belongs to the detail table and the second one to the totals
                List<Block> headers = blocks.FindAll(b => b.IsHeader);
                double bottom = Margin + container.ActualSize.Height;
                double start = Margin;

                while (start < bottom - 1)
                {
                    // Repeats the column titles while the detail table continues on the new page
                    double titles = 0;
                    if (headers.Count > 1 && start > headers[0].Bounds.Bottom && start < headers[1].Bounds.Top - 1)
                        titles = headers[0].Bounds.Height;

                    double end = start + height - titles;
                    if (end < bottom)
                    {
                        double cut = start;
                        for (int i = 1; i < blocks.Count; i++)
                        {
                            // A header row is never left alone at the bottom of a page
                            // A cut before a new table stays above it, so its top border is not painted here
                            double top = blocks[i].Bounds.Top - (blocks[i].IsHeader ? 1 : 0);
                            if (!blocks[i - 1].IsHeader && top > cut && top <= end)
                                cut = top;
                        }
                        if (cut > start)
                            end = cut;
                    }

                    PdfPage page = document.AddPage();
                    page.Size = PageSize.A4;
                    using (XGraphics graphics = XGraphics.FromPdfPage(page))
                    {
                        if (titles > 0)
                            Paint(container, graphics, headers[0].Bounds.Top, titles, Margin, width);
                        Paint(container, graphics, start, Math.Min(end, bottom) - start, Margin + titles, width);
                    }

                    start = end;
                }
            }
        }

        // Paints the horizontal slice of the document that starts at "from" at the height "to" of the page
        private static void Paint(HtmlContainer container, XGraphics graphics, double from, double height, double to, double width)
        {
            XGraphicsState state = graphics.Save();
            // Half a point above and below keeps the table borders
            XRect area = new XRect(Margin - 1, to - 0.5, width + 2, height + 1);
            graphics.IntersectClip(area);
            // HtmlRenderer skips what falls outside this area, so hidden rows are not written into the page
            container.MarginTop = (int)Math.Floor(area.Top);
            container.PageSize = new XSize(area.Width, Math.Ceiling(area.Bottom) - Math.Floor(area.Top));
            container.ScrollOffset = new XPoint(0, to - from);
            container.PerformPaint(graphics);
            graphics.Restore(state);
        }

        private static void DrawLogo(PdfPage page, byte[] logo)
        {
            using (MemoryStream stream = new MemoryStream(logo))
            using (XImage image = XImage.FromStream(stream))
            using (XGraphics graphics = XGraphics.FromPdfPage(page))
            {
                double scale = Math.Min(LogoBox / image.PixelWidth, LogoBox / image.PixelHeight);
                double width = image.PixelWidth * scale;
                double height = image.PixelHeight * scale;
                graphics.DrawImage(image, Margin, Margin + 51 - height, width, height);
            }
        }
    }
}
