namespace CapaNegocio
{
    // Single place for how typed text is stored. Passwords must never go through here.
    public static class CN_Texto
    {
        // Names, addresses and descriptions: kept as typed
        public static string Clean(string value) => (value ?? string.Empty).Trim();

        // Identifiers: user names, documents, codes, categories, roles, transaction numbers
        public static string Code(string value) => Clean(value).ToUpperInvariant();

        public static string Email(string value) => Clean(value).ToLowerInvariant();
    }
}
