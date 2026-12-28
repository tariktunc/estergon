using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Silahların denetimi. `--acik`: modeli ısmarlanan silahlar açılmış gibi koşar (Arsenal.Preview); yazılmazsa yayındaki liste denenir.
///   -- --test=gizli                            yayındaki liste: gizli silah ekranda, botlarda ve kayıtta yok, konukta kabul edilir
///   -- --test=cephane --acik                   kurallar, denge, atış ve doldurma, ağ paketleri, bot seçimi, sessizlik ve seçme ekranı
///   -- --test=secme --klasor=C:/...            seçme ekranı her ekran boyunda; pencereliyken resimleri de çeker (--boy=1920x1080 yalnız biri)
/// </summary>
public partial class Tests
{
    /// <summary>Bütün ateşli silahlar, daha seçilemeyenler de içinde: sayıları hazır olmalı.</summary>
    private static readonly WeaponSpec[] Every = [.. Arsenal.All.Where(w => !w.Melee)], Long = [.. Every.Where(w => w.Main)], Side = [.. Every.Where(w => !w.Main)];

    private async Task Arsenals()
    {
        if (!Arsenal.Preview)
        {
            Check(false, "cephane denemesi bütün silahlarla koşar: --acik yaz");
            return;
        }
        ArmoryRules();
        ArmoryBalance();
        SideBalance();
        Magazines();
        Wires();
        Tastes();
        SpeedUp(4);
        GameSettings.Weapon = WeaponKind.Carbine;
        async Task<Match> Pair()
        {
            Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
            Silence(match);
            await Until(() => !match.Frozen, 5f);
            return match;
        }
        foreach (WeaponSpec[] part in Every.Chunk(7)) await Duels(await Pair(), part); // Bire birde maç on öldürmede biter.
        Match last = await Pair();
        Opening();
        await Picks(last);
        await Handovers(last);
        Patterns(last);
        await Whispers(Pair);
        SpeedUp(1);
        await PickerSizes("");
    }

    // ---------------------------------------------------------------- Kurallar

    private void ArmoryRules()
    {
        Check(Every.Length == 47 && Long.Length == 34 && Enum.GetValues<WeaponKind>().Length == Arsenal.All.Count, "kırk yedi ateşli silah: otuz dört ana silah, on üç tabanca");
        Check(Every.Select(w => w.Name).Distinct().Count() == 47 && Every.Select(w => w.Hint).Distinct().Count() == 47 && Every.All(w => w.Hint.Length > 0), "her silahın adı ve açıklaması ayrı");
        Check(new[] { (GunClass.Rifle, 10), (GunClass.Sniper, 6), (GunClass.Smg, 9), (GunClass.Shotgun, 7), (GunClass.Lmg, 2), (GunClass.Pistol, 13) }.All(c => Every.Count(w => w.Class == c.Item1) == c.Item2), "türler: 10 tüfek, 6 keskin nişancı, 9 hafif makineli, 7 pompalı, 2 makineli, 13 tabanca");
        WeaponKind[] hidden = [.. Every.Where(w => !Arsenal.Shown(w.Kind)).Select(w => w.Kind)];
        Check(hidden.Length <= 11 && !Arsenal.Mains.Concat(Arsenal.Pistols).Any(w => hidden.Contains(w.Kind)) && Arsenal.Mains.Count + Arsenal.Pistols.Count == Every.Length - hidden.Length, $"modeli gelmeyen {hidden.Length} silah listelerde yok, ötekiler seçilebilir");
        foreach (GunClass type in Enum.GetValues<GunClass>().Where(c => c != GunClass.Knife))
        {
            bool[] natives = [.. Arsenal.Mains.Concat(Arsenal.Pistols).Where(w => w.Class == type).Select(w => w.Native)];
            Check(natives.SequenceEqual(natives.OrderBy(n => !n)), $"{type}: yerliler başta ({natives.Count(n => n)}/{natives.Length})");
        }

        // Mermi nişan alınan yere gider: yalnız keskin nişancı, o da dürbünsüzken sapar.
        Check(Every.All(w => w.Class == GunClass.Sniper == w.HipSpread > 0f && new Weapon(w.Kind).SpreadDegrees(0f, 1f) == 0f), "yalnız dürbünsüz atan keskin nişancı sapar, nişanda hiçbiri sapmaz");
        float[] far = [2f, 20f, 50f, 90f, 200f];
        foreach (WeaponSpec gun in Every.Where(w => w.Class == GunClass.Sniper))
        {
            bool light = gun.Kind == WeaponKind.Simsek;
            int Hits(float d, bool head, bool leg) => Mathf.CeilToInt(Soldier.MaxHealth / gun.Damage(d, head, leg));
            Check(far.All(d => Hits(d, false, false) == (light ? 2 : 1) && Hits(d, true, false) == 1 && Hits(d, false, true) == 2), $"{gun.Name}: gövdede {(light ? "iki" : "tek")}, kafada tek, bacakta iki mermi, her uzaklıkta");
        }
        Check(Every.Where(w => w.Class != GunClass.Sniper).All(w => w.LegMultiplier == 1f), "öbür silahlarda bacak gövdeyle aynı");
        Check(Needed(Arsenal.Of(WeaponKind.Kaplan), 30f, head: true) == 1 && Needed(Arsenal.Of(WeaponKind.Kaplan), 60f, head: true) == 2, "KAPLAN: yakında kafadan tek mermi, uzakta iki");
        Check(Needed(Arsenal.Of(WeaponKind.Topuz), 3f) == 1 && Needed(Arsenal.Of(WeaponKind.Topuz), 9f) > 2, "TOPUZ: burun buruna tek, dokuz metrede iki fişeği yetmez");
        Check(Needed(Arsenal.Of(WeaponKind.Gurz), 3f) == 2, "GÜRZ: yakında iki atış");
        WeaponSpec heavy = Arsenal.Of(WeaponKind.Balaban), wheel = Arsenal.Of(WeaponKind.Altipatlar);
        Check(Needed(heavy, 8f, head: true) == 1 && Needed(heavy, 8f) == 2 && Needed(heavy, 30f, head: true) == 2, "BALABAN: yakında kafadan tek, gövdeden iki mermi; uzakta kafadan da iki");
        Check(Needed(wheel, 40f, head: true) == 1 && Needed(wheel, 60f) == 2, "ALTIPATLAR: kırk metrede kafadan tek, altmış metrede gövdeden iki mermi");
        Check(Arsenal.Of(WeaponKind.Mehmetcik) is { Native: true, MagazineSize: 20 } && Needed(Arsenal.Of(WeaponKind.Mehmetcik), 30f) == 3, "MEHMETÇİK: yirmi mermi, otuz metrede üç mermi yeter");
        Check(Long.Max(w => w.FireInterval) == Arsenal.Of(WeaponKind.Tufan).FireInterval && Long.Min(w => w.Mobility) == Arsenal.Of(WeaponKind.Tufan).Mobility, "TUFAN: en yavaş atan ve en ağır silah");
        Check(Long.Where(w => w.Class == GunClass.Smg).All(w => Lethal(w, 5f) < Lethal(w, 50f)) && Side.All(w => w.Mobility >= 0.99f && w.DrawTime < Weapon.SwapTime), "hafif makineli uzakta zayıflar; tabanca çabuk çekilir, yavaşlatmaz");
        foreach (WeaponSpec gun in Every.Where(w => w.ShellTime > 0f))
            Near(gun.ReloadTime, gun.ShellEntry + gun.MagazineSize * gun.ShellTime + Weapon.ShellExit, 0.001f, $"{gun.Name}: yazılı doldurma süresi fişek sayısıyla aynı");
    }

