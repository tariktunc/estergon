using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Yetenekler her silahla: silah iner ve yerine döner, ışın keskisi çekilir ve silah mermisiyle geri gelir.
///   -- --test=yeteneksilah                          seçilebilen bütün ana silahlar ve tabancalar
///   -- --test=yeteneksilah --klasor=C:/...          her silahtan bir de resim: karşıdaki asker yetenek yaparken (pencere ister)
/// </summary>
public partial class Tests
{
    private async Task SkillsWithGuns()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        if (folder == "") SpeedUp(4);
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1, TimeLimit = 36000f }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!, foe = match.Soldiers.First(s => s != me);
        PlayerController player = match.Player!;
        await Until(() => !match.Frozen, 10f);
        const float yaw = -Mathf.Pi / 2f;
        Vector3 ahead = new(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
        List<string> gone = [], stuck = [], blade = [], lost = [], outside = [];
        WeaponSpec[] guns = [.. Arsenal.Mains, .. Arsenal.Pistols];
        bool InView(WeaponKind kind) => player.View.FindChildren("*", "AnimationPlayer", true, false).Select(n => n.GetParent()).OfType<Node3D>().Any(n => n.IsVisibleInTree() && n.Name == kind.ToString());
        Vector3 Place() => player.Camera.GlobalTransform.AffineInverse() * Shown(player).GlobalPosition;
        foreach (WeaponSpec gun in guns)
        {
            // Silah iner, yerine döner
            await Wear(match, me, CharacterKind.Ceri, Open, yaw);
            var still = new SoldierCommand { Yaw = yaw, Slot = Give(me, gun.Kind) };
            player.Scripted = still;
            me.Skill.Fill(charge: 100f, rested: true);
            ulong asked = Time.GetTicksMsec();
            while (!InView(gun.Kind) && Time.GetTicksMsec() - asked < 10_000) await Ticks(1); // Dosyası arka planda yüklenir.
            await Seconds(1.6f);
            Vector3 rest = Place();
            player.Scripted = still with { Skill1 = true };
            await Ticks(2);
            player.Scripted = still;
            await Seconds(0.35f);
            float down = rest.Y - Place().Y;
            await Seconds(2.6f);
            float off = Place().DistanceTo(rest);
            if (down < 0.05f) stuck.Add($"{gun.Name} {down * 100f:0.0} cm indi");
            if (off > 0.006f || me.Weapon.Kind != gun.Kind || !InView(gun.Kind)) gone.Add($"{gun.Name} {off * 1000f:0} mm");

            // Keski çekilir; silah seçilince aynı mermiyle döner
            await Wear(match, me, CharacterKind.Barlas, Open, yaw);
            still.Slot = Give(me, gun.Kind);
            player.Scripted = still;
            me.Skill.Fill(rested: true);
            await Seconds(1.2f);
            me.Weapon.Load(gun.MagazineSize - 1, gun.StartReserve - 1);
            player.Scripted = still with { Skill1 = true };
            await Ticks(2);
            player.Scripted = new SoldierCommand { Yaw = yaw, Slot = HeldSlot.Knife };
            await Seconds(0.9f);
            if (me.Weapon.Kind != WeaponKind.Cutter || !InView(WeaponKind.Cutter) || InView(gun.Kind) || me.Model.Gun != WeaponKind.Cutter) blade.Add(gun.Name);
            player.Scripted = still;
            await Seconds(1.6f);
            if (me.Weapon.Kind != gun.Kind || !InView(gun.Kind) || me.Skill.Active(SkillSlot.One) || me.Weapon.Magazine != gun.MagazineSize - 1 || me.Weapon.Reserve != gun.StartReserve - 1 || me.Model.Gun != gun.Kind)
                lost.Add($"{gun.Name} ({me.Weapon.Spec.Name} {me.Weapon.Magazine}/{me.Weapon.Reserve})");

            // Karşıdaki asker
            foe.Cmd = default;
            await Wear(match, foe, CharacterKind.Ceri, Open + ahead * 2.6f, yaw + Mathf.Pi * 0.75f);
            HeldSlot slot = Give(foe, gun.Kind);
            foe.Cmd = new SoldierCommand { Yaw = yaw + Mathf.Pi * 0.75f, Slot = slot };
            foe.Skill.Fill(rested: true);
            await Seconds(folder == "" ? 0.5f : 1.2f);
            if (folder != "") await Shoot(folder, $"{gun.Kind}-once");
            foe.Cmd = foe.Cmd with { Skill1 = true };
            await Ticks(2);
            foe.Cmd = foe.Cmd with { Skill1 = false };
            await Seconds(0.35f);
            if (!foe.Skill.Lowered || foe.Model.Gun != gun.Kind) outside.Add(gun.Name);
            if (folder != "") await Shoot(folder, $"{gun.Kind}-yetenek");
        }
        void Every(List<string> bad, string what) => Check(bad.Count == 0, $"{guns.Length} silah: {what}" + (bad.Count == 0 ? "" : $"; olmayan: {string.Join(", ", bad)}"));
        Every(stuck, "yetenek yaparken iner");
        Every(gone, "yetenekten sonra aynı yerine döner");
        Every(blade, "IŞIN KESKİSİ onun yerine ele gelir");
        Every(lost, "keski bırakılınca aynı mermiyle ele döner");
        Every(outside, "karşıdan bakınca da yetenek yapanın elindedir");
    }
}
