using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Kapmaca göstergelerinin ve silah seçiminin resimli denemesi:
///   -- --test=gosterge --klasor=C:/...     (başka boy için --ekran=2560x1080; iki dilde koşar)
/// </summary>
public partial class Tests
{
    private async Task HudStates()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        const float south = 180f;
        GameSettings.Weapon = WeaponKind.Carbine;
        Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Conquest, TeamSize = 4 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, mate = match.Soldiers[1], foe = match.Soldiers[4], foe2 = match.Soldiers[5];
        PlayerController player = match.Player!;
        Silence(match);
        Control hud = _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single();
        Zone a = match.Zones[0], b = match.Zones[1], c = match.Zones[^1], lost = c == b ? a : b; // İki bölgede c ile b aynıdır, kaybedilen A olur.
        // Haritanın bu noktaya en yakın yürünen yeri; küçük haritada dışarıda ya da duvarın içinde kalmasın.
        Vector3 Ground(float x, float z) => NavigationServer3D.MapGetClosestPoint(match.Map.NavigationMap, new Vector3(x, 0f, z)) + Vector3.Up * 0.05f;
        Vector3 field = Field;

        async Task Stand(Vector3 position, float yaw, SoldierCommand cmd = default, float wait = 0.5f)
        {
            match.Teleport(me, position, Mathf.DegToRad(yaw));
            player.Scripted = cmd with { Yaw = Mathf.DegToRad(yaw) };
            await Seconds(wait);
        }
        static void Set(Zone zone, Team? owner, float progress) => (zone.Owner, zone.Progress) = (owner, progress);
        async Task Look(string name, params string[] words)
        {
            Label[] labels = [.. hud.FindChildren("*", "Label", true, false).Cast<Label>().Where(l => l.IsVisibleInTree() && l.Text.Length > 0)];
            foreach (string word in words) Check(labels.Any(l => l.Text.Contains(word)), $"{name}: \"{word}\" ekranda");
            Inside(hud, name);
            await Shoot(folder, name);
        }

        await Seconds(1.2f);
        await Look("g01-mac-oncesi", Words.Of(match.Settings.KillsScore ? "Bölge tut, rakibi vur, {0} puana ulaş" : "Bölgeleri ele geçir, {0} puana ulaş", 200), Names.Carbine, Names.Pistol, Words.Of("BIÇAK"), Words.Of("BOMBA"), Words.Of("HEDEF {0} PUAN", 200));
        await Until(() => !match.Frozen, 5f);
        SpeedUp(30);
        Set(a, Team.Blue, 1f);
        Set(b, Team.Red, -1f);
        await Ticks(60 * 74);
        Set(a, null, 0f);
        await Ticks(60 * 40);
        SpeedUp(1);
        Set(b, null, 0f);

        await Stand(match.Map.SpawnsOf(Team.Blue)[0], south, wait: 1f);
        GunPicker picker = hud.GetChildren().OfType<GunPicker>().Single(); // B tuşunun açtığı ekran
        picker.Toggle(true);
        await Seconds(0.2f);
        await Look("g02-dogus-bolgesi", Words.Of("SİLAH SEÇ"), Words.Of("HEMEN ELİNDE"), Words.Of(Arsenal.Of(WeaponKind.Sniper).Hint));
        picker.Toggle(false);
        await Stand(a.Center + new Vector3(1.9f, 0.05f, 29.85f), 0f, wait: 0.8f);
        await Look("g03-tarafsiz", "30 m");

        await Stand(a.Center + new Vector3(-2.6f, 0.05f, 2.4f), -140f);
        Set(a, null, 0.38f);
        await Seconds(0.25f);
        await Look("g04-aliniyor", Words.Of("{0} BÖLGESİ ALINIYOR", "A"));
        match.Teleport(foe, a.Center + new Vector3(2.4f, 0.05f, 2.4f), 0f);
        await Seconds(0.45f);
        await Look("g05-cekisme", Words.Of("ÇEKİŞME"));
        match.Teleport(foe, match.Map.SpawnsOf(Team.Red)[0], 0f);
        Set(a, null, 0.97f);
        await Until(() => a.Owner == Team.Blue, 3f);
        await Seconds(1f);
        await Look("g06-alindi", Words.Of("{0} BÖLGESİ ALINDI", "A"), Words.Of("{0} BÖLGESİ KORUNUYOR", "A"));

