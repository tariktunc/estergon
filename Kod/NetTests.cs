using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Birden çok oyun kopyasıyla ağ testleri. Test/ag_testi.py başlatır; aradaki bağlantıya gecikme ve kayıp ekler.
///   -- --test=oda --rol=kurucu | --rol=konuk --adres=127.0.0.1:7800
///                                              --internet eklenirse gerçek Epic odası (adres yerine oda kodu)
///   -- --test=kalabalik --rol=… --kisi=4
///   -- --test=bekleyen --rol=… --sira=1..3     dolu maçta sıra bekleyenler, aynı adlı oyuncular
///   -- --test=kopma --rol=…                    oda sahibinin oyunu birden kapanırsa
///   -- --test=donma --rol=…                    oda sahibi sık sık donarken konuk tam hızda ateş eder
///   -- --test=kod --rol=… --internet           oda kodu Epic aramasında ne kadar sürede bulunuyor
///   -- --test=baglanti                         yanlış adres ve Epic hata iletileri
/// </summary>
public partial class Tests
{
    private readonly Dictionary<string, string> _heard = [];
    private string _closed = "";

    private bool Hosting => _args.GetValueOrDefault("rol") == "kurucu";
    private Net Net => _main.Net;
    private static int ZoneCount => Maps.Of(Maps.Default).Zones.Length;
    /// <summary>--internet: yerel ağ yerine gerçek Epic odası ve oda kodu.</summary>
    private bool OverEpic => _args.ContainsKey("internet");

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Say(string word, string value) => _heard[word] = value;

    private void Tell(string word, string value = "") => Rpc(MethodName.Say, word, value);

    private async Task<string> Hear(string word, float timeout = 20f)
    {
        await Until(() => _heard.ContainsKey(word), timeout);
        if (!_heard.TryGetValue(word, out string? value)) throw new TimeoutException($"karşı taraftan \"{word}\" gelmedi");
        return value;
    }

    private static string Pack(Vector3 v) => string.Create(CultureInfo.InvariantCulture, $"{v.X:0.000};{v.Y:0.000};{v.Z:0.000}");
    private static Vector3 Unpack(string s)
    {
        float[] v = s.Split(';').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        return new Vector3(v[0], v[1], v[2]);
    }

    // ---------------------------------------------------------------- Kesin iletilen mesajların gecikmesi

    private readonly Dictionary<int, ulong> _echoSent = [];
    private readonly List<float> _echoBack = [];

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void EchoAsk(int n) => RpcId(Multiplayer.GetRemoteSenderId(), MethodName.EchoBack, n);

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void EchoBack(int n) => _echoBack.Add((Time.GetTicksUsec() - _echoSent[n]) / 1000f);

    /// <summary>Hasar ve doğuş bu yoldan gider: kayıp paket yeniden yollanınca ne kadar gecikiyor?</summary>
    private async Task Delivery()
    {
        const int count = 100;
        for (int i = 0; i < count; i++)
        {
            _echoSent[i] = Time.GetTicksUsec();
            Rpc(MethodName.EchoAsk, i);
            await Ticks(4);
        }
        await Until(() => _echoBack.Count == count, 8f);
        _echoBack.Sort();
        Check(_echoBack.Count == count, $"kesin iletilen {count} mesajın hepsi ulaştı ({_echoBack.Count})");
        if (_echoBack.Count == 0) return;
        GD.Print($"  kesin mesaj gidiş-dönüş: orta {_echoBack[_echoBack.Count / 2]:0} ms, %95 {_echoBack[(int)(_echoBack.Count * 0.95f)]:0} ms, en geç {_echoBack[^1]:0} ms");
        Check(_echoBack[^1] < 2500f, "kayıp mesaj makul sürede yeniden yollanıyor");
    }

    // ---------------------------------------------------------------- İki kişi, baştan sona

    private async Task Room()
    {
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
        Net.Closed += reason => _closed = reason;
        if (OverEpic) Check(await EpicAccess.SignInAsync(newIdentity: !Hosting) is null, "Epic girişi yapıldı");
        if (Hosting) await RoomHost();
        else await RoomGuest();
    }

