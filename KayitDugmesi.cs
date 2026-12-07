// Kayıt Düğmesi: YZ-Kanal OBS kaydını tek düğmeyle başlatıp durdurur.
// Derleme: derle.cmd (Windows'ta hazır gelen .NET Framework csc.exe, C# 5).
// Pencere SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE) ile ekran kaydının dışında tutulur.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        try { if (!SetProcessDpiAwarenessContext(new IntPtr(-4))) SetProcessDPIAware(); }
        catch { try { SetProcessDPIAware(); } catch { } }

        // Görünüm görseli: pencerenin bekleme ve kayıt hâlini PNG olarak çizer, pencere açmaz.
        if (args.Length >= 2 && args[0] == "--gorunum") { Cizim.GorunumKaydet(args[1]); return; }

        bool yeni;
        using (var m = new Mutex(true, "ICEAOS-YZKanal-KayitDugmesi", out yeni))
        {
            if (!yeni) return;
            Application.EnableVisualStyles();
            bool yakalamaAcik = args.Contains("--yakala-acik"); // yalnız deneme: kayıtta görünür
            Application.Run(new DugmeFormu(yakalamaAcik));
        }
    }
}

enum Durum { Bekliyor, Basliyor, Kayitta, Duruyor }

// Bütün çizim burada; form yalnız durumu verir. Koordinatlar 96 DPI mantıksal piksel.
static class Cizim
{
    public const int G = 236, Y = 96;
    public static readonly Color Kagit = Color.FromArgb(0xF3, 0xEA, 0xD9);
    public static readonly Color KagitAcik = Color.FromArgb(0xFB, 0xF5, 0xEA);
    public static readonly Color KagitSoluk = Color.FromArgb(0xE6, 0xD9, 0xC1);
    public static readonly Color Murekkep = Color.FromArgb(0x2A, 0x21, 0x1B);
    public static readonly Color Kiremit = Color.FromArgb(0xB8, 0x32, 0x1C);
    public static readonly Color Gri = Color.FromArgb(0x9C, 0x91, 0x85);

    public static readonly RectangleF Kart = new RectangleF(2, 2, 226, 86);
    public static readonly RectangleF Dugme = new RectangleF(94, 22, 120, 40);
    public static readonly RectangleF Kapat = new RectangleF(208, 6, 18, 16);
    public static readonly RectangleF Klasor = new RectangleF(187, 6, 19, 16);

    public class Sahne
    {
        public Durum Durum;
        public string Sure = "00:00";
        public string Mesaj;          // alt şerit; null ise kılıç süsü
        public bool MesajUyari;
        public float Nabiz;           // 0..1
        public bool DugmeUstunde, DugmeBasili, KapatUstunde, KlasorUstunde;
        // Klasör düğmesi yalnız beklerken görünür (kayıt sürerken Gezgin penceresi kayda girmesin).
        public bool KlasorGorunur { get { return Durum == Durum.Bekliyor; } }
    }

    // Elle çizilmiş gibi hafif düzensiz yuvarlak dikdörtgen. Köşe yarıçapları farklı, kenarlar azıcık eğik.
    static GraphicsPath ElCizimi(RectangleF r, float a, float b, float c, float d, float egri)
    {
        var p = new GraphicsPath();
        float x = r.X, y = r.Y, w = r.Width, h = r.Height;
        p.AddArc(x, y, a * 2, a * 2, 180, 90);
        p.AddBezier(x + a, y, x + w * 0.35f, y - egri, x + w * 0.7f, y + egri * 0.6f, x + w - b, y);
        p.AddArc(x + w - b * 2, y, b * 2, b * 2, 270, 90);
        p.AddBezier(x + w, y + b, x + w + egri * 0.7f, y + h * 0.4f, x + w - egri * 0.3f, y + h * 0.7f, x + w, y + h - c);
        p.AddArc(x + w - c * 2, y + h - c * 2, c * 2, c * 2, 0, 90);
        p.AddBezier(x + w - c, y + h, x + w * 0.6f, y + h + egri * 0.8f, x + w * 0.3f, y + h - egri * 0.4f, x + d, y + h);
        p.AddArc(x, y + h - d * 2, d * 2, d * 2, 90, 90);
        p.AddBezier(x, y + h - d, x - egri * 0.6f, y + h * 0.6f, x + egri * 0.4f, y + h * 0.3f, x, y + a);
        p.CloseFigure();
        return p;
    }

