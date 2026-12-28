using System;
using System.Runtime.InteropServices;
using System.Net.NetworkInformation;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Windows.Media.Control;
using Windows.Storage.Streams;
using Forms = System.Windows.Forms;
using Session = Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager = Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

namespace Orbit {
internal static class Desktop {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L,T,R,B; }
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X,Y; }
    [DllImport("user32")] public static extern bool GetCursorPos(out Point cursor);
    [DllImport("user32")] public static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32")] public static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    [DllImport("user32")] public static extern bool SetWindowPos(IntPtr hwnd,IntPtr z,int x,int y,int width,int height,uint flags);
    [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern IntPtr GetShellWindow();
    [DllImport("user32")] static extern IntPtr GetDesktopWindow();
    [DllImport("user32")] static extern bool GetWindowRect(IntPtr hwnd,out Rect bounds);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder name,int size);
    [DllImport("user32")] public static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
    public static void MediaKey(int direction) {
        byte key=direction<0?(byte)0xB1:direction>0?(byte)0xB0:(byte)0xB3;
        keybd_event(key,0,1,UIntPtr.Zero);
        keybd_event(key,0,3,UIntPtr.Zero);
    }
    public static bool Fullscreen(IntPtr self,System.Drawing.Rectangle screen) {
        var h=GetForegroundWindow();
        if(h==IntPtr.Zero || h==self || h==GetShellWindow() || h==GetDesktopWindow()) return false;
        if(!GetWindowRect(h,out var r) || r.L>screen.Left || r.T>screen.Top || r.R<screen.Right || r.B<screen.Bottom) return false;
        var name=new System.Text.StringBuilder(80);
        GetClassName(h,name,name.Capacity);
        return name.ToString()!="WorkerW" && name.ToString()!="Progman";
    }

    [DllImport("kernel32")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
    [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Memory info);
    [DllImport("kernel32")] public static extern ulong GetTickCount64();
    [StructLayout(LayoutKind.Sequential)] struct Memory {
        public uint length,load;
        public ulong total,avail,page,availPage,virt,availVirt,ext;
    }
    static long lastIdle,lastTotal;
    public static double Cpu() {
        GetSystemTimes(out long idle,out long kernel,out long user);
        long total=kernel+user;
        double used=1-(double)(idle-lastIdle)/Math.Max(1,total-lastTotal);
        lastIdle=idle; lastTotal=total;
        return Math.Max(0,Math.Min(1,used));
    }
    public static double Ram() {
        var m=new Memory { length=(uint)Marshal.SizeOf(typeof(Memory)) };
        return GlobalMemoryStatusEx(ref m) ? m.load/100.0 : 0;
    }
    public static string Power() {
        var p=Forms.SystemInformation.PowerStatus;
        var c=p.BatteryChargeStatus;
        if(c==Forms.BatteryChargeStatus.Unknown || (c&Forms.BatteryChargeStatus.NoSystemBattery)!=0 || p.BatteryLifePercent>1) return "AC power";
        return (p.PowerLineStatus==Forms.PowerLineStatus.Online?"Charging  ":"")+Math.Round(100*p.BatteryLifePercent)+"%";
    }
    public static string Network() {
        try {
            var adapters=NetworkInterface.GetAllNetworkInterfaces().Where(a=>a.OperationalStatus==OperationalStatus.Up && a.NetworkInterfaceType!=NetworkInterfaceType.Loopback && a.NetworkInterfaceType!=NetworkInterfaceType.Tunnel);
            if(adapters.Any(a=>a.NetworkInterfaceType==NetworkInterfaceType.Wireless80211)) return "Wi-Fi";
            return adapters.Any() ? "Connected" : "Offline";
        } catch { return "Network"; }
    }
}

