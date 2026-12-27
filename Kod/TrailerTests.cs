using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Sitenin videoları: Kaynak/site/filmler.json içindeki her filmi kare kare --klasor'e yazar; Kaynak/site/film.py bunları videoya çevirir.
///   --fixed-fps 60 -- --test=tanitim --harita=0 --film=ad,ad --klasor=C:/... [--kalite=2]
/// "canli" olan film gerçek bir bot maçıdır ("once" saniye oynandıktan sonra çekilir); olmayanda askerler yazılan adımları izler.
/// "kamera" ve "hedef" noktalarından yumuşak geçilir. "kamera" yoksa oyuncunun gözünden çekilir; canlıysa yanına olay.txt yazılır:
/// her karede oyuncu görüyor mu (0/1), kaç kişi vurdu, şarjöründe ne kaldı. film.py en hareketli yeri bundan bulur.
/// "silah": koddaki adı (WeaponKind); yazılmazsa Carbine. "gibi": yazılmayan her şey o filmden alınır (aynı sahnenin başka açısı).
/// </summary>
public partial class Tests
{
    private async Task Trailer()
    {
        string[] only = _args.GetValueOrDefault("film", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        var films = Json.ParseString(Godot.FileAccess.GetFileAsString("res://Kaynak/site/filmler.json")).AsGodotDictionary<string, Godot.Collections.Dictionary>();
        CanvasLayer hud = _main.GetChildren().OfType<CanvasLayer>().First();
        GameSettings.ShowFps = false;
        GameSettings.PlayerName = "Alp";
        foreach ((string name, Godot.Collections.Dictionary film) in films)
        {
            if (!only.Contains(name)) continue;
            if (film.TryGetValue("gibi", out Variant source)) film.Merge(films[source.AsString()]);
            bool live = film.ContainsKey("canli"), eyes = !film.ContainsKey("kamera");
            GameSettings.Weapon = Gun(film);
            var mode = (GameMode)(int)Number(film, "tur", (int)GameMode.TeamBattle);
            Match match = _main.StartMatch(new MatchSettings { TeamSize = 8, Mode = mode, Difficulty = Difficulty.Easy, BotSeed = (ulong)Number(film, "tohum", 7f) }, captureMouse: false);
            if (!live) Silence(match);
            await Until(() => !match.Frozen, 5f);
            Soldier me = match.LocalSoldier!;
            PlayerController player = match.Player!;
            var camera = new Camera3D { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Far = 600f, Fov = Number(film, "aci", 60f), CullMask = ~(1u << 19) };
            AddChild(camera);
            hud.Visible = film.ContainsKey("gosterge");
            foreach (Label3D tag in match.FindChildren("*", "Label3D", true, false).Cast<Label3D>())
                if (!eyes || !live) tag.Layers = 1u << 19;

            var cast = new List<(Soldier Soldier, float Yaw, Godot.Collections.Array Steps)>();
            if (!live)
            {
                var free = new Queue<Soldier>[] { new(match.Soldiers.Where(s => s.Team == Team.Blue && !s.IsLocal)), new(match.Soldiers.Where(s => s.Team == Team.Red)) };
                foreach (var one in film.TryGetValue("askerler", out Variant list) ? list.AsGodotArray<Godot.Collections.Dictionary>() : [])
                {
                    Soldier soldier = free[one["takim"].AsString() == "gok" ? 0 : 1].Dequeue();
                    soldier.Weapon.Equip(Gun(one));
                    float yaw = Mathf.DegToRad(one["yon"].AsSingle());
                    soldier.Spawn(Points(one["yer"])[0], yaw);
                    cast.Add((soldier, yaw, one["adimlar"].AsGodotArray()));
                }
                foreach (Soldier other in free[0].Concat(free[1])) other.Spawn(match.Map.SpawnsOf(other.Team)[0], 0f);
                foreach (Soldier soldier in match.Soldiers) soldier.Model.Visible = cast.Any(c => c.Soldier == soldier);
            }

            BotController? brain = null;
            if (live)
            {
                brain = new BotController();
                brain.Setup(match, me, Difficulty.Hard);
                me.AddChild(brain);
            }
            else if (eyes)
            {
                float yaw = Mathf.DegToRad(film["yon"].AsFloat32Array()[0]);
                me.Weapon.Equip(GameSettings.Weapon);
                me.Spawn(Points(film["oyuncu"])[0], yaw);
                player.OnSpawn(yaw);
            }
            player.View.Visible = eyes;
            if (eyes) player.Camera.MakeCurrent(); else camera.MakeCurrent();

            int life = me.Life;
            float seenYaw = me.Cmd.Yaw, seenPitch = 0f, length = Number(film, "sure", 6f), before = Number(film, "once", 0.5f);
            // Botun sıçramalı bakışı, izleyen için biraz yumuşatılır.
            void Play(float time)
            {
                foreach ((Soldier soldier, float yaw, Godot.Collections.Array steps) in cast) soldier.Cmd = Step(steps, time) with { Yaw = yaw };
                if (brain is not null)
                {
                    if (me.Alive && me.Life != life) { life = me.Life; brain.OnSpawn(me.Cmd.Yaw); seenYaw = me.Cmd.Yaw; }
                    seenYaw = Mathf.LerpAngle(seenYaw, me.Cmd.Yaw, 0.16f);
                    seenPitch = Mathf.Lerp(seenPitch, me.Cmd.Pitch, 0.16f);
                    player.Scripted = me.Cmd with { Yaw = seenYaw, Pitch = seenPitch };
                }
                else if (eyes)
                {
                    float at = Mathf.Clamp(time / length, 0f, 1f);
                    player.Scripted = Step(film["adimlar"].AsGodotArray(), time) with
                    {
                        Yaw = Mathf.DegToRad(Along(film["yon"].AsFloat32Array(), at)),
                        Pitch = Mathf.DegToRad(film.TryGetValue("egim", out Variant pitch) ? Along(pitch.AsFloat32Array(), at) : 0f),
                    };
                }
                if (!eyes)
                {
                    float at = Mathf.Clamp(time / length, 0f, 1f);
                    camera.LookAtFromPosition(On(Points(film["kamera"]), at), On(Points(film["hedef"]), at), Vector3.Up);
                }
            }

            for (int i = 0; i < before * 60f; i++) { Play(0f); await Ticks(1); }
            string folder = $"{_args["klasor"]}/{name}";
            Directory.CreateDirectory(folder);
            using var room = new SemaphoreSlim(8);
            var saves = new List<Task>();
            var events = new List<string>();
            for (int frame = 0; frame < length * 60f; frame++)
            {
                Play(frame / 60f);
                bool sees = me.Alive && !match.Grenades.Blinded(me) && match.Grenades.Fog(player.Camera.GlobalPosition) < 0.1f;
                events.Add($"{(sees ? 1 : 0)} {me.Kills} {me.Weapon.Magazine}");
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                Image image = GetViewport().GetTexture().GetImage();
                string file = $"{folder}/{frame:00000}.jpg";
                room.Wait();
                saves.Add(Task.Run(() => { image.SaveJpg(file, 0.95f); image.Dispose(); room.Release(); }));
            }
            Task.WaitAll([.. saves]);
            if (eyes && live) File.WriteAllLines($"{folder}/olay.txt", events);
            Check(true, $"{name}: {saves.Count} kare, atış {match.Shots}");
            player.Scripted = null;
            camera.QueueFree();
        }

        static WeaponKind Gun(Godot.Collections.Dictionary from) => from.TryGetValue("silah", out Variant kind) ? Enum.Parse<WeaponKind>(kind.AsString()) : WeaponKind.Carbine;
        static float Number(Godot.Collections.Dictionary from, string key, float other) => from.TryGetValue(key, out Variant value) ? value.AsSingle() : other;
        static Vector3[] Points(Variant list)
        {
            var rows = list.AsGodotArray();
            if (rows[0].VariantType != Variant.Type.Array) rows = [list];
            return [.. rows.Select(r => r.AsFloat32Array()).Select(n => new Vector3(n[0], n[1], n[2]))];
        }
        static float Along(float[] values, float at)
        {
            float place = at * (values.Length - 1);
            int i = Mathf.Min((int)place, values.Length - 1);
            return Mathf.Lerp(values[i], values[Mathf.Min(i + 1, values.Length - 1)], Mathf.SmoothStep(0f, 1f, place - i));
        }
        static Vector3 On(Vector3[] points, float at)
        {
            float place = at * (points.Length - 1);
            int i = Mathf.Min((int)place, points.Length - 1);
            Vector3 P(int k) => points[Mathf.Clamp(k, 0, points.Length - 1)];
            return P(i).CubicInterpolate(P(i + 1), P(i - 1), P(i + 2), place - i);
        }
        static SoldierCommand Step(Godot.Collections.Array steps, float time)
        {
            foreach (Variant step in steps)
            {
                var pair = step.AsGodotArray();
                time -= pair[1].AsSingle();
                if (time < 0f) return Pose(pair[0].AsString());
            }
            return default;
        }
    }

    private static SoldierCommand Pose(string name) => name switch
    {
        "nisan" => new() { Aim = true },
        "ates" => new() { Aim = true, Fire = true },
        "kalcadan" => new() { Fire = true },
        "egil" => new() { Aim = true, Crouch = true },
        "yuru" => new() { Aim = true, Move = new Vector2(0f, -1f) },
        "yuruates" => new() { Aim = true, Fire = true, Move = new Vector2(0f, -1f) },
        "ilerle" => new() { Move = new Vector2(0f, -1f) },
        "kos" => new() { Sprint = true, Move = new Vector2(0f, -1f) },
        "kay" => new() { Sprint = true, Slide = true, Move = new Vector2(0f, -1f) },
        "doldur" => new() { Reload = true },
        "bombaal" => new() { Slot = HeldSlot.Bomb },
        "sonraki" => new() { Slot = HeldSlot.Bomb, NextBomb = true },
        "bombacek" => new() { Slot = HeldSlot.Bomb, Fire = true },
        _ => default,
    };
}
