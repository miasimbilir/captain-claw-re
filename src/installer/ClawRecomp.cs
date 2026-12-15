// ClawRecomp: oyuncunun kendi Claw + CrazyHook kopyasından oyunu hazırlar ve başlatır.
// Pakette oyunun ya da CrazyHook'un dosyası YOKTUR; resmî dosyalar oyuncudan gelir, üstüne bizim dosyalar ve farklar konur.
// .NET Framework 4.x (Windows 10/11'de hazır). Derleme: kurucu\derle.cmd
//   ClawRecomp.exe                                   hazırsa oyunu açar, değilse küçük bir pencerede dosyaları ister
//   ClawRecomp.exe --prepare --game=<CrazyHook zip/klasör> [--fetch-plugins] [--widescreen=<7z/zip/klasör>] [--disc=<CD/ISO/klasör>] [--lang=en|tr]
//   ClawRecomp.exe --identify --game=<yol>
// Yazdığı tek yer: RECOMPLAUNCHER_DATA ya da yanındaki recompdata klasörü.
using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Linq; using System.Security.Cryptography; using System.Text; using System.Diagnostics; using System.Drawing; using System.Windows.Forms; using System.Threading;

abstract class Kaynak : IDisposable {
    public string Tur; public Dictionary<string, long> Dosyalar = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
    public abstract Stream Ac(string ad); public virtual void Dispose() { }
    public string Bul(string ad) { return Dosyalar.Keys.Where(k => k.EndsWith("/" + ad, StringComparison.OrdinalIgnoreCase)).OrderBy(k => k.Length).FirstOrDefault(); }
    public static Kaynak Sec(string yol) {
        if (Directory.Exists(yol)) return new Klasor(yol);
        if (!File.Exists(yol)) throw new Hata("There is nothing at " + yol);
        string u = Path.GetExtension(yol).ToLowerInvariant();
        if (u == ".rez") return new Klasor(Path.GetDirectoryName(Path.GetFullPath(yol)));
        if (u == ".exe") return new Klasor(Path.GetDirectoryName(Path.GetFullPath(yol)));
        if (u == ".cue") { string b = Cue(yol); if (b == null) throw new Hata("The .bin file this .cue names is missing."); return new Iso(b); }
        if (u == ".mds") return Sec(Path.ChangeExtension(yol, ".mdf"));
        if (u == ".zip" || u == ".7z") { Kaynak k = u == ".zip" ? (Kaynak)new Zip(yol) : new Arsiv(yol);
            string d = k.Bul("CrazyHook.dll") != null || k.Bul("CLAW.REZ") != null ? null : k.Dosyalar.Keys.Where(x => KALIP.Contains(Path.GetExtension(x).ToLowerInvariant())).OrderByDescending(x => k.Dosyalar[x]).FirstOrDefault();
            return d == null ? k : new Iso(k, d); }
        return new Iso(yol);
    }
    static readonly string[] KALIP = { ".iso", ".mdf", ".bin", ".img" };
    static string Cue(string yol) {
        foreach (string s in File.ReadAllLines(yol)) { string t = s.Trim(); if (!t.StartsWith("FILE", StringComparison.OrdinalIgnoreCase)) continue;
            int a = t.IndexOf('"'), b = t.LastIndexOf('"'); string ad = b > a ? t.Substring(a + 1, b - a - 1) : t.Split(' ')[1];
            string p = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(yol)), Path.GetFileName(ad)); return File.Exists(p) ? p : null; }
        return null;
    }
}
class Hata : Exception { public Hata(string m) : base(m) { } }

