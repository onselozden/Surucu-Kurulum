using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Sürücü Kurulum")]
[assembly: AssemblyProduct("Sürücü Kurulum")]
[assembly: AssemblyCompany("Önsel Özden")]
[assembly: AssemblyCopyright("Hazırlayan: Önsel Özden")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

static class Program
{
    [STAThread]
    static void Main()
    {
        Guncelleme.Basla();
        bool yonetici = false;
        try { yonetici = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); } catch { }
        if (!yonetici)
        {
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true, Verb = "runas" }); }
            catch { MessageBox.Show("Program yönetici izniyle çalışmalı.", "Sürücü Kurulum", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            return;
        }
        try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072 | (System.Net.SecurityProtocolType)12288; }
        catch { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new AnaForm());
    }
}

class Tema
{
    public Color Zemin, Kart, Yazi, Soluk, Vurgu, Kenar, Basari, Hata;
    public bool Koyu;
    public static readonly Tema Acik = new Tema { Zemin = Color.FromArgb(245, 247, 250), Kart = Color.White, Yazi = Color.FromArgb(20, 24, 31), Soluk = Color.FromArgb(110, 118, 130), Vurgu = Color.FromArgb(10, 92, 255), Kenar = Color.FromArgb(220, 224, 230), Basari = Color.FromArgb(0, 140, 70), Hata = Color.FromArgb(200, 40, 40), Koyu = false };
    public static readonly Tema KoyuT = new Tema { Zemin = Color.FromArgb(20, 24, 31), Kart = Color.FromArgb(32, 37, 46), Yazi = Color.FromArgb(235, 238, 243), Soluk = Color.FromArgb(150, 158, 170), Vurgu = Color.FromArgb(40, 115, 255), Kenar = Color.FromArgb(55, 62, 74), Basari = Color.FromArgb(60, 200, 120), Hata = Color.FromArgb(255, 90, 90), Koyu = true };
}

static class Logo
{
    static Image img;
    public static Image Al()
    {
        if (img == null)
        {
            var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo96.png");
            if (s != null) img = Image.FromStream(s);
        }
        return img;
    }
    public static Icon Ikon() { try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { return null; } }
}

static class Ayar
{
    const string Yol = @"Software\SurucuKurulum";
    public static string Oku(string ad, string vars)
    {
        try { using (var k = Registry.CurrentUser.OpenSubKey(Yol)) { if (k != null) { var v = k.GetValue(ad) as string; if (v != null) return v; } } } catch { }
        return vars;
    }
    public static void Yaz(string ad, string deger) { try { using (var k = Registry.CurrentUser.CreateSubKey(Yol)) k.SetValue(ad, deger); } catch { } }
}

// Windows Update Agent (COM) yardımcıları
static class WU
{
    public static object Yeni(string progId) { return Activator.CreateInstance(Type.GetTypeFromProgID(progId, true)); }
    public static object Al(object o, string ad) { return o.GetType().InvokeMember(ad, BindingFlags.GetProperty, null, o, null); }
    public static void Ver(object o, string ad, object deger) { o.GetType().InvokeMember(ad, BindingFlags.SetProperty, null, o, new[] { deger }); }
    public static object Cagir(object o, string ad, params object[] a) { return o.GetType().InvokeMember(ad, BindingFlags.InvokeMethod, null, o, a); }
    public static object Eleman(object koleksiyon, int i) { return koleksiyon.GetType().InvokeMember("Item", BindingFlags.GetProperty, null, koleksiyon, new object[] { i }); }
    public static string Yazi(object o, string ad) { try { var v = Al(o, ad); return v == null ? "" : v.ToString(); } catch { return ""; } }
}

class AnaForm : Form
{
    Tema tema;
    MenuStrip menu;
    ToolStripMenuItem miAcik, miKoyu;
    Label lblBaslik, lblAlt, lblAd, lblIslem;
    ListView lv;
    ProgressBar pb;
    Button btnTara, btnTumu, btnKur;
    bool calisiyor, tariyor;

