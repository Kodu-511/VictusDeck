// VictusDeck: tray app for HP Victus thermal profiles, fans and display.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

enum ThermalProfile
{
    Balanced = 0x30,
    Performance = 0x31,
    Quiet = 0x50
}

static class Hp
{
    const string Ns = @"root\wmi";
    static readonly object Sync = new object();
    static ManagementScope _scope;
    static ManagementObject _inst;
    static ManagementClass _inCls;

    static void Connect()
    {
        if (_inst != null) return;
        _scope = new ManagementScope(Ns);
        _scope.Connect();
        using (ManagementClass cls = new ManagementClass(_scope, new ManagementPath("hpqBIntM"), null))
        {
            _inCls = new ManagementClass(_scope, new ManagementPath("hpqBDataIn"), null);
            foreach (ManagementObject obj in cls.GetInstances()) { _inst = obj; break; }
            if (_inst == null) throw new Exception("HP BIOS WMI interface (hpqBIntM) was not found.");
        }
    }

    static void ResetConnection()
    {
        try { if (_inst != null) _inst.Dispose(); } catch { }
        try { if (_inCls != null) _inCls.Dispose(); } catch { }
        _inst = null;
        _inCls = null;
        _scope = null;
    }

    static uint Invoke(uint type, byte[] payload)
    {
        Connect();
        byte[] data = new byte[128];
        Array.Copy(payload, data, Math.Min(data.Length, payload.Length));
        using (ManagementObject input = _inCls.CreateInstance())
        {
            input["Sign"] = new byte[] { 0x53, 0x45, 0x43, 0x55 };
            input["Command"] = (uint)0x20008;
            input["CommandType"] = type;
            input["Size"] = (uint)128;
            input["hpqBData"] = data;
            using (ManagementBaseObject parameters = _inst.GetMethodParameters("hpqBIOSInt128"))
            {
                parameters["InData"] = input;
                using (ManagementBaseObject result = _inst.InvokeMethod("hpqBIOSInt128", parameters, null))
                using (ManagementBaseObject output = (ManagementBaseObject)result["OutData"])
                    return Convert.ToUInt32(output["rwReturnCode"]);
            }
        }
    }

    static string Write(uint type, byte[] payload)
    {
        lock (Sync)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    uint code = Invoke(type, payload);
                    return code == 0 ? null : "HP firmware rejected this control (code " + code + ").";
                }
                catch (Exception ex)
                {
                    ResetConnection();
                    if (attempt == 1) return ex.Message;
                    Thread.Sleep(200);
                }
            }
        }
        return "HP BIOS WMI request failed.";
    }

    public static string SetFanMax(bool enabled)
    {
        // Firmware modes: 0 for Auto, 1 for Max Fan.
        return Write(0x27, new byte[] { (byte)(enabled ? 1 : 0), 0, 0, 0 });
    }

    public static readonly bool SupportsProfiles = DetectProfileSupport();
    public const string UnsupportedBoard = "Thermal profiles and Eco are disabled on unrecognized HP boards.";

    static bool DetectProfileSupport()
    {
        try
        {
            using (RegistryKey bios = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS"))
            {
                return bios != null && SupportsBoard(bios.GetValue("BaseBoardManufacturer") as string,
                                                     bios.GetValue("BaseBoardProduct") as string);
            }
        }
        catch { return false; }
    }

    internal static bool SupportsBoard(string manufacturer, string product)
    {
        if (manufacturer == null || product == null || !manufacturer.Trim().Equals("HP", StringComparison.OrdinalIgnoreCase))
            return false;
        string board = product.Trim().ToUpperInvariant();
        return board == "8BB1" || board == "88F9";
    }

    public static string SetProfile(ThermalProfile profile)
    {
        if (!SupportsProfiles) return UnsupportedBoard;
        byte biosFanControl = SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline ? (byte)1 : (byte)0;
        return Write(0x1A, new byte[] { 0xFF, (byte)profile, biosFanControl, 0 });
    }
}

static class NativeMem
{
    const int SystemMemoryListInformation = 0x50;
    const int MemoryPurgeStandbyList = 4;
    const uint TokenAdjustPrivileges = 0x20;
    const uint TokenQuery = 0x08;
    const uint SePrivilegeEnabled = 0x02;
    const int ErrorNotAllAssigned = 1300;

    [StructLayout(LayoutKind.Sequential)]
    struct LUID { public uint LowPart; public int HighPart; }

    [StructLayout(LayoutKind.Sequential)]
    struct LUID_AND_ATTRIBUTES { public LUID Luid; public uint Attributes; }

    [StructLayout(LayoutKind.Sequential)]
    struct TOKEN_PRIVILEGES { public uint PrivilegeCount; public LUID_AND_ATTRIBUTES Privileges; }

    [DllImport("kernel32.dll")]
    static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool CloseHandle(IntPtr handle);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool LookupPrivilegeValue(string systemName, string name, out LUID luid);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool AdjustTokenPrivileges(IntPtr tokenHandle, bool disableAllPrivileges,
        ref TOKEN_PRIVILEGES newState, uint bufferLength, IntPtr previousState, IntPtr returnLength);

    [DllImport("ntdll.dll")]
    static extern int NtSetSystemInformation(int infoClass, ref int info, int length);

    static bool EnableProfileSingleProcessPrivilege()
    {
        IntPtr token;
        if (!OpenProcessToken(GetCurrentProcess(), TokenAdjustPrivileges | TokenQuery, out token)) return false;
        try
        {
            LUID luid;
            if (!LookupPrivilegeValue(null, "SeProfileSingleProcessPrivilege", out luid)) return false;
            TOKEN_PRIVILEGES privileges = new TOKEN_PRIVILEGES();
            privileges.PrivilegeCount = 1;
            privileges.Privileges.Luid = luid;
            privileges.Privileges.Attributes = SePrivilegeEnabled;
            if (!AdjustTokenPrivileges(token, false, ref privileges, 0, IntPtr.Zero, IntPtr.Zero)) return false;
            return Marshal.GetLastWin32Error() != ErrorNotAllAssigned;
        }
        finally { CloseHandle(token); }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MEMORYSTATUSEX
    {
        public uint dwLength, dwMemoryLoad;
        public ulong ullTotalPhys, ullAvailPhys, ullTotalPageFile, ullAvailPageFile;
        public ulong ullTotalVirtual, ullAvailVirtual, ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX status);

    public static bool PurgeStandbyList(out int status)
    {
        if (!EnableProfileSingleProcessPrivilege())
        {
            status = unchecked((int)0xC0000061);
            return false;
        }
        int command = MemoryPurgeStandbyList;
        status = NtSetSystemInformation(SystemMemoryListInformation, ref command, sizeof(int));
        return status >= 0;
    }

    public static bool TryGetMemory(out long availableMb, out long totalMb)
    {
        MEMORYSTATUSEX status = new MEMORYSTATUSEX();
        status.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
        bool ok = GlobalMemoryStatusEx(ref status);
        availableMb = ok ? (long)(status.ullAvailPhys / 1048576UL) : 0;
        totalMb = ok ? (long)(status.ullTotalPhys / 1048576UL) : 0;
        return ok;
    }
}

class BatterySnapshot
{
    public bool Present;
    public bool Charging;
    public bool Discharging;
    public long ChargeRateMw;
    public long DischargeRateMw;
    public long RemainingMwh;
    public long FullMwh;
    public long DesignedMwh;
}

static class BatteryInfo
{
    static Dictionary<string, object> ReadFirst(string className)
    {
        using (ManagementObjectSearcher search = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM " + className))
        using (ManagementObjectCollection results = search.Get())
        {
            foreach (ManagementObject obj in results)
            using (obj)
            {
                Dictionary<string, object> values = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (PropertyData property in obj.Properties) values[property.Name] = property.Value;
                return values;
            }
        }
        return null;
    }

    static object Value(Dictionary<string, object> values, string field)
    {
        object value;
        return values != null && values.TryGetValue(field, out value) ? value : null;
    }

    static long LongValue(Dictionary<string, object> values, string field)
    {
        object value = Value(values, field);
        if (value == null) return -1;
        long number = Convert.ToInt64(value);
        if (field.IndexOf("Rate", StringComparison.OrdinalIgnoreCase) >= 0 && (number > 1000000L || number < -1000000L)) return -1;
        if (field.IndexOf("Capacity", StringComparison.OrdinalIgnoreCase) >= 0 && number >= UInt32.MaxValue) return -1;
        return number;
    }

    public static BatterySnapshot Read()
    {
        BatterySnapshot snapshot = new BatterySnapshot();
        Dictionary<string, object> status = ReadFirst("BatteryStatus");
        Dictionary<string, object> full = ReadFirst("BatteryFullChargedCapacity");
        Dictionary<string, object> design = ReadFirst("BatteryStaticData");
        snapshot.RemainingMwh = LongValue(status, "RemainingCapacity");
        snapshot.FullMwh = LongValue(full, "FullChargedCapacity");
        snapshot.DesignedMwh = LongValue(design, "DesignedCapacity");
        snapshot.ChargeRateMw = LongValue(status, "ChargeRate");
        snapshot.DischargeRateMw = LongValue(status, "DischargeRate");
        object charging = Value(status, "Charging");
        object discharging = Value(status, "Discharging");
        snapshot.Charging = charging != null && Convert.ToBoolean(charging);
        snapshot.Discharging = discharging != null && Convert.ToBoolean(discharging);
        snapshot.Present = snapshot.RemainingMwh >= 0 && snapshot.FullMwh > 0;
        return snapshot;
    }
}

static class BrightnessHelper
{
    public static int GetBrightness()
    {
        using (ManagementObjectSearcher search = new ManagementObjectSearcher(@"root\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness"))
        using (ManagementObjectCollection results = search.Get())
        {
            foreach (ManagementObject obj in results)
            using (obj) return Convert.ToInt32(obj["CurrentBrightness"]);
        }
        return -1;
    }

