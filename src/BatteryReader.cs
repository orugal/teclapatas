using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace Teclapatas
{
    /// <summary>Porcentaje de cada aparato, o -1 si no es inalambrico o Windows no sabe su bateria.</summary>
    internal struct BatteryLevels
    {
        public int Mouse, Keyboard, Pad;
        public static readonly BatteryLevels None = new BatteryLevels { Mouse = -1, Keyboard = -1, Pad = -1 };
        public bool Any { get { return Mouse >= 0 || Keyboard >= 0 || Pad >= 0; } }
    }

    /// <summary>
    /// Le pregunta a Windows la bateria de los aparatos Bluetooth conectados y del mando.
    /// Los que usan su propio receptor USB no se la informan a Windows, asi que no aparecen.
    /// </summary>
    internal static class BatteryReader
    {
        private static readonly Guid MouseClass = new Guid("4d36e96f-e325-11ce-bfc1-08002be10318");
        private static readonly Guid KeyboardClass = new Guid("4d36e96b-e325-11ce-bfc1-08002be10318");
        private static readonly Guid BuiltIn = new Guid("00000000-0000-0000-ffff-ffffffffffff");

        private static Key Battery = new Key("104ea319-6ee2-4701-bd47-8ddbf425bbe5", 2);
        private static Key Connected = new Key("83da6326-97a6-4088-9453-a1923f573b29", 15);
        private static Key Container = new Key("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c", 2);
        private static Key FriendlyName = new Key("a45c254e-df1c-4efd-8020-67d146a850e0", 14);
        private static Key Description = new Key("a45c254e-df1c-4efd-8020-67d146a850e0", 2);

        /// <summary>Tarda unos milisegundos: se llama fuera del hilo de la ventana.</summary>
        public static BatteryLevels Read()
        {
            BatteryLevels result = BatteryLevels.None;
            var mice = new HashSet<Guid>();
            var keyboards = new HashSet<Guid>();
            var found = new List<Item>();

            IntPtr list = SetupDiGetClassDevs(IntPtr.Zero, null, IntPtr.Zero, 2 | 4);     // presentes, todas las clases
            if (list == new IntPtr(-1)) return result;
            try
            {
                var device = new DeviceInfo { Size = (uint)Marshal.SizeOf(typeof(DeviceInfo)) };
                for (uint i = 0; SetupDiEnumDeviceInfo(list, i, ref device); i++)
                {
                    Guid container = GetGuid(list, ref device);
                    if (container != Guid.Empty && container != BuiltIn)
                    {
                        if (device.Class == MouseClass) mice.Add(container);
                        if (device.Class == KeyboardClass) keyboards.Add(container);
                    }

                    byte[] level = Get(list, ref device, ref Battery, 1);
                    if (level == null || level[0] > 100) continue;
                    byte[] on = Get(list, ref device, ref Connected, 1);
                    if (on != null && on[0] == 0) continue;
                    found.Add(new Item { Container = container, Level = level[0], Name = GetName(list, ref device) });
                }
            }
            finally { SetupDiDestroyDeviceInfoList(list); }

            foreach (Item d in found)
            {
                bool mouse = mice.Contains(d.Container), keyboard = keyboards.Contains(d.Container);
                if (mouse && keyboard)          // muchos ratones tambien se anuncian como teclado, y al reves
                {
                    keyboard = Has(d.Name, "keyboard", "teclado", "keys", "kbd");
                    mouse = !keyboard;
                }
                if (mouse) result.Mouse = d.Level;
                else if (keyboard) result.Keyboard = d.Level;
                else if (Has(d.Name, "xbox", "controller", "gamepad", "dualsense", "dualshock", "joy-con")) result.Pad = d.Level;
            }
            if (result.Pad < 0) result.Pad = XboxPad();
            return result;
        }

        /// <summary>Los mandos de Xbox solo dicen vacia, baja, media o llena.</summary>
        private static int XboxPad()
        {
            try
            {
                for (uint i = 0; i < 4; i++)
                {
                    PadBattery b;
                    if (XInputGetBatteryInformation(i, 0, out b) != 0) continue;
                    if (b.Type == 2 || b.Type == 3) return b.Level == 0 ? 5 : b.Level == 1 ? 25 : b.Level == 2 ? 60 : 100;
                    if (b.Type == 1) return -1;     // con cable
                }
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            return -1;
        }

        private static bool Has(string name, params string[] words)
        {
            foreach (string w in words) if (name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static byte[] Get(IntPtr list, ref DeviceInfo device, ref Key key, int atLeast)
        {
            uint type, size;
            var data = new byte[512];
            if (!SetupDiGetDeviceProperty(list, ref device, ref key, out type, data, (uint)data.Length, out size, 0)) return null;
            if (size < atLeast) return null;
            Array.Resize(ref data, (int)size);
            return data;
        }

        private static Guid GetGuid(IntPtr list, ref DeviceInfo device)
        {
            byte[] b = Get(list, ref device, ref Container, 16);
            return b != null && b.Length == 16 ? new Guid(b) : Guid.Empty;
        }

        private static string GetName(IntPtr list, ref DeviceInfo device)
        {
            byte[] b = Get(list, ref device, ref FriendlyName, 2) ?? Get(list, ref device, ref Description, 2);
            return b == null ? "" : Encoding.Unicode.GetString(b).TrimEnd('\0');
        }

        private struct Item { public Guid Container; public int Level; public string Name; }

        [StructLayout(LayoutKind.Sequential)]
        private struct Key
        {
            public Guid Group;
            public uint Id;
            public Key(string group, uint id) { Group = new Guid(group); Id = id; }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DeviceInfo { public uint Size; public Guid Class; public uint Instance; public IntPtr Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        private struct PadBattery { public byte Type, Level; }

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, EntryPoint = "SetupDiGetClassDevsW")]
        private static extern IntPtr SetupDiGetClassDevs(IntPtr classGuid, string enumerator, IntPtr parent, uint flags);
        [DllImport("setupapi.dll")]
        private static extern bool SetupDiEnumDeviceInfo(IntPtr list, uint index, ref DeviceInfo device);
        [DllImport("setupapi.dll", EntryPoint = "SetupDiGetDevicePropertyW")]
        private static extern bool SetupDiGetDeviceProperty(IntPtr list, ref DeviceInfo device, ref Key key, out uint type,
            byte[] buffer, uint size, out uint required, uint flags);
        [DllImport("setupapi.dll")]
        private static extern bool SetupDiDestroyDeviceInfoList(IntPtr list);
        [DllImport("xinput1_4.dll")]
        private static extern uint XInputGetBatteryInformation(uint index, byte kind, out PadBattery battery);
    }
}