// Core Audio endpoints are short-lived so changing the Windows output device works immediately.
internal static class Audio {
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator {}
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices {
        void EnumAudioEndpoints(int f,int mask,out IntPtr devices);
        void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice {
        void Activate(ref Guid id,uint cls,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)] out object result);
    }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume {
        void RegisterControlChangeNotify(IntPtr cb);
        void UnregisterControlChangeNotify(IntPtr cb);
        void GetChannelCount(out uint count);
        void SetMasterVolumeLevel(float db,IntPtr context);
        void SetMasterVolumeLevelScalar(float level,IntPtr context);
        void GetMasterVolumeLevel(out float db);
        void GetMasterVolumeLevelScalar(out float level);
        void SetChannelVolumeLevel(uint ch,float db,IntPtr context);
        void SetChannelVolumeLevelScalar(uint ch,float level,IntPtr context);
        void GetChannelVolumeLevel(uint ch,out float db);
        void GetChannelVolumeLevelScalar(uint ch,out float level);
        void SetMute(bool muted,IntPtr context);
        void GetMute(out bool muted);
    }
    public static float Level;
    public static bool Muted;
    public static bool Update(double? set=null,bool toggle=false) {
        IDevices list=null; IDevice dev=null; object raw=null;
        try {
            list=(IDevices)new Enumerator();
            list.GetDefaultAudioEndpoint(0,1,out dev);
            var id=typeof(IVolume).GUID;
            dev.Activate(ref id,23,IntPtr.Zero,out raw);
            var v=(IVolume)raw;
            v.GetMute(out Muted);
            if(toggle) v.SetMute(!Muted,IntPtr.Zero);
            if(set.HasValue) {
                v.SetMasterVolumeLevelScalar((float)Math.Max(0,Math.Min(1,set.Value)),IntPtr.Zero);
                if(Muted) v.SetMute(false,IntPtr.Zero);
            }
            v.GetMasterVolumeLevelScalar(out Level);
            v.GetMute(out Muted);
            return true;
        } catch(COMException) { return false; }
        finally {
            if(raw!=null) Marshal.ReleaseComObject(raw);
            if(dev!=null) Marshal.ReleaseComObject(dev);
            if(list!=null) Marshal.ReleaseComObject(list);
        }
    }
}

internal sealed class Player {
    Manager manager;
    Session session;
    bool busy;
    public bool Playing;
    public string Title="",Artist="";
    public BitmapImage Art;
    public double Duration,Position;
    public bool Available => session!=null;
    public Exception LastFailure { get; private set; }
    DateTime retryAfter;
    public async Task Refresh() {
        if(busy || DateTime.UtcNow<retryAfter) return;
        busy=true;
        try {
            if(manager==null) manager=await Manager.RequestAsync();
            var current=manager.GetCurrentSession();
            LastFailure=null;
            if(current==null) { Clear(); return; }
            var info=current.GetPlaybackInfo();
            var meta=await current.TryGetMediaPropertiesAsync();
            var time=current.GetTimelineProperties();
            bool changed=session==null || Title!=meta.Title || Artist!=meta.Artist || session.SourceAppUserModelId!=current.SourceAppUserModelId;
            session=current;
            Playing=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            Title=meta.Title; Artist=meta.Artist;
            Duration=(time.EndTime-time.StartTime).TotalSeconds;
            Position=(time.Position-time.StartTime).TotalSeconds;
            if(Playing && Duration>0) {
                double delta=(DateTimeOffset.Now-time.LastUpdatedTime).TotalSeconds;
                if(delta>=0 && delta<Duration) Position+=delta*(info.PlaybackRate??1);
            }
            Position=Math.Max(0,Math.Min(Duration,Position));
            if(changed) {
                Art=null;
                if(meta.Thumbnail!=null) {
                    try {
                        using(var stream=await meta.Thumbnail.OpenReadAsync())
                        using(var reader=new DataReader(stream)) {
                            if(stream.Size>8*1024*1024) return;
                            var data=new byte[(int)stream.Size];
                            await reader.LoadAsync((uint)data.Length);
                            reader.ReadBytes(data);
                            using(var memory=new MemoryStream(data)) {
                                var image=new BitmapImage();
                                image.BeginInit(); image.StreamSource=memory;
                                image.CacheOption=BitmapCacheOption.OnLoad;
                                image.DecodePixelWidth=128; image.EndInit(); image.Freeze();
                                Art=image;
                            }
                        }
                    } catch(Exception) { Art=null; }
                }
            }
        } catch(Exception ex) {
            LastFailure=ex;Clear();manager=null;
            retryAfter=DateTime.UtcNow.AddSeconds(ex is UnauthorizedAccessException?60:3);
        }
        finally { busy=false; }
    }
    void Clear() { session=null; Title=Artist=""; Position=Duration=0; Art=null; Playing=false; }
    public async Task<bool> Command(int direction,double? fraction=null) {
        try {
            var s=session;
            if(s==null) return false;
            if(fraction.HasValue && Duration>0) return await s.TryChangePlaybackPositionAsync(s.GetTimelineProperties().StartTime.Ticks+TimeSpan.FromSeconds(fraction.Value*Duration).Ticks);
            if(direction<0) return await s.TrySkipPreviousAsync();
            if(direction>0) return await s.TrySkipNextAsync();
            return await s.TryTogglePlayPauseAsync();
        } catch(Exception) { return false; }
    }
}
}
