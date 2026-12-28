using System;
using System.Runtime.InteropServices;

namespace Teclapatas
{
    /// <summary>
    /// Avisa cuando se pulsa una tecla o se usa el raton, aunque otra ventana tenga el foco.
    ///
    /// PRIVACIDAD: usa Raw Input (no un hook que intercepta el teclado). El codigo de la tecla
    /// solo sirve para ignorar la repeticion automatica al dejarla presionada y para saber si
    /// esta a la izquierda o a la derecha. No sale de esta clase, no se guarda y no se envia.
    /// Del raton solo se usa cuanto se movio y si hay un boton presionado, no donde se hizo clic.
    /// </summary>
    internal sealed class InputListener
    {
        private const uint RIDEV_INPUTSINK = 0x100, RIDEV_REMOVE = 0x1, RID_INPUT = 0x10000003;
        private const int StuckKeyMs = 1200;

        // Codigos de escaneo (posicion fisica) de la mitad izquierda del teclado.
        private const string LeftHalf =
            "|1|2|3|4|5|6|15|16|17|18|19|20|29|30|31|32|33|34|41|42|44|45|46|47|48|56|58|59|60|61|62|63|";

        private static readonly uint HeaderSize = (uint)Marshal.SizeOf(typeof(Native.RAWINPUTHEADER));
        private readonly int[] downSince = new int[256];
        private readonly bool[] down = new bool[256];

        /// <summary>true = lado izquierdo del teclado.</summary>
        public event Action<bool> KeyPressed;

        /// <summary>Movimiento en X y en Y desde el aviso anterior.</summary>
        public event Action<float, float> MouseMoved;

        /// <summary>Boton (0 izquierdo, 1 derecho, 2 rueda) y si esta presionado.</summary>
        public event Action<int, bool> MouseButton;

        private readonly IntPtr buffer = Marshal.AllocHGlobal(BufferSize);    // se reutiliza: el raton avisa muchisimo
        private const int BufferSize = 1024;
        private int absoluteX, absoluteY;
        private bool hasAbsolute;

        public bool Start(IntPtr hwnd) { return Register(RIDEV_INPUTSINK, hwnd); }
        public void Stop() { Register(RIDEV_REMOVE, IntPtr.Zero); }

        private static bool Register(uint flags, IntPtr hwnd)
        {
            var keyboard = new Native.RAWINPUTDEVICE { UsagePage = 1, Usage = 6, Flags = flags, Target = hwnd };
            var mouse = new Native.RAWINPUTDEVICE { UsagePage = 1, Usage = 2, Flags = flags, Target = hwnd };
            return Native.RegisterRawInputDevices(new[] { keyboard, mouse }, 2,
                (uint)Marshal.SizeOf(typeof(Native.RAWINPUTDEVICE)));
        }

        public void HandleInput(IntPtr lParam)
        {
            uint size = BufferSize;
            uint read = Native.GetRawInputData(lParam, RID_INPUT, buffer, ref size, HeaderSize);
            if (read == 0 || read == uint.MaxValue) return;

            var body = new IntPtr(buffer.ToInt64() + HeaderSize);
            int type = Marshal.ReadInt32(buffer);
            if (type == 1) OnKey((Native.RAWKEYBOARD)Marshal.PtrToStructure(body, typeof(Native.RAWKEYBOARD)));
            else if (type == 0) OnMouse(body);
        }

        private void OnMouse(IntPtr body)       // estructura RAWMOUSE de Windows
        {
            int flags = Marshal.ReadInt16(body, 0), buttons = Marshal.ReadInt16(body, 4);
            int x = Marshal.ReadInt32(body, 12), y = Marshal.ReadInt32(body, 16);

            if ((flags & 1) != 0)               // posicion absoluta: escritorio remoto, maquinas virtuales, tabletas
            {
                int dx = x - absoluteX, dy = y - absoluteY;
                absoluteX = x; absoluteY = y;
                if (!hasAbsolute) { hasAbsolute = true; dx = dy = 0; }
                x = dx / 40; y = dy / 40;
            }
            if ((x != 0 || y != 0) && MouseMoved != null) MouseMoved(x, y);

            if (buttons == 0 || MouseButton == null) return;
            if ((buttons & 0x01) != 0) MouseButton(0, true);
            if ((buttons & 0x02) != 0) MouseButton(0, false);
            if ((buttons & 0x04) != 0) MouseButton(1, true);
            if ((buttons & 0x08) != 0) MouseButton(1, false);
            if ((buttons & 0x410) != 0) { MouseButton(2, true); MouseButton(2, false); }
        }

        private void OnKey(Native.RAWKEYBOARD key)
        {
            int vk = key.VKey;
            if (vk == 0 || vk >= 255) return;
            if ((key.Flags & 1) != 0) { down[vk] = false; return; }

            int now = Environment.TickCount;
            bool repeat = down[vk] && unchecked(now - downSince[vk]) < StuckKeyMs;
            down[vk] = true;
            downSince[vk] = now;
            if (repeat) return;

            bool extended = (key.Flags & 2) != 0;
            bool left = !extended && LeftHalf.Contains("|" + key.MakeCode + "|");
            if (key.MakeCode == 57) left = (now & 1) == 0;      // barra espaciadora: cualquiera
            if (KeyPressed != null) KeyPressed(left);
        }
    }
}
