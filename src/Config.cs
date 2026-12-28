namespace Teclapatas
{
    /// <summary>Lo unico que necesitas tocar para poner tus datos.</summary>
    internal static class Config
    {
        public const string AppName = "Teclapatas";
        public const string Version = "1.0.0";
        public const string RepoUrl = "https://github.com/orugal/teclapatas";

        /// <summary>
        /// Nombre y enlace de cada forma de donar. Las que tengan el enlace vacio no se muestran.
        /// Si todas estan vacias, la app no menciona donaciones.
        /// </summary>
        public static readonly string[][] DonationLinks =
        {
            new[] { "Ko-fi", "" },            // ej. https://ko-fi.com/tu_usuario
            new[] { "PayPal", "https://paypal.me/orugal" },
            new[] { "GitHub Sponsors", "" }   // ej. https://github.com/sponsors/tu_usuario
        };
    }
}
