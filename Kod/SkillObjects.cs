using System;
using System.Collections.Generic;
using Godot;

namespace Estergon;

/// <summary>Yerde duran bir yetenek nesnesinin değişmeyen yanı. Yeni nesne buraya bir satırdır.</summary>
/// <param name="Life">Yerde kalma süresi (sn).</param>
/// <param name="Reach">Etkisinin yarıçapı (m).</param>
/// <param name="Health">Canı; 0 ise mermi ve bomba işlemez.</param>
/// <param name="Wide">Vurulabilen silindirin yarıçapı ve boyu (m).</param>
/// <param name="BlastBreaks">Bu kadar yakında patlayan parça bombası kırar (m).</param>
/// <param name="Most">Haritada aynı anda en çok bu kadarı durur; yenisi en eskisini kaldırır. Görüntü havuzu da bu boydadır.</param>
public sealed record SkillShape(float Life, float Reach, float Health = 0f, float Wide = 0f, float Tall = 0f, float BlastBreaks = 0f, int Most = 4)
{
    public static SkillShape? Of(SkillKind kind) => kind switch
    {
        SkillKind.Semaver => Tea,
        SkillKind.Kopuk => Foam,
        SkillKind.Cingirak => Bell,
        SkillKind.Yanki => Echo,
        _ => null,
    };

    private static readonly SkillShape
        Tea = new(SkillTable.Of(SkillKind.Semaver)!.Time, SkillTable.Semaver.Reach, SkillTable.Semaver.Health, 0.32f, 1.05f, SkillTable.Semaver.BlastBreaks),
        Foam = new(SkillTable.Of(SkillKind.Kopuk)!.Time, SkillTable.Kopuk.Radius),
        // İkisi de tek mermide kırılır.
        Bell = new(SkillTable.Of(SkillKind.Cingirak)!.Time, SkillTable.Cingirak.Reach, 1f, 0.22f, 0.5f, SmallBreaks, 8),
        Echo = new(SkillTable.Of(SkillKind.Yanki)!.Time, 1f, 1f, 0.22f, 0.45f, SmallBreaks, 8);

    private const float SmallBreaks = 4f;
}

/// <summary>
/// Yerde duran bir yetenek nesnesi. Numarasını oda sahibi verir, her ekranda aynıdır. Çarpışma gövdesi yoktur: kimseyi durdurmaz, sıkıştırmaz,
/// kaldırmaz; botların yol ağını da değiştirmez. Atıldığı andaki takımı saklar.
/// </summary>
public sealed class SkillObject
{
    public const int Rays = 24;

    public required int Id { get; init; }
    public required SkillKind Kind { get; init; }
    public required SkillShape Shape { get; init; }
    public required Soldier Owner { get; init; }
    public required Team Side { get; init; }
    /// <summary>Değdiği zemin noktası.</summary>
    public required Vector3 Place { get; init; }
    public required float Yaw { get; init; }
    public float Age { get; set; }
    public float Health { get; set; }
    /// <summary>İşini bitirdiği için kalktı: çıngırak çaldı.</summary>
    public bool Spent { get; set; }
    /// <summary>Etkinin duvara kadar uzandığı yol: çevrede eşit aralı 24 yönde (m). Oda sahibi ile konuk aynı haritadan aynı sayıları bulur.</summary>
    public float[] Edge { get; init; } = [];

    /// <summary>Yerdeki alanın içinde mi? above: zeminden bu kadar yukarısı da sayılır. Duvarın arkasına geçmez.</summary>
    public bool Covers(Vector3 feet, float above, float margin = 0f)
    {
        Vector3 way = feet - Place;
        if (way.Y > above || way.Y < -1f) return false;
        float far = new Vector2(way.X, way.Z).Length();
        if (far > Shape.Reach + margin) return false;
        float turn = Mathf.PosMod(Mathf.Atan2(way.Z, way.X) / Mathf.Tau, 1f) * Rays;
        int at = (int)turn % Rays;
        return far <= Mathf.Max(Edge[at], Edge[(at + 1) % Rays]) + margin;
    }
}

/// <summary>
/// Yerdeki yetenek nesneleri. Koyan karakter dosyası yer bulur (FindPlace ya da FeetPlace) ve Put ile koyar; gerisi buradadır: konuklara
/// haber, mermi ve bomba isabeti, süre, sonradan giren konuk, maç sonu. Nesnenin sürekli etkisi StepObject'te bir satırdır.
/// </summary>
public partial class Match
{
    private readonly List<SkillObject> _objects = []; // Eskiden yeniye
    private int _skillId;

