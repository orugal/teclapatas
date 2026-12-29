using System.Drawing;

namespace Teclapatas
{
    /// <summary>Colores del mando. Agrega una linea y aparece en el menu.</summary>
    internal sealed class PadStyle
    {
        public readonly string Name;
        public readonly bool Auto;          // toma los colores del teclado elegido
        public readonly Color Shell, Accent;

        public PadStyle(string es, string en) { Name = Lang.T(es, en); Auto = true; }

        public PadStyle(string es, string en, int shell, int accent)
        {
            Name = Lang.T(es, en);
            Shell = Color.FromArgb(255, Color.FromArgb(shell));
            Accent = Color.FromArgb(255, Color.FromArgb(accent));
        }
    }

    internal static class Pads
    {
        public static readonly PadStyle[] All =
        {
            new PadStyle("Igual que el teclado", "Match keyboard"),
            //                                                     cuerpo    detalles
            new PadStyle("Blanco y verde", "White & green",        0xF6F8F7, 0x2FB457),
            new PadStyle("Negro y verde", "Black & green",         0x343844, 0x5BE07A),
            new PadStyle("Negro y rojo", "Black & red",            0x343844, 0xF0444E),
            new PadStyle("Blanco y azul", "White & blue",          0xF4F6FB, 0x3D82F0),
            new PadStyle("Azul y amarillo", "Blue & yellow",       0x3C6FD6, 0xFFD049),
            new PadStyle("Morado y turquesa", "Purple & teal",     0x7E5BD0, 0x55E0D0),
            new PadStyle("Rosado y lila", "Pink & lilac",          0xFFC2D9, 0xA67BEA)
        };
    }
}
