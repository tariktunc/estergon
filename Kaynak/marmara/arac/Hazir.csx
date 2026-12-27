/// <summary>Hazır CC0 parçalar (hazir.py çıktısı). Haritada 1,2 kat büyür; malzeme ve ışık öbür yüzeylerle aynı yoldan geçer.</summary>
static class Hazir
{
    const float Kat = 1.2f;
    public static void Koy(string ad, float x, float z, float y, float yon, float boy = Kat)
    {
        using var f = new BinaryReader(File.OpenRead(Doku.Klasor + $"/../hazir/{ad}.bin")); int say = f.ReadInt32(); Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon);
        string Yazi(int n) => System.Text.Encoding.UTF8.GetString(f.ReadBytes(n)).TrimEnd('\0');
        for (int k = 0; k < say; k++)
        {
            string mad = Yazi(48), tur = Yazi(8); V3 ton = new(f.ReadSingle(), f.ReadSingle(), f.ReadSingle()); float pur = f.ReadSingle(); int n = f.ReadInt32(), m = f.ReadInt32();
            V3[] Uc() => [.. Enumerable.Range(0, n).Select(_ => new V3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle()))]; V3[] p = Uc(), d = Uc(); V2[] uv = [.. Enumerable.Range(0, n).Select(_ => new V2(f.ReadSingle(), f.ReadSingle()))]; int[] i = [.. Enumerable.Range(0, m).Select(_ => (int)f.ReadUInt32())];
            Mat mat = K.Matlar.FirstOrDefault(q => q.Ad == mad) ?? K.M(mad, ton, tur == "cam" ? null : mad, 1f, pur, tur: tur); K.Uc(mat, p, d, uv, i, boy);
        }
        K.F = e;
    }
    /// <summary>Parçanın gerçek boydaki kutusunu 1,2 katıyla çarpışmaya ekler.</summary>
    static void Kutu(string ad, float x, float z, float y, float yon, V3 c, V3 b) { Fr e = K.F; K.F = Fr.Don(new(x, y, z), yon); K.Sert(ad, c * Kat, b * Kat); K.F = e; }

    /// <summary>Otobüs durağı: camlar da mermi durdurur (haritadaki bütün camlar gibi), oturak basamak sayılmaz.</summary>
    public static void Durak(float x, float z, float y, float yon)
    {
        Koy("durak", x, z, y, yon); void B(string ad, V3 c, V3 b) => Kutu(ad, x, z, y, yon, c, b);
        B("Siper", new(-0.46f, 0.41f, -0.42f), new(2.41f, 0.82f, 0.35f)); B("Duvar", new(-1.875f, 1.12f, 0.006f), new(0.095f, 2.24f, 1.35f)); B("Cam", new(0, 1.12f, -0.629f), new(3.82f, 2.24f, 0.073f)); B("Cam", new(1.875f, 1.12f, 0.006f), new(0.075f, 2.24f, 1.35f)); B("Duvar", new(0, 2.36f, 0), new(4.0f, 0.25f, 1.5f)); B("Direk", new(2.52f, 1.25f, 0.46f), new(0.10f, 2.5f, 0.10f));
    }
    public static void Kulube(float x, float z, float y, float yon) { Koy("guvenlik_kulubesi", x, z, y, yon); Kutu("Duvar", x, z, y, yon, new(0.026f, 1.15f, 0.028f), new(1.60f, 2.3f, 1.60f)); }
    public static void ElektrikDolabi(float x, float z, float y, float yon) { Koy("elektrik_dolabi", x, z, y, yon); Kutu("Duvar", x, z, y, yon, new(0, 1.163f, 0), new(0.6f, 2.326f, 0.966f)); }
    public static void Bank(float x, float z, float y, float yon) { Koy("sade_bank", x, z, y, yon); Kutu("Siper", x, z, y, yon, new(0, 0.226f, 0), new(0.399f, 0.452f, 2.649f)); }
}