    public IReadOnlyList<SkillObject> Objects => _objects;
    /// <summary>Nesne kondu, vuruldu (yeri) ve kalktı (kırıldı mı?); her bilgisayarda bir kez gelir.</summary>
    public event Action<SkillObject>? ObjectPlaced;
    public event Action<SkillObject, Vector3>? ObjectStruck;
    public event Action<SkillObject, bool>? ObjectOver;

    /// <summary>Takım arkadaşı ya da kendisi; Deathmatch'te yalnız kendisi.</summary>
    public bool Friendly(Soldier a, Soldier b) => !Hostile(a, b);

    /// <summary>Nesne bu askerin tarafında mı? Koyanın sonradan geçtiği takıma değil, koyduğu andaki takıma bakılır.</summary>
    public bool Ours(SkillObject thing, Soldier soldier) => Settings.Solo ? thing.Owner == soldier : thing.Side == soldier.Team;

    /// <summary>Çevresindeki canlı arkadaşları (kendisi hariç).</summary>
    public IEnumerable<Soldier> Mates(Soldier me, float reach)
    {
        foreach (Soldier s in _soldiers)
            if (s != me && s.Alive && Friendly(me, s) && s.GlobalPosition.DistanceTo(me.GlobalPosition) <= reach) yield return s;
    }

    // ---------------------------------------------------------------- Yer bulma

    /// <summary>
    /// Askerin baktığı yönde, en çok reach metre ötede bir yer: ışın duvarda durur, oradan zemine iner. Zemin çok aşağıdaysa, dikse ya da
    /// harita dışındaysa false. Askerin yeri bu bilgisayarın bildiği yerdir; konuktan yer alınmaz.
    /// </summary>
    public bool FindPlace(Soldier me, Vector2 aim, float reach, out Vector3 place)
    {
        Vector3 eye = me.EyePosition, way = -Basis.FromEuler(new Vector3(aim.Y, aim.X, 0f)).Z;
        bool hit = Grenades.Trace(eye, eye + way * reach, out Vector3 point, out Vector3 normal);
        if (hit && normal.Y > FloorNormal) return InMap(place = point);
        return Ground(hit ? point + normal * 0.25f - way * 0.05f : point, out place);
    }

    /// <summary>Askerin ayak dibi: ahead kadar önü boşsa ve zemini aynı yükseklikteyse orası, değilse tam altı.</summary>
    public bool FeetPlace(Soldier me, float ahead, out Vector3 place)
    {
        Vector3 waist = me.GlobalPosition + Vector3.Up * 0.8f, way = new Basis(Vector3.Up, me.Cmd.Yaw) * Vector3.Forward;
        if (Ground(me.GlobalPosition + Vector3.Up * 0.3f, out Vector3 under) is var found && !Grenades.Trace(waist, waist + way * (ahead + 0.35f), out _, out _)
            && Ground(waist + way * ahead, out place) && (!found || Mathf.Abs(place.Y - under.Y) < 0.5f)) return true;
        place = under;
        return found;
    }

    private const float FloorNormal = 0.7f;

    private bool Ground(Vector3 from, out Vector3 place) =>
        Grenades.Trace(from, from + Vector3.Down * SkillTable.GroundDepth, out place, out Vector3 normal) && normal.Y > FloorNormal && InMap(place);

    private bool InMap(Vector3 place) => Mathf.Abs(place.X) < Map.HalfX && Mathf.Abs(place.Z) < Map.HalfZ;

    /// <summary>Rakip takımın doğuş noktalarına çok mu yakın? Deathmatch'te takım üssü yoktur.</summary>
    public bool NearEnemySpawn(Soldier me, Vector3 place)
    {
        if (Settings.Solo) return false;
        foreach (Vector3 spawn in Map.SpawnsOf(1 - me.Team)) if (spawn.DistanceTo(place) < SkillTable.SpawnGap) return true;
        return false;
    }

    // ---------------------------------------------------------------- Oda sahibinin kararları

    /// <summary>Nesneyi koyar ve herkese bildirir; süresi, canı ve en çok kaç tane duracağı SkillShape'tedir.</summary>
    public void Put(Soldier owner, SkillKind kind, Vector3 place, float yaw)
    {
        if (!Authority || Over || SkillShape.Of(kind) is not { } shape) return;
        if (kind == SkillKind.Cingirak && _objects.Find(o => o.Kind == kind && o.Owner == owner) is { } old) EndObject(old, broken: false); // Kişi başına bir tane
        int same = 0;
        foreach (SkillObject thing in _objects) if (thing.Kind == kind) same++;
        if (same >= shape.Most) EndObject(_objects.Find(o => o.Kind == kind)!, broken: false);
        SkillObject put = Add(++_skillId, owner, kind, shape, place, yaw, owner.Team, 0f);
        _net?.SendObject(put);
    }