    public static string SetBrightness(int percent)
    {
        try
        {
            using (ManagementObjectSearcher search = new ManagementObjectSearcher(@"root\wmi", "SELECT * FROM WmiMonitorBrightnessMethods"))
            using (ManagementObjectCollection results = search.Get())
            {
                foreach (ManagementObject obj in results)
                using (obj)
                {
                    using (ManagementBaseObject input = obj.GetMethodParameters("WmiSetBrightness"))
                    {
                    input["Timeout"] = (uint)0;
                    input["Brightness"] = (byte)Math.Max(0, Math.Min(100, percent));
                    ManagementBaseObject result = obj.InvokeMethod("WmiSetBrightness", input, null);
                    if (result == null) return "Display brightness control returned no result.";
                    using (result)
                    {
                        object code = result["ReturnValue"];
                        return code == null || Convert.ToUInt32(code) == 0 ? null : "Brightness control returned code " + code + ".";
                    }
                    }
                }
            }
            return "Built-in brightness control unavailable.";
        }
        catch (Exception ex) { return ex.Message; }
    }
}

static class DisplayHelper
{
    const int EnumCurrentSettings = -1;
    const int CdsTest = 0x02;
    const int CdsUpdateRegistry = 0x01;
    const int DmDisplayFrequency = 0x400000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    [DllImport("user32.dll", CharSet = CharSet.Ansi, EntryPoint = "EnumDisplaySettingsA")]
    static extern bool EnumDisplaySettings(string device, int mode, ref DEVMODE settings);

    [DllImport("user32.dll", CharSet = CharSet.Ansi, EntryPoint = "ChangeDisplaySettingsExA")]
    static extern int ChangeDisplaySettingsEx(string device, ref DEVMODE settings, IntPtr hwnd, int flags, IntPtr lParam);

    static bool Current(out DEVMODE mode)
    {
        mode = new DEVMODE();
        mode.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
        return EnumDisplaySettings(null, EnumCurrentSettings, ref mode);
    }

    public static int GetCurrentRefreshRate()
    {
        DEVMODE mode;
        return Current(out mode) && mode.dmDisplayFrequency > 1 ? mode.dmDisplayFrequency : -1;
    }

    public static int GetMaxRefreshRate()
    {
        DEVMODE current;
        if (!Current(out current)) return -1;
        int max = current.dmDisplayFrequency > 1 ? current.dmDisplayFrequency : -1;
        for (int i = 0; i < 512; i++)
        {
            DEVMODE mode = new DEVMODE();
            mode.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
            if (!EnumDisplaySettings(null, i, ref mode)) break;
            if (mode.dmPelsWidth == current.dmPelsWidth && mode.dmPelsHeight == current.dmPelsHeight &&
                mode.dmBitsPerPel == current.dmBitsPerPel && mode.dmDisplayFrequency > 1 && mode.dmDisplayFrequency > max)
                max = mode.dmDisplayFrequency;
        }
        return max;
    }

    public static bool IsRefreshRateSupported(int hz)
    {
        DEVMODE mode;
        if (!Current(out mode)) return false;
        mode.dmDisplayFrequency = hz;
        mode.dmFields = DmDisplayFrequency;
        return ChangeDisplaySettingsEx(null, ref mode, IntPtr.Zero, CdsTest, IntPtr.Zero) == 0;
    }

    public static string SetRefreshRate(int hz)
    {
        DEVMODE mode;
        if (!Current(out mode)) return "Could not read the current display mode.";
        mode.dmDisplayFrequency = hz;
        mode.dmFields = DmDisplayFrequency;
        int test = ChangeDisplaySettingsEx(null, ref mode, IntPtr.Zero, CdsTest, IntPtr.Zero);
        if (test != 0) return "Display rejected " + hz + " Hz (test code " + test + ").";
        int result = ChangeDisplaySettingsEx(null, ref mode, IntPtr.Zero, CdsUpdateRegistry, IntPtr.Zero);
        return result == 0 ? null : "Could not apply " + hz + " Hz (display code " + result + ").";
    }
}

static class PowerPlanHelper
{
    const string ProcessorSubgroup = "54533251-82be-4824-96c1-47b60b740d00";
    const string MaxProcessorSetting = "bc5038f7-23e0-4960-96da-33abaf5935ec";
    const string BoostModeSetting = "be337238-0d82-4146-a960-4f3749d470c7";

    static string Run(string args, out int exitCode)
    {
        using (Process process = new Process())
        {
            process.StartInfo.FileName = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "powercfg.exe");
            process.StartInfo.Arguments = args;
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.CreateNoWindow = true;
            process.StartInfo.RedirectStandardOutput = true;
            StringBuilder output = new StringBuilder();
            process.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
            {
                if (e.Data != null) output.AppendLine(e.Data);
            };
            process.Start();
            process.BeginOutputReadLine();
            if (!process.WaitForExit(10000))
            {
                try { process.Kill(); } catch { }
                try { process.WaitForExit(); } catch { }
                throw new Exception("powercfg timed out.");
            }
            process.WaitForExit();
            exitCode = process.ExitCode;
            if (exitCode != 0) throw new Exception("powercfg failed (" + exitCode + "): " + args);
            return output.ToString();
        }
    }

    static string Run(string args) { int code; return Run(args, out code); }

    static string FindGuid(string text)
    {
        Match match = Regex.Match(text, @"[0-9a-fA-F]{8}-(?:[0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}");
        if (!match.Success) throw new Exception("Could not read a power scheme GUID from powercfg output.");
        return match.Value;
    }