    static Font font(float px) { return new Font("Segoe UI", px, FontStyle.Bold, GraphicsUnit.Pixel); }

    public static Bitmap Ciz(Sahne s, float olcek)
    {
        int gw = (int)Math.Ceiling(G * olcek), gy = (int)Math.Ceiling(Y * olcek);
        var bmp = new Bitmap(gw, gy, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.ScaleTransform(olcek, olcek);

            // Kart: mürekkep gölge (çıkartma hissi), kâğıt zemin, kontur.
            using (var kart = ElCizimi(Kart, 15, 12, 17, 13, 1.1f))
            {
                using (var golge = (GraphicsPath)kart.Clone())
                using (var mt = new Matrix())
                {
                    mt.Translate(3, 3); golge.Transform(mt);
                    using (var br = new SolidBrush(Murekkep)) g.FillPath(br, golge);
                }
                using (var br = new SolidBrush(Kagit)) g.FillPath(br, kart);
                // Kâğıt dokusu: sabit tohumla birkaç soluk lif.
                var rnd = new Random(7);
                g.SetClip(kart);
                for (int i = 0; i < 70; i++)
                {
                    float px = 4 + (float)rnd.NextDouble() * 222, py = 4 + (float)rnd.NextDouble() * 82;
                    using (var br = new SolidBrush(Color.FromArgb(10 + rnd.Next(12), Murekkep)))
                        g.FillEllipse(br, px, py, 1.1f + (float)rnd.NextDouble(), 0.8f);
                }
                g.ResetClip();
                using (var pen = new Pen(Murekkep, 2f) { LineJoin = LineJoin.Round }) g.DrawPath(pen, kart);
            }

            bool kayitta = s.Durum == Durum.Kayitta;

            // Durum noktası.
            float nx = 21, ny = 42, nr = 6;
            if (kayitta)
            {
                float hr = nr + 2 + s.Nabiz * 5;
                using (var br = new SolidBrush(Color.FromArgb((int)(110 * (1 - s.Nabiz)), Kiremit)))
                    g.FillEllipse(br, nx - hr, ny - hr, hr * 2, hr * 2);
                int a = 255 - (int)(70 * Math.Sin(s.Nabiz * Math.PI));
                using (var br = new SolidBrush(Color.FromArgb(a, Kiremit))) g.FillEllipse(br, nx - nr, ny - nr, nr * 2, nr * 2);
            }
            else
            {
                using (var br = new SolidBrush(Gri)) g.FillEllipse(br, nx - nr, ny - nr, nr * 2, nr * 2);
            }
            using (var pen = new Pen(Murekkep, 1.6f)) g.DrawEllipse(pen, nx - nr, ny - nr, nr * 2, nr * 2);

            // Süre.
            using (var f = font(s.Sure.Length > 5 ? 14f : 17f))
            using (var br = new SolidBrush(kayitta ? Murekkep : Color.FromArgb(150, Murekkep)))
            {
                var sf = new StringFormat { LineAlignment = StringAlignment.Center };
                g.DrawString(s.Sure, f, br, new RectangleF(31, 28, 64, 28), sf);
            }

            // Ana düğme.
            RectangleF d = Dugme;
            float kalk = s.DugmeBasili ? 2.5f : (s.DugmeUstunde ? -1f : 0f);
            float golgeY = s.DugmeBasili ? 0.5f : (s.DugmeUstunde ? 4f : 3f);
            var yuz = new RectangleF(d.X, d.Y + kalk, d.Width, d.Height);
            using (var dp = ElCizimi(yuz, 13, 15, 12, 14, 0.8f))
            {
                using (var golge = (GraphicsPath)dp.Clone())
                using (var mt = new Matrix())
                {
                    mt.Translate(0, golgeY); golge.Transform(mt);
                    using (var br = new SolidBrush(Murekkep)) g.FillPath(br, golge);
                }
                Color dolgu, yazi;
                string metin;
                if (s.Durum == Durum.Bekliyor) { dolgu = Kiremit; yazi = KagitAcik; metin = "Kaydı başlat"; }
                else if (kayitta) { dolgu = KagitAcik; yazi = Murekkep; metin = "Durdur"; }
                else { dolgu = KagitSoluk; yazi = Color.FromArgb(170, Murekkep); metin = s.Durum == Durum.Basliyor ? "Başlıyor…" : "Duruyor…"; }
                using (var br = new SolidBrush(dolgu)) g.FillPath(br, dp);
                using (var pen = new Pen(Murekkep, 2f) { LineJoin = LineJoin.Round }) g.DrawPath(pen, dp);

                using (var f = font(14f))
                {
                    var olc = g.MeasureString(metin, f, 200, StringFormat.GenericTypographic);
                    bool simge = s.Durum == Durum.Bekliyor || kayitta;
                    float sw = simge ? 15 : 0;
                    float tx = yuz.X + (yuz.Width - olc.Width - sw) / 2f;
                    float cy = yuz.Y + yuz.Height / 2f;
                    if (s.Durum == Durum.Bekliyor)
                        using (var br = new SolidBrush(KagitAcik)) g.FillEllipse(br, tx, cy - 4.5f, 9, 9);
                    else if (kayitta)
                        using (var br = new SolidBrush(Kiremit)) g.FillRectangle(br, tx + 0.5f, cy - 4f, 8, 8);
                    using (var br = new SolidBrush(yazi))
                        g.DrawString(metin, f, br, tx + sw, cy - olc.Height / 2f - 0.5f, StringFormat.GenericTypographic);
                }
            }

            // Klasör simgesi (kayıt klasörünü açar).
            if (s.KlasorGorunur)
            {
                float fx = Klasor.X + Klasor.Width / 2f, fy = Klasor.Y + Klasor.Height / 2f;
                if (s.KlasorUstunde)
                    using (var br = new SolidBrush(Color.FromArgb(40, Kiremit))) g.FillEllipse(br, fx - 9, fy - 8.5f, 18, 17);
                using (var p = new GraphicsPath())
                {
                    float l = fx - 6.5f, t = fy - 4.5f, r = fx + 6.5f, b = fy + 4.8f;
                    p.AddLine(l, b, l, t);
                    p.AddLine(l, t, l + 4.6f, t);
                    p.AddLine(l + 4.6f, t, l + 6f, t + 1.6f);
                    p.AddLine(l + 6f, t + 1.6f, r, t + 1.6f);
                    p.AddLine(r, t + 1.6f, r, b);
                    p.CloseFigure();
                    using (var pen = new Pen(s.KlasorUstunde ? Kiremit : Color.FromArgb(190, Murekkep), 1.5f) { LineJoin = LineJoin.Round })
                    {
                        g.DrawPath(pen, p);
                        g.DrawLine(pen, l, t + 3.6f, r, t + 3.6f);
                    }
                }
            }

            // Kapat işareti.
            float kx = Kapat.X + Kapat.Width / 2f, ky = Kapat.Y + Kapat.Height / 2f;
            if (s.KapatUstunde)
                using (var br = new SolidBrush(Color.FromArgb(40, Kiremit))) g.FillEllipse(br, kx - 8, ky - 8, 16, 16);
            using (var pen = new Pen(s.KapatUstunde ? Kiremit : Color.FromArgb(190, Murekkep), 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(pen, kx - 3.5f, ky - 3.5f, kx + 3.5f, ky + 3.5f);
                g.DrawLine(pen, kx + 3.6f, ky - 3.4f, kx - 3.4f, ky + 3.6f);
            }

            // Alt şerit: mesaj ya da ince kılıç çizgisi.
            if (!string.IsNullOrEmpty(s.Mesaj))
            {
                using (var f = font(s.Mesaj.Length > 24 ? 10f : 11f))
                using (var br = new SolidBrush(s.MesajUyari ? Kiremit : Murekkep))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                    g.DrawString(s.Mesaj, f, br, new RectangleF(8, 68, 214, 17), sf);
                }
            }
            else
            {
                var renk = Color.FromArgb(150, Murekkep);
                using (var pen = new Pen(renk, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Flat })
                    g.DrawLine(pen, 16, 77.4f, 37, 77);              // kabza
                using (var pen = new Pen(KagitAcik, 1f))
                    for (float i = 19; i < 36; i += 4) g.DrawLine(pen, i, 75.6f, i + 2, 78.6f); // kabza sargısı
                using (var br = new SolidBrush(renk)) g.FillEllipse(br, 37.5f, 73.5f, 3.6f, 7.5f); // tsuba
                using (var p = new GraphicsPath())
                {
                    p.AddBezier(41.5f, 76.2f, 80, 75.4f, 125, 74.6f, 166, 72.4f);   // ağzın üst çizgisi
                    p.AddBezier(166, 72.4f, 162, 74.6f, 158, 76.2f, 150, 77.3f);
                    p.AddBezier(150, 77.3f, 112, 78.4f, 76, 78.6f, 41.5f, 78.4f);
                    p.CloseFigure();
                    using (var br = new SolidBrush(Color.FromArgb(120, Murekkep))) g.FillPath(br, p);
                }
            }
        }
        return bmp;
    }

