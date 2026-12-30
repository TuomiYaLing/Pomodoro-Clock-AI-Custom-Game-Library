using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

// Output only: default multimedia render endpoint, shared loopback. The worker
// publishes envelope values only. No microphone, file, network or audio replay.
internal sealed class PulseMeter : IDisposable {
    public volatile float Level, Bass, High;
    public volatile int BeatSerial;
    public volatile string Error = "";
    volatile bool stopping;

    public PulseMeter() {
        var worker = new Thread(Run) { IsBackground = true, Name = "Shijian output meter" };
        worker.SetApartmentState(ApartmentState.MTA);
        worker.Start();
    }

    // COM objects belong exclusively to the worker. Never wait for an audio driver on the UI thread.
    public void Dispose() { stopping = true; }
    void Reset() { Level = Bass = High = 0; }
    void Run() {
        while (!stopping) {
            try { Listen(); }
            catch (Exception ex) {
                Reset();
                Error = "无法分析默认播放设备，正在重试 (0x" + ex.HResult.ToString("X8") + ")";
                for (int i = 0; i < 40 && !stopping; ++i) Thread.Sleep(50);
            }
            Reset();
        }
    }

    static void Release(object value) {
        if (value != null && Marshal.IsComObject(value)) Marshal.ReleaseComObject(value);
    }
    static string EndpointId(IDevices devices) {
        IDevice current = null;
        try { devices.GetDefaultAudioEndpoint(0, 1, out current); string id; current.GetId(out id); return id; }
        finally { Release(current); }
    }
    void Listen() {
        IDevices devices = null;
        IDevice output = null;
        IAudioClient client = null;
        ICapture capture = null;
        IntPtr format = IntPtr.Zero;
        bool started = false;
        try {
            devices = (IDevices)new DeviceEnumerator();
            devices.GetDefaultAudioEndpoint(0, 1, out output); // eRender, eMultimedia
            string endpoint; output.GetId(out endpoint);
            Guid iid = typeof(IAudioClient).GUID;
            output.Activate(ref iid, 1, IntPtr.Zero, out client);
            client.GetMixFormat(out format);
            var bands = new Bands(format);
            Guid session = Guid.Empty;
            client.Initialize(0, 0x20000, 1000000, 0, format, ref session);
            iid = typeof(ICapture).GUID;
            client.GetService(ref iid, out capture);
            if (stopping) return;
            client.Start(); started = true; Error = "";
            var time = Stopwatch.StartNew();
            long last = 0, nextCheck = 2000;
            bool silent = true;
            while (!stopping) {
                long now = time.ElapsedMilliseconds;
                if (now >= nextCheck) {
                    if (!string.Equals(endpoint, EndpointId(devices), StringComparison.OrdinalIgnoreCase)) return;
                    nextCheck = now + 2000;
                }
                uint count; capture.GetNextPacketSize(out count);
                if (count == 0) {
                    // An idle render endpoint may stop sending packets entirely.
                    if (!silent && now - last > 110) { bands.Clear(); Reset(); silent = true; }
                    Thread.Sleep(10); continue;
                }
                uint frames, flags; IntPtr data;
                capture.GetBuffer(out data, out frames, out flags, IntPtr.Zero, IntPtr.Zero);
                if (frames == 0) { Thread.Sleep(5); continue; }
                try {
                    if ((flags & 1) != 0) bands.Clear(); // timestamp discontinuity
                    if (frames > bands.Rate) throw new InvalidOperationException("音频数据块过大");
                    bands.Accept(data, (int)frames, (flags & 2) != 0);
                } finally { capture.ReleaseBuffer(frames); }
                last = now; silent = false;
                Level = bands.Level; Bass = bands.Bass; High = bands.High;
                if (bands.Beat) BeatSerial++;
            }
        } finally {
            if (started) try { client.Stop(); } catch (COMException) { }
            if (format != IntPtr.Zero) Marshal.FreeCoTaskMem(format);
            Release(capture); Release(client); Release(output); Release(devices);
        }
    }