        // Dolu ekran: öldürmeler, düşen can, arka arkaya iki bölge haberi
        Set(c, Team.Red, -1f);
        Set(lost, Team.Blue, 0.6f);
        foe.Weapon.Equip(WeaponKind.Sniper);
        foe2.Weapon.Equip(WeaponKind.Smg);
        await Stand(field, south, wait: 2.6f);
        match.ApplyDamage(me, foe, 999f, true);
        match.ApplyDamage(foe, mate, 999f, true);
        match.ApplyDamage(foe2, match.Soldiers[2], 999f, false);
        match.ApplyDamage(foe2, me, 76f, false);
        match.ShowZone(lost.Index, -1, (int)Team.Red, []);
        match.ShowZone(c.Index, (int)Team.Red, (int)Team.Red, [4, 5]);
        await Seconds(0.4f);
        await Look("g07-haber", Words.Of("{0} BÖLGESİ KAYBEDİLDİ", lost.Letter));
        await Seconds(1.9f);
        await Look("g08-haber-sirada", Words.Of("RAKİP {0} BÖLGESİNİ ALDI", c.Letter));
        match.ChooseWeapon(WeaponKind.Smg);
        await Seconds(0.3f);
        await Look("g09-sahada-secim", Words.Of("SONRAKİ DOĞUŞTA: {0}", Names.Smg), Names.Carbine);

        Set(b, Team.Red, -0.7f);
        await Stand(Ground(b.Center.X + 4f, b.Center.Z - 4f) is var near && b.Contains(near) ? near : b.Spots[0] + Vector3.Up * 0.05f, 60f);
        await Look("g10-rakip-bolgesi", Words.Of("RAKİP BÖLGESİ"), Names.Smg);
        await Stand(Ground(2.2f, -33.5f), south, new SoldierCommand { Fire = true }, 0.8f);
        await Look("g11-ic-mekan-kenarda");

        await Stand(field, south, new SoldierCommand { Aim = true, Pitch = 0.18f }, 0.8f);
        await Look("g12-nisan");
        match.ChooseWeapon(WeaponKind.Sniper);
        await Stand(field, south, wait: 1f);
        await Look("g13-keskin-nisanci", Names.Sniper);
        await Stand(field, south, new SoldierCommand { Aim = true, Pitch = 0.18f }, 0.9f);
        await Look("g14-durbun");

        await Seconds(0.8f); // doğuş koruması bitsin
        match.ApplyDamage(foe2, me, 999f, true);
        await Seconds(1.2f);
        await Look("g15-olu", Words.Of("VURULDUN"), Words.Of("Nişancı, uzakta tek atış"));
        Input.ActionPress("tablo");
        await Seconds(0.3f);
        await Look("g16-tablo", Words.Of("SKOR TABLOSU"), Words.Of("BÖLGE"), $"{Words.Of("BÖLGE KAPMACA")}  –  {Words.Of("HEDEF {0} PUAN", 200)}");
        Input.ActionRelease("tablo");

        // Maç sonu
        await Until(() => me.Alive, 6f);
        foreach (Zone zone in match.Zones) Set(zone, Team.Blue, 1f);
        SpeedUp(30);
        await Until(() => match.Over, 200f);
        SpeedUp(1);
        await Seconds(0.4f);
        Check(match.Over && _main.Menu.Texts.Split(" | ").Contains(Words.Of("BÖLGE")) && _main.Menu.Texts.Contains(Words.Of("MAÇIN EN İYİSİ")), "maç sonu tablosunda bölge sütunu var");
        Inside(_main.Menu, "g17-mac-sonu");
        await Shoot(folder, "g17-mac-sonu");

