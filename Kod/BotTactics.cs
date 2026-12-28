using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Bir botun sıradaki işi: uğrayacağı yerler (sonuncusu hedefidir), kullandığı yol, varsa bölgesi ve varınca gözleyeceği yer.</summary>
public readonly record struct BotPlan(Vector3[] Stops, int Lane = -1, Zone? Objective = null, Vector3? Watch = null);

/// <summary>
/// Takımın haritaya dağılımı ve ortak bilgisi. Her bot buradan iş alır: takım yollara eşit bölünür, bir bölgeye en çok
/// üç kişi gider, gezenler en uzun süredir bakılmamış parçaları arar ve kimse rakip üssüne girip doğanları beklemez.
/// Rakibin gerçek yeri bilinmez; yalnız ipucu vardır: duyulan ses, son görülen yer, arkadaşın öldüğü yer.
/// </summary>
public sealed class BotTactics
{
    /// <summary>İpucu: yeri (gerçek yer değil, sanılan yer), bitiş zamanı ve kimin bildiği (takım; Deathmatch'te asker).</summary>
    private readonly record struct Clue(Vector3 Place, float Until, int Owner);

    private const float ClueLife = 12f;
    private const int MostClues = 24;
    /// <summary>Birbirine bu kadar yakın hedefler aynı yer sayılır (metre) ve oraya en çok bu kadar bot gider.</summary>
    private const float SamePlace = 9f;
    private const int MostTogether = 2, MostAttackers = 3;
    /// <summary>Birlikte yürüyenlerin yakın sayıldığı uzaklık (metre).</summary>
    private const float Convoy = 6f;
    /// <summary>Cephenin bu kadar ilerisi (0 kendi üssü, 1 rakip üssü) rakibin doğuş yeridir; hedef seçilmez.</summary>
    private const float Deepest = 0.7f;
    /// <summary>Bütün botlar için bir fizik karesinde aranabilecek yol sayısı.</summary>
    private const int PathsPerTick = 2;

    private readonly Match _match;
    private readonly List<BotController> _bots = [];
    private readonly List<Clue> _clues = [];
    private readonly BotCharacter[] _characters;
    private readonly Dictionary<int, float[]> _looked = []; // Parçalara en son ne zaman bakıldı (takım; Deathmatch'te asker başına)
    private readonly RandomNumberGenerator _rng = new();
    private readonly Dictionary<Zone, float[]> _fields = [];
    private ulong _tick;
    private int _asked;

    public BotRoutes Routes { get; }

    /// <summary>Test ölçümü: şimdiye dek aranan yollar ve atılan görüş ışınları.</summary>
    public int Paths { get; private set; }
    public int Rays { get; set; }

    public BotTactics(Match match)
    {
        _match = match;
        Routes = BotRoutes.Of(match.Map);
        _characters = BotCharacter.Roster(match.Settings, match.Slots, match.Settings.BotSeed != 0 ? match.Settings.BotSeed : GD.Randi() + 1UL);
        match.Damaged += info =>
        {
            if (info.Fatal && !Solo && info.Attacker != info.Victim) Report(info.Victim, info.Victim.GlobalPosition, 5f); // Arkadaş burada düştü: rakip yakındadır.
        };
    }

    /// <summary>Askerin huyu; maç boyunca aynıdır.</summary>
    public BotCharacter CharacterOf(Soldier soldier) => _characters[soldier.Id % _characters.Length];

    private static float Now => Engine.GetPhysicsFrames() / 60f;
    private int Owner(Soldier soldier) => Solo ? soldier.Id : (int)soldier.Team;

    private bool Solo => _match.Settings.Solo;

    public void Join(BotController bot) => _bots.Add(bot);
    public void Leave(BotController bot) => _bots.Remove(bot);

    /// <summary>Bu karede bir yol daha aranabilir mi? Herkes aynı anda ararsa kare uzar; sıra bir sonraki kareye kalır.</summary>
    public bool MayPath()
    {
        ulong now = Engine.GetPhysicsFrames();
        if (now != _tick) (_tick, _asked) = (now, 0);
        if (_asked >= PathsPerTick) return false;
        _asked++;
        Paths++;
        return true;
    }

    /// <summary>Rakibin doğuş yeri: orada hedef seçilmez, oraya kovalanmaz.</summary>
    public bool OffLimits(Team team, Vector3 p) => !Solo && (_match.Map.AtBase(1 - team, p) || _match.Map.Advance(team, p) > Deepest + 0.05f);

