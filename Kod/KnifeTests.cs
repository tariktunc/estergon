using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

public partial class SoldierModel
{
    /// <summary>Test ölçüsü: bileklerin tutuş yerlerinden, sağ gözün nişan noktasından uzaklığı (metre) ve silahın asker uzayındaki yeri.</summary>
    public (float Right, float Left, float Eye, Transform3D Gun) Fit()
    {
        Transform3D gun = Flip.AffineInverse() * _gun.Transform, head = _rig.Global(_head);
        float Off(string side, Grip grip) => _rig.Global(_rig.Bone($"{side} Hand")).Origin.DistanceTo(gun * grip.Wrist);
        Vector3 eye = head.Origin + head.Basis * _rig.GlobalRest(_head).Basis.Inverse() * _eye;
        return (Off("R", _model.Hold.Right), Off("L", _model.Hold.Left), eye.DistanceTo(gun * _model.Hold.Eye), _gun.Transform);
    }
}

public partial class Tests
{
    /// <summary>Askere bu silahı verir; eline gelmesi için komutunun dönen yuvayı istemesi gerekir.</summary>
    private static HeldSlot Give(Soldier soldier, WeaponKind kind)
    {
        HeldSlot slot = Arsenal.Of(kind).Slot;
        soldier.In(slot).Equip(kind);
        return slot;
    }

    /// <summary>İki üssün de dışında açık bir yer.</summary>

