// ตัวติดตั้งและถอนการติดตั้ง : ลงเฉพาะผู้ใช้ปัจจุบัน จึงไม่ต้องใช้สิทธิ์ผู้ดูแลเครื่อง
// ตัวเลือก: /silent ไม่ถาม, /dir=<โฟลเดอร์>, /uninstall
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ติดตั้ง Scratch Debugging Learning Platform")]
[assembly: AssemblyProduct("Scratch Debugging Learning Platform")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

static class Setup
{
    const string Name = "Scratch Debugging Learning Platform", Exe = "ScratchDebugging.exe", Un = "Uninstall.exe", Version = "1.0.1";
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ScratchDebugging";
    // ชื่อใน resource → ตำแหน่งในโฟลเดอร์ติดตั้ง
    static readonly string[,] Files = {
        { "app", Exe }, { "core", "Microsoft.Web.WebView2.Core.dll" }, { "forms", "Microsoft.Web.WebView2.WinForms.dll" },
        { "x64", @"runtimes\win-x64\native\WebView2Loader.dll" }, { "x86", @"runtimes\win-x86\native\WebView2Loader.dll" }, { "license", "WebView2-LICENSE.txt" }
    };
    static bool silent;

    static string Default { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "ScratchDebugging"); } }
    static string Desktop { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + ".lnk"); } }
    static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk"); } }

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        string dir = Default; bool remove = false;
        foreach (string a in args)
        {
            if (a == "/silent") silent = true;
            else if (a == "/uninstall") remove = true;
            else if (a.StartsWith("/dir=")) dir = Path.GetFullPath(a.Substring(5));
        }
        try { return remove ? Uninstall() : Install(dir); }
        catch (Exception e)
        {
            if (silent) Console.Error.WriteLine(e); else MessageBox.Show("ทำรายการไม่สำเร็จ\n" + e.Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    static int Install(string dir)
    {
        bool desktop = true;
        if (!silent)
            using (Ask f = new Ask(Name, Version)) { if (f.ShowDialog() != DialogResult.OK) return 2; desktop = f.Desktop; }
        if (!CloseApp(dir)) return 2;
        for (int i = 0; i < Files.GetLength(0); i++)
        {
            string to = Path.Combine(dir, Files[i, 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Files[i, 0]))
            using (FileStream o = File.Create(to)) s.CopyTo(o);
        }
        string un = Path.Combine(dir, Un), self = Application.ExecutablePath, exe = Path.Combine(dir, Exe);
        if (!string.Equals(self, un, StringComparison.OrdinalIgnoreCase)) File.Copy(self, un, true);
        Shortcut(Menu, exe); if (desktop) Shortcut(Desktop, exe);
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Key))
        {
            k.SetValue("DisplayName", Name); k.SetValue("DisplayVersion", Version); k.SetValue("DisplayIcon", exe);
            k.SetValue("InstallLocation", dir); k.SetValue("UninstallString", "\"" + un + "\" /uninstall");
            k.SetValue("QuietUninstallString", "\"" + un + "\" /uninstall /silent");
            k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord); k.SetValue("EstimatedSize", 2048, RegistryValueKind.DWord);
        }
        if (!silent && MessageBox.Show("ติดตั้งเรียบร้อยแล้ว\nเปิดโปรแกรมเลยไหม", Name, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes) Process.Start(exe);
        return 0;
    }

    static int Uninstall()
    {
        string dir = Path.GetDirectoryName(Application.ExecutablePath);
        // ลบเฉพาะโฟลเดอร์ที่ติดตั้งโปรแกรมไว้จริง
        if (!File.Exists(Path.Combine(dir, Exe)) || !string.Equals(Path.GetFileName(Application.ExecutablePath), Un, StringComparison.OrdinalIgnoreCase)) throw new Exception("ไม่พบโปรแกรมที่ติดตั้งไว้");
        if (!silent && MessageBox.Show("ถอนการติดตั้งโปรแกรมนี้ใช่ไหม\nข้อมูลนักเรียนและคะแนนบนระบบออนไลน์จะไม่ถูกลบ", Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return 2;
        if (!CloseApp(dir)) return 2;
        File.Delete(Desktop); File.Delete(Menu);
        Registry.CurrentUser.DeleteSubKeyTree(Key, false);
        for (int i = 0; i < Files.GetLength(0); i++) File.Delete(Path.Combine(dir, Files[i, 1]));
        string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScratchDebugging", "Data");
        try { if (Directory.Exists(data)) Directory.Delete(data, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        if (!silent) MessageBox.Show("ถอนการติดตั้งเรียบร้อยแล้ว", Name);
        // ไฟล์นี้กำลังทำงานอยู่ ให้ cmd ลบตามหลัง โดยลบได้เฉพาะโฟลเดอร์ที่ว่างแล้ว
        string c = "/c ping -n 3 127.0.0.1 >nul & del \"" + Path.Combine(dir, Un) + "\" & rd \"" + dir + @"\runtimes\win-x64\native"" & rd """ + dir + @"\runtimes\win-x64"" & rd """ + dir + @"\runtimes\win-x86\native"" & rd """ + dir + @"\runtimes\win-x86"" & rd """ + dir + @"\runtimes"" & rd """ + dir + "\"";
        Process.Start(new ProcessStartInfo("cmd.exe", c) { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
        return 0;
    }

    // ปิดโปรแกรมที่เปิดค้างก่อนเขียนทับ เฉพาะตัวที่อยู่ในโฟลเดอร์ติดตั้งนี้
    static bool CloseApp(string dir)
    {
        foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe)))
        {
            string at; try { at = p.MainModule.FileName; } catch (Exception) { continue; }
            if (!string.Equals(at, Path.Combine(dir, Exe), StringComparison.OrdinalIgnoreCase)) continue;
            if (!silent && MessageBox.Show("โปรแกรมกำลังเปิดอยู่ ต้องปิดก่อน\nกดตกลงเพื่อปิดให้", Name, MessageBoxButtons.OKCancel) != DialogResult.OK) return false;
            p.CloseMainWindow(); if (!p.WaitForExit(8000)) throw new Exception("ปิดโปรแกรมไม่สำเร็จ กรุณาปิดเองแล้วลองใหม่");
            Thread.Sleep(1200);
        }
        return true;
    }

    static void Shortcut(string link, string exe)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic s = shell.CreateShortcut(link);
        s.TargetPath = exe; s.WorkingDirectory = Path.GetDirectoryName(exe); s.IconLocation = exe + ",0"; s.Description = "ฝึกหาและแก้จุดผิดของโปรแกรม"; s.Save();
    }
}

class Ask : Form
{
    readonly CheckBox box = new CheckBox();
    public bool Desktop { get { return box.Checked; } }
    public Ask(string name, string version)
    {
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
        Text = "ติดตั้งโปรแกรม"; Font = new Font("Leelawadee UI", 10f); ClientSize = new Size(480, 296); BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Panel head = new Panel { Bounds = new Rectangle(0, 0, 480, 100), BackColor = Color.FromArgb(18, 41, 92) };
        head.Controls.Add(new PictureBox { Bounds = new Rectangle(20, 18, 64, 64), SizeMode = PictureBoxSizeMode.Zoom, Image = new Icon(Icon, 64, 64).ToBitmap() });
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo")) ((PictureBox)head.Controls[0]).Image = new Bitmap(Image.FromStream(s));
        head.Controls.Add(new Label { Bounds = new Rectangle(98, 18, 370, 64), ForeColor = Color.White, Font = new Font("Leelawadee UI", 13f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft, Text = "Scratch Debugging\nLearning Platform" });
        Label info = new Label { Bounds = new Rectangle(20, 112, 440, 76), Text = "รุ่น " + version + "  ต้องต่ออินเทอร์เน็ตขณะใช้งาน\nข้อมูลเป็นชุดเดียวกับเว็บเสมอ\nสร้างด้วย Google Apps Script ไม่ใช่ผลิตภัณฑ์ของ Google" };
        box.Text = "สร้างไอคอนบนเดสก์ท็อป"; box.Checked = true; box.Bounds = new Rectangle(22, 194, 400, 28);
        Button ok = new Button { Text = "ติดตั้ง", DialogResult = DialogResult.OK, Bounds = new Rectangle(250, 240, 100, 38), BackColor = Color.FromArgb(242, 166, 0), FlatStyle = FlatStyle.Flat };
        Button no = new Button { Text = "ยกเลิก", DialogResult = DialogResult.Cancel, Bounds = new Rectangle(360, 240, 100, 38), FlatStyle = FlatStyle.Flat };
        Controls.AddRange(new Control[] { head, info, box, ok, no }); AcceptButton = ok; CancelButton = no;
    }
}