    public bool AtHome(Soldier soldier) => !Solo && _match.Map.AtBase(soldier.Team, soldier.GlobalPosition);

    /// <summary>Sesin ya da kaybolan rakibin peşine gidilsin mi? Aynı yere iki kişi yeter.</summary>
    public bool MayChase(BotController bot, Vector3 p) =>
        !OffLimits(bot.Soldier.Team, p) && _bots.Count(b => Mate(bot, b) && b.Destination.DistanceTo(p) < SamePlace) < MostTogether;

    /// <summary>
    /// Çatışırken gidilecek yer: rakibin son görüldüğü yer; orada yeterince arkadaş varsa ya da orası rakibin doğuş yeriyse kendi işi.
    /// Yoksa onu gören bütün takım aynı köşeye doluşur.
    /// </summary>
    public Vector3 Chase(BotController bot, Vector3 seen, Vector3 own)
    {
        if (OffLimits(bot.Soldier.Team, seen)) return own;
        int there = 0;
        foreach (BotController other in _bots)
            if (Mate(bot, other) && other.Soldier.GlobalPosition.DistanceTo(seen) < SamePlace && ++there >= MostTogether) return own;
        return seen;
    }

    /// <summary>Bu yere en yakın arkadaşın (kendisinin ya da gideceği yerin) uzaklığı.</summary>
    public float Elbow(BotController bot, Vector3 spot)
    {
        float least = float.MaxValue;
        foreach (BotController other in _bots)
            if (Mate(bot, other)) least = Mathf.Min(least, Mathf.Min(other.Destination.DistanceTo(spot), other.Soldier.GlobalPosition.DistanceTo(spot)));
        return least;
    }

    /// <summary>
    /// En gerideki bu botun dibindeki arkadaş sayısı; bir ya da daha çoksa ayrılmalı, en geride değilse sıfırdır.
    /// Tek arkadaş ancak onunla aynı yöne yürüyorsa sayılır. Hedefleri ayrı olanlar da dar haritada aynı yoldan geçerken böyle küme olur.
    /// </summary>
    public int Trailing(BotController bot)
    {
        Soldier soldier = bot.Soldier;
        if (Solo || AtHome(soldier) || OffLimits(soldier.Team, soldier.GlobalPosition)) return 0; // Üslerde beklenmez.
        float mine = _match.Map.Advance(soldier.Team, soldier.GlobalPosition);
        int near = 0;
        bool along = false;
        foreach (BotController other in _bots)
        {
            if (!Mate(bot, other) || other.Soldier.GlobalPosition.DistanceTo(soldier.GlobalPosition) > Convoy) continue;
            float theirs = _match.Map.Advance(soldier.Team, other.Soldier.GlobalPosition);
            if (theirs < mine || (theirs == mine && other.Soldier.Id < soldier.Id)) return 0;
            near++;
            along |= other.Soldier.Velocity.Dot(soldier.Velocity) > 4f;
        }
        return near > 1 || along ? near : 0;
    }

    private bool Mate(BotController bot, BotController other) => other != bot && other.Soldier.Alive && !Solo && other.Soldier.Team == bot.Soldier.Team;

    // ---------------------------------------------------------------- Ortak bilgi

    /// <summary>Askerin öğrendiği ipucu takıma duyurulur. error: yerin ne kadar yanlış sanılabileceği (metre).</summary>
    public void Report(Soldier by, Vector3 place, float error)
    {
        int owner = Owner(by);
        Vector3 guess = Routes.Beside(place, error, _rng);
        _clues.RemoveAll(c => c.Until < Now || (c.Owner == owner && c.Place.DistanceTo(guess) < 6f)); // Aynı yerin yenisi eskisinin yerine geçer.
        if (_clues.Count >= MostClues) _clues.RemoveAt(0);
        _clues.Add(new Clue(guess, Now + ClueLife, owner));
    }

    /// <summary>Yakında taze bir ipucu var mı?</summary>
    public bool ClueNear(Soldier soldier, float radius)
    {
        foreach (Clue c in _clues)
            if (c.Owner == Owner(soldier) && c.Until > Now && c.Place.DistanceTo(soldier.GlobalPosition) < radius) return true;
        return false;
    }

    /// <summary>Askerin bildiği ipuçlarından reach metre içindeki en tazesi; age saniyeden eskiyse yok.</summary>
    public Vector3? Freshest(Soldier soldier, float reach, float age)
    {
        Vector3? best = null;
        float until = Now + ClueLife - age;
        foreach (Clue c in _clues)
            if (c.Owner == Owner(soldier) && c.Until > until && c.Place.DistanceTo(soldier.GlobalPosition) < reach) (best, until) = (c.Place, c.Until);
        return best;
    }

