using System.Diagnostics;
using System.Globalization;

// Marmara.exe KAYNAK CIKTI [bak=ad,ad|hepsi|yok] [boy=1600x900] [ornek=16] [isin=48] [tur=3] [yaz]
//   KAYNAK: plan.json ve ham/ klasörünün yeri. yaz: CIKTI/marmara.glb ve carpisma.json yazılır.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; Console.OutputEncoding = System.Text.Encoding.UTF8; Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.Idle;
string kok = args[0], cik = args[1]; Directory.CreateDirectory(cik); string Al(string k, string d) => args.FirstOrDefault(a => a.StartsWith(k + "=")) is { } v ? v[(k.Length + 1)..] : d; Ayar.Is = int.Parse(Al("is", "6")); Ayar.Ham = args.Contains("ham");
var saat = Stopwatch.StartNew(); Doku.Klasor = kok + "/ham"; K.Kus = args.Contains("kus"); K.Oyun = args.Contains("oyun"); Sahne.Kur(); foreach (Mat m in K.Matlar) m.Orta = m.Doku is null || m.Tur == "yazi" ? m.Ton : Doku.Al(m.Doku, "renk")!.Orta * m.Ton; foreach (Mat m in new[] { T.Cinar, T.Zeytin }) m.Orta = m == T.Cinar ? new(0.13f, 0.21f, 0.05f) : new(0.16f, 0.21f, 0.10f);
Yuzey[] ys = [.. K.Hepsi.Values.Where(y => y.I.Count > 0)]; Console.WriteLine($"{ys.Sum(y => y.I.Count / 3)} üçgen ({ys.Where(y => y.Karo == 100).Sum(y => y.I.Count / 3)} uzak, {ys.Where(y => y.Ince).Sum(y => y.I.Count / 3)} ince), {ys.Sum(y => y.P.Count)} köşe, {ys.Length} yüzey, {K.Cisim.Count} çarpışma, {saat.ElapsedMilliseconds} ms");
foreach (var g in ys.GroupBy(y => (y.Mat.Ad, y.Ince)).OrderByDescending(g => g.Sum(y => y.I.Count)).Take(16)) Console.Write($"{g.Key} {g.Sum(y => y.I.Count / 3)}; "); Console.WriteLine();
var dunya = new Dunya(ys); Console.WriteLine($"ağaç {saat.ElapsedMilliseconds} ms"); Gok.Hazirla(); Console.WriteLine($"gök {saat.ElapsedMilliseconds} ms"); Pisir.Kos(dunya, int.Parse(Al("isin", "48")), int.Parse(Al("tur", "3"))); Console.WriteLine($"ışık pişti {saat.ElapsedMilliseconds} ms"); if (args.Contains("yaz")) Cikti.Yaz(cik, ys); if (K.Oyun) { Cikti.Oyun(cik, ys); return; }
// Ölçek için silüetler yalnız resimlere girer, modele yazılmaz
int once = K.Hepsi.Count; string bak = Al("bak", "hepsi"); int[] boy = [.. Al("boy", "1600x900").Split('x').Select(int.Parse)]; int ornek = int.Parse(Al("ornek", "16")); Dunya? askerli = null, model = null;
Dunya Askerli() { if (askerli is not null) return askerli; var ana = K.Hepsi.Values.ToArray(); K.Hepsi.Clear(); foreach (var a in Bakislar.Asker) Parca.Asker(a.X, a.Z, a.Y, a.Yon, a.Bordo); foreach (Yuzey y in K.Hepsi.Values) y.E = [.. y.P.Select(_ => new V3(0.8f))]; return askerli = new([.. ys, .. K.Hepsi.Values]); }
foreach (Bakis b in Bakislar.Hepsi) { if (bak == "yok" || bak != "hepsi" && !bak.Split(',').Contains(b.Ad)) continue; Dunya d = b.Model || b.Ust ? model ??= new(ys, false) : Askerli(); if (b.Ust) Ciz.Cek(d, b, boy[0], boy[1], ornek, $"{cik}/{b.Ad}.png"); else Ciz.Cek(d, b, boy[0], boy[1], ornek, $"{cik}/{b.Ad}.png"); Console.WriteLine($"  {b.Ad} {saat.ElapsedMilliseconds} ms"); }