    // ---------------------------------------------------------------- Denge

    /// <summary>Silahın bütün ölçüleri; hepsinde büyük olan iyidir.</summary>
    private static float[] Merits(WeaponSpec gun)
    {
        float[] at = [3f, 6f, 10f, 15f, 20f, 30f, 45f, 60f, 80f];
        return
        [
            .. at.Select(d => -Lethal(gun, d)), .. at.Select(d => -(Needed(gun, d, head: true) - 1) * gun.FireInterval),
            -gun.FireInterval, gun.Mobility, gun.MagazineSize, gun.MagazineSize + gun.StartReserve, -gun.ReloadTime, -gun.AimTime, -gun.HipSpread, -gun.DrawTime, -gun.Carry, -gun.AimZoom, gun.LegMultiplier,
        ];
    }

    private void ArmoryBalance()
    {
        float[] at = [5f, 15f, 30f, 60f];
        GD.Print("  silah      şarjör   hasar      atış/dk  doldurma  koşu   gövdeden öldürme (ms): " + string.Concat(at.Select(d => $"{d,6:0} m")) + "   kafadan 15 m   saniyede hasar (5 m)");
        void Row(WeaponSpec gun)
        {
            string harm = $"{(gun.Pellets > 1 ? $"{gun.Pellets}x" : "")}{gun.NearDamage:0}-{gun.FarDamage:0}";
            float dps = gun.Damage(5f, false) * Landing(gun, 5f) / gun.FireInterval;
            GD.Print($"  {gun.Name,-10} {gun.MagazineSize,3}+{gun.StartReserve,-4} {harm,-9} {60f / gun.FireInterval,6:0}   {gun.ReloadTime,5:0.00}   {gun.Mobility,5:0.00}                          "
                + string.Concat(at.Select(d => $"{Lethal(gun, d) * 1000f,8:0}")) + $"   {(Needed(gun, 15f, head: true) - 1) * gun.FireInterval * 1000f,8:0}   {dps,12:0}");
        }

        foreach (WeaponSpec gun in Every.OrderBy(w => w.Class)) Row(gun);
        Check(Beaten(Long) is { Length: 0 }, $"hiçbir ana silah başkasının her yönüyle gerisinde değil {Beaten(Long)}");
        foreach (GunClass type in new[] { GunClass.Rifle, GunClass.Smg, GunClass.Shotgun })
        {
            string twins = Twins([.. Long.Where(w => w.Class == type)]);
            Check(twins.Length == 0, $"{type}: her iki silah en az üç ölçüde yüzde sekizden çok ayrılır {twins}");
        }

        // Yakında, gövdeden: otomatik silahlar birbirine yakın, ilk altının sınırları içinde öldürür.
        WeaponSpec[] autos = [.. Long.Where(w => w.Class is GunClass.Rifle or GunClass.Smg or GunClass.Lmg)];
        float quick = autos.Min(w => Lethal(w, 5f)), slow = autos.Max(w => Lethal(w, 5f));
        Check(quick >= 0.24f && slow <= 0.4f, $"otomatik silahlar beş metrede {quick * 1000f:0}-{slow * 1000f:0} ms'de öldürür");
        foreach (WeaponSpec gun in Long.Where(w => w.FireInterval < 1f && w.Class == GunClass.Sniper))
            Check(gun.Mobility <= 0.88f && gun.AimTime >= 0.36f && gun.HipSpread > Arsenal.Of(WeaponKind.Sniper).HipSpread, $"{gun.Name}: hızlı atmanın bedeli ağırlık ve geç nişan");

        // Her uzaklıkta en iyisi değişir; tek bir silah her yerde öne geçmez.
        var best = Enumerable.Range(1, 90).GroupBy(d => Long.Where(w => w.Class != GunClass.Sniper).MinBy(w => Lethal(w, d))!.Kind).ToDictionary(g => g.Key, g => (From: g.Min(), To: g.Max(), Count: g.Count()));
        GD.Print("  keskin nişancı dışında en çabuk öldüren: " + string.Join(", ", best.Select(b => $"{Arsenal.Of(b.Key).Name} {b.Value.From}-{b.Value.To} m")));
        Check(best.Count >= 5 && best.Values.Max(b => b.Count) <= 45, $"en çabuk öldüren silah uzaklığa göre değişir ({best.Count} ayrı silah)");
        float[] places = [3f, 8f, 15f, 25f, 40f, 70f];
        GD.Print("  öneri: " + string.Join(", ", places.Select(d => $"{d:0} m {Arsenal.Of(GunAdvice.Suited(d)).Name}")));
        Check(places.Select(GunAdvice.Suited).Distinct().Count() >= 3 && places.All(d => Arsenal.Of(GunAdvice.Suited(d)).Main), "önerilen silah uzaklığa göre değişir");
    }

    /// <summary>Her ölçüde bir başkasından kötü ya da ona eşit olanlar: öyle bir silahı almanın anlamı kalmazdı.</summary>
    private static string Beaten(WeaponSpec[] guns) => string.Join(", ",
        from a in guns from b in guns where a != b && Merits(a).Zip(Merits(b)).All(m => m.First >= m.Second - 1e-5f) select $"{b.Name} < {a.Name}");

    /// <summary>Elde ayırt edilemeyen çiftler: hasar, hız, şarjör, doldurma, koşu, nişan ve menzilden en çok ikisi ayrı.</summary>
    private static string Twins(WeaponSpec[] guns)
    {
        static float[] Feel(WeaponSpec w) => [w.NearDamage, w.FarDamage, w.FireInterval, w.MagazineSize, w.ReloadTime, w.Mobility * 2f, w.AimTime, w.AimZoom, w.FalloffEnd, w.Spray];
        return string.Join(", ", from a in guns from b in guns where a.Kind < b.Kind
            && Feel(a).Zip(Feel(b)).Count(p => Mathf.Abs(p.First - p.Second) > 0.08f * Mathf.Min(p.First, p.Second)) < 3 select $"{a.Name} = {b.Name}");
    }

    /// <summary>Tabancalar kendi aralarında: hiçbiri gereksiz değil, hiçbiri ana silahın yerini tutmaz.</summary>
    private void SideBalance()
    {
        Check(Beaten(Side) is { Length: 0 }, $"hiçbir tabanca başkasının her yönüyle gerisinde değil {Beaten(Side)}");
        Check(Twins(Side) is { Length: 0 }, $"her iki tabanca en az üç ölçüde ayrılır {Twins(Side)}");
        WeaponSpec carbine = Arsenal.Of(WeaponKind.Carbine);
        float Slowest(WeaponSpec w, float d) => (Needed(w, d) - 1) * Mathf.Max(w.FireInterval, 0.12f); // İnsan saniyede sekizden çok basamaz.
        Check(Side.All(w => new[] { 5f, 15f, 30f, 45f }.All(d => (w.HoldInterval > 0f ? Slowest(w, d) : Lethal(w, d)) >= Lethal(carbine, d))), "hiçbir tabanca hiçbir uzaklıkta BOZKURT'tan çabuk öldürmez");
        GD.Print("  en çabuk öldüren tabanca: " + string.Join(", ", new[] { 3f, 8f, 15f, 25f, 40f, 60f }.Select(d => $"{d:0} m {Side.MinBy(w => Lethal(w, d))!.Name} {Lethal(Side.MinBy(w => Lethal(w, d))!, d) * 1000f:0} ms")));
        Check(new[] { 5f, 20f, 50f }.Select(d => Side.MinBy(w => Lethal(w, d))!.Kind).Distinct().Count() == 3, "en çabuk öldüren tabanca uzaklığa göre değişir");
    }

