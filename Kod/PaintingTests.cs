using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Üslerin duvarındaki tablolar (TownPaintings.cs), iki haritada da.
///   -- --test=tablo [--klasor=C:/...]   duvara dayanıyor mu, önü boş mu, doğanlar görüyor mu; klasör verilirse resimli (pencere ister)
/// </summary>
public partial class Tests
{
    private async Task PaintingCheck()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        for (int index = 0; index < Maps.All.Length; index++)
        {
            Check(await _main.OpenMapAsync(index), $"{Maps.Of(index).Name} yüklendi");
            await Ticks(3);
            TownMap map = _main.Map;
            Check(new[] { Team.Blue, Team.Red }.All(team => map.Paintings.Any(p => p.Base == team)), $"iki üste de tablo var ({map.Paintings.Count})");
            foreach ((Team team, MeshInstance3D painting) in map.Paintings) Hung(map, team, painting);
            if (folder.Length > 0) await PaintingPictures(index, folder);
        }
    }

    private void Hung(TownMap map, Team team, MeshInstance3D painting)
    {
        string name = $"{map.Plan.Name}, {Palette.NameOf(team)}, {painting.Name}";
        PhysicsDirectSpaceState3D space = map.GetWorld3D().DirectSpaceState;
        Transform3D at = painting.GlobalTransform;
        Vector3 front = at.Basis.Z;
        Aabb box = painting.GetAabb();
        // Köşelerden, kenarlardan ve ortadan duvara doğru: ışın tablonun içinden geçip hemen arkasındaki duvara çarpmalı.
        var gaps = new List<float>();
        foreach (float x in new[] { box.Position.X, 0f, box.End.X })
        foreach (float y in new[] { box.Position.Y, 0f, box.End.Y })
        {
            Vector3 point = at * new Vector3(x, y, 0f);
            var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(point + front * 0.6f, point - front, Layers.World));
            gaps.Add(hit.Count == 0 ? float.MaxValue : (point - hit["position"].AsVector3()).Dot(front));
        }
        // Çarpışma kutusu görünen ahşabın BOZKIR'da 2 cm önünde, MARMARA'da 6 cm arkasındadır.
        Check(gaps.All(g => g is > -0.03f and < 0.09f), $"{name}: duvara dayanıyor, önü boş, mermiyi tutmuyor (duvar {gaps.Min() * 100f:0.0} ile {gaps.Max() * 100f:0.0} cm arkada)");
        Check(painting.GetChildCount() == 0 && painting.CastShadow == GeometryInstance3D.ShadowCastingSetting.Off, $"{name}: çarpışması ve gölgesi yok");

        int seen = map.SpawnsOf(team).Count(spot =>
        {
            Vector3 eye = spot + Vector3.Up * 1.63f * Soldier.Scale, way = at.Origin + front * 0.05f - eye;
            return way.Dot(front) < 0f && space.IntersectRay(PhysicsRayQueryParameters3D.Create(eye, eye + way, Layers.World)).Count == 0;
        });
        Check(seen >= 12, $"{name}: {map.SpawnsOf(team).Count} doğuş yerinin {seen} tanesinden görünüyor");
    }

    /// <summary>Her tablo iki kez: takımın bir doğuş yerinden oyuncunun gözüyle, sonra yakından.</summary>
    private async Task PaintingPictures(int index, string folder)
    {
        if (DisplayServer.GetName() == "headless")
        {
            Check(false, "tablo resmi pencere ister");
            return;
        }
        Match match = _main.StartMatch(new MatchSettings { Map = index, TeamSize = 1 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        TownMap map = match.Map;
        foreach ((Team team, MeshInstance3D painting) in map.Paintings)
        {
            float yaw = map.SpawnYaw(team);
            // Tabloyu en az döndürerek gören doğuş yeri
            Vector3 ahead = Vector3.Forward.Rotated(Vector3.Up, yaw), front = painting.Basis.Z;
            Vector3 spot = map.SpawnsOf(team).OrderBy(s =>
            {
                Vector3 way = (painting.Position - s) with { Y = 0f };
                return ahead.AngleTo(way) + front.AngleTo(-way) * 0.8f + way.Length() * 0.03f;
            }).First();
            match.LocalSoldier!.Spawn(spot, yaw);
            match.Player!.OnSpawn(yaw);
            match.Player.Scripted = new SoldierCommand { Yaw = yaw };
            await Seconds(1.2f);
            string name = $"{map.Plan.Id}-{(team == Team.Blue ? "mavi" : "kirmizi")}-{painting.Name}";
            await Shoot(folder, name);
            var close = new Camera3D { Fov = 55f };
            AddChild(close);
            close.LookAtFromPosition(painting.GlobalTransform * new Vector3(0.5f, 0f, 2.6f), painting.Position, Vector3.Up);
            close.MakeCurrent();
            FindHud().Visible = match.Player.View.Visible = false;
            await Seconds(0.4f);
            await Shoot(folder, $"{name}-yakin");
            close.QueueFree();
            match.Player.Camera.MakeCurrent();
            FindHud().Visible = match.Player.View.Visible = true;
        }
    }
}
