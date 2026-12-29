using System;
using System.Runtime.InteropServices;

namespace Teclapatas
{
    /// <summary>Lo que hace una mano sobre el mando.</summary>
    internal struct PadHand
    {
        public float X, Y;          // palanca, de -1 a 1 (Y hacia abajo)
        public float Trigger;       // gatillo, de 0 a 1
        public int Buttons;         // botones presionados con esa mano, un bit por boton
    }

    internal struct PadState
    {
        public PadHand Left, Right;
        public int Face;            // boton de accion: 1 abajo, 2 derecha, 3 izquierda, 4 arriba, 0 ninguno
    }

    /// <summary>
    /// Lee el primer mando conectado. Prueba XInput (Xbox y compatibles) y, si no hay, la API clasica
    /// de Windows (PlayStation y otros). Solo mira palancas y botones; no los guarda ni los envia.
    /// </summary>
    internal sealed class GamepadReader
    {
        private enum Source { None, XInput, Classic }
        private Source source;
        private uint index;
        private bool xinputMissing, oldXInput;
        private readonly int[] caps = new int[182];         // JOYCAPSW: 728 bytes

        public bool Connected { get { return source != Source.None; } }

        /// <summary>Busca un mando. Es mas lento que leerlo, por eso se llama cada pocos segundos.</summary>
        public bool Find()
        {
            XInputState x;
            for (index = 0; index < 4; index++)
                if (ReadXInput(index, out x)) { source = Source.XInput; return true; }

            uint count = Math.Min(16, joyGetNumDevs());
            for (index = 0; index < count; index++)
            {
                JoyInfo j;
                if (!ReadClassic(index, out j)) continue;
                // Al menos 8 botones y 4 ejes: descarta pedales, volantes simples y otros aparatos.
                if (joyGetDevCaps(new IntPtr(index), caps, 728) == 0 && caps[23] >= 8 && caps[26] >= 4)
                {
                    source = Source.Classic;
                    return true;
                }
            }
            source = Source.None;
            return false;
        }

        /// <summary>Falso si el mando se desconecto.</summary>
        public bool Read(out PadState state)
        {
            state = new PadState();
            if (source == Source.XInput)
            {
                XInputState x;
                if (ReadXInput(index, out x)) { FromXInput(x, ref state); return true; }
            }
            else if (source == Source.Classic)
            {
                JoyInfo j;
                if (ReadClassic(index, out j)) { FromClassic(j, ref state); return true; }
            }
            source = Source.None;
            return false;
        }

        private static void FromXInput(XInputState x, ref PadState s)
        {
            int b = x.Buttons;
            s.Left.X = Stick(x.LX / 32767f); s.Left.Y = Stick(-x.LY / 32767f);
            s.Right.X = Stick(x.RX / 32767f); s.Right.Y = Stick(-x.RY / 32767f);
            s.Left.Trigger = x.LT / 255f;
            s.Right.Trigger = x.RT / 255f;
            s.Left.Buttons = b & 0x016F;                    // cruceta, Back, L3, LB
            s.Right.Buttons = b & 0xF290;                   // Start, R3, RB, A B X Y
            s.Face = (b & 0x1000) != 0 ? 1 : (b & 0x2000) != 0 ? 2 : (b & 0x4000) != 0 ? 3 : (b & 0x8000) != 0 ? 4 : 0;
        }

        private static void FromClassic(JoyInfo j, ref PadState s)
        {
            int b = (int)j.Buttons;
            s.Left.X = Axis(j.X); s.Left.Y = Axis(j.Y);
            s.Right.X = Axis(j.Z); s.Right.Y = Axis(j.R);
            s.Left.Trigger = (b & 0x40) != 0 ? 1 : 0;
            s.Right.Trigger = (b & 0x80) != 0 ? 1 : 0;
            s.Left.Buttons = b & 0x0550;                    // L1, L2, Share, L3
            if (j.Pov < 36000) s.Left.Buttons |= 0x10000 << (int)(j.Pov / 4500);
            s.Right.Buttons = b & 0x0AAF & ~0x0500;         // accion, R1, R2, Options, R3
            s.Face = (b & 2) != 0 ? 1 : (b & 4) != 0 ? 2 : (b & 1) != 0 ? 3 : (b & 8) != 0 ? 4 : 0;
        }

        private static float Axis(uint v) { return Stick((v - 32767.5f) / 32767.5f); }

        private static float Stick(float v)
        {
            const float dead = 0.2f;                        // las palancas gastadas no quedan justo en el centro
            float a = Math.Min(1, Math.Abs(v));
            return a < dead ? 0 : Math.Sign(v) * (a - dead) / (1 - dead);
        }

        // ---------- Windows ----------

        private bool ReadXInput(uint i, out XInputState s)
        {
            s = new XInputState();
            if (xinputMissing) return false;
            try { return (oldXInput ? XInputGetStateOld(i, out s) : XInputGetState(i, out s)) == 0; }
            catch (DllNotFoundException)
            {
                if (oldXInput) xinputMissing = true;
                else { oldXInput = true; return ReadXInput(i, out s); }
            }
            catch (EntryPointNotFoundException) { xinputMissing = true; }
            return false;
        }

        private static bool ReadClassic(uint i, out JoyInfo j)
        {
            j = new JoyInfo { Size = (uint)Marshal.SizeOf(typeof(JoyInfo)), Flags = 0xFF };
            return joyGetPosEx(i, ref j) == 0;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XInputState
        {
            public uint Packet;
            public ushort Buttons;
            public byte LT, RT;
            public short LX, LY, RX, RY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct JoyInfo
        {
            public uint Size, Flags, X, Y, Z, R, U, V, Buttons, ButtonNumber, Pov, Reserved1, Reserved2;
        }

        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState(uint index, out XInputState state);
        [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")]
        private static extern uint XInputGetStateOld(uint index, out XInputState state);
        [DllImport("winmm.dll")] private static extern uint joyGetNumDevs();
        [DllImport("winmm.dll")] private static extern uint joyGetPosEx(uint id, ref JoyInfo info);
        [DllImport("winmm.dll", EntryPoint = "joyGetDevCapsW")]
        private static extern uint joyGetDevCaps(IntPtr id, [Out] int[] caps, uint size);
    }
}