    // ---------------------------------------------------------------- Atış ve doldurma

    /// <summary>Sahnesiz: her silah şarjörünü boşaltır, kendi süresinde doldurur, yedeği bitince durur.</summary>
    private void Magazines()
    {
        const float dt = 1f / 60f;
        var pull = new SoldierCommand { Fire = true };
        foreach (WeaponSpec gun in Every)
        {
            var weapon = new Weapon(gun.Kind);
            int fired = 0, steps = 0;
            for (; steps < 6000 && fired < gun.MagazineSize; steps++) if (weapon.Tick(dt, pull, true)) fired++;
            float pace = steps * dt / Math.Max(1, fired - 1), wanted = Mathf.Max(gun.FireInterval, gun.HoldInterval);
            bool rate = Mathf.Abs(pace - wanted) < wanted * 0.05f + dt;
            for (int i = 0; i < 200 && !weapon.Reloading; i++) weapon.Tick(dt, default, true);
            float took = 0f;
            bool inside = true;
            for (; took < 12f && weapon.Reloading; took += dt)
            {
                weapon.Tick(dt, default, true);
                inside &= weapon.ReloadClip is >= 0f and <= 1f;
            }
            Check(rate && inside && Mathf.Abs(took - gun.ReloadTime) < 0.05f && weapon.Magazine == gun.MagazineSize && weapon.Reserve == gun.StartReserve - gun.MagazineSize,
                $"{gun.Name}: {fired} mermi {60f / pace:0}/dk hızla çıkar, {took:0.00} sn'de dolar ({weapon.Magazine}/{weapon.Reserve})");
            for (int i = 0; i < 60 * 240 && !weapon.Empty; i++) if (weapon.Tick(dt, i % 2 == 0 && !weapon.Reloading ? pull : default, true)) fired++;
            if (fired != gun.MagazineSize + gun.StartReserve || !weapon.Empty) Check(false, $"{gun.Name}: yedek bitince durur ({fired} atış)");
        }

        // Altıdan çok fişekte kayıt başa sarar, azında sona doğru oynar; ikisi de doğrulmayla biter.
        foreach (WeaponSpec gun in Every.Where(w => w.ShellTime > 0f))
        {
            var weapon = new Weapon(gun.Kind);
            weapon.Load(0, gun.StartReserve);
            weapon.Tick(dt, default, true);
            float last = 0f, back = 0f;
            int loops = 0;
            for (int i = 0; i < 600 && weapon.Reloading; i++)
            {
                if (weapon.ReloadClip < last - 0.001f) (loops, back) = (loops + 1, Mathf.Max(back, last - weapon.ReloadClip));
                last = weapon.ReloadClip;
                weapon.Tick(dt, default, true);
            }
            Check(loops == Math.Max(0, gun.MagazineSize - 6) && back < 0.16f && last > 0.98f, $"{gun.Name}: doldurma hareketi {gun.MagazineSize} fişeğe uyar ({loops} tekrar, sonu {last:0.00})");
        }
    }

    // ---------------------------------------------------------------- Ağ

    private void Wires()
    {
        var random = new Random(7);
        float Any() => (float)(random.NextDouble() * 2.0 - 1.0);
        var sent = new Snapshot();
        int empty = sent.Write().Length;
        foreach (WeaponSpec gun in Arsenal.All.Where(w => (int)w.Kind % 2 == 0)) // Bir pakete en çok 32 atış sığar.
            sent.Shots.Add(new Snapshot.Shot((byte)((int)gun.Kind % 16), Vector3.One, Vector3.One * 9f, new Vector3(Any(), Any(), Any()).Normalized(), (int)gun.Kind % 4 == 0, gun.Kind));
        foreach (WeaponSpec gun in Arsenal.All.Take(16)) sent.Soldiers.Add(new Snapshot.Entry((byte)gun.Kind, true, 77, new SoldierState { Weapon = Arsenal.All[^((int)gun.Kind + 1)].Kind }));
        foreach (KnifeLook look in Looks.Knives) sent.Soldiers.Add(new Snapshot.Entry(3, true, 77, new SoldierState { Weapon = WeaponKind.Knife, Look = (byte)look }));
        Snapshot got = Snapshot.Read(sent.Write());
        Check(got.Shots.Zip(sent.Shots).All(p => (p.First.Kind, p.First.Shooter, p.First.HitWorld) == (p.Second.Kind, p.Second.Shooter, p.Second.HitWorld)) && got.Shots.Count == sent.Shots.Count, $"{got.Shots.Count} silahın atışı paketten aynı çıkar");
        Check(got.Soldiers.Select(e => e.State.Weapon).SequenceEqual(sent.Soldiers.Select(e => e.State.Weapon)) && got.Soldiers.Select(e => e.State.Look).SequenceEqual(sent.Soldiers.Select(e => e.State.Look)), "askerlerin elindeki silah ve bıçağının biçimi paketten aynı çıkar");
        float tilt = got.Shots.Zip(sent.Shots).Max(p => Mathf.RadToDeg(p.First.Normal.AngleTo(p.Second.Normal)));
        Check(tilt < 1.2f, $"duvarın yönü iki baytta en çok {tilt:0.00} derece kayar");
        Vector3[] axes = [Vector3.Up, Vector3.Down, Vector3.Left, Vector3.Right, Vector3.Forward, Vector3.Back];
        var straight = new Snapshot();
        foreach (Vector3 axis in axes) straight.Shots.Add(new Snapshot.Shot(0, Vector3.Zero, Vector3.Zero, axis, true, WeaponKind.Balyemez));
        Check(Snapshot.Read(straight.Write()).Shots.Select(s => s.Normal).Zip(axes).All(p => p.First.IsEqualApprox(p.Second)), "düz duvar ve zeminin yönü bozulmaz");
        sent.Soldiers.Clear();
        Check(sent.Write().Length - empty == sent.Shots.Count * 16, "atış kaydı eskisi gibi 16 bayt");

        // Tanınmayan sayılar: gelecekteki ya da bozuk paket oyunu düşürmez, bayta sığmayan sayı başka silaha sarmaz.
        byte[] raw = straight.Write();
        raw[empty + 1] = 200; // İlk atışın türü
        Check(Arsenal.All.Any(w => w.Kind == Snapshot.Read(raw).Shots[0].Kind), "tanınmayan atış türü bilinen bir silaha çekilir");
        Check(new[] { -5, (int)WeaponKind.Cutter + 1, 200, 256, 263, 99999, int.MinValue, int.MaxValue }.All(k => Arsenal.Known(k) == WeaponKind.Carbine), "tanınmayan sayı BOZKURT sayılır, keski olmaz");
        bool sound = true;
        foreach (WeaponSpec gun in Arsenal.All)
        {
            var stream = new MemoryStream();
            var was = new Carried(gun.Kind, gun.MagazineSize, gun.StartReserve, 9);
            was.Write(new BinaryWriter(stream));
            stream.Position = 0;
            Carried now = Carried.Read(new BinaryReader(stream));
            sound &= gun.Main ? now == was : now.Kind == WeaponKind.Carbine;
        }
        Check(sound && Carried.Valid((int)WeaponKind.Balyemez, 7, 9999, -4) is { Magazine: 100, Reserve: 0, Look: 0 } && Carried.Valid(999, 0, 5, 5).Kind < WeaponKind.Lodos + 1 && Carried.Valid((int)WeaponKind.Knife, 1, 5, 5).Kind == WeaponKind.Carbine, "taşınan ve yere düşen silah mermisiyle aynı çıkar, bozuğu düzeltilir");
        Check(Net.Version == 15, $"ağ sürümü {Net.Version}");

        // Seçilenler: beş bayt. Yanlış yuvadaki silah geri çevrilir, tanınmayan görünüş düz sayılır.
        var gear = new Loadout(WeaponKind.Tufan, 0, WeaponKind.Altipatlar, 0, (byte)KnifeLook.Pala);
        Check(gear.Pack().Length == Loadout.Size && Loadout.Read(gear.Pack()) == gear, "seçilenler paketten aynı çıkar");
        byte[][] bad = [[], [1, 0, 3, 0], [1, 0, 3, 0, 0, 0], [200, 0, 3, 0, 0], [(byte)WeaponKind.Knife, 0, 3, 0, 0], [(byte)WeaponKind.Sahbaz, 0, 3, 0, 0], [1, 0, 1, 0, 0]];
        Check(bad.All(b => Loadout.Read(b) is null), "bozuk ve yanlış yuvadaki silah seçilemez");
        Check(!Arsenal.Shown(WeaponKind.Kaplan) && Loadout.Read([(byte)WeaponKind.Kaplan, 0, (byte)WeaponKind.Serce, 0, 0]) is { Main: WeaponKind.Kaplan, Pistol: WeaponKind.Serce }, "konuğun oyununda açık olan silah burada gizli olsa da kabul edilir");
        Check(Loadout.Read([1, 9, 3, 200, 77]) == new Loadout(WeaponKind.Smg, 0, WeaponKind.Pistol, 0, 0) && Loadout.Read([1, 0, 3, 0, (byte)KnifeLook.Sungu]) is { Blade: 0 }, "tanınmayan desen ve modeli gelmeyen bıçak düz görünür");
        Check(SoldierState.Size == 15 && Carried.Size == 6, "görünüş, durum ve silah kayıtlarında birer bayt");
    }