    private SkillObject Add(int id, Soldier owner, SkillKind kind, SkillShape shape, Vector3 place, float yaw, Team side, float age)
    {
        var edge = new float[SkillObject.Rays];
        Vector3 from = place + Vector3.Up * 0.5f;
        for (int i = 0; i < edge.Length; i++)
        {
            float turn = i * Mathf.Tau / edge.Length;
            bool wall = Grenades.Trace(from, from + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * shape.Reach, out Vector3 end, out _);
            edge[i] = wall ? from.DistanceTo(end) : shape.Reach;
        }
        var thing = new SkillObject { Id = id, Kind = kind, Shape = shape, Owner = owner, Side = side, Place = place, Yaw = yaw, Age = age, Health = shape.Health, Edge = edge };
        _objects.Add(thing);
        ObjectPlaced?.Invoke(thing);
        return thing;
    }

    /// <summary>Oda sahibinde: nesne kırıldı, işini bitirdi ya da kaldırıldı. Kullanımı daha sürüyorsa o da biter, beklemesi başlar.</summary>
    private void EndObject(SkillObject thing, bool broken)
    {
        if (!_objects.Remove(thing)) return;
        _net?.SendSkillOver(thing.Id, broken, thing.Spent);
        ObjectOver?.Invoke(thing, broken);
        SkillState skill = thing.Owner.Skill;
        for (var slot = SkillSlot.One; (broken || thing.Spent) && slot <= SkillSlot.Power; slot++)
            if (skill.Kit[slot]?.Kind == thing.Kind && skill.Active(slot) && !_objects.Exists(o => o.Owner == thing.Owner && o.Kind == thing.Kind)) skill.Finish(slot, cut: true);
    }

    private void StepObjects(float dt)
    {
        for (int i = _objects.Count - 1; i >= 0; i--)
        {
            SkillObject thing = _objects[i];
            thing.Age += dt;
            if (thing.Age >= thing.Shape.Life + (Authority ? 0f : 2f)) // Konuk haberi bekler; hiç gelmezse kendisi kaldırır.
            {
                if (Authority) EndObject(thing, broken: false);
                else ShowSkillOver(thing.Id, false, false);
            }
            else if (thing.Age < thing.Shape.Life) StepObject(thing, dt);
        }
    }

    /// <summary>Nesnenin sürekli etkisi. Can ve kalkan yalnız Authority'de; konuk kendi askerinin yavaşlamasını beklemeden uygular.</summary>
    private void StepObject(SkillObject thing, float dt)
    {
        if (thing.Kind == SkillKind.Cingirak) 
        {
            Guard(thing);
            return;
        }
        foreach (Soldier s in _soldiers)
        {
            if (!s.Alive || !Authority && !s.IsLocal) continue;
            switch (thing.Kind)
            {
                case SkillKind.Semaver:
                    if (Authority && Ours(thing, s) && s.SinceDamage >= SkillTable.Semaver.Hurt && s.GlobalPosition.DistanceTo(thing.Place) <= thing.Shape.Reach) s.Skill.Mend(SkillTable.Semaver.PerSecond, dt);
                    break;
                case SkillKind.Kopuk:
                    if (!Ours(thing, s) && !s.Protected && thing.Covers(s.GlobalPosition, SkillTable.Kopuk.Height)) s.Skill.Slow = Mathf.Max(s.Skill.Slow, 0.2f);
                    break;
            }
        }
    }

    /// <summary>Rakibin köpüğünün içinde (ya da kenarına margin kadar yakın) mı?</summary>
    public SkillObject? FoamAt(Soldier soldier, Vector3 place, float margin = 0f)
    {
        foreach (SkillObject thing in _objects) if (thing.Kind == SkillKind.Kopuk && !Ours(thing, soldier) && thing.Covers(place, SkillTable.Kopuk.Height, margin)) return thing;
        return null;
    }

    // ---------------------------------------------------------------- Mermi ve bomba