    /// <summary>Bot bulunduğu parçaya ve önündeki yakın parçalara bakmış sayılır.</summary>
    public void Look(Soldier soldier, float yaw)
    {
        float[] looked = Memory(soldier);
        Vector3 here = soldier.GlobalPosition, front = new Basis(Vector3.Up, yaw) * Vector3.Forward;
        for (int i = 0; i < looked.Length; i++)
        {
            Vector3 way = Routes.Sectors[i].Spot - here;
            float far = way.Length();
            if (far < 6f || (far < 14f && way.Dot(front) > far * 0.7f)) looked[i] = Now;
        }
    }

    private float[] Memory(Soldier soldier)
    {
        if (_looked.TryGetValue(Owner(soldier), out float[]? looked)) return looked;
        looked = new float[Routes.Sectors.Count];
        for (int i = 0; i < looked.Length; i++) looked[i] = Now - _rng.Randf() * 30f; // Maç başında herkes aynı köşeye koşmasın.
        return _looked[Owner(soldier)] = looked;
    }

    // ---------------------------------------------------------------- İş dağıtımı

    /// <summary>fresh: yeni doğdu ya da takımı değişti; üssünden bir yolla çıkar.</summary>
    public BotPlan Next(BotController bot, bool fresh)
    {
        Soldier soldier = bot.Soldier;
        if (Solo || Routes.Lanes.Count == 0) return Search(bot);
        bool home = fresh || _match.Map.Advance(soldier.Team, soldier.GlobalPosition) < 0.25f;
        if (_match.Zones.Count > 0 && ToZone(bot, home) is { } plan) return plan;
        return home ? AlongLane(bot) : Search(bot);
    }

    /// <summary>
    /// Kapmaca: alınmamış ve yakın bölge önceliklidir; bizim olan bölgeye bir kişi bakar, saldırıya uğrayana yardım gider.
    /// Bütün bölgelerin adamı tamamsa boş döner: bot ilerideki yolları tutar.
    /// </summary>
    private BotPlan? ToZone(BotController bot, bool home)
    {
        Soldier soldier = bot.Soldier;
        BotStyle style = bot.Character.Style;
        int team = _match.Soldiers.Count(s => s.Active && s.Team == soldier.Team);
        // Avcı ile sinsi arada bölgeleri bırakıp rakibi arar; bölgelere bakan yeterince arkadaş varsa.
        if (style is BotStyle.Hunter or BotStyle.Sneaky && _rng.Randf() < 0.4f && _bots.Count(b => Mate(bot, b) && b.Objective is not null) * 2 >= team) return null;
        Zone? best = null;
        float lowest = float.MaxValue;
        foreach (Zone zone in _match.Zones)
        {
            bool safe = zone.Safe(soldier.Team);
            float mine = Walk(zone, soldier.GlobalPosition);
            // Alınacak bölgede yalnız ondan geç kalmayacak arkadaşlar sayılır: yanındaki bot, daha yeni doğup yola çıkanı beklemez.
            int friends = _bots.Count(b => Mate(bot, b) && b.Objective == zone && (safe || Walk(zone, b.Soldier.GlobalPosition) < mine + 8f));
            // Üçüncü kişi ancak başka yönden geliyorsa katılır; yanındaki arkadaşı da oraya gidiyorsa küme olurlar.
            if (!safe) friends += _bots.Count(b => Mate(bot, b) && b.Objective == zone && b.Soldier.GlobalPosition.DistanceTo(soldier.GlobalPosition) < 12f);
            // İki bölgeli haritada alınan bölgenin başında yalnız bölgeci kalır; ötekiler rakibe ve öbür bölgeye gider.
            if (friends >= (safe ? Math.Max(_match.Zones.Count > 2 ? team / 5 : 0, style == BotStyle.Holder ? 1 : 0) : Math.Min(MostAttackers, 1 + team / 3))) continue;
            float cost = mine * 0.6f + friends * 13f + _rng.Randf() * 14f;
            if (safe) cost += style == BotStyle.Holder ? 6f : 30f; // Bölgeci alınan bölgeyi de korur.
            else if (zone.Owner == soldier.Team) cost -= 12f;
            if (cost < lowest) (lowest, best) = (cost, zone);
        }
        if (best is null) return null;
        Vector3 spot = bot.SpotIn(best);
        return home ? Approach(bot, best, spot) : new BotPlan([spot], -1, best);
    }