    // ---------------------------------------------------------------- Yayındaki liste

    /// <summary>Gizli silahlar hiçbir yoldan ele geçmez; listesi daha uzun bir oyundan gelen konuğunki ise herkeste çalışır.</summary>
    private async Task Hidden()
    {
        WeaponKind[] hidden = [.. Every.Where(w => !Arsenal.Shown(w.Kind)).Select(w => w.Kind)];
        string Names(IEnumerable<WeaponKind> kinds) => string.Join(", ", kinds.Select(k => Arsenal.Of(k).Name));
        GD.Print($"  açık: {Names(Arsenal.Mains.Concat(Arsenal.Pistols).Select(w => w.Kind))}; bıçak {string.Join(", ", Looks.Knives)}; gizli {hidden.Length}");
        Check(Every.Where(w => w.Kind < WeaponKind.Kaplan).All(w => Arsenal.Mains.Concat(Arsenal.Pistols).Contains(w)), "eski silahların hepsi açık");
        WeaponKind first = Arsenal.Start(WeaponKind.Mehmetcik, WeaponKind.Carbine), side = Arsenal.Start(WeaponKind.Sahbaz, WeaponKind.Pistol);
        Check(Arsenal.Shown(first) && Arsenal.Shown(side), $"oyunla gelen silahlar açık: {Names([first, side])}");

        // Botlar
        var random = new RandomNumberGenerator { Seed = 5 };
        foreach (BotStyle style in Enum.GetValues<BotStyle>())
        {
            var own = new Dictionary<WeaponKind, int>();
            WeaponKind? last = null;
            int repeats = 0;
            for (int i = 0; i < 4000; i++)
            {
                WeaponKind kind = BotGuns.Pick(style, last, random);
                if (kind == last) repeats++;
                own[kind] = own.GetValueOrDefault((last = kind).Value) + 1;
            }
            GD.Print($"  {style,-7} " + string.Join(", ", own.OrderByDescending(p => p.Value).Take(6).Select(p => $"{Arsenal.Of(p.Key).Name} %{p.Value / 40f:0}")));
            Check(repeats == 0 && own.Count == Arsenal.Mains.Count && own.Keys.All(Arsenal.Shown), $"{style}: yalnız açık silahları alır, hepsini kullanır");
        }
        Check(Enumerable.Range(0, 2000).All(_ => Arsenal.Shown(BotGuns.PickPistol(random))), "botların tabancası da açık olanlardan");
        Check(Enumerable.Range(1, 90).All(d => Arsenal.Shown(GunAdvice.Suited(d))), "uzaklığa göre öneri yalnız açık silah");

        // Oyuncu: gizli olanı seçemez, ekranda kartı yoktur.
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 2 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!;
        await Until(() => !match.Frozen, 6f);
        GunPicker picker = FindHud().GetChildren().OfType<GunPicker>().Single();
        Check(picker.Items.Count == Arsenal.Mains.Count + Arsenal.Pistols.Count + Looks.Knives.Count && picker.Items.All(x => Arsenal.Shown(x.Kind)), $"seçme ekranında yalnız açık olanlar var ({picker.Items.Count} kart)");
        Loadout before = GameSettings.Gear;
        match.Teleport(me, match.Map.SpawnsOf(me.Team)[0], 0f);
        await Ticks(3);
        foreach (WeaponKind kind in hidden) match.ChooseWeapon(kind);
        Check(GameSettings.Gear == before && me.Main.Kind == before.Main && me.Sidearm.Kind == before.Pistol, "gizli silah seçilemez");

        // Ekran: yalnız taşınanlar kuruludur; gizli silahların modeli bellekte yoktur.
        string InView() => string.Join(", ", match.Player!.View.FindChildren("*", "AnimationPlayer", true, false).Select(n => n.GetParent().Name.ToString()).Where(n => n != "Eller").Order());
        string Carried3() => string.Join(", ", new[] { me.Main.Kind, me.Sidearm.Kind, me.Blade.Kind }.Select(k => k.ToString()).Order());
        int props = GunModel.PropCount, open = GunModel.All.Where(g => Arsenal.Shown(g.Kind)).Select(g => g.Name).Distinct().Count() + KnifeModels.All.Count() + (Skills.On ? Cutter.Models.Length : 0); // Keski ilk çekilişte beklenmesin diye hazırlanır.
        Check(props == open, $"bellekte yalnız açık silahların modeli var ({props}, açık olanların dosyası {open})");
        int extra = 0;
        foreach (WeaponSpec gun in Arsenal.Mains.Concat(Arsenal.Pistols))
        {
            match.ChooseWeapon(gun.Kind);
            await Frames(3);
            if (GunModel.Of(gun.Kind).Light) await Until(() => InView() == Carried3(), 1f); // Ağır dosyalı silah arka planda yüklenir, o sırada eskisi elde kalır.
            if (InView() != Carried3() || !me.Carries(gun.Kind)) extra++;
        }
        me.TakeMain(WeaponKind.Sniper, 5, 10); // Yerden alınan
        await Frames(3);
        string next = GunModel.Of(GameSettings.Gear.Main).Light ? $"{GameSettings.Gear.Main}" : ""; // Seçili ağır dosyalı silah sonraki doğuş için hazır bekler.
        string ready = string.Join(", ", Carried3().Split(", ").Append(next).Where(n => n != "").Distinct().Order());
        Check(extra == 0 && InView() == ready, $"ekranda yalnız taşınan üç silah ve sonraki doğuşta gelecek olan kurulu ({InView()}; seçerken {extra} yanlış)");
        GameSettings.Gear = before;

        // Konuk: aynı ağ sürümünde, silahı açılmış daha yeni bir oyundan gelmiş olabilir (tek kopyada 1 numaralı bağlantı yerine).
        int refused = match.RejectedChoices, wrong = 0;
        foreach (WeaponKind kind in hidden)
        {
            WeaponSpec gun = Arsenal.Of(kind);
            Loadout gear = gun.Main ? before with { Main = kind } : before with { Pistol = kind };
            match.Teleport(me, match.Map.SpawnsOf(me.Team)[0], 0f);
            await Ticks(2);
            bool taken = match.RemoteChoice(1, gear.Pack()) && match.ChoiceOf(me) == gear && me.Carries(kind);
            Carried drop = Carried.Valid((int)kind, 0, gun.MagazineSize, gun.StartReserve);
            bool held = me.Capture().Weapon == kind;
            await Frames(3);
            if (!taken || !held || InView() != Carried3() || GunModel.Of(kind).Body.GetSurfaceCount() == 0 || drop.Kind != (gun.Main ? kind : WeaponKind.Carbine)) wrong++;
        }
        await Frames(3);
        Check(wrong == 0 && match.RejectedChoices == refused, $"konuğun elindeki gizli silah kabul edilir, görünür ve yere düşer ({hidden.Length - wrong}/{hidden.Length})");
        GD.Print($"  gizli silahlar görüldükten sonra bellekteki model {GunModel.PropCount}");
    }