class Klasor : Kaynak {
    string kok;
    public Klasor(string k) { kok = Path.GetFullPath(k); Tur = "folder"; Gez(kok, "", 0); }
    void Gez(string d, string on, int derin) {
        if (derin > 5) return;
        try { foreach (FileInfo f in new DirectoryInfo(d).GetFiles()) Dosyalar[on + "/" + f.Name] = f.Length;
              foreach (DirectoryInfo a in new DirectoryInfo(d).GetDirectories()) if ((a.Attributes & FileAttributes.ReparsePoint) == 0) Gez(a.FullName, on + "/" + a.Name, derin + 1);
        } catch (UnauthorizedAccessException) { }
        if (Dosyalar.Count > 400000) throw new Hata("That folder is too big. Choose the folder the game itself is in.");
    }
    public override Stream Ac(string ad) { return new FileStream(kok + ad.Replace('/', '\\'), FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16); }
}
class Zip : Kaynak {
    ZipArchive z; Dictionary<string, ZipArchiveEntry> e = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
    public Zip(string y) { Tur = "zip"; z = ZipFile.OpenRead(y); foreach (var x in z.Entries) if (x.Name != "") { string a = "/" + x.FullName.Replace('\\', '/'); Dosyalar[a] = x.Length; e[a] = x; } }
    public override Stream Ac(string ad) { // REZ içinde gezinmek için geçici dosyaya açılır; kapanınca silinir
        var g = new FileStream(Path.GetTempFileName(), FileMode.Create, FileAccess.ReadWrite, FileShare.None, 1 << 16, FileOptions.DeleteOnClose); using (var s = e[ad].Open()) s.CopyTo(g); g.Position = 0; return g; }
    public override void Dispose() { z.Dispose(); }
}
class Arsiv : Klasor { // .7z: Windows'un kendi tar.exe'si (libarchive) geçici klasöre açar; iş bitince silinir
    string g; static string sonGecici;
    static string Ac7z(string y) {
        string tar = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "tar.exe"), g = Path.Combine(Path.GetTempPath(), "ClawRecomp-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(g); sonGecici = g;
        if (File.Exists(tar)) { var p = Process.Start(new ProcessStartInfo(tar, "-xf \"" + y + "\" -C \"" + g + "\"") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true }); p.StandardError.ReadToEnd(); p.WaitForExit(); if (p.ExitCode == 0) return g; }
        Directory.Delete(g, true); throw new Hata("This Windows can't open that .7z file. Extract it and choose what's inside."); }
    public Arsiv(string y) : base(Ac7z(y)) { Tur = "7z"; g = sonGecici; }
    public override void Dispose() { try { Directory.Delete(g, true); } catch (Exception) { } }
}
class Iso : Kaynak { // ISO9660; 2048 baytlık .iso, 2352 baytlık .bin (mode1/mode2), 2448 baytlık .mdf
    Stream f; Kaynak dis; int sek = 2048, kay = 0; Dictionary<string, long> yer = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
    public string Etiket;
    public Iso(string y) : this(new FileStream(y, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16)) { }
    public Iso(Kaynak k, string ad) : this(k.Ac(ad)) { dis = k; }
    Iso(Stream s) {
        f = s; bool ok = false;
        foreach (var d in new[] { new[] { 2048, 0 }, new[] { 2352, 16 }, new[] { 2352, 24 }, new[] { 2448, 16 }, new[] { 2448, 24 }, new[] { 2336, 8 } }) { sek = d[0]; kay = d[1]; var b = Sektor(16); if (b != null && Encoding.ASCII.GetString(b, 1, 5) == "CD001") { ok = true; break; } }
        if (!ok) { f.Dispose(); throw new Hata("This is not a disc image the program can read. Use an .iso, .mdf, .bin or .cue."); }
        Tur = "disc image"; var p = Sektor(16); Etiket = Encoding.ASCII.GetString(p, 40, 32).Trim(); Dizin(BitConverter.ToUInt32(p, 158), BitConverter.ToUInt32(p, 166), "", 0);
    }
    byte[] Sektor(long n) { var b = new byte[2048]; f.Position = n * sek + kay; int o = 0; while (o < 2048) { int r = f.Read(b, o, 2048 - o); if (r == 0) return null; o += r; } return b; }
    void Dizin(long s, long boy, string on, int derin) {
        if (derin > 12) return;
        for (long i = 0; i * 2048 < boy; i++) { var b = Sektor(s + i); if (b == null) throw new Hata("The disc image is cut short. Copy the disc again."); int o = 0;
            while (o < 2048 && b[o] != 0) { int l = b[o + 32]; uint ek = BitConverter.ToUInt32(b, o + 2), n = BitConverter.ToUInt32(b, o + 10);
                if (!(l == 1 && b[o + 33] < 2)) { string ad = Encoding.GetEncoding(1252).GetString(b, o + 33, l).Split(';')[0].TrimEnd('.');
                    if ((b[o + 25] & 2) != 0) Dizin(ek, n, on + "/" + ad, derin + 1); else { Dosyalar[on + "/" + ad] = n; yer[on + "/" + ad] = ek; } }
                o += b[o]; } }
    }
    public override Stream Ac(string ad) { return new Parca(this, yer[ad], Dosyalar[ad]); }
    public override void Dispose() { f.Dispose(); if (dis != null) dis.Dispose(); }
    class Parca : Stream {
        Iso i; long s, n, p, son = -1; byte[] b;
        public Parca(Iso i, long s, long n) { this.i = i; this.s = s; this.n = n; }
        public override int Read(byte[] d, int o, int c) { int t = 0; while (c > 0 && p < n) { long k = p / 2048; if (k != son) { b = i.Sektor(s + k); if (b == null) throw new Hata("The disc image is cut short. Copy the disc again."); son = k; }
                int a = (int)(p % 2048), m = (int)Math.Min(Math.Min(c, 2048 - a), n - p); Buffer.BlockCopy(b, a, d, o, m); o += m; c -= m; p += m; t += m; } return t; }
        public override long Seek(long x, SeekOrigin g) { return p = g == SeekOrigin.Begin ? x : g == SeekOrigin.Current ? p + x : n + x; }
        public override bool CanRead { get { return true; } } public override bool CanSeek { get { return true; } } public override bool CanWrite { get { return false; } }
        public override long Length { get { return n; } } public override long Position { get { return p; } set { p = value; } }
        public override void Flush() { } public override void SetLength(long v) { throw new NotSupportedException(); } public override void Write(byte[] a, int c, int d) { throw new NotSupportedException(); }
    }
}
static class Program {
    const string EXE_OZET = "33cf6e2663823f073d769c3d05a1ad5e13e3e4993ad2cb6822617737395004c6"; // CrazyHook 1.4.5.4 CLAW.exe
    const string BEKLENEN = "CLAW-1.4.5.4-Complete-Pack.zip (or CLAW-1.4.5.4.zip, without cutscenes) from captainclaw.net";
    static string Kok { get { return AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'); } }
    static string Veri { get { string v = Environment.GetEnvironmentVariable("RECOMPLAUNCHER_DATA"); return string.IsNullOrEmpty(v) ? Path.Combine(Kok, "recompdata") : v; } }
    static string Oyun { get { return Path.Combine(Veri, "game"); } }
    public static Action<double, string> Bildir = (o, m) => Yazdir("progress " + o.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + m);
    static void Yazdir(string s) { try { Console.WriteLine(s); } catch (IOException) { } }
    static string Ozet(byte[] b, HashAlgorithm h) { return BitConverter.ToString(h.ComputeHash(b)).Replace("-", "").ToLowerInvariant(); }
    static byte[] Hepsi(Kaynak k, string ad) { using (var s = k.Ac(ad)) using (var m = new MemoryStream()) { s.CopyTo(m); return m.ToArray(); } }

    // ---- özgün CD (1.0, 1.2, DVD): CrazyHook'suz ama oyun verisi tam. Kendi diski olan oyuncuya CrazyHook indirilir
    static bool OzgunDisk(Kaynak k) {
        string r = k.Bul("CLAW.REZ"); if (k.Bul("CrazyHook.dll") != null || r == null || k.Dosyalar[r] < 100000000) return false;
        using (var s = k.Ac(r)) { var b = new byte[168]; int o = 0, n; while (o < 168 && (n = s.Read(b, o, 168 - o)) > 0) o += n; if (Encoding.ASCII.GetString(b, 0, 127).IndexOf("RezMgr") < 0) return false;
            long yer = BitConverter.ToUInt32(b, 131), boy = BitConverter.ToUInt32(b, 135); if (yer + boy > k.Dosyalar[r] || boy > 4096) return false; b = new byte[boy]; s.Position = yer; o = 0; while (o < boy && (n = s.Read(b, o, (int)boy - o)) > 0) o += n; string d = Encoding.ASCII.GetString(b); return d.Contains("LEVEL1") && d.Contains("LEVEL14") && d.Contains("STATES"); } }
    static string MotorBul(string oyun, bool indir) {
        var y = new List<string> { Yaninda(oyun, "CLAW-1.4.5.4*") }; try { y.AddRange(Directory.GetFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), "CLAW-1.4.5.4*.zip")); } catch (Exception) { } y.Add(Sakli("claw.zip"));
        foreach (string x in y) if (x != null) try { using (var k = Kaynak.Sec(x)) MotorKok(k); return x; } catch (Exception) { }
        if (!indir) throw new Hata("This is the original game. CrazyHook is needed too: choose " + BEKLENEN + ".");
        string h = Path.Combine(Veri, "source", "claw.zip"), g = h + ".part"; Directory.CreateDirectory(Path.GetDirectoryName(h));
        try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; var q = System.Net.WebRequest.Create("https://captainclaw.net/dl/CLAW-1.4.5.4.zip"); q.Timeout = 30000;
            using (var c = q.GetResponse()) using (var s = c.GetResponseStream()) using (var f = File.Create(g)) { var b = new byte[1 << 17]; long t = 0, son = 0; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { f.Write(b, 0, n); t += n; if (t - son > 4 << 20) { son = t; Bildir(0.03 + 0.02 * t / Math.Max(t, c.ContentLength), "Downloading CrazyHook, " + (t >> 20) + " of " + (c.ContentLength >> 20) + " MB"); } } } }
        catch (System.Net.WebException) { throw new Hata("CrazyHook couldn't be downloaded. Check your internet connection and try again."); }
        string oz; using (var sh = SHA256.Create()) using (var f = File.OpenRead(g)) oz = BitConverter.ToString(sh.ComputeHash(f)).Replace("-", "").ToLowerInvariant(); if (oz != "046a5e909c6183de30f6634031716f1c45d1c14453ded360d93d406db2e87b8d") { File.Delete(g); throw new Hata("CrazyHook on captainclaw.net has changed since this release. Choose " + BEKLENEN + " instead."); }
        if (File.Exists(h)) File.Delete(h); File.Move(g, h); return h; }

    // ---- resmî CrazyHook paketi: kökü CrazyHook.dll'in yanı -------------------------------------
    static string MotorKok(Kaynak k) {
        string d = k.Bul("CrazyHook.dll"), e = d == null ? null : d.Substring(0, d.Length - "CrazyHook.dll".Length) + "CLAW.exe";
        if (d == null) { if (k.Bul("CLAW.REZ") != null || k.Bul("CLAW.EXE") != null) throw new Hata("This copy of the game isn't complete. Choose your original disc's image, or " + BEKLENEN + "."); throw new Hata("There is no Claw here. Choose your disc's image (.iso, .mdf, .7z, .zip), or " + BEKLENEN + "."); }
        if (!k.Dosyalar.ContainsKey(e)) throw new Hata("CLAW.exe is missing next to CrazyHook.dll. Choose " + BEKLENEN + " as you downloaded it.");
        using (var s = SHA256.Create()) if (Ozet(Hepsi(k, e), s) != EXE_OZET) throw new Hata("This is another version of CrazyHook, or its CLAW.exe was changed. This release needs " + BEKLENEN + ".");
        return e.Substring(0, e.Length - "CLAW.exe".Length);
    }
    static byte[] Uygula(byte[] a, byte[] d) { // D1: 0=kopyala(konum,boy) 1=ekle(boy,veri)
        if (d.Length < 2 || d[0] != 'D' || d[1] != '1') throw new Hata("A file of this release is damaged. Download it again."); var m = new MemoryStream(); int i = 2;
        while (i < d.Length) { if (d[i++] == 0) { m.Write(a, BitConverter.ToInt32(d, i), BitConverter.ToInt32(d, i + 4)); i += 8; } else { int n = BitConverter.ToInt32(d, i); m.Write(d, i + 4, n); i += 4 + n; } }
        return m.ToArray(); }
    static void Yaz(string y, byte[] b) { Directory.CreateDirectory(Path.GetDirectoryName(y)); File.WriteAllBytes(y, b); }
    static void Kopya(string a, string b) { Directory.CreateDirectory(Path.GetDirectoryName(b)); File.Copy(a, b, true); }
    static void Agac(string a, string b) { foreach (string f in Directory.GetFiles(a, "*", SearchOption.AllDirectories)) Kopya(f, b + f.Substring(a.Length)); }

    class HataW : Hata { public HataW(string m) : base(m) { } } class HataD : Hata { public HataD(string m) : base(m) { } }
    // eklentiler: seçilen dosyanın yanında, İndirilenler'de ya da saklıysa oradan; yoksa (istenmişse) captainclaw.net'ten, özeti denetlenerek
    static readonly string[][] EKLENTI = { new[] { "claw_widescreen*", "claw_widescreen_crazyhook_plugin.7z", "3653a3090d4396a1a464a82bb9a012f9dfe00e12606ca1cccbe74cfd034a1ef0" }, new[] { "claw_quicksaves*", "claw_quicksaves_crazyhook_plugin.zip", "d89e6af737538419750a0725b2c0f6d7377596f39464e43e090ff5fcecef80c2" } };
    static string EklentiBul(string oyun, int n, bool indir) {
        string y = Yaninda(oyun, EKLENTI[n][0]) ?? Sakli(EKLENTI[n][0]); if (y != null) return y;
        try { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", EKLENTI[n][1]); if (File.Exists(d)) return d; } catch (Exception) { }
        if (!indir) return null;
        try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; byte[] b; using (var w = new System.Net.WebClient()) b = w.DownloadData("https://captainclaw.net/dl/" + EKLENTI[n][1]);
            using (var s = SHA256.Create()) if (Ozet(b, s) != EKLENTI[n][2]) return null; y = Path.Combine(Veri, "source", EKLENTI[n][1]); Yaz(y, b); return y; }
        catch (System.Net.WebException) { return null; } }
    static string Yaninda(string oyun, string desen) { try { string d = Directory.Exists(oyun) ? oyun : Path.GetDirectoryName(Path.GetFullPath(oyun)); foreach (string k in new[] { d, Path.GetDirectoryName(d) }) if (k != null) { var b = Directory.GetFiles(k, desen).Where(x => ".zip.7z".Contains(Path.GetExtension(x).ToLowerInvariant())).FirstOrDefault(); if (b != null) return b; } } catch (Exception) { } return null; }
    static void EkiKoy(string yol, string imza, string hedef) { // eklenti paketini kökünden oyuna kopyala
        using (var k = Kaynak.Sec(yol)) { string a = k.Bul(imza); if (a == null) throw new HataW("The widescreen plugin isn't in this file. Choose claw_widescreen_crazyhook_plugin.7z."); string kok = a.Substring(0, a.Length - Path.GetFileName(a).Length); bool pl = kok.EndsWith("/Plugins/", StringComparison.OrdinalIgnoreCase); if (pl) kok = kok.Substring(0, kok.Length - 8);
            foreach (string d in k.Dosyalar.Keys.Where(x => x.StartsWith(kok, StringComparison.OrdinalIgnoreCase) && (pl || x.EndsWith(".lua", StringComparison.OrdinalIgnoreCase)))) Yaz(Path.Combine(hedef, pl ? d.Substring(kok.Length).Replace('/', '\\') : "Plugins\\" + Path.GetFileName(d)), Hepsi(k, d)); } }

    static readonly string[] KAYITLAR = { "CLAW.USR", "TR_devam.txt", "achievements.txt", "modoptions.txt", "ddraw.ini", "DIL\\etkin.txt", "claw_hd.dll", "Plugins\\HD.lua", "CLAW.FEC" };
    // yeni sürüm kopyayı yeniden istemesin diye seçilen paketler saklanır (zip/7z; klasör saklanmaz)
    static string Sakli(string ad) { string d = Path.Combine(Veri, "source"); return Directory.Exists(d) ? Directory.GetFiles(d, ad).FirstOrDefault() : null; }
    static void Sakla(string yol, string ad) { if (yol == null || !File.Exists(yol) || Path.GetFullPath(yol).StartsWith(Path.Combine(Veri, "source"), StringComparison.OrdinalIgnoreCase)) return; string u = Path.GetExtension(yol).ToLowerInvariant(); if (u != ".zip" && u != ".7z") return; string d = Path.Combine(Veri, "source", ad + u); if (!Path.GetFullPath(yol).Equals(Path.GetFullPath(d), StringComparison.OrdinalIgnoreCase)) Kopya(yol, d); }
    static bool Guncel() { try { return File.ReadAllText(Path.Combine(Oyun, "release.txt")) == File.ReadAllText(Path.Combine(Kok, "patch\\version.txt")) && File.Exists(Path.Combine(Oyun, "CLAW.exe")); } catch (IOException) { return false; } }

    public static void Hazirla(string oyun, string genis, string disk, string dil, bool indir) {
        string yeni = Oyun + ".part", eski = Oyun + ".old", yama = Path.Combine(Kok, "patch");
        if (!File.Exists(Path.Combine(yama, "index.txt"))) throw new IOException("the patch folder next to ClawRecomp.exe is missing. Unpack the whole download.");
        if (Directory.Exists(eski)) { if (Directory.Exists(Oyun)) Directory.Delete(eski, true); else Directory.Move(eski, Oyun); } // yarıda kalan değiş tokuş
        if (Directory.Exists(yeni)) Directory.Delete(yeni, true); Directory.CreateDirectory(yeni);
        var dr = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(yeni))); if (dr.AvailableFreeSpace < 900L << 20) throw new IOException("the drive needs 900 MB free.");
        Bildir(0.01, "Checking your copy"); string motor = oyun;
        using (var k = Kaynak.Sec(oyun)) if (OzgunDisk(k)) { motor = MotorBul(oyun, indir); if (k.Bul("CLAW.FEC") != null) { Bildir(0.03, "Copying the cutscenes"); using (var g = k.Ac(k.Bul("CLAW.FEC"))) using (var h = File.Create(Path.Combine(yeni, "CLAW.FEC"))) g.CopyTo(h, 1 << 20); } }
        using (var k = Kaynak.Sec(motor)) { string kok = MotorKok(k); var l = k.Dosyalar.Keys.Where(x => x.StartsWith(kok, StringComparison.OrdinalIgnoreCase)).ToList(); int n = 0;
            // kurulu bir klasör seçildiyse kayıtlar ve başka dosyalar değil yalnız oyun ve ara sahneleri (Claw0-8.avi, CLAW.FEC) alınır
            foreach (string x in l) { string a = x.Substring(kok.Length); string u = Path.GetExtension(a).ToLowerInvariant(); if (a.StartsWith("recompdata/", StringComparison.OrdinalIgnoreCase) || (!a.Contains("/") && (u == ".usr" || u == ".bmp" || (u == ".avi" && !System.Text.RegularExpressions.Regex.IsMatch(a, "^claw[0-8]\\.avi$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))))) continue; Yaz(Path.Combine(yeni, a.Replace('/', '\\')), Hepsi(k, x)); if (++n % 700 == 0) Bildir(0.05 + 0.6 * n / l.Count, "Unpacking the game"); } }
        int duny = Enumerable.Range(1, 14).Count(i => File.Exists(Path.Combine(yeni, "Assets\\LEVEL" + i + "\\WORLDS\\WORLD.WWD"))); if (duny < 14) throw new Hata("This copy has only " + duny + " of the game's 14 levels. Download it again.");
        Bildir(0.68, "Adding widescreen"); if (genis == null) genis = EklentiBul(oyun, 0, indir);
        if (genis == null) throw new HataW("The widescreen plugin couldn't be downloaded. Check your internet connection and try again, or get claw_widescreen_crazyhook_plugin.7z from captainclaw.net and keep it next to the Claw file."); EkiKoy(genis, "widescreen.lua", yeni);
        string hizli = EklentiBul(oyun, 1, indir); if (hizli != null) EkiKoy(hizli, "QuickSaves.lua", yeni);
        Bildir(0.72, "Adding this release"); var son = new List<KeyValuePair<string, byte[]>>(); // oyunun kendi dosyasının yerine geçenler en sonda: o dosyalar burada hâlâ kaynak
        using (var md = MD5.Create()) foreach (string s in File.ReadAllLines(Path.Combine(yama, "index.txt"))) { var p = s.Split('\t'); if (p.Length < 3) continue; string hedef = Path.Combine(yeni, p[1].Replace('/', '\\')), kay = Path.Combine(yeni, p[2].Replace('/', '\\'));
            if (!File.Exists(kay)) throw new Hata("A file is missing from your copy: " + p[2] + ". Download it again.");
            if (p[0] == "K") Kopya(kay, hedef); else { var b = Uygula(File.ReadAllBytes(kay), File.ReadAllBytes(Path.Combine(yama, "delta", p[3]))); if (Ozet(b, md) != p[4]) throw new Hata("A file in your copy isn't the original one: " + p[2] + ". Choose " + BEKLENEN + " as you downloaded it."); son.Add(new KeyValuePair<string, byte[]>(hedef, b)); } }
        string resim = Path.Combine(yama, "pictures.bin"); Bildir(0.74, "Making the pictures from your copy");
        if (File.Exists(resim)) Resimler.Kur(resim, yeni, (y, b) => { string h = Path.Combine(yeni, y.Replace('/', '\\')); if (File.Exists(h)) son.Add(new KeyValuePair<string, byte[]>(h, b)); else Yaz(h, b); }, o => Bildir(0.74 + 0.1 * o, "Making the pictures from your copy"));
        foreach (var x in son) Yaz(x.Key, x.Value);
        // yalnız bu sürümün listesindekiler: zip eski sürümün üstüne açıldıysa patch\\files içinde eskiler de durur
        foreach (string s in File.ReadAllLines(Path.Combine(yama, "index.txt"))) if (s.StartsWith("F\t")) { string f = s.Substring(2).Replace('/', '\\'); Kopya(Path.Combine(yama, "files", f), Path.Combine(yeni, f)); }
        if (disk != null) { Bildir(0.85, "Copying the cutscenes"); AraSahne(disk, yeni); }
        Bildir(0.92, "Keeping your saves"); Directory.CreateDirectory(Path.Combine(yeni, "DIL"));
        foreach (string a in KAYITLAR) { string e = Path.Combine(Oyun, a); if (File.Exists(e) && !(a == "CLAW.FEC" && File.Exists(Path.Combine(yeni, a)))) Kopya(e, Path.Combine(yeni, a)); }
        foreach (string c in new[] { Path.Combine(Oyun, "Custom"), Path.Combine(Oyun, "HD") }) if (Directory.Exists(c)) foreach (string f in Directory.GetFiles(c, "*", SearchOption.AllDirectories)) { string h = yeni + f.Substring(Oyun.Length); if (!File.Exists(h)) Kopya(f, h); }
        foreach (string f in Directory.Exists(Oyun) ? Directory.GetFiles(Oyun, "Claw?.avi") : new string[0]) if (!File.Exists(Path.Combine(yeni, Path.GetFileName(f)))) File.Move(f, Path.Combine(yeni, Path.GetFileName(f)));
        string w = "Plugins\\widescreen.lua"; if (File.Exists(Path.Combine(Oyun, w))) { var o = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(Path.Combine(Oyun, w)), "local aspectRatio\\s*=\\s*\"([^\"]+)\""); if (o.Success) Oran(Path.Combine(yeni, w), o.Groups[1].Value); }
        string et = Path.Combine(yeni, "DIL\\etkin.txt"); if (dil == null && File.Exists(et)) dil = File.ReadAllText(et).Trim(); if (dil != "en" && dil != "tr") dil = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? "tr" : "en"; Dil(yeni, dil); Bolum(yeni);
        File.WriteAllText(Path.Combine(yeni, "release.txt"), File.ReadAllText(Path.Combine(yama, "version.txt")));
        if (Directory.Exists(Oyun)) Directory.Move(Oyun, eski); Directory.Move(yeni, Oyun); if (Directory.Exists(eski)) Directory.Delete(eski, true); Sakla(motor, "claw"); Sakla(genis, "claw_widescreen"); Sakla(hizli, "claw_quicksaves"); Bildir(1, "Ready");
    }
    static void AraSahne(string disk, string hedef) {
        try { using (var k = Kaynak.Sec(disk)) { var avi = Enumerable.Range(0, 9).Select(i => k.Bul("Claw" + i + ".avi")).Where(x => x != null).ToList(); string fec = k.Bul("CLAW.FEC");
            if (fec == null && avi.Count == 0) throw new HataD("No cutscenes here: CLAW.FEC is missing. Choose your Claw CD, its image, or leave this row empty.");
            foreach (string x in avi.Concat(fec == null ? new string[0] : new[] { fec })) using (var g = k.Ac(x)) using (var h = File.Create(Path.Combine(hedef, Path.GetFileName(x)))) g.CopyTo(h, 1 << 20); } }
        catch (HataD) { throw; } catch (Hata h) { throw new HataD(h.Message); } }
    static void Oran(string dosya, string o) { if (File.Exists(dosya) && new[] { "4:3", "16:10", "16:9", "21:9", "32:9" }.Contains(o)) File.WriteAllText(dosya, System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(dosya), "(local aspectRatio\\s*=\\s*\")[^\"]*(\")", "${1}" + o + "${2}")); }
    static void Dil(string kok, string dil) { string k = Path.Combine(kok, "DIL\\" + dil.ToUpperInvariant()); if (Directory.Exists(k)) { Agac(k, kok); File.WriteAllText(Path.Combine(kok, "DIL\\etkin.txt"), dil + "\r\n"); } }
    static void Bolum(string kok) { // ana menü, kaydın bölümüne göre hazır sürümlerden seçilir (bkz. TurkceDevam.lua)
        int n = 0; string d = Path.Combine(kok, "TR_devam.txt"); if (File.Exists(d)) int.TryParse(File.ReadAllText(d).Trim().Split(' ')[0], out n); string m = Path.Combine(kok, "Assets\\STATES\\MENU\\"), s = m + "TR_DEVAM\\CLAW_L" + (n < 0 || n > 14 ? 0 : n) + ".IFC"; if (File.Exists(s)) File.Copy(s, m + "CLAW.IFC", true); }

    // ---- açılıştan önce: bozuk dosyada varsayılana dön, kaydın son sağlam kopyasını tut ------------
    static bool MetinSaglam(string y, string gerekli) { try { var b = File.ReadAllBytes(y); return b.Length > 0 && Array.IndexOf(b, (byte)0) < 0 && (gerekli == null || Encoding.ASCII.GetString(b).Contains(gerekli)); } catch (IOException) { return false; } }
    static void Onar() {
        string gunluk = Path.Combine(Veri, "ClawRecomp.log"); Action<string> yaz = m => { try { File.AppendAllText(gunluk, DateTime.Now.ToString("yyyy-MM-dd HH:mm ") + m + "\r\n"); } catch (IOException) { } };
        if (File.Exists(gunluk) && new FileInfo(gunluk).Length > 200000) File.Delete(gunluk); yaz("start " + File.ReadAllText(Path.Combine(Oyun, "release.txt")) + ", " + Environment.OSVersion.Version + ", " + Screen.PrimaryScreen.Bounds.Width + "x" + Screen.PrimaryScreen.Bounds.Height);
        string vars = Path.Combine(Oyun, "defaults"); Directory.CreateDirectory(vars);
        foreach (var c in new[] { new[] { "ddraw.ini", "[ddraw]" }, new[] { "Plugins\\widescreen.lua", "local aspectRatio = \"" } }) { string y = Path.Combine(Oyun, c[0]), v = Path.Combine(vars, Path.GetFileName(c[0])); if (MetinSaglam(y, c[1])) { if (!File.Exists(v)) File.Copy(y, v); } else if (File.Exists(v)) { File.Copy(v, y, true); yaz("restored " + c[0]); } }
        foreach (string a in new[] { "modoptions.txt", "achievements.txt", "TR_devam.txt" }) { string y = Path.Combine(Oyun, a), v = y + ".bak"; if (!File.Exists(y)) continue; if (MetinSaglam(y, null)) File.Copy(y, v, true); else { if (File.Exists(v)) File.Copy(v, y, true); else File.Delete(y); yaz("restored " + a); } }
        string u = Path.Combine(Oyun, "CLAW.USR"), ub = u + ".bak"; if (File.Exists(u)) { if (new FileInfo(u).Length > 500 && File.ReadAllBytes(u).Any(x => x != 0)) File.Copy(u, ub, true); else if (File.Exists(ub)) { File.Copy(ub, u, true); yaz("restored CLAW.USR"); } }
    }
    static void DilIstegi(string ist) { if (!File.Exists(ist)) return; string d = File.ReadAllText(ist).Trim().ToLowerInvariant(); File.Delete(ist); if (d == "en" || d == "tr") { Dil(Oyun, d); Bolum(Oyun); } }
    static int Oyna() {
        // pencereyi BURADAN öne alma: oyun görüntüyü kurarken yapılırsa ekran gri kalıyor (hakkı _ModOptions.lua devrediyor)
        while (true) { Onar(); string yn = Path.Combine(Oyun, "yeniden.txt"), ist = Path.Combine(Oyun, "DIL\\istek.txt"); if (File.Exists(yn)) File.Delete(yn); DilIstegi(ist); // önceki oturum yarıda kesildiyse
            var p = new ProcessStartInfo(Path.Combine(Oyun, "CLAW.exe")) { WorkingDirectory = Oyun, UseShellExecute = false }; p.EnvironmentVariables["CLAW_RECOMP"] = "1"; int kod; using (var s = Process.Start(p)) { s.WaitForExit(); kod = s.ExitCode; }
            DilIstegi(ist);
            if (!File.Exists(yn)) return kod; File.Delete(yn); } }

    static int Tani(string yol) { using (var k = Kaynak.Sec(yol)) { string rez = k.Bul("CLAW.REZ"), fec = k.Bul("CLAW.FEC"); Yazdir("source: " + k.Tur + ", " + k.Dosyalar.Count + " files"); Yazdir("original disc data: " + (rez != null && k.Dosyalar[rez] > 1000000)); Yazdir("cutscenes: " + (fec != null)); try { MotorKok(k); Yazdir("CrazyHook 1.4.5.4: yes"); } catch (Hata h) { Yazdir("CrazyHook 1.4.5.4: no. " + h.Message); } } return 0; }

    [STAThread] static int Main(string[] a) {
        try { Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true }); } catch (Exception) { }
        Func<string, string> al = ad => { foreach (string x in a) if (x.StartsWith("--" + ad + "=")) { string v = x.Substring(ad.Length + 3).Trim('"'); return v == "" ? null : v; } return null; };
        string oyun = al("game");
        if (a.Contains("--identify")) { try { return Tani(oyun); } catch (Hata h) { Yazdir("wrong-input game " + h.Message); return 3; } }
        if (a.Contains("--prepare")) {
            if (oyun == null) oyun = Sakli("claw.zip"); if (oyun == null) { if (Guncel()) { Bildir(1, "Already built"); return 0; } Yazdir("wrong-input game Choose " + BEKLENEN + "."); return 3; }
            try { if (Guncel() && al("disc") == null && al("lang") == null && !a.Contains("--again")) { Bildir(1, "Already built"); return 0; } Hazirla(oyun, al("widescreen"), al("disc"), al("lang"), a.Contains("--fetch-plugins")); return 0; }
            catch (HataW h) { Yazdir(h.Message); return 4; } catch (HataD h) { Yazdir(h.Message); return 4; } catch (Hata h) { Yazdir("wrong-input game " + h.Message); return 3; }
            catch (Exception h) { Yazdir("Setup couldn't finish: " + h.Message); return 4; } }
        // aynı klasörden ikinci kopya açılmasın: ilki kapanıyorsa 15 sn beklenir (dil/yeniden açma işini bitirsin)
        string kimlik; using (var md = MD5.Create()) kimlik = "ClawRecomp-" + Ozet(Encoding.UTF8.GetBytes(Veri.ToLowerInvariant()), md); var tek = new Mutex(false, kimlik);
        try { if (!tek.WaitOne(0)) { if (Process.GetProcessesByName("CLAW").Any(x => x.MainWindowHandle != IntPtr.Zero && x.Responding) && !tek.WaitOne(4000)) return 0; else if (!tek.WaitOne(15000)) return 0; } } catch (AbandonedMutexException) { }
        if (!Guncel() && Sakli("claw.zip") != null && Sakli("claw_widescreen.*") != null) try { Hazirla(Sakli("claw.zip"), null, null, null, true); } catch (Exception) { }
        if (!Guncel()) { Application.EnableVisualStyles(); using (var p = new Pencere()) if (p.ShowDialog() != DialogResult.OK) return 1; }
        return Oyna();
    }
}
// Launcher'sız açan oyuncu için tek ekran, tek dosya
class Pencere : Form {
    static bool T = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr"; static string M(string en, string tr) { return T ? tr : en; }
    Label kutu, durum; Button basla; ProgressBar cubuk; bool suruyor; string oyun;
    static readonly Color KOYU = Color.FromArgb(44, 22, 8), KREM = Color.FromArgb(240, 222, 184), ALTIN = Color.FromArgb(242, 200, 90);
    public Pencere() {
        Text = "Captain Claw RE"; Font = new Font("Segoe UI", 10f); AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96, 96); ClientSize = new Size(560, 380); FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; BackColor = KOYU; ForeColor = KREM; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); AllowDrop = true;
        Controls.Add(new PictureBox { Image = Image.FromStream(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("logo.png")), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(20, 14, 84, 84) });
        Controls.Add(new Label { Text = "Captain Claw RE", Font = new Font("Bookman Old Style", 18, FontStyle.Bold), ForeColor = ALTIN, AutoSize = true, Location = new Point(118, 20) });
        Controls.Add(new Label { Text = M("Show your Claw file once. The rest is done for you.", "Claw dosyanı bir kez göster, gerisi kendiliğinden."), AutoSize = true, Location = new Point(120, 62) });
        kutu = new Label { Bounds = new Rectangle(20, 116, 520, 120), BorderStyle = BorderStyle.FixedSingle, BackColor = Color.FromArgb(72, 40, 16), TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand, Font = new Font("Segoe UI", 11), Text = M("Drop your Claw here, or click to choose it\nDisc image (.iso, .mdf), .zip or .7z", "Claw dosyanı buraya sürükle ya da tıklayıp seç\nDisk kalıbı (.iso, .mdf), .zip ya da .7z") }; kutu.Click += (s, e) => Sor(); Controls.Add(kutu);
        var b = new LinkLabel { Text = M("I don't have it: open captainclaw.net", "Bende yok: captainclaw.net'i aç"), AutoSize = true, Location = new Point(18, 246), LinkColor = ALTIN }; b.LinkClicked += (s, e) => Process.Start("https://captainclaw.net/en/downloads.html"); Controls.Add(b);
        Controls.Add(new Label { Text = M("What your copy doesn't have is downloaded from captainclaw.net (7 to 77 MB).", "Kopyanda eksik olan parçalar captainclaw.net'ten indirilir (7-77 MB)."), AutoSize = true, Font = new Font("Segoe UI", 8.5f), ForeColor = Color.FromArgb(190, 164, 124), Location = new Point(19, 274) });
        cubuk = new ProgressBar { Bounds = new Rectangle(20, 314, 340, 12), Visible = false }; durum = new Label { Bounds = new Rectangle(18, 328, 344, 48), ForeColor = Color.FromArgb(255, 190, 120), Font = new Font("Segoe UI", 9) };
        basla = new Button { Text = M("Set Up and Play", "Hazırla ve Oyna"), Bounds = new Rectangle(380, 314, 160, 44), Enabled = false, FlatStyle = FlatStyle.Flat, BackColor = ALTIN, ForeColor = KOYU, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) }; basla.Click += (s, e) => Basla(); Controls.AddRange(new Control[] { cubuk, durum, basla }); AcceptButton = basla;
        DragEnter += (s, e) => { if (!suruyor && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; }; DragDrop += (s, e) => Sec(((string[])e.Data.GetData(DataFormats.FileDrop))[0]); FormClosing += (s, e) => { if (suruyor) e.Cancel = true; };
        try { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"); var f = Directory.GetFiles(d, "CLAW-1.4.5.4*.zip").OrderByDescending(x => new FileInfo(x).Length).FirstOrDefault(); if (f != null) Sec(f); } catch (Exception) { }  // İndirilenler'deyse seçili gelir
    }
    void Sor() { if (suruyor) return; using (var d = new OpenFileDialog { Filter = "Claw|*.zip;*.7z;*.iso;*.mdf;*.mds;*.bin;*.cue;*.img", Title = "Claw" }) if (d.ShowDialog(this) == DialogResult.OK) Sec(d.FileName); }
    void Sec(string y) { oyun = y; kutu.Text = "\u2713 " + Path.GetFileName(y) + "\n" + M("Click to choose another", "Başkasını seçmek için tıkla"); kutu.ForeColor = ALTIN; basla.Enabled = true; durum.Text = ""; ActiveControl = basla; }
    void Basla() {
        suruyor = true; basla.Enabled = false; cubuk.Visible = true; durum.Text = "";
        Program.Bildir = (o, m) => BeginInvoke((Action)(() => { cubuk.Value = (int)(o * 100); durum.Text = m == "Ready" ? "" : T ? TR(m) : m + "..."; }));
        new Thread(() => { string h = null; try { Program.Hazirla(oyun, null, null, null, true); } catch (Hata x) { h = x.Message; } catch (Exception x) { h = M("Setup couldn't finish: ", "Hazırlık tamamlanamadı: ") + x.Message; }
            BeginInvoke((Action)(() => { suruyor = false; if (h == null) { DialogResult = DialogResult.OK; Close(); return; } basla.Enabled = true; cubuk.Visible = false; durum.Text = T ? HATA(h) : h; })); }) { IsBackground = true }.Start(); }
    static string HATA(string h) {
        foreach (var c in new[] { new[] { "This copy of the game", "Bu kopya eksik. Orijinal diskinin kalıbını ya da CLAW-1.4.5.4-Complete-Pack.zip'i seç." }, new[] { "CrazyHook couldn", "CrazyHook indirilemedi. İnternetini denetleyip yeniden dene." }, new[] { "CrazyHook on", "captainclaw.net'teki dosya değişmiş. CLAW-1.4.5.4-Complete-Pack.zip'i seç." }, new[] { "There is no Claw", "Bu dosyada Claw yok. Diskinin kalıbını ya da CLAW-1.4.5.4-Complete-Pack.zip'i seç." }, new[] { "This is another version", "Bu dosya başka bir sürüm ya da değiştirilmiş. CLAW-1.4.5.4-Complete-Pack.zip gerekiyor." }, new[] { "The widescreen plugin couldn", "Geniş ekran eklentisi indirilemedi. İnternetini denetleyip yeniden dene." }, new[] { "A picture in your copy", "Kopyandaki bir resim özgün değil. CLAW-1.4.5.4-Complete-Pack.zip'i captainclaw.net'ten indirip onu seç." }, new[] { "This copy has only", "Dosya eksik inmiş. Yeniden indirip dene." }, new[] { "This is not a disc", "Bu dosya okunamadı. .iso, .mdf, .zip ya da .7z seç." } }) if (h.StartsWith(c[0])) return c[1];
        return h; }
    static string TR(string m) { if (m.StartsWith("Downloading CrazyHook")) return "CrazyHook indiriliyor" + m.Substring(21).Replace(" of ", " / "); switch (m) { case "Checking your copy": return "Kopyan denetleniyor..."; case "Unpacking the game": return "Oyun açılıyor..."; case "Adding widescreen": return "Geniş ekran ekleniyor..."; case "Adding this release": return "Bu sürüm ekleniyor..."; case "Copying the cutscenes": return "Ara sahneler kopyalanıyor..."; case "Making the pictures from your copy": return "Resimler kendi kopyandan hazırlanıyor..."; case "Keeping your saves": return "Kayıtların taşınıyor..."; } return m; }
}
