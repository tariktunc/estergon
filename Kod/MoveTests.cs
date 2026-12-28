using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>Sessiz ilerleme, eğilerek zıplama ve alçak tavanlar; --test=kurallar içinde koşar.</summary>
public partial class Tests
{
    private async Task Moving(Match match)
    {
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        const float east = -Mathf.Pi / 2f;
        var idle = new SoldierCommand { Yaw = east };
        SoldierCommand ahead = idle with { Move = new Vector2(0f, -1f) }, low = idle with { Crouch = true };

        // Kapalı yer haritada yok: şehrin üstüne düz bir zemin konur, tavan ona göre asılır.
        var world = new StaticBody3D { CollisionLayer = Layers.World, Position = new Vector3(0f, 80f, 0f) };
        void Box(Vector3 middle, Vector3 size) => world.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = size }, Position = middle });
        Box(new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 30f));
        const float gap = 1.8f; // Eğilen (1,50 m) sığar, ayaktaki (2,16 m) sığmaz.
        Box(new Vector3(2f, gap + 0.5f, 0f), new Vector3(4f, 1f, 6f)); // 0 ile 4 m arası
        const float slit = 1.3f; // Eğilen de sığmaz.
        Box(new Vector3(12f, slit + 1.5f, 0f), new Vector3(4f, 3f, 30f)); // 10 ile 14 m arası
        match.AddChild(world);

        async Task Put(float x)
        {
            me.Spawn(new Vector3(x, 80.05f, 0f), east);
            player.OnSpawn(east);
            player.Scripted = idle;
            await Ticks(20);
        }
        async Task<(float Peak, bool Low)> Fly(SoldierCommand cmd, int ticks = 60)
        {
            float ground = me.GlobalPosition.Y, peak = ground;
            bool crouched = true;
            player.Scripted = cmd with { Jump = true };
            await Ticks(2);
            player.Scripted = cmd;
            for (int i = 0; i < ticks; i++)
            {
                await Ticks(1);
                peak = Mathf.Max(peak, me.GlobalPosition.Y);
                crouched &= me.EyeHeight < Soldier.CrouchHeight - Soldier.EyeDrop + 0.01f;
            }
            return (peak - ground, crouched);
        }

        // Tuşa basmadan her yöne tam hızla gidilir; ateş ve şarjör yavaşlatmaz.
        foreach ((string what, SoldierCommand cmd) in new[]
        {
            ("geriye", idle with { Move = new Vector2(0f, 1f) }), ("yana", idle with { Move = new Vector2(1f, 0f) }), ("çapraz", idle with { Move = new Vector2(0.7071f, -0.7071f) }),
            ("ateş ederken", ahead with { Fire = true }), ("şarjör değiştirirken", ahead with { Reload = true }),
        })
        {
            await Put(-14f);
            int full = me.Weapon.Magazine;
            if (cmd.Reload) me.Weapon.Load(5, 30);
            player.Scripted = cmd;
            await Ticks(40);
            Near(me.HorizontalSpeed, 7.8f, 0.1f, $"{what} hız");
            if (cmd.Fire) Check(me.Weapon.Magazine < full, "tam hızda ateş edilir");
            if (cmd.Reload) Check(me.Reloading, "tam hızda şarjör değişir");
        }

        // Kayma tam hızda başlar, sessiz ilerlerken başlamaz.
        await Put(-20f);
        player.Scripted = ahead with { Silent = true };
        await Ticks(20);
        player.Scripted = ahead with { Silent = true, Slide = true };
        await Ticks(5);
        Check(!me.Sliding, "sessiz ilerlerken kayılmaz");
        player.Scripted = ahead;
        await Ticks(30);
        player.Scripted = ahead with { Slide = true };
        await Ticks(5);
        Check(me.Sliding, "tam hızda giderken kayılır");

        // Koşarken Shift'e basan yavaşlayana dek sessiz sayılmaz.
        await Put(-20f);
        player.Scripted = ahead;
        await Ticks(20);
        Check(!me.Silent && me.HorizontalSpeed > 7.7f, "tuşsuz giden sessiz değil");
        player.Scripted = ahead with { Silent = true };
        await Ticks(1);
        Check(!me.Silent, "hızlıyken Shift'e basmak adımı hemen susturmaz");
        await Ticks(8);
        Check(me.Silent, "yavaşlayınca sessizleşir");

        await Taps(match);

        // Eğilerek zıplama
        await Put(-20f);
        (float stood, bool _) = await Fly(idle);
        await Put(-20f);
        player.Scripted = low;
        await Ticks(30);
        (float crouching, bool stayed) = await Fly(low);
        Near(crouching, stood, 0.03f, "eğilerek de ayaktaki kadar yükseğe zıplanır (m)");
        Check(stayed && me.IsOnFloor(), "havada ve inince eğik kalır");
        player.Scripted = idle;
        await Ticks(30);
        Near(me.EyeHeight, Soldier.StandHeight - Soldier.EyeDrop, 0.01f, "tuş bırakılınca ayağa kalkar");

        // Koşarken eğilip art arda zıplayan hızını koruyamaz.
        await Put(-26f);
        player.Scripted = ahead;
        await Ticks(30);
        player.Scripted = ahead with { Crouch = true, Jump = true };
        await Ticks(120);
        Check(me.Crouching && me.HorizontalSpeed < Soldier.CrouchSpeed * Soldier.HopLimit + 0.05f, $"eğik art arda zıplayan yavaşlar ({me.HorizontalSpeed:0.0} m/sn)");

        // Ağdan giden bilgi: sessizlik bildirilir; eğilip Shift'e basan kayıyor sanılmaz.
        byte Sent() => me.Capture().Flags;
        await Put(-20f);
        player.Scripted = ahead with { Silent = true };
        await Ticks(30);
        Check((Sent() & (SoldierState.SilentBit | SoldierState.CrouchBit)) == SoldierState.SilentBit, "sessiz ilerleyen ötekilere sessiz bildirilir");
        player.Scripted = ahead with { Silent = true, Crouch = true };
        await Ticks(40);
        Check((Sent() & (SoldierState.SilentBit | SoldierState.CrouchBit)) == SoldierState.CrouchBit, "eğilip Shift'e basan kayıyor diye bildirilmez");

        // Alçak tavan: ayakta geçilmez, eğilerek geçilir; altında ayağa kalkılmaz, zıplayan tavandan geçmez.
        await Put(-3f);
        player.Scripted = ahead with { Jump = true };
        await Ticks(90);
        Check(me.GlobalPosition.X < 0.1f, $"alçak tavanın altına ayakta girilmez ({me.GlobalPosition.X:0.0} m)");
        await Put(-3f);
        player.Scripted = low with { Move = new Vector2(0f, -1f) };
        await Until(() => me.GlobalPosition.X > 2f, 3f);
        Check(me.GlobalPosition.X > 1.9f, "alçak tavanın altına eğilerek girilir");
        player.Scripted = idle;
        await Ticks(40);
        Check(me.Crouching, "tavanın altında tuş bırakılınca eğik kalır");
        (float bump, bool _) = await Fly(low);
        Check(bump < gap - Soldier.CrouchHeight + 0.05f && me.Crouching && me.IsOnFloor(), $"tavanın altında zıplayan başını çarpar, geçmez ({bump:0.00} m)");
        player.Scripted = ahead;
        await Ticks(60);
        Check(me.GlobalPosition.X > 5f && !me.Crouching, $"altından çıkan kendiliğinden ayağa kalkar ({me.GlobalPosition.X:0.0} m)");

        // Gövdesinin yarısı tavanın altındayken de kalkamaz: gözü dışarıda, omzu içeridedir.
        await Put(-3f);
        player.Scripted = low with { Move = new Vector2(0f, -1f) };
        await Until(() => me.GlobalPosition.X > -0.35f, 3f);
        player.Scripted = low;
        await Ticks(20);
        Check(me.GlobalPosition.X is > -0.4f and < 0f, $"tavanın kenarında durdu ({me.GlobalPosition.X:0.00} m)");
        Vector3 edge = me.GlobalPosition;
        player.Scripted = idle;
        await Ticks(40);
        Check(me.GlobalPosition.DistanceTo(edge) < 0.05f, $"tavanın kenarında kalkmaya çalışan itilmez ({me.GlobalPosition.DistanceTo(edge) * 100f:0} cm)");
        player.Scripted = idle with { Move = new Vector2(0f, 1f) };
        await Ticks(40);
        Check(me.GlobalPosition.X < -1.5f && !me.Crouching, "kenardan çekilince ayağa kalkar, takılmaz");

        // Eğilenin de sığmadığı aralıktan zıplayarak geçilmez.
        await Put(7f);
        player.Scripted = low with { Move = new Vector2(0f, -1f), Jump = true };
        await Ticks(150);
        Check(me.GlobalPosition.X < 10.1f, $"eğilenin sığmadığı aralıktan geçilmez ({me.GlobalPosition.X:0.0} m)");

        me.Spawn(Open, east);
        player.OnSpawn(east);
        player.Scripted = idle;
        world.QueueFree();
        await Ticks(3);
    }

    /// <summary>Shift'e kısa kısa basmak ses kazandırmaz: rakibin adımı, tuşsuz koşarkenki kadar duyulur. Moving'in düz zemininde, uzun kenar boyunca gidip gelir.</summary>
    private async Task Taps(Match match)
    {
        Soldier foe = match.Soldiers.First(s => !s.IsLocal);
        int heard = 0;
        void Step(Soldier who, AudioStream sound) { if (who == foe && Sounds.Steps.Any(takes => takes.Contains(sound))) heard++; }
        const float east = -Mathf.Pi / 2f;
        // Rakibin duyulan adımı, 10 metrede. Zeminin bir ucundan öbürüne, tavanların yanından geçer.
        async Task<(float Steps, float Speed)> Walk(Func<int, SoldierCommand> order)
        {
            foe.Spawn(new Vector3(-28f, 80.05f, 10f), east);
            foe.Cmd = new SoldierCommand { Yaw = east };
            await Ticks(20);
            float way = 0f;
            heard = 0;
            int tick = 0;
            for (; tick < 260 && foe.GlobalPosition.X < 9f; tick++)
            {
                foe.Cmd = order(tick) with { Yaw = east, Move = new Vector2(0f, -1f) };
                await Ticks(1);
                way += foe.HorizontalSpeed / 60f;
            }
            return (heard / way * 10f, way / tick * 60f);
        }

        match.Effects.Sounded += Step;
        (float plain, float full) = await Walk(_ => default);
        Check(plain > 3f, $"tuşsuz koşan rakip 10 m'de {plain:0.0} adım duyulur ({full:0.0} m/sn)");
        foreach ((int on, int period) in new[] { (5, 18), (5, 19), (5, 20), (7, 20), (3, 14), (9, 24) })
        {
            (float steps, float speed) = await Walk(i => new SoldierCommand { Silent = i % period < on });
            Check(steps > plain * 0.75f, $"her {period} adımda {on} adım Shift'e basan da duyulur (10 m'de {steps:0.0}, {speed:0.0} m/sn)");
        }
        (float held, float slow) = await Walk(_ => new SoldierCommand { Silent = true });
        Check(held == 0f, $"Shift'i basılı tutan duyulmaz (10 m'de {held:0.0}, {slow:0.0} m/sn)");
        // Koşarken Shift'e basıp tutan: başladığı adım duyulur, sonrası susar.
        int before = 0;
        await Walk(i => new SoldierCommand { Silent = i >= 60 && (i > 60 || Mark()) });
        bool Mark() { before = heard; return true; }
        Check(heard - before <= 1, $"koşarken Shift'e basıp tutanın en çok bir adımı daha duyulur ({heard - before})");
        match.Effects.Sounded -= Step;
        foe.Spawn(match.Map.SpawnsOf(Team.Red)[0], 0f);
        foe.Cmd = default;
    }
}