    static string NormalizeGuid(string text)
    {
        Guid value;
        if (!Guid.TryParse(text, out value)) throw new Exception("Invalid power scheme GUID.");
        return value.ToString("D");
    }

    public static string GetActivePlan() { return NormalizeGuid(FindGuid(Run("/getactivescheme"))); }

    public static string CreateSaverPlan(string sourceGuid)
    {
        sourceGuid = NormalizeGuid(sourceGuid);
        string guid = FindGuid(Run("/duplicatescheme " + sourceGuid));
        guid = NormalizeGuid(guid);
        try
        {
            Run("/changename " + guid + " \"VictusDeck Eco\"");
            Run("/setacvalueindex " + guid + " " + ProcessorSubgroup + " " + MaxProcessorSetting + " 60");
            Run("/setdcvalueindex " + guid + " " + ProcessorSubgroup + " " + MaxProcessorSetting + " 50");
            Run("/setacvalueindex " + guid + " " + ProcessorSubgroup + " " + BoostModeSetting + " 0");
            Run("/setdcvalueindex " + guid + " " + ProcessorSubgroup + " " + BoostModeSetting + " 0");
            return guid;
        }
        catch { try { Run("/delete " + guid); } catch { } throw; }
    }

    public static void Activate(string guid) { Run("/setactive " + NormalizeGuid(guid)); }
    public static void Delete(string guid)
    {
        if (String.IsNullOrEmpty(guid)) return;
        guid = NormalizeGuid(guid);
        string schemes = Run("/list");
        if (schemes.IndexOf(guid, StringComparison.OrdinalIgnoreCase) >= 0) Run("/delete " + guid);
    }
}

class ThermalWindow : Form
{
    readonly TrayApp _app;
    readonly Label _status;
    readonly Button _auto;
    readonly Button _max;
    readonly Button _balanced;
    readonly Button _performance;
    readonly Button _quiet;
    readonly Button _saverToggle;
    readonly Button _sixtyHz;
    readonly Button _nativeHz;
    readonly Button _flushButton;
    readonly Label _batteryLabel;
    readonly Label _healthLabel;
    readonly Label _wattsLabel;
    readonly Label _ramLabel;
    readonly PictureBox _capacityBar;
    readonly PictureBox _sparkline;
    readonly Queue<float> _history = new Queue<float>();
    readonly System.Windows.Forms.Timer _batteryTimer;
    readonly System.Windows.Forms.Timer _ramTimer;
    bool _batteryBusy;
    bool _allowClose;

    public ThermalWindow(TrayApp app)
    {
        _app = app;
        Text = "VictusDeck";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Color.FromArgb(25, 25, 28);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9f);
        ClientSize = new Size(340, 500);
        FormClosing += delegate(object sender, FormClosingEventArgs e)
        {
            if (!_allowClose) { e.Cancel = true; Hide(); }
        };

        AddHeader("ECO MODE", 16, 14);
        _saverToggle = AddButton("OFF", 190, 8, 134, 32, delegate { _app.ToggleSaver(); });
        AddHeader("THERMAL PROFILE", 16, 53);
        _balanced = AddButton("Default", 16, 74, 146, 32, delegate { _app.SelectProfile(ThermalProfile.Balanced); });
        _performance = AddButton("Performance", 174, 74, 150, 32, delegate { _app.SelectProfile(ThermalProfile.Performance); });
        _quiet = AddButton("Quiet", 16, 112, 146, 32, delegate { _app.SelectProfile(ThermalProfile.Quiet); });

        AddHeader("FAN CONTROL", 16, 154);
        _auto = AddButton("Auto", 16, 175, 146, 32, delegate { _app.SelectFan(false); });
        _max = AddButton("Max", 174, 175, 150, 32, delegate { _app.SelectFan(true); });

        AddHeader("DISPLAY", 16, 215);
        _sixtyHz = AddButton("60 Hz", 16, 236, 146, 32, delegate { _app.SelectRefreshRate(true); });
        _sixtyHz.Enabled = _app.Can60Hz;
        _nativeHz = AddButton(_app.NativeRefreshRate > 0 ? _app.NativeRefreshRate + " Hz" : "Native Hz unavailable", 174, 236, 150, 32, delegate { _app.SelectRefreshRate(false); });
        _nativeHz.Enabled = _app.NativeRefreshRate > 0;
        _nativeHz.Visible = _app.NativeRefreshRate != 60;
        _balanced.Enabled = _performance.Enabled = _quiet.Enabled = Hp.SupportsProfiles;


        _batteryLabel = AddText("BATTERY  --%", 16, 280, 145, 20);
        _healthLabel = AddText("Health: --", 172, 280, 152, 20);
        _capacityBar = AddPicture(16, 302, 308, 12);
        _wattsLabel = AddText("Battery data loading...", 16, 318, 308, 18);
        _sparkline = AddPicture(16, 337, 308, 28);

        _ramLabel = AddText("RAM: reading...", 16, 378, 196, 28);
        _flushButton = AddButton("Flush Memory", 212, 376, 112, 32, delegate { _app.FlushMemory(); });

        AddText("?  Firmware request unconfirmed", 16, 410, 308, 20);
        _status = AddText(Hp.SupportsProfiles ? "Choose a mode." : Hp.UnsupportedBoard, 16, 432, 308, 66);
        _status.ForeColor = Color.FromArgb(165, 165, 175);

        _batteryTimer = new System.Windows.Forms.Timer();
        _batteryTimer.Interval = 3000;
        _batteryTimer.Tick += delegate { PollBattery(); };
        _batteryTimer.Start();
        _ramTimer = new System.Windows.Forms.Timer();
        _ramTimer.Interval = 3000;
        _ramTimer.Tick += delegate { UpdateRamLabel(); };
        _ramTimer.Start();
        UpdateRamLabel();
        UpdateSelection();
        if (Handle == IntPtr.Zero) throw new InvalidOperationException("Could not initialize the control window.");
        UpdateSaverToggle(_app.SaverActive);
        UpdateRefreshSelection(_app.RefreshKnown, _app.Is60Hz);
    }

    void AddHeader(string text, int x, int y)
    {
        Label label = AddText(text, x, y, 200, 18);
        label.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
        label.ForeColor = Color.Silver;
    }

    Label AddText(string text, int x, int y, int width, int height)
    {
        Label label = new Label();
        label.Text = text;
        label.Location = new Point(x, y);
        label.Size = new Size(width, height);
        label.ForeColor = Color.White;
        Controls.Add(label);
        return label;
    }

    PictureBox AddPicture(int x, int y, int width, int height)
    {
        PictureBox picture = new PictureBox();
        picture.Location = new Point(x, y);
        picture.Size = new Size(width, height);
        picture.BackColor = Color.FromArgb(38, 38, 42);
        Controls.Add(picture);
        return picture;
    }

    Button AddButton(string text, int x, int y, int width, int height, EventHandler click)
    {
        Button button = new Button();
        button.Text = text;
        button.Location = new Point(x, y);
        button.Size = new Size(width, height);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = Color.FromArgb(48, 48, 54);
        button.ForeColor = Color.White;
        button.Cursor = Cursors.Hand;
        button.Click += click;
        Controls.Add(button);
        return button;
    }

    public void SetStatus(string value)
    {
        _status.Text = value;
        UpdateSelection();
    }

    public void UpdateSaverToggle(bool active)
    {
        _saverToggle.Enabled = Hp.SupportsProfiles || active;
        _saverToggle.Text = active ? "ON" : Hp.SupportsProfiles ? "OFF" : "Unsupported";
        _saverToggle.BackColor = active ? Color.FromArgb(0, 145, 75) : Color.FromArgb(48, 48, 54);
        UpdateSelection();
    }