    // Two cascaded low-pass stages and high-pass stages per channel. Sum energy
    // rather than waveforms so out-of-phase stereo does not disappear. Work in
    // ~10 ms slices independent of both device packet size and desktop frame rate.
    internal sealed class Bands {
        public readonly int Rate;
        readonly int channels, stride, bytes, window;
        readonly bool floating;
        readonly double lp, hp;
        readonly double[] low1, low2, mid1, mid2;
        byte[] scratch = new byte[0];
        int pending, cooldown;
        double sum, lowSum, highSum, baseline, previous, peak;
        public float Level, Bass, High;
        public bool Beat;
        [StructLayout(LayoutKind.Explicit)] struct FloatBits {
            [FieldOffset(0)] public int Bits;
            [FieldOffset(0)] public float Value;
        }
        public Bands(IntPtr fmt) {
            int tag = (ushort)Marshal.ReadInt16(fmt), bits = (ushort)Marshal.ReadInt16(fmt,14);
            channels = (ushort)Marshal.ReadInt16(fmt,2); Rate = Marshal.ReadInt32(fmt,4);
            stride = (ushort)Marshal.ReadInt16(fmt,12);
            if (tag == 65534 && (ushort)Marshal.ReadInt16(fmt,16) >= 22) {
                var sub = (Guid)Marshal.PtrToStructure(IntPtr.Add(fmt,24),typeof(Guid));
                if (sub == new Guid("00000003-0000-0010-8000-00aa00389b71")) tag = 3;
                else if (sub == new Guid("00000001-0000-0010-8000-00aa00389b71")) tag = 1;
            }
            floating = tag == 3 && bits == 32;
            bool pcm = tag == 1 && (bits == 8 || bits == 16 || bits == 24 || bits == 32);
            bytes = bits / 8;
            if ((!pcm && !floating) || channels < 1 || channels > 32 || stride != channels*bytes || Rate < 8000 || Rate > 384000)
                throw new NotSupportedException("不支持此播放格式");
            window = Rate/100;
            lp = 1-Math.Exp(-2*Math.PI*190/Rate); hp = 1-Math.Exp(-2*Math.PI*2300/Rate);
            low1 = new double[channels]; low2 = new double[channels];
            mid1 = new double[channels]; mid2 = new double[channels];
        }
        public void Clear() {
            for (int i=0;i<channels;i++) low1[i]=low2[i]=mid1[i]=mid2[i]=0;
            Level=Bass=High=0; sum=lowSum=highSum=baseline=previous=peak=0;
            pending=cooldown=0; Beat=false;
        }
        double Sample(int i) {
            if (bytes==1) return (scratch[i]-128)/128.0;
            int n=scratch[i]|(scratch[i+1]<<8);
            if (bytes==2) return unchecked((short)n)/32768.0;
            n|=scratch[i+2]<<16;
            if (bytes==3) return (n<<8)/2147483648.0;
            n|=scratch[i+3]<<24;
            if (!floating) return n/2147483648.0;
            float f=new FloatBits{Bits=n}.Value;
            return float.IsNaN(f)||float.IsInfinity(f)?0:Math.Max(-1f,Math.Min(1f,f));
        }
        public void Accept(IntPtr ptr,int frames,bool silent) {
            Beat=false;
            int size=checked(frames*stride);
            if (!silent) {
                if (scratch.Length<size) scratch=new byte[size];
                Marshal.Copy(ptr,scratch,0,size);
            }
            for (int f=0,i=0;f<frames;f++) {
                for (int c=0;c<channels;c++,i+=bytes) {
                    double x=silent?0:Sample(i);
                    low1[c]+=lp*(x-low1[c]); low2[c]+=lp*(low1[c]-low2[c]);
                    mid1[c]+=hp*(x-mid1[c]); double y=x-mid1[c];
                    mid2[c]+=hp*(y-mid2[c]); double z=y-mid2[c];
                    sum+=x*x; lowSum+=low2[c]*low2[c]; highSum+=z*z;
                }
                if (++pending==window) Emit();
            }
            if (!silent) Array.Clear(scratch,0,size);
        }
        static float Smooth(float old,double x) {
            x=Math.Max(0,Math.Min(1,x));
            double v=old+(x-old)*(x>old?0.64:0.12);
            return v<0.001?0:(float)v;
        }
        void Emit() {
            double n=pending*channels, rms=Math.Sqrt(sum/n), low=Math.Sqrt(lowSum/n), high=Math.Sqrt(highSum/n);
            double onset=low+0.42*rms+0.15*high;
            if (cooldown>0) cooldown--;
            if (cooldown==0 && onset>0.002 && onset>baseline*1.32+0.0006 && onset>previous*1.06+0.0002) {
                Beat=true; cooldown=16;
            }
            baseline+=(onset-baseline)*0.042; previous=onset;
            peak=Math.Max(rms,peak*0.994);
            double gain=1/Math.Max(0.045,peak*1.12);
            Level=Smooth(Level,(rms-0.0004)*gain);
            Bass=Smooth(Bass,(low-0.0003)*gain*1.2);
            High=Smooth(High,(high-0.0002)*gain*1.9);
            pending=0; sum=lowSum=highSum=0;
        }
    }

    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DeviceEnumerator { }
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices {
        void EnumAudioEndpoints();
        void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice {
        void Activate(ref Guid iid,uint context,IntPtr args,[MarshalAs(UnmanagedType.Interface)]out IAudioClient client);
        void OpenPropertyStore();
        void GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
    }
    [ComImport,Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioClient {
        void Initialize(int mode,uint flags,long duration,long period,IntPtr format,ref Guid session);
        void GetBufferSize(); void GetStreamLatency(); void GetCurrentPadding(); void IsFormatSupported();
        void GetMixFormat(out IntPtr ptr);
        void GetDevicePeriod(); void Start(); void Stop(); void Reset(); void SetEventHandle();
        void GetService(ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out ICapture capture);
    }
    [ComImport,Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICapture {
        void GetBuffer(out IntPtr data,out uint frames,out uint flags,IntPtr position,IntPtr clock);
        void ReleaseBuffer(uint frames);
        void GetNextPacketSize(out uint frames);
    }
}