    // ---------------------------------------------------------------- Botlar

    private void Tastes()
    {
        var random = new RandomNumberGenerator { Seed = 11 };
        const int lives = 4000;
        var total = new Dictionary<WeaponKind, int>();
        int repeats = 0;
        foreach (BotStyle style in Enum.GetValues<BotStyle>())
        {
            var own = new Dictionary<WeaponKind, int>();
            WeaponKind? last = null;
            for (int i = 0; i < lives; i++)
            {
                WeaponKind kind = BotGuns.Pick(style, last, random);
                if (kind == last) repeats++;
                last = kind;
                own[kind] = own.GetValueOrDefault(kind) + 1;
                total[kind] = total.GetValueOrDefault(kind) + 1;
            }
            GD.Print($"  {style,-7} " + string.Join(", ", own.OrderByDescending(p => p.Value).Take(6).Select(p => $"{Arsenal.Of(p.Key).Name} %{p.Value * 100f / lives:0}")));
            Check(own.Values.Max() < lives * 0.35f, $"{style}: tek silaha takılmaz");
        }
        float all = total.Values.Sum();
        GD.Print("  bütün botlar: " + string.Join(", ", Arsenal.Mains.Select(w => $"{w.Name} %{total.GetValueOrDefault(w.Kind) * 100f / all:0.0}")));
        Check(repeats == 0, "bot aynı silahı arka arkaya iki yaşamda almaz");
        Check(Arsenal.Mains.All(w => total.GetValueOrDefault(w.Kind) > all * 0.006f) && total.Count == Arsenal.Mains.Count && total.Values.Max() < all * 0.15f, "botlar görünen silahların hepsini alır, gizliyi almaz, hiçbiri çoğunluk değil");
        var sides = Enumerable.Range(0, lives).Select(_ => BotGuns.PickPistol(random)).GroupBy(k => k).ToDictionary(g => g.Key, g => g.Count() * 100f / lives);
        GD.Print("  tabancaları: " + string.Join(", ", sides.OrderByDescending(p => p.Value).Select(p => $"{Arsenal.Of(p.Key).Name} %{p.Value:0}")));
        Check(sides.Count == Arsenal.Pistols.Count && sides.Values.Min() > 4f && sides.Keys.All(Arsenal.Shown), "botlar görünen tabancaların hepsini taşır");

        foreach (WeaponSpec gun in Every)
        {
            (float near, float far) = BotGuns.Room(gun);
            bool fits = gun.Class switch { GunClass.Sniper => near >= 12f && far >= 45f, GunClass.Shotgun => near == 0f && far <= 10f, _ => far >= 12f };
            int least = Enumerable.Range(0, 50).Min(_ => BotGuns.Burst(gun, 20f, random));
            if (!fits || near >= far || least < 1) Check(false, $"{gun.Name}: botun duruşu türüne uygun ({near}-{far} m, en az {least} mermi)");
        }
        var pump = new Weapon(WeaponKind.Topuz);
        Check(BotGuns.Holds(pump, 20f) && !BotGuns.Holds(pump, 5f) && !BotGuns.Holds(new Weapon(WeaponKind.Kocbasi), 25f) && !BotGuns.Holds(new Weapon(WeaponKind.Yildirim), 80f), "botlar pompalıyla menzilinin ötesine atmaz, keskinle uzağa atar");
    }

    // ---------------------------------------------------------------- Maçta

    /// <summary>Her silahla on metredeki rakibe basılı tetikle atılır: mermi sayısı ve süre tabloyla aynı çıkmalı.</summary>
    private async Task Duels(Match match, WeaponSpec[] guns)
    {
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        PlayerController player = match.Player!;
        int shots = 0;
        var kinds = new HashSet<WeaponKind>();
        void OnShot(ShotInfo s) { if (s.Shooter == me) (shots, _) = (shots + 1, kinds.Add(s.Kind)); }
        match.ShotFired += OnShot;
        Unmarked(match);
        foreach (WeaponSpec gun in guns)
        {
            float distance = gun.Pellets > 1 ? 4f : 10f;
            await Face(match, gun.Kind, distance);
            (shots, int ticks) = (0, 0);
            kinds.Clear();
            player.Scripted = AimFrom(me, enemy.ChestPosition) with { Aim = true, Slot = gun.Slot };
            await Ticks(40);
            for (; ticks < 300 && enemy.Alive; ticks++)
            {
                player.Scripted = AimFrom(me, enemy.ChestPosition) with { Aim = true, Fire = true, Slot = gun.Slot };
                await Ticks(1);
            }
            player.Scripted = AimFrom(me, me.EyePosition + Vector3.Right);
            Drop? left = match.Drops.All.LastOrDefault();
            int need = Needed(gun, distance);
            float took = (ticks - 1) / 60f, wanted = (need - 1) * Mathf.Max(gun.FireInterval, gun.HoldInterval);
            Check(!enemy.Alive && shots == need && kinds.SetEquals([gun.Kind]) && took < wanted + 0.09f && left is not null, $"{gun.Name}: {distance:0} metrede {shots} atışta öldürür (tablo {need}), {took * 1000f:0} ms");
        }
        match.ShotFired -= OnShot;
    }