    /// <summary>Gittiği bölge o varmadan alındı ve bu bota gerek kalmadı: iki bölgede hiç, üç bölgede oraya bakan başka biri varsa.</summary>
    public bool Spare(BotController bot)
    {
        if (bot.Objective is not { } zone || bot.Character.Is(BotStyle.Holder) || !zone.Safe(bot.Soldier.Team) || zone.Contains(bot.Soldier.GlobalPosition)) return false;
        if (_match.Zones.Count <= 2) return true;
        foreach (BotController other in _bots) if (Mate(bot, other) && other.Objective == zone) return true;
        return false;
    }

    private float Walk(Zone zone, Vector3 from)
    {
        if (!_fields.TryGetValue(zone, out float[]? field)) _fields[zone] = field = Routes.Field(zone.Center);
        float far = Routes.Distance(field, from);
        return float.IsFinite(far) ? far : zone.Center.DistanceTo(from) * 2f;
    }

    /// <summary>Üsten bölgeye giden yollardan çok uzatmayanların en boşu.</summary>
    private BotPlan Approach(BotController bot, Zone zone, Vector3 spot)
    {
        Vector3 from = bot.Soldier.GlobalPosition;
        float direct = Walk(zone, from), lowest = float.MaxValue;
        BotPlan plan = new([spot], -1, zone);
        for (int lane = 0; lane < Routes.Lanes.Count; lane++)
        {
            Vector3[] way = Oriented(lane, bot.Soldier.Team);
            float walked = from.DistanceTo(way[0]), least = float.MaxValue;
            int turn = 0;
            for (int i = 0; i < way.Length; i += 4) // Yolun bölgeye sapılacak yeri
            {
                if (i > 0) walked += way[i - 4].DistanceTo(way[i]);
                float all = walked + Walk(zone, way[i]);
                if (all < least - 1f) (least, turn) = (all, i);
            }
            if (least > direct * 1.4f + 12f) continue;
            float cost = Load(bot, lane) * 12f + least * 0.4f + Exit(way).DistanceTo(from) * 0.2f + Taste(bot, lane) + _rng.Randf() * 9f;
            if (cost >= lowest) continue;
            lowest = cost;
            plan = new BotPlan([.. Stops(bot, way[..(turn + 1)], 0.35f, 0.8f), spot], lane, zone);
        }
        return plan;
    }

    /// <summary>Takım savaşında üsten çıkış: en az arkadaşın kullandığı yol, haritanın ortasının biraz ötesine kadar.</summary>
    private BotPlan AlongLane(BotController bot)
    {
        Vector3 from = bot.Soldier.GlobalPosition;
        int best = 0;
        float lowest = float.MaxValue;
        for (int lane = 0; lane < Routes.Lanes.Count; lane++)
        {
            float cost = Load(bot, lane) * 10f + (lane == bot.LastLane ? 5f : 0f) + Exit(Oriented(lane, bot.Soldier.Team)).DistanceTo(from) * 0.35f + Taste(bot, lane) + _rng.Randf() * 7f;
            if (cost < lowest) (lowest, best) = (cost, lane);
        }
        Vector3[] stops = Stops(bot, Oriented(best, bot.Soldier.Team), 0.2f, 0.4f, 0.55f, 0.66f);
        return stops.Length > 0 ? new BotPlan(stops, best) : Search(bot);
    }

    /// <summary>Huya göre yol: sinsi kenardan dolanır, acemi herkesin bildiği kısa yola gider.</summary>
    private float Taste(BotController bot, int lane) =>
        -14f * bot.Character.Stealth * Routes.LaneEdges[lane] + (bot.Character.Is(BotStyle.Rookie) ? 6f * Routes.LaneEdges[lane] : 0f);

    private static Vector3 Exit(Vector3[] way) => way[Math.Min(way.Length - 1, way.Length / 6)];

    private Vector3[] Oriented(int lane, Team team) => team == Team.Blue ? Routes.Lanes[lane] : [.. Routes.Lanes[lane].Reverse()];