    public static void GorunumKaydet(string yol)
    {
        float o = 2f;
        var a = new Sahne { Durum = Durum.Bekliyor };
        var b = new Sahne { Durum = Durum.Kayitta, Sure = "03:27", Nabiz = 0.35f };
        var c = new Sahne { Durum = Durum.Bekliyor, Mesaj = "03:27 · radar-2026-11-30_19-42-08.mkv" };
        var d = new Sahne { Durum = Durum.Bekliyor, Mesaj = "Kayıt başlamadı", MesajUyari = true };
        var hepsi = new[] { a, b, c, d };
        int pw = (int)(G * o), ph = (int)(Y * o), ara = 28;
        using (var tuval = new Bitmap(ara + (pw + ara) * 2, ara + (ph + ara) * 2))
        using (var g = Graphics.FromImage(tuval))
        {
            g.Clear(Color.FromArgb(0xD9, 0xCF, 0xBF));
            for (int i = 0; i < hepsi.Length; i++)
                using (var bm = Ciz(hepsi[i], o))
                    g.DrawImage(bm, ara + (i % 2) * (pw + ara), ara + (i / 2) * (ph + ara));
            tuval.Save(yol, ImageFormat.Png);
        }
    }
}

class DugmeFormu : Form
{
    // Yollar: exe araclar\kayit-dugmesi içinde durur.
    static readonly string Kok = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\.."));
    static readonly string Radar = Path.Combine(Kok, @"cekim\radar");
    static readonly string DurdurBetigi = Path.Combine(Kok, @"araclar\obs-kayit-durdur.ps1");
    const string ObsKlasor = @"C:\Program Files\obs-studio\bin\64bit";
    const string ObsArg = "--profile \"YZ-Kanal\" --collection \"YZ-Kanal\" --minimize-to-tray --startrecording --disable-shutdown-check";

