using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

internal static class AppVolume
{
    // Only the default multimedia render device. Never activate an endpoint volume interface.
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class DeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevices
    {
        void EnumAudioEndpoints();
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint context, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object manager);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IManager
    {
        void GetAudioSessionControl();
        void GetSimpleAudioVolume();
        [PreserveSig] int GetSessionEnumerator(out ISessions sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISessions
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IControl2
    {
        [PreserveSig] int GetState(out int state);
        void GetDisplayName();
        void SetDisplayName();
        void GetIconPath();
        void SetIconPath();
        void GetGroupingParam();
        void SetGroupingParam();
        void RegisterAudioSessionNotification();
        void UnregisterAudioSessionNotification();
        void GetSessionIdentifier();
        void GetSessionInstanceIdentifier();
        [PreserveSig] int GetProcessId(out uint pid);
        [PreserveSig] int IsSystemSoundsSession();
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISimpleVolume
    {
        [PreserveSig] int SetMasterVolume(float value, ref Guid context);
        [PreserveSig] int GetMasterVolume(out float value);
    }

    [DllImport("kernel32.dll")]
    private static extern SafeProcessHandle OpenProcess(uint rights, bool inherit, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetApplicationUserModelId(SafeProcessHandle process, ref uint length, StringBuilder id);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(SafeProcessHandle process, uint flags, StringBuilder path, ref uint length);

    private static bool Matches(uint pid, string sourceId)
    {
        using (SafeProcessHandle process = OpenProcess(0x1000, false, pid)) // PROCESS_QUERY_LIMITED_INFORMATION
        {
            if (process == null || process.IsInvalid) return false;
            var text = new StringBuilder(256);
            uint length = (uint)text.Capacity;
            int status = GetApplicationUserModelId(process, ref length, text);
            if (status == 0) return String.Equals(text.ToString(), sourceId, StringComparison.OrdinalIgnoreCase);
            // Unpackaged desktop players sometimes publish the exact executable name/path.
            if ((status != 15703 && status != 15700) || !sourceId.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return false;
            text = new StringBuilder(32768);
            length = (uint)text.Capacity;
            if (!QueryFullProcessImageName(process, 0, text, ref length)) return false;
            string path = text.ToString();
            return String.Equals(path, sourceId, StringComparison.OrdinalIgnoreCase) ||
                   String.Equals(Path.GetFileName(path), sourceId, StringComparison.OrdinalIgnoreCase);
        }
    }

    private static bool Candidate(object session, string sourceId, out uint pid)
    {
        pid = 0;
        var control = (IControl2)session;
        int state;
        // S_FALSE means not system sounds. Only S_OK from GetProcessId means single-process.
        return control.IsSystemSoundsSession() == 1 && control.GetState(out state) == 0 && state == 1 &&
               control.GetProcessId(out pid) == 0 && pid != 0 && Matches(pid, sourceId);
    }

    private static void Release(object value)
    {
        if (value != null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value);
    }

    public static int Change(string sourceId, int delta)
    {
        if (String.IsNullOrWhiteSpace(sourceId) || (delta != 0 && delta != 5 && delta != -5)) return -1;
        try
        {
            IDevices devices = null;
            IDevice device = null;
            ISessions sessions = null;
            object manager = null, selected = null;
            try
            {
                devices = (IDevices)new DeviceEnumerator();
                if (devices.GetDefaultAudioEndpoint(0, 1, out device) != 0) return -1;
                Guid iid = typeof(IManager).GUID;
                if (device.Activate(ref iid, 1, IntPtr.Zero, out manager) != 0 ||
                    ((IManager)manager).GetSessionEnumerator(out sessions) != 0) return -1;
                int count;
                if (sessions.GetCount(out count) != 0) return -1;
                uint selectedPid = 0;
                for (int i = 0; i < count; i++)
                {
                    object session = null;
                    try
                    {
                        if (sessions.GetSession(i, out session) != 0) return -1;
                        uint pid;
                        if (!Candidate(session, sourceId, out pid)) continue;
                        if (selected != null) return -1;
                        selected = session;
                        selectedPid = pid;
                        session = null; // Transfer the single acquired RCW reference to selected.
                    }
                    finally { Release(session); }
                }
                uint currentPid;
                if (selected == null || !Candidate(selected, sourceId, out currentPid) || currentPid != selectedPid) return -1;
                var volume = (ISimpleVolume)selected;
                float level;
                if (volume.GetMasterVolume(out level) != 0 || !(level >= 0 && level <= 1)) return -1;
                if (delta != 0)
                {
                    Guid context = Guid.Empty;
                    float target = Math.Max(0f, Math.Min(1f, level + delta / 100f));
                    if (volume.SetMasterVolume(target, ref context) != 0 || volume.GetMasterVolume(out level) != 0 ||
                        !(level >= 0 && level <= 1)) return -1;
                }
                return (int)Math.Round(level * 100.0, MidpointRounding.AwayFromZero);
            }
            finally
            {
                Release(selected);
                Release(sessions);
                Release(manager);
                Release(device);
                Release(devices);
            }
        }
        catch (Exception) { return -1; }
    }
}