    /// <summary>Eldeki model silah değişince kurulur: o kare uzamasın.</summary>
    private void Opening()
    {
        var times = new List<float>();
        foreach (GunModel gun in GunModel.All)
        {
            ulong start = Time.GetTicksUsec();
            Node3D scene = gun.Create(Team.Blue);
            AddChild(scene);
            _ = new GunRig(scene);
            times.Add((Time.GetTicksUsec() - start) * 0.001f);
            scene.Free();
        }
        times.Sort();
        Check(times.Count == Arsenal.All.Count && times[times.Count / 2] < 4f, $"silahın eldeki modeli bir karede kurulur (ortanca {times[times.Count / 2]:0.00} ms, en uzun {times[^1]:0.0} ms)");
    }

    /// <summary>Üste tabanca ve bıçak da hemen değişir; sahada sonraki doğuşa kalır, ana silaha dokunmaz.</summary>
    private async Task Picks(Match match)
    {
        Soldier me = match.LocalSoldier!;
        Loadout before = GameSettings.Gear;
        await Until(() => me.Alive, 5f);
        match.Teleport(me, match.Map.SpawnsOf(me.Team)[0], 0f);
        await Ticks(3);
        match.ChooseWeapon(WeaponKind.Balaban);
        Check(me.Sidearm.Kind == WeaponKind.Balaban && me.Held == HeldSlot.Pistol && me.Main.Kind == before.Main && me.Carries(WeaponKind.Balaban) && !me.Carries(WeaponKind.Pistol), "üste seçilen tabanca hemen elde, ana silah yerinde");
        match.ChooseWeapon(WeaponKind.Knife, (byte)KnifeLook.Pala);
        Check(me.Held == HeldSlot.Knife && me.Capture() is { Weapon: WeaponKind.Knife, Look: (byte)KnifeLook.Pala } && GameSettings.Knife == KnifeLook.Pala, "bıçağın biçimi seçilir, durum paketinde yazar");
        match.ChooseWeapon(WeaponKind.Serce);
        match.ChooseWeapon(WeaponKind.Knife, (byte)KnifeLook.Sungu);
        Check(GameSettings.Pistol == WeaponKind.Balaban && me.Sidearm.Kind == WeaponKind.Balaban && GameSettings.Knife == KnifeLook.Klasik && me.Blade.Look == (byte)KnifeLook.Klasik, "gizli tabanca seçilemez, gizli bıçak klasik kalır");
        match.Teleport(me, Field, 0f);
        await Ticks(3);
        match.ChooseWeapon(WeaponKind.Altipatlar);
        Check(GameSettings.Pistol == WeaponKind.Altipatlar && me.Sidearm.Kind == WeaponKind.Balaban, "sahada seçilen tabanca elde değişmez");
        match.Teleport(me, Field, 0f);
        Check(me.Sidearm is { Kind: WeaponKind.Altipatlar, Magazine: 6 } && me.Held == HeldSlot.Main, "sonraki doğuşta seçilen tabancayla doğulur");
        foreach (Soldier bot in match.Soldiers.Where(s => s != me)) Check(bot.Sidearm.Spec.Class == GunClass.Pistol && bot.Main.Spec.Main && Arsenal.Shown(bot.Main.Kind), $"bot silahlı: {bot.Main.Spec.Name}, {bot.Sidearm.Spec.Name}, {Looks.Title(WeaponKind.Knife, bot.Blade.Look)}");
        GameSettings.Gear = before;
        match.Teleport(me, Field, 0f);
    }

