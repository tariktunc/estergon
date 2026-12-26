using System.Threading.Tasks;
using Godot;

namespace KasabaCephesi;

/// <summary>Maç sonu müziği (--test=muzik): üç türde doğru parça, beraberlikte sessizlik, ekrandan çıkınca susma.</summary>
public partial class Tests
{
    private async Task Music()
    {
        SpeedUp(10);
        Check(Sounds.Win.GetLength() is > 20 and < 40 && Sounds.Loss.GetLength() is > 20 and < 40, $"iki parça da yüklü ({Sounds.Win.GetLength():0.0} ve {Sounds.Loss.GetLength():0.0} sn)");
        Check(Sounds.Win is AudioStreamOggVorbis { Loop: false } && Sounds.Loss is AudioStreamOggVorbis { Loop: false }, "parçalar başa sarmaz");
        Check(_main.Music is null, "menüde müzik yok");

        foreach (GameMode mode in new[] { GameMode.TeamBattle, GameMode.Conquest, GameMode.Deathmatch })
        foreach (bool? won in new bool?[] { true, false, null })
        {
            Match match = await Finished(mode, won);
            AudioStream? expected = won is null ? null : won.Value ? Sounds.Win : Sounds.Loss;
            string result = won is null ? "berabere: müzik yok" : won.Value ? "kazanınca kazanma müziği" : "kaybedince kaybetme müziği";
            Check(match.Over && match.Won == won && _main.Music == expected, $"{match.Settings.ModeName}, {result}");
        }

        // Her çıkış yolunda kısılıp susar.
        await Finished(GameMode.TeamBattle, true);
        await Fades(() => _main.ShowMenu(), "menüye dönünce");
        await Finished(GameMode.TeamBattle, false);
        await Fades(() => { _main.ShowMenu(); _main.ShowMenu(); }, "çıkış iki kez bildirilince");
        await Finished(GameMode.TeamBattle, false);
        await Fades(() => _main.ShowRoom(), "odaya dönünce");
        await Finished(GameMode.TeamBattle, true);
        await Fades(() => _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false), "yeni maç başlayınca");

        // Müzik daha kısılırken biten yeni maç: yalnız yenisi çalar ve sesi açıktır.
        await Finished(GameMode.TeamBattle, true);
        float full = Player.VolumeDb;
        Match next = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        await Until(() => Player.VolumeDb < full, 1f);
        Check(_main.Music == Sounds.Win && Player.VolumeDb < full, "eski müzik kısılıyor");
        next.ShowFinish(0, 1, -1); // Konuk bilgisayarda maçı bitiren çağrı.
        Check(_main.Music == Sounds.Loss && Player.VolumeDb == full, "kısılırken biten maçın müziği tam sesle başlar");
        await Seconds(1.2f);
        Check(_main.Music == Sounds.Loss && Player.VolumeDb == full, "eski kısılma yeni müziği susturmaz");
        Check(Player.Bus == "Master", "müzik oyunun ses ayarına uyar");
        _main.ShowMenu();
        await Seconds(1.2f);
    }

    private AudioStreamPlayer Player => _main.GetNode<AudioStreamPlayer>("Muzik");

    /// <summary>İstenen sonuçla kısa bir maç oynatıp bitirir; botlar durur.</summary>
    private async Task<Match> Finished(GameMode mode, bool? won)
    {
        Match match = _main.StartMatch(new MatchSettings { Mode = mode, TeamSize = 1, TimeLimit = 4f }, captureMouse: false);
        Silence(match);
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        await Until(() => !match.Frozen && !me.Protected && !enemy.Protected, 8f);
        if (won is { } mine)
        {
            if (mode == GameMode.Conquest) foreach (Zone zone in match.Zones) (zone.Owner, zone.Progress) = mine ? (Team.Blue, 1f) : (Team.Red, -1f);
            else match.ApplyDamage(mine ? me : enemy, mine ? enemy : me, 500f, false);
        }
        await Until(() => match.Over, 10f);
        return match;
    }

    /// <summary>Çıkınca müzik gerçek hızda yarım ile bir saniye arasında, adım adım kısılıp susmalı. Bilgisayar meşgulken takılan kareler süreye sayılmaz.</summary>
    private async Task Fades(System.Action leave, string when)
    {
        SpeedUp(1);
        float last = Player.VolumeDb, took = 0f, drop = 0f;
        bool playing = _main.Music is not null;
        leave();
        ulong before = Time.GetTicksUsec();
        while (_main.Music is not null && took < 3f)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            ulong now = Time.GetTicksUsec();
            took += Mathf.Min((now - before) / 1e6f, 0.05f);
            before = now;
            drop = Mathf.Max(drop, last - Player.VolumeDb);
            last = Player.VolumeDb;
        }
        Check(playing && drop is > 0f and < 6f && took is > 0.5f and < 1f, $"{when} müzik kısılıp susar ({took:0.00} sn, bir karede en çok {drop:0.0} dB)");
        SpeedUp(10);
    }
}
