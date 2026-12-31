// Scratch Debugging Learning Platform : โปรแกรมสำหรับ Windows
// เปิดระบบออนไลน์ในหน้าต่างของตัวเอง ข้อมูลทั้งหมดอยู่บนระบบออนไลน์ชุดเดียวกับเว็บ ไม่เก็บสำเนาไว้ในเครื่อง
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyTitle("Scratch Debugging Learning Platform")]
[assembly: AssemblyProduct("Scratch Debugging Learning Platform")]
[assembly: AssemblyVersion("1.0.1.0")]
[assembly: AssemblyFileVersion("1.0.1.0")]

static class Program
{
    public const string Title = "Scratch Debugging Learning Platform";
    public const string Url = "https://script.google.com/macros/s/AKfycbziPryHXZmUch5yj3Gh358LNHyz0FaWqQ1fvuZElsgh3nENoyfhHSNyqbMMF7B9vCl9tQ/exec";

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main()
    {
        bool first;
        using (new Mutex(true, "ScratchDebuggingLearningPlatform", out first))
        {
            if (!first) { ShowRunning(); return; }
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    // เปิดซ้ำ = พาหน้าต่างเดิมขึ้นมา
    static void ShowRunning()
    {
        Process me = Process.GetCurrentProcess();
        foreach (Process p in Process.GetProcessesByName(me.ProcessName))
            if (p.Id != me.Id && p.MainWindowHandle != IntPtr.Zero)
            {
                if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, 9);
                SetForegroundWindow(p.MainWindowHandle);
            }
    }

    public static void OpenBrowser(string url)
    {
        Uri u;
        if (!Uri.TryCreate(url, UriKind.Absolute, out u) || (u.Scheme != "https" && u.Scheme != "http")) return;
        try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); }
        catch (Exception) { MessageBox.Show("เปิดเบราว์เซอร์ไม่สำเร็จ\n" + url, Title); }
    }
}

class MainForm : Form
{
    static readonly Color Navy = Color.FromArgb(18, 41, 92);
    readonly WebView2 web = new WebView2();
    readonly Panel cover = new Panel();
    readonly Label message = new Label();
    readonly Button retry = new Button();
    readonly Label status = new Label();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    bool ready, loaded, checking;
    FormWindowState before;

    public MainForm()
    {
        Text = Program.Title;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor = Navy;
        Font = new Font("Leelawadee UI", 10f);
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        MinimumSize = new Size(420, 480);
        Size = new Size(Math.Min(1280, area.Width), Math.Min(860, area.Height));
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        Panel bar = new Panel { Dock = DockStyle.Bottom, Height = Font.Height + 12, BackColor = Navy };
        status.Dock = DockStyle.Fill; status.ForeColor = Color.White; status.TextAlign = ContentAlignment.MiddleLeft; status.Padding = new Padding(10, 0, 0, 0);
        Label keys = new Label { Dock = DockStyle.Right, AutoSize = false, Width = TextRenderer.MeasureText("F5 โหลดใหม่   F11 เต็มจอ", Font).Width + 16, ForeColor = Color.FromArgb(200, 215, 240), TextAlign = ContentAlignment.MiddleRight, Text = "F5 โหลดใหม่   F11 เต็มจอ", Padding = new Padding(0, 0, 8, 0) };
        bar.Controls.Add(status); bar.Controls.Add(keys);

        cover.Dock = DockStyle.Fill; cover.BackColor = Navy;
        message.ForeColor = Color.White; message.Font = new Font("Leelawadee UI", 14f); message.TextAlign = ContentAlignment.MiddleCenter; message.Text = "กำลังเปิดระบบ…";
        retry.Text = "ลองใหม่"; retry.Font = new Font("Leelawadee UI", 12f, FontStyle.Bold); retry.FlatStyle = FlatStyle.Flat; retry.BackColor = Color.FromArgb(242, 166, 0); retry.ForeColor = Navy; retry.FlatAppearance.BorderSize = 0; retry.Visible = false;
        retry.Click += delegate { Reload(); };
        cover.Controls.Add(message); cover.Controls.Add(retry);
        cover.Resize += delegate { Place(); };

        web.Dock = DockStyle.Fill;
        Controls.Add(cover); Controls.Add(web); Controls.Add(bar);
        cover.BringToFront();

        timer.Interval = 15000; timer.Tick += async delegate { await CheckNet(); };
        Load += async delegate { Place(); await Start(); };
        KeyDown += delegate(object s, KeyEventArgs e) { e.Handled = Shortcut(e.KeyCode); };
    }

    void Place()
    {
        int h = Font.Height;
        message.SetBounds(20, cover.Height / 2 - h * 5, Math.Max(100, cover.Width - 40), h * 6);
        retry.SetBounds(cover.Width / 2 - h * 4, cover.Height / 2 + h * 2, h * 8, (int)(h * 2.4));
    }