    /// <summary>Yeni silah yere düşer, yazısı adıyla çıkar, alınınca mermisiyle gelir.</summary>
    private async Task Handovers(Match match)
    {
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        PlayerController player = match.Player!;
        foreach (WeaponKind kind in new[] { WeaponKind.Kocbasi, WeaponKind.Yildirim, WeaponKind.Balyemez })
        {
            await Face(match, WeaponKind.Carbine, 2f);
            enemy.Main.Equip(kind);
            enemy.Main.Load(2, 11);
            await Until(() => !enemy.Protected, 3f);
            match.ApplyDamage(me, enemy, 999f, true, WeaponKind.Carbine);
            await Ticks(40);
            Drop drop = match.Drops.All[^1];
            player.Scripted = AimFrom(me, drop.Spot);
            await Ticks(20);
            await Frames(2);
            string name = Arsenal.Of(kind).Name;
            bool said = FindHud().FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && l.Text == Words.Of("{0} AL", name));
            bool taken = match.Drops.Give(me, drop.Id);
            Check(drop.Gun.Kind == kind && said && taken && me.Main.Kind == kind && (me.Main.Magazine, me.Main.Reserve) == (2, 11), $"{name}: yere düşer, yazısı çıkar, mermisiyle alınır");
        }
    }

    /// <summary>Pompalıların deseni: genişlik silaha göre, ağdan geçen yönle başka ekranda da aynı.</summary>
    private void Patterns(Match match)
    {
        Soldier me = match.LocalSoldier!;
        Vector3 from = me.EyePosition, way = new Vector3(1f, 0.03f, 0.05f).Normalized();
        foreach (WeaponSpec gun in Every.Where(w => w.Pellets > 1))
        {
            Pellet[] mine = Blast.Trace(me, gun, from, way);
            var packet = new Snapshot();
            packet.Shots.Add(new Snapshot.Shot(0, from, from + way * Blast.Reach, Vector3.Up, false, gun.Kind));
            Snapshot.Shot seen = Snapshot.Read(packet.Write()).Shots[0];
            float off = mine.Zip(Blast.Trace(me, Arsenal.Of(seen.Kind), seen.From, (seen.To - seen.From).Normalized()), (a, b) => a.To.DistanceTo(b.To)).Max();
            float widest = mine.Max(p => Mathf.RadToDeg((p.To - from).AngleTo(way)));
            Check(mine.Length == 8 && off < 0.15f && Mathf.Abs(widest - 2.4f * Soldier.Scale * gun.Spray) < 0.06f, $"{gun.Name}: saçma {widest:0.0} derece açılır, başka ekranda {off * 100f:0.0} cm fark");
        }
    }

    /// <summary>Susturuculu silahı uzaktaki bot duymaz, haritada göstermez; sesli silahı duyar.</summary>
    private async Task Whispers(Func<Task<Match>> pair)
    {
        const int bursts = 60; // Bot her atışı dörtte bir olasılıkla duyar.
        static void Bang(Match match, Soldier who, WeaponKind kind) => match.ReportShot(new ShotInfo(who, who.EyePosition, who.EyePosition + Vector3.Up * 30f, Vector3.Up, null, false, kind), false);
        async Task<bool> Noticed(WeaponKind kind, float distance)
        {
            Match quiet = await pair(); // Bir kez duyan bot bir süre yenisini bildirmez; her deneme yeni maçta.
            await Face(quiet, kind, distance);
            if (quiet.Tactics.ClueNear(quiet.Soldiers[1], 60f)) Check(false, "atıştan önce bot bir şey duymamalı");
            for (int i = 0; i < bursts; i++) Bang(quiet, quiet.LocalSoldier!, kind);
            return quiet.Tactics.ClueNear(quiet.Soldiers[1], 60f);
        }
        Check(await Noticed(WeaponKind.Carbine, 16f), "16 metredeki bot BOZKURT'u duyar");
        Check(!await Noticed(WeaponKind.Baykus, 16f), "16 metredeki bot BAYKUŞ'u duymaz");
        Check(await Noticed(WeaponKind.Baykus, 5f), "5 metredeki bot BAYKUŞ'u duyar");
        Match match = await pair();
        await Face(match, WeaponKind.Carbine, 20f);
        AudioStreamPlayer3D? Far(WeaponKind kind) => match.Effects.GetChildren().OfType<AudioStreamPlayer3D>().Where(p => p.Stream == Sounds.ShotOf(kind)).MaxBy(p => p.MaxDistance);
        Check(Every.Where(w => w.Carry < 1f).Select(w => w.Kind).SequenceEqual([WeaponKind.Baykus, WeaponKind.Golge, WeaponKind.Pusat]) && Every.All(w => w.Carry is 1f or < 0.5f), "susturucular: BAYKUŞ, GÖLGE, PUSAT");
        Bang(match, match.Soldiers[1], WeaponKind.Baykus);
        Check(Far(WeaponKind.Baykus) is { MaxDistance: < 65f }, "BAYKUŞ'un sesi 65 metreye ulaşmaz");
    }

    // ---------------------------------------------------------------- Seçme ekranı

    private async Task PickerLook() => await PickerSizes(_args.GetValueOrDefault("klasor", ""));

    /// <summary>Seçme ekranı her ekran boyunda: taşmıyor, komşularına değmiyor, yazılar sığıyor; her karta okla gidiliyor.</summary>
    private async Task PickerSizes(string folder)
    {
        Loadout start = GameSettings.Gear;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 8 }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!;
        match.Player!.Scripted = new SoldierCommand { Yaw = Mathf.Pi };
        await Until(() => !match.Frozen, 6f);
        Hud hud = FindHud();
        GunPicker picker = hud.GetChildren().OfType<GunPicker>().Single();
        Vector2I before = GetTree().Root.Size;
        List<GunTip> worst = [new(WeaponKind.Balyemez, Words.Of("SENİ BU VURDU")), new(WeaponKind.Yildirim, Words.Of("UZAK MESAFE")), new(WeaponKind.Kocbasi, Words.Of("EN ÇOK İŞİNE YARAYAN"))];

        Vector2I[] sizes = [new(1280, 720), new(1024, 768), new(1366, 768), new(1920, 1080), new(1920, 1200), new(2560, 1080), new(3440, 1440), new(5120, 1440)];
        if (_args.TryGetValue("boy", out string? one)) sizes = [new(int.Parse(one.Split('x')[0]), int.Parse(one.Split('x')[1]))];
        foreach (Vector2I size in sizes)
        {
            GetTree().Root.Size = size;
            await Frames(4);
            string name = $"{size.X}x{size.Y}";
            match.Teleport(me, Field, Mathf.Pi);
            await Until(() => !me.Protected, 4f);
            picker.Toggle(true);
            await Frames(4);
            foreach (GunClass type in Pages(picker))
            {
                picker.TabOf(type)!.EmitSignal(BaseButton.SignalName.Pressed);
                await Frames(2);
                Fits(hud, picker, $"{name}, canlıyken, {type}", size);
                if (size.X is 1920 or 3440) await Shoot(folder, $"secme-{name}-{type}");
            }
            picker.Toggle(false);

            match.ApplyDamage(match.Soldiers[^1], me, 999f, true, WeaponKind.Yildirim);
            await Seconds(0.6f);
            Check(hud.Picking && picker.Tips.Count > 0, $"{name}: ölünce önerilerle açılır");
            Fits(hud, picker, $"{name}, ölüyken", size);
            await Shoot(folder, $"secme-{name}");
            picker.Advise(worst);
            await Frames(3);
            Fits(hud, picker, $"{name}, en uzun önerilerle", size);
            await Until(() => me.Alive, 10f);
        }
        GetTree().Root.Size = before;
        await Frames(4);

        // Oklar: her türde her karta gidilir, ekrandan çıkılmaz.
        match.Teleport(me, Field, Mathf.Pi);
        picker.Toggle(true);
        await Frames(4);
        picker.Advise(worst);
        await Frames(3);
        foreach (GunClass type in Pages(picker))
        {
            picker.TabOf(type)!.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            Button[] shown = [.. picker.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.IsVisibleInTree())];
            var reached = new HashSet<Control> { shown[0] };
            var queue = new Queue<Control>(reached);
            while (queue.TryDequeue(out Control? at))
                foreach (Godot.Side side in Enum.GetValues<Godot.Side>())
                    if (at.FindValidFocusNeighbor(side) is { } next && reached.Add(next)) queue.Enqueue(next);
            Check(reached.SetEquals(shown), $"{type}: oklarla {reached.Count} düğmenin hepsine gidilir, seçme ekranından çıkılmaz");
            int cards = picker.Cards.Count(c => c.Visible), tabs = picker.Tabs.Count > 1 ? picker.Tabs.Count : 0;
            Check(cards is > 0 and <= 10 && shown.Length == 3 + tabs + cards + (type == GunClass.Knife ? 0 : GunSkins.Count), $"{type}: ekranda en çok on kart ({cards}), silahlarda altlarında desenler");
        }
        picker.Advise([]);
        picker.Toggle(false);
        GetViewport().GuiReleaseFocus();
        picker.Toggle(true);
        await Frames(4);
        async Task Press(params Key[] keys)
        {
            foreach (Key key in keys)
            {
                foreach (bool down in new[] { true, false }) GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down });
                await Frames(2);
            }
        }
        string About() => picker.FindChildren("*", "Label", true, false).Cast<Label>().Select(l => l.Text).FirstOrDefault(t => t.Contains(" · ")) ?? "";
        bool On(WeaponKind kind) => GetViewport().GuiGetFocusOwner() == picker.CardOf(kind) && About() == $"{Arsenal.Of(kind).Name} · {Words.Of(Arsenal.Of(kind).Hint)}";
        Check(picker.Group == GunClass.Rifle && On(WeaponKind.Carbine), $"açılınca eldeki silahın türü ve kartı seçili ({About()})");
        if (Arsenal.Mains.Count <= 6)
        {
            Check(picker.Tabs.Count == (Looks.Knives.Count > 1 ? 3 : 2) && picker.Tabs[0].IsVisibleInTree() && Arsenal.Mains.All(w => picker.CardOf(w.Kind).IsVisibleInTree()), $"silah azken ana silahların hepsi bir arada, tek bıçağın türü görünmez ({picker.Tabs.Count} satır)");
            float wide = picker.Size.X;
            foreach (WeaponSpec gun in Arsenal.Mains)
            {
                picker.CardOf(gun.Kind).GrabFocus();
                await Frames(2);
                if (!On(gun.Kind) || picker.Size.X != wide) Check(false, $"{gun.Name}: açıklaması yazar, ekranın eni değişmez ({About()}, {wide} / {picker.Size.X})");
            }
            picker.CardOf(WeaponKind.Carbine).GrabFocus();
            await Press(Key.Left, Key.Right, Key.Right);
            Check(On(Arsenal.Mains[1].Kind), $"sol ok türlere döner, sağ ok sıradaki silaha geçer ({About()})");
            await Press(Key.Left);
            await Press(Key.Down);
            WeaponKind under = Arsenal.Mains[3].Kind;
            Check(On(under), $"aşağı ok alt satıra geçer ({About()})");
            await Press(Key.Enter);
            Check(GameSettings.Weapon == under && !hud.Picking, $"Enter seçer ve sahada ekranı kapatır ({GameSettings.Weapon})");
        }
        else
        {
            // Silahlar azar azar açılır: beklenenler o günkü listeden okunur.
            WeaponKind sniper = picker.Items.First(x => Arsenal.Of(x.Kind).Class == GunClass.Sniper).Kind, sidearm = Arsenal.Pistols.Any(p => p.Kind == WeaponKind.Balaban) ? WeaponKind.Balaban : WeaponKind.Pistol;
            await Press(Key.Right);
            Check(On(WeaponKind.Rifle), $"sağ ok sıradaki silaha geçer, açıklaması yazar ({About()})");
            await Press(Key.Left, Key.Left, Key.Left, Key.Down);
            Check(picker.Group == GunClass.Sniper && GetViewport().GuiGetFocusOwner() == picker.TabOf(GunClass.Sniper), "sol ok türlere döner, aşağı ok sıradaki türü açar");
            await Press(Key.Right);
            Check(On(sniper), $"sağ ok o türün ilk silahına gider ({About()})");
            await Press(Key.Right, Key.Enter);
            Check(GameSettings.Weapon == WeaponKind.Sniper && !hud.Picking, $"Enter seçer ve sahada ekranı kapatır ({GameSettings.Weapon})");
            picker.Toggle(true);
            await Frames(3);
            picker.TabOf(GunClass.Pistol)!.EmitSignal(BaseButton.SignalName.Pressed);
            picker.CardOf(sidearm).EmitSignal(BaseButton.SignalName.Pressed);
            picker.CardOf(WeaponKind.Knife, (byte)KnifeLook.Pala).EmitSignal(BaseButton.SignalName.Pressed);
            await Until(() => !me.Protected, 4f);
            match.ApplyDamage(match.Soldiers[^1], me, 999f, true);
            Check(!me.Alive, "ölünce seçim sonraki yaşama kalır");
            await Until(() => me.Alive, 10f);
            Check(me.Main is { Kind: WeaponKind.Sniper, Magazine: 5 } && me.Sidearm.Kind == sidearm && me.Blade.Look == (byte)KnifeLook.Pala, "seçilen ana silah, tabanca ve bıçakla doğulur");
            await Frames(3);
        }

        // Altı ana silah, bir tabanca ve dört bıçak: ana silahlar bir arada, yanlarında tabanca (deseni seçilir) ve bıçak.
        GetTree().Root.Size = sizes[0]; // Penceresiz denemede kök küçücüktür, yazı ölçülmez.
        await Until(() => hud.Parts().All(p => p.Name != nameof(KeyHint)), 6f); // Az önceki "sonraki doğuşta" yazısı sönsün; oyunda seçme ekranı açılınca gizlenir.
        await Frames(4);
        var few = new GunPicker
        {
            Items = [.. Every.Where(w => w.Kind < WeaponKind.Kaplan).Select(w => new GunPicker.Item(w.Kind, 0)), .. new[] { KnifeLook.Klasik, KnifeLook.Kelebek, KnifeLook.Pala, KnifeLook.Caki }.Select(k => new GunPicker.Item(WeaponKind.Knife, (byte)k))],
        };
        hud.AddChild(few);
        few.Toggle(true);
        few.Advise(worst);
        few.Display(true, false);
        foreach ((GunClass type, int cards) in new[] { (GunClass.Rifle, 6), (GunClass.Pistol, 1), (GunClass.Knife, 4) })
        {
            few.TabOf(type)!.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(3);
            Fits(hud, few, $"altı silah, dört bıçak, {type}", GetTree().Root.Size);
            Check(few.Tabs.Count == 3 && few.Cards.Count(c => c.IsVisibleInTree()) == cards, $"{type}: {cards} kart, üç tür");
            await Shoot(folder, $"secme-az-{type}");
        }
        few.QueueFree();
        GetTree().Root.Size = before;
        await Frames(4);

        // Gizliler açılınca on üç tabanca olur: kartlar kaydırılır, odaktaki görünür.
        var full = new GunPicker { Items = [.. Every.Select(w => new GunPicker.Item(w.Kind, 0)), .. Enum.GetValues<KnifeLook>().Select(k => new GunPicker.Item(WeaponKind.Knife, (byte)k))] };
        hud.AddChild(full);
        full.Toggle(true);
        full.Display(true, false);
        full.TabOf(GunClass.Pistol)!.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(3);
        full.CardOf(WeaponKind.Ikizler).GrabFocus();
        await Frames(4);
        Check(hud.GetViewportRect().Encloses(full.GetGlobalRect()) && full.GetGlobalRect().Encloses(full.CardOf(WeaponKind.Ikizler).GetGlobalRect()), $"bütün silahlar açılınca da taşmaz, on üçüncü tabanca kaydırılıp görünür {full.GetGlobalRect()}");
        full.QueueFree();
        await Frames(2);

        // Silah listesinde ve öldürme satırında yeni silahların adı ve silueti.
        WeaponList list = Part<WeaponList>(hud);
        foreach (WeaponSpec gun in Long)
        {
            me.Main.Equip(gun.Kind);
            await Frames(2);
            (string name, _) = list.Seen()[0];
            float wide = Ui.Semi.GetStringSize(gun.Name, HorizontalAlignment.Left, -1f, 18).X;
            if (name != gun.Name || WeaponShapes.Of(gun.Kind).Length < 10) Check(false, $"{gun.Name}: silah listesinde \"{name}\", genişliği {wide:0}");
        }
        GameSettings.Gear = start;
        _main.ShowMenu();
        await Seconds(0.3f);
    }

    /// <summary>Seçme ekranının sayfaları.</summary>
    private static GunClass[] Pages(GunPicker picker) => [.. Enum.GetValues<GunClass>().Where(t => picker.TabOf(t) is not null).DistinctBy(picker.TabOf)];

    private void Fits(Hud hud, GunPicker picker, string name, Vector2I size)
    {
        Rect2 screen = hud.GetViewportRect(), box = picker.GetGlobalRect();
        Button[] cards = [.. picker.FindChildren("*", "Button", true, false).Cast<Button>().Where(b => b.IsVisibleInTree())];
        float spare = cards.SelectMany(b => b.GetChildren().OfType<Label>().Select(l => l.Size.X - TextWidth(l))
            .Append(b.Size.X - b.GetThemeStylebox("normal").ContentMarginLeft - b.GetThemeFont("font").GetStringSize(b.Text, fontSize: b.GetThemeFontSize("font_size")).X)).Min();
        string[] over = [.. hud.Parts().Where(p => p.Name is not (nameof(GunPicker) or "bölge işareti") && p.Area.Intersects(box)).Select(p => $"{p.Name} {p.Area}")];
        bool inside = screen.Encloses(box) && cards.All(b => box.Encloses(b.GetGlobalRect())), apart = !cards.Any(a => cards.Any(b => a != b && a.GetGlobalRect().Grow(-0.5f).Intersects(b.GetGlobalRect())));
        float small = picker.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree()).Min(l => l.GetThemeFontSize("font_size")) * size.Y / screen.Size.Y;
        Check(inside && apart && over.Length == 0 && spare >= 3f && box.Position.Y > screen.Size.Y * 0.4f && small >= (size.X * 9 >= size.Y * 16 ? 14f : 11f),
            $"{name}: {cards.Length} kart, ekran {box.Position.X:0}-{box.End.X:0}, {box.Position.Y:0}-{box.End.Y:0} / {screen.Size}, en dar yerde {spare:0} birim boşluk, en küçük yazı {small:0.0} piksel {string.Join("; ", over)}");
        Inside(picker, name);
    }
}