    /// <summary>Yolun verilen yerlerinde duraklar; her bot biraz başka yerden geçer. Üslerin içine düşenler atlanır.</summary>
    private Vector3[] Stops(BotController bot, Vector3[] way, params ReadOnlySpan<float> shares)
    {
        var stops = new List<Vector3>();
        foreach (float share in shares)
        {
            Vector3 p = way[Math.Min(way.Length - 1, (int)(way.Length * share))];
            if (_match.Map.Advance(bot.Soldier.Team, p) < Deepest && !_match.Map.AtBase(bot.Soldier.Team, p)) stops.Add(Routes.Beside(p, 2.6f, _rng));
        }
        return [.. stops];
    }

    /// <summary>Kümeden ayrılan botun yeni işi: arkadaşların olmadığı, uzun süredir bakılmamış bir yer.</summary>
    public BotPlan Elsewhere(BotController bot) => Search(bot);

    /// <summary>Bu yolda yürüyen arkadaş sayısı.</summary>
    private int Load(BotController bot, int lane) => _bots.Count(b => Mate(bot, b) && b.Lane == lane);

    /// <summary>
    /// Arama: en uzun süredir bakılmamış, kalabalık olmayan parça. İpucu olan yer öne çıkar ama oraya iki kişi yeter.
    /// Huylar burada ayrılır: sinsi uçları, keskin uzun bakışlı yerleri sever, avcı bakılmamışa ve ipucuna koşar, acemi yakına gider.
    /// </summary>
    private BotPlan Search(BotController bot)
    {
        Soldier soldier = bot.Soldier;
        BotCharacter who = bot.Character;
        Vector3 from = soldier.GlobalPosition;
        float[] looked = Memory(soldier);
        float curious = who.Style switch { BotStyle.Hunter => 1.2f, BotStyle.Rookie => 0.35f, _ => 0.8f };
        float range = who.Style switch { BotStyle.Hunter => 34f, BotStyle.Rookie => 16f, _ => 24f };
        int best = -1;
        float lowest = float.MaxValue;
        for (int i = 0; i < Routes.Sectors.Count; i++)
        {
            BotRoutes.Sector place = Routes.Sectors[i];
            float far = place.Spot.DistanceTo(from), advance = _match.Map.Advance(soldier.Team, place.Spot), stale = Mathf.Min(Now - looked[i], 60f);
            if (far < 7f) continue;
            bool home = _match.Map.AtBase(Team.Blue, place.Spot) || _match.Map.AtBase(Team.Red, place.Spot);
            if (!Solo && (home || advance > Deepest)) continue;
            float cost = Mathf.Abs(far - range) * 0.7f + _rng.Randf() * 14f - stale * curious;
            cost += Solo ? (home ? 10f : 0f) : Mathf.Max(0f, 0.42f - advance) * 150f; // Takımda cephe ileridedir.
            // Sinsi yandan yana geçerken ortadan yürümesin diye yolun yarısına da bakılır.
            cost -= who.Stealth * (Routes.Flank(place.Spot) + Routes.Flank((place.Spot + from) * 0.5f)) * 36f;
            if (who.Is(BotStyle.Sharp)) cost -= Mathf.Min(place.View, 45f) * 0.7f;
            foreach (Clue c in _clues)
                if (c.Owner == Owner(soldier) && c.Until > Now && c.Place.DistanceTo(place.Spot) < 10f) cost -= 22f * who.Awareness * who.Courage;
            foreach (BotController other in _bots)
                if (other != bot && other.Soldier.Alive && !_match.Hostile(soldier, other.Soldier) && other.Destination.DistanceTo(place.Spot) < SamePlace) cost += 28f;
            foreach (Soldier other in _match.Soldiers)
            {
                if (other == soldier || !other.Alive || _match.Hostile(soldier, other)) continue;
                if (other.GlobalPosition.DistanceTo(place.Spot) < SamePlace) cost += 14f;
                Vector3 beside = other.GlobalPosition - from;
                if (beside.Length() < SamePlace) cost += 14f * Mathf.Max(0f, beside.Normalized().Dot((place.Spot - from) / far)); // Yanındakiyle aynı yöne gitmez.
            }
            if (cost < lowest) (lowest, best) = (cost, i);
        }
        if (best < 0) return new BotPlan([Routes.Beside(from, 6f, _rng)]);
        looked[best] = Now; // Giden var; öbürleri başka yer seçsin.
        BotRoutes.Sector chosen = Routes.Sectors[best];
        return new BotPlan([who.Is(BotStyle.Sharp) ? chosen.Spot : Routes.Beside(chosen.Spot, 2f, _rng)], Watch: who.Is(BotStyle.Sharp) && chosen.View > 14f ? chosen.Spot + chosen.Look * 12f : null);
    }
}