    async Task Start()
    {
        SetStatus(null);
        try
        {
            string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScratchDebugging", "Data");
            CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, data);
            await web.EnsureCoreWebView2Async(env);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            Cover("เครื่องนี้ยังไม่มี Microsoft Edge WebView2 Runtime\nกดปุ่มเพื่อเปิดหน้าดาวน์โหลดของ Microsoft ติดตั้งแล้วเปิดโปรแกรมใหม่", "ไปหน้าดาวน์โหลด");
            return;
        }
        catch (Exception ex) { Cover("เปิดโปรแกรมไม่สำเร็จ\n" + ex.Message, null); return; }

        CoreWebView2 c = web.CoreWebView2;
        c.Settings.AreDevToolsEnabled = false;
        c.Settings.IsPasswordAutosaveEnabled = false;   // เครื่องในห้องเรียนใช้ร่วมกัน จึงไม่จำรหัสผ่าน
        c.Settings.IsGeneralAutofillEnabled = false;
        c.Settings.IsStatusBarEnabled = false;
        c.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs e) { e.Handled = true; Program.OpenBrowser(e.Uri); };
        c.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs e)
        {
            if (!Own(e.Uri)) { e.Cancel = true; Program.OpenBrowser(e.Uri); }
        };
        c.NavigationCompleted += delegate(object s, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (e.WebErrorStatus == CoreWebView2WebErrorStatus.OperationCanceled) return;
            loaded = e.IsSuccess;
            if (loaded) cover.Visible = false; else Cover("เชื่อมต่อระบบไม่ได้\nตรวจสอบอินเทอร์เน็ต โปรแกรมจะลองใหม่ให้เองเมื่อกลับมาออนไลน์", "ลองใหม่");
        };
        web.KeyDown += delegate(object s, KeyEventArgs e) { e.Handled = Shortcut(e.KeyCode); };
        // ซ่อนแถบ "สร้างโดยผู้ใช้ Google Apps Script" ของหน้านอกสุด (แจ้งที่มาไว้ในหน้าติดตั้งและ README แทน)
        await c.AddScriptToExecuteOnDocumentCreatedAsync("if (window === top && location.host === 'script.google.com') { var s = new CSSStyleSheet(); s.replaceSync('#warning{display:none!important}'); document.adoptedStyleSheets = [s]; }");
        ready = true;
        c.Navigate(Program.Url);
        timer.Start();
        await CheckNet();
    }

    // หน้าที่เปิดในโปรแกรมได้ : ตัวระบบและหน้าเข้าสู่ระบบของ Google เท่านั้น นอกนั้นเปิดในเบราว์เซอร์
    static bool Own(string url)
    {
        Uri u;
        if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
        if (u.Scheme == "about" || u.Scheme == "blob") return true;
        return u.Scheme == "https" && (u.Host == "script.google.com" || u.Host == "accounts.google.com" || u.Host.EndsWith(".googleusercontent.com"));
    }

    void Cover(string text, string button)
    {
        message.Text = text; retry.Visible = button != null; if (button != null) retry.Text = button;
        cover.Visible = true; cover.BringToFront(); Place();
    }

    void Reload()
    {
        if (!ready) { Program.OpenBrowser("https://developer.microsoft.com/microsoft-edge/webview2/"); return; }
        if (!loaded) { Cover("กำลังเปิดระบบ…", null); web.CoreWebView2.Navigate(Program.Url); } else web.CoreWebView2.Reload();
    }

    bool Shortcut(Keys k)
    {
        if (k == Keys.F5) { if (ready) Reload(); return true; }
        if (k == Keys.F11 || (k == Keys.Escape && FormBorderStyle == FormBorderStyle.None))
        {
            bool full = FormBorderStyle != FormBorderStyle.None;
            if (full) { before = WindowState; WindowState = FormWindowState.Normal; FormBorderStyle = FormBorderStyle.None; WindowState = FormWindowState.Maximized; }
            else { FormBorderStyle = FormBorderStyle.Sizable; WindowState = before; }
            return true;
        }
        return false;
    }

    async Task CheckNet()
    {
        if (checking) return; checking = true;
        bool ok = await Task.Run((Func<bool>)Reach);
        checking = false;
        if (IsDisposed) return;
        SetStatus(ok);
        if (ok && !loaded && retry.Visible) Reload();
    }

    static bool Reach()
    {
        try
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            HttpWebRequest q = (HttpWebRequest)WebRequest.Create("https://script.google.com/");
            q.Method = "HEAD"; q.Timeout = 8000; q.AllowAutoRedirect = false;
            using (q.GetResponse()) return true;
        }
        catch (WebException e) { return e.Response != null; }
        catch (Exception) { return false; }
    }

    void SetStatus(bool? ok)
    {
        status.Text = ok == null ? "กำลังเชื่อมต่อ…" : ok.Value ? "● ออนไลน์  ใช้ข้อมูลชุดเดียวกับเว็บ" : "● ออฟไลน์  ยังบันทึกข้อมูลไม่ได้";
        status.ForeColor = ok == null ? Color.White : ok.Value ? Color.FromArgb(140, 230, 160) : Color.FromArgb(255, 190, 120);
    }
}