    [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint a);
    [DllImport("user32.dll")] static extern bool GetWindowDisplayAffinity(IntPtr h, out uint a);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte sc, uint f, UIntPtr e);
    [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref Point pptDst, ref Size psize, IntPtr hdcSrc, ref Point pprSrc, int crKey, ref BLEND pblend, int dwFlags);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }

    readonly bool yakalamaAcik;
    readonly Cizim.Sahne sahne = new Cizim.Sahne();
    readonly System.Windows.Forms.Timer anim = new System.Windows.Forms.Timer { Interval = 40 };
    readonly System.Windows.Forms.Timer yokla = new System.Windows.Forms.Timer { Interval = 500 };
    readonly System.Windows.Forms.Timer mesajSaati = new System.Windows.Forms.Timer();
    float olcek = 1f;
    DateTime kayitBasi, istekZamani;
    HashSet<string> oncekiler;
    string kayitDosyasi;
    bool kapanacak, obsuBizAcdik;
    public bool YakalamaDisli { get; private set; }

    public DugmeFormu(bool yakalamaAcik)
    {
        this.yakalamaAcik = yakalamaAcik;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Text = "Kayıt Düğmesi";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        anim.Tick += delegate { sahne.Nabiz = (float)((DateTime.Now.TimeOfDay.TotalMilliseconds % 1600) / 1600.0); SureyiYaz(); Ciz(); };
        yokla.Tick += delegate { Yokla(); };
        mesajSaati.Tick += delegate { mesajSaati.Stop(); sahne.Mesaj = null; Ciz(); };
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x80; // WS_EX_LAYERED | WS_EX_TOOLWINDOW (Alt+Tab'da da görünmez)
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!yakalamaAcik) YakalamaDisli = SetWindowDisplayAffinity(Handle, 0x11); // WDA_EXCLUDEFROMCAPTURE
        try { olcek = GetDpiForWindow(Handle) / 96f; } catch { olcek = DeviceDpi / 96f; }
        var alan = Screen.PrimaryScreen.WorkingArea;
        int w = (int)Math.Ceiling(Cizim.G * olcek), h = (int)Math.Ceiling(Cizim.Y * olcek);
        Bounds = new Rectangle(alan.Right - w - (int)(28 * olcek), alan.Top + (int)(28 * olcek), w, h);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // Açılışta süren bir kayıt varsa onu benimse.
        var obs = Process.GetProcessesByName("obs64");
        var son = SonMkv();
        if (obs.Length > 0 && son != null && Kilitli(son.FullName))
        {
            kayitDosyasi = son.FullName; kayitBasi = son.CreationTime;
            DurumYap(Durum.Kayitta);
        }
        else DurumYap(Durum.Bekliyor);
        yokla.Start();
    }

    // ---- Çizim ----
    void Ciz()
    {
        if (!IsHandleCreated) return;
        using (var bmp = Cizim.Ciz(sahne, olcek))
        {
            IntPtr ekran = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(ekran);
            IntPtr hb = bmp.GetHbitmap(Color.FromArgb(0)), eski = SelectObject(mem, hb);
            var boyut = new Size(bmp.Width, bmp.Height); var kaynak = new Point(0, 0); var yer = new Point(Left, Top);
            var bl = new BLEND { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
            UpdateLayeredWindow(Handle, ekran, ref yer, ref boyut, mem, ref kaynak, 0, ref bl, 2);
            SelectObject(mem, eski); DeleteObject(hb); DeleteDC(mem); ReleaseDC(IntPtr.Zero, ekran);
        }
    }

    static readonly string GunlukYolu = Path.Combine(Path.GetTempPath(), "kayit-dugmesi.log");
    static void Gunluk(string m) { try { File.AppendAllText(GunlukYolu, DateTime.Now.ToString("HH:mm:ss.fff") + " " + m + Environment.NewLine); } catch { } }

    void DurumYap(Durum d)
    {
        Gunluk("durum " + sahne.Durum + " -> " + d + (sahne.Mesaj != null ? " (" + sahne.Mesaj + ")" : ""));
        sahne.Durum = d;
        if (d == Durum.Kayitta) anim.Start(); else anim.Stop();
        if (d == Durum.Bekliyor) sahne.Sure = "00:00";
        Cursor = Cursors.Default;
        Ciz();
    }

    void SureyiYaz()
    {
        if (sahne.Durum != Durum.Kayitta) return;
        var t = DateTime.Now - kayitBasi; if (t < TimeSpan.Zero) t = TimeSpan.Zero;
        sahne.Sure = SureMetni(t);
    }

    static string SureMetni(TimeSpan t)
    {
        return t.TotalHours >= 1 ? string.Format("{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds)
                                 : string.Format("{0:00}:{1:00}", (int)t.TotalMinutes, t.Seconds);
    }

    void Mesaj(string m, bool uyari, int ms)
    {
        sahne.Mesaj = m; sahne.MesajUyari = uyari;
        mesajSaati.Stop();
        if (ms > 0) { mesajSaati.Interval = ms; mesajSaati.Start(); }
        Ciz();
    }

    // ---- Fare ----
    PointF Mantiksal(Point p) { return new PointF(p.X / olcek, p.Y / olcek); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = Mantiksal(e.Location);
        bool du = Cizim.Dugme.Contains(p) && sahne.Durum != Durum.Basliyor && sahne.Durum != Durum.Duruyor;
        bool ku = Cizim.Kapat.Contains(p);
        bool fu = sahne.KlasorGorunur && Cizim.Klasor.Contains(p);
        if (du != sahne.DugmeUstunde || ku != sahne.KapatUstunde || fu != sahne.KlasorUstunde)
        {
            sahne.DugmeUstunde = du; sahne.KapatUstunde = ku; sahne.KlasorUstunde = fu;
            Cursor = du || ku || fu ? Cursors.Hand : Cursors.Default;
            Ciz();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        sahne.DugmeUstunde = sahne.KapatUstunde = sahne.KlasorUstunde = sahne.DugmeBasili = false; Ciz();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        var p = Mantiksal(e.Location);
        if (Cizim.Dugme.Contains(p)) { sahne.DugmeBasili = true; Ciz(); return; }
        if (Cizim.Kapat.Contains(p)) return;
        if (sahne.KlasorGorunur && Cizim.Klasor.Contains(p)) return;
        ReleaseCapture(); SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); // sürükle
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        var p = Mantiksal(e.Location);
        bool basiliydi = sahne.DugmeBasili;
        sahne.DugmeBasili = false;
        if (basiliydi && Cizim.Dugme.Contains(p)) DugmeyeBasildi();
        else if (Cizim.Kapat.Contains(p)) KapatIste();
        else if (sahne.KlasorGorunur && Cizim.Klasor.Contains(p)) KlasoruAc();
        Ciz();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) KapatIste();
    }

    // ---- Kayıt ----
    void DugmeyeBasildi()
    {
        Gunluk("dugme, durum=" + sahne.Durum);
        if (sahne.Durum == Durum.Bekliyor) Baslat();
        else if (sahne.Durum == Durum.Kayitta) Durdur(false);
    }

    void Baslat()
    {
        mesajSaati.Stop(); sahne.Mesaj = null;
        oncekiler = new HashSet<string>(MkvListesi().Select(f => f.FullName), StringComparer.OrdinalIgnoreCase);
        istekZamani = DateTime.Now; kayitDosyasi = null; obsuBizAcdik = false;
        try
        {
            if (Process.GetProcessesByName("obs64").Length == 0)
            {
                var psi = new ProcessStartInfo(Path.Combine(ObsKlasor, "obs64.exe"), ObsArg) { WorkingDirectory = ObsKlasor, UseShellExecute = true };
                Process.Start(psi);
                obsuBizAcdik = true;
                Gunluk("OBS baslatildi");
            }
            else { KisayolGonder(0x78); Gunluk("F9 gonderildi"); } // F9
        }
        catch (Exception ex) { Mesaj("OBS açılamadı: " + ex.Message, true, 8000); return; }
        DurumYap(Durum.Basliyor);
    }

    bool yenidenAciliyor;
    delegate bool PencereSay(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(PencereSay cb, IntPtr p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);

    void YenidenAc()
    {
        yenidenAciliyor = true;
        Gunluk("F9 tutmadi, OBS yeniden aciliyor");
        var t = new Thread(delegate ()
        {
            bool tamam = false;
            try
            {
                foreach (var p in Process.GetProcessesByName("obs64"))
                {
                    uint pid = (uint)p.Id;
                    EnumWindows(delegate (IntPtr h, IntPtr x) { uint q; GetWindowThreadProcessId(h, out q); if (q == pid) PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); return true; }, IntPtr.Zero);
                    p.WaitForExit(15000);
                }
                if (Process.GetProcessesByName("obs64").Length == 0)
                {
                    Process.Start(new ProcessStartInfo(Path.Combine(ObsKlasor, "obs64.exe"), ObsArg) { WorkingDirectory = ObsKlasor, UseShellExecute = true });
                    tamam = true;
                }
            }
            catch { }
            BeginInvoke((MethodInvoker)delegate
            {
                yenidenAciliyor = false;
                if (tamam) { obsuBizAcdik = true; istekZamani = DateTime.Now; Gunluk("OBS yeniden baslatildi"); }
                else { Gunluk("OBS kapanmadi"); DurumYap(Durum.Bekliyor); Mesaj("Kayıt başlamadı (OBS kapanmadı)", true, 8000); }
            });
        });
        t.IsBackground = true; t.Start();
    }

    static void KisayolGonder(byte fTusu)
    {
        byte[] t = { 0x11, 0x12, 0x10 }; // Ctrl, Alt, Shift
        foreach (var k in t) keybd_event(k, 0, 0, UIntPtr.Zero);
        keybd_event(fTusu, 0, 0, UIntPtr.Zero); Thread.Sleep(120);
        keybd_event(fTusu, 0, 2, UIntPtr.Zero);
        foreach (var k in t) keybd_event(k, 0, 2, UIntPtr.Zero);
    }

    // Not: yazılmakta olan dosyanın boyutu klasör listesinde güncellenmez; bu yüzden ölçüt
    // "yeni mkv var ve OBS onu açık tutuyor (kilitli)" olarak alınır.
    int kacirma;
    void Yokla()
    {
        if (sahne.Durum == Durum.Basliyor)
        {
            var yeni = MkvListesi().Where(f => !oncekiler.Contains(f.FullName)).OrderByDescending(f => f.CreationTime).FirstOrDefault();
            if (yeni != null && Kilitli(yeni.FullName))
            {
                kayitDosyasi = yeni.FullName; kayitBasi = yeni.CreationTime; kacirma = 0;
                sahne.Mesaj = null; mesajSaati.Stop();
                Gunluk("kayit dosyasi: " + yeni.Name);
                DurumYap(Durum.Kayitta);
                return;
            }
            double gecen = (DateTime.Now - istekZamani).TotalSeconds;
            // OBS açıkken F9 kısayolu her zaman yakalanmıyor (denemede tutmadı). 3 sn içinde kayıt yoksa
            // OBS nazikçe kapatılıp --startrecording ile yeniden açılır.
            if (!obsuBizAcdik && !yenidenAciliyor && gecen > 3) { YenidenAc(); return; }
            if (yenidenAciliyor) return;
            // OBS açıksa 8 sn; OBS'i biz açtıysak açılış süresi için 20 sn.
            double sinir = obsuBizAcdik ? 20 : 8;
            if (gecen > sinir) { Gunluk("zaman asimi " + gecen.ToString("0.0")); DurumYap(Durum.Bekliyor); Mesaj("Kayıt başlamadı", true, 8000); }
        }
        else if (sahne.Durum == Durum.Bekliyor)
        {
            // Kayıt sonradan başladıysa (geç açılan OBS, OBS içinden başlatma) onu benimse.
            if (Process.GetProcessesByName("obs64").Length == 0) return;
            var son = MkvListesi().OrderByDescending(f => f.CreationTime).FirstOrDefault();
            if (son != null && Kilitli(son.FullName))
            {
                kayitDosyasi = son.FullName; kayitBasi = son.CreationTime; kacirma = 0;
                sahne.Mesaj = null; mesajSaati.Stop();
                Gunluk("suren kayit benimsendi: " + son.Name);
                DurumYap(Durum.Kayitta);
            }
        }
        else if (sahne.Durum == Durum.Kayitta)
        {
            // Kayıt OBS tarafında durduysa (OBS kapandı ya da dosya bırakıldı) beklemeye dön.
            bool suruyor = Process.GetProcessesByName("obs64").Length > 0 && kayitDosyasi != null && Kilitli(kayitDosyasi);
            kacirma = suruyor ? 0 : kacirma + 1;
            if (kacirma >= 3)
            {
                string ad = kayitDosyasi != null ? Path.GetFileName(kayitDosyasi) : "";
                var sure = SureMetni(DateTime.Now - kayitBasi);
                Gunluk("kayit disaridan durdu");
                DurumYap(Durum.Bekliyor);
                Mesaj("Kayıt durdu: " + sure + " · " + ad, true, 8000);
            }
        }
    }

    void Durdur(bool sonraKapan)
    {
        kapanacak |= sonraKapan;
        var bitis = DateTime.Now;
        string dosya = kayitDosyasi;
        bool kayittaydi = sahne.Durum == Durum.Kayitta;
        DurumYap(Durum.Duruyor);
        var t = new Thread(delegate ()
        {
            try
            {
                if (Process.GetProcessesByName("obs64").Length > 0)
                {
                    var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + DurdurBetigi + "\"")
                    { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden, WorkingDirectory = ObsKlasor, RedirectStandardOutput = true };
                    using (var p = Process.Start(psi)) { p.StandardOutput.ReadToEnd(); p.WaitForExit(60000); }
                }
            }
            catch { }
            BeginInvoke((MethodInvoker)delegate
            {
                obsuBizAcdik = false;
                if (kapanacak) { Close(); return; }
                DurumYap(Durum.Bekliyor);
                if (kayittaydi && dosya != null)
                    Mesaj(SureMetni(bitis - kayitBasi) + " · " + Path.GetFileName(dosya), false, 5000);
            });
        });
        t.IsBackground = true; t.Start();
    }

    // Kayıt klasörünü Gezgin'de açar; kayıt varsa son dosya seçili gelir.
    void KlasoruAc()
    {
        try
        {
            var son = SonMkv();
            Gunluk("klasor acildi" + (son != null ? ": " + son.Name : ""));
            if (son != null) Process.Start("explorer.exe", "/select,\"" + son.FullName + "\"");
            else Process.Start("explorer.exe", "\"" + Radar + "\"");
        }
        catch (Exception ex) { Mesaj("Klasör açılamadı: " + ex.Message, true, 6000); }
    }

    void KapatIste()
    {
        Gunluk("kapat, durum=" + sahne.Durum);
        if (sahne.Durum == Durum.Duruyor) { kapanacak = true; return; }
        if (sahne.Durum == Durum.Kayitta || sahne.Durum == Durum.Basliyor || Process.GetProcessesByName("obs64").Length > 0) Durdur(true);
        else Close();
    }

    // ---- Dosya yardımcıları ----
    static IEnumerable<FileInfo> MkvListesi()
    {
        try { return new DirectoryInfo(Radar).GetFiles("*.mkv"); } catch { return new FileInfo[0]; }
    }
    static FileInfo SonMkv() { return MkvListesi().OrderByDescending(f => f.CreationTime).FirstOrDefault(); }
    static bool Kilitli(string f)
    {
        try { using (File.Open(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { } return false; } catch { return true; }
    }
}
