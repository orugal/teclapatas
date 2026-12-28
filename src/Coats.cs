using System.Drawing;

namespace Teclapatas
{
    /// <summary>Colores del pelaje. Agrega una linea y aparece sola en el menu.</summary>
    internal sealed class Coat
    {
        public readonly string Name;
        public bool Girl;           // pestañas y adorno: flor la gatica, lazo la perrita
        public readonly Color Fur, Dark, Light, Line, Collar;

        public Coat(string es, string en, int fur, int dark, int light, int line, int collar)
        {
            Name = Lang.T(es, en);
            Fur = C(fur); Dark = C(dark); Light = C(light); Line = C(line); Collar = C(collar);
        }

        private static Color C(int rgb) { return Color.FromArgb(255, Color.FromArgb(rgb)); }
    }

    internal static class Coats
    {
        //                                             pelo      manchas   claro     contorno  collar
        public static readonly Coat[] Cats =
        {
            new Coat("Naranja", "Ginger",              0xF6A04D, 0xD9762B, 0xFFF0DC, 0x5A2E1C, 0x2FA7A0),
            new Coat("Gris", "Grey",                   0x9AA5B4, 0x6E7A8C, 0xF1F4F8, 0x2E3542, 0xF25F5C),
            new Coat("Negro", "Black",                 0x4A4658, 0x353142, 0xE9E4F2, 0x1B1826, 0xF9C846),
            new Coat("Siamés", "Siamese",              0xF3E3CB, 0x7B5A4A, 0xFFF9F0, 0x4A342B, 0x5B8DEF),
            new Coat("Rosadita", "Pink (girl)",        0xFFB7CF, 0xF48BB0, 0xFFF3F7, 0x7A2F4F, 0xA67BEA) { Girl = true }
        };

        public static readonly Coat[] Dogs =
        {
            new Coat("Canela", "Tan",                  0xDDA063, 0x9C5F34, 0xFFF1DD, 0x4C2C1A, 0xE8505B),
            new Coat("Blanco y negro", "Black & white",0xF7F4EF, 0x3D3A46, 0xFFFFFF, 0x26242E, 0x3FA7D6),
            new Coat("Chocolate", "Chocolate",         0x8A5A3F, 0x5E3926, 0xEBCFAF, 0x321C12, 0x7BC86C),
            new Coat("Dorado", "Golden",               0xF4CB7C, 0xD79F45, 0xFFF6E0, 0x5C3F17, 0x7A5CD6),
            new Coat("Rosadita", "Pink (girl)",        0xFFC9DA, 0xF294B7, 0xFFF6FA, 0x7A2F4F, 0x6CC5E8) { Girl = true }
        };
    }
}
