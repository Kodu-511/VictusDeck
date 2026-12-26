using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;

// Read-only checks; no firmware or system-setting changes.
static class SmokeTests
{
    static int _checks;

    static void Equal(object expected, object actual, string description)
    {
        if (!Object.Equals(expected, actual))
            throw new Exception(description + ": expected " + expected + ", got " + actual);
        _checks++;
    }

    static object Call(Type type, string method, params object[] args)
    {
        return type.GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    }

    static long BatteryValue(object value, string field)
    {
        Dictionary<string, object> data = new Dictionary<string, object>();
        data[field] = value;
        return (long)Call(typeof(BatteryInfo), "LongValue", data, field);
    }

    static void RejectGuid(string value)
    {
        try { Call(typeof(PowerPlanHelper), "NormalizeGuid", value); }
        catch (TargetInvocationException ex)
        {
            if (ex.InnerException != null && ex.InnerException.Message == "Invalid power scheme GUID.")
            {
                _checks++;
                return;
            }
            throw;
        }
        throw new Exception("Invalid power-plan identifier was accepted: " + value);
    }

    [STAThread]
    static int Main()
    {
        try
        {
            Equal(-1L, Call(typeof(BatteryInfo), "LongValue", null, "ChargeRate"), "Missing battery class");
            Equal(-1L, BatteryValue(null, "ChargeRate"), "Missing rate");
            Equal(-3500L, BatteryValue(-3500, "DischargeRate"), "Signed discharge reading");
            Equal(42000L, BatteryValue(42000, "RemainingCapacity"), "Normal capacity");
            Equal(-1L, BatteryValue(UInt32.MaxValue, "DischargeRate"), "Unsigned unavailable rate");
            Equal(-1L, BatteryValue(Int32.MinValue, "ChargeRate"), "Signed unavailable rate");
            Equal(-1L, BatteryValue(UInt32.MaxValue, "DesignedCapacity"), "Unavailable design capacity");

            Equal(true, Hp.SupportsBoard("HP", "8BB1"), "Victus 15 board");
            Equal(true, Hp.SupportsBoard("HP", " 88f9 "), "Victus 16 board");
            Equal(false, Hp.SupportsBoard("HP", "1234"), "Unknown board");
            Equal(false, Hp.SupportsBoard("HP", null), "Missing board");
            Equal(false, Hp.SupportsBoard("Other", "8BB1"), "Different manufacturer");
            Equal(ThermalProfile.Balanced, TrayApp.ReadSavedProfile(new string[4]), "Legacy Eco recovery");
            foreach (ThermalProfile profile in Enum.GetValues(typeof(ThermalProfile)))
            {
                string[] record = new string[5];
                record[4] = profile.ToString();
                Equal(profile, TrayApp.ReadSavedProfile(record), "Eco recovery for " + profile);
            }

            const string guid = "01234567-89ab-cdef-0123-456789abcdef";
            Equal(guid, Call(typeof(PowerPlanHelper), "NormalizeGuid", guid.ToUpperInvariant()), "GUID normalization");
            Equal(guid, Call(typeof(PowerPlanHelper), "FindGuid", "Power Scheme: " + guid + " (example)"), "Power-plan output parsing");
            RejectGuid(null);
            RejectGuid("not-a-guid");
            RejectGuid(guid + " /delete");

            using (Icon icon = VictusDeckTrayIcon.Create())
            using (Bitmap bitmap = icon.ToBitmap())
            {
                Equal(32, bitmap.Width, "Tray icon width");
                Equal(32, bitmap.Height, "Tray icon height");
            }

            long available, total;
            if (!NativeMem.TryGetMemory(out available, out total) || total <= 0 || available < 0 || available > total)
                throw new Exception("Windows memory readings are unavailable or inconsistent.");
            _checks++;

            Console.WriteLine("Passed " + _checks + " read-only smoke checks.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
}
