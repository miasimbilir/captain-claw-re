// Pakette resim yok: her resim oyuncunun kopyasındaki resimlerden + bizim çizdiğimiz piksellerden burada kurulur (patch\pictures.bin).
// Yazan taraf resim_farki.py ve resim_uret.py; biçim ve küçültme hesabı onlarla birebir aynı olmalı.
using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Linq; using System.Security.Cryptography;
class Resimler {
    class Duzlem { public byte[] P, Pal; public int W, H; }
    class Hp { public string Yol; public byte[] Izin; public byte[] Pal; }
    class Kay { public byte Tur; public string A, B; public byte[] S; public short[] Kutu; }
    readonly string kok; readonly Dictionary<string, Duzlem> onb = new Dictionary<string, Duzlem>(); readonly Queue<string> sira = new Queue<string>(); readonly Dictionary<int, Duzlem> uret = new Dictionary<int, Duzlem>();
    Hp[] hp; Kay[] kay; string sahnePal; List<KeyValuePair<string, short[]>> sahne = new List<KeyValuePair<string, short[]>>();
    Resimler(string kok) { this.kok = kok; }
    byte[] Oku(string y) { string f = Path.Combine(kok, y.Replace('/', '\\')); if (!File.Exists(f)) throw new Hata("A file is missing from your copy: " + y + ". Download it again."); return File.ReadAllBytes(f); }
    static byte[] Son768(byte[] b) { var p = new byte[768]; Array.Copy(b, b.Length - 768, p, 0, 768); return p; }
    static Duzlem Coz(byte[] b) {
        var d = new Duzlem(); int i, n = 0;
        if (b[0] == 10 && b[1] == 5) { // PCX, 8 bit
            d.W = BitConverter.ToUInt16(b, 8) - BitConverter.ToUInt16(b, 4) + 1; d.H = BitConverter.ToUInt16(b, 10) - BitConverter.ToUInt16(b, 6) + 1; int adim = BitConverter.ToUInt16(b, 66); if (b[3] != 8 || b[65] != 1) throw new InvalidDataException();
            d.P = new byte[d.W * d.H]; d.Pal = Son768(b); i = 128; int x = 0, y = 0;
            while (y < d.H && i < b.Length) { int k = 1; byte v = b[i++]; if ((v & 0xC0) == 0xC0) { k = v & 0x3F; v = b[i++]; } while (k-- > 0 && y < d.H) { if (x < d.W) d.P[y * d.W + x] = v; if (++x >= adim) { x = 0; y++; } } }
            return d; }
        int bayrak = BitConverter.ToInt32(b, 4); d.W = BitConverter.ToInt32(b, 8); d.H = BitConverter.ToInt32(b, 12); int t = d.W * d.H; d.P = new byte[t]; int son = b.Length - ((bayrak & 0x80) != 0 ? 768 : 0); i = 32;
        while (n < t && i < son) { byte v = b[i++];
            if ((bayrak & 0x20) != 0) { if (v > 128) n += v - 128; else { for (int k = 0; k < v && i < son; k++, n++, i++) if (n < t) d.P[n] = b[i]; } }
            else if (v > 192) { byte c = b[i++]; for (int k = v - 192; k > 0 && n < t; k--) d.P[n++] = c; } else d.P[n++] = v; }
        return d; }
    Duzlem Resim(string y) { Duzlem d; if (onb.TryGetValue(y, out d)) return d; d = Coz(Oku(y)); onb[y] = d; sira.Enqueue(y); if (sira.Count > 90) onb.Remove(sira.Dequeue()); return d; }
    static int Bol(int a, int b) { return (a + b - 1) / b; }
    static Duzlem Kucult(byte[] rgb, bool[] dolu, int w, int h, int tw, int th, bool gri, bool nokta, Hp hp) {
        var o = new Duzlem { W = tw, H = th, P = new byte[tw * th] }; var iz = Enumerable.Range(0, 256).Where(i => (hp.Izin[i >> 3] >> (i & 7) & 1) == 1).ToArray(); var c = new long[3];
        for (int y = 0; y < th; y++) for (int x = 0; x < tw; x++) { long a;
            if (nokta) { int s = (2 * y + 1) * h / (2 * th) * w + (2 * x + 1) * w / (2 * tw); a = dolu[s] ? 255 : 0; for (int j = 0; j < 3; j++) c[j] = rgb[s * 3 + j]; }
            else { long ag = 0; c[0] = c[1] = c[2] = 0;
                for (int sy = y * h / th; sy <= (y * h + h - 1) / th; sy++) { int ky = Math.Min((sy + 1) * th, (y + 1) * h) - Math.Max(sy * th, y * h);
                    for (int sx = x * w / tw; sx <= (x * w + w - 1) / tw; sx++) { int s = sy * w + sx; if (!dolu[s]) continue; long k = ky * (Math.Min((sx + 1) * tw, (x + 1) * w) - Math.Max(sx * tw, x * w)); ag += k; for (int j = 0; j < 3; j++) c[j] += k * rgb[s * 3 + j]; } }
                a = ag * 255 / (w * h); for (int j = 0; j < 3; j++) c[j] = ag > 0 ? c[j] / ag : 0; }
            if (a <= 110) continue;
            if (gri) { long v = (299 * c[0] + 587 * c[1] + 114 * c[2]) / 1000 * 36 / 100 + 26; c[0] = v; c[1] = v * 8 / 10; c[2] = v * 6 / 10; }
            long en = long.MaxValue; int sec = 0; foreach (int i in iz) { long r = hp.Pal[i * 3] - c[0], g = hp.Pal[i * 3 + 1] - c[1], b = hp.Pal[i * 3 + 2] - c[2], f = r * r + g * g + b * b; if (f < en) { en = f; sec = i; } }
            o.P[y * tw + x] = (byte)sec; }
        return o; }
    static byte[] Renk(byte[] p, byte[] pal) { var r = new byte[p.Length * 3]; for (int i = 0; i < p.Length; i++) Array.Copy(pal, p[i] * 3, r, i * 3, 3); return r; }
    Duzlem Kaynak(int no) {
        var k = kay[no]; if (k.Tur == 0) return Resim(k.A); Duzlem d; if (uret.TryGetValue(no, out d)) return d;
        if (k.Tur == 1) { var s = Coz(Oku(k.A)); int x0 = s.W, x1 = 0, y0 = s.H, y1 = 0; for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++) if (s.P[y * s.W + x] != 0) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x + 1); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y + 1); }
            int w = x1 - x0, h = y1 - y0; var p = new byte[w * h]; for (int y = 0; y < h; y++) Array.Copy(s.P, (y + y0) * s.W + x0, p, y * w, w);
            d = Kucult(Renk(p, Son768(Oku(k.B))), p.Select(v => v != 0).ToArray(), w, h, k.S[0], k.S[1], k.S[2] != 0, false, hp[k.S[3]]); }
        else { int x0 = k.Kutu[0], y0 = k.Kutu[1], w = k.Kutu[2] - x0, h = k.Kutu[3] - y0; var p = new byte[w * h];
            foreach (var o in sahne) { var s = Coz(Oku(o.Key)); bool arka = o.Key.Contains("/BACK/"); for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++) { int X = x + o.Value[0] - x0, Y = y + o.Value[1] - y0; byte v = s.P[y * s.W + x]; if (X >= 0 && Y >= 0 && X < w && Y < h && (v != 0 || arka)) p[Y * w + X] = v; } }
            d = Kucult(Renk(p, Son768(Oku(sahnePal))), Enumerable.Repeat(true, w * h).ToArray(), w, h, k.S[0], k.S[1], false, k.S[2] != 0, hp[k.S[3]]); }
        return uret[no] = d; }
    static byte[] PcxYaz(byte[] d, int w, int h, byte[] pal) {
        var m = new MemoryStream(); var y = new BinaryWriter(m); y.Write(new byte[] { 10, 5, 1, 8, 0, 0, 0, 0 }); y.Write((ushort)(w - 1)); y.Write((ushort)(h - 1)); y.Write((ushort)100); y.Write((ushort)100); y.Write(new byte[24]); y.Write(Enumerable.Repeat((byte)255, 24).ToArray());
        int adim = w + w % 2; y.Write((byte)0); y.Write((byte)1); y.Write((ushort)adim); y.Write((ushort)1); y.Write((ushort)w); y.Write((ushort)h); y.Write(new byte[54]);
        for (int s = 0; s < h; s++) { int x = 0; while (x < w) { byte v = d[s * w + x]; int n = 1; while (x + n < w && n < 63 && d[s * w + x + n] == v) n++; if (n > 1 || v >= 0xC0) m.WriteByte((byte)(0xC0 | n)); m.WriteByte(v); x += n; } for (; x < adim; x++) m.WriteByte(0); }
        m.WriteByte(12); m.Write(pal, 0, 768); return m.ToArray(); }
    static byte[] PidYaz(byte[] d, int w, byte[] bas) {
        var m = new MemoryStream(); m.Write(bas, 0, 32); int i = 0; while (i < d.Length) { byte v = d[i]; int n = 1, son = (i / w + 1) * w; while (i + n < son && d[i + n] == v && n < 63) n++; if (n > 1 || v > 127) m.WriteByte((byte)(0xC0 + n)); m.WriteByte(v); i += n; } return m.ToArray(); }
    static int Sayi(BinaryReader r) { int n = 0, k = 0; while (true) { byte b = r.ReadByte(); n |= (b & 127) << k; if (b < 128) return n; k += 7; } }
    /// Bütün resimleri üretir; (yol, içerik) çiftlerini verir. Kaynaklar bozulmasın diye çağıran, oyunun kendi dosyalarını en sonda değiştirir.
    public static void Kur(string paket, string kok, Action<string, byte[]> yaz, Action<double> ilerle) {
        var z = new Resimler(kok); byte[] ham; using (var g = new GZipStream(File.OpenRead(paket), CompressionMode.Decompress)) using (var m = new MemoryStream()) { g.CopyTo(m); ham = m.ToArray(); }
        using (var r = new BinaryReader(new MemoryStream(ham), new System.Text.UTF8Encoding(false))) using (var md = MD5.Create()) {
            if (r.ReadByte() != 'C' || r.ReadByte() != 'R' || r.ReadByte() != '1') throw new Hata("A file of this release is damaged. Download it again.");
            z.hp = new Hp[r.ReadInt32()]; for (int i = 0; i < z.hp.Length; i++) { z.hp[i] = new Hp { Yol = r.ReadString(), Izin = r.ReadBytes(32) }; z.hp[i].Pal = Son768(z.Oku(z.hp[i].Yol)); }
            z.sahnePal = r.ReadString(); for (int n = r.ReadInt32(); n > 0; n--) { string f = r.ReadString(); z.sahne.Add(new KeyValuePair<string, short[]>(f, new[] { r.ReadInt16(), r.ReadInt16() })); }
            z.kay = new Kay[r.ReadInt32()]; for (int i = 0; i < z.kay.Length; i++) { var k = z.kay[i] = new Kay { Tur = r.ReadByte() }; if (k.Tur == 0) k.A = r.ReadString(); else if (k.Tur == 1) { k.A = r.ReadString(); k.B = r.ReadString(); k.S = r.ReadBytes(4); } else { k.S = r.ReadBytes(4); k.Kutu = new[] { r.ReadInt16(), r.ReadInt16(), r.ReadInt16(), r.ReadInt16() }; } }
            int top = r.ReadInt32(); for (int e = 0; e < top; e++) {
                string yol = r.ReadString(); bool pid = r.ReadByte() == 1; int w = r.ReadUInt16(), h = r.ReadUInt16(); byte[] pal = null, bas = null; int pk = 255; if (pid) bas = r.ReadBytes(32); else { pk = r.ReadByte(); if (pk == 255) pal = r.ReadBytes(768); }
                var s = new byte[r.ReadByte()][]; var bit = new int[s.Length + 1]; for (int i = 0; i < s.Length; i++) { var d = z.Kaynak(r.ReadInt32()); if (i == pk) pal = d.Pal; s[i] = d.P; if (r.ReadByte() == 1) { var l = r.ReadBytes(256); s[i] = Array.ConvertAll(d.P, v => l[v]); } bit[i + 1] = bit[i] + d.P.Length; }
                var sz = new byte[bit[s.Length]]; for (int i = 0; i < s.Length; i++) Buffer.BlockCopy(s[i], 0, sz, bit[i], s[i].Length);
                int nop = r.ReadInt32(); var op = new int[nop * 2]; for (int i = 0; i < nop; i++) { op[i * 2] = Sayi(r); if ((op[i * 2] & 1) == 1) { int q = Sayi(r); op[i * 2 + 1] = (q & 1) == 0 ? q >> 1 : -(q + 1 >> 1); } }
                var lit = r.ReadBytes(r.ReadInt32()); var c = new byte[w * h]; int p = 0, son = 0, lp = 0; bool tamam = true;
                for (int i = 0; i < nop; i++) { int n = op[i * 2] >> 1; if ((op[i * 2] & 1) == 1) { son += op[i * 2 + 1]; if (son < 0 || son + n > sz.Length) { tamam = false; break; } Buffer.BlockCopy(sz, son, c, p, n); son += n; } else { Buffer.BlockCopy(lit, lp, c, p, n); lp += n; } p += n; }
                var oz = r.ReadBytes(16); var b = !tamam ? null : pid ? PidYaz(c, w, bas) : PcxYaz(c, w, h, pal);
                if (b == null || !md.ComputeHash(b).SequenceEqual(oz)) throw new Hata("A picture in your copy isn't the original one (needed for " + yol + "). Choose " + "CLAW-1.4.5.4-Complete-Pack.zip" + " as you downloaded it.");
                yaz(yol, b); if (e % 100 == 0) ilerle((double)e / top); } } }
}
