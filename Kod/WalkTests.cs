using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Haritanın her yerini dolaşan denetim. Son yer hep dosyaya yazılır ki oyun çökerse nerede çöktüğü bilinsin.
///   -- --test=gezinti --iz=C:/...txt [--parca=0/4]   askerler her noktadan sekiz yöne zıplayarak koşar: düşen, haritadan çıkan, takılan var mı?
///   -- --test=yollar  --iz=C:/...txt [--tohum=1] [--sure=40]   bot yolları: rastgele iki nokta arasında yol aranır, biten aramalar sayılır
///   -- --test=dayan   --iz=C:/...txt [--tur=1] [--tohum=1] [--sure=40]   uzun maç: oyuncuyu da bot oynatır, donan yer dosyada kalır
///   -- --test=isaret   bölge işaretlerini üst üste binmekten kurtaran hesap her yükseklikte biter mi? (0.3.0'daki donma)
///   -- --test=bakis   --iz=C:/...txt [--parca=0/4]   oyuncunun gözü her noktadan her yöne bakar (pencere ister)
/// </summary>
public partial class Tests
{
    /// <summary>Askerin durabildiği yerler: basılan her yüzeyin üstü (kısa yol, sandık ve araç üstleri de). Surların dışı ve yapıların içi sayılmaz.</summary>
    private static List<Vector3> Stands(Match match, float step)
    {
        var space = match.GetWorld3D().DirectSpaceState;
        var body = new CapsuleShape3D { Radius = Soldier.Radius, Height = Soldier.StandHeight };
        var found = new List<Vector3>();
        for (float x = -match.Map.HalfX + step / 2f; x < match.Map.HalfX; x += step)
        for (float z = -match.Map.HalfZ + step / 2f; z < match.Map.HalfZ; z += step)
        for (float top = (match.Map.Plan.Top - 0.3f) * Soldier.Scale; top > 0f;)
        {
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(new Vector3(x, top, z), new Vector3(x, -1f, z), Layers.World));
            if (hit.Count == 0) break;
            Vector3 at = hit["position"].AsVector3() + Vector3.Up * 0.06f;
            top = at.Y - 0.3f;
            var room = new PhysicsShapeQueryParameters3D { Shape = body, Transform = new Transform3D(Basis.Identity, at + Vector3.Up * Soldier.StandHeight * 0.5f), CollisionMask = Layers.World };
            if (space.IntersectShape(room, 1).Count == 0 && Reachable(match.Map, at)) found.Add(at);
        }
        return found;
    }

    /// <summary>Üsten yürüyerek varılan yerin üstünde mi? Pay, en geniş siperin ortasına yeter; araya siperden yüksek bir duvar girerse orası yapının içidir.</summary>
    private static bool Reachable(TownMap map, Vector3 at)
    {
        Vector3[] path = NavigationServer3D.MapGetPath(map.NavigationMap, map.SpawnsOf(Team.Blue)[0], at, true);
        if (path.Length < 2 || ((path[^1] - at) with { Y = 0f }).Length() >= 1.8f) return false;
        float over = Mathf.Max(path[^1].Y, at.Y) + 2f;
        return map.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(path[^1] with { Y = over }, at with { Y = over }, Layers.World)).Count == 0;
    }

    /// <summary>Askerin altındaki yüzeyin yüksekliği. Arkadaşının başından zıplayan çatıya çıkmış sayılmaz.</summary>
    private static float Under(Soldier s)
    {
        var hit = s.GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(s.GlobalPosition + Vector3.Up * 0.3f, s.GlobalPosition + Vector3.Down * 12f, Layers.World));
        return hit.Count > 0 ? hit["position"].AsVector3().Y : 0f;
    }

    private List<Vector3> Share(List<Vector3> all)
    {
        int[] part = [.. _args.GetValueOrDefault("parca", "0/1").Split('/').Select(int.Parse)];
        return [.. all.Where((_, i) => i % part[1] == part[0])];
    }

    private void Trace(string text)
    {
        if (_args.TryGetValue("iz", out string? file)) System.IO.File.WriteAllText(file, text);
    }

    private async Task Walk()
    {
        SpeedUp(20);
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 8 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        List<Vector3> places = Share(Stands(match, 2f));
        var bad = new Dictionary<string, List<Vector3>>();
        double worst = 0.0;
        Vector3 worstAt = default;
        var clock = Stopwatch.StartNew();
        const int run = 100;
        for (int from = 0; from < places.Count; from += 16)
        for (int way = 0; way < 8; way++)
        {
            Vector3[] group = [.. places.Skip(from).Take(16)];
            Trace($"{from}/{places.Count} yön {way * 45}: {string.Join(" ", group)}");
            float yaw = way * Mathf.Tau / 8f;
            var cmd = new SoldierCommand { Yaw = yaw, Move = new Vector2(0f, -1f), Sprint = true };
            for (int i = 0; i < group.Length; i++) match.Soldiers[i].Spawn(group[i], yaw);
            for (int tick = 0; tick < run; tick++)
            {
                for (int i = 0; i < group.Length; i++)
                {
                    SoldierCommand now = cmd with { Jump = tick % 40 > 10, Crouch = way % 2 == 1 && tick % 40 > 30 };
                    if (match.Soldiers[i].IsLocal) match.Player!.Scripted = now;
                    else match.Soldiers[i].Cmd = now;
                }
                double before = clock.Elapsed.TotalMilliseconds;
                await Ticks(1);
                double took = clock.Elapsed.TotalMilliseconds - before;
                if (took > worst) (worst, worstAt) = (took, group[0]);
            }
            for (int i = 0; i < group.Length; i++)
            {
                Soldier s = match.Soldiers[i];
                Vector3 p = s.GlobalPosition;
                string? what = !p.IsFinite() ? "sayı bozuldu" : !s.Alive || p.Y < -0.4f ? "zeminden düştü"
                    : Mathf.Abs(p.X) > match.Map.HalfX || Mathf.Abs(p.Z) > match.Map.HalfZ ? "haritadan çıktı" : Under(s) > match.Map.Plan.Top + 0.1f ? "çatıya çıktı" : null;
                if (what is null) continue;
                if (!bad.TryGetValue(what, out var list)) bad[what] = list = [];
                list.Add(group[i]);
            }
        }
        GD.Print($"{places.Count} nokta, 8 yön, {clock.Elapsed.TotalSeconds:0} sn; en uzun adım {worst:0} ms ({worstAt.X:0}, {worstAt.Z:0})");
        foreach ((string what, List<Vector3> where) in bad) Check(false, $"{what}: {where.Count} kez, örnek {string.Join(" ", where.Distinct().Take(12).Select(p => $"({p.X:0},{p.Y:0.0},{p.Z:0})"))}");
        Check(places.Count > 100, "durulacak yer bulundu");
        Check(bad.Count == 0, "kimse düşmedi, haritadan çıkmadı");
    }

    /// <summary>Yol araması motorda takılırsa oyun donar; takılan iki nokta iz dosyasında kalır.</summary>
    private async Task Paths()
    {
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 8 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        List<Vector3> places = Stands(match, 1f);
        var random = new RandomNumberGenerator { Seed = ulong.Parse(_args.GetValueOrDefault("tohum", "1")) };
        Vector3 Any() => places[random.RandiRange(0, places.Count - 1)] + new Vector3(random.RandfRange(-0.5f, 0.5f), random.Randf() < 0.3f ? random.Randf() : 0f, random.RandfRange(-0.5f, 0.5f));
        double limit = double.Parse(_args.GetValueOrDefault("sure", "40")), worst = 0.0;
        string worstAt = "";
        int count = 0;
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed.TotalSeconds < limit)
        {
            for (int i = 0; i < 500; i++, count++)
            {
                Vector3 from = Any(), to = Any();
                string pair = $"{from.X:R};{from.Y:R};{from.Z:R};{to.X:R};{to.Y:R};{to.Z:R}";
                Trace(pair);
                double before = clock.Elapsed.TotalMilliseconds;
                NavigationServer3D.MapGetPath(match.Map.NavigationMap, from, to, true);
                double took = clock.Elapsed.TotalMilliseconds - before;
                if (took > worst) (worst, worstAt) = (took, pair);
            }
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        Trace("bitti");
        GD.Print($"{count} yol arandı; en uzunu {worst:0.0} ms {worstAt}");
        Check(worst < 200.0, "yol araması hiçbir yerde takılmadı");
    }

    /// <summary>Hızlandırılmış uzun maçlar. Oyuncunun askerini de bir bot yürütür; donarsa son saniye iz dosyasındadır.</summary>
    private async Task Endure()
    {
        SpeedUp(10);
        double limit = double.Parse(_args.GetValueOrDefault("sure", "40")), worst = 0.0;
        var mode = (GameMode)int.Parse(_args.GetValueOrDefault("tur", "1"));
        var clock = Stopwatch.StartNew();
        double played = 0.0;
        for (int round = 1; clock.Elapsed.TotalSeconds < limit; round++)
        {
            Match match = _main.StartMatch(new MatchSettings { TeamSize = 8, Mode = mode, Difficulty = Difficulty.Easy }, captureMouse: false);
            var brain = new BotController();
            Soldier me = match.LocalSoldier!;
            brain.Setup(match, me, Difficulty.Hard);
            me.AddChild(brain);
            int life = -1;
            while (!match.Over && clock.Elapsed.TotalSeconds < limit)
            {
                if (me.Alive && me.Life != life)
                {
                    life = me.Life;
                    brain.OnSpawn(me.Cmd.Yaw);
                }
                match.Player!.Scripted = me.Cmd;
                double before = clock.Elapsed.TotalMilliseconds;
                await Ticks(1);
                double took = clock.Elapsed.TotalMilliseconds - before;
                worst = Math.Max(worst, took);
                played += 1.0 / 60.0;
                Trace($"maç {round}, oyun içi {played:0} sn, kalan {match.TimeLeft:0}, yer {me.GlobalPosition}, atış {match.Shots}");
            }
        }
        GD.Print($"oyun içi {played / 60.0:0.0} dakika; en uzun adım {worst:0} ms");
        Check(worst < 3000.0, "hiç donmadı");
    }

    /// <summary>0.3.0'daki donma: kenardaki işaretlerin sıralanması bazı yüksekliklerde hiç bitmiyordu.</summary>
    private void Marks()
    {
        var random = new Random(7);
        int touching = 0, rounded = 0;
        Span<float> taken = stackalloc float[2];
        for (int i = 0; i < 3_000_000; i++)
        {
            taken[0] = (float)(random.NextDouble() * 900.0);
            taken[1] = ZoneMarks.Below((float)(random.NextDouble() * 900.0), taken[..1]);
            float y = ZoneMarks.Below((float)(random.NextDouble() * 900.0), taken);
            if (taken[0] + 66f - taken[0] < 66f) rounded++; // Eski hesabı kilitleyen yuvarlama
            if (Mathf.Abs(y - taken[0]) < 65.4f || Mathf.Abs(y - taken[1]) < 65.4f) touching++;
        }
        Check(rounded > 0, $"yuvarlamanın takıldığı yükseklikler denendi ({rounded})");
        Check(touching == 0, $"işaretler üst üste binmiyor ({touching})");
    }

    private async Task Gaze()
    {
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 8 }, captureMouse: false);
        await Until(() => !match.Frozen, 5f);
        List<Vector3> places = Share(Stands(match, 3f));
        var camera = new Camera3D { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Near = 0.02f, Far = 400f, Fov = GameSettings.CameraFov };
        AddChild(camera);
        camera.MakeCurrent();
        double worst = 0.0;
        string worstAt = "";
        var clock = Stopwatch.StartNew();
        foreach (Vector3 place in places)
        for (int way = 0; way < 8; way++)
        {
            string where = $"({place.X:0.0}, {place.Y:0.0}, {place.Z:0.0}) yön {way * 45}";
            Trace(where);
            camera.GlobalTransform = new Transform3D(Basis.FromEuler(new Vector3(way % 3 * 0.3f - 0.3f, way * Mathf.Tau / 8f, 0f)), place + Vector3.Up * (Soldier.StandHeight - Soldier.EyeDrop));
            double before = clock.Elapsed.TotalMilliseconds;
            if (DisplayServer.GetName() == "headless") await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); // Pencere yoksa çizim sinyali hiç gelmez
            else await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            double took = clock.Elapsed.TotalMilliseconds - before;
            if (took > worst) (worst, worstAt) = (took, where);
        }
        GD.Print($"{places.Count} nokta, 8 yön, {clock.Elapsed.TotalSeconds:0} sn; en uzun kare {worst:0} ms {worstAt}");
        Check(worst < 1000.0, "hiçbir yerde bir saniyeden uzun donma yok");
        camera.QueueFree();
    }
}