        // Takım savaşında eski görünüm
        GameSettings.Weapon = WeaponKind.Carbine;
        match = _main.StartMatch(new MatchSettings { TeamSize = 4 }, captureMouse: false);
        hud = _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single();
        (me, player) = (match.LocalSoldier!, match.Player!);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        await Stand(field, south, wait: 1f);
        await Look("g18-takim-savasi", $"{Words.Of("TAKIM SAVAŞI")}  –  {Words.Of("HEDEF {0}", 30)}");
        Check(!hud.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && l.Text.Contains(Words.Of("BÖLGE"))), "takım savaşında bölge göstergesi yok");
    }

    /// <summary>Deathmatch'in menüsü, göstergeleri ve sonuç ekranları; sonunda aynı yer dört görüş açısıyla.</summary>
    private async Task AloneLook()
    {
        string folder = _args.GetValueOrDefault("klasor", "");
        GameSettings.Mode = GameMode.Deathmatch;
        GameSettings.TeamSize = 4;
        _main.Menu.ShowMain();
        _main.Menu.ShowSolo();
        await Seconds(0.25f);
        Check(_main.Menu.Texts.Contains(Words.Of("KİŞİ SAYISI")) && _main.Menu.ButtonNamed(Words.Of("{0} KİŞİ", 8)) is not null && _main.Menu.ButtonNamed(Words.Of("ORTA")) is not null, "menüde kişi sayısı ve bot seviyesi var");
        Button hard = _main.Menu.ButtonNamed(Words.Of("ZOR"))!;
        hard.ButtonPressed = true;
        hard.EmitSignal(BaseButton.SignalName.Pressed);
        Check(GameSettings.Difficulty == Difficulty.Hard, "bot seviyesi seçilir");
        await Seconds(0.2f);
        Inside(_main.Menu, "d1-menu");
        await Shoot(folder, "d1-menu");

        async Task<(Match, Soldier, Hud)> Open(int size)
        {
            Match match = _main.StartMatch(new MatchSettings { Mode = GameMode.Deathmatch, TeamSize = size }, captureMouse: false);
            Silence(match);
            await Seconds(0.8f);
            return (match, match.LocalSoldier!, _main.GetChildren().OfType<CanvasLayer>().SelectMany(l => l.GetChildren()).OfType<Hud>().Single(h => !h.IsQueuedForDeletion()));
        }
        void Give(Match match, params int[] kills)
        {
            for (int i = 0; i < match.Soldiers.Count; i++) (match.Soldiers[i].Kills, match.Soldiers[i].Deaths) = (kills[i % kills.Length], i * 5 % 9);
        }

        (Match match, Soldier me, Hud hud) = await Open(4);
        async Task Look(string name, params string[] words)
        {
            foreach (string word in words) Check(hud.FindChildren("*", "Label", true, false).Cast<Label>().Any(l => l.IsVisibleInTree() && l.Text.Contains(word)), $"{name}: \"{word}\" ekranda");
            Inside(hud, name);
            await Shoot(folder, name);
        }
        await Look("d2-mac-oncesi", Words.Of("Herkes rakibin! Hedef {0} öldürme", 25), $"{Words.Of("DEATHMATCH")}  –  {Words.Of("HEDEF {0} ÖLDÜRME", 25)}");
        await Until(() => !match.Frozen, 5f);
        Give(match, 9, 14, 3, 11, 12, 6, 2, 8);
        match.Teleport(me, Field, Mathf.Pi);
        match.Player!.Scripted = new SoldierCommand { Yaw = Mathf.Pi };
        match.Teleport(match.Soldiers[1], Field + new Vector3(0.8f, 0f, 8f), 0f);
        await Seconds(3f);
        match.ApplyDamage(match.Soldiers[4], match.Soldiers[2], 999f, false);
        match.ApplyDamage(me, match.Soldiers[5], 999f, true);
        await Seconds(0.4f);
        await Look("d3-oyun", Words.Of("SEN"), match.Rival!.DisplayName, "4.");
        Input.ActionPress("tablo");
        await Seconds(0.4f);
        await Look("d4-tablo", "1 – 8", Words.Of("ÖLDÜRME"));
        Input.ActionRelease("tablo");
        me.Kills = match.Settings.ScoreLimit;
        await Seconds(0.6f);
        Check(_main.Menu.Texts.Contains(Words.Of("ZAFER")) && _main.Menu.Texts.Contains(Words.Of("KAZANAN: {0}", me.DisplayName)), "kazanınca ZAFER yazar");
        Inside(_main.Menu, "d5-kazandin");
        await Shoot(folder, "d5-kazandin");

        (match, me, hud) = await Open(8);
        await Until(() => !match.Frozen, 5f);
        Give(match, 17, 14, 3, 21, 12, 6, 2, 8, 19, 25);
        Input.ActionPress("tablo");
        await Seconds(0.4f);
        await Look("d6-tablo-16", "1 – 8", "9 – 16");
        Input.ActionRelease("tablo");
        match.Soldiers[9].Kills = match.Settings.ScoreLimit;
        await Seconds(0.6f);
        Check(_main.Menu.Texts.Contains(Words.Of("{0}. OLDUN", match.RankOf(me))), "kaybedince kaçıncı olduğun yazar");
        Inside(_main.Menu, "d7-kaybettin");
        await Shoot(folder, "d7-kaybettin");

        // Görüş açısı ayarının iki ucu ve ortası
        (match, me, hud) = await Open(4);
        await Until(() => !match.Frozen, 5f);
        float saved = GameSettings.Fov;
        foreach (int angle in new[] { 80, 92, 100, 120 })
        {
            GameSettings.Fov = angle;
            match.Teleport(me, Field, Mathf.Pi);
            match.Teleport(match.Soldiers[1], Field + new Vector3(0.8f, 0f, 8.8f), 0f);
            match.Player!.Scripted = new SoldierCommand { Yaw = Mathf.Pi };
            await Seconds(0.7f);
            Check(Mathf.Abs(match.Player.Camera.Fov - GameSettings.CameraFov) < 0.3f, $"görüş açısı {angle}° kameraya işler (dikey {match.Player.Camera.Fov:0.0}°)");
            await Shoot(folder, $"d8-aci-{angle}");
        }
        GameSettings.Fov = saved;
    }

    /// <summary>Görünen yazıların ekranda ve kendi kutusunda kaldığını, öz Türkçe kipte de hepsinin sözlükten geldiğini denetler.</summary>
    private void Inside(Control root, string name)
    {
        Rect2 screen = root.GetViewportRect().Grow(0.5f);
        foreach (Label label in root.FindChildren("*", "Label", true, false).Cast<Label>())
        {
            if (!label.IsVisibleInTree() || label.IsQueuedForDeletion() || label.Text.Length == 0) continue;
            float width = TextWidth(label);
            if (!screen.Encloses(label.GetGlobalRect())) Check(false, $"{name}: \"{label.Text}\" ekrandan taşıyor {label.GetGlobalRect()}");
            else if (width > label.Size.X + 1f && !Shortened(label)) Check(false, $"{name}: \"{label.Text}\" kutusuna sığmıyor ({width:0} > {label.Size.X:0})");
            else if (label.GetParent() is Control box and not Container && box.Size.X > 0f)
            {
                // Elle yerleştirilen yazı: etiket uzun yazıda kendi büyür, o yüzden dış kutuya ve yanındakine bakılır.
                Rect2 ink = Ink(label);
                if (ink.Position.X < box.GlobalPosition.X - 1f || ink.End.X > box.GlobalPosition.X + box.Size.X + 1f) Check(false, $"{name}: \"{label.Text}\" dış kutusundan taşıyor");
                foreach (Label other in box.GetChildren().OfType<Label>())
                    if (other.GetIndex() > label.GetIndex() && other.IsVisibleInTree() && other.Text.Length > 0 && ink.Intersects(Ink(other))) Check(false, $"{name}: \"{label.Text}\" ile \"{other.Text}\" üst üste");
            }
        }
        foreach (Button button in root.FindChildren("*", "Button", true, false).Cast<Button>())
            if (button.IsVisibleInTree() && !button.IsQueuedForDeletion() && !screen.Encloses(button.GetGlobalRect())) Check(false, $"{name}: \"{button.Text}\" düğmesi ekrandan taşıyor {button.GetGlobalRect()}");
        if (GameSettings.Language == Language.Gokturk) Translated(root, name);
    }

    private static float TextWidth(Label label) => label.ClipText || label.AutowrapMode != TextServer.AutowrapMode.Off
        ? label.GetThemeFont("font").GetMultilineStringSize(label.Text, HorizontalAlignment.Left, label.AutowrapMode == TextServer.AutowrapMode.Off ? -1f : label.Size.X, label.GetThemeFontSize("font_size")).X
        : label.GetMinimumSize().X;

    /// <summary>Yazının kapladığı yer: harflerin eni, satırın orta yüksekliği.</summary>
    private static Rect2 Ink(Label label)
    {
        Rect2 all = label.GetGlobalRect();
        float width = Mathf.Min(TextWidth(label), all.Size.X), free = all.Size.X - width;
        float left = label.HorizontalAlignment switch { HorizontalAlignment.Left => 0f, HorizontalAlignment.Right => free, _ => free * 0.5f };
        return new Rect2(all.Position + new Vector2(left, all.Size.Y * 0.3f), width, all.Size.Y * 0.4f);
    }
}