    public void UpdateRefreshSelection(bool known, bool is60)
    {
        _sixtyHz.BackColor = known && is60 ? Color.FromArgb(0, 105, 185) : Color.FromArgb(48, 48, 54);
        _nativeHz.BackColor = known && !is60 ? Color.FromArgb(0, 105, 185) : Color.FromArgb(48, 48, 54);
    }

    void PollBattery()
    {
        if (_batteryBusy) return;
        _batteryBusy = true;
        ThreadPool.QueueUserWorkItem(delegate
        {
            BatterySnapshot snapshot = null;
            string error = null;
            try { snapshot = BatteryInfo.Read(); }
            catch (Exception ex) { error = ex.Message; }
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    _batteryBusy = false;
                    if (IsDisposed) return;
                    if (error != null || snapshot == null || !snapshot.Present)
                    {
                        _batteryLabel.Text = "BATTERY unavailable";
                        _healthLabel.Text = "Health: --";
                        _wattsLabel.Text = "Battery info unavailable";
                        DrawCapacity(0);
                        return;
                    }
                    int percent = (int)Math.Max(0, Math.Min(100, snapshot.RemainingMwh * 100L / snapshot.FullMwh));
                    int health = snapshot.DesignedMwh > 0 ? (int)Math.Max(0, Math.Min(100, snapshot.FullMwh * 100L / snapshot.DesignedMwh)) : -1;
                    _batteryLabel.Text = "BATTERY  " + percent + "%";
                    _healthLabel.Text = health >= 0 ? "Health: " + health + "%" : "Health: --";
                    DrawCapacity(percent);
                    string watts;
                    if (snapshot.Charging && snapshot.ChargeRateMw != -1)
                        watts = "Charging " + (Math.Abs(snapshot.ChargeRateMw) / 1000.0).ToString("F1") + " W";
                    else if (snapshot.Discharging && snapshot.DischargeRateMw != -1)
                        watts = (Math.Abs(snapshot.DischargeRateMw) / 1000.0).ToString("F1") + " W drain";
                    else watts = "Battery rate unavailable";
                    _wattsLabel.Text = watts;
                    if (snapshot.Charging) _wattsLabel.ForeColor = Color.LightGreen;
                    else if (snapshot.Discharging && snapshot.DischargeRateMw != -1)
                    {
                        double drainWatts = Math.Abs(snapshot.DischargeRateMw) / 1000.0;
                        _wattsLabel.ForeColor = drainWatts >= 25 ? Color.FromArgb(230, 90, 80) :
                                                 drainWatts >= 15 ? Color.FromArgb(230, 190, 60) : Color.LightGreen;
                    }
                    else _wattsLabel.ForeColor = Color.White;
                    float rate = snapshot.Discharging && snapshot.DischargeRateMw != -1 ? (float)(Math.Abs(snapshot.DischargeRateMw) / 1000.0) : 0;
                    _history.Enqueue(Math.Max(0, rate));
                    while (_history.Count > 60) _history.Dequeue();
                    DrawSparkline();
                });
            }
            catch { _batteryBusy = false; }
        });
    }

    void DrawCapacity(int percent)
    {
        using (Bitmap bitmap = new Bitmap(_capacityBar.Width, _capacityBar.Height))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.FromArgb(38, 38, 42));
            Color color = percent > 50 ? Color.FromArgb(0, 180, 80) : percent > 20 ? Color.FromArgb(220, 180, 0) : Color.FromArgb(220, 50, 50);
            using (Brush brush = new SolidBrush(color)) graphics.FillRectangle(brush, 0, 0, _capacityBar.Width * percent / 100, _capacityBar.Height);
            Image old = _capacityBar.Image;
            _capacityBar.Image = (Bitmap)bitmap.Clone();
            if (old != null) old.Dispose();
        }
    }

    void DrawSparkline()
    {
        using (Bitmap bitmap = new Bitmap(_sparkline.Width, _sparkline.Height))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.FromArgb(30, 30, 34));
            float[] values = _history.ToArray();
            if (values.Length > 1)
            {
                float max = 5;
                foreach (float value in values) if (value > max) max = value;
                PointF[] points = new PointF[values.Length];
                for (int i = 0; i < values.Length; i++)
                    points[i] = new PointF((float)i * (_sparkline.Width - 1) / 59f, _sparkline.Height - 2 - values[i] * (_sparkline.Height - 4) / max);
                using (Pen pen = new Pen(Color.FromArgb(100, 180, 255), 1.5f)) graphics.DrawLines(pen, points);
            }
            Image old = _sparkline.Image;
            _sparkline.Image = (Bitmap)bitmap.Clone();
            if (old != null) old.Dispose();
        }
    }

    void UpdateRamLabel()
    {
        long available, total;
        if (NativeMem.TryGetMemory(out available, out total))
            _ramLabel.Text = "RAM: " + (available / 1024.0).ToString("F1") + " / " + (total / 1024.0).ToString("F1") + " GB";
        else _ramLabel.Text = "RAM: unavailable";
    }

    public void UpdateRam() { UpdateRamLabel(); }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _batteryTimer.Stop(); _batteryTimer.Dispose();
            _ramTimer.Stop(); _ramTimer.Dispose();
            if (_capacityBar.Image != null) _capacityBar.Image.Dispose();
            if (_sparkline.Image != null) _sparkline.Image.Dispose();
        }
        base.Dispose(disposing);
    }

    void UpdateSelection()
    {
        _balanced.Text = _app.ProfileRequested && _app.SelectedProfile == ThermalProfile.Balanced ? "Default ?" : "Default";
        _performance.Text = _app.ProfileRequested && _app.SelectedProfile == ThermalProfile.Performance ? "Performance ?" : "Performance";
        _quiet.Text = _app.ProfileRequested && _app.SelectedProfile == ThermalProfile.Quiet ? "Quiet ?" : "Quiet";
        _auto.Text = _app.FanRequested && !_app.MaxFan ? "Auto ?" : "Auto";
        _max.Text = _app.FanRequested && _app.MaxFan ? "Max ?" : "Max";
        _balanced.BackColor = _app.ProfileRequested && _app.SelectedProfile == ThermalProfile.Balanced ? Color.FromArgb(0, 105, 185) : Color.FromArgb(48, 48, 54);
        _performance.BackColor = _app.ProfileRequested && _app.SelectedProfile == ThermalProfile.Performance ? Color.FromArgb(0, 105, 185) : Color.FromArgb(48, 48, 54);
        _quiet.BackColor = _app.ProfileRequested && _app.SelectedProfile == ThermalProfile.Quiet ? Color.FromArgb(0, 105, 185) : Color.FromArgb(48, 48, 54);
        _auto.BackColor = _app.FanRequested && !_app.MaxFan ? Color.FromArgb(0, 105, 185) : Color.FromArgb(48, 48, 54);
        _max.BackColor = _app.FanRequested && _app.MaxFan ? Color.FromArgb(0, 105, 185) : Color.FromArgb(48, 48, 54);
    }

    public void ToggleWindow()
    {
        if (Visible) Hide();
        else
        {
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(area.Right - Width - 12, area.Bottom - Height - 12);
            Show();
            Activate();
        }
    }

    public void CloseFromTray()
    {
        _allowClose = true;
        Close();
    }
}

static class VictusDeckTrayIcon
{
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    static extern bool DestroyIcon(IntPtr handle);

    public static Icon Create()
    {
        const int size = 32;
        using (Bitmap bitmap = new Bitmap(size, size))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.Clear(Color.Transparent);

            PointF[] points = new PointF[] {
                new PointF(2.5f, 4.5f), new PointF(11.2f, 4.5f),
                new PointF(16f, 11f), new PointF(20.8f, 4.5f),
                new PointF(29.5f, 4.5f), new PointF(16f, 28f)
            };
            PointF[] shadow = new PointF[points.Length];
            for (int i = 0; i < points.Length; i++) shadow[i] = new PointF(points[i].X, points[i].Y + 1.1f);

            using (GraphicsPath shadowPath = new GraphicsPath())
            using (GraphicsPath markPath = new GraphicsPath())
            {
                shadowPath.AddPolygon(shadow);
                markPath.AddPolygon(points);
                using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(105, 0, 0, 0)))
                    graphics.FillPath(shadowBrush, shadowPath);

