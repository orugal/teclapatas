using System.Drawing;

namespace Teclapatas
{
    /// <summary>Estilos de teclado, con raton y alfombrilla a juego. Agrega uno y aparece en el menu.</summary>
    internal sealed class KeyboardStyle
    {
        public readonly string Name;
        public readonly Color Base, Plate, Cap, Accent, Lit, Shell, Pad;
        public bool Rgb;            // luces de colores siempre encendidas
        public bool Hearts;         // corazones en las teclas de color y en la alfombrilla

        public KeyboardStyle(string es, string en, int body, int plate, int cap, int accent, int lit, int shell, int pad)
        {
            Name = Lang.T(es, en);
            Base = C(body); Plate = C(plate); Cap = C(cap); Accent = C(accent);
            Lit = C(lit); Shell = C(shell); Pad = C(pad);
        }

        private static Color C(int rgb) { return Color.FromArgb(255, Color.FromArgb(rgb)); }
    }

    internal static class Keyboards
    {
        public static readonly KeyboardStyle[] All =
        {
            //                                          cuerpo    placa     tecla     acento    pulsada   raton     alfombrilla
            new KeyboardStyle("Moderno", "Modern",      0x2C2F42, 0x4A4F6B, 0xE2E5F3, 0xFFB778, 0x4ED6BE, 0xF0F2FA, 0x4A6FA5),
            new KeyboardStyle("Clásico", "Classic",     0xB5A888, 0xD9CFB4, 0xF6F0DF, 0xBDB296, 0x8FB573, 0xEFE7D0, 0x5F7F9B),
            new KeyboardStyle("Gamer", "Gamer",         0x0E0F16, 0x1A1C28, 0x2B2E40, 0xE0344A, 0xFFFFFF, 0x555A72, 0x15161F) { Rgb = true },
            new KeyboardStyle("Rosado cute", "Cute pink", 0xF08DB4, 0xFFC4DA, 0xFFF4F9, 0xFF9CC2, 0xB98CF2, 0xFFE3EE, 0xD9C6FA) { Hearts = true }
        };
    }
}