    private static void Tap(Key key, bool down) => Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = down });

    private async Task Slots()
    {
        SpeedUp(4);
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Unmarked(match);
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        PlayerController player = match.Player!;
        Silence(match);
        const float east = -Mathf.Pi / 2f;
        var still = new SoldierCommand { Yaw = east };
        player.Scripted = still;
        await Until(() => !match.Frozen, 5f);

        ListRules(me, match);
        await Carrying(me, player, still);
        await Stabbing(match, me, enemy, player, still);
        await PistolFire(match, me, enemy, player, still);
        await SlotKeys(me, player);
        await Choosing(match, me, enemy, player, still);
        await Grips(match, me, enemy, player, still);
        await BotSlots(match, me, enemy, player, still);
        await EveryMode();
    }

    // ---------------------------------------------------------------- Silah listesi

    private void ListRules(Soldier me, Match match)
    {
        Check(Arsenal.All.Select((w, i) => (int)w.Kind == i).All(x => x) && Arsenal.All.Count <= 256, $"silah listesi tür sırasında ve ağdaki bir bayta sığıyor ({Arsenal.All.Count})");
        Check(GunModel.All.Select((g, i) => (int)g.Kind == i).All(x => x) && GunModel.All.Length == Arsenal.All.Count, "her silahın modeli var");
        Check(Arsenal.Mains.All(w => w.Main) && Arsenal.Pistols.All(w => w.Class == GunClass.Pistol) && Arsenal.Mains.Concat(Arsenal.Pistols).All(w => w.Hint.Length > 0 && !w.Melee), $"seçme listelerinde {Arsenal.Mains.Count} ana silah ve {Arsenal.Pistols.Count} tabanca var");
        Check(Arsenal.MainIndex(WeaponKind.Knife) == 0 && Arsenal.MainIndex(WeaponKind.Sniper) == Arsenal.Mains.ToList().FindIndex(w => w.Kind == WeaponKind.Sniper), "bıçak ana silah seçilemez");
        Check(Net.Version >= 11, $"ağ sürümü yükseldi ({Net.Version})");
        foreach (WeaponKind kind in new[] { WeaponKind.Pistol, WeaponKind.Knife })
        {
            WeaponSpec gun = Arsenal.Of(kind);
            Check(gun.HipSpread == 0f, $"{gun.Name}: sapma yok");
            Check(gun.Mobility > Arsenal.Of(WeaponKind.Carbine).Mobility, $"{gun.Name}: elde karabinadan hızlı yürünür");
        }
        Check(me.Held == HeldSlot.Main && !match.Over, "maça ana silahla başlanır");
    }

    // ---------------------------------------------------------------- Yuvalar ve mermiler

    private async Task Carrying(Soldier me, PlayerController player, SoldierCommand still)
    {
        me.Spawn(Open, still.Yaw);
        await Ticks(60);
        player.Scripted = still with { Fire = true };
        await Until(() => me.Main.Magazine <= 24, 3f);
        player.Scripted = still;
        await Ticks(2);
        int main = me.Main.Magazine, reserve = me.Main.Reserve;
        player.Scripted = still with { Slot = HeldSlot.Pistol };
        await Ticks(2);
        Check(me is { Held: HeldSlot.Pistol, Previous: HeldSlot.Main } && me.Weapon.Kind == WeaponKind.Pistol, "tabanca ele gelir");
        player.Scripted = still with { Slot = HeldSlot.Pistol, Fire = true };
        await Until(() => me.Sidearm.Magazine <= 12, 3f);
        int side = me.Sidearm.Magazine;
        player.Scripted = still with { Slot = HeldSlot.Knife };
        await Ticks(2);
        Check(me.Held == HeldSlot.Knife && me.Weapon.Spec.Melee && me.Capture().Weapon == WeaponKind.Knife, "bıçak ele gelir, ağa da bıçak yazılır");
        player.Scripted = still with { Slot = HeldSlot.Knife, Reload = true, Aim = true };
        await Ticks(30);
        Check(!me.Reloading && me.AimAmount == 0f, "bıçakta şarjör ve nişan yok");
        player.Scripted = still;
        await Ticks(2);
        Check(me.Main.Magazine == main && me.Main.Reserve == reserve && me.Sidearm.Magazine == side, $"yuva değişince mermiler korunur ({me.Main.Magazine}+{me.Main.Reserve}, tabanca {me.Sidearm.Magazine})");

        player.Scripted = still with { Reload = true };
        await Until(() => me.Main.Reloading, 1f);
        player.Scripted = still with { Slot = HeldSlot.Knife };
        await Ticks(2);
        player.Scripted = still;
        await Ticks(2);
        Check(!me.Main.Reloading && me.Main.Magazine == main, "yarım kalan şarjör değişimi silah değişince iptal olur");

        player.Scripted = still with { Slot = HeldSlot.Bomb, Fire = true, Aim = true };
        await Ticks(40);
        Check(me.Held == HeldSlot.Bomb && me.Main.Magazine == main && me.AimAmount == 0f, "bomba eldeyken silah ateş etmez");
        me.Belt.Set([0, 0, 0, 0]);
        player.Scripted = still;
        await Ticks(2);
        Check(me is { Held: HeldSlot.Main, Previous: HeldSlot.Knife }, "bombadan sonra önceki silah ele gelir, Q ondan önceki silaha döner");
        player.Scripted = still with { Slot = HeldSlot.Bomb };
        await Ticks(2);
        Check(me.Held == HeldSlot.Main, "bomba yokken 4 bir şey yapmaz");
        me.Belt.Refill();

        me.TakeMain(WeaponKind.Smg, 7, 9999);
        WeaponSpec smg = Arsenal.Of(WeaponKind.Smg);
        Check(me.Main.Kind == WeaponKind.Smg && me.Main.Magazine == 7 && me.Main.Reserve == smg.StartReserve && me.Held == HeldSlot.Main, "yerden alınan silah kendi mermisiyle gelir");
        me.Main.Equip(WeaponKind.Carbine);
        player.Scripted = still;
    }

    // ---------------------------------------------------------------- Bıçak

    private const float Eye = Soldier.StandHeight - Soldier.EyeDrop;

    private async Task Stabbing(Match match, Soldier me, Soldier enemy, PlayerController player, SoldierCommand still)
    {
        SoldierCommand blade = still with { Slot = HeldSlot.Knife };

        // Rakibi verilen uzaklığa koyar, bir kez savurur ve kalan canı döner.
        async Task<float> Swing(float distance, float facing, KnifeLook look = KnifeLook.Klasik)
        {
            me.Spawn(Open, still.Yaw);
            me.KnifeLook = look; // Doğan asker ayarlardaki bıçağı taşır.
            enemy.Spawn(Open + new Vector3(distance, 0f, 0f), facing);
            enemy.Cmd = new SoldierCommand { Yaw = facing };
            player.Scripted = blade;
            await Ticks(110); // Doğuş koruması ve ele alma süresi geçsin.
            player.Scripted = blade with { Fire = true };
            await Ticks(1);
            player.Scripted = blade;
            await Ticks(3);
            return enemy.Alive ? enemy.Health : 0f;
        }

        int shots = match.Shots, score = match.ScoreOf(Team.Blue);
        Near(await Swing(1.4f, -still.Yaw), 45f, 0.1f, "önden bıçak 55 hasar verir");
        Near(await Swing(1.4f, 0f), 45f, 0.1f, "yandan bıçak 55 hasar verir");
        Near(await Swing(Knife.Reach + Soldier.Radius + 0.2f, still.Yaw), 100f, 0.1f, "menzilin 20 cm dışına bıçak yetişmez");
        Near(await Swing(1.4f, still.Yaw), 0f, 0.1f, "arkadan bıçak tek vuruşta öldürür");
        Check(match.Shots - shots == 4 && match.ScoreOf(Team.Blue) == score + 1, "her basış bir savuruş; öldürme skora yazılır");
        await Until(() => enemy.Alive, 8f);

        // Tokat: menzili ve hızı bıçağınki, her yandan tek vuruş
        (shots, score) = (match.Shots, match.ScoreOf(Team.Blue));
        foreach ((string side, float facing) in new[] { ("önden", -still.Yaw), ("yandan", 0f), ("arkadan", still.Yaw) })
        {
            Near(await Swing(1.4f, facing, KnifeLook.Tokat), 0f, 0.1f, $"{side} tokat tek vuruşta öldürür");
            await Until(() => enemy.Alive, 8f);
        }
        Near(await Swing(Knife.Reach + Soldier.Radius + 0.2f, -still.Yaw, KnifeLook.Tokat), 100f, 0.1f, "menzilin 20 cm dışına tokat yetişmez");
        Check(match.Shots - shots == 4 && match.ScoreOf(Team.Blue) == score + 3, "her basış bir tokat; öldürmeler skora yazılır");

        // Yayın sınırı: arkadan ±50 derece
        Vector3 from = Open;
        enemy.Cmd = new SoldierCommand { Yaw = still.Yaw + Mathf.DegToRad(45f) };
        enemy.GlobalPosition = Open + new Vector3(1.4f, 0f, 0f);
        bool inside = Knife.Behind(from, enemy);
        enemy.Cmd = new SoldierCommand { Yaw = still.Yaw + Mathf.DegToRad(60f) };
        Check(inside && !Knife.Behind(from, enemy) && Knife.Behind(from, enemy, Knife.LagArc), "arka yayı 100 derece, konuğa 40 derece pay var");

        me.Spawn(Open, still.Yaw);
        enemy.Spawn(match.Map.SpawnsOf(Team.Red)[0], 0f); // Yolda durup ölmesin.
        player.Scripted = blade;
        await Ticks(60);
        shots = match.Shots;
        player.Scripted = blade with { Fire = true };
        await Ticks(120);
        player.Scripted = blade;
        Near(match.Shots - shots, 4f, 1.01f, "basılı tutunca 2 saniyede 4 savuruş");

        // Duvar: savuruşun bütün yönlerini kapatan ince bir engelin iki yanı. Haritaların duvarları bıçağın menzilinden kalın, bu yüzden şeride bir tane konur.
        var thin = new StaticBody3D { CollisionLayer = Layers.World, Position = Open + new Vector3(6f, 1.6f, 0f) };
        thin.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.25f, 3.2f, 3f) } });
        match.AddChild(thin);
        await Ticks(2);
        bool found = false;
        PhysicsDirectSpaceState3D space = me.GetWorld3D().DirectSpaceState;
        foreach (Vector3 spot in new[] { Open })
        {
            for (int i = 0; i < 24 && !found; i++)
            {
                Vector3 way = Vector3.Forward.Rotated(Vector3.Up, i * Mathf.Tau / 24f), eye = spot + Vector3.Up * Eye;
                var hit = space.IntersectRay(PhysicsRayQueryParameters3D.Create(eye, eye + way * 12f, Layers.World));
                if (hit.Count == 0) continue;
                Vector3 wall = hit["position"].AsVector3(), near = wall - way * 0.6f, far = wall + way * 0.9f;
                var back = space.IntersectRay(PhysicsRayQueryParameters3D.Create(far, wall, Layers.World));
                var body = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.4f }, Transform = new Transform3D(Basis.Identity, far), CollisionMask = Layers.World };
                if (back.Count == 0 || space.IntersectShape(body, 1).Count > 0) continue;
                float yaw = Mathf.Atan2(-way.X, -way.Z);
                bool closed = Knife.Fan.All(f =>
                {
                    Vector3 ray = -Basis.FromEuler(new Vector3(-Mathf.DegToRad(f.Down), yaw - Mathf.DegToRad(f.Side), 0f)).Z;
                    var side = space.IntersectRay(PhysicsRayQueryParameters3D.Create(near, near + ray * Knife.Reach, Layers.World));
                    return side.Count > 0 && (side["position"].AsVector3() - near).Dot(way) < 0.8f;
                });
                bool floor = new[] { near, far }.All(p => space.IntersectRay(PhysicsRayQueryParameters3D.Create(p, p + Vector3.Down * (Eye + 0.15f), Layers.World)).Count > 0);
                if (!closed || !floor) continue; // Zemini olmayan yere konan asker düşer ve üssünde yeniden doğar.
                found = true;
                me.Spawn(near - Vector3.Up * Eye, yaw);
                enemy.Spawn(far - Vector3.Up * Eye, yaw);
                player.Scripted = blade with { Yaw = yaw };
                await Ticks(110);
                foreach (KnifeLook look in new[] { KnifeLook.Klasik, KnifeLook.Tokat })
                {
                    me.KnifeLook = look;
                    await Ticks(40);
                    me.GlobalPosition = near - Vector3.Up * Eye;
                    enemy.GlobalPosition = far - Vector3.Up * Eye;
                    int count = match.Shots;
                    player.Scripted = blade with { Yaw = yaw, Fire = true };
                    await Ticks(1);
                    player.Scripted = blade with { Yaw = yaw };
                    await Ticks(3);
                    Check(enemy.Health >= 100f && match.Shots == count + 1, $"{(look == KnifeLook.Tokat ? "tokat" : "bıçak")} duvarın arkasına geçmez (aralık {me.GlobalPosition.DistanceTo(enemy.GlobalPosition):0.0} m, can {enemy.Health:0}, savuruş {match.Shots - count})");
                }
            }
            if (found) break;
        }
        Check(found, "denenecek ince duvar bulundu");
        thin.QueueFree();
        player.Scripted = still;

        // Oda sahibinin konuk için baktığı kurallar
        Check(Knife.Reaches(me, Knife.Spec, Vector3.Zero, new Vector3(2.2f * Soldier.Scale, 0f, 0f)) && !Knife.Reaches(me, Knife.Spec, Vector3.Zero, new Vector3(2.4f * Soldier.Scale, 0f, 0f)) && Knife.Reaches(me, Arsenal.Of(WeaponKind.Carbine), Vector3.Zero, new Vector3(50f, 0f, 0f)), "oda sahibi uzak bıçağı geri çevirir");
        Check(me.Carries(WeaponKind.Knife) && me.Carries(WeaponKind.Pistol) && me.Carries(me.Main.Kind) && !me.Carries(WeaponKind.Sniper), "üstünde olmayan silahın atışı sayılmaz");
        var sent = new Snapshot();
        sent.Shots.Add(new Snapshot.Shot(15, new Vector3(1f, 1f, 1f), new Vector3(2f, 1f, 1f), Vector3.Up, true, WeaponKind.Knife));
        sent.Shots.Add(new Snapshot.Shot(15, new Vector3(1f, 1f, 1f), new Vector3(2f, 1f, 1f), Vector3.Up, false, Arsenal.All[^1].Kind));
        Snapshot.Shot[] got = [.. Snapshot.Read(sent.Write()).Shots];
        Check(got[0] is { Shooter: 15, Kind: WeaponKind.Knife, HitWorld: true } && got[1] is { Shooter: 15, HitWorld: false } && got[1].Kind == Arsenal.All[^1].Kind, "atış paketi 16. askeri ve son silahı taşır");
    }

    // ---------------------------------------------------------------- Tabanca

    private async Task PistolFire(Match match, Soldier me, Soldier enemy, PlayerController player, SoldierCommand still)
    {
        SoldierCommand hand = still with { Slot = HeldSlot.Pistol };
        async Task<float> Shoot(float distance, float height)
        {
            me.Spawn(Open, still.Yaw);
            enemy.Spawn(Open + new Vector3(distance, 0f, 0f), -still.Yaw);
            player.Scripted = hand;
            await Ticks(110);
            Vector3 to = enemy.GlobalPosition + Vector3.Up * height * Soldier.Scale - me.EyePosition;
            SoldierCommand aim = hand with { Pitch = Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()), Yaw = Mathf.Atan2(-to.X, -to.Z) };
            player.Scripted = aim with { Fire = true };
            await Ticks(1);
            player.Scripted = aim;
            await Ticks(3);
            return enemy.Alive ? enemy.Health : 0f;
        }
        Near(await Shoot(8f, 1.1f), 70f, 0.6f, "tabanca yakında 30 hasar, nişansız da isabetli");
        Near(await Shoot(8f, 1.66f), 25f, 0.6f, "tabancada kafa vuruşu 2,5 kat");

        me.Spawn(Open, still.Yaw);
        enemy.Spawn(match.Map.SpawnsOf(Team.Red)[0], 0f);
        player.Scripted = hand;
        await Ticks(60);
        int shots = match.Shots;
        player.Scripted = hand with { Fire = true };
        await Ticks(120);
        Near(match.Shots - shots, 10f, 1.01f, "tetik basılıyken saniyede 5 atış");
        me.Sidearm.Refill();
        player.Scripted = hand;
        await Ticks(30);
        shots = match.Shots;
        for (int i = 0; i < 60; i++)
        {
            player.Scripted = hand with { Fire = i % 2 == 0 };
            await Ticks(1);
        }
        Near(match.Shots - shots, 6.5f, 1.01f, "hızlı basınca saniyede en çok 6-7 atış");
        player.Scripted = hand with { Reload = true };
        await Until(() => me.Sidearm.Reloading, 1f);
        player.Scripted = hand;
        int ticks = 0;
        for (; ticks < 200 && me.Sidearm.Reloading; ticks++) await Ticks(1);
        Near(ticks / 60f, 1.5f, 0.06f, "tabancanın şarjörü 1,5 saniyede değişir");
        Check(me.Sidearm.Magazine == 15 && me.Sidearm.Reserve < 45, $"tabancanın yedeği azalır ({me.Sidearm.Magazine}+{me.Sidearm.Reserve})");
        player.Scripted = still;
    }

    // ---------------------------------------------------------------- Tuşlar

    private async Task SlotKeys(Soldier me, PlayerController player)
    {
        foreach ((string action, Key key) in new[] { ("silah1", Key.Key1), ("silah2", Key.Key2), ("silah3", Key.Key3), ("silah4", Key.Key4), ("onceki", Key.Q), ("sec", Key.B) })
            Check(InputMap.HasAction(action) && InputMap.EventIsAction(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true }, action), $"{key} tuşu: {action}");
        Check(InputMap.HasAction("silah_ileri") && InputMap.HasAction("silah_geri"), "tekerlek yuva değiştirir");

        PlayerController.AlwaysListen = true;
        me.Spawn(Open, 0f);
        player.OnSpawn(0f);
        player.Scripted = null;
        async Task Hit(Key key)
        {
            foreach (bool down in new[] { true, false })
            {
                Tap(key, down);
                await Frames(2); // Tuş karede işlenir; yüklü bilgisayarda bir kareye birkaç fizik adımı düşer.
                await Ticks(3);
            }
        }
        await Ticks(5);
        await Hit(Key.Key2);
        bool two = me.Held == HeldSlot.Pistol;
        await Hit(Key.Key3);
        bool three = me.Held == HeldSlot.Knife;
        await Hit(Key.Q);
        Check(two && three && me.Held == HeldSlot.Pistol, $"2 tabanca, 3 bıçak, Q önceki ({two}, {three}, {me.Held})");
        await Hit(Key.Key1);
        await Hit(Key.Key4);
        Check(me.Held == HeldSlot.Bomb, "4 bomba");
        await Hit(Key.Key1);
        PlayerController.AlwaysListen = false;
        Check(me.Held == HeldSlot.Main, "1 ana silah");
    }

    // ---------------------------------------------------------------- Silah seçme ekranı

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>Tuşa basılmış gibi göstergeye iletir (penceresiz çalışmada fare yakalanamadığı için doğrudan).</summary>
    private async Task Strike(Hud hud, Key key)
    {
        hud._UnhandledInput(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        await Frames(3);
    }

    private Hud FindHud() => _main.FindChildren("*", "", true, false).OfType<Hud>().Last(h => !h.IsQueuedForDeletion());

    private async Task Choosing(Match match, Soldier me, Soldier enemy, PlayerController player, SoldierCommand still)
    {
        Hud hud = FindHud();
        GunPicker picker = hud.GetChildren().OfType<GunPicker>().First();
        WeaponKind before = GameSettings.Weapon;
        me.Spawn(Open, still.Yaw);
        player.Scripted = still;
        await Ticks(110);
        Check(!hud.Picking && !picker.Visible, "canlıyken silah seçme ekranı kapalı");

        // Öneriler: 40 metreden PARS'la vurulan, bu maçta karabinayla öldürmüş oyuncu
        enemy.Spawn(match.Map.SpawnsOf(Team.Red)[0], 0f);
        await Ticks(110);
        match.ApplyDamage(me, enemy, 999f, false, WeaponKind.Carbine);
        await Until(() => enemy.Alive && !enemy.Protected, 10f);
        enemy.GlobalPosition = me.GlobalPosition + new Vector3(0f, 0f, 40f);
        match.ApplyDamage(enemy, me, 999f, false, WeaponKind.Smg);
        await Ticks(3);
        for (int i = 0; i < 20 && !picker.Visible; i++) await Frames(1);
        Check(!me.Alive && hud.Picking && picker.Visible, "ölünce silah seçme ekranı kendiliğinden açılır");
        await Frames(3);
        GunTip[] tips = [.. picker.Tips];
        Check(tips.Length == 3 && tips[0].Kind == WeaponKind.Smg && tips[1].Kind == GunAdvice.Suited(40f) && tips[2].Kind == WeaponKind.Carbine, $"öneriler: {string.Join(", ", tips.Select(t => $"{Arsenal.Of(t.Kind).Name} ({t.Reason})"))}");
        Check(tips.Select(t => t.Kind).Distinct().Count() == tips.Length && tips.All(t => Arsenal.Of(t.Kind).Main && t.Reason.Length > 0), "öneriler farklı, seçilebilir ve nedenli");
        Check(picker.Cards.Count == Arsenal.Mains.Count + Arsenal.Pistols.Count + Looks.Knives.Count, $"her silahın ve bıçağın bir kartı var ({picker.Cards.Count})");
        Check(picker.Cards.Count(c => c.ButtonPressed) == 3 && picker.CardOf(GameSettings.Weapon) is { ButtonPressed: true, Visible: true } && picker.CardOf(GameSettings.Pistol).ButtonPressed, "seçili silah, tabanca ve bıçak işaretli; ana silahın türü açık");
        Inside(hud, "silah seçme ekranı");

        Button tip = picker.FindChildren("*", "Button", true, false).Cast<Button>().First(b => !picker.Cards.Contains(b) && b.Text == Arsenal.Of(WeaponKind.Smg).Name);
        tip.EmitSignal(BaseButton.SignalName.Pressed);
        await Ticks(2);
        Check(GameSettings.Weapon == WeaponKind.Smg && hud.Picking && me.Main.Kind == before && picker.CardOf(WeaponKind.Smg).ButtonPressed, "ölüyken önerilen silah seçilir, ekran açık kalır");
        float wait = match.RespawnLeft(me);
        Check(wait > 0f && wait <= match.RespawnTime, $"seçmek doğmayı geciktirmez ({wait:0.0} sn kaldı)");
        await Until(() => me.Alive, 8f);
        await Frames(3);
        Check(me.Alive && me.Weapon.Kind == WeaponKind.Smg && me.Held == HeldSlot.Main, "seçilen silahla doğulur");
        Check(!hud.Picking && !picker.Visible && picker.Tips.Count == 0, "doğunca ekran kendiliğinden kapanır");

        Check(match.CanSwapWeapon(me), "doğuş bölgesinde silah değişebilir");
        await Strike(hud, Key.B);
        Check(hud.Picking && picker.Visible && !GetTree().Paused, "doğuş bölgesinde B seçme ekranını açar, oyun durmaz");
        picker.CardOf(WeaponKind.Sniper).EmitSignal(BaseButton.SignalName.Pressed);
        await Ticks(3);
        Check(me.Main.Kind == WeaponKind.Sniper && !hud.Picking, "seçince silah hemen gelir ve ekran kapanır");

        me.Spawn(Field, still.Yaw);
        await Ticks(3);
        Check(!match.CanSwapWeapon(me), "sahada silah değişmez");
        await Strike(hud, Key.B);
        Check(hud.Picking && picker.Visible, "sahada da B açar");
        Check(picker.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && l.Text == Words.Of("YENİDEN DOĞUNCA")), "sahada \"yeniden doğunca\" yazar");
        await Strike(hud, Key.Escape);
        Check(!hud.Picking && !GetTree().Paused, "Esc yalnız seçme ekranını kapatır");
        await Strike(hud, Key.B);
        picker.CardOf(WeaponKind.Carbine).EmitSignal(BaseButton.SignalName.Pressed);
        await Ticks(3);
        Check(me.Main.Kind == WeaponKind.Sniper && GameSettings.Weapon == WeaponKind.Carbine && !hud.Picking, "sahada seçilen silah elde değişmez");
        await Until(() => !me.Protected, 5f);
        match.ApplyDamage(me, me, 999f, false);
        await Until(() => !me.Alive, 3f);
        Check(match.Advice.Tips().All(x => x.Reason != Words.Of("SENİ BU VURDU")), "kendi kendine ölünce vuran silah önerilmez");
        await Until(() => me.Alive, 8f);
        Check(me.Main.Kind == WeaponKind.Carbine, "sahada seçilen silah sonraki doğuşta elde");
        match.ChooseWeapon(WeaponKind.Knife);
        match.ChooseWeapon((WeaponKind)200);
        Check(GameSettings.Weapon == WeaponKind.Carbine && GameSettings.Pistol == WeaponKind.Pistol && me.Main.Kind == WeaponKind.Carbine, "bıçak ya da olmayan silah ana silah olamaz");
        await SixCards(hud);

        // Konuğun seçimi ve bıçağı: oda sahibinin denetimleri (tek kopyada, 1 numaralı bağlantı yerine)
        me.Spawn(Field, still.Yaw);
        int refused = match.RejectedChoices;
        static byte[] Gear(int main) => [(byte)main, 0, (byte)WeaponKind.Kuzgun, 0, (byte)Looks.Knives[^1]];
        Check(!match.RemoteChoice(1, Gear(99)) && !match.RemoteChoice(1, []) && !match.RemoteChoice(1, Gear((int)WeaponKind.Pistol)) && !match.RemoteChoice(1, Gear((int)WeaponKind.Knife)) && match.RejectedChoices == refused + 4, "tanınmayan ya da ana olmayan seçim reddedilir");
        Check(match.RemoteChoice(1, Gear((int)WeaponKind.Sniper)) && match.ChoiceOf(me) is { Main: WeaponKind.Sniper, Pistol: WeaponKind.Kuzgun, Blade: var blade } && blade == (byte)Looks.Knives[^1] && me.Main.Kind == WeaponKind.Carbine && me.Sidearm.Kind == WeaponKind.Pistol, "sahadaki konuğun seçimi saklanır, silahları değişmez");
        Check(!match.RemoteChoice(77, Gear(0)), "maçta olmayanın seçimi sayılmaz");
        await HostKnife(match, me, enemy, player, still);
        GameSettings.Weapon = before;
        me.Main.Equip(before);
    }

    /// <summary>Bütün silahların göründüğü ekran harita, silah listesi, can göstergesi ve ölüm yazısıyla üst üste gelmez.</summary>
    private async Task SixCards(Hud hud)
    {
        var six = new GunPicker();
        hud.AddChild(six);
        six.Advise([new GunTip(WeaponKind.Smg, Words.Of("SENİ BU VURDU")), new GunTip(WeaponKind.Sniper, Words.Of("UZAK MESAFE")), new GunTip(WeaponKind.Carbine, Words.Of("EN ÇOK İŞİNE YARAYAN"))]);
        six.Toggle(true);
        six.Display(true, false);
        await Frames(3);
        Rect2 box = six.GetGlobalRect();
        Vector2 screen = six.GetViewportRect().Size;
        Check(six.GetViewportRect().Encloses(box) && box.Position.Y > screen.Y * 0.5f, $"seçme ekranı üç öneriyle ekrana sığar ({box.Position.X:0}-{box.End.X:0}, {box.Position.Y:0}-{box.End.Y:0} / {screen})");
        foreach (Control other in hud.FindChildren("*", "Control", true, false).OfType<Control>().Where(c => c is Minimap or Vitals or WeaponList or Notice))
            Check(!other.GetGlobalRect().Intersects(box), $"seçme ekranı {other.GetType().Name} ile üst üste değil {other.GetGlobalRect()}");
        Inside(six, "bütün kartlar");
        six.QueueFree();
        await Frames(2);
    }

    private async Task HostKnife(Match match, Soldier me, Soldier enemy, PlayerController player, SoldierCommand still)
    {
        // Konuğun bildirdiği vuruşu oda sahibi kendi bildikleriyle denetler.
        async Task<float> Report(float distance, float facing, bool back, int times = 1, WeaponKind kind = WeaponKind.Knife, KnifeLook look = KnifeLook.Klasik)
        {
            me.Spawn(Open, still.Yaw);
            me.KnifeLook = look; // Doğan asker seçtiği bıçağı taşır.
            enemy.Spawn(Open + new Vector3(distance, 0f, 0f), facing);
            player.Scripted = still with { Slot = HeldSlot.Knife };
            await Ticks(150);
            enemy.Cmd = new SoldierCommand { Yaw = facing };
            Vector3 from = me.EyePosition, to = enemy.ChestPosition + new Vector3(-0.3f, 0f, 0f);
            for (int i = 0; i < times; i++) match.RemoteShot(1, from, to, Vector3.Left, false, enemy.Id, back, kind);
            return enemy.Alive ? enemy.Health : 0f;
        }
        int rejected = match.RejectedShots;
        Near(await Report(1.4f, -still.Yaw, false), 45f, 0.1f, "konuğun bıçağı kabul edilir");
        Near(await Report(1.4f, -still.Yaw, true), 45f, 0.1f, "yüzü dönük rakibe arkadan vuruş sayılmaz");
        Check(match.RejectedShots == rejected, "geçerli bıçak geri çevrilmez");
        Near(await Report(4f, -still.Yaw, false), 100f, 0.1f, "uzaktan bildirilen bıçak geri çevrilir");
        Check(match.RejectedShots == rejected + 1, "geri çevrilen vuruş sayılır");
        // Tokatta kararı oda sahibi verir: konuk "arkadan" demese de önden öldürür, uzaktan bildirilen yine sayılmaz.
        rejected = match.RejectedShots;
        Near(await Report(1.4f, -still.Yaw, false, look: KnifeLook.Tokat), 0f, 0.1f, "konuğun tokadı önden öldürür");
        await Until(() => enemy.Alive, 8f);
        Near(await Report(4f, -still.Yaw, true, look: KnifeLook.Tokat), 100f, 0.1f, "uzaktan bildirilen tokat geri çevrilir");
        Check(match.RejectedShots == rejected + 1, "geri çevrilen yalnız uzaktaki tokattır");
        // Konukta ölüm mesajı savuruştan önce gelirse gövde yine elin gittiği yana devrilir.
        await Until(() => enemy.Alive, 8f);
        enemy.Cmd = new SoldierCommand { Yaw = still.Yaw, Slot = HeldSlot.Knife };
        await Ticks(60);
        enemy.Model.Fire();
        bool side = enemy.Model.FromRight, shown = enemy.Model.HandFromRight == side;
        await Ticks(40);
        bool ahead = enemy.Model.HandFromRight;
        enemy.Model.Fire();
        Check(shown && ahead != side && ahead == enemy.Model.FromRight, "tokadın yanı, savuruş ölümden önce de sonra da görünse aynı");
        rejected = match.RejectedShots;
        int shots = match.Shots;
        await Report(1.4f, match.Soldiers[0] == me ? -still.Yaw : 0f, false, 12);
        Check(match.Shots - shots <= 3 && match.RejectedShots - rejected >= 9, $"hızlı bıçak geri çevrilir (12 bildirimden {match.Shots - shots} kabul)");
        await Until(() => enemy.Alive, 8f);
        await Ticks(400); // Bekleyen doğuş bitsin.
        rejected = match.RejectedShots;
        await Report(8f, -still.Yaw, false, 1, WeaponKind.Sniper);
        Check(match.RejectedShots == rejected + 1 && enemy.Health >= 100f, "üstünde olmayan silahın atışı geri çevrilir");
        player.Scripted = still;

        var sent = new Snapshot { Time = 1d };
        sent.Soldiers.Add(new Snapshot.Entry(3, true, 80, new SoldierState { Weapon = WeaponKind.Knife }));
        foreach (WeaponSpec gun in Arsenal.All.Take(Snapshot.MaxShots)) sent.Shots.Add(new Snapshot.Shot(15, Vector3.One, Vector3.One * 2f, Vector3.Up, gun.Kind == WeaponKind.Knife, gun.Kind));
        Snapshot got = Snapshot.Read(sent.Write());
        Check(got.Soldiers[0].State.Weapon == WeaponKind.Knife && got.Shots.Select(s => (s.Shooter, s.Kind, s.HitWorld)).SequenceEqual(sent.Shots.Select(s => (s.Shooter, s.Kind, s.HitWorld))), "paket eldeki silahı, atanı ve atış türünü bozmadan taşır");
    }

    /// <summary>B üç türde de maçın her anında açılıp kapanır; ilk doğuşta kısa ipucu görünür.</summary>
    private async Task EveryMode()
    {
        foreach (GameMode mode in System.Enum.GetValues<GameMode>())
        {
            _main.ShowMenu();
            await Ticks(5);
            Match match = _main.StartMatch(new MatchSettings { TeamSize = 2, Mode = mode }, captureMouse: false);
            Silence(match);
            await Ticks(3);
            await Frames(3);
            Hud hud = FindHud();
            string name = match.Settings.ModeName;
            KeyHint hint = hud.GetChildren().OfType<KeyHint>().First();
            bool Says(string text) => hint.Visible && hint.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.Text == Words.Of(text));
            if (match.LocalSoldier!.Skill.Usable) // Yetenekler açıkken aynı yerde önce yetenek yazısı durur, B ipucu onun ardından gelir.
            {
                Check(Says(SkillTable.FirstLife), $"{name}: ilk doğuşta önce yetenek yazısı var");
                SpeedUp(4);
                await Until(() => Says("SİLAH SEÇ"), 20f);
                SpeedUp(1);
            }
            Check(Says("SİLAH SEÇ"), $"{name}: ilk doğuşta B ipucu var");
            async Task Both(string when)
            {
                await Strike(hud, Key.B);
                bool open = hud.Picking && !GetTree().Paused;
                await Strike(hud, Key.B);
                Check(open && !hud.Picking, $"{name}: B {when} açıp kapatır");
            }
            await Both("ısınmada");
            await Until(() => !match.Frozen, 6f);
            Soldier me = match.LocalSoldier!;
            match.Teleport(me, Field, 0f);
            await Ticks(60);
            if (mode == GameMode.Deathmatch) Check(match.CanSwapWeapon(me), $"{name}: doğunca silah hemen değişir");
            await Both("sahada");
            await Ticks(600);
            await Frames(3);
            Check(!match.CanSwapWeapon(me) && !(hint.Visible && hint.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.Text == Words.Of("SİLAH SEÇ"))), $"{name}: ipucu kalkar, silah artık sonraki doğuşta gelir");
        }
    }

    // ---------------------------------------------------------------- Öbür askerlerin elleri

    private async Task Grips(Match match, Soldier me, Soldier enemy, PlayerController player, SoldierCommand still)
    {
        me.Spawn(Open, still.Yaw);
        player.Scripted = still;
        foreach (WeaponSpec gun in Arsenal.All)
        foreach (float pitch in new[] { 0f, -0.7f, 0.7f })
        {
            HeldSlot slot = Give(enemy, gun.Kind);
            enemy.Spawn(Open + new Vector3(8f, 0f, 0f), -still.Yaw);
            if (gun.Main) enemy.Main.Equip(gun.Kind);
            enemy.Cmd = new SoldierCommand { Yaw = -still.Yaw, Pitch = pitch, Slot = slot, Aim = true };
            await Ticks(80);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var fit = enemy.Model.Fit();
            Vector3 tip = fit.Gun * GunModel.Of(gun.Kind).PropMuzzle;
            GD.Print($"  {gun.Name,-12} bakış {pitch,4:0.0}: sağ el {fit.Right * 1000f:0} mm, sol el {fit.Left * 1000f:0} mm, göz {fit.Eye * 1000f:0} mm, ucu {tip}");
            if (gun.Main) continue;
            Check(fit.Right < 0.015f && fit.Left < 0.015f, $"{gun.Name}: eller yerine yetişir (bakış {pitch:0.0})");
        }

        // Savuruş: el bıçaktan ayrılmaz, uç öne uzanır.
        enemy.Cmd = new SoldierCommand { Yaw = -still.Yaw, Slot = HeldSlot.Knife };
        await Ticks(60);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GunModel knife = GunModel.Of(WeaponKind.Knife);
        float rest = (enemy.Model.Fit().Gun * knife.PropMuzzle).Z, ahead = rest, off = 0f, left = 10f, right = -10f;
        enemy.Model.Fire();
        for (int i = 0; i < 40; i++)
        {
            await Ticks(1);
            var fit = enemy.Model.Fit();
            Vector3 tip = fit.Gun * knife.PropMuzzle;
            (ahead, off, left, right) = (Mathf.Min(ahead, tip.Z), Mathf.Max(off, fit.Right), Mathf.Min(left, tip.X), Mathf.Max(right, tip.X));
        }
        Check(off < 0.03f && ahead < rest - 0.12f && right - left > 0.2f, $"savuruşta el bıçaktan ayrılmaz ({off * 1000f:0} mm), uç {(rest - ahead) * 100f:0} cm öne, {(right - left) * 100f:0} cm yana gider");
        enemy.Cmd = default;
    }

    // ---------------------------------------------------------------- Botlar

    private async Task BotSlots(Match match, Soldier me, Soldier enemy, PlayerController player, SoldierCommand still)
    {
        BotController bot = enemy.GetChildren().OfType<BotController>().First();
        async Task<(bool Pistol, bool Knife, bool Hurt)> Fight(float distance, bool pistol)
        {
            bool sidearm = false, blade = false, hurt = false;
            for (int round = 0; round < 6 && !(pistol ? sidearm : blade && hurt); round++)
            {
                me.Spawn(Open, still.Yaw);
                match.Teleport(enemy, Open + new Vector3(distance, 0f, 0f), -still.Yaw); // Botun bakışı da döner.
                player.Scripted = still;
                await Ticks(100);
                enemy.Main.Load(0, 0);
                bot.SetPhysicsProcess(true);
                for (int i = 0; i < 240 && me.Alive; i++)
                {
                    await Ticks(1);
                    enemy.Main.Load(0, 90);
                    sidearm |= enemy.Held == HeldSlot.Pistol;
                    blade |= enemy.Held == HeldSlot.Knife;
                    hurt |= enemy.Held == HeldSlot.Knife && me.Health < 100f;
                }
                bot.SetPhysicsProcess(false);
            }
            return (sidearm, blade, hurt);
        }
        match.SetDifficulty(Difficulty.Hard);
        var far = await Fight(9f, true);
        Check(far.Pistol, "ana silahı boşalan bot tabancaya geçer");
        var near = await Fight(1.7f, false);
        Check(near.Knife && near.Hurt, "dibindeki rakibe bot bıçak savurur");
        enemy.Main.Refill();
        me.Spawn(Open, still.Yaw);
        match.Teleport(enemy, Open + new Vector3(9f, 0f, 0f), -still.Yaw);
        bot.SetPhysicsProcess(true);
        await Ticks(30);
        Check(enemy.Held == HeldSlot.Main, "şarjörü dolu bot ana silahını kullanır");
        bot.SetPhysicsProcess(false);
    }
}
