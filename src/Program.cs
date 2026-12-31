using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly: AssemblyTitle("MonitorSwitch")]
[assembly: AssemblyProduct("MonitorSwitch")]
[assembly: AssemblyDescription("Switch between display setups with one click")]
[assembly: AssemblyCompany("alejandrodeveloper7")]
[assembly: AssemblyCopyright("Copyright (c) 2026 alejandrodeveloper7")]
[assembly: AssemblyVersion("1.1.0.0")]        // the version of the release: also in app.manifest and release-notes/
[assembly: AssemblyFileVersion("1.1.0.0")]
[assembly: ComVisible(false)]

static class Program
{
    public static string LogPath
    {
        get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "MonitorSwitch-error.txt"); }
    }

    public static void Log(Exception ex)
    {
        try { File.AppendAllText(LogPath, DateTime.Now + "\r\n" + ex + "\r\n\r\n"); } catch { }
    }

    static void Fatal(Exception ex)
    {
        Log(ex);
        MessageBox.Show(T.Get("failed", ex.Message, LogPath), "MonitorSwitch", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    [STAThread]
    static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (s, e) => Fatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (s, e) => { var ex = e.ExceptionObject as Exception; if (ex != null) Fatal(ex); };
        try { Run(); } catch (Exception ex) { Fatal(ex); }
    }

    static void Run()
    {
        try { Native.SetProcessDPIAware(); } catch { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