                using (LinearGradientBrush metal = new LinearGradientBrush(
                    new Rectangle(2, 4, 28, 25),
                    Color.FromArgb(145, 151, 157), Color.FromArgb(61, 67, 73), 0f))
                using (Pen edge = new Pen(Color.FromArgb(190, 170, 176, 181), 0.55f))
                {
                    metal.SetBlendTriangularShape(0.42f, 0.22f);
                    graphics.FillPath(metal, markPath);
                    graphics.DrawPath(edge, markPath);
                }
            }

            IntPtr handle = bitmap.GetHicon();
            try
            {
                Icon wrapped = Icon.FromHandle(handle);
                return (Icon)wrapped.Clone();
            }
            finally { DestroyIcon(handle); }
        }
    }
}

enum ShortcutIcon { DefaultProfile, QuietProfile, PerformanceProfile, Eco }

class ShortcutToast : Form
{
    [StructLayout(LayoutKind.Sequential)]
    struct NativePoint { public int X; public int Y; }
    [StructLayout(LayoutKind.Sequential)]
    struct NativeSize { public int Width; public int Height; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct BlendFunction { public byte Operation; public byte Flags; public byte ConstantAlpha; public byte AlphaFormat; }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destinationDc, ref NativePoint destination,
        ref NativeSize size, IntPtr sourceDc, ref NativePoint source, uint colorKey, ref BlendFunction blend, uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr window, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr item);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr item);

    readonly System.Windows.Forms.Timer _timer;
    ShortcutIcon _icon;

    public ShortcutToast()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        ClientSize = new Size(152, 152);
        BackColor = Color.Black;

        _timer = new System.Windows.Forms.Timer();
        _timer.Interval = 1800;
        _timer.Tick += delegate { _timer.Stop(); Hide(); };
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams parameters = base.CreateParams;
            parameters.ExStyle |= 0x00000080 | 0x08000000 | 0x00080000 | 0x00000020; // No focus or clicks; per-pixel alpha.
            return parameters;
        }
    }

    public void ShowIndicator(ShortcutIcon icon)
    {
        _icon = icon;
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.Right - Width - 16, area.Bottom - Height - 16);
        _timer.Stop();
        if (!IsHandleCreated) { IntPtr ignored = Handle; }
        UpdateLayeredIcon();
        if (!Visible) Show();
        TopMost = true;
        BringToFront();
        _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e) { }
    protected override void OnPaintBackground(PaintEventArgs e) { }

    void UpdateLayeredIcon()
    {
        using (Bitmap bitmap = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.Transparent);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.ScaleTransform(2f, 2f);
            graphics.TranslateTransform(2f, 2f, MatrixOrder.Append);
            DrawIconMark(graphics, Color.FromArgb(105, 76, 81, 86));
            graphics.ResetTransform();
            graphics.ScaleTransform(2f, 2f);
            DrawIconMark(graphics, Color.White);

            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memoryDc = IntPtr.Zero;
            IntPtr bitmapHandle = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                memoryDc = CreateCompatibleDC(screenDc);
                bitmapHandle = bitmap.GetHbitmap(Color.FromArgb(0));
                oldBitmap = SelectObject(memoryDc, bitmapHandle);
                NativePoint destination = new NativePoint { X = Left, Y = Top };
                NativePoint source = new NativePoint { X = 0, Y = 0 };
                NativeSize size = new NativeSize { Width = Width, Height = Height };
                BlendFunction blend = new BlendFunction { Operation = 0, Flags = 0, ConstantAlpha = 255, AlphaFormat = 1 };
                UpdateLayeredWindow(Handle, screenDc, ref destination, ref size, memoryDc, ref source, 0, ref blend, 2);
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero) SelectObject(memoryDc, oldBitmap);
                if (bitmapHandle != IntPtr.Zero) DeleteObject(bitmapHandle);
                if (memoryDc != IntPtr.Zero) DeleteDC(memoryDc);
                if (screenDc != IntPtr.Zero) ReleaseDC(IntPtr.Zero, screenDc);
            }
        }
    }

    void DrawIconMark(Graphics graphics, Color color)
    {
        using (Pen pen = new Pen(color, 3.1f))
        using (SolidBrush brush = new SolidBrush(color))
        {
            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
            if (_icon == ShortcutIcon.DefaultProfile)
            {
                DrawDiamond(graphics, pen, 31f, 37f, 11f, 12f);
                DrawDiamond(graphics, pen, 45f, 37f, 11f, 12f);
            }
            else if (_icon == ShortcutIcon.PerformanceProfile)
            {
                graphics.DrawArc(pen, 17f, 16f, 42f, 42f, 135f, 270f);
                double[] tickAngles = new double[] { 150, 205, 260, 315, 370 };
                foreach (double angle in tickAngles)
                {
                    double radians = angle * Math.PI / 180.0;
                    float innerX = 38f + (float)Math.Cos(radians) * 15f;
                    float innerY = 37f + (float)Math.Sin(radians) * 15f;
                    float outerX = 38f + (float)Math.Cos(radians) * 20f;
                    float outerY = 37f + (float)Math.Sin(radians) * 20f;
                    graphics.DrawLine(pen, innerX, innerY, outerX, outerY);
                }
                graphics.DrawLine(pen, 38f, 38f, 52f, 24f);
                graphics.FillEllipse(brush, 34f, 34f, 8f, 8f);
            }
            else if (_icon == ShortcutIcon.Eco)
            {
                using (GraphicsPath leafA = new GraphicsPath())
                using (GraphicsPath leafB = new GraphicsPath())
                {
                    leafA.AddBezier(37f, 53f, 19f, 47f, 17f, 31f, 22f, 20f);
                    leafA.AddBezier(22f, 20f, 40f, 20f, 47f, 34f, 37f, 53f);
                    leafB.AddBezier(35f, 50f, 37f, 32f, 48f, 22f, 57f, 23f);
                    leafB.AddBezier(57f, 23f, 60f, 39f, 50f, 50f, 35f, 50f);
                    graphics.FillPath(brush, leafA);
                    graphics.FillPath(brush, leafB);
                    graphics.DrawLine(pen, 24f, 26f, 37f, 47f);
                    graphics.DrawLine(pen, 39f, 46f, 53f, 28f);
                }
            }
            else
            {
                graphics.DrawEllipse(pen, 17f, 17f, 42f, 42f);
                GraphicsState state = graphics.Save();
                graphics.TranslateTransform(38f, 38f);
                graphics.RotateTransform(30f);
                for (int i = 0; i < 4; i++)
                {
                    graphics.RotateTransform(90f);
                    graphics.FillEllipse(brush, -4f, -17f, 8f, 15f);
                }
                graphics.Restore(state);
                graphics.FillEllipse(brush, 34f, 34f, 8f, 8f);
            }
        }
    }

    static void DrawDiamond(Graphics graphics, Pen pen, float centerX, float centerY, float halfWidth, float halfHeight)
    {
        PointF[] points = new PointF[] {
            new PointF(centerX, centerY - halfHeight), new PointF(centerX + halfWidth, centerY),
            new PointF(centerX, centerY + halfHeight), new PointF(centerX - halfWidth, centerY)
        };
        graphics.DrawPolygon(pen, points);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _timer.Stop(); _timer.Dispose(); }
        base.Dispose(disposing);
    }
}

