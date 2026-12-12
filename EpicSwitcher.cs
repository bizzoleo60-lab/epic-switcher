// Epic Switcher - cambio account rapido per il nuovo Epic Games Launcher
// Compatibile con il compilatore C# integrato in Windows (.NET Framework 4.x)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Text;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Epic Switcher")]
[assembly: System.Reflection.AssemblyProduct("Epic Switcher")]
[assembly: System.Reflection.AssemblyVersion("3.2.0.0")]

namespace EpicSwitcher
{
    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) UI.Scale = g.DpiX / 96f;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool created;
            using (var mutex = new Mutex(true, "EpicSwitcher_SingleInstance", out created))
            {
                if (!created) return;
                Application.Run(new MainForm());
            }
        }
    }

    // ===================================================================
    //  Stile
    // ===================================================================
    static class UI
    {
        public static float Scale = 1f;
        public static readonly Color Bg = Hex("#0B0D12");
        public static readonly Color Surface = Hex("#10131A");
        public static readonly Color Card = Hex("#161A23");
        public static readonly Color CardHover = Hex("#1D2230");
        public static readonly Color Border = Hex("#262B38");
        public static readonly Color Text = Hex("#ECEFF5");
        public static readonly Color Muted = Hex("#8B93A7");
        public static readonly Color Accent1 = Hex("#7C5CFF");
        public static readonly Color Accent2 = Hex("#22D3EE");
        public static readonly Color Green = Hex("#34D399");
        public static readonly Color Danger = Hex("#F87171");

        static readonly string[][] Pairs = new string[][] {
            new [] { "#7C5CFF", "#22D3EE" }, new [] { "#F472B6", "#FB923C" },
            new [] { "#34D399", "#3B82F6" }, new [] { "#FBBF24", "#EF4444" },
            new [] { "#A78BFA", "#EC4899" }, new [] { "#22D3EE", "#10B981" },
            new [] { "#60A5FA", "#A78BFA" }, new [] { "#F97316", "#EAB308" }
        };

        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();

        public static Color Hex(string h) { return ColorTranslator.FromHtml(h); }
        public static int S(int v) { return (int)Math.Round(v * Scale); }
        public static float Sf(float v) { return v * Scale; }

        public static Color Mix(Color a, Color b, float t)
        {
            if (t < 0) t = 0; if (t > 1) t = 1;
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static Font F(float size, bool semibold)
        {
            string key = size.ToString() + (semibold ? "s" : "r");
            Font f;
            if (!fonts.TryGetValue(key, out f))
            {
                try { f = new Font(semibold ? "Segoe UI Semibold" : "Segoe UI", size, FontStyle.Regular); }
                catch { f = new Font(FontFamily.GenericSansSerif, size, semibold ? FontStyle.Bold : FontStyle.Regular); }
                fonts[key] = f;
            }
            return f;
        }

        public static Color[] AvatarColors(string name)
        {
            int h = 0;
            foreach (char c in name.ToLowerInvariant()) h = unchecked(h * 31 + c);
            var p = Pairs[Math.Abs(h % Pairs.Length)];
            return new[] { Hex(p[0]), Hex(p[1]) };
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = rad * 2;
            if (d > r.Height) d = r.Height;
            if (d > r.Width) d = r.Width;
            if (d < 1) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Hq(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        public static StringFormat Center()
        {
            var sf = new StringFormat();
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;
            sf.Trimming = StringTrimming.EllipsisCharacter;
            sf.FormatFlags = StringFormatFlags.NoWrap;
            return sf;
        }

        // ---- Win32 ----
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr h, string app, string id);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);

        public static void ModernWindow(IntPtr hwnd)
        {
            try
            {
                int v = 1; DwmSetWindowAttribute(hwnd, 20, ref v, 4);      // dark mode
                int c = 2; DwmSetWindowAttribute(hwnd, 33, ref c, 4);      // angoli arrotondati (Win11)
            }
            catch { }
        }

        // Comparsa morbida: dissolvenza + leggero scivolamento verso l'alto
        public static void FadeIn(Form f, int slide)
        {
            int finalTop = f.Top;
            int offset = S(slide);
            f.Top = finalTop + offset;
            var sw = Stopwatch.StartNew();
            var t = new System.Windows.Forms.Timer();
            t.Interval = 15;
            t.Tick += delegate
            {
                double p = sw.Elapsed.TotalMilliseconds / 260.0;
                if (p >= 1 || f.IsDisposed)
                {
                    t.Stop(); t.Dispose();
                    if (!f.IsDisposed) { f.Opacity = 1; f.Top = finalTop; }
                    return;
                }
                double e = 1 - Math.Pow(1 - p, 3);
                f.Opacity = e;
                f.Top = finalTop + (int)(offset * (1 - e));
            };
            t.Start();
        }

        public static void Blob(Graphics g, float cx, float cy, float w, float h, Color c, float minX, float maxX)
        {
            if (cx - w / 2 < minX) cx = minX + w / 2;
            if (cx + w / 2 > maxX) cx = maxX - w / 2;
            var rect = new RectangleF(cx - w / 2, cy - h / 2, w, h);
            if (rect.Width < 2 || rect.Height < 2) return;
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(rect);
                using (var pb = new PathGradientBrush(path))
                {
                    pb.CenterColor = c;
                    pb.SurroundColors = new[] { Color.FromArgb(0, c) };
                    g.FillEllipse(pb, rect);
                }
            }
        }

        public static ColorBlend ShineBlend(int alpha)
        {
            var cb = new ColorBlend(3);
            cb.Colors = new[] { Color.FromArgb(0, Color.White), Color.FromArgb(alpha, Color.White), Color.FromArgb(0, Color.White) };
            cb.Positions = new[] { 0f, 0.5f, 1f };
            return cb;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern uint PrivateExtractIcons(string file, int index, int cx, int cy, IntPtr[] icons, uint[] ids, uint n, uint flags);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        // Icona ad alta risoluzione presa dall'eseguibile installato sul PC
        public static Bitmap ExeIcon(string path, int size)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                var h = new IntPtr[1];
                var ids = new uint[1];
                if (PrivateExtractIcons(path, 0, size, size, h, ids, 1, 0) > 0 && h[0] != IntPtr.Zero)
                {
                    try { using (var ic = Icon.FromHandle(h[0])) return ic.ToBitmap(); }
                    finally { DestroyIcon(h[0]); }
                }
            }
            catch { }
            try { using (var ic = Icon.ExtractAssociatedIcon(path)) return ic.ToBitmap(); } catch { }
            return null;
        }

        // Logo generico "controller" per la scheda Xbox Cloud (disegno originale)
        public static Bitmap GamepadLogo(int size)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(2, 2, size - 4, size - 4);
                using (var b = new LinearGradientBrush(r, Hex("#22C55E"), Hex("#15803D"), 120f)) g.FillEllipse(b, r);
                using (var b = new LinearGradientBrush(r, Color.FromArgb(60, Color.White), Color.FromArgb(0, Color.White), 90f))
                    g.FillEllipse(b, size * 0.14f, size * 0.05f, size * 0.72f, size * 0.45f);
                float u = size / 100f;
                using (var body = new GraphicsPath(FillMode.Winding))
                {
                    body.AddEllipse(18 * u, 34 * u, 30 * u, 40 * u);
                    body.AddEllipse(52 * u, 34 * u, 30 * u, 40 * u);
                    body.AddRectangle(new RectangleF(30 * u, 36 * u, 40 * u, 24 * u));
                    using (var br = new SolidBrush(Color.White))
                    using (var reg = new Region(body))
                        g.FillRegion(br, reg);
                }
                using (var dark = new SolidBrush(Hex("#166534")))
                {
                    g.FillRectangle(dark, 27 * u, 45 * u, 12 * u, 3.6f * u);   // croce direzionale
                    g.FillRectangle(dark, 31.2f * u, 40.8f * u, 3.6f * u, 12 * u);
                    float d = 5 * u;
                    g.FillEllipse(dark, 64 * u - d / 2, 41 * u - d / 2, d, d);   // tasti
                    g.FillEllipse(dark, 64 * u - d / 2, 53 * u - d / 2, d, d);
                    g.FillEllipse(dark, 58 * u - d / 2, 47 * u - d / 2, d, d);
                    g.FillEllipse(dark, 70 * u - d / 2, 47 * u - d / 2, d, d);
                }
            }
            return bmp;
        }

        // Logo generico "busta" per la scheda Gmail (disegno originale)
        public static Bitmap MailLogo(int size)
        {
            var bmp = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(2, 2, size - 4, size - 4);
                using (var b = new LinearGradientBrush(r, Hex("#F87171"), Hex("#B91C1C"), 120f)) g.FillEllipse(b, r);
                using (var b = new LinearGradientBrush(r, Color.FromArgb(60, Color.White), Color.FromArgb(0, Color.White), 90f))
                    g.FillEllipse(b, size * 0.14f, size * 0.05f, size * 0.72f, size * 0.45f);
                float u = size / 100f;
                var env = new RectangleF(24 * u, 32 * u, 52 * u, 36 * u);
                using (var path = Round(env, 5 * u))
                using (var b = new SolidBrush(Color.White))
                    g.FillPath(b, path);
                using (var p = new Pen(Hex("#B91C1C"), 4 * u))
                {
                    p.LineJoin = LineJoin.Round; p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLines(p, new[] { new PointF(28 * u, 37 * u), new PointF(50 * u, 54 * u), new PointF(72 * u, 37 * u) });
                }
            }
            return bmp;
        }

        public static void DragWindow(Form f)
        {
            ReleaseCapture();
            SendMessage(f.Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
        }
    }

    // ===================================================================
    //  Logica: salvataggio e scambio dei file di login
    // ===================================================================
    class AccountInfo
    {
        public string Name;
        public DateTime Saved;
    }

    class Core
    {
        public readonly string Root, AccDir, ActiveFile, CfgFile, OrderFile;
        public readonly string Mode, DataDir, LauncherDir;
        public readonly string[] Items;
        public string LauncherExe;
        const string RegPath = @"Software\Epic Games\Unreal Engine\Identifiers";
        const StringComparison OIC = StringComparison.OrdinalIgnoreCase;

        public Core()
        {
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            Root = Path.Combine(roaming, "Epic Switcher");
            AccDir = Path.Combine(Root, "accounts");
            ActiveFile = Path.Combine(Root, "active.txt");
            CfgFile = Path.Combine(Root, "launcher.txt");
            OrderFile = Path.Combine(Root, "order.txt");
            Directory.CreateDirectory(AccDir);

            string newData = Path.Combine(local, "com.epicgames.eglv2");
            if (Directory.Exists(newData))
            {
                Mode = "new";
                DataDir = newData;
                LauncherDir = Path.Combine(local, @"Epic Games\Launcher");
                Items = new[] {
                    "auth",
                    @"EBWebView\Default\Network",
                    @"EBWebView\Default\Local Storage",
                    @"EBWebView\Default\Session Storage"
                };
            }
            else
            {
                Mode = "legacy";
                DataDir = Path.Combine(local, @"EpicGamesLauncher\Saved");
                LauncherDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Epic Games\Launcher");
                Items = new[] {
                    @"Config\WindowsEditor\GameUserSettings.ini",
                    @"Config\Windows\GameUserSettings.ini"
                };
            }
            try
            {
                if (File.Exists(CfgFile))
                {
                    string s = File.ReadAllText(CfgFile).Trim();
                    if (File.Exists(s)) LauncherExe = s;
                }
            }
            catch { }
        }

        public string ModeLabel { get { return Mode == "new" ? "Nuovo launcher" : "Launcher legacy"; } }

        // --- diagnostica: registro di cosa fa lo switch (solo nomi e dimensioni) ---
        public static string LogPath { get { return Path.Combine(Application.StartupPath, "switch-log.txt"); } }
        public static void Log(string line)
        {
            try { File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss") + "  " + line + Environment.NewLine); } catch { }
        }
        static string Measure(string full, string label)
        {
            try
            {
                if (File.Exists(full)) return label + "=1f/" + new FileInfo(full).Length + "B";
                if (!Directory.Exists(full)) return label + "=MANCANTE";
                long n = 0, b = 0;
                foreach (var f in Directory.GetFiles(full, "*", SearchOption.AllDirectories)) { n++; b += new FileInfo(f).Length; }
                return label + "=" + n + "f/" + b + "B";
            }
            catch (Exception ex) { return label + "=ERR:" + ex.GetType().Name; }
        }
        public void LogState(string tag, string storedName)
        {
            var sb = new System.Text.StringBuilder(tag + "  ");
            foreach (var rel in Items) sb.Append("[live " + Measure(Path.Combine(DataDir, rel), rel) + "] ");
            if (storedName != null)
                foreach (var rel in Items) sb.Append("[salv " + Measure(Path.Combine(AccDir, storedName, rel), rel) + "] ");
            Log(sb.ToString());
        }

        public string Active
        {
            get { try { return File.Exists(ActiveFile) ? File.ReadAllText(ActiveFile).Trim() : ""; } catch { return ""; } }
            set { File.WriteAllText(ActiveFile, value ?? ""); }
        }

        public List<AccountInfo> GetAccounts()
        {
            var list = new List<AccountInfo>();
            foreach (var d in new DirectoryInfo(AccDir).GetDirectories())
            {
                if (d.Name.EndsWith(".tmp", OIC)) continue;
                var meta = Path.Combine(d.FullName, "_saved.txt");
                var a = new AccountInfo();
                a.Name = d.Name;
                a.Saved = File.Exists(meta) ? File.GetLastWriteTime(meta) : d.LastWriteTime;
                list.Add(a);
            }
            var order = LoadOrder();
            return list
                .OrderBy(x => { int i = order.FindIndex(o => string.Equals(o, x.Name, OIC)); return i < 0 ? int.MaxValue : i; })
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        List<string> LoadOrder()
        {
            try
            {
                if (File.Exists(OrderFile))
                    return File.ReadAllLines(OrderFile).Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            }
            catch { }
            return new List<string>();
        }

        public void SaveOrder(IEnumerable<string> names)
        {
            try { File.WriteAllLines(OrderFile, names.ToArray()); } catch { }
        }

        public bool Exists(string name) { return Directory.Exists(Path.Combine(AccDir, name)); }

        public static string CleanName(string s)
        {
            if (s == null) return "";
            var bad = Path.GetInvalidFileNameChars();
            var chars = s.Trim().Where(c => !bad.Contains(c)).ToArray();
            return new string(chars).Trim().TrimEnd('.');
        }

        // ---------- launcher ----------
        public string FindLauncherExe()
        {
            if (!string.IsNullOrEmpty(LauncherExe) && File.Exists(LauncherExe)) return LauncherExe;
            if (!Directory.Exists(LauncherDir)) return null;
            var found = new List<string>();
            try { found.AddRange(Directory.GetFiles(LauncherDir, "*.exe", SearchOption.AllDirectories)); } catch { }
            var best = found
                .Where(f => !System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f), "Migrate|Uninst|Update|Crash|Helper|Setup|WebView|Prereq", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                .OrderBy(f => Path.GetFileName(f).StartsWith("EpicGamesLauncher", OIC) ? 0 : (Path.GetFileName(f).IndexOf("Epic", OIC) >= 0 ? 1 : 2))
                .ThenBy(f => f.Length)
                .FirstOrDefault();
            if (best != null) LauncherExe = best;
            return best;
        }

        public void RememberLauncher(string exe)
        {
            LauncherExe = exe;
            try { File.WriteAllText(CfgFile, exe); } catch { }
        }

        public bool StopEpic()
        {
            Log("StopEpic: Mode=" + Mode + "  DataDir=" + DataDir);
            var dirs = new List<string> { LauncherDir };
            if (!string.IsNullOrEmpty(LauncherExe)) dirs.Add(Path.GetDirectoryName(LauncherExe));
            for (int i = 0; i < 30; i++)
            {
                var ids = new List<int>();
                try
                {
                    using (var s = new ManagementObjectSearcher("SELECT ProcessId, Name, ExecutablePath, CommandLine FROM Win32_Process"))
                    {
                        foreach (ManagementObject o in s.Get())
                        {
                            string name = (o["Name"] as string) ?? "";
                            string path = o["ExecutablePath"] as string;
                            string cmd = o["CommandLine"] as string;
                            bool hit = name.StartsWith("EpicGamesLauncher", OIC)
                                    || name.StartsWith("EpicWebHelper", OIC)
                                    || (name.Equals("msedgewebview2.exe", OIC) && cmd != null && cmd.IndexOf("eglv2", OIC) >= 0);
                            if (!hit && path != null)
                                foreach (var d in dirs)
                                    if (!string.IsNullOrEmpty(d) && path.StartsWith(d.TrimEnd('\\') + "\\", OIC)) hit = true;
                            if (hit) ids.Add(Convert.ToInt32(o["ProcessId"]));
                            o.Dispose();
                        }
                    }
                }
                catch { }
                if (ids.Count == 0) { Log("StopEpic: nessun processo (giro " + i + ")"); Thread.Sleep(i > 0 ? 700 : 250); return true; }
                Log("StopEpic: chiudo " + ids.Count + " processi (giro " + i + ")");
                foreach (int id in ids)
                {
                    try { using (var p = Process.GetProcessById(id)) p.Kill(); } catch { }
                }
                Thread.Sleep(400);
            }
            Log("StopEpic: FALLITO, processi ancora attivi");
            return false;
        }

        // ---------- giochi aperti con l'account vecchio ----------
        static readonly string[] FortniteExes = {
            "FortniteClient-Win64-Shipping", "FortniteClient-Win64-Shipping_EAC", "FortniteClient-Win64-Shipping_BE",
            "FortniteClient-Win64-Shipping_EAC_EOS", "FortniteLauncher"
        };

        // Cartelle dei giochi installati con Epic (dai manifest del launcher, se presenti)
        static List<string> GameDirs()
        {
            var dirs = new List<string>();
            try
            {
                string man = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests");
                if (Directory.Exists(man))
                {
                    foreach (var f in Directory.GetFiles(man, "*.item"))
                    {
                        var mt = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(f), "\"InstallLocation\"\\s*:\\s*\"(.*?)\"");
                        if (mt.Success)
                        {
                            string d = mt.Groups[1].Value.Replace("\\\\", "\\").TrimEnd('\\');
                            if (d.Length > 3 && Directory.Exists(d)) dirs.Add(d + "\\");
                        }
                    }
                }
            }
            catch { }
            return dirs;
        }

        public List<KeyValuePair<int, string>> RunningGames()
        {
            var res = new List<KeyValuePair<int, string>>();
            var dirs = GameDirs();
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT ProcessId, Name, ExecutablePath FROM Win32_Process"))
                {
                    foreach (ManagementObject o in s.Get())
                    {
                        string name = Path.GetFileNameWithoutExtension((o["Name"] as string) ?? "");
                        string path = o["ExecutablePath"] as string;
                        int pid = Convert.ToInt32(o["ProcessId"]);
                        o.Dispose();
                        if (FortniteExes.Any(x => x.Equals(name, OIC)) ||
                            (path != null && dirs.Any(d => path.StartsWith(d, OIC))))
                            res.Add(new KeyValuePair<int, string>(pid, name));   // nome dell'eseguibile
                    }
                }
            }
            catch { }
            return res;
        }

        public static string GameDisplayName(string exe)
        {
            return FortniteExes.Any(x => x.Equals(exe, OIC)) ? "Fortnite" : exe;
        }

        // Componenti anti-cheat e launcher del gioco: NON vanno mai chiusi a forza,
        // altrimenti il servizio Easy Anti-Cheat resta bloccato (errore 30005 / 1072).
        static bool IsHelper(string exe)
        {
            return exe.IndexOf("_EAC", OIC) >= 0 || exe.IndexOf("_BE", OIC) >= 0 ||
                   exe.IndexOf("EasyAntiCheat", OIC) >= 0 || exe.IndexOf("BEService", OIC) >= 0 ||
                   exe.Equals("FortniteLauncher", OIC);
        }

        static bool WaitUntil(Func<bool> done, int ms)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms)
            {
                if (done()) return true;
                Thread.Sleep(500);
            }
            return done();
        }

        public bool StopGames()
        {
            // 1. chiusura normale, come premere la X del gioco
            foreach (var gm in RunningGames())
            {
                if (IsHelper(gm.Value)) continue;
                try { using (var p = Process.GetProcessById(gm.Key)) p.CloseMainWindow(); } catch { }
            }
            WaitUntil(() => RunningGames().All(gm => IsHelper(gm.Value)), 15000);

            // 2. se il gioco non risponde, chiude di forza SOLO il gioco (mai l'anti-cheat)
            foreach (var gm in RunningGames())
            {
                if (IsHelper(gm.Value)) continue;
                try { using (var p = Process.GetProcessById(gm.Key)) p.Kill(); } catch { }
            }

            // 3. aspetta che l'anti-cheat si chiuda da solo e liberi il servizio
            bool ok = WaitUntil(() => RunningGames().Count == 0, 30000);
            Thread.Sleep(3000);
            return ok;
        }

        public void StartLauncher()
        {
            if (string.IsNullOrEmpty(LauncherExe) || !File.Exists(LauncherExe)) return;
            var psi = new ProcessStartInfo(LauncherExe);
            psi.UseShellExecute = true;
            psi.WorkingDirectory = Path.GetDirectoryName(LauncherExe);
            Process.Start(psi);
        }

        // ---------- file ----------
        static void CopyAny(string src, string dst)
        {
            if (Directory.Exists(src))
            {
                Directory.CreateDirectory(dst);
                foreach (var f in Directory.GetFiles(src))
                {
                    try { File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true); }
                    catch (IOException) { } // file di lock della cache web: si possono saltare
                }
                foreach (var d in Directory.GetDirectories(src))
                    CopyAny(d, Path.Combine(dst, Path.GetFileName(d)));
            }
            else if (File.Exists(src))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.Copy(src, dst, true);
            }
        }

        // Dopo che il launcher si chiude, Windows puo' tenere bloccati i suoi file
        // per qualche istante: riprova invece di arrendersi in silenzio.
        static void CopyRetry(string src, string dst)
        {
            for (int i = 0; ; i++)
            {
                try { File.Copy(src, dst, true); return; }
                catch (IOException) { if (i >= 20) throw; Thread.Sleep(150); }
                catch (UnauthorizedAccessException)
                {
                    if (i >= 20) throw;
                    try { File.SetAttributes(dst, FileAttributes.Normal); } catch { }
                    Thread.Sleep(150);
                }
            }
        }

        static bool FileEqual(string a, string b)
        {
            var fa = new FileInfo(a); var fb = new FileInfo(b);
            return fb.Exists && fa.Length == fb.Length && fa.LastWriteTimeUtc == fb.LastWriteTimeUtc;
        }

        // Rende dst identico a src scrivendo SOLO i file diversi (copia veloce).
        static void Mirror(string src, string dst)
        {
            if (File.Exists(src))
            {
                if (Directory.Exists(dst)) DeleteAny(dst);
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                if (!FileEqual(src, dst)) CopyRetry(src, dst);
                return;
            }
            if (!Directory.Exists(src)) { if (Directory.Exists(dst) || File.Exists(dst)) DeleteAny(dst); return; }
            if (File.Exists(dst)) DeleteAny(dst);
            Directory.CreateDirectory(dst);

            var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in Directory.GetFiles(src))
            {
                string name = Path.GetFileName(f);
                keep.Add(name);
                string d = Path.Combine(dst, name);
                if (!FileEqual(f, d)) CopyRetry(f, d);
            }
            foreach (var f in Directory.GetFiles(dst))
                if (!keep.Contains(Path.GetFileName(f)))
                    try { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); } catch { }

            var keepD = new HashSet<string>(Directory.GetDirectories(src).Select(Path.GetFileName), StringComparer.OrdinalIgnoreCase);
            foreach (var d in Directory.GetDirectories(dst))
                if (!keepD.Contains(Path.GetFileName(d))) DeleteAny(d);
            foreach (var d in Directory.GetDirectories(src))
                Mirror(d, Path.Combine(dst, Path.GetFileName(d)));
        }

        static void DeleteAny(string p)
        {
            if (Directory.Exists(p))
            {
                foreach (var f in Directory.GetFiles(p, "*", SearchOption.AllDirectories))
                    try { File.SetAttributes(f, FileAttributes.Normal); } catch { }
                Directory.Delete(p, true);
            }
            else if (File.Exists(p))
            {
                File.SetAttributes(p, FileAttributes.Normal);
                File.Delete(p);
            }
        }

        public void Save(string name)
        {
            string dest = Path.Combine(AccDir, name);
            string tmp = dest + ".tmp";
            DeleteAny(tmp);
            Directory.CreateDirectory(tmp);
            int n = 0;
            foreach (var rel in Items)
            {
                string src = Path.Combine(DataDir, rel);
                if (Directory.Exists(src) || File.Exists(src)) { CopyAny(src, Path.Combine(tmp, rel)); n++; }
            }
            if (n == 0)
            {
                DeleteAny(tmp);
                throw new Exception("Non trovo nessun login nel launcher.\nAccedi prima con l'account (spunta \"Ricordami\") e poi salvalo.");
            }
            File.WriteAllText(Path.Combine(tmp, "_saved.txt"), Mode + " " + DateTime.Now.ToString("s"));
            if (Mode == "legacy")
            {
                try
                {
                    using (var k = Registry.CurrentUser.OpenSubKey(RegPath))
                    {
                        var id = k == null ? null : k.GetValue("AccountId") as string;
                        if (!string.IsNullOrEmpty(id)) File.WriteAllText(Path.Combine(tmp, "_accountid.txt"), id);
                    }
                }
                catch { }
            }
            DeleteAny(dest);
            Directory.Move(tmp, dest);
        }

        public void Clear()
        {
            foreach (var rel in Items) DeleteAny(Path.Combine(DataDir, rel));
        }

        public void Restore(string name)
        {
            string acc = Path.Combine(AccDir, name);
            LogState("Restore PRIMA (-> " + name + ")", name);
            foreach (var rel in Items)
            {
                try { Mirror(Path.Combine(acc, rel), Path.Combine(DataDir, rel)); }
                catch (Exception ex) { Log("Restore ERRORE su " + rel + ": " + ex.GetType().Name + " " + ex.Message); throw; }
            }
            LogState("Restore DOPO (-> " + name + ")", null);
            string idFile = Path.Combine(acc, "_accountid.txt");
            if (Mode == "legacy" && File.Exists(idFile))
            {
                try
                {
                    using (var k = Registry.CurrentUser.CreateSubKey(RegPath))
                        k.SetValue("AccountId", File.ReadAllText(idFile).Trim());
                }
                catch { }
            }
        }

        // I token si rinnovano: prima di cambiare aggiorna la copia dell'account attivo
        public void SaveActiveIfAny()
        {
            string a = Active;
            if (string.IsNullOrEmpty(a) || !Exists(a)) return;
            try
            {
                string dest = Path.Combine(AccDir, a);
                Log("SaveActiveIfAny: aggiorno la copia di '" + a + "'");
                foreach (var rel in Items)
                    Mirror(Path.Combine(DataDir, rel), Path.Combine(dest, rel));
                File.WriteAllText(Path.Combine(dest, "_saved.txt"), Mode + " " + DateTime.Now.ToString("s"));
            }
            catch { }
        }

        public void Rename(string oldName, string newName)
        {
            Directory.Move(Path.Combine(AccDir, oldName), Path.Combine(AccDir, newName));
            if (Active == oldName) Active = newName;
            var order = LoadOrder();
            int i = order.FindIndex(o => string.Equals(o, oldName, OIC));
            if (i >= 0) { order[i] = newName; SaveOrder(order); }
        }

        public void Delete(string name)
        {
            DeleteAny(Path.Combine(AccDir, name));
            if (Active == name) Active = "";
        }
    }

    // ===================================================================
    //  Notifiche WhatsApp via CallMeBot
    // ===================================================================
    static class WhatsAppNotifier
    {
        static string CfgPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Epic Switcher", "whatsapp.txt");
            }
        }

        public static bool IsConfigured
        {
            get
            {
                string phone, apikey;
                Load(out phone, out apikey);
                return !string.IsNullOrEmpty(phone) && !string.IsNullOrEmpty(apikey);
            }
        }

        public static void Load(out string phone, out string apikey)
        {
            phone = ""; apikey = "";
            try
            {
                if (!File.Exists(CfgPath)) return;
                var lines = File.ReadAllLines(CfgPath);
                if (lines.Length >= 1 && lines[0].Trim().Length > 0) phone = lines[0].Trim();
                if (lines.Length >= 2) apikey = lines[1].Trim();
            }
            catch { }
        }

        public static void Save(string phone, string apikey)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CfgPath));
                File.WriteAllLines(CfgPath, new[] { phone.Trim(), apikey.Trim() });
            }
            catch { }
        }

        public static void Send(string message)
        {
            string phone, apikey;
            Load(out phone, out apikey);
            if (string.IsNullOrEmpty(phone) || string.IsNullOrEmpty(apikey)) return;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string encoded = Uri.EscapeDataString(message);
                    string url = "https://api.callmebot.com/whatsapp.php?phone=" + phone
                                 + "&text=" + encoded + "&apikey=" + apikey;
                    using (var wc = new WebClient())
                        wc.DownloadString(url);
                }
                catch { }
            });
        }

        public static void ShowSetup(Form owner)
        {
            string phone, apikey;
            Load(out phone, out apikey);

            var dlg = new Form();
            dlg.Text = "Notifiche WhatsApp";
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
            dlg.StartPosition = FormStartPosition.CenterParent;
            dlg.MaximizeBox = false;
            dlg.MinimizeBox = false;
            dlg.BackColor = UI.Bg;
            dlg.ForeColor = UI.Text;
            dlg.ClientSize = new Size(UI.S(420), UI.S(320));
            dlg.Font = UI.F(10f, false);

            int y = UI.S(16), pad = UI.S(16);

            var lblInfo = new Label();
            lblInfo.Text = "Per ricevere notifiche su WhatsApp quando salvi un account:\n\n"
                + "1. Manda questo messaggio a +34 644 71 69 28 su WhatsApp:\n"
                + "    I allow callmebot to send me messages\n\n"
                + "2. Riceverai un API key: inseriscilo qui sotto.";
            lblInfo.AutoSize = false;
            lblInfo.Size = new Size(UI.S(388), UI.S(130));
            lblInfo.Location = new Point(pad, y);
            lblInfo.ForeColor = UI.TextSec;
            dlg.Controls.Add(lblInfo);
            y += UI.S(140);

            var lblPhone = new Label();
            lblPhone.Text = "Numero WhatsApp (con prefisso, es: +39...):";
            lblPhone.AutoSize = true;
            lblPhone.Location = new Point(pad, y);
            dlg.Controls.Add(lblPhone);
            y += UI.S(22);

            var txtPhone = new TextBox();
            txtPhone.Text = phone;
            txtPhone.Width = UI.S(260);
            txtPhone.Location = new Point(pad, y);
            txtPhone.BackColor = UI.Card;
            txtPhone.ForeColor = UI.Text;
            txtPhone.BorderStyle = BorderStyle.FixedSingle;
            dlg.Controls.Add(txtPhone);
            y += UI.S(34);

            var lblKey = new Label();
            lblKey.Text = "API Key:";
            lblKey.AutoSize = true;
            lblKey.Location = new Point(pad, y);
            dlg.Controls.Add(lblKey);
            y += UI.S(22);

            var txtKey = new TextBox();
            txtKey.Text = apikey;
            txtKey.Width = UI.S(260);
            txtKey.Location = new Point(pad, y);
            txtKey.BackColor = UI.Card;
            txtKey.ForeColor = UI.Text;
            txtKey.BorderStyle = BorderStyle.FixedSingle;
            dlg.Controls.Add(txtKey);
            y += UI.S(40);

            var btnSave = new Button();
            btnSave.Text = "Salva";
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.FlatAppearance.BorderColor = UI.Accent;
            btnSave.BackColor = UI.Accent;
            btnSave.ForeColor = Color.White;
            btnSave.Size = new Size(UI.S(90), UI.S(32));
            btnSave.Location = new Point(pad, y);
            btnSave.Click += delegate
            {
                Save(txtPhone.Text, txtKey.Text);
                MessageBox.Show(owner, "Configurazione salvata!", "WhatsApp", MessageBoxButtons.OK, MessageBoxIcon.Information);
                dlg.Close();
            };
            dlg.Controls.Add(btnSave);

            var btnTest = new Button();
            btnTest.Text = "Invia test";
            btnTest.FlatStyle = FlatStyle.Flat;
            btnTest.FlatAppearance.BorderColor = UI.Muted;
            btnTest.BackColor = UI.Surface;
            btnTest.ForeColor = UI.Text;
            btnTest.Size = new Size(UI.S(90), UI.S(32));
            btnTest.Location = new Point(pad + UI.S(100), y);
            btnTest.Click += delegate
            {
                Save(txtPhone.Text, txtKey.Text);
                Send("✅ Epic Switcher - Test notifica riuscito!");
                MessageBox.Show(owner, "Notifica di test inviata!\nControlla WhatsApp.", "Test", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            dlg.Controls.Add(btnTest);

            var btnOff = new Button();
            btnOff.Text = "Disattiva";
            btnOff.FlatStyle = FlatStyle.Flat;
            btnOff.FlatAppearance.BorderColor = UI.Danger;
            btnOff.BackColor = UI.Surface;
            btnOff.ForeColor = UI.Danger;
            btnOff.Size = new Size(UI.S(90), UI.S(32));
            btnOff.Location = new Point(pad + UI.S(200), y);
            btnOff.Click += delegate
            {
                Save("", "");
                txtPhone.Text = "";
                txtKey.Text = "";
                MessageBox.Show(owner, "Notifiche WhatsApp disattivate.", "WhatsApp", MessageBoxButtons.OK, MessageBoxIcon.Information);
                dlg.Close();
            };
            dlg.Controls.Add(btnOff);

            dlg.ShowDialog(owner);
        }
    }

    // ===================================================================
    //  Controlli disegnati a mano
    // ===================================================================
    class DBPanel : Panel
    {
        public DBPanel() { DoubleBuffered = true; ResizeRedraw = true; }
    }

    class DBFlow : FlowLayoutPanel
    {
        public DBFlow() { DoubleBuffered = true; }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { UI.SetWindowTheme(Handle, "DarkMode_Explorer", null); } catch { }
        }
    }

    abstract class AnimControl : Control
    {
        protected float hover;
        protected bool over;
        readonly System.Windows.Forms.Timer anim;

        protected AnimControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            anim = new System.Windows.Forms.Timer();
            anim.Interval = 15;
            anim.Tick += delegate
            {
                bool more = false;
                float target = over ? 1f : 0f;
                if (hover != target)
                {
                    hover += (target - hover) * 0.2f;
                    if (Math.Abs(target - hover) < 0.01f) hover = target; else more = true;
                }
                if (OnAnimTick()) more = true;
                Invalidate();
                if (!more) anim.Stop();
            };
        }

        protected virtual bool OnAnimTick() { return false; }
        protected void Kick() { if (!IsDisposed && !anim.Enabled) anim.Start(); }
        protected void SetOver(bool v) { over = v; Kick(); }
        protected override void OnMouseEnter(EventArgs e) { over = true; Kick(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = false; Kick(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Kick(); Invalidate(); }
        protected override void Dispose(bool disposing) { if (disposing) { anim.Stop(); anim.Dispose(); } base.Dispose(disposing); }
    }

    class PillButton : AnimControl
    {
        public bool Primary, Danger;
        bool down;
        readonly Stopwatch clock = Stopwatch.StartNew();

        public PillButton()
        {
            Font = UI.F(10f, true);
            Height = UI.S(40);
        }

        public void FitWidth()
        {
            Width = TextRenderer.MeasureText(Text, Font).Width + UI.S(40);
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Kick(); }
        // il pulsante principale ha un riflesso che passa ogni pochi secondi
        protected override bool OnAnimTick() { return Primary && Enabled; }

        protected override void OnMouseDown(MouseEventArgs e) { down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            UI.Hq(g);
            g.Clear(BackColor);
            float off = down ? 1f : 0f;
            var r = new RectangleF(0.5f, 0.5f + off, Width - 1.5f, Height - 1.5f - off);
            using (var path = UI.Round(r, r.Height / 2))
            {
                Color fg;
                if (!Enabled)
                {
                    using (var b = new SolidBrush(UI.Card)) g.FillPath(b, path);
                    fg = UI.Muted;
                }
                else if (Primary)
                {
                    float t = hover * 0.18f;
                    using (var b = new LinearGradientBrush(r, UI.Mix(UI.Accent1, Color.White, t), UI.Mix(UI.Accent2, Color.White, t), 0f))
                        g.FillPath(b, path);
                    double ms = clock.Elapsed.TotalMilliseconds % 3400;
                    if (ms < 900)
                    {
                        float pr = (float)(ms / 900.0);
                        float bw = r.Height * 1.4f;
                        var band = new RectangleF(r.X - bw + pr * (r.Width + bw * 2), r.Y, bw, r.Height);
                        var st = g.Save();
                        g.SetClip(path);
                        using (var lg = new LinearGradientBrush(band, Color.White, Color.White, 0f))
                        {
                            lg.InterpolationColors = UI.ShineBlend(80);
                            g.FillRectangle(lg, band);
                        }
                        g.Restore(st);
                    }
                    fg = Color.White;
                }
                else if (Danger)
                {
                    using (var b = new SolidBrush(UI.Mix(UI.Hex("#B91C1C"), UI.Danger, hover))) g.FillPath(b, path);
                    fg = Color.White;
                }
                else
                {
                    using (var b = new SolidBrush(UI.Mix(UI.Card, UI.CardHover, hover))) g.FillPath(b, path);
                    using (var p = new Pen(UI.Mix(UI.Border, UI.Mix(UI.Border, UI.Accent1, 0.7f), hover), 1f)) g.DrawPath(p, path);
                    fg = UI.Text;
                }
                using (var sf = UI.Center())
                using (var b = new SolidBrush(fg))
                    g.DrawString(Text, Font, b, r, sf);
            }
        }
    }

    class WinButton : AnimControl
    {
        public bool IsClose;

        public WinButton() { Width = UI.S(46); Dock = DockStyle.Right; Cursor = Cursors.Default; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(UI.Mix(UI.Bg, IsClose ? UI.Hex("#E81123") : UI.CardHover, hover));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = Width / 2f, cy = Height / 2f, s = UI.Sf(5);
            using (var p = new Pen(UI.Mix(UI.Muted, Color.White, hover), UI.Sf(1.2f)))
            {
                if (IsClose)
                {
                    g.DrawLine(p, cx - s, cy - s, cx + s, cy + s);
                    g.DrawLine(p, cx + s, cy - s, cx - s, cy + s);
                }
                else g.DrawLine(p, cx - s, cy, cx + s, cy);
            }
        }
    }

    class RoundPanel : Panel
    {
        public Color Fill = UI.Card, BorderColor = UI.Border;
        public bool SearchIcon;

        public RoundPanel() { DoubleBuffered = true; ResizeRedraw = true; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            UI.Hq(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = UI.Round(r, UI.Sf(12)))
            {
                using (var b = new SolidBrush(Fill)) g.FillPath(b, path);
                using (var p = new Pen(BorderColor, 1f)) g.DrawPath(p, path);
            }
            if (SearchIcon)
            {
                float cx = UI.Sf(20), cy = Height / 2f - UI.Sf(1), rad = UI.Sf(6);
                using (var p = new Pen(UI.Muted, UI.Sf(1.6f)))
                {
                    g.DrawEllipse(p, cx - rad, cy - rad, rad * 2, rad * 2);
                    g.DrawLine(p, cx + rad * 0.7f, cy + rad * 0.7f, cx + rad * 1.5f, cy + rad * 1.5f);
                }
            }
        }
    }

    class AccountCard : AnimControl
    {
        public string Account = "";
        public string Sub = "";
        public string AddSub = "Nuovo login";
        public bool IsActive, IsAdd;
        public event EventHandler Activated;
        public event EventHandler MenuRequested;
        public event EventHandler DragMoved;
        public event EventHandler DragEnded;
        public bool Dragging;
        Point downPt;
        bool leftDown;
        Rectangle moreRect;

        readonly Stopwatch clock = Stopwatch.StartNew();
        int enterDelay;
        float appear = 1f;
        bool entering;
        double shineAt = -1, rippleAt = -1;
        PointF ripplePt;

        public AccountCard()
        {
            Size = new Size(UI.S(190), UI.S(206));
            Margin = new Padding(0, 0, UI.S(18), UI.S(18));
            BackColor = UI.Bg;
        }

        double Now { get { return clock.Elapsed.TotalMilliseconds; } }

        // entrata a cascata: dissolvenza + salita
        public void PlayEnter(int delay)
        {
            enterDelay = delay;
            appear = 0f;
            entering = true;
            clock.Restart();
            Kick();
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Kick(); }

        protected override bool OnAnimTick()
        {
            bool more = false;
            if (entering)
            {
                double t = (Now - enterDelay) / 420.0;
                if (t >= 1) { appear = 1f; entering = false; }
                else { appear = (float)Math.Max(0, t); more = true; }
            }
            if (shineAt >= 0) { if (Now - shineAt > 750) shineAt = -1; else more = true; }
            if (rippleAt >= 0) { if (Now - rippleAt > 550) rippleAt = -1; else more = true; }
            if (IsActive && Visible && !IsAdd) more = true;   // bordo che ruota
            return more;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (!Dragging) { shineAt = Now; Kick(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                leftDown = true; downPt = e.Location;
                rippleAt = Now; ripplePt = e.Location; Kick();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (IsAdd || !leftDown) return;
            if (!Dragging && (Math.Abs(e.X - downPt.X) > UI.S(8) || Math.Abs(e.Y - downPt.Y) > UI.S(8)))
            {
                Dragging = true;
                rippleAt = -1;
                Cursor = Cursors.SizeAll;
                SetOver(true);
                Invalidate();
            }
            if (Dragging && DragMoved != null) DragMoved(this, EventArgs.Empty);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            leftDown = false;
            if (Dragging)
            {
                Dragging = false;
                Cursor = Cursors.Hand;
                SetOver(ClientRectangle.Contains(e.Location));
                Invalidate();
                if (DragEnded != null) DragEnded(this, EventArgs.Empty);
                return;
            }
            if (!ClientRectangle.Contains(e.Location)) return;
            bool menu = !IsAdd && (e.Button == MouseButtons.Right || (e.Button == MouseButtons.Left && moreRect.Contains(e.Location)));
            if (menu) { if (MenuRequested != null) MenuRequested(this, EventArgs.Empty); return; }
            if (e.Button == MouseButtons.Left && Activated != null) Activated(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            UI.Hq(g);
            g.Clear(BackColor);

            float ea = 1f - (float)Math.Pow(1 - appear, 3);
            if (ea < 1f) g.TranslateTransform(0, (1 - ea) * UI.Sf(26));

            float lift = (Dragging ? 1f : hover) * UI.Sf(5);
            var r = new RectangleF(1, 1 + UI.Sf(5) - lift, Width - 3, Height - 3 - UI.Sf(5));
            double now = Now;

            // bagliore sotto la scheda
            if (IsActive || hover > 0.01f || Dragging)
            {
                Color glow = IsActive ? UI.Accent1 : UI.Accent2;
                float pulse = IsActive ? (float)(0.5 + 0.5 * Math.Sin(now / 450.0)) : 0f;
                int alpha = (int)((IsActive ? 20 + 18 * pulse : 0) + 26 * Math.Max(hover, Dragging ? 1f : 0f));
                if (alpha > 0)
                {
                    using (var gp = UI.Round(new RectangleF(r.X + 3, r.Y + UI.Sf(7), r.Width - 6, r.Height - 5), UI.Sf(18)))
                    using (var b = new SolidBrush(Color.FromArgb(Math.Min(255, alpha), glow)))
                        g.FillPath(b, gp);
                }
            }

            using (var path = UI.Round(r, UI.Sf(18)))
            {
                // sfondo con leggero gradiente "vetro"
                Color top = UI.Mix(UI.Mix(UI.Card, UI.CardHover, hover), Color.White, 0.025f);
                Color bottom = UI.Mix(UI.Card, UI.CardHover, hover * 0.6f);
                using (var b = new LinearGradientBrush(r, top, bottom, 90f)) g.FillPath(b, path);

                if (IsAdd)
                {
                    using (var p = new Pen(UI.Mix(UI.Border, UI.Accent1, hover), UI.Sf(1.5f)))
                    {
                        p.DashStyle = DashStyle.Dash;
                        p.DashOffset = (float)(now / 60.0) * hover;   // tratteggio che scorre
                        g.DrawPath(p, path);
                    }
                }
                else if (Dragging)
                {
                    using (var p = new Pen(UI.Accent2, UI.Sf(2f)))
                    {
                        p.DashStyle = DashStyle.Dash;
                        g.DrawPath(p, path);
                    }
                }
                else if (IsActive)
                {
                    float angle = (float)(now / 9.0 % 360);
                    using (var lg = new LinearGradientBrush(r, UI.Accent1, UI.Accent2, angle))
                    using (var p = new Pen(lg, UI.Sf(2.2f)))
                        g.DrawPath(p, path);
                }
                else
                {
                    using (var p = new Pen(UI.Mix(UI.Border, UI.Mix(UI.Border, UI.Accent1, 0.65f), hover), 1f))
                        g.DrawPath(p, path);
                }
            }

            float d = UI.Sf(68);
            float cx = r.X + r.Width / 2f;
            float ay = r.Y + UI.Sf(26);
            var ar = new RectangleF(cx - d / 2, ay, d, d);

            if (IsAdd)
            {
                using (var b = new SolidBrush(UI.Mix(UI.Surface, UI.Accent1, 0.12f + 0.18f * hover))) g.FillEllipse(b, ar);
                float s = UI.Sf(13);
                var st = g.Save();
                g.TranslateTransform(cx, ay + d / 2);
                g.RotateTransform(hover * 90f);              // il "+" ruota al passaggio
                using (var p = new Pen(UI.Mix(UI.Muted, Color.White, hover), UI.Sf(2.5f)))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLine(p, -s, 0, s, 0);
                    g.DrawLine(p, 0, -s, 0, s);
                }
                g.Restore(st);
            }
            else
            {
                var cols = UI.AvatarColors(Account);
                if (IsActive || hover > 0.01f)
                {
                    float gr = UI.Sf(4) + UI.Sf(4) * hover;
                    int ga = (int)(IsActive ? 45 + 25 * hover : 45 * hover);
                    using (var b = new SolidBrush(Color.FromArgb(ga, cols[0])))
                        g.FillEllipse(b, ar.X - gr, ar.Y - gr, ar.Width + gr * 2, ar.Height + gr * 2);
                }
                float gang = 135f + hover * 90f;               // il gradiente dell'avatar gira al passaggio
                using (var b = new LinearGradientBrush(ar, cols[0], cols[1], gang)) g.FillEllipse(b, ar);
                using (var b = new LinearGradientBrush(ar, Color.FromArgb(55, Color.White), Color.FromArgb(0, Color.White), 90f))
                    g.FillEllipse(b, ar.X + d * 0.12f, ar.Y + d * 0.04f, d * 0.76f, d * 0.5f);   // riflesso
                string initial = Account.Length > 0 ? Account.Substring(0, 1).ToUpper() : "?";
                using (var sf = UI.Center())
                    g.DrawString(initial, UI.F(22f, true), Brushes.White, new RectangleF(ar.X, ar.Y + UI.Sf(1), ar.Width, ar.Height), sf);
            }

            // nome
            var nameRect = new RectangleF(r.X + UI.Sf(14), ay + d + UI.Sf(14), r.Width - UI.Sf(28), UI.Sf(26));
            using (var sf = UI.Center())
            using (var b = new SolidBrush(UI.Text))
                g.DrawString(IsAdd ? "Aggiungi account" : Account, UI.F(11.5f, true), b, nameRect, sf);

            // sottotitolo
            var subRect = new RectangleF(r.X + UI.Sf(10), nameRect.Bottom, r.Width - UI.Sf(20), UI.Sf(20));
            using (var sf = UI.Center())
            {
                if (IsActive && !IsAdd)
                {
                    string t = "Attivo ora";
                    var font = UI.F(9f, false);
                    float tw = g.MeasureString(t, font).Width;
                    float dot = UI.Sf(7), gap = UI.Sf(6);
                    float start = cx - (dot + gap + tw) / 2;
                    float dy = subRect.Y + subRect.Height / 2;
                    float ping = (float)((now % 1600) / 1600.0);        // onda che si espande dal pallino
                    float pr = dot / 2 + UI.Sf(6) * ping;
                    using (var b = new SolidBrush(Color.FromArgb((int)(120 * (1 - ping)), UI.Green)))
                        g.FillEllipse(b, start + dot / 2 - pr, dy - pr, pr * 2, pr * 2);
                    using (var b = new SolidBrush(UI.Green))
                    {
                        g.FillEllipse(b, start, dy - dot / 2, dot, dot);
                        sf.Alignment = StringAlignment.Near;
                        g.DrawString(t, font, b, new RectangleF(start + dot + gap, subRect.Y, tw + UI.Sf(4), subRect.Height), sf);
                    }
                }
                else
                {
                    using (var b = new SolidBrush(UI.Muted))
                        g.DrawString(IsAdd ? AddSub : Sub, UI.F(9f, false), b, subRect, sf);
                }
            }

            // suggerimento al passaggio del mouse
            if (!IsActive && !Dragging && hover > 0.02f)
            {
                var hint = new RectangleF(r.X, r.Bottom - UI.Sf(34) + (1 - hover) * UI.Sf(6), r.Width, UI.Sf(22));
                using (var sf = UI.Center())
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * hover), UI.Accent2)))
                    g.DrawString(IsAdd ? "Clicca per iniziare" : "Clicca per accedere", UI.F(8.5f, true), b, hint, sf);
            }

            // pulsante "..."
            moreRect = new Rectangle(Width - UI.S(42), (int)r.Y + UI.S(10), UI.S(30), UI.S(26));
            if (!IsAdd && hover > 0.02f)
            {
                using (var b = new SolidBrush(Color.FromArgb((int)(220 * hover), UI.Mix(UI.Muted, UI.Text, 0.4f))))
                {
                    float dy = moreRect.Y + moreRect.Height / 2f, dd = UI.Sf(3.6f);
                    for (int i = -1; i <= 1; i++)
                        g.FillEllipse(b, moreRect.X + moreRect.Width / 2f + i * UI.Sf(6.5f) - dd / 2, dy - dd / 2, dd, dd);
                }
            }

            // riflesso che attraversa la scheda + onda del clic
            if (shineAt >= 0 || rippleAt >= 0)
            {
                using (var clip = UI.Round(r, UI.Sf(18)))
                {
                    var st = g.Save();
                    g.SetClip(clip);
                    if (shineAt >= 0)
                    {
                        float pr = (float)((now - shineAt) / 750.0);
                        if (pr > 0 && pr < 1)
                        {
                            float bw = r.Width * 0.55f;
                            float bx = r.X - bw + pr * (r.Width + bw * 2);
                            var band = new RectangleF(bx, r.Y, bw, r.Height);
                            using (var lg = new LinearGradientBrush(band, Color.White, Color.White, 20f))
                            {
                                lg.InterpolationColors = UI.ShineBlend(28);
                                g.FillRectangle(lg, band);
                            }
                        }
                    }
                    if (rippleAt >= 0)
                    {
                        float pr = (float)((now - rippleAt) / 550.0);
                        if (pr > 0 && pr < 1)
                        {
                            float ease = 1 - (float)Math.Pow(1 - pr, 3);
                            float rad = ease * (float)Math.Sqrt(r.Width * r.Width + r.Height * r.Height);
                            using (var b = new SolidBrush(Color.FromArgb((int)(70 * (1 - pr)), UI.Accent2)))
                                g.FillEllipse(b, ripplePt.X - rad, ripplePt.Y - rad, rad * 2, rad * 2);
                        }
                    }
                    g.Restore(st);
                }
            }

            // dissolvenza d'entrata (lo sfondo e' tinta unita)
            if (ea < 1f)
            {
                g.ResetTransform();
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * (1 - ea)), BackColor)))
                    g.FillRectangle(b, ClientRectangle);
            }
        }
    }

    // ===================================================================
    //  Temi delle feste: si attivano da soli in base alla data
    // ===================================================================
    // Account Xbox Cloud Gaming: ogni account e' un profilo separato del browser
    class XboxStore
    {
        public readonly string Dir, OrderFile;
        const StringComparison OIC = StringComparison.OrdinalIgnoreCase;
        public readonly string Url;

        public XboxStore(string root, string sub, string url)
        {
            Url = url;
            Dir = Path.Combine(root, sub);
            OrderFile = Path.Combine(root, sub + "_order.txt");
            Directory.CreateDirectory(Dir);
        }

        List<string> LoadOrder()
        {
            try { if (File.Exists(OrderFile)) return File.ReadAllLines(OrderFile).Select(l => l.Trim()).Where(l => l.Length > 0).ToList(); }
            catch { }
            return new List<string>();
        }

        public void SaveOrder(IEnumerable<string> names) { try { File.WriteAllLines(OrderFile, names.ToArray()); } catch { } }

        public List<AccountInfo> GetAccounts()
        {
            var order = LoadOrder();
            var list = new List<AccountInfo>();
            foreach (var d in new DirectoryInfo(Dir).GetDirectories())
            {
                var a = new AccountInfo(); a.Name = d.Name; a.Saved = d.CreationTime; list.Add(a);
            }
            return list
                .OrderBy(x => { int i = order.FindIndex(o => string.Equals(o, x.Name, OIC)); return i < 0 ? int.MaxValue : i; })
                .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        public bool Exists(string name) { return Directory.Exists(Path.Combine(Dir, name)); }
        public void Create(string name) { Directory.CreateDirectory(Path.Combine(Dir, name)); }

        public void Rename(string o, string n)
        {
            Directory.Move(Path.Combine(Dir, o), Path.Combine(Dir, n));
            var order = LoadOrder();
            int i = order.FindIndex(x => string.Equals(x, o, OIC));
            if (i >= 0) { order[i] = n; SaveOrder(order); }
        }

        public void Delete(string name)
        {
            string p = Path.Combine(Dir, name);
            if (!Directory.Exists(p)) return;
            foreach (var f in Directory.GetFiles(p, "*", SearchOption.AllDirectories))
                try { File.SetAttributes(f, FileAttributes.Normal); } catch { }
            Directory.Delete(p, true);
        }

        static string AppPath(string exe)
        {
            foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
            {
                try
                {
                    using (var k = hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\" + exe))
                    {
                        var v = k == null ? null : k.GetValue("") as string;
                        if (!string.IsNullOrEmpty(v) && File.Exists(v.Trim('"'))) return v.Trim('"');
                    }
                }
                catch { }
            }
            return null;
        }

        // Microsoft Edge (sempre presente su Windows 10/11), altrimenti Chrome
        public static string FindBrowser()
        {
            var pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var c = new List<string> {
                AppPath("msedge.exe"),
                Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe"),
                AppPath("chrome.exe"),
                Path.Combine(pf, @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(local, @"Google\Chrome\Application\chrome.exe")
            };
            return c.FirstOrDefault(x => !string.IsNullOrEmpty(x) && File.Exists(x));
        }

        public void Launch(string name)
        {
            string exe = FindBrowser();
            if (exe == null) throw new Exception("Non trovo Microsoft Edge o Google Chrome su questo PC.");
            string dir = Path.Combine(Dir, name);
            Directory.CreateDirectory(dir);
            var psi = new ProcessStartInfo(exe,
                "--user-data-dir=\"" + dir + "\" --no-first-run --no-default-browser-check --app=" + Url);
            psi.UseShellExecute = false;
            Process.Start(psi);
        }
    }

    class Theme
    {
        public string Id, Name, Greeting, Kind;
        public Color[] Aurora, Colors;
        public int Count;
    }

    static class Themes
    {
        public static readonly string[] Cycle = { "auto", "natale", "capodanno", "sanvalentino", "carnevale", "pasqua", "repubblica", "halloween", "off" };

        public static DateTime Easter(int y)
        {
            int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
            int month = (h + l - 7 * m + 114) / 31, day = ((h + l - 7 * m + 114) % 31) + 1;
            return new DateTime(y, month, day);
        }

        public static string AutoId(DateTime today)
        {
            var t = today.Date;
            int md = t.Month * 100 + t.Day;
            if (md >= 1231 || md <= 102) return "capodanno";        // 31 dic - 2 gen
            if (md >= 1201 || md <= 106) return "natale";           // 1 dic - Epifania
            if (md >= 210 && md <= 214) return "sanvalentino";      // 10 - 14 feb
            var easter = Easter(t.Year);
            if (t >= easter.AddDays(-7) && t <= easter.AddDays(1)) return "pasqua";      // settimana santa + Pasquetta
            var martedi = easter.AddDays(-47);
            if (t >= martedi.AddDays(-5) && t <= martedi) return "carnevale";            // giovedi' grasso - martedi' grasso
            if (md >= 601 && md <= 602) return "repubblica";        // 2 giugno
            if (md >= 1025 && md <= 1101) return "halloween";       // 25 ott - 1 nov
            return "";
        }

        static Theme Make(string id, string name, string greet, string kind, int count, string[] aurora, string[] colors)
        {
            var th = new Theme();
            th.Id = id; th.Name = name; th.Greeting = greet; th.Kind = kind; th.Count = count;
            th.Aurora = aurora.Select(x => UI.Hex(x)).ToArray();
            th.Colors = colors.Select(x => UI.Hex(x)).ToArray();
            return th;
        }

        public static Theme Get(string id)
        {
            switch (id)
            {
                case "natale": return Make(id, "Natale", "Buon Natale!", "snow", 80, new[] { "#EF4444", "#22C55E", "#FBBF24" }, new[] { "#FFFFFF", "#E0F2FE" });
                case "capodanno": return Make(id, "Capodanno", "Buon anno!", "sparkle", 55, new[] { "#FBBF24", "#A78BFA", "#22D3EE" }, new[] { "#FDE68A", "#FFFFFF", "#C4B5FD", "#67E8F9" });
                case "sanvalentino": return Make(id, "San Valentino", "Buon San Valentino!", "heart", 30, new[] { "#F43F5E", "#EC4899", "#FDA4AF" }, new[] { "#F43F5E", "#FB7185", "#F9A8D4" });
                case "carnevale": return Make(id, "Carnevale", "Buon Carnevale!", "confetti", 70, new[] { "#F472B6", "#22D3EE", "#FBBF24" }, new[] { "#F472B6", "#22D3EE", "#FBBF24", "#34D399", "#A78BFA", "#FB923C" });
                case "pasqua": return Make(id, "Pasqua", "Buona Pasqua!", "egg", 26, new[] { "#A7F3D0", "#FBCFE8", "#FDE68A" }, new[] { "#FBCFE8", "#A7F3D0", "#FDE68A", "#BFDBFE", "#DDD6FE" });
                case "repubblica": return Make(id, "Festa della Repubblica", "Buon 2 giugno!", "confetti", 60, new[] { "#22C55E", "#F8FAFC", "#EF4444" }, new[] { "#16A34A", "#F8FAFC", "#DC2626" });
                case "halloween": return Make(id, "Halloween", "Buon Halloween!", "ember", 50, new[] { "#F97316", "#7C3AED", "#F59E0B" }, new[] { "#F97316", "#FB923C", "#FBBF24" });
            }
            return null;
        }
    }

    class Particles
    {
        class P { public float X, Y, VX, VY, Size, Rot, VRot, Phase; public Color C; }
        public Theme Theme;
        readonly List<P> list = new List<P>();
        readonly Random rnd = new Random();
        Size area = new Size(800, 600);

        float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        public void Reset(Theme t, Size sz)
        {
            Theme = t; area = sz; list.Clear();
            if (t == null) return;
            for (int i = 0; i < t.Count; i++) list.Add(Spawn(true));
        }

        P Spawn(bool anywhere)
        {
            var p = new P();
            var th = Theme;
            float sc = UI.Scale;
            p.C = th.Colors[rnd.Next(th.Colors.Length)];
            p.X = R(0, area.Width);
            p.Phase = R(0, 6.28f);
            p.Rot = R(0, 360);
            switch (th.Kind)
            {
                case "snow": p.Size = R(2, 5.5f) * sc; p.VY = R(0.5f, 1.6f) * sc; p.VX = R(-0.3f, 0.3f) * sc; break;
                case "sparkle": p.Size = R(2.5f, 6) * sc; p.VY = R(0.1f, 0.4f) * sc; p.VX = R(-0.1f, 0.1f) * sc; break;
                case "heart": p.Size = R(7, 15) * sc; p.VY = R(0.4f, 1.1f) * sc; p.VX = R(-0.2f, 0.2f) * sc; p.VRot = R(-1, 1); break;
                case "confetti": p.Size = R(5, 9) * sc; p.VY = R(1f, 2.2f) * sc; p.VX = R(-0.5f, 0.5f) * sc; p.VRot = R(-6, 6); break;
                case "egg": p.Size = R(9, 14) * sc; p.VY = R(0.4f, 1f) * sc; p.VX = R(-0.2f, 0.2f) * sc; p.VRot = R(-1.5f, 1.5f); break;
                case "ember": p.Size = R(1.8f, 4) * sc; p.VY = -R(0.4f, 1.3f) * sc; p.VX = R(-0.3f, 0.3f) * sc; break;
            }
            if (anywhere) p.Y = R(0, area.Height);
            else p.Y = p.VY >= 0 ? -p.Size * 2 : area.Height + p.Size * 2;
            return p;
        }

        public void Step(Size sz)
        {
            if (Theme == null) return;
            area = sz;
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                p.Phase += 0.04f;
                p.X += p.VX + (float)Math.Sin(p.Phase) * 0.35f * UI.Scale;
                p.Y += p.VY;
                p.Rot += p.VRot;
                if (p.Y > area.Height + p.Size * 3 || p.Y < -p.Size * 3 || p.X < -40 || p.X > area.Width + 40)
                    list[i] = Spawn(false);
            }
        }

        public void Draw(Graphics g, Point offset, Size view)
        {
            if (Theme == null || list.Count == 0) return;
            var st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(-offset.X, -offset.Y);
            foreach (var p in list)
            {
                if (p.X < offset.X - 30 || p.X > offset.X + view.Width + 30 || p.Y < offset.Y - 30 || p.Y > offset.Y + view.Height + 30) continue;
                switch (Theme.Kind)
                {
                    case "snow":
                        using (var b = new SolidBrush(Color.FromArgb(55, p.C))) g.FillEllipse(b, p.X - p.Size, p.Y - p.Size, p.Size * 2, p.Size * 2);
                        using (var b = new SolidBrush(Color.FromArgb(210, p.C))) g.FillEllipse(b, p.X - p.Size / 2, p.Y - p.Size / 2, p.Size, p.Size);
                        break;
                    case "sparkle":
                    {
                        int a = (int)(60 + 195 * (0.5 + 0.5 * Math.Sin(p.Phase * 3)));
                        float s = p.Size, w = s * 0.28f;
                        var pts = new[] { new PointF(p.X, p.Y - s * 1.6f), new PointF(p.X + w, p.Y - w), new PointF(p.X + s * 1.6f, p.Y), new PointF(p.X + w, p.Y + w),
                                          new PointF(p.X, p.Y + s * 1.6f), new PointF(p.X - w, p.Y + w), new PointF(p.X - s * 1.6f, p.Y), new PointF(p.X - w, p.Y - w) };
                        using (var b = new SolidBrush(Color.FromArgb(a, p.C))) g.FillPolygon(b, pts);
                        break;
                    }
                    case "heart":
                    {
                        var hs = g.Save();
                        g.TranslateTransform(p.X, p.Y); g.RotateTransform(p.Rot * 0.3f);
                        float s = p.Size;
                        using (var path = new GraphicsPath())
                        {
                            path.AddBezier(0, s * 0.35f, -s * 1.1f, -s * 0.4f, -s * 0.4f, -s * 1.0f, 0, -s * 0.45f);
                            path.AddBezier(0, -s * 0.45f, s * 0.4f, -s * 1.0f, s * 1.1f, -s * 0.4f, 0, s * 0.35f);
                            using (var b = new SolidBrush(Color.FromArgb(190, p.C))) g.FillPath(b, path);
                        }
                        g.Restore(hs);
                        break;
                    }
                    case "confetti":
                    {
                        var cs = g.Save();
                        g.TranslateTransform(p.X, p.Y); g.RotateTransform(p.Rot);
                        float flip = (float)Math.Abs(Math.Cos(p.Phase * 2)) + 0.15f;
                        using (var b = new SolidBrush(Color.FromArgb(220, p.C))) g.FillRectangle(b, -p.Size / 2 * flip, -p.Size * 0.3f, p.Size * flip, p.Size * 0.6f);
                        g.Restore(cs);
                        break;
                    }
                    case "egg":
                    {
                        var es = g.Save();
                        g.TranslateTransform(p.X, p.Y); g.RotateTransform(p.Rot);
                        float w = p.Size, h = p.Size * 1.3f;
                        using (var b = new SolidBrush(Color.FromArgb(200, p.C))) g.FillEllipse(b, -w / 2, -h / 2, w, h);
                        using (var pen = new Pen(Color.FromArgb(170, Color.White), Math.Max(1f, w * 0.12f))) g.DrawLine(pen, -w * 0.42f, 0, w * 0.42f, 0);
                        g.Restore(es);
                        break;
                    }
                    case "ember":
                    {
                        int a = (int)(120 + 120 * (0.5 + 0.5 * Math.Sin(p.Phase * 4)));
                        using (var b = new SolidBrush(Color.FromArgb(a / 4, p.C))) g.FillEllipse(b, p.X - p.Size * 2.2f, p.Y - p.Size * 2.2f, p.Size * 4.4f, p.Size * 4.4f);
                        using (var b = new SolidBrush(Color.FromArgb(a, p.C))) g.FillEllipse(b, p.X - p.Size / 2, p.Y - p.Size / 2, p.Size, p.Size);
                        break;
                    }
                }
            }
            g.Restore(st);
        }
    }

    class PlatformCard : AnimControl
    {
        public string Title = "";
        public string Sub = "";
        public Bitmap Logo;
        public event EventHandler Activated;
        readonly Stopwatch clock = Stopwatch.StartNew();
        float appear = 1f;
        bool entering;
        double shineAt = -1;

        public PlatformCard()
        {
            Size = new Size(UI.S(240), UI.S(260));
            Margin = new Padding(0, 0, UI.S(22), UI.S(22));
            BackColor = UI.Bg;
        }

        double Now { get { return clock.Elapsed.TotalMilliseconds; } }

        public void PlayEnter() { appear = 0f; entering = true; clock.Restart(); Kick(); }

        protected override bool OnAnimTick()
        {
            bool more = false;
            if (entering)
            {
                double t = (Now - 60) / 450.0;
                if (t >= 1) { appear = 1f; entering = false; } else { appear = (float)Math.Max(0, t); more = true; }
            }
            if (shineAt >= 0) { if (Now - shineAt > 800) shineAt = -1; else more = true; }
            return more || Visible;   // bordo animato sempre in movimento
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Kick(); }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (Visible) Kick(); }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); shineAt = Now; Kick(); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location) && Activated != null)
                Activated(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            UI.Hq(g);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(BackColor);
            double now = Now;
            float ea = 1f - (float)Math.Pow(1 - appear, 3);
            if (ea < 1f) g.TranslateTransform(0, (1 - ea) * UI.Sf(30));

            float lift = hover * UI.Sf(6);
            var r = new RectangleF(1, 1 + UI.Sf(6) - lift, Width - 3, Height - 3 - UI.Sf(6));

            // bagliore
            float pulse = (float)(0.5 + 0.5 * Math.Sin(now / 600.0));
            using (var gp = UI.Round(new RectangleF(r.X + 4, r.Y + UI.Sf(8), r.Width - 8, r.Height - 6), UI.Sf(22)))
            using (var b = new SolidBrush(Color.FromArgb((int)(14 + 10 * pulse + 30 * hover), UI.Accent1)))
                g.FillPath(b, gp);

            using (var path = UI.Round(r, UI.Sf(22)))
            {
                Color top = UI.Mix(UI.Mix(UI.Card, UI.CardHover, hover), Color.White, 0.03f);
                using (var b = new LinearGradientBrush(r, top, UI.Card, 90f)) g.FillPath(b, path);

                // bordo sfumato che ruota, piu' intenso al passaggio
                float angle = (float)(now / 14.0 % 360);
                int ba = (int)(70 + 185 * hover);
                using (var lg = new LinearGradientBrush(r, Color.FromArgb(ba, UI.Accent1), Color.FromArgb(ba, UI.Accent2), angle))
                using (var p = new Pen(lg, UI.Sf(1.6f + 0.8f * hover)))
                    g.DrawPath(p, path);

                // logo
                float ls = UI.Sf(104) + hover * UI.Sf(6);
                float cx = r.X + r.Width / 2;
                var lr = new RectangleF(cx - ls / 2, r.Y + UI.Sf(34) - hover * UI.Sf(3), ls, ls);
                using (var b = new SolidBrush(Color.FromArgb((int)(30 + 40 * hover), Color.White)))
                    g.FillEllipse(b, lr.X - UI.Sf(10), lr.Y - UI.Sf(10), lr.Width + UI.Sf(20), lr.Height + UI.Sf(20));
                if (Logo != null) g.DrawImage(Logo, lr);
                else
                {
                    using (var b = new LinearGradientBrush(lr, UI.Accent1, UI.Accent2, 135f)) g.FillEllipse(b, lr);
                    using (var sf = UI.Center())
                        g.DrawString("E", UI.F(36f, true), Brushes.White, lr, sf);
                }

                using (var sf = UI.Center())
                {
                    using (var b = new SolidBrush(UI.Text))
                        g.DrawString(Title, UI.F(14f, true), b, new RectangleF(r.X, lr.Bottom + UI.Sf(18), r.Width, UI.Sf(30)), sf);
                    using (var b = new SolidBrush(UI.Muted))
                        g.DrawString(Sub, UI.F(9.5f, false), b, new RectangleF(r.X, lr.Bottom + UI.Sf(48), r.Width, UI.Sf(22)), sf);
                    if (hover > 0.02f)
                        using (var b = new SolidBrush(Color.FromArgb((int)(255 * hover), UI.Accent2)))
                            g.DrawString("Apri  \u203A", UI.F(9f, true), b, new RectangleF(r.X, r.Bottom - UI.Sf(32) + (1 - hover) * UI.Sf(6), r.Width, UI.Sf(22)), sf);
                }

                if (shineAt >= 0)
                {
                    float pr = (float)((now - shineAt) / 800.0);
                    if (pr > 0 && pr < 1)
                    {
                        var st = g.Save();
                        g.SetClip(path);
                        float bw = r.Width * 0.55f;
                        var band = new RectangleF(r.X - bw + pr * (r.Width + bw * 2), r.Y, bw, r.Height);
                        using (var lg = new LinearGradientBrush(band, Color.White, Color.White, 20f))
                        {
                            lg.InterpolationColors = UI.ShineBlend(30);
                            g.FillRectangle(lg, band);
                        }
                        g.Restore(st);
                    }
                }
            }

            if (ea < 1f)
            {
                g.ResetTransform();
                using (var b = new SolidBrush(Color.FromArgb((int)(255 * (1 - ea)), BackColor)))
                    g.FillRectangle(b, ClientRectangle);
            }
        }
    }

    class BackButton : AnimControl
    {
        public BackButton() { Size = new Size(UI.S(38), UI.S(38)); BackColor = UI.Bg; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            UI.Hq(g);
            g.Clear(BackColor);
            var r = new RectangleF(1, 1, Width - 3, Height - 3);
            using (var b = new SolidBrush(UI.Mix(UI.Card, UI.CardHover, hover))) g.FillEllipse(b, r);
            using (var p = new Pen(UI.Mix(UI.Border, UI.Accent1, hover), 1f)) g.DrawEllipse(p, r);
            float cx = Width / 2f - hover * UI.Sf(2), cy = Height / 2f, s = UI.Sf(5);
            using (var p = new Pen(UI.Mix(UI.Muted, Color.White, hover), UI.Sf(2f)))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new[] { new PointF(cx + s * 0.5f, cy - s), new PointF(cx - s * 0.5f, cy), new PointF(cx + s * 0.5f, cy + s) });
            }
        }
    }

    class DarkColors : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return UI.CardHover; } }
        public override Color MenuItemBorder { get { return UI.CardHover; } }
        public override Color MenuBorder { get { return UI.Border; } }
        public override Color ToolStripDropDownBackground { get { return UI.Surface; } }
        public override Color ImageMarginGradientBegin { get { return UI.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return UI.Surface; } }
        public override Color ImageMarginGradientEnd { get { return UI.Surface; } }
        public override Color SeparatorDark { get { return UI.Border; } }
        public override Color SeparatorLight { get { return UI.Surface; } }
    }

    class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new DarkColors()) { RoundedEdges = false; }
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.ForeColor;
            base.OnRenderItemText(e);
        }
    }

    // ===================================================================
    //  Finestra di dialogo scura
    // ===================================================================
    class DarkDialog : Form
    {
        TextBox box;
        public string Value;

        DarkDialog(string title, string msg, string input, string okText, bool danger, bool showCancel)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = UI.Surface;
            KeyPreview = true;
            DoubleBuffered = true;

            int w = UI.S(440), pad = UI.S(28), y = pad;

            var lt = new Label();
            lt.Text = title; lt.Font = UI.F(14f, true); lt.ForeColor = UI.Text; lt.BackColor = UI.Surface;
            lt.AutoSize = true; lt.Location = new Point(pad - UI.S(2), y);
            lt.MouseDown += delegate { UI.DragWindow(this); };
            Controls.Add(lt);
            y += lt.PreferredHeight + UI.S(10);

            if (!string.IsNullOrEmpty(msg))
            {
                var font = UI.F(10f, false);
                var sz = TextRenderer.MeasureText(msg, font, new Size(w - 2 * pad, int.MaxValue), TextFormatFlags.WordBreak);
                var lm = new Label();
                lm.Text = msg; lm.Font = font; lm.ForeColor = UI.Muted; lm.BackColor = UI.Surface;
                lm.AutoSize = false; lm.Size = new Size(w - 2 * pad, sz.Height + UI.S(4)); lm.Location = new Point(pad, y);
                Controls.Add(lm);
                y += lm.Height + UI.S(16);
            }

            if (input != null)
            {
                var host = new RoundPanel();
                host.BackColor = UI.Surface;
                host.Location = new Point(pad, y);
                host.Size = new Size(w - 2 * pad, UI.S(44));
                box = new TextBox();
                box.BorderStyle = BorderStyle.None; box.BackColor = UI.Card; box.ForeColor = UI.Text;
                box.Font = UI.F(11f, false); box.Text = input;
                box.Width = host.Width - UI.S(30);
                box.Location = new Point(UI.S(15), (host.Height - box.PreferredHeight) / 2);
                host.Controls.Add(box);
                Controls.Add(host);
                y += host.Height + UI.S(22);
            }
            else y += UI.S(6);

            var ok = new PillButton();
            ok.Text = okText; ok.Primary = !danger; ok.Danger = danger; ok.BackColor = UI.Surface;
            ok.FitWidth();
            ok.Location = new Point(w - pad - ok.Width, y);
            ok.Click += delegate { Accept(); };
            Controls.Add(ok);

            if (showCancel)
            {
                var c = new PillButton();
                c.Text = "Annulla"; c.BackColor = UI.Surface;
                c.FitWidth();
                c.Location = new Point(ok.Left - UI.S(10) - c.Width, y);
                c.Click += delegate { DialogResult = DialogResult.Cancel; };
                Controls.Add(c);
            }
            y += ok.Height + pad;
            ClientSize = new Size(w, y);

            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Accept(); }
                else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; DialogResult = showCancel ? DialogResult.Cancel : DialogResult.OK; }
            };
            MouseDown += delegate { UI.DragWindow(this); };
            Opacity = 0;
            Shown += delegate { UI.FadeIn(this, 14); if (box != null) { box.Focus(); box.SelectAll(); } };
        }

        void Accept()
        {
            if (box != null) Value = box.Text;
            DialogResult = DialogResult.OK;
        }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UI.ModernWindow(Handle); }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var p = new Pen(UI.Border)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            using (var b = new LinearGradientBrush(new Rectangle(0, 0, Width, UI.S(3)), UI.Accent1, UI.Accent2, 0f))
                e.Graphics.FillRectangle(b, 0, 0, Width, UI.S(3));
        }

        public static string Ask(IWin32Window owner, string title, string msg, string def, string okText)
        {
            using (var d = new DarkDialog(title, msg, def ?? "", okText, false, true))
                return d.ShowDialog(owner) == DialogResult.OK ? d.Value : null;
        }

        public static bool Confirm(IWin32Window owner, string title, string msg, string okText, bool danger)
        {
            using (var d = new DarkDialog(title, msg, null, okText, danger, true))
                return d.ShowDialog(owner) == DialogResult.OK;
        }

        public static void Info(IWin32Window owner, string title, string msg)
        {
            using (var d = new DarkDialog(title, msg, null, "Ok", false, false))
                d.ShowDialog(owner);
        }
    }

    // ===================================================================
    //  Finestra principale
    // ===================================================================
    class MainForm : Form
    {
        readonly Core core = new Core();
        DBPanel titleBar, header, statusBar, updateBar;
        System.Windows.Forms.Timer updateTimer, auroraTimer;
        readonly Stopwatch auroraClock = Stopwatch.StartNew();
        bool closingNow;
        bool onHome = true;
        string platform = "epic";
        XboxStore xbox, gmail;
        PlatformCard xboxCard, gmailCard;

        bool IsWeb { get { return platform == "xbox" || platform == "gmail"; } }
        XboxStore Web { get { return platform == "gmail" ? gmail : xbox; } }
        string WebName { get { return platform == "gmail" ? "Gmail" : "Xbox Cloud"; } }
        ToolStripMenuItem miSwitch, miUpdate;
        ToolStripSeparator miSep;
        LinkLabel wzLink;
        Bitmap appLogo;
        readonly Particles fx = new Particles();
        Theme theme;
        string themeSetting = "auto";
        LinkLabel themeLink;
        DBFlow homeGrid;
        PlatformCard epicCard;
        BackButton backBtn;
        float updateHover;
        DBFlow grid;
        PillButton btnAdd, btnNew;
        RoundPanel searchHost;
        TextBox search;
        LinkLabel openFolder;
        ContextMenuStrip menu;
        string menuTarget = "";
        bool busy;
        string statusText = "Pronto";
        Color statusDot = UI.Green;
        float spin;
        System.Windows.Forms.Timer spinTimer;
        int accountCount;

        public MainForm()
        {
            Text = "Epic Switcher";
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = UI.Bg;
            ClientSize = new Size(UI.S(980), UI.S(660));
            DoubleBuffered = true;
            Opacity = 0;
            // icona nitida in barra delle applicazioni: usa il file .ico con tutte le dimensioni
            try
            {
                string ico = Path.Combine(Application.StartupPath, "icon.ico");
                Icon = File.Exists(ico) ? new Icon(ico) : Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }
            appLogo = UI.ExeIcon(Application.ExecutablePath, 64);

            // ---- barra del titolo ----
            titleBar = new DBPanel();
            titleBar.Dock = DockStyle.Top; titleBar.Height = UI.S(40); titleBar.BackColor = UI.Bg;
            titleBar.Paint += PaintTitleBar;
            titleBar.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) UI.DragWindow(this); };
            var bMin = new WinButton(); bMin.Click += delegate { WindowState = FormWindowState.Minimized; };
            var bClose = new WinButton(); bClose.IsClose = true; bClose.Click += delegate { Close(); };
            titleBar.Controls.Add(bMin);
            titleBar.Controls.Add(bClose);

            // ---- intestazione ----
            header = new DBPanel();
            header.Dock = DockStyle.Top; header.Height = UI.S(138); header.BackColor = UI.Bg;
            header.Paint += PaintHeader;
            header.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) UI.DragWindow(this); };

            btnAdd = new PillButton();
            btnAdd.Text = "+  Salva account attuale"; btnAdd.Primary = true; btnAdd.BackColor = UI.Bg; btnAdd.FitWidth();
            btnAdd.Click += delegate { if (IsWeb) DoXboxAdd(); else DoSaveCurrent(); };
            btnNew = new PillButton();
            btnNew.Text = "Nuovo login"; btnNew.BackColor = UI.Bg; btnNew.FitWidth();
            btnNew.Click += delegate { DoNewLogin(); };

            searchHost = new RoundPanel();
            searchHost.SearchIcon = true; searchHost.BackColor = UI.Bg;
            searchHost.Size = new Size(UI.S(320), UI.S(40));
            searchHost.Location = new Point(UI.S(32), UI.S(84));
            search = new TextBox();
            search.BorderStyle = BorderStyle.None; search.BackColor = UI.Card; search.ForeColor = UI.Text;
            search.Font = UI.F(10.5f, false);
            search.Width = searchHost.Width - UI.S(52);
            search.Location = new Point(UI.S(38), (searchHost.Height - search.PreferredHeight) / 2);
            search.TextChanged += delegate { ApplyFilter(); };
            search.HandleCreated += delegate { UI.SendMessage(search.Handle, 0x1501, (IntPtr)1, "Cerca account..."); };
            searchHost.Controls.Add(search);

            header.Controls.Add(btnAdd);
            header.Controls.Add(btnNew);
            header.Controls.Add(searchHost);
            header.Resize += delegate { LayoutHeader(); };

            // ---- barra di stato ----
            statusBar = new DBPanel();
            statusBar.Dock = DockStyle.Bottom; statusBar.Height = UI.S(44); statusBar.BackColor = UI.Surface;
            statusBar.Paint += PaintStatus;
            openFolder = new LinkLabel();
            openFolder.Text = "Apri cartella account";
            openFolder.Font = UI.F(9f, false);
            openFolder.AutoSize = true;
            openFolder.BackColor = UI.Surface;
            openFolder.LinkColor = UI.Muted; openFolder.ActiveLinkColor = UI.Text; openFolder.VisitedLinkColor = UI.Muted;
            openFolder.LinkBehavior = LinkBehavior.HoverUnderline;
            openFolder.LinkClicked += delegate { try { Process.Start("explorer.exe", "\"" + core.AccDir + "\""); } catch { } };
            statusBar.Controls.Add(openFolder);
            wzLink = new LinkLabel();
            wzLink.Text = WhatsAppNotifier.IsConfigured ? "🔔 WhatsApp ON" : "🔔 WhatsApp";
            wzLink.Font = UI.F(9f, false);
            wzLink.AutoSize = true;
            wzLink.BackColor = UI.Surface;
            wzLink.LinkColor = WhatsAppNotifier.IsConfigured ? UI.Green : UI.Muted;
            wzLink.ActiveLinkColor = UI.Text;
            wzLink.VisitedLinkColor = WhatsAppNotifier.IsConfigured ? UI.Green : UI.Muted;
            wzLink.LinkBehavior = LinkBehavior.HoverUnderline;
            wzLink.LinkClicked += delegate
            {
                WhatsAppNotifier.ShowSetup(this);
                wzLink.Text = WhatsAppNotifier.IsConfigured ? "🔔 WhatsApp ON" : "🔔 WhatsApp";
                wzLink.LinkColor = WhatsAppNotifier.IsConfigured ? UI.Green : UI.Muted;
                wzLink.VisitedLinkColor = WhatsAppNotifier.IsConfigured ? UI.Green : UI.Muted;
            };
            statusBar.Controls.Add(wzLink);

            themeLink = new LinkLabel();
            themeLink.Font = UI.F(9f, false);
            themeLink.AutoSize = true;
            themeLink.BackColor = UI.Surface;
            themeLink.LinkColor = UI.Muted; themeLink.ActiveLinkColor = UI.Text; themeLink.VisitedLinkColor = UI.Muted;
            themeLink.LinkBehavior = LinkBehavior.HoverUnderline;
            themeLink.LinkClicked += delegate { CycleTheme(); };
            statusBar.Controls.Add(themeLink);
            statusBar.Resize += delegate { LayoutStatus(); };

            // ---- griglia account ----
            grid = new DBFlow();
            grid.Dock = DockStyle.Fill;
            grid.AutoScroll = true;
            grid.BackColor = UI.Bg;
            grid.Padding = new Padding(UI.S(30), UI.S(8), UI.S(12), UI.S(20));
            grid.Visible = false;

            // ---- pagina iniziale: piattaforme ----
            homeGrid = new DBFlow();
            homeGrid.Dock = DockStyle.Fill;
            homeGrid.AutoScroll = true;
            homeGrid.BackColor = UI.Bg;
            homeGrid.Padding = new Padding(UI.S(30), UI.S(8), UI.S(12), UI.S(20));
            epicCard = new PlatformCard();
            epicCard.Title = "Epic Games";
            epicCard.Activated += delegate { ShowAccounts("epic"); };
            homeGrid.Controls.Add(epicCard);
            xbox = new XboxStore(core.Root, "xbox", "https://www.xbox.com/play");
            gmail = new XboxStore(core.Root, "gmail", "https://mail.google.com/");
            xboxCard = new PlatformCard();
            xboxCard.Title = "Xbox Cloud";
            xboxCard.Logo = UI.GamepadLogo(UI.S(208));
            xboxCard.Activated += delegate { ShowAccounts("xbox"); };
            homeGrid.Controls.Add(xboxCard);
            gmailCard = new PlatformCard();
            gmailCard.Title = "Gmail";
            gmailCard.Logo = UI.MailLogo(UI.S(208));
            gmailCard.Activated += delegate { ShowAccounts("gmail"); };
            homeGrid.Controls.Add(gmailCard);
            homeGrid.Paint += (s, e) => fx.Draw(e.Graphics, homeGrid.Location, homeGrid.ClientSize);
            grid.Paint += (s, e) => fx.Draw(e.Graphics, grid.Location, grid.ClientSize);

            backBtn = new BackButton();
            backBtn.Location = new Point(UI.S(26), UI.S(8));
            backBtn.Visible = false;
            backBtn.Click += delegate { ShowHome(); };
            header.Controls.Add(backBtn);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape && !onHome && !busy) { e.Handled = true; ShowHome(); } };

            // ---- menu contestuale ----
            menu = new ContextMenuStrip();
            menu.Renderer = new DarkRenderer();
            menu.ShowImageMargin = false;
            menu.BackColor = UI.Surface;
            miSwitch = AddMenu("Passa a questo account", UI.Text, delegate { if (IsWeb) DoXboxOpen(menuTarget); else DoSwitch(menuTarget); });
            miUpdate = AddMenu("Aggiorna con l'account loggato ora", UI.Text, delegate { DoUpdate(menuTarget); });
            miSep = new ToolStripSeparator();
            menu.Items.Add(miSep);
            AddMenu("Rinomina", UI.Text, delegate { DoRename(menuTarget); });
            AddMenu("Elimina", UI.Danger, delegate { DoDelete(menuTarget); });

            spinTimer = new System.Windows.Forms.Timer();
            spinTimer.Interval = 16;
            spinTimer.Tick += delegate { spin = (spin + 6) % 360; statusBar.Invalidate(); };

            auroraTimer = new System.Windows.Forms.Timer();
            auroraTimer.Interval = 33;
            auroraTimer.Tick += delegate
            {
                if (WindowState == FormWindowState.Minimized) return;
                if (theme != null)
                {
                    fx.Step(ClientSize);
                    header.Invalidate();
                    if (grid.Visible) grid.Invalidate(); else homeGrid.Invalidate();
                }
                else header.Invalidate(new Rectangle(0, 0, AuroraWidth(), UI.S(82)));
            };

            // ---- banner aggiornamento ----
            updateBar = new DBPanel();
            updateBar.Dock = DockStyle.Top; updateBar.Height = UI.S(38); updateBar.Visible = false;
            updateBar.Cursor = Cursors.Hand;
            updateBar.Paint += PaintUpdateBar;
            updateBar.MouseEnter += delegate { updateHover = 1; updateBar.Invalidate(); };
            updateBar.MouseLeave += delegate { updateHover = 0; updateBar.Invalidate(); };
            updateBar.Click += delegate { InstallUpdate(); };
            updateTimer = new System.Windows.Forms.Timer();
            updateTimer.Interval = 4000;
            updateTimer.Tick += delegate { CheckUpdate(); };

            // ordine di docking: il riempimento per primo
            Controls.Add(grid);
            Controls.Add(homeGrid);
            Controls.Add(statusBar);
            Controls.Add(header);
            Controls.Add(updateBar);
            Controls.Add(titleBar);

            Load += delegate
            {
                LayoutHeader();
                epicCard.Logo = UI.ExeIcon(core.FindLauncherExe(), 256);
                ShowHome();
                LoadThemeSetting();
                ApplyTheme();
                CheckUpdate();
                updateTimer.Start();
                CheckRemoteUpdate();
                remoteTimer = new System.Windows.Forms.Timer();
                remoteTimer.Interval = 15 * 60 * 1000;   // ricontrolla GitHub ogni 15 minuti
                remoteTimer.Tick += delegate { CheckRemoteUpdate(); };
                remoteTimer.Start();
                auroraTimer.Start();
                SetStatus("Pronto  ·  scegli una piattaforma", UI.Green);
            };
        }

        ToolStripMenuItem AddMenu(string text, Color color, EventHandler click)
        {
            var it = new ToolStripMenuItem(text);
            it.ForeColor = color;
            it.Font = UI.F(10f, false);
            it.Padding = new Padding(UI.S(4), UI.S(5), UI.S(4), UI.S(5));
            it.Click += click;
            menu.Items.Add(it);
            return it;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;      // ombra
                cp.Style |= 0x00020000;        // minimizza dalla barra delle applicazioni
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UI.ModernWindow(Handle); }

        protected override void OnShown(EventArgs e) { base.OnShown(e); UI.FadeIn(this, 18); }

        // dissolvenza in chiusura
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!closingNow && e.CloseReason != CloseReason.WindowsShutDown && e.CloseReason != CloseReason.TaskManagerClosing)
            {
                e.Cancel = true;
                closingNow = true;
                var sw = Stopwatch.StartNew();
                var t = new System.Windows.Forms.Timer();
                t.Interval = 15;
                t.Tick += delegate
                {
                    double p = sw.Elapsed.TotalMilliseconds / 170.0;
                    if (p >= 1) { t.Stop(); t.Dispose(); Close(); }
                    else Opacity = 1 - p;
                };
                t.Start();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var p = new Pen(UI.Border)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        // ---------------- disegno ----------------
        int AuroraWidth() { return onHome ? Math.Max(UI.S(200), header.Width - UI.S(24)) : Math.Max(UI.S(200), btnNew.Left - UI.S(24)); }

        // ---------------- pagine ----------------
        void ShowHome()
        {
            onHome = true;
            int n = core.GetAccounts().Count;
            epicCard.Sub = n + (n == 1 ? " account salvato" : " account salvati");
            int nx = xbox.GetAccounts().Count;
            xboxCard.Sub = nx + (nx == 1 ? " account" : " account") + "  \u00B7  nel browser";
            xboxCard.PlayEnter();
            int ng = gmail.GetAccounts().Count;
            gmailCard.Sub = ng + " account  \u00B7  nel browser";
            gmailCard.PlayEnter();
            grid.Visible = false;
            btnAdd.Visible = false; btnNew.Visible = false; searchHost.Visible = false; backBtn.Visible = false;
            homeGrid.Visible = true;
            epicCard.PlayEnter();
            header.Invalidate();
            SetStatus("Pronto  \u00B7  scegli una piattaforma", UI.Green);
        }

        void ShowAccounts(string which)
        {
            onHome = false;
            platform = which;
            bool isX = IsWeb;
            homeGrid.Visible = false;
            btnAdd.Text = isX ? "+  Aggiungi account" : "+  Salva account attuale";
            btnAdd.FitWidth();
            LayoutHeader();
            btnAdd.Visible = true; btnNew.Visible = !isX; searchHost.Visible = true; backBtn.Visible = true;
            miSwitch.Text = isX ? "Apri " + WebName + " con questo account" : "Passa a questo account";
            miUpdate.Available = !isX;
            grid.Visible = true;
            search.Text = "";
            RefreshAccounts(true);
            header.Invalidate();
            SetStatus(isX
                ? "Clicca un account per aprire " + WebName + "  \u00B7  puoi aprirne piu' di uno insieme"
                : "Clicca un account per cambiare, trascinalo per riordinare  \u00B7  Esc per tornare indietro", UI.Green);
        }
        void PaintTitleBar(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            UI.Hq(g);
            float s = UI.Sf(18), x = UI.Sf(20), y = (titleBar.Height - s) / 2f;
            var r = new RectangleF(x, y, s, s);
            if (appLogo != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(appLogo, new RectangleF(x - UI.Sf(2), y - UI.Sf(2), s + UI.Sf(4), s + UI.Sf(4)));
            }
            else
            {
                using (var path = UI.Round(r, UI.Sf(5)))
                using (var b = new LinearGradientBrush(r, UI.Accent1, UI.Accent2, 45f))
                    g.FillPath(b, path);
            }
            using (var b = new SolidBrush(UI.Muted))
                g.DrawString("Epic Switcher  \u00B7  v" + Application.ProductVersion, UI.F(9.5f, false), b, x + s + UI.Sf(9), y - UI.Sf(1));
        }

        void PaintHeader(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            UI.Hq(g);
            // aurora animata dietro al titolo
            int zw = AuroraWidth(), zh = UI.S(82);
            double t = auroraClock.Elapsed.TotalSeconds;
            var st = g.Save();
            g.SetClip(new Rectangle(0, 0, zw, zh));
            Color a1 = theme != null ? theme.Aurora[0] : UI.Accent1;
            Color a2 = theme != null ? theme.Aurora[1] : UI.Accent2;
            Color a3 = theme != null ? theme.Aurora[2] : UI.Hex("#F472B6");
            UI.Blob(g, (float)(zw * 0.22 + Math.Sin(t * 0.55) * zw * 0.14), zh * 0.47f, UI.Sf(360), zh * 0.92f, Color.FromArgb(60, a1), 0, zw);
            UI.Blob(g, (float)(zw * 0.55 + Math.Cos(t * 0.41) * zw * 0.18), zh * 0.5f, UI.Sf(320), zh * 0.9f, Color.FromArgb(42, a2), 0, zw);
            UI.Blob(g, (float)(zw * 0.82 + Math.Sin(t * 0.33 + 1.3) * zw * 0.10), zh * 0.45f, UI.Sf(240), zh * 0.8f, Color.FromArgb(38, a3), 0, zw);
            g.Restore(st);

            string title = onHome ? "Le tue piattaforme" : (platform == "xbox" ? "Xbox Cloud Gaming" : platform == "gmail" ? "Gmail" : "Epic Games");
            float tx = onHome ? UI.Sf(28) : UI.Sf(74);
            var titleFont = UI.F(21f, true);
            var tsz = g.MeasureString(title, titleFont);
            var trect = new RectangleF(tx, UI.Sf(2), tsz.Width + 2, tsz.Height + 2);
            using (var b = new LinearGradientBrush(trect, Color.White, UI.Mix(UI.Accent1, Color.White, 0.45f), 0f))
                g.DrawString(title, titleFont, b, tx, UI.Sf(2));
            string sub = onHome
                ? "Scegli una piattaforma per vedere i tuoi account"
                : IsWeb
                    ? accountCount + " account   \u00B7   ognuno nel suo profilo del browser"
                    : accountCount + (accountCount == 1 ? " account salvato" : " account salvati") + "   \u00B7   " + core.ModeLabel;
            using (var b = new SolidBrush(UI.Muted))
                g.DrawString(sub, UI.F(10f, false), b, tx + UI.Sf(4), UI.Sf(48));

            if (theme != null)
            {
                // etichetta della festa accanto al titolo
                var bf = UI.F(9f, true);
                var bsz = g.MeasureString(theme.Greeting, bf);
                var br = new RectangleF(trect.Right + UI.Sf(12), UI.Sf(14), bsz.Width + UI.Sf(20), UI.Sf(26));
                using (var path = UI.Round(br, br.Height / 2))
                using (var lg = new LinearGradientBrush(br, theme.Aurora[0], theme.Aurora[1], 0f))
                    g.FillPath(lg, path);
                Color c0 = theme.Aurora[0];
                bool light = (0.299 * c0.R + 0.587 * c0.G + 0.114 * c0.B) / 255 > 0.7;
                using (var sf = UI.Center())
                using (var b = new SolidBrush(light ? UI.Hex("#1F2937") : Color.White))
                    g.DrawString(theme.Greeting, bf, b, br, sf);

                fx.Draw(g, header.Location, header.ClientSize);
            }
        }

        // ---------------- temi ----------------
        string ThemeFile { get { return Path.Combine(core.Root, "theme.txt"); } }

        void LoadThemeSetting()
        {
            try
            {
                if (File.Exists(ThemeFile))
                {
                    string v = File.ReadAllText(ThemeFile).Trim();
                    if (Themes.Cycle.Contains(v)) themeSetting = v;
                }
            }
            catch { }
        }

        void ApplyTheme()
        {
            string id = themeSetting == "auto" ? Themes.AutoId(DateTime.Today) : (themeSetting == "off" ? "" : themeSetting);
            theme = Themes.Get(id);
            fx.Reset(theme, ClientSize);
            string name = theme != null ? theme.Name : "nessuno";
            if (themeSetting == "auto") themeLink.Text = "Tema: automatico (" + name + ")";
            else if (themeSetting == "off") themeLink.Text = "Tema: spento";
            else themeLink.Text = "Tema: " + name;
            LayoutStatus();
            header.Invalidate(); grid.Invalidate(); homeGrid.Invalidate();
        }

        void CycleTheme()
        {
            int i = Array.IndexOf(Themes.Cycle, themeSetting);
            themeSetting = Themes.Cycle[(i + 1) % Themes.Cycle.Length];
            try { File.WriteAllText(ThemeFile, themeSetting); } catch { }
            ApplyTheme();
            SetStatus("Clicca di nuovo su \"Tema\" per provare gli altri", UI.Accent2);
        }

        void LayoutStatus()
        {
            int cy = statusBar.Height / 2;
            openFolder.Location = new Point(statusBar.Width - openFolder.PreferredWidth - UI.S(28), cy - openFolder.PreferredHeight / 2);
            themeLink.Location = new Point(openFolder.Left - UI.S(24) - themeLink.PreferredWidth, cy - themeLink.PreferredHeight / 2);
            if (wzLink != null)
                wzLink.Location = new Point(themeLink.Left - UI.S(24) - wzLink.PreferredWidth, cy - wzLink.PreferredHeight / 2);
        }

        void PaintStatus(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            UI.Hq(g);
            using (var p = new Pen(UI.Border)) g.DrawLine(p, 0, 0, statusBar.Width, 0);
            if (busy)
            {
                float segW = statusBar.Width * 0.3f;
                float sx = (spin / 360f) * (statusBar.Width + segW) - segW;
                var seg = new RectangleF(sx, 0, segW, UI.Sf(2.5f));
                using (var lg = new LinearGradientBrush(new RectangleF(sx - 1, 0, segW + 2, seg.Height), Color.FromArgb(0, UI.Accent1), UI.Accent2, 0f))
                    g.FillRectangle(lg, seg);
            }
            float cy = statusBar.Height / 2f, x = UI.Sf(32);
            if (busy)
            {
                float s = UI.Sf(14);
                var r = new RectangleF(x - s / 2 + UI.Sf(4), cy - s / 2, s, s);
                using (var p = new Pen(UI.Border, UI.Sf(2.2f))) g.DrawEllipse(p, r);
                using (var lg = new LinearGradientBrush(r, UI.Accent1, UI.Accent2, 45f))
                using (var p = new Pen(lg, UI.Sf(2.2f)))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawArc(p, r, spin, 100);
                }
            }
            else
            {
                float d = UI.Sf(8);
                using (var b = new SolidBrush(Color.FromArgb(50, statusDot))) g.FillEllipse(b, x - UI.Sf(2), cy - d / 2 - UI.Sf(4), d + UI.Sf(8), d + UI.Sf(8));
                using (var b = new SolidBrush(statusDot)) g.FillEllipse(b, x + UI.Sf(2), cy - d / 2, d, d);
            }
            using (var b = new SolidBrush(busy ? UI.Text : UI.Muted))
            using (var sf = new StringFormat())
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(statusText, UI.F(9.5f, false), b,
                    new RectangleF(x + UI.Sf(22), 0, Math.Max(UI.Sf(60), themeLink.Left - x - UI.Sf(40)), statusBar.Height), sf);
            }
        }

        // ---------------- aggiornamenti ----------------
        // Un aggiornamento e' disponibile quando EpicSwitcher.cs nella cartella
        // dell'app e' piu' recente dell'exe in esecuzione.
        string UpdateSource { get { return Path.Combine(Application.StartupPath, "EpicSwitcher.cs"); } }
        string BuildScript { get { return Path.Combine(Application.StartupPath, "Crea EXE.bat"); } }

        // ---------- aggiornamenti da GitHub (funzionano anche se il PC era spento) ----------
        const string Repo = "bizzoleo60-lab/epic-switcher";
        string TokenFile { get { return Path.Combine(Application.StartupPath, "github_token.txt"); } }
        System.Windows.Forms.Timer remoteTimer;
        bool remoteChecking;

        async void CheckRemoteUpdate()
        {
            if (remoteChecking) return;
            remoteChecking = true;
            string result = "error";
            try { result = await Task.Run(() => RemoteUpdateWork()); } catch { }
            remoteChecking = false;
            if (result == "downloaded" || result == "ready") CheckUpdate();
        }

        static string Fetch(string path, string token)
        {
            using (var wc = new WebClient())
            {
                wc.Encoding = Encoding.UTF8;
                wc.Headers[HttpRequestHeader.UserAgent] = "EpicSwitcher";
                wc.Headers[HttpRequestHeader.Accept] = "application/vnd.github.raw";
                if (!string.IsNullOrEmpty(token))
                    wc.Headers[HttpRequestHeader.Authorization] = "Bearer " + token;
                return wc.DownloadString("https://api.github.com/repos/" + Repo + "/contents/" + Uri.EscapeDataString(path) + "?ref=main");
            }
        }

        static void WriteAtomic(string path, string text, Encoding enc)
        {
            string tmp = path + ".download";
            File.WriteAllText(tmp, text, enc);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        string RemoteUpdateWork()
        {
            string token = "";
            try { if (File.Exists(TokenFile)) token = File.ReadAllText(TokenFile).Trim(); } catch { }
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2

            string remote = Fetch("version.txt", token).Trim();
            Version rv;
            if (!Version.TryParse(remote, out rv)) return "bad";
            Version lv = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            if (rv <= lv) return "uptodate";

            string marker = "AssemblyVersion(\"" + remote + "\")";
            if (File.Exists(UpdateSource) && File.ReadAllText(UpdateSource).Contains(marker)) return "ready";

            string cs = Fetch("EpicSwitcher.cs", token);
            if (!cs.Contains(marker)) return "bad";
            try
            {
                string bat = Fetch("Crea EXE.bat", token);
                if (bat.Contains("csc.exe")) WriteAtomic(BuildScript, bat, Encoding.ASCII);
            }
            catch { }
            try
            {
                string b64 = Fetch("icon.b64", token).Trim();
                var bytes = Convert.FromBase64String(b64);
                if (bytes.Length > 1000) File.WriteAllBytes(Path.Combine(Application.StartupPath, "icon.ico"), bytes);
            }
            catch { }
            WriteAtomic(UpdateSource, cs, new UTF8Encoding(true));
            return "downloaded";
        }

        void CheckUpdate()
        {
            bool available = false;
            try
            {
                if (File.Exists(UpdateSource) && File.Exists(BuildScript))
                    available = File.GetLastWriteTimeUtc(UpdateSource) > File.GetLastWriteTimeUtc(Application.ExecutablePath).AddSeconds(5);
            }
            catch { }
            if (updateBar.Visible != available)
            {
                updateBar.Visible = available;
                if (available) SetStatus("Nuova versione pronta da installare", UI.Accent2);
            }
        }

        void PaintUpdateBar(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            UI.Hq(g);
            var r = new Rectangle(0, 0, updateBar.Width, updateBar.Height);
            float t = updateHover * 0.15f;
            using (var b = new LinearGradientBrush(r, UI.Mix(UI.Accent1, Color.White, t), UI.Mix(UI.Accent2, Color.White, t), 0f))
                g.FillRectangle(b, r);
            using (var sf = UI.Center())
                g.DrawString("Aggiornamento disponibile!  Clicca qui per installarlo.", UI.F(10f, true), Brushes.White, r, sf);
        }

        void InstallUpdate()
        {
            if (busy) return;
            if (!File.Exists(BuildScript)) { DarkDialog.Info(this, "Aggiornamento", "Non trovo \"Crea EXE.bat\" nella cartella dell'app."); return; }
            try
            {
                var psi = new ProcessStartInfo("cmd.exe", "/c \"\"" + BuildScript + "\" update\"");
                psi.WorkingDirectory = Application.StartupPath;
                psi.UseShellExecute = true;
                Process.Start(psi);
                Application.Exit();
            }
            catch (Exception ex) { DarkDialog.Info(this, "Aggiornamento non riuscito", ex.Message); }
        }

        void LayoutHeader()
        {
            int top = UI.S(10);
            btnAdd.Location = new Point(header.Width - UI.S(32) - btnAdd.Width, top);
            btnNew.Location = new Point(btnAdd.Left - UI.S(10) - btnNew.Width, top);
        }

        void SetStatus(string text, Color dot)
        {
            statusText = text;
            statusDot = dot;
            statusBar.Invalidate();
        }

        // ---------------- elenco ----------------
        static string Friendly(DateTime t)
        {
            if (t.Date == DateTime.Today) return "Salvato oggi alle " + t.ToString("HH:mm");
            if (t.Date == DateTime.Today.AddDays(-1)) return "Salvato ieri alle " + t.ToString("HH:mm");
            return "Salvato il " + t.ToString("dd/MM/yyyy");
        }

        void RefreshAccounts() { RefreshAccounts(false); }

        void RefreshAccounts(bool animate)
        {
            bool isX = IsWeb;
            var accounts = isX ? Web.GetAccounts() : core.GetAccounts();
            string active = isX ? "" : core.Active;
            accountCount = accounts.Count;

            grid.SuspendLayout();
            var old = grid.Controls.Cast<Control>().ToList();
            grid.Controls.Clear();
            foreach (var c in old) c.Dispose();

            if (accounts.Count == 0)
            {
                var hint = new Label();
                hint.AutoSize = true;
                hint.MaximumSize = new Size(UI.S(820), 0);
                hint.ForeColor = UI.Muted;
                hint.BackColor = UI.Bg;
                hint.Font = UI.F(10.5f, false);
                hint.Margin = new Padding(UI.S(2), 0, 0, UI.S(22));
                hint.Text = platform == "gmail"
                          ? "Nessun account Gmail. Come iniziare:\n\n" +
                            "1.  Premi \"+ Aggiungi account\" e scegli un nome.\n" +
                            "2.  Si apre Gmail in una finestra nuova: accedi con l'account Google.\n" +
                            "3.  Fatto: il login resta salvato in quel profilo.\n\n" +
                            "Poi ti basta un clic per aprire Gmail con l'account giusto, anche piu' di uno insieme."
                          : isX
                          ? "Nessun account Xbox. Come iniziare:\n\n" +
                            "1.  Premi \"+ Aggiungi account\" e scegli un nome.\n" +
                            "2.  Si apre Xbox Cloud Gaming in una finestra nuova: accedi con l'account Microsoft.\n" +
                            "3.  Fatto: il login resta salvato in quel profilo.\n\n" +
                            "Poi ti basta un clic per aprire Xbox Cloud con l'account giusto, anche piu' di uno insieme."
                          : "Nessun account salvato. Come iniziare:\n\n" +
                            "1.  Accedi all'Epic Games Launcher con il primo account (spunta \"Ricordami\").\n" +
                            "2.  Premi \"+ Salva account attuale\" e scegli un nome.\n" +
                            "3.  Premi \"Nuovo login\", accedi con un altro account e salvalo allo stesso modo.\n\n" +
                            "Poi ti basta un clic su un account per cambiare.";
                grid.Controls.Add(hint);
                grid.SetFlowBreak(hint, true);
            }

            int idx = 0;
            foreach (var a in accounts)
            {
                var card = new AccountCard();
                if (animate) card.PlayEnter(Math.Min(idx++, 10) * 45);
                card.Account = a.Name;
                card.IsActive = a.Name == active;
                card.Sub = isX ? "Creato il " + a.Saved.ToString("dd/MM/yyyy") : Friendly(a.Saved);
                if (isX) card.Activated += (s, e) => DoXboxOpen(((AccountCard)s).Account);
                else card.Activated += (s, e) => DoSwitch(((AccountCard)s).Account);
                card.MenuRequested += (s, e) => { menuTarget = ((AccountCard)s).Account; menu.Show(Cursor.Position); };
                card.DragMoved += (s, e) => DragCard((AccountCard)s);
                card.DragEnded += delegate { SaveCardOrder(); };
                grid.Controls.Add(card);
            }

            var add = new AccountCard();
            add.IsAdd = true;
            if (animate) add.PlayEnter(Math.Min(idx, 10) * 45);
            if (isX) { add.AddSub = "Nuovo profilo"; add.Activated += delegate { DoXboxAdd(); }; }
            else add.Activated += delegate { DoNewLogin(); };
            grid.Controls.Add(add);

            grid.ResumeLayout();
            ApplyFilter();
            header.Invalidate();
        }

        void DragCard(AccountCard card)
        {
            if (busy) return;
            Point pt = grid.PointToClient(Cursor.Position);
            // scorrimento automatico vicino ai bordi
            if (pt.Y < UI.S(30)) grid.AutoScrollPosition = new Point(0, Math.Max(0, -grid.AutoScrollPosition.Y - UI.S(20)));
            else if (pt.Y > grid.ClientSize.Height - UI.S(30)) grid.AutoScrollPosition = new Point(0, -grid.AutoScrollPosition.Y + UI.S(20));
            pt = grid.PointToClient(Cursor.Position);

            foreach (Control c in grid.Controls)
            {
                var target = c as AccountCard;
                if (target == null || target == card || target.IsAdd || !target.Visible) continue;
                if (target.Bounds.Contains(pt))
                {
                    int ti = grid.Controls.GetChildIndex(target);
                    if (grid.Controls.GetChildIndex(card) != ti)
                    {
                        grid.Controls.SetChildIndex(card, ti);
                        grid.PerformLayout();
                    }
                    break;
                }
            }
        }

        void SaveCardOrder()
        {
            var names = grid.Controls.Cast<Control>()
                .OfType<AccountCard>()
                .Where(c => !c.IsAdd)
                .Select(c => c.Account)
                .ToList();
            if (IsWeb) Web.SaveOrder(names); else core.SaveOrder(names);
            SetStatus("Ordine salvato", UI.Green);
        }

        void ApplyFilter()
        {
            string q = search.Text.Trim();
            foreach (Control c in grid.Controls)
            {
                var card = c as AccountCard;
                if (card == null) continue;
                card.Visible = q.Length == 0 || (!card.IsAdd && card.Account.IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0);
            }
        }

        // ---------------- azioni ----------------
        bool EnsureLauncher()
        {
            if (core.FindLauncherExe() != null) return true;
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Dov'è l'Epic Games Launcher?";
                dlg.Filter = "Programmi (*.exe)|*.exe";
                string guess = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Epic Games");
                if (Directory.Exists(guess)) dlg.InitialDirectory = guess;
                if (dlg.ShowDialog(this) == DialogResult.OK) { core.RememberLauncher(dlg.FileName); return true; }
            }
            return false;
        }

        async void RunBusy(string msg, Action work, string done)
        {
            if (busy) return;
            busy = true;
            SetStatus(msg, UI.Accent1);
            btnAdd.Enabled = false; btnNew.Enabled = false; grid.Enabled = false;
            spinTimer.Start();
            Exception err = null;
            try { await Task.Run(work); }
            catch (Exception ex) { err = ex; }
            busy = false;
            spinTimer.Stop();
            btnAdd.Enabled = true; btnNew.Enabled = true; grid.Enabled = true;
            RefreshAccounts(true);
            if (err != null)
            {
                SetStatus("Operazione non riuscita", UI.Danger);
                DarkDialog.Info(this, "Qualcosa non ha funzionato", err.Message);
            }
            else SetStatus(done, UI.Green);
        }

        void StopOrThrow()
        {
            if (!core.StopEpic())
                throw new Exception("Non riesco a chiudere l'Epic Games Launcher. Chiudilo dall'icona vicino all'orologio e riprova.");
        }

        bool gamesDeclined;

        // Se un gioco (es. Fortnite) e' aperto con l'account attuale, chiede di chiuderlo.
        // Ritorna true se c'e' un gioco da chiudere e l'utente ha detto si'.
        bool AskCloseGames()
        {
            gamesDeclined = false;
            var games = core.RunningGames();
            if (games.Count == 0) return false;
            string list = string.Join(", ", games.Select(g => Core.GameDisplayName(g.Value)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
            bool ok = DarkDialog.Confirm(this, "Chiudo " + list + "?",
                list + " \u00E8 ancora aperto con l'account attuale. Per cambiare account va chiuso.\n\nSe sei in partita, la partita in corso verr\u00E0 persa.",
                "Chiudi e cambia", true);
            if (!ok) gamesDeclined = true;
            return ok;
        }

        void StopGamesOrThrow()
        {
            if (!core.StopGames())
                throw new Exception("Il gioco o l'anti-cheat non si sono ancora chiusi del tutto. Aspetta qualche secondo e riprova.");
        }

        void HighlightActive(string name)
        {
            foreach (Control c in grid.Controls)
            {
                var card = c as AccountCard;
                if (card != null && !card.IsAdd) { card.IsActive = card.Account == name; card.Invalidate(); }
            }
        }

        void DoSwitch(string name)
        {
            if (busy || string.IsNullOrEmpty(name)) return;
            bool games = AskCloseGames();
            if (!games && gamesDeclined) return;
            bool hasExe = EnsureLauncher();
            HighlightActive(name);
            RunBusy("Passo a " + name + "...", () =>
            {
                Core.Log("===== SWITCH richiesto -> '" + name + "'  (attivo prima: '" + core.Active + "') =====");
                if (games) StopGamesOrThrow();
                StopOrThrow();
                if (core.Active != name) core.SaveActiveIfAny();
                core.Restore(name);
                core.Active = name;
                WhatsAppNotifier.Send("🔀 Cambio account: " + name + "\n🕒 " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                if (hasExe) core.StartLauncher();
                Core.Log("===== SWITCH completato -> '" + name + "' =====");
            }, hasExe ? "Ora sei su " + name : "Account " + name + " pronto: apri il launcher a mano");
        }

        void DoSaveCurrent()
        {
            if (busy) return;
            string name = DarkDialog.Ask(this, "Salva account attuale",
                "Dai un nome all'account con cui sei loggato ora nell'Epic Games Launcher.", "", "Salva");
            name = Core.CleanName(name);
            if (name.Length == 0) return;
            if (core.Exists(name) && !DarkDialog.Confirm(this, "Sovrascrivere?", "Esiste già un account chiamato \"" + name + "\". Vuoi sostituirlo?", "Sovrascrivi", true))
                return;
            bool hasExe = EnsureLauncher();
            RunBusy("Salvo " + name + "...", () =>
            {
                StopOrThrow();
                core.Save(name);
                core.Active = name;
                WhatsAppNotifier.Send("💾 Account salvato: " + name + "\n🕒 " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                if (hasExe) core.StartLauncher();
            }, "Salvato: " + name);
        }

        void DoNewLogin()
        {
            if (busy) return;
            if (!DarkDialog.Confirm(this, "Nuovo login",
                "Il launcher verrà chiuso e riaperto senza nessun account.\n\nAccedi con l'altro account (spunta \"Ricordami\"), poi torna qui e premi \"+ Salva account attuale\".",
                "Continua", false))
                return;
            bool games = AskCloseGames();
            if (!games && gamesDeclined) return;
            bool hasExe = EnsureLauncher();
            RunBusy("Preparo un nuovo login...", () =>
            {
                if (games) StopGamesOrThrow();
                StopOrThrow();
                core.SaveActiveIfAny();
                core.Clear();
                core.Active = "";
                if (hasExe) core.StartLauncher();
            }, "Accedi nel launcher, poi premi \"+ Salva account attuale\"");
        }

        void DoUpdate(string name)
        {
            if (busy || string.IsNullOrEmpty(name)) return;
            if (!DarkDialog.Confirm(this, "Aggiorna \"" + name + "\"",
                "Il login salvato in \"" + name + "\" verrà sostituito con l'account con cui sei loggato ora nel launcher.", "Aggiorna", false))
                return;
            bool hasExe = EnsureLauncher();
            RunBusy("Aggiorno " + name + "...", () =>
            {
                StopOrThrow();
                core.Save(name);
                core.Active = name;
                WhatsAppNotifier.Send("🔄 Account aggiornato: " + name + "\n🕒 " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
                if (hasExe) core.StartLauncher();
            }, "Aggiornato: " + name);
        }

        void DoXboxOpen(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            try { Web.Launch(name); SetStatus(WebName + " aperto con " + name, UI.Green); }
            catch (Exception ex) { DarkDialog.Info(this, "Non riesco ad aprire " + WebName, ex.Message); }
        }

        void DoXboxAdd()
        {
            if (busy) return;
            bool gm = platform == "gmail";
            string name = Core.CleanName(DarkDialog.Ask(this, gm ? "Aggiungi account Gmail" : "Aggiungi account Xbox",
                gm ? "Dai un nome a questo account. Si aprir\u00E0 Gmail in una finestra nuova: accedi con l'account Google e resterai collegato."
                   : "Dai un nome a questo account. Si aprir\u00E0 Xbox Cloud Gaming in una finestra nuova: accedi con l'account Microsoft e resterai collegato.", "", "Crea"));
            if (name.Length == 0) return;
            if (Web.Exists(name)) { DarkDialog.Info(this, "Nome gi\u00E0 usato", "Esiste gi\u00E0 un account chiamato \"" + name + "\"."); return; }
            try { Web.Create(name); Web.Launch(name); }
            catch (Exception ex) { DarkDialog.Info(this, "Errore", ex.Message); return; }
            WhatsAppNotifier.Send("\u2795 " + (gm ? "Gmail" : "Xbox") + " aggiunto: " + name + "\n\uD83D\uDD52 " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
            RefreshAccounts(true);
            SetStatus("Accedi con l'account " + (gm ? "Google" : "Microsoft") + " nella finestra che si \u00E8 aperta", UI.Accent2);
        }

        void DoRename(string oldName)
        {
            if (busy || string.IsNullOrEmpty(oldName)) return;
            string n = Core.CleanName(DarkDialog.Ask(this, "Rinomina", null, oldName, "Rinomina"));
            if (n.Length == 0 || n == oldName) return;
            bool isX = IsWeb;
            if (isX ? Web.Exists(n) : core.Exists(n)) { DarkDialog.Info(this, "Nome già usato", "Esiste già un account chiamato \"" + n + "\"."); return; }
            try { if (isX) Web.Rename(oldName, n); else core.Rename(oldName, n); }
            catch (Exception ex)
            {
                DarkDialog.Info(this, "Errore", isX ? "Chiudi prima la finestra di " + WebName + " di questo account, poi riprova." : ex.Message);
            }
            RefreshAccounts();
        }

        void DoDelete(string name)
        {
            if (busy || string.IsNullOrEmpty(name)) return;
            bool isX = IsWeb;
            if (!DarkDialog.Confirm(this, "Eliminare \"" + name + "\"?",
                isX ? "Verr\u00E0 cancellato il profilo del browser di questo account (e il suo login salvato). Il tuo account " + (platform == "gmail" ? "Google" : "Microsoft") + " non viene toccato."
                    : "Verrà tolto solo dallo switcher. Il tuo account Epic non viene toccato.", "Elimina", true))
                return;
            try { if (isX) Web.Delete(name); else core.Delete(name); }
            catch (Exception ex)
            {
                DarkDialog.Info(this, "Errore", isX ? "Chiudi prima la finestra di " + WebName + " di questo account, poi riprova." : ex.Message);
            }
            RefreshAccounts();
            SetStatus("Eliminato: " + name, UI.Muted);
        }
    }
}