    private static SoldierCommand AimFrom(Soldier me, Vector3 point)
    {
        Vector3 to = point - me.EyePosition;
        return new SoldierCommand { Yaw = Mathf.Atan2(-to.X, -to.Z), Pitch = Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()), Aim = true };
    }

    /// <summary>Bu uzunlukta (sn) donan bilgisayar o sırada paket yollayamaz; akıcılık ölçümü yinelenir. Daha kısası oyunun gecikme payına sığmalıdır.</summary>
    private const double LongFrame = 0.1;
    private const int MostRuns = 6;
    private double _frameAt, _longest;

    public override void _Process(double delta)
    {
        double now = Net.Now;
        if (_frameAt > 0.0) _longest = Math.Max(_longest, now - _frameAt);
        _frameAt = now;
    }

    /// <summary>Ağdan gelen askerin ekrandaki hareketi, fizik adımı başına yol.</summary>
    private async Task<List<float>> Watch(Soldier soldier, float seconds)
    {
        var steps = new List<float>();
        Vector3 last = soldier.GlobalPosition;
        for (int i = 0; i < 300; i++) // "Koş" iletisi kayıp yüzünden geç varabilir; hareket başlayınca ölç.
        {
            await Ticks(1);
            if (soldier.GlobalPosition.DistanceTo(last) > 0.02f) break;
            last = soldier.GlobalPosition;
        }
        last = soldier.GlobalPosition;
        for (int i = 0; i < seconds * 60f; i++)
        {
            await Ticks(1);
            steps.Add(soldier.GlobalPosition.DistanceTo(last));
            last = soldier.GlobalPosition;
        }
        return steps;
    }

    /// <summary>İzlenen koşuda sıçrama ve takılma var mı?</summary>
    private void Judge(List<float> steps, Soldier soldier, string who)
    {
        int first = steps.FindIndex(s => s > 0.06f), end = steps.FindLastIndex(s => s > 0.06f);
        Check(first >= 0 && end - first > 60, $"{who} hareket ederken görülüyor ({(end - first) / 60f:0.0} sn)");
        if (first < 0) return;
        List<float> inside = steps.GetRange(first, end - first + 1);
        int stalls = inside.Count(s => s < 0.04f);
        GD.Print($"  {who}: adım ortalaması {inside.Average() * 100f:0.0} cm (beklenen {Soldier.RunSpeed * soldier.Weapon.Spec.Mobility / 0.6f:0.0}), en büyük {inside.Max() * 100f:0.0} cm, takılan kare {stalls}/{inside.Count}, pay {(soldier.Clock?.Delay ?? 0) * 1000:0} ms");
        Check(inside.Max() < 0.24f, $"{who} sıçramadan ilerliyor");
        Check(stalls <= inside.Count * 0.06f, $"{who} takılmadan ilerliyor");
    }

    private async Task RoomHost()
    {
        string? problem = await Net.HostAsync(OverEpic, new MatchSettings { TeamSize = 2, Difficulty = Difficulty.Normal });
        Check(problem is null, $"oda kuruldu {problem}");
        _main.ShowRoom();
        GD.Print($"VERI oda {Net.RoomCode}");
        await Until(() => Net.Members.Count == 2, 40f);
        Check(Net.Members.Count == 2 && Net.Members[1].Name == "Konuk", "konuk odaya geldi");
        Check(Net.Members.Count == 2 && Net.Members[1].Team == Team.Red, "konuk kendiliğinden karşı takıma verildi");
        await Hear("takim");
        Check(Net.Members[1].Team == Team.Red, "konuk takım değiştirip geri döndü");

        Net.Begin();
        Match match = _main.Match!;
        List<BotController> bots = match.Soldiers.SelectMany(s => s.GetChildren().OfType<BotController>()).ToList();
        Check(bots.Count == 2, "boş iki yeri bot doldurdu");
        foreach (BotController b in bots) b.SetPhysicsProcess(false);
        await Hear("hazir", 45f);
        Soldier me = match.LocalSoldier!, guest = match.Soldiers.First(s => s.DisplayName == "Konuk");
        PlayerController player = match.Player!;
        int bangs = 0;
        match.Effects.Sounded += (who, sound) => { if (who == guest && sound == Sounds.ShotOf(WeaponKind.Smg)) bangs++; };
        Check(guest is { Remote: true, Alive: true, Team: Team.Red }, "konuğun askeri sahada");
        await Until(() => guest.Weapon.Kind == WeaponKind.Smg, 3f);
        Check(guest.Weapon.Kind == WeaponKind.Smg && me.Weapon.Kind == WeaponKind.Carbine, "konuğun seçtiği silah oda sahibinde görünüyor");
        Check(match.ChoiceOf(guest) is { Main: WeaponKind.Smg } gear && guest.Sidearm.Kind == gear.Pistol && guest.Blade.Look == gear.Blade && match.RejectedChoices == 0, $"konuğun ana silahı, tabancası ve bıçağı oda sahibine bildirildi ({guest.Sidearm.Spec.Name}, {(KnifeLook)guest.Blade.Look})");

        // 1) Karşılıklı koşu: herkes diğerini akıcı görmeli
        const float east = -Mathf.Pi / 2f;
        List<float> run;
        Vector3 truth;
        for (int round = 1; ; round++)
        {
            match.Teleport(me, Open, east);
            match.Teleport(guest, Open + new Vector3(21f, 0f, 1.5f), -east); // Yan yana geçerler: tam hızda ikisi 21 metreden uzun koşar, aynı çizgide çarpışırlardı.
            Tell($"yerles{round}");
            await Hear($"yerimde{round}"); // Konuk iki askeri de yerinde görmeden koşu başlamaz: doğuş haberi yolda gecikebilir.
            _longest = 0.0;
            Tell($"kos{round}");
            player.Scripted = new SoldierCommand { Yaw = east, Move = new Vector2(0f, -1f) };
            Task stop = StopAfter(1.9f);
            run = await Watch(guest, 2.8f);
            await stop;
            string[] told = (await Hear($"durdum{round}")).Split('|');
            truth = Unpack(told[0]);
            double frozen = Math.Max(_longest, double.Parse(told[1], CultureInfo.InvariantCulture));
            bool again = frozen > LongFrame && round < MostRuns;
            if (frozen > LongFrame) GD.Print($"  {round}. koşuda bilgisayar {frozen * 1000.0:0} ms dondu: {(again ? "sayılmadı" : "bilgisayar çok yüklü, akıcılık sonucu güvenilir değil")}");
            Tell($"tur{round}", again ? "yinele" : "");
            if (!again) break;
        }
        Judge(run, guest, "konuk");
        await Seconds(0.4f);
        Check(guest.GlobalPosition.DistanceTo(truth) < 0.12f, $"konuğun durduğu yer aynı ({guest.GlobalPosition.DistanceTo(truth) * 100f:0.0} cm fark)");
        Tell("durdum", Pack(me.GlobalPosition));
        await Hear("baktim");

        await StepsHost(match, me, guest);
        await Delivery();

        // 2) Konuk duran oda sahibini vurur
        match.Teleport(me, Open + new Vector3(1f, 0f, 0f), east);
        match.Teleport(guest, Open + new Vector3(11f, 0f, 0f), -east);
        await Seconds(2.0f);
        Tell("vur");
        await Until(() => !me.Alive, 12f);
        Check(!me.Alive && match.ScoreOf(Team.Red) == 1 && guest.Kills == 1, "konuk oda sahibini vurdu, skor yazıldı");
        Check(match.RejectedShots == 0, $"geçerli atış geri çevrilmedi ({match.RejectedShots})");
        Check(bangs >= 3, $"konuğun atışları oda sahibinde duyuluyor ({bangs})");
        await Hear("vurdum");
        await Until(() => me.Alive, 7f);
        Check(me.Alive, "oda sahibi yeniden doğdu");

        // 3) Oda sahibi konuğu vurur
        match.Teleport(me, Open + new Vector3(1f, 0f, 0f), east);
        match.Teleport(guest, Open + new Vector3(11f, 0f, 0f), -east);
        await Seconds(2.0f);
        for (int i = 0; i < 400 && guest.Alive; i++)
        {
            player.Scripted = AimFrom(me, guest.ChestPosition) with { Fire = me.AimAmount > 0.9f };
            await Ticks(1);
        }
        player.Scripted = new SoldierCommand { Yaw = east };
        Check(!guest.Alive && match.ScoreOf(Team.Blue) == 1, "oda sahibi konuğu vurdu");
        await Hear("vuruldum");
        await Until(() => guest.Alive, 7f);

        // 4) Hareketli hedef: konuğun gördüğü isabetler oda sahibince de kabul edilmeli
        match.Teleport(me, Open + new Vector3(1f, 0f, -0.5f), east);
        match.Teleport(guest, Open + new Vector3(15f, 0f, 0f), -east);
        await Seconds(2.0f);
        int hits = match.Hits, rejected = match.RejectedShots, deaths = me.Deaths;
        Tell("hareketli");
        for (int i = 0; i < 300 && me.Alive; i++)
        {
            player.Scripted = new SoldierCommand { Yaw = east, Move = new Vector2(0f, i < 200 ? -0.9f : 0f) };
            await Ticks(1);
        }
        player.Scripted = new SoldierCommand { Yaw = east };
        int seen = int.Parse(await Hear("isabet"));
        await Seconds(0.5f);
        hits = match.Hits - hits;
        GD.Print($"  hareketli hedef: konuk {seen} isabet gördü, {hits} kabul edildi, {match.RejectedShots - rejected} geri çevrildi");
        // Ölüm haberi konuğa varana kadar atılan birkaç mermi sayılmaz; bunun dışında geri çevrilen olmamalı.
        Check(seen > 2 && match.RejectedShots == rejected && (hits == seen || me.Deaths > deaths && hits >= seen - 3), "gecikmeye rağmen görülen isabet sayılıyor");

        await AssistHost(match, me, guest);

        // 5) Serbest oyun, sonra konuk çıkar ve geri gelir
        foreach (BotController b in bots) b.SetPhysicsProcess(true);
        await Seconds(3f);
        Tell("cik");
        await Until(() => Net.Members.Count == 1, 12f);
        await Seconds(0.3f);
        Slot freed = match.Slots[guest.Id];
        Check(Net.Members.Count == 1 && freed.Kind == SlotKind.Bot && !guest.Remote, "konuk çıkınca yerine bot geçti");
        await Until(() => match.Slots.Any(s => s.Name == "Konuk"), 20f);
        Check(match.Slots.Any(s => s is { Name: "Konuk", Kind: SlotKind.Player }), "konuk süren maça geri döndü");
        _heard.Remove("hazir");
        await Hear("hazir");

        // 6) Maç sonu ve ikinci, 16 kişilik maç
        await FinishNow(match);
        Check(match.Over, "maç bitti");
        Check(_main.Music == Sounds.Win, "kazanan oda sahibinde kazanma müziği çalıyor");
        string score = await Hear("skor");
        Check(score == $"{match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)}", $"iki ekranda aynı sonuç ({score})");
        Net.ReopenRoom();
        await Hear("odada");
        Net.Settings.TeamSize = 8;
        Net.Settings.Mode = GameMode.Conquest;
        _heard.Remove("hazir");
        Net.Begin();
        await Hear("hazir");
        match = _main.Match!;
        Check(match.Soldiers.Count == 16 && match.Zones.Count == ZoneCount, "16 kişilik kapmaca açıldı");
        foreach (BotController b in match.Soldiers.SelectMany(s => s.GetChildren().OfType<BotController>())) b.SetPhysicsProcess(false);
        await Until(() => !match.Frozen, 5f);
        match.Teleport(match.LocalSoldier!, match.Zones[0].Center + Vector3.Up * 0.05f, east);
        await Until(() => match.Zones[0].Owner == Team.Blue, 8f);
        Check(match.Zones[0].Owner == Team.Blue, "oda sahibi A bölgesini aldı");
        await Hear("bolge");
        GD.Print($"  en büyük paket {Net.LargestPacket} bayt (Epic sınırı 1170)");
        Check(Net.LargestPacket is > 200 and < 1150, "paketler Epic sınırının altında");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(1f);
    }

    // ---------------------------------------------------------------- Konuğun adımı oda sahibinde ne zaman duyulur?

    /// <summary>Konuğun Shift'e basışı: tuşsuz koşar, Shift'i basılı tutar, kısa kısa basar.</summary>
    private static readonly (string Name, Func<int, bool> Quiet)[] Treads = [("tussuz", _ => false), ("tutan", _ => true), ("basan", i => i % 19 < 5)];

    private async Task StepsHost(Match match, Soldier me, Soldier guest)
    {
        const float east = -Mathf.Pi / 2f;
        int heard = 0;
        void Step(Soldier who, AudioStream sound) { if (who == guest && Sounds.Steps.Any(takes => takes.Contains(sound))) heard++; }
        var steps = new float[Treads.Length];
        match.Effects.Sounded += Step;
        for (int i = 0; i < Treads.Length; i++)
        {
            string name = Treads[i].Name;
            match.Teleport(me, Open, east);
            match.Teleport(guest, Open + new Vector3(21f, 0f, 0f), -east);
            await Seconds(1f);
            Vector3 from = guest.GlobalPosition;
            heard = 0;
            Tell($"yuru-{name}");
            await Hear($"yurudum-{name}");
            await Seconds(0.6f); // Son adımlar gecikmeyle varır.
            float way = guest.GlobalPosition.DistanceTo(from);
            steps[i] = heard / Mathf.Max(way, 1f) * 10f;
            GD.Print($"  konuk {name}: {way:0.0} m'de {heard} adım duyuldu");
            Check(way > 8f, $"konuk yürüdü ({name}, {way:0.0} m)");
        }
        match.Effects.Sounded -= Step;
        Check(steps[0] > 3f, $"tuşsuz koşan konuk oda sahibinde duyulur (10 m'de {steps[0]:0.0})");
        Check(steps[1] == 0f, $"Shift'i basılı tutan konuk oda sahibinde duyulmaz (10 m'de {steps[1]:0.0})");
        Check(steps[2] > steps[0] * 0.7f, $"Shift'e kısa kısa basan konuk oda sahibinde duyulur (10 m'de {steps[2]:0.0})");
    }

    private async Task StepsGuest(Soldier me, Soldier host)
    {
        const float west = Mathf.Pi / 2f;
        PlayerController player = _main.Match!.Player!;
        foreach ((string name, Func<int, bool> quiet) in Treads)
        {
            await Hear($"yuru-{name}");
            await Until(() => me.IsOnFloor() && Mathf.Abs(host.GlobalPosition.DistanceTo(me.GlobalPosition) - 21f) < 0.1f, 5f);
            for (int i = 0; i < 135; i++)
            {
                player.Scripted = new SoldierCommand { Yaw = west, Move = new Vector2(0f, -1f), Silent = quiet(i) };
                await Ticks(1);
            }
            // Tuşu durana dek bırakmaz: bırakıp yavaşlarken atılan son adım sayılmasın.
            player.Scripted = new SoldierCommand { Yaw = west, Silent = quiet(0) };
            await Ticks(30);
            player.Scripted = new SoldierCommand { Yaw = west };
            Tell($"yurudum-{name}");
        }
    }

    private async Task StopAfter(float seconds)
    {
        await Seconds(seconds);
        _main.Match!.Player!.Scripted = new SoldierCommand { Yaw = _main.Match.LocalSoldier!.Cmd.Yaw };
    }

    private async Task FinishNow(Match match)
    {
        while (!match.Over)
        {
            foreach (Soldier s in match.Soldiers.Where(s => s.Team == Team.Red)) match.ApplyDamage(match.LocalSoldier!, s, 999f, false);
            foreach (Soldier s in match.Soldiers.Where(s => s.Team == Team.Red && !s.Alive)) match.Teleport(s, match.Map.SpawnsOf(Team.Red)[s.Id], 0f);
            await Seconds(1.55f); // Doğuş koruması bitsin.
        }
    }

    /// <summary>Kurucunun ekran çıktısı; başka bir program yazarken de okunur.</summary>
    private string HostLog()
    {
        using var file = new System.IO.FileStream(_args["kayit"], System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite);
        return new System.IO.StreamReader(file).ReadToEnd();
    }

    /// <summary>Yeni açılan Epic odasının kodu hemen bulunuyor mu, yanlış kod düzgün geri çevriliyor mu?</summary>
    private async Task Code()
    {
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
        string code = "";
        if (!Hosting) await Until(() => HostLog().Contains("Epic girişi yapıldı"), 15f);
        Check(await EpicAccess.SignInAsync(newIdentity: !Hosting) is null, "Epic girişi yapıldı");
        if (Hosting)
        {
            await Seconds(5f); // Konuk hazır beklesin, oda açılır açılmaz arasın.
            Check(await Net.HostAsync(true, new MatchSettings()) is null, "oda kuruldu");
            GD.Print($"VERI oda {Net.RoomCode}");
            await Until(() => Net.Members.Count == 2, 25f);
            Check(Net.Members.Count == 2, "konuk odaya geldi");
            await Until(() => Net.Members.Count == 1, 25f);
            Check(Net.Members.Count == 1, "konuk ayrıldı");
            await Net.LeaveAsync();
            return;
        }
        await Until(() => (code = System.Text.RegularExpressions.Regex.Match(HostLog(), @"VERI oda (\w{6})").Groups[1].Value).Length == 6, 20f);
        double began = Net.Now;
        string? problem = await Net.JoinAsync(code);
        Check(problem is null, $"{Net.Searches}. aramada bulundu, {Net.Now - began:0.0} sn'de bağlanıldı {problem}");
        await Until(() => Net.Members.Count == 2, 8f);
        await Net.LeaveAsync();
        if (!_args.ContainsKey("yanlis")) return;
        began = Net.Now;
        problem = await Net.JoinAsync(Net.NewCode());
        Check(problem?.Contains("bulunamadı") == true, $"yanlış kod {Net.Now - began:0.0} sn'de geri çevrildi: \"{problem}\"");
    }

    private async Task RoomGuest()
    {
        string address = _args["adres"];
        int version = Net.Version;
        Net.Version = 99;
        string? problem = await Net.JoinAsync(address);
        await Until(() => _closed.Length > 0, 8f);
        Check(problem is null && _closed.Contains("sürümleri farklı"), $"farklı sürüm kibarca geri çevrildi: \"{_closed}\" {problem}");
        Net.Version = version;
        _closed = "";
        await Seconds(0.5f);

        problem = await Net.JoinAsync(address);
        Check(problem is null, $"odaya bağlanıldı {problem}");
        _main.ShowRoom();
        await Until(() => Net.Members.Count == 2, 8f);
        Check(Net.Members.Count == 2 && Net.Members[0].Name == "Kurucu" && Net.Settings.TeamSize == 2, "oda listesi ve ayarları geldi");
        Net.SwitchTeam();
        await Until(() => Net.Members[1].Team == Team.Blue, 5f);
        Check(Net.Members[1].Team == Team.Blue, "takım değişti");
        Net.SwitchTeam();
        await Until(() => Net.Members[1].Team == Team.Red, 5f);
        Tell("takim");

        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 40f); // İki bilgisayar da maçı kuruyor; yavaşsa uzun sürer.
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!, host = match.Soldiers.First(s => s.DisplayName == "Kurucu");
        PlayerController player = match.Player!;
        player.Scripted = new SoldierCommand { Yaw = me.Cmd.Yaw };
        Check(match.Soldiers.Count == 4 && me is { Alive: true, Team: Team.Red } && !match.Authority, "maç konukta da açıldı");
        await Until(() => !match.Frozen, 6f);
        int predicted = 0;
        DamageInfo? lastHit = null;
        match.Damaged += d => { if (d.Attacker == me) { if (d.Echo) lastHit = d; else predicted++; } };
        (WeaponKind side, byte blade) = (Arsenal.Pistols[^1].Kind, (byte)Looks.Knives[^1]);
        match.ChooseWeapon(WeaponKind.Knife, blade);
        match.ChooseWeapon(side);
        match.ChooseWeapon(WeaponKind.Smg);
        Check(me.Weapon.Kind == WeaponKind.Smg && me.Sidearm.Kind == side && me.Blade.Look == blade, $"doğuş bölgesinde silahlarımı değiştirdim ({me.Sidearm.Spec.Name}, {(KnifeLook)blade})");
        Tell("hazir");

        const float west = Mathf.Pi / 2f;
        List<float> run;
        float start;
        for (int round = 1; ; round++)
        {
            await Hear($"yerles{round}");
            await Until(() => me.IsOnFloor() && host.Grounded && Mathf.Abs(host.GlobalPosition.DistanceTo(me.GlobalPosition) - 21f) < 0.1f, 5f);
            Tell($"yerimde{round}");
            _longest = 0.0;
            Task<List<float>> watch = Watch(host, 2.4f); // "Koş" iletisi kaybolup gecikse de koşunun başı kaçmaz.
            await Hear($"kos{round}");
            player.Scripted = new SoldierCommand { Yaw = west, Move = new Vector2(0f, -1f) };
            Vector3 began = me.GlobalPosition;
            await Ticks(12);
            start = me.GlobalPosition.DistanceTo(began);
            await StopAfter(1.6f);
            run = await watch;
            Tell($"durdum{round}", string.Create(CultureInfo.InvariantCulture, $"{Pack(me.GlobalPosition)}|{_longest:0.000}"));
            if ((await Hear($"tur{round}")).Length == 0) break;
        }
        Check(start > 0.4f, $"kendi askerim beklemeden hareket ediyor ({start * 100f:0} cm / 0,2 sn)");
        Judge(run, host, "oda sahibi");
        Vector3 truth = Unpack(await Hear("durdum"));
        Check(host.GlobalPosition.DistanceTo(truth) < 0.12f, $"oda sahibinin durduğu yer aynı ({host.GlobalPosition.DistanceTo(truth) * 100f:0.0} cm fark)");
        Tell("baktim");
        await StepsGuest(me, host);
        GD.Print($"  gidiş-dönüş gecikmesi {Net.Ping} ms");
        string meter = _main.GetNode<FpsMeter>("Fps").Line(144);
        Check(meter == $"144 FPS  {Net.Ping} ms  %{Net.LossPercent}" && Net.Ping > 0 && Net.LossPercent <= 20, $"FPS göstergesinde ping ve kayıp da yazıyor (\"{meter}\"; 200 ms'den uzun ağ kesintisi {Net.Stalls})");

        await Hear("vur");
        Check(host.GlobalPosition.DistanceTo(me.GlobalPosition) is > 9.5f and < 10.5f, "oda sahibinin yerleştirdiği yerdeyim");
        predicted = 0;
        for (int i = 0; i < 600 && host.Alive; i++)
        {
            player.Scripted = AimFrom(me, host.ChestPosition) with { Fire = me.AimAmount > 0.9f };
            await Ticks(1);
        }
        player.Scripted = new SoldierCommand { Yaw = west };
        // Rakibin düştüğü durum paketinden hemen görülür; kimin vurduğunu söyleyen mesaj kaybolursa yeniden yollanır, biraz gecikir.
        await Until(() => lastHit is { Fatal: true }, 2f);
        Check(predicted > 0 && lastHit is { Fatal: true }, $"isabet işareti hemen, ölüm onayı sonra geldi ({predicted} isabet)");
        await Until(() => match.ScoreOf(Team.Red) == 1 && me.Kills == 1, 2f);
        Check(match.ScoreOf(Team.Red) == 1 && me.Kills == 1, "skor konukta da 1");
        Tell("vurdum");

        await Until(() => host.Alive, 8f);
        int bangs = 0;
        match.Effects.Sounded += (who, sound) => { if (who == host && sound == Sounds.ShotOf(WeaponKind.Carbine)) bangs++; };
        await Until(() => !me.Alive, 15f);
        Check(!me.Alive && me.Deaths == 1, "vurulduğumu gördüm");
        Check(bangs >= 2, $"oda sahibinin atışları konukta duyuluyor ({bangs})");
        Tell("vuruldum");
        await Until(() => me.Alive, 8f);
        Check(me.Alive && me.Weapon.Magazine == me.Weapon.Spec.MagazineSize, "yeniden doğdum, silahım dolu");

        await Hear("hareketli");
        predicted = 0;
        for (int i = 0; i < 260 && host.Alive; i++)
        {
            player.Scripted = AimFrom(me, host.ChestPosition) with { Fire = me.AimAmount > 0.9f && i % 9 < 2 };
            await Ticks(1);
        }
        player.Scripted = new SoldierCommand { Yaw = west };
        Tell("isabet", predicted.ToString());
        await AssistGuest(match, me, host);

        await Hear("cik");
        await Net.LeaveAsync();
        _main.ShowMenu();
        await Seconds(1.2f);
        problem = await Net.JoinAsync(address);
        Check(problem is null, $"yeniden bağlanıldı {problem}");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 12f);
        match = _main.Match!;
        Check(match.LocalSoldier is { Alive: true }, "süren maçta yerimi aldım");
        Check(match.LocalSoldier!.Assists == 0 && match.Soldiers.First(s => s.DisplayName == "Kurucu").Assists == 1, "sonradan girince asistler de doğru");
        await Seconds(1f);
        Check(match.Soldiers.Where(s => s.Alive && s.Remote).All(s => !s.Buffer.Empty), "herkesin hareketi geliyor");
        Tell("hazir");

        await Until(() => match.Over, 100f);
        Tell("skor", $"{match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)}");
        Check(match.Over && match.Winner == Team.Blue && _main.Menu.Texts.Contains(Words.Of("YENİLGİ")), "sonuç ekranı geldi");
        Check(_main.Music == Sounds.Loss, "kaybeden konukta kaybetme müziği çalıyor");
        await Until(() => _main.Match is null, 10f);
        Check(_main.Match is null && _main.Menu.Texts.Contains(Words.Of("{0} TAKIM", Names.Red)), "oda sahibi herkesi odaya aldı");
        await Until(() => _main.Music is null, 1.5f);
        Check(_main.Music is null, "odaya dönünce müzik sustu");
        Tell("odada");
        await Until(() => _main.Match is { Soldiers.Count: 16 }, 15f);
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 10f);
        match = _main.Match!;
        Check(match.Soldiers.Count == 16 && match.Settings.Mode == GameMode.Conquest && match.Zones.Count == ZoneCount, "ikinci maç 16 kişilik kapmaca olarak açıldı");
        Check(match.LocalSoldier!.Weapon.Kind == WeaponKind.Smg, "silah seçimim yeni maçta da geçerli");
        ZoneChange? change = null;
        float middle = 0f;
        match.ZoneChanged += c => change = c;
        Tell("hazir");
        await Until(() =>
        {
            if (match.Zones[0].Owner is null) middle = Mathf.Max(middle, match.Zones[0].Progress);
            return change is not null;
        }, 15f);
        Soldier host2 = match.Soldiers.First(s => s.DisplayName == "Kurucu");
        Check(change is { Owner: Team.Blue, Zone.Letter: "A" } && host2.Captures == 1 && middle > 0.7f, $"bölgenin alınışını konuk da izledi (bayrak %{middle * 100f:0}'e kadar çıktı)");
        int points = match.ScoreOf(Team.Blue);
        await Until(() => match.ScoreOf(Team.Blue) > points, 4f);
        Check(match.ScoreOf(Team.Blue) > points, "bölge puanı konuğa ulaşıyor");
        Tell("bolge");
        await Until(() => _closed.Length > 0, 20f);
        await Seconds(0.3f);
        Check(_closed.Length > 0 && _main.Match is null && _closed.Split('\n').All(_main.Menu.Texts.Contains), $"oda sahibi çıkınca ana menüde haber verildi: \"{_closed}\"");
    }

    // ---------------------------------------------------------------- Kalabalık: konukları da yapay zekâ oynar

    /// <summary>
    /// Bu kadar geç (sn) ulaşan atışın geri çevrilmesi olağandır: oda sahibi rakibin son 0,75 saniyedeki yerlerine bakar,
    /// konuk da onu zaten 0,2 saniye geçmişten görür. Atış iletisi yolda üst üste kaybolursa bundan geç gelir.
    /// </summary>
    private const double LateShot = 0.5;
    private double _shotAge;
    private int[] _refused = new int[Enum.GetValues<Refusal>().Length];
    private readonly int[] _refusedLate = new int[Enum.GetValues<Refusal>().Length];

    private static string Reasons(IReadOnlyList<int> refused)
    {
        string[] names = ["hız", "atan yerinde değil", "taşımıyor", "bıçak uzağı", "hedef yerinde değil", "arada duvar", "tutarsız bildirim", "beklemesi bitmedi", "yükü yok", "kilitli", "önceki hayattan", "yeri yok"];
        string list = string.Join(", ", names.Zip(refused).Where(n => n.Second > 0).Select(n => $"{n.First} {n.Second}"));
        return list.Length > 0 ? list : "yok";
    }

    /// <summary>Konuk her atışından hemen önce yollar; iletiler sırayla geldiği için ardından işlenen atış budur.</summary>
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Shooting(double sent)
    {
        SettleShot();
        _shotAge = Time.GetUnixTimeFromSystem() - sent; // Bütün oyunlar aynı bilgisayardadır.
    }

    private void SettleShot()
    {
        int[] refused = [.. _main.Match?.Refused ?? _refused];
        if (_shotAge > LateShot) for (int i = 0; i < refused.Length; i++) _refusedLate[i] += refused[i] - _refused[i];
        _refused = refused;
    }

    private async Task Crowd()
    {
        int people = int.Parse(_args.GetValueOrDefault("kisi", "4"));
        GameSettings.PlayerName = _args.GetValueOrDefault("ad", "Oyuncu");
        GameSettings.Weapon = Arsenal.Mains[int.Parse(_args.GetValueOrDefault("sira", "0")) % Arsenal.Mains.Count].Kind;
        GameSettings.Pistol = Arsenal.Pistols[int.Parse(_args.GetValueOrDefault("sira", "0")) % Arsenal.Pistols.Count].Kind;
        Match match;
        if (Hosting)
        {
            int size = int.Parse(_args.GetValueOrDefault("takim", "4"));
            Check(await Net.HostAsync(OverEpic, new MatchSettings { Mode = _args.GetValueOrDefault("tur") == "deathmatch" ? GameMode.Deathmatch : GameMode.Conquest, TeamSize = size, TimeLimit = 42f }) is null, "oda kuruldu");
            GD.Print($"VERI oda {Net.RoomCode}");
            await Until(() => Net.Members.Count == people, 40f);
            Check(Net.Members.Count == people, $"{people} kişi odada");
            Net.Begin();
        }
        else Check(await Net.JoinAsync(_args["adres"]) is null, "odaya bağlanıldı");

        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        match = _main.Match!;
        var driver = new BotController();
        driver.Setup(match, match.LocalSoldier!, Difficulty.Hard);
        match.Player!.SetPhysicsProcess(false);
        match.LocalSoldier!.AddChild(driver);
        if (!Hosting) match.ShotFired += shot => { if (shot.Shooter == match.LocalSoldier) RpcId(1, MethodName.Shooting, Time.GetUnixTimeFromSystem()); };
        driver.OnSpawn(match.LocalSoldier.Cmd.Yaw);
        bool alive = true;
        await Frames(3); // Haritayı kuran uzun kare maçtan sayılmasın.
        _longest = 0.0;
        while (!match.Over && match.TimeLeft > -5f)
        {
            await Ticks(1);
            if (_main.Match != match) // Kapanan maçın süresi durur; beklenirse deneme hiç bitmezdi.
            {
                Check(false, $"maç bitmeden oda kapandı (maçta en uzun kare {_longest * 1000.0:0} ms)");
                return;
            }
            if (match.LocalSoldier.Alive && !alive) driver.OnSpawn(match.LocalSoldier.Cmd.Yaw);
            alive = match.LocalSoldier.Alive;
        }
        double frozen = _longest;
        await Seconds(0.8f);
        Check(match.Over, "maç süresi dolunca bitti");
        GD.Print($"  maçta en uzun kare {frozen * 1000.0:0} ms");
        string table = string.Join(",", match.Soldiers.OrderBy(s => s.Id).Select(s => $"{s.DisplayName}:{s.Kills}/{s.Assists}/{s.Deaths}/{s.Captures}")) + " " + string.Concat(match.Zones.Select(z => $"{z.Letter}{(z.Owner is { } o ? (int)o : "-")}"));
        // Deathmatch'te herkes kendi skorunu görür; ortak olan kazanan ile tablodur.
        GD.Print($"VERI sonuc {(match.Settings.Solo ? $"kazanan {match.Champion?.DisplayName ?? "yok"}" : $"{match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)}")} {table}");
        if (Hosting)
        {
            SettleShot();
            GD.Print($"  mermi {match.Shots}, isabet {match.Hits}, geri çevrilen {match.RejectedShots}, ölünce yolda kalan {match.LateShots}, en büyük paket {Net.LargestPacket} bayt");
            GD.Print($"  geri çevirme nedenleri: {Reasons(match.Refused)}; {LateShot} sn'den geç gelenler: {Reasons(_refusedLate)}");
            if (!match.Settings.Solo) Check(match.Soldiers.Sum(s => s.Captures) > 0, "bölgeler el değiştirdi");
            Check(match.RejectedShots - _refusedLate.Sum() <= match.Shots * 0.01f, "zamanında gelen atış seyrek geri çevriliyor");
        }
        else await Until(() => !Net.Active, 10f);
        if (Hosting) await Seconds(1.5f);
        await Net.LeaveAsync();
    }

    // ---------------------------------------------------------------- Oda sahibinin bilgisayarı sık sık donarsa

    /// <summary>
    /// Oda sahibi yarım saniyede bir 300 ms donar. Konuğun tam hızdaki atışı ve arka arkaya iki bombası kabul edilmeli,
    /// silahın hızını aşan atışları yine geri çevrilmeli.
    /// </summary>
    private async Task Freezing()
    {
        const float east = -Mathf.Pi / 2f;
        GameSettings.PlayerName = Hosting ? "Kurucu" : "Konuk";
        GameSettings.Weapon = WeaponKind.Carbine;
        WeaponSpec gun = Arsenal.Of(WeaponKind.Carbine);
        string? problem = Hosting ? await Net.HostAsync(false, new MatchSettings { TeamSize = 1 }) : await Net.JoinAsync(_args["adres"]);
        Check(problem is null, $"bağlantı kuruldu {problem}");
        if (Hosting)
        {
            GD.Print($"VERI oda {Net.RoomCode}");
            await Until(() => Net.Members.Count == 2, 40f);
            Net.Begin();
        }
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 40f);
        Match match = _main.Match!;
        Soldier me = match.LocalSoldier!, other = match.Soldiers.First(s => s != me);
        await Until(() => !match.Frozen, 8f);
        if (Hosting)
        {
            async Task<(int Accepted, int[] Refused, double Took)> Suffer(string word)
            {
                int shots = match.Shots;
                int[] before = [.. match.Refused];
                double began = Net.Now;
                Tell(word);
                for (int i = 0; i < 60 && !_heard.ContainsKey(word + "bitti"); i++)
                {
                    await Ticks(12);
                    System.Threading.Thread.Sleep(300);
                }
                await Hear(word + "bitti");
                double took = Net.Now - began;
                await Seconds(0.5f);
                return (match.Shots - shots, [.. match.Refused.Zip(before, (now, old) => now - old)], took);
            }

            await Hear("hazir", 45f);
            match.Teleport(me, Open + new Vector3(-6f, 0f, 0f), east);
            match.Teleport(other, Open, east); // Sırtı dönük: atışları kimseye değmez.
            await Seconds(1f);
            var fair = await Suffer("ates");
            int fired = int.Parse(await Hear("atesbitti"));
            GD.Print($"  tam hızda {fired} atış, kabul {fair.Accepted}; geri çevirme nedenleri: {Reasons(fair.Refused)}");
            Check(fired > 60 && fair.Accepted == fired, "oda sahibi donarken konuğun geçerli atışları geri çevrilmiyor");

            await Seconds(1f);
            var fast = await Suffer("hile");
            int sent = int.Parse(await Hear("hilebitti"));
            double most = 0.75 / (gun.FireInterval * 0.9) + 2.0 + fast.Took / (gun.FireInterval * 0.9);
            GD.Print($"  hileli {sent} atış, kabul {fast.Accepted} (silahın kendi hızıyla {fast.Took / gun.FireInterval:0}, üst sınır {most:0}); geri çevirme nedenleri: {Reasons(fast.Refused)}");
            Check(sent > most * 2.0 && fast.Accepted <= most && fast.Refused[(int)Refusal.Rate] >= sent - most, "silahın hızını aşan konuk donmada da geri çevriliyor");

            int thrown = match.Grenades.Thrown, refused = match.Grenades.Rejected;
            Tell("bomba");
            await Until(() => match.Grenades.Thrown > thrown, 5f);
            System.Threading.Thread.Sleep(700);
            await Hear("bombabitti");
            await Seconds(0.5f);
            Check(match.Grenades.Thrown - thrown == 2 && match.Grenades.Rejected - refused == 1, $"donma sırasında atılan ikinci bomba kabul, peş peşe üçüncü ret ({match.Grenades.Thrown - thrown} kabul, {match.Grenades.Rejected - refused} ret)");
            Tell("tamam");
            await Seconds(1f);
        }
        else
        {
            Tell("hazir");
            await Hear("ates");
            int shots = match.Shots;
            var fire = new SoldierCommand { Yaw = east, Pitch = 0.5f, Fire = true };
            for (int i = 0; i < 60 * 8; i++)
            {
                me.Weapon.Load(gun.MagazineSize, gun.StartReserve); // Doldurma molası verilmez: en zor durum.
                match.Player!.Scripted = fire;
                await Ticks(1);
            }
            match.Player!.Scripted = fire with { Fire = false };
            await Ticks(5);
            Tell("atesbitti", $"{match.Shots - shots}");

            await Hear("hile", 30f);
            var shot = new ShotInfo(me, me.EyePosition, me.EyePosition + Vector3.Up * 20f, Vector3.Up, null, false, gun.Kind);
            for (int i = 0; i < 60 * 5; i++)
            {
                Net.SendShot(shot, -1, false);
                await Ticks(1);
            }
            Tell("hilebitti", "300");

            await Hear("bomba", 30f);
            (Vector3 from, Vector3 velocity) = match.Grenades.Aim(me);
            Net.SendThrow((int)GrenadeKind.Frag, 1, from, velocity);
            await Seconds(GrenadeBelt.Lock + 0.02f);
            Net.SendThrow((int)GrenadeKind.Frag + 1, 2, from, velocity);
            Net.SendThrow((int)GrenadeKind.Frag + 2, 3, from, velocity);
            Tell("bombabitti");
            await Hear("tamam");
        }
        await Net.LeaveAsync();
    }

    // ---------------------------------------------------------------- Dolu maçta bekleyenler

    /// <summary>
    /// 1'e 1 maç sürerken iki kişi daha girer: biri boşalan yere geçer, öteki beklemeyi sürdürür. Üç konuğun adı aynıdır.
    /// Bekleyene, yer dolduktan sonra ve oda dağılmadan bakılır; giren konuk çıkınca yeri ona kalır.
    /// </summary>
    private async Task Waiting()
    {
        GameSettings.PlayerName = _args.GetValueOrDefault("ad", "Oyuncu");
        if (Hosting)
        {
            Check(await Net.HostAsync(OverEpic, new MatchSettings { TeamSize = 1 }) is null, "oda kuruldu");
            GD.Print($"VERI oda {Net.RoomCode}");
            await Until(() => Net.Members.Count == 2, 30f);
            Net.Begin();
            await Until(() => Net.Members.Count == 4, 30f);
            string[] names = Net.Members.Select(m => m.Name).ToArray();
            Check(names.Distinct().Count() == 4 && names.All(n => n.Length <= 14), $"aynı adlı oyuncular ayırt ediliyor: {string.Join(", ", names)}");
            Match match = _main.Match!;
            await Seconds(1f);
            Check(match.Slots.Count(s => s.Kind == SlotKind.Player) == 2, "dolu maça üçüncü kişi alınmadı");
            int first = Net.Members[1].Peer;
            Tell("yer-bosalt");
            await Until(() => Net.Members.All(m => m.Peer != first), 15f);
            await Until(() => match.Slots.Count(s => s.Kind == SlotKind.Player) == 2, 5f);
            Slot taken = match.Slots.First(s => s.Kind == SlotKind.Player && s.Peer != 1);
            Check(taken.Peer != first && Net.Members.Any(m => m.Peer == taken.Peer), $"boşalan yere bekleyen geçti ({taken.Name})");
            await Hear("girdim");
            Tell("doldu");
            await Hear("bekliyorum");
            Check(match.Slots.Count(s => s.Kind == SlotKind.Player) == 2 && match.Slots.Any(s => s.Peer == taken.Peer) && Net.Members.Count == 3, "yer dolunca öteki bekleyen alınmadı");
            Tell("bitti");
            await Seconds(1.5f);
            await Net.LeaveAsync();
            return;
        }

        int order = int.Parse(_args["sira"]);
        await Seconds((order - 1) * 3f);
        Check(await Net.JoinAsync(_args["adres"]) is null, "odaya bağlanıldı");
        if (order == 1)
        {
            await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
            Check(_main.Match?.LocalSoldier is not null, "maça girildi");
            await Hear("yer-bosalt", 40f);
            await Net.LeaveAsync();
            return;
        }
        await Hear("yer-bosalt", 40f);
        bool Playing() => _main.Match?.LocalSoldier is { Alive: true };
        await Until(() => Playing() || _heard.ContainsKey("doldu"), 20f);
        if (Playing())
        {
            Check(_main.Match!.LocalSoldier!.DisplayName == Net.Members.First(m => m.Peer == Multiplayer.GetUniqueId()).Name, "bekleyen oyuncu maça girdi");
            Tell("girdim");
        }
        else
        {
            await Seconds(1f);
            Check(_main.Match is null && Net.Members.Any(m => m.Peer == Multiplayer.GetUniqueId()), "yer olmayınca odada beklemeyi sürdürüyor");
            Tell("bekliyorum");
        }
        await Hear("bitti", 20f);
    }

    // ---------------------------------------------------------------- Oda sahibinin oyunu çökerse

    private async Task Crash()
    {
        GameSettings.PlayerName = _args.GetValueOrDefault("ad", "Oyuncu");
        if (Hosting)
        {
            Check(await Net.HostAsync(OverEpic, new MatchSettings { TeamSize = 2 }) is null, "oda kuruldu");
            GD.Print($"VERI oda {Net.RoomCode}");
            await Until(() => Net.Members.Count == 2, 30f);
            Net.Begin();
            await Hear("hazir");
            await Seconds(1f);
            GD.Print("SONUÇ: TAMAM (oyun şimdi zorla kapatılıyor)");
            await Seconds(0.2f);
            OS.Kill(OS.GetProcessId());
            return;
        }
        string closed = "";
        Net.Closed += reason => closed = reason;
        Check(await Net.JoinAsync(_args["adres"]) is null, "odaya bağlanıldı");
        await Until(() => _main.Match?.LocalSoldier is { Alive: true }, 20f);
        Tell("hazir");
        float waited = 0f;
        await Until(() =>
        {
            waited = Mathf.Max(waited, Net.Silence);
            return closed.Length > 0;
        }, 25f);
        await Seconds(0.3f);
        Check(closed.Length > 0 && _main.Match is null && closed.Split('\n').All(_main.Menu.Texts.Contains), $"bağlantı kopunca menüye dönüldü: \"{closed}\"");
        Check(waited is > 1f and < 11f, $"donmuş maçta en çok {waited:0.0} sn beklendi");
    }

    // ---------------------------------------------------------------- Hata iletileri

    private async Task Problems()
    {
        Check(Net.CleanCode(" k7m-2qx ") == "K7M2QX", "kod küçük harf, boşluk ve çizgiyle de okunur");
        Check(Enumerable.Range(0, 200).Select(_ => Net.NewCode()).All(c => c.Length == 6 && Net.CleanCode(c) == c) , "oda kodları 6 harf/rakam");
        string? problem = await Net.JoinAsync("ab");
        Check(problem?.Contains("6 harf") == true, $"eksik kod: \"{problem}\"");
        problem = await Net.JoinAsync("127.0.0.1:7999");
        Check(problem?.Contains("bulunamadı") == true && !Net.Active, $"kapalı adres: \"{problem}\"");
        bool ready = EpicAccess.Configured;
        problem = ready ? null : await Net.JoinAsync("K7M2QX");
        Check(ready || problem?.Contains("epic.cfg") == true, ready ? "epic.cfg dolu" : $"Epic bilgisi yokken: \"{problem}\"");
        if (!ready) return;
        problem = await Net.HostAsync(true, new MatchSettings());
        Check(problem is null, $"internet odası kuruldu, kod {Net.RoomCode} {problem}");
        string code = Net.RoomCode;
        await Net.LeaveAsync();
        problem = await Net.HostAsync(true, new MatchSettings());
        Check(problem is null && Net.RoomCode == code, $"oda yeniden kurulunca kod aynı kalır ({Net.RoomCode}) {problem}");
        bool renewed = await Net.RenewCodeAsync();
        string next = Net.RoomCode;
        Check(renewed && next != code && next.Length == 6, $"istenince kod değişir ({code} → {next})");
        await Net.LeaveAsync();
        problem = await Net.HostAsync(true, new MatchSettings());
        Check(problem is null && Net.RoomCode == next, "yeni kod da kalıcıdır");
        await Net.LeaveAsync();
    }
}