class TrayApp : ApplicationContext
{
    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int virtualKey);

    const int VkControl = 0x11;
    const int VkShift = 0x10;

    readonly NotifyIcon _tray = new NotifyIcon();
    readonly Icon _trayIcon;
    readonly ShortcutToast _shortcutToast;
    readonly Control _ui = new Control();
    readonly ThermalWindow _window;
    readonly ToolStripMenuItem _autoItem;
    readonly ToolStripMenuItem _maxItem;
    readonly ToolStripMenuItem _balancedItem;
    readonly ToolStripMenuItem _performanceItem;
    readonly ToolStripMenuItem _quietItem;
    readonly ToolStripMenuItem _saverItem;
    readonly ToolStripMenuItem _sixtyHzItem;
    readonly ToolStripMenuItem _nativeHzItem;
    readonly string _recoveryPath;
    ManagementEventWatcher _omenWatcher;
    bool _maxFan;
    ThermalProfile _profile = ThermalProfile.Balanced;
    bool _fanRequested;
    bool _profileRequested;
    ThermalProfile _savedProfile = ThermalProfile.Balanced;
    volatile bool _saverActive;
    volatile bool _saverBusy;
    bool _is60Hz;
    bool _refreshKnown;
    bool _can60Hz;
    int _nativeHz;
    string _savedPlan;
    string _saverPlan;
    int _savedBrightness = -1;
    int _savedRefresh = -1;

    public bool MaxFan { get { return _maxFan; } }
    public bool FanRequested { get { return _fanRequested; } }
    public bool ProfileRequested { get { return _profileRequested; } }
    public ThermalProfile SelectedProfile { get { return _profile; } }
    public int NativeRefreshRate { get { return _nativeHz; } }
    public bool Is60Hz { get { return _is60Hz; } }
    public bool RefreshKnown { get { return _refreshKnown; } }
    public bool Can60Hz { get { return _can60Hz; } }
    public bool SaverActive { get { return _saverActive; } }

    public TrayApp()
    {
        _trayIcon = VictusDeckTrayIcon.Create();
        _shortcutToast = new ShortcutToast();
        IntPtr uiHandle = _ui.Handle;
        string settingsDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VictusDeck");
        System.IO.Directory.CreateDirectory(settingsDir);
        _recoveryPath = System.IO.Path.Combine(settingsDir, "saver-recovery.txt");
        // Recover interrupted Eco sessions from earlier builds.
        string legacyRecoveryPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VictusControl", "saver-recovery.txt");
        if (!System.IO.File.Exists(_recoveryPath) && System.IO.File.Exists(legacyRecoveryPath))
            System.IO.File.Move(legacyRecoveryPath, _recoveryPath);
        _nativeHz = DisplayHelper.GetMaxRefreshRate();
        int currentHz = DisplayHelper.GetCurrentRefreshRate();
        _is60Hz = currentHz == 59 || currentHz == 60;
        _refreshKnown = currentHz > 1 && (currentHz == 59 || currentHz == 60 || currentHz == _nativeHz);
        _can60Hz = _is60Hz || (_nativeHz > 60 && DisplayHelper.IsRefreshRateSupported(60));
        _window = new ThermalWindow(this);
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem("Open VictusDeck", null, delegate { _window.ToggleWindow(); }));
        menu.Items.Add(new ToolStripSeparator());

        _saverItem = new ToolStripMenuItem("Eco", null, delegate { ToggleSaver(); });
        menu.Items.Add(_saverItem);
        menu.Items.Add(new ToolStripSeparator());

        ToolStripMenuItem fanMenu = new ToolStripMenuItem("Fan Control");
        _autoItem = new ToolStripMenuItem("Auto", null, delegate { SelectFan(false); });
        _maxItem = new ToolStripMenuItem("Max", null, delegate { SelectFan(true); });
        fanMenu.DropDownItems.Add(_autoItem);
        fanMenu.DropDownItems.Add(_maxItem);
        menu.Items.Add(fanMenu);

        ToolStripMenuItem profileMenu = new ToolStripMenuItem("Thermal Profile");
        _balancedItem = new ToolStripMenuItem("Default", null, delegate { SelectProfile(ThermalProfile.Balanced); });
        _performanceItem = new ToolStripMenuItem("Performance", null, delegate { SelectProfile(ThermalProfile.Performance); });
        _quietItem = new ToolStripMenuItem("Quiet", null, delegate { SelectProfile(ThermalProfile.Quiet); });
        profileMenu.DropDownItems.Add(_balancedItem);
        profileMenu.DropDownItems.Add(_performanceItem);
        profileMenu.DropDownItems.Add(_quietItem);
        profileMenu.Enabled = Hp.SupportsProfiles;
        menu.Items.Add(profileMenu);

        ToolStripMenuItem displayMenu = new ToolStripMenuItem("Display");
        _sixtyHzItem = new ToolStripMenuItem("60 Hz", null, delegate { SelectRefreshRate(true); });
        _sixtyHzItem.Enabled = _can60Hz;
        _nativeHzItem = new ToolStripMenuItem(_nativeHz > 0 ? _nativeHz + " Hz" : "Native Hz unavailable", null, delegate { SelectRefreshRate(false); });
        _nativeHzItem.Enabled = _nativeHz > 0;
        _nativeHzItem.Available = _nativeHz != 60;
        displayMenu.DropDownItems.Add(_sixtyHzItem);
        displayMenu.DropDownItems.Add(_nativeHzItem);
        menu.Items.Add(displayMenu);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Flush Memory", null, delegate { FlushMemory(); }));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Exit", null, delegate { Exit(); }));
        menu.Opening += delegate { UpdateMenuChecks(); };

        _tray.Text = "VictusDeck - Thermal Modes";
        _tray.Icon = _trayIcon;
        _tray.ContextMenuStrip = menu;
        _tray.Visible = true;
        _tray.MouseClick += delegate(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) _window.ToggleWindow();
        };
        SetupOmenKeyWatcher();
        UpdateMenuChecks();
        RecoverInterruptedSaver();
        UpdateMenuChecks();
    }

    public void SelectFan(bool maximum)
    {
        if (_saverBusy) return;
        if (_saverActive)
        {
            RestoreSaverFromUi();
            if (_saverActive) return;
        }
        string error = Hp.SetFanMax(maximum);
        if (error != null) { ShowError("Fan Control", error); return; }
        _maxFan = maximum;
        _fanRequested = true;
        _window.SetStatus(maximum ? "Max Fan requested." : "Auto fan requested.");
        UpdateMenuChecks();
    }

    public void SelectProfile(ThermalProfile profile)
    {
        if (!Hp.SupportsProfiles) { _window.SetStatus(Hp.UnsupportedBoard); return; }
        if (_saverBusy) return;
        if (_saverActive)
        {
            RestoreSaverFromUi();
            if (_saverActive) return;
        }
        string fanError = Hp.SetFanMax(false);
        if (fanError == null) { _maxFan = false; _fanRequested = true; }
        string error = Hp.SetProfile(profile);
        if (error != null) { ShowError("Thermal Profile", error); return; }
        _profile = profile;
        _profileRequested = true;
        string label = profile == ThermalProfile.Balanced ? "Default" :
                       profile == ThermalProfile.Performance ? "Performance" : "Quiet";
        _window.SetStatus(label + " profile requested." + (fanError == null ? "" : " Auto fan unconfirmed: " + fanError));
        UpdateMenuChecks();
    }

    void CycleProfileFromOmenShortcut()
    {
        ThermalProfile next = _profile == ThermalProfile.Quiet ? ThermalProfile.Balanced :
                              _profile == ThermalProfile.Balanced ? ThermalProfile.Performance : ThermalProfile.Quiet;
        SelectProfile(next);
        if (Hp.SupportsProfiles && !_saverBusy && _profileRequested && _profile == next)
            _shortcutToast.ShowIndicator(next == ThermalProfile.Balanced ? ShortcutIcon.DefaultProfile :
                                         next == ThermalProfile.Performance ? ShortcutIcon.PerformanceProfile : ShortcutIcon.QuietProfile);
    }

    public void SelectRefreshRate(bool low)
    {
        if (_saverBusy) return;
        int target = low ? 60 : _nativeHz;
        if (target <= 1 || (low && !_can60Hz)) { _window.SetStatus("Refresh rate unavailable in this display mode."); return; }
        string error = DisplayHelper.SetRefreshRate(target);
        if (error != null) { ShowError("Refresh Rate", error); return; }
        int current = DisplayHelper.GetCurrentRefreshRate();
        _is60Hz = current == 59 || current == 60;
        _refreshKnown = _is60Hz || (current > 1 && current == _nativeHz);
        _window.UpdateRefreshSelection(_refreshKnown, _is60Hz);
        _window.SetStatus(target + (current == target ? " Hz applied." : " Hz request unconfirmed."));
        UpdateMenuChecks();
    }

    public void ToggleSaver()
    {
        ToggleSaver(false);
    }

    void ToggleSaver(bool showShortcutIndicator)
    {
        if (!_saverActive && !Hp.SupportsProfiles) { _window.SetStatus(Hp.UnsupportedBoard); return; }
        if (_saverBusy) return;
        _saverBusy = true;
        bool wasActive = _saverActive;
        _window.SetStatus(_saverActive ? "Restoring your settings..." : "Applying Eco settings...");
        ThreadPool.QueueUserWorkItem(delegate
        {
            string message;
            bool active = _saverActive;
            try
            {
                if (active) message = DisengageSaver();
                else message = EngageSaver();
            }
            catch (Exception ex) { message = "Eco operation failed: " + ex.Message; }
            try
            {
                _ui.BeginInvoke((MethodInvoker)delegate
                {
                    _saverBusy = false;
                    _window.UpdateSaverToggle(_saverActive);
                    _window.UpdateRefreshSelection(_refreshKnown, _is60Hz);
                    _window.SetStatus(message);
                    UpdateMenuChecks();
                    if (showShortcutIndicator && _saverActive != wasActive)
                        _shortcutToast.ShowIndicator(ShortcutIcon.Eco);
                });
            }
            catch { _saverBusy = false; }
        });
    }

    string EngageSaver()
    {
        if (_saverActive) return "Eco is already on.";
        string oldPlan = PowerPlanHelper.GetActivePlan();
        int oldBrightness = -1, oldRefresh = -1;
        try { oldBrightness = BrightnessHelper.GetBrightness(); } catch { }
        try { oldRefresh = DisplayHelper.GetCurrentRefreshRate(); } catch { }
        _savedProfile = _profileRequested ? _profile : ThermalProfile.Balanced;
        string saverPlan = PowerPlanHelper.CreateSaverPlan(oldPlan);
        try { SaveRecoveryRecord(oldPlan, saverPlan, oldBrightness, oldRefresh); }
        catch { try { PowerPlanHelper.Delete(saverPlan); } catch { } throw; }
        bool hpCommandsTouched = false;
        try
        {
            PowerPlanHelper.Activate(saverPlan);
            List<string> notes = new List<string>();
            if (oldBrightness >= 0)
            {
                string error = BrightnessHelper.SetBrightness(30);
                if (error != null) { notes.Add("Brightness unchanged: " + error); oldBrightness = -1; SaveRecoveryRecord(oldPlan, saverPlan, oldBrightness, oldRefresh); }
            }
            else notes.Add("Built-in brightness control unavailable.");
            if (_can60Hz && !_is60Hz)
            {
                string error = DisplayHelper.SetRefreshRate(60);
                if (error != null) notes.Add("60 Hz unavailable: " + error);
                else _is60Hz = true;
                if (error != null) { oldRefresh = -1; SaveRecoveryRecord(oldPlan, saverPlan, oldBrightness, oldRefresh); }
            }
            else if (!_is60Hz) notes.Add("60 Hz mode not available at the current resolution.");

            hpCommandsTouched = true;
            string fanError = Hp.SetFanMax(false);
            if (fanError == null) { _maxFan = false; _fanRequested = true; }
            else notes.Add("HP Auto fan mode unavailable: " + fanError);
            string profileError = Hp.SetProfile(ThermalProfile.Quiet);
            if (profileError == null) { _profile = ThermalProfile.Quiet; _profileRequested = true; }
            else notes.Add("HP Quiet profile unavailable: " + profileError);

            _savedPlan = oldPlan;
            _saverPlan = saverPlan;
            _savedBrightness = oldBrightness;
            _savedRefresh = oldRefresh;
            _saverActive = true;

            return notes.Count == 0 ? "Eco is on." : "Eco is on with limits: " + String.Join(" ", notes.ToArray());
        }
        catch
        {
            string restoreError = RestoreRecord(oldPlan, saverPlan, oldBrightness, oldRefresh);
            if (restoreError == null)
            {
                _saverActive = false;
                if (hpCommandsTouched)
                {
                    if (Hp.SetFanMax(false) == null) { _maxFan = false; _fanRequested = true; }
                    if (Hp.SetProfile(_savedProfile) == null) { _profile = _savedProfile; _profileRequested = true; }
                }
                try { System.IO.File.Delete(_recoveryPath); } catch { }
            }
            else
            {
                _savedPlan = oldPlan; _saverPlan = saverPlan;
                _savedBrightness = oldBrightness; _savedRefresh = oldRefresh;
                _saverActive = true;
                throw new Exception("Saver setup failed and rollback also failed: " + restoreError);
            }
            throw;
        }
    }

    void RestoreSaverFromUi()
    {
        _window.SetStatus(DisengageSaver());
        _window.UpdateSaverToggle(_saverActive);
        _window.UpdateRefreshSelection(_refreshKnown, _is60Hz);
        UpdateMenuChecks();
    }

    string DisengageSaver()
    {
        if (!_saverActive) return "Eco is off.";
        string error = RestoreRecord(_savedPlan, _saverPlan, _savedBrightness, _savedRefresh);
        if (error != null) return "Restore incomplete: " + error;
        _saverActive = false;
        _saverPlan = null;
        _savedPlan = null;
        _savedBrightness = _savedRefresh = -1;
        try { System.IO.File.Delete(_recoveryPath); } catch { }
        string fanError = Hp.SetFanMax(false);
        string profileError = Hp.SetProfile(_savedProfile);
        if (fanError == null) { _maxFan = false; _fanRequested = true; }
        if (profileError == null) { _profile = _savedProfile; _profileRequested = true; }
        else _profileRequested = false;
        return fanError == null && profileError == null ?
            "Windows settings restored. HP fan and profile requests unconfirmed." :
            "Windows settings restored; HP fan or profile request failed.";
    }

    string RestoreRecord(string oldPlan, string saverPlan, int brightness, int refresh)
    {
        List<string> errors = new List<string>();
        if (brightness >= 0)
        {
            string error = BrightnessHelper.SetBrightness(brightness);
            if (error != null) errors.Add(error);
        }
        if (refresh > 1)
        {
            string error = DisplayHelper.SetRefreshRate(refresh);
            if (error != null) errors.Add(error);
            else { _is60Hz = refresh == 59 || refresh == 60; _refreshKnown = true; }
        }
        try { PowerPlanHelper.Activate(oldPlan); }
        catch (Exception ex) { errors.Add(ex.Message); }
        if (errors.Count == 0)
        {
            try { PowerPlanHelper.Delete(saverPlan); }
            catch (Exception ex) { errors.Add(ex.Message); }
        }
        return errors.Count == 0 ? null : String.Join(" ", errors.ToArray());
    }

    void SaveRecoveryRecord(string oldPlan, string saverPlan, int brightness, int refresh)
    {
        string temp = _recoveryPath + ".tmp";
        System.IO.File.WriteAllLines(temp, new string[] { oldPlan, saverPlan, brightness.ToString(), refresh.ToString(), _savedProfile.ToString() });
        if (System.IO.File.Exists(_recoveryPath)) System.IO.File.Replace(temp, _recoveryPath, null);
        else System.IO.File.Move(temp, _recoveryPath);
    }

    internal static ThermalProfile ReadSavedProfile(string[] values)
    {
        if (values.Length == 4) return ThermalProfile.Balanced;
        if (values.Length != 5) throw new Exception("Recovery record is incomplete.");
        ThermalProfile profile;
        if (!Enum.TryParse(values[4], out profile) || !Enum.IsDefined(typeof(ThermalProfile), profile))
            throw new Exception("Invalid saved thermal profile.");
        return profile;
    }

    void RecoverInterruptedSaver()
    {
        if (!System.IO.File.Exists(_recoveryPath)) return;
        try
        {
            string[] values = System.IO.File.ReadAllLines(_recoveryPath);
            _savedProfile = ReadSavedProfile(values);
            int brightness, refresh;
            if (!Int32.TryParse(values[2], out brightness) || !Int32.TryParse(values[3], out refresh))
                throw new Exception("Recovery record contains invalid display settings.");
            _savedPlan = values[0]; _saverPlan = values[1];
            _savedBrightness = brightness; _savedRefresh = refresh;
            string error = RestoreRecord(values[0], values[1], brightness, refresh);
            if (error != null) throw new Exception(error);
            string fanRecovery = Hp.SetFanMax(false);
            string profileRecovery = Hp.SetProfile(_savedProfile);
            if (fanRecovery == null) { _maxFan = false; _fanRequested = true; }
            if (profileRecovery == null) { _profile = _savedProfile; _profileRequested = true; }
            System.IO.File.Delete(_recoveryPath);
            _saverActive = false;
            _savedPlan = null; _saverPlan = null;
            _savedBrightness = _savedRefresh = -1;
            _window.SetStatus(fanRecovery == null && profileRecovery == null ?
                "Windows settings recovered. HP fan and profile requests unconfirmed." :
                "Recovered Windows settings; HP fan/profile recovery unconfirmed.");
            _window.UpdateRefreshSelection(_refreshKnown, _is60Hz);
        }
        catch (Exception ex)
        {
            _saverActive = _savedPlan != null;
            _window.UpdateSaverToggle(_saverActive);
            _window.SetStatus("Previous Eco session needs recovery: " + ex.Message);
        }
    }

    public void FlushMemory()
    {
        _window.SetStatus("Purging the standby memory list...");
        ThreadPool.QueueUserWorkItem(delegate
        {
            long before, total, after, totalAfter;
            bool gotBefore = NativeMem.TryGetMemory(out before, out total);
            int status;
            bool ok = false;
            string failure = null;
            try { ok = NativeMem.PurgeStandbyList(out status); }
            catch (Exception ex) { status = Int32.MinValue; failure = ex.Message; }
            Thread.Sleep(300);
            bool gotAfter = NativeMem.TryGetMemory(out after, out totalAfter);
            string result = !ok && unchecked((uint)status) == 0xC0000061U ?
                "Standby purge failed: missing Profile single process privilege. Admin access alone may not include it." :
                !ok ? "Standby purge failed" + (failure == null ? " (NTSTATUS 0x" + unchecked((uint)status).ToString("X8") + ")." : ": " + failure) :
                gotBefore && gotAfter ? "Standby purge succeeded; available RAM changed by " + (after - before) + " MB." : "Standby purge succeeded; RAM reading unavailable.";
            try { _ui.BeginInvoke((MethodInvoker)delegate { _window.SetStatus(result); _window.UpdateRam(); }); } catch { }
        });
    }

    void ShowError(string title, string error)
    {
        _window.SetStatus(error);
        MessageBox.Show(error + "\r\n\r\nYour BIOS may not support this control.", title,
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    void UpdateMenuChecks()
    {
        _saverItem.Enabled = Hp.SupportsProfiles || _saverActive;
        _saverItem.Checked = _saverActive;
        _saverItem.Text = _saverItem.Enabled ? "Eco" : "Eco (unsupported board)";
        _autoItem.Text = _fanRequested && !_maxFan ? "Auto (unconfirmed)" : "Auto";
        _maxItem.Text = _fanRequested && _maxFan ? "Max (unconfirmed)" : "Max";
        _balancedItem.Text = _profileRequested && _profile == ThermalProfile.Balanced ? "Default (unconfirmed)" : "Default";
        _performanceItem.Text = _profileRequested && _profile == ThermalProfile.Performance ? "Performance (unconfirmed)" : "Performance";
        _quietItem.Text = _profileRequested && _profile == ThermalProfile.Quiet ? "Quiet (unconfirmed)" : "Quiet";
        _autoItem.Checked = _fanRequested && !_maxFan;
        _maxItem.Checked = _fanRequested && _maxFan;
        _balancedItem.Checked = _profileRequested && _profile == ThermalProfile.Balanced;
        _performanceItem.Checked = _profileRequested && _profile == ThermalProfile.Performance;
        _quietItem.Checked = _profileRequested && _profile == ThermalProfile.Quiet;
        _sixtyHzItem.Checked = _refreshKnown && _is60Hz;
        _nativeHzItem.Checked = _refreshKnown && !_is60Hz && _nativeHz > 0;
    }

    void SetupOmenKeyWatcher()
    {
        try
        {
            ManagementScope scope = new ManagementScope(@"root\wmi");
            scope.Connect();
            // hpqBEvnt includes power events; EventID 29 is the OMEN key.
            _omenWatcher = new ManagementEventWatcher(scope, new EventQuery("SELECT * FROM hpqBEvnt WHERE EventID = 29"));
            _omenWatcher.EventArrived += delegate
            {
                bool control = (GetAsyncKeyState(VkControl) & unchecked((short)0x8000)) != 0;
                bool shift = (GetAsyncKeyState(VkShift) & unchecked((short)0x8000)) != 0;
                try
                {
                    _ui.BeginInvoke((MethodInvoker)delegate
                    {
                        if (control && shift) ToggleSaver(true);
                        else if (control) CycleProfileFromOmenShortcut();
                        else _window.ToggleWindow();
                    });
                }
                catch { }
            };
            _omenWatcher.Start();
        }
        catch { }
    }

    void Exit()
    {
        if (_saverBusy)
        {
            MessageBox.Show("Wait for Eco mode to finish before exiting.", "VictusDeck", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_saverActive)
        {
            RestoreSaverFromUi();
            if (_saverActive)
            {
                MessageBox.Show("Couldn't restore your power and display settings. Staying open so you can retry.",
                    "VictusDeck", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }
        if (_maxFan)
        {
            string error = Hp.SetFanMax(false);
            if (error != null)
            {
                ShowError("Auto fan request failed. Staying open so you can retry.", error);
                return;
            }
            _maxFan = false;
        }
        if (_omenWatcher != null) { try { _omenWatcher.Stop(); _omenWatcher.Dispose(); } catch { } }
        _window.CloseFromTray();
        _tray.Visible = false;
        _tray.Dispose();
        _trayIcon.Dispose();
        _shortcutToast.Dispose();
        ExitThread();
    }
}

static class Program
{
    [STAThread]
    static void Main()
    {
        bool created;
        using (Mutex mutex = new Mutex(true, "VictusDeckTray", out created))
        {
            if (!created) return;
            // Keep earlier builds from running alongside this one.
            bool legacyCreated;
            using (Mutex legacyMutex = new Mutex(true, "VictusControlTray", out legacyCreated))
            {
                if (!legacyCreated) return;
                Application.EnableVisualStyles();
                Application.Run(new TrayApp());
            }
        }
    }
}