    /// <summary>
    /// Merminin (saçmanın, bıçağın) yolundaki rakip nesneler. Nesne mermiyi durdurmaz: arkasına saklanılmaz. to: merminin durduğu yer.
    /// Hasar gövdeye vuruş kadardır, karakter etkeni katılmaz. Her bilgisayarda işareti görünür; canını yalnız oda sahibi azaltır, konuğun yolunda duvar olup olmadığına da o bakar.
    /// </summary>
    public void HitObjects(Soldier shooter, Vector3 from, Vector3 to, WeaponKind kind)
    {
        if (_objects.Count == 0 || !from.IsFinite() || !to.IsFinite()) return;
        for (int i = _objects.Count - 1; i >= 0; i--)
        {
            SkillObject thing = _objects[i];
            if (thing.Shape.Health <= 0f || Ours(thing, shooter) || !Crosses(thing, from, to, out Vector3 at) || Authority && Grenades.Trace(from, at, out _, out _)) continue;
            ObjectStruck?.Invoke(thing, at);
            if (Authority && (thing.Health -= Arsenal.Of(kind).Damage(from.DistanceTo(at), false)) <= 0f) EndObject(thing, broken: true);
        }
    }

    /// <summary>Yolun, nesnenin dik silindirine girdiği yer.</summary>
    private static bool Crosses(SkillObject thing, Vector3 from, Vector3 to, out Vector3 at)
    {
        at = default;
        Vector3 way = to - from, start = from - thing.Place;
        float a = way.X * way.X + way.Z * way.Z, b = start.X * way.X + start.Z * way.Z, c = start.X * start.X + start.Z * start.Z - thing.Shape.Wide * thing.Shape.Wide;
        float enter = 0f, leave = 1f;
        if (a < 1e-6f) { if (c > 0f) return false; }
        else
        {
            float root = b * b - a * c;
            if (root < 0f) return false;
            root = Mathf.Sqrt(root);
            (enter, leave) = (Mathf.Max(0f, (-b - root) / a), Mathf.Min(1f, (-b + root) / a));
        }
        if (Mathf.Abs(way.Y) < 1e-6f) { if (start.Y < 0f || start.Y > thing.Shape.Tall) return false; }
        else
        {
            float low = -start.Y / way.Y, high = (thing.Shape.Tall - start.Y) / way.Y;
            (enter, leave) = (Mathf.Max(enter, Mathf.Min(low, high)), Mathf.Min(leave, Mathf.Max(low, high)));
        }
        at = from + way * enter;
        return enter <= leave;
    }

    /// <summary>Oda sahibinde: parça bombası patladı. Arada duvar yoksa yakındaki rakip nesneleri kırar.</summary>
    public void BlastObjects(Soldier owner, Team side, Vector3 at)
    {
        for (int i = _objects.Count - 1; i >= 0; i--)
        {
            SkillObject thing = _objects[i];
            Vector3 middle = thing.Place + Vector3.Up * thing.Shape.Tall * 0.6f;
            bool ours = Settings.Solo ? thing.Owner == owner : thing.Side == side;
            if (ours || thing.Shape.Health <= 0f || at.DistanceTo(thing.Place) > thing.Shape.BlastBreaks || Grenades.Trace(at, middle, out _, out _)) continue;
            EndObject(thing, broken: true);
        }
    }

    // ---------------------------------------------------------------- Ağ ve temizlik

    /// <summary>Konukta: oda sahibi bir nesne koydu; sonradan girene yaşıyla gelir. Aynı numara ikinci kez gelirse geçilir.</summary>
    public void ShowObject(int id, int owner, int kind, Vector3 place, float yaw, int side, float age)
    {
        if (Over || owner < 0 || owner >= _soldiers.Count || side is < 0 or > 1 || kind is < 0 or > byte.MaxValue || !place.IsFinite() || !float.IsFinite(yaw) || !float.IsFinite(age)) return;
        if (SkillShape.Of((SkillKind)kind) is not { } shape || age < 0f || age > shape.Life || _objects.Exists(o => o.Id == id)) return;
        Add(id, _soldiers[owner], (SkillKind)kind, shape, place, yaw, (Team)side, age);
    }

    /// <summary>Konukta: numarası verilen nesne kırıldı, çaldı ya da süresi doldu.</summary>
    public void ShowSkillOver(int id, bool broken, bool spent)
    {
        if (_objects.Find(o => o.Id == id) is not { } thing) return;
        _objects.Remove(thing);
        thing.Spent = spent;
        ObjectOver?.Invoke(thing, broken);
    }

    private void DescribeObjects(int peer)
    {
        foreach (SkillObject thing in _objects) _net!.SendObject(thing, peer);
    }

    /// <summary>Koyanın yerine başkası oturdu: nesneleri kalkar.</summary>
    private void ForgetObjects(Soldier owner)
    {
        for (int i = _objects.Count - 1; i >= 0; i--) if (_objects[i].Owner == owner) EndObject(_objects[i], broken: false);
    }

    /// <summary>Maç bitti.</summary>
    private void ClearObjects()
    {
        foreach (SkillObject thing in _objects) ObjectOver?.Invoke(thing, false);
        _objects.Clear();
    }
}