    ListView ListeYap(int y, int h, string c2)
    {
        var l = new ListView
        {
            Location = new Point(20, y), Size = new Size(600, h),
            View = View.Details, CheckBoxes = true, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.Nonclickable,
            BorderStyle = BorderStyle.FixedSingle, OwnerDraw = true, ShowItemToolTips = true
        };
        l.Columns.Add("Sürücü", 330);
        l.Columns.Add(c2, 110);
        l.Columns.Add("", 0);
        l.Columns.Add("Durum", 136);
        if (c2 == "Sınıf") { l.Columns[0].Width = 300; l.Columns[2].Text = "Tarih"; l.Columns[2].Width = 80; l.Columns[3].Width = 96; }
        l.DrawColumnHeader += (s, e) =>
        {
            using (var b = new SolidBrush(tema.Kenar)) e.Graphics.FillRectangle(b, e.Bounds);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, new Font("Segoe UI", 9f, FontStyle.Bold), new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 6, e.Bounds.Height), tema.Yazi, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        };
        l.DrawItem += (s, e) => { e.DrawDefault = true; };
        l.DrawSubItem += (s, e) => { e.DrawDefault = true; };
        Controls.Add(l);
        return l;
    }

    public AnaForm()
    {
        Text = "Sürücü Kurulum - Önsel";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10f);
        var ik = Logo.Ikon(); if (ik != null) Icon = ik;

        menu = new MenuStrip();
        var mTema = new ToolStripMenuItem("Tema");
        miAcik = new ToolStripMenuItem("Beyaz (açık)", null, delegate { TemaUygula(Tema.Acik, true); });
        miKoyu = new ToolStripMenuItem("Siyah (koyu)", null, delegate { TemaUygula(Tema.KoyuT, true); });
        mTema.DropDownItems.Add(miAcik); mTema.DropDownItems.Add(miKoyu);
        var mHak = new ToolStripMenuItem("Hakkında", null, delegate { using (var h = new HakkindaForm(tema)) h.ShowDialog(this); });
        menu.Items.Add(mTema); menu.Items.Add(mHak);
        Guncelleme.Bagla(this, menu, () => calisiyor && !tariyor); // tarama yarıda kesilebilir, kurulum kesilemez
        MainMenuStrip = menu;

        int y0 = 34, W = 640;
        Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(20, y0 + 6), Size = new Size(48, 48) });
        lblBaslik = new Label { Text = "Sürücü Kurulum", Font = new Font("Segoe UI", 15f, FontStyle.Bold), Location = new Point(78, y0 + 6), AutoSize = true };
        lblAlt = new Label { Text = "Eksik sürücüleri Windows Update'ten bulur ve sessiz kurar.", Font = new Font("Segoe UI", 9f), Location = new Point(80, y0 + 36), AutoSize = true };
        lblAd = new Label { Text = "Önsel", Font = new Font("Segoe UI", 9f, FontStyle.Bold), Location = new Point(W - 90, y0 + 36), Size = new Size(70, 20), TextAlign = ContentAlignment.MiddleRight };
        Controls.Add(lblBaslik); Controls.Add(lblAlt); Controls.Add(lblAd);

        lv = ListeYap(y0 + 70, 320, "Sınıf");

        int y = lv.Bottom + 14;
        lblIslem = new Label { Text = "Hazır", Location = new Point(20, y), Size = new Size(W - 40, 22) };
        pb = new ProgressBar { Location = new Point(20, y + 26), Size = new Size(W - 40, 18) };
        Controls.Add(lblIslem); Controls.Add(pb);

        btnTara = new Button { Text = "Yeniden tara", Location = new Point(20, y + 58), Size = new Size(130, 38), FlatStyle = FlatStyle.Flat };
        btnTara.Click += delegate { Tara(); };
        btnTumu = new Button { Text = "Tümünü seç", Location = new Point(160, y + 58), Size = new Size(130, 38), FlatStyle = FlatStyle.Flat };
        btnTumu.Click += delegate
        {
            bool hepsi = true;
            foreach (ListViewItem i in lv.Items) if (!i.Checked) hepsi = false;
            foreach (ListViewItem i in lv.Items) i.Checked = !hepsi;
        };
        btnKur = new Button { Text = "Kur", Location = new Point(W - 160, y + 58), Size = new Size(140, 38), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = Color.White };
        btnKur.FlatAppearance.BorderSize = 0;
        btnKur.Click += delegate { Kur(); };
        Controls.Add(btnTara); Controls.Add(btnTumu); Controls.Add(btnKur);
        Controls.Add(menu);

        ClientSize = new Size(W, btnKur.Bottom + 18);
        TemaUygula(Ayar.Oku("Tema", "acik") == "koyu" ? Tema.KoyuT : Tema.Acik, false);
        Shown += delegate { Tara(); };
    }

    void TemaUygula(Tema t, bool kaydet)
    {
        tema = t;
        BackColor = t.Zemin;
        menu.BackColor = t.Kart; menu.ForeColor = t.Yazi;
        menu.Renderer = new ToolStripProfessionalRenderer(new MenuRenk(t));
        foreach (ToolStripItem i_ in menu.Items)
        { var m = i_ as ToolStripMenuItem; if (m == null) continue;
            m.ForeColor = t.Yazi;
            foreach (ToolStripItem a in m.DropDownItems) { a.BackColor = t.Kart; a.ForeColor = t.Yazi; }
        }
        miAcik.Checked = !t.Koyu; miKoyu.Checked = t.Koyu;
        lblBaslik.ForeColor = t.Yazi; lblAlt.ForeColor = t.Soluk; lblAd.ForeColor = t.Soluk; lblIslem.ForeColor = t.Yazi;
        foreach (var l in new[] { lv })
        {
            l.BackColor = t.Kart; l.ForeColor = t.Yazi;
            foreach (ListViewItem i in l.Items) DurumRenk(i);
            l.Invalidate();
        }
        btnKur.BackColor = t.Vurgu;
        foreach (var b in new[] { btnTara, btnTumu }) { b.BackColor = t.Kart; b.ForeColor = t.Yazi; b.FlatAppearance.BorderColor = t.Kenar; }
        if (kaydet) Ayar.Yaz("Tema", t.Koyu ? "koyu" : "acik");
    }

    void DurumRenk(ListViewItem i)
    {
        string d = i.SubItems[3].Text;
        i.UseItemStyleForSubItems = false;
        for (int k = 0; k < 3; k++) i.SubItems[k].ForeColor = tema.Yazi;
        i.SubItems[3].ForeColor = d.StartsWith("✓") || d == "Güncel" ? tema.Basari : d.StartsWith("✗") || d.Contains("hata") || d.Contains("bulunamadı") ? tema.Hata
            : d.StartsWith("Yeni") ? tema.Vurgu : d == "Bekliyor" || d == "" || d.Contains("açılır") || d.Contains("Sessiz") || d.Contains("Kurulur") ? tema.Soluk : tema.Vurgu;
        foreach (ListViewItem.ListViewSubItem s in i.SubItems) s.BackColor = tema.Kart;
    }

    void UI(Action a) { if (IsHandleCreated) BeginInvoke(a); }

    void Mesgul(bool m, string yazi)
    {
        calisiyor = m; if (!m) tariyor = false;
        btnTara.Enabled = btnTumu.Enabled = btnKur.Enabled = !m;
        if (yazi != null) lblIslem.Text = yazi;
    }

    void Tara()
    {
        tariyor = true; Mesgul(true, "Windows Update'te eksik sürücüler aranıyor... (birkaç dakika sürebilir)");
        lv.Items.Clear();
        pb.Style = ProgressBarStyle.Marquee;

        var th = new Thread(() =>
        {
            // 2) Windows Update
            var liste = new List<object>();
            var satirlar = new List<string[]>();
            string hata = null;
            try
            {
                object oturum = WU.Yeni("Microsoft.Update.Session");
                WU.Ver(oturum, "ClientApplicationID", "Surucu Kurulum");
                object arayici = WU.Cagir(oturum, "CreateUpdateSearcher");
                WU.Ver(arayici, "ServerSelection", 2);
                WU.Ver(arayici, "Online", true);
                object sonuc = WU.Cagir(arayici, "Search", "IsInstalled=0 and Type='Driver' and IsHidden=0");
                object guncel = WU.Al(sonuc, "Updates");
                int n = (int)WU.Al(guncel, "Count");
                for (int i = 0; i < n; i++)
                {
                    object u = WU.Eleman(guncel, i);
                    string tarih = "";
                    try { var d = WU.Al(u, "DriverVerDate"); if (d is DateTime) tarih = ((DateTime)d).ToString("dd.MM.yyyy"); } catch { }
                    liste.Add(u);
                    satirlar.Add(new[] { WU.Yazi(u, "Title"), WU.Yazi(u, "DriverClass"), tarih, (WU.Yazi(u, "DriverManufacturer") + " " + WU.Yazi(u, "DriverModel")).Trim() });
                }
            }
            catch (Exception ex)
            {
                var ie = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                hata = ie.Message;
            }

            UI(() =>
            {
                pb.Style = ProgressBarStyle.Continuous; pb.Value = 0;
                for (int i = 0; i < liste.Count; i++)
                {
                    var r = satirlar[i];
                    var it = new ListViewItem(new[] { r[0], r[1], r[2], "" }) { Checked = true, Tag = liste[i], ToolTipText = r[3] };
                    lv.Items.Add(it); DurumRenk(it);
                }
                Mesgul(false, hata != null ? "Arama hatası: " + hata
                    : liste.Count == 0 ? "Eksik sürücü bulunamadı. Sistem güncel."
                    : liste.Count + " sürücü bulundu. Seç ve Kur'a bas.");
                btnKur.Enabled = btnTumu.Enabled = liste.Count > 0;
            });
        });
        th.IsBackground = true;
        th.Start();
    }

    void Kur()
    {
        var wu = new List<ListViewItem>();
        foreach (ListViewItem i in lv.Items) if (i.Checked && !i.SubItems[3].Text.StartsWith("✓")) wu.Add(i);
        if (wu.Count == 0) { MessageBox.Show(this, "En az bir sürücü seç.", Text); return; }

        Mesgul(true, "Başlıyor...");
        foreach (var i in wu) { i.SubItems[3].Text = "Bekliyor"; DurumRenk(i); }
        pb.Style = ProgressBarStyle.Continuous; pb.Maximum = wu.Count * 100; pb.Value = 0;

        var wuIs = new List<KeyValuePair<ListViewItem, object>>();
        foreach (var i in wu) wuIs.Add(new KeyValuePair<ListViewItem, object>(i, i.Tag));
        int toplam = wu.Count;

        var th = new Thread(() =>
        {
            int ok = 0, sira = 0; bool yenidenBaslat = false;

            // Windows Update
            object oturum = null;
            if (wuIs.Count > 0)
            {
                try { oturum = WU.Yeni("Microsoft.Update.Session"); WU.Ver(oturum, "ClientApplicationID", "Surucu Kurulum"); }
                catch { }
            }
            foreach (var p in wuIs)
            {
                var it = p.Key; var u = p.Value; sira++; int s = sira;
                string ad = it.SubItems[0].Text;
                Action<string> durum = m => UI(() => { it.SubItems[3].Text = m; DurumRenk(it); lblIslem.Text = s + "/" + toplam + " " + m + ": " + ad; });
                try
                {
                    if (oturum == null) throw new Exception("Windows Update açılamadı");
                    try { if (!(bool)WU.Al(u, "EulaAccepted")) WU.Cagir(u, "AcceptEula"); } catch { }
                    object kol = WU.Yeni("Microsoft.Update.UpdateColl");
                    WU.Cagir(kol, "Add", u);
                    durum("İndiriliyor");
                    object ind = WU.Cagir(oturum, "CreateUpdateDownloader");
                    WU.Ver(ind, "Updates", kol);
                    int irk = (int)WU.Al(WU.Cagir(ind, "Download"), "ResultCode");
                    UI(() => pb.Value = Math.Min(pb.Maximum, (s - 1) * 100 + 50));
                    if (irk != 2 && irk != 3) throw new Exception("İndirme başarısız (" + irk + ")");
                    durum("Kuruluyor");
                    object kur = WU.Cagir(oturum, "CreateUpdateInstaller");
                    try { WU.Ver(kur, "AllowSourcePrompts", false); } catch { }
                    try { WU.Ver(kur, "ForceQuiet", true); } catch { }
                    WU.Ver(kur, "Updates", kol);
                    object kr = WU.Cagir(kur, "Install");
                    int krk = (int)WU.Al(kr, "ResultCode");
                    try { if ((bool)WU.Al(kr, "RebootRequired")) yenidenBaslat = true; } catch { }
                    if (krk != 2 && krk != 3) throw new Exception("Kurulum başarısız (" + krk + ")");
                    ok++;
                    UI(() => { it.SubItems[3].Text = "✓ Kuruldu"; it.Checked = false; DurumRenk(it); });
                }
                catch (Exception ex)
                {
                    var ie = ex is TargetInvocationException && ex.InnerException != null ? ex.InnerException : ex;
                    string m = ie.Message;
                    UI(() => { it.SubItems[3].Text = "✗ Hata"; it.ToolTipText = m; DurumRenk(it); });
                }
                UI(() => pb.Value = Math.Min(pb.Maximum, s * 100));
            }

            int b = ok; bool yb = yenidenBaslat;
            UI(() =>
            {
                Mesgul(false, "Bitti: " + b + " / " + toplam + " sürücü kuruldu" + (yb ? " · yeniden başlatma gerekli" : ""));
                pb.Style = ProgressBarStyle.Continuous; pb.Value = pb.Maximum;
                if (yb && MessageBox.Show(this, "Sürücülerin tamamlanması için bilgisayar yeniden başlatılmalı. Şimdi yeniden başlatılsın mı?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 5") { CreateNoWindow = true, UseShellExecute = false });
            });
        });
        th.IsBackground = true;
        th.Start();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (calisiyor && !(tariyor && Guncelleme.Kapaniyor) && MessageBox.Show(this, "İşlem sürüyor. Yine de kapatılsın mı?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            e.Cancel = true;
        base.OnFormClosing(e);
    }
}

class MenuRenk : ProfessionalColorTable
{
    Tema t;
    public MenuRenk(Tema t) { this.t = t; UseSystemColors = false; }
    public override Color MenuStripGradientBegin { get { return t.Kart; } }
    public override Color MenuStripGradientEnd { get { return t.Kart; } }
    public override Color ToolStripDropDownBackground { get { return t.Kart; } }
    public override Color ImageMarginGradientBegin { get { return t.Kart; } }
    public override Color ImageMarginGradientMiddle { get { return t.Kart; } }
    public override Color ImageMarginGradientEnd { get { return t.Kart; } }
    public override Color MenuItemSelected { get { return t.Kenar; } }
    public override Color MenuItemSelectedGradientBegin { get { return t.Kenar; } }
    public override Color MenuItemSelectedGradientEnd { get { return t.Kenar; } }
    public override Color MenuItemPressedGradientBegin { get { return t.Kenar; } }
    public override Color MenuItemPressedGradientEnd { get { return t.Kenar; } }
    public override Color MenuItemBorder { get { return t.Kenar; } }
    public override Color MenuBorder { get { return t.Kenar; } }
    public override Color CheckBackground { get { return t.Kenar; } }
    public override Color CheckSelectedBackground { get { return t.Kenar; } }
}

class HakkindaForm : Form
{
    public HakkindaForm(Tema t)
    {
        Text = "Hakkında";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(340, 260);
        Font = new Font("Segoe UI", 10f);
        BackColor = t.Zemin;
        var ik = Logo.Ikon(); if (ik != null) Icon = ik;
        var pbx = new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(80, 80), Location = new Point(130, 20) };
        var ad = new Label { Text = "Sürücü Kurulum", Font = new Font("Segoe UI", 13f, FontStyle.Bold), ForeColor = t.Yazi, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 108), Size = new Size(340, 28) };
        var sur = new Label { Text = "Sürüm 1.1", ForeColor = t.Soluk, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 136), Size = new Size(340, 22) };
        var haz = new Label { Text = "Hazırlayan: Önsel Özden", Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = t.Yazi, TextAlign = ContentAlignment.MiddleCenter, Location = new Point(0, 166), Size = new Size(340, 24) };
        var tamam = new Button { Text = "Tamam", DialogResult = DialogResult.OK, Size = new Size(100, 32), Location = new Point(120, 210), FlatStyle = FlatStyle.Flat, BackColor = t.Vurgu, ForeColor = Color.White };
        tamam.FlatAppearance.BorderSize = 0;
        AcceptButton = tamam; CancelButton = tamam;
        Controls.AddRange(new Control[] { pbx, ad, sur, haz, tamam });
    }
}
