using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Teclapatas
{
    /// <summary>
    /// Que tan fuerte suena el microfono, de 0 a 1.
    ///
    /// PRIVACIDAD: no abre el microfono ni recibe audio. Le pide a Windows un solo numero, el del medidor
    /// de volumen (la barrita que sube y baja en la configuracion de sonido). Por eso solo funciona mientras
    /// otro programa, como el juego, Discord o el del directo, este usando el microfono.
    /// </summary>
    internal sealed class VoiceMeter
    {
        private const int Capture = 1, Active = 1, Everything = 23, RefreshMs = 5000;
        private readonly IAudioMeterInformation[] meters = new IAudioMeterInformation[2];
        /// <summary>Identificador del microfono elegido; vacio = el predeterminado de Windows.</summary>
        public string DeviceId = "";

        private int refreshedAt;
        private bool ready;

        public float Read()
        {
            int now = Environment.TickCount;
            if (!ready || unchecked(now - refreshedAt) > RefreshMs) Refresh(now);     // por si cambio el microfono

            float level = 0;
            foreach (IAudioMeterInformation m in meters)
            {
                float peak;
                if (m != null && m.GetPeakValue(out peak) == 0) level = Math.Max(level, peak);
            }
            return level;
        }

        private void Refresh(int now)
        {
            Release();
            ready = true;
            refreshedAt = now;
            object devices = null;
            try
            {
                devices = new MMDeviceEnumerator();
                var list = (IMMDeviceEnumerator)devices;
                IMMDevice device;
                if (DeviceId.Length > 0 && list.GetDevice(DeviceId, out device) == 0 && device != null) meters[0] = Meter(device);
                if (meters[0] != null) return;

                // Sin eleccion, o si el elegido esta desconectado: los dos predeterminados de Windows.
                if (list.GetDefaultAudioEndpoint(Capture, 0, out device) == 0 && device != null) meters[0] = Meter(device);
                if (list.GetDefaultAudioEndpoint(Capture, 2, out device) == 0 && device != null) meters[1] = Meter(device);
            }
            catch (COMException) { }
            catch (InvalidCastException) { }
            finally { if (devices != null) Marshal.ReleaseComObject(devices); }
        }

        private static IAudioMeterInformation Meter(IMMDevice device)
        {
            try
            {
                object meter;
                int state;
                if (device.GetState(out state) != 0 || state != Active) return null;
                Guid id = typeof(IAudioMeterInformation).GUID;
                return device.Activate(ref id, Everything, IntPtr.Zero, out meter) == 0 ? meter as IAudioMeterInformation : null;
            }
            finally { Marshal.ReleaseComObject(device); }
        }

        /// <summary>Microfonos conectados: identificador y nombre.</summary>
        public static List<KeyValuePair<string, string>> Microphones()
        {
            var result = new List<KeyValuePair<string, string>>();
            object devices = null;
            IMMDeviceCollection all = null;
            try
            {
                devices = new MMDeviceEnumerator();
                uint count;
                if (((IMMDeviceEnumerator)devices).EnumAudioEndpoints(Capture, Active, out all) != 0 || all == null) return result;
                if (all.GetCount(out count) != 0) return result;
                for (uint i = 0; i < count; i++)
                {
                    IMMDevice device;
                    if (all.Item(i, out device) != 0 || device == null) continue;
                    try
                    {
                        string id;
                        if (device.GetId(out id) == 0) result.Add(new KeyValuePair<string, string>(id, Name(device)));
                    }
                    finally { Marshal.ReleaseComObject(device); }
                }
            }
            catch (COMException) { }
            catch (InvalidCastException) { }
            finally
            {
                if (all != null) Marshal.ReleaseComObject(all);
                if (devices != null) Marshal.ReleaseComObject(devices);
            }
            return result;
        }

        private static string Name(IMMDevice device)
        {
            IPropertyStore store;
            if (device.OpenPropertyStore(0, out store) != 0 || store == null) return "?";
            var value = new PropVariant();
            try
            {
                var key = new PropertyKey { Group = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), Id = 14 };
                const ushort text = 31;     // VT_LPWSTR
                return store.GetValue(ref key, out value) == 0 && value.Type == text ? Marshal.PtrToStringUni(value.Pointer) : "?";
            }
            finally { PropVariantClear(ref value); Marshal.ReleaseComObject(store); }
        }

        public void Release()
        {
            ready = false;
            for (int i = 0; i < meters.Length; i++)
            {
                if (meters[i] != null) Marshal.ReleaseComObject(meters[i]);
                meters[i] = null;
            }
        }

        // ---------- Windows ----------

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int flow, int state, out IMMDeviceCollection devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid id, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object result);
            [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore store);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
            [PreserveSig] int GetState(out int state);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out uint count);
            [PreserveSig] int Item(uint index, out IMMDevice device);
        }

        [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint count);
            [PreserveSig] int GetAt(uint index, out PropertyKey key);
            [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PropertyKey { public Guid Group; public uint Id; }

        [StructLayout(LayoutKind.Sequential)]
        private struct PropVariant { public ushort Type, A, B, C; public IntPtr Pointer, Extra; }

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PropVariant value);

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float peak);
        }
    }
}
