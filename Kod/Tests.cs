using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Komut satırından çalışan testler (oyunda görünmez). Bugünkü Türkçeyle koşar; --dil=gokturk çevirir.
///   -- --test=kurallar                         hareket, silah ve hasar kuralları
///   -- --test=silahlar                         ağır silahlar: denge tablosu, saçma, doldurma, ağ, eldeki duruş, botlar
///   -- --test=botlar --takim=8 --sure=180      yalnız botlarla hızlandırılmış maç (--tur=kapmaca/deathmatch, --zorluk=0/1/2)
///   -- --test=deathmatch                       herkesin tek olduğu türün kuralları ve doğuş yerleri
///   -- --test=yerdeki                          yere düşen silahlar: düşme, kaybolma, alma, oda sahibinin denetimi
///   -- --test=asist                            asist: hasar payı, sıralama ve ekrandaki yazılar
///   -- --test=bicak                            yuvalar (1-2-3-4, Q), bıçak, tabanca ve ölünce silah seçme (KnifeTests.cs)
///   -- --test=dagilim                          botların haritaya dağılımı: üste kalma, yığılma, yollar, takım değişimi (BotSpreadTests.cs)
///   -- --test=karakter                         karakter seçimi, botlara dağıtımı ve ekranı (CharacterChoiceTests.cs)
///   -- --test=yetenek                          yetenekler: sayılar, hasar sırası, kor, yük, ölüm, botlar (SkillTests.cs; resim: yetenekresim, ağ: yetenekoda)
///   -- --test=yetenektoygar                    TOYGAR; bütün haritalarda fırlayış: yetenekfirlama (SkillToygarTests.cs; resim: yetenektoygarresim, ağ: yetenektoygaroda)
///   -- --test=yetenekbot                       botların yeteneklere karşılığı ve doğuş süzgeci (BotAnswerTests.cs)
///   -- --test=yolkesen                         yolda kıpırdamadan duran oyuncu: takılma sayısı ve yerleri (BotBlockTests.cs)
///   -- --test=yetenekdenge --csv=C:/...csv     yeteneklerin dengesi: bot maçları (SkillBalanceTests.cs; hesabı Test/denge.py)
///   -- --test=… --yetenek                      öbür denemeler de yetenekler açıkken koşar
///   -- --test=takim                            maç sürerken takım değiştirme ve bot rozetleri (TeamTests.cs)
///   -- --test=muzik                            maç sonu müziği: üç türde kazanma, kaybetme, beraberlik ve susması
///   -- --test=ses                              kayıtlar, adım, zıplama ve silah sesleri, sesin yönü, uzaklığı ve duvar arkası
///   -- --test=dmresim --klasor=C:/...          Deathmatch ekranları ve görüş açıları (pencere ister)
///   -- --test=seviye                           kolay, orta ve zor botların gücü
///   -- --test=girdi                            klavye, fare ve duraklatma (pencere ister)
///   -- --test=tepki                            tıklamadan atışa süre, zıplama hızı, ağ gecikme payı (ResponseTests.cs)
///   -- --test=resim --klasor=C:/...            oyun içi ekran görüntüleri (pencere ister)
///   -- --test=gosterge --klasor=C:/...         kapmaca göstergeleri ve silah seçimi (pencere ister)
///   -- --test=liste                            sağ alttaki silah listesi (--klasor verilirse resimli)
///   -- --test=yerlesim                         göstergelerin yerleri: üç oyun türünde hiçbiri ötekine değmez (--klasor verilirse resimli)
///   -- --test=silah --klasor=C:/...            eldeki silahın bütün hareketleri (pencere ister)
///   -- --test=elde                             silahın, bıçağın ve bombanın ekranda duruşu, kesik yerler (HoldTests.cs)
///   -- --test=ekranlar --klasor=C:/...         menü, oda ve sonuç ekranları (pencere ister)
///   -- --test=durus                            kayma, sıçrama ve iniş duruşları (PoseTests.cs), gövdenin dikliği (StanceTests.cs)
///   -- --test=film --klasor=C:/...          askerin hareketlerini kare kare dosyaya yazar (FilmTests.cs)
///   -- --test=dil                              sözlük, dil değişimi ve bütün ekranların öz Türkçesi (--klasor verilirse resimli)
///   -- --test=hiz                              8'e 8 maçta kare hızı (pencere ister)
///   -- --test=olcek                           askerin boyu, geçitlerin yüksekliği, siperler ve doğuş yerleri (ScaleTests.cs)
///   -- --test=kare --csv=C:/...csv             altı noktada kare hızı, --akici seçenekleri tek tek (pencere ister, SpeedTests.cs)
///   -- --test=olcu [--tara=1]                  altı noktada çizim ve üçgen sayısı, pencere açmadan (ViewTests.cs)
///   -- --test=gezinti, --test=bakis           haritanın her noktasında düşme, takılma ve çökme arar (WalkTests.cs)
///   -- --test=nisangah                         nişangâh seçenekleri, kodları ve ekranı (--klasor verilirse resmini pencere açmadan çizer)
///   -- --test=bomba                            dört bomba, botların atışı ve oda sahibinin denetimi (GrenadeTests.cs)
///   -- --test=harita2                          harita denetimi ve harita değiştirme (MapTests.cs); --harita=1 her testte başka haritayı seçer
///   -- --test=tablo                            üslerin duvarındaki tablolar (PaintingTests.cs, --klasor verilirse resimli)
///   -- --test=ikibolge                         iki bölgeli kapmaca: puan, ekran, paket, bot maçı (ZoneTests.cs)
///   -- --test=nisangahresmi                    crosshair önizlemesinin arkasındaki oyun resimleri (CrosshairTests.cs, pencere ister)
///   -- --test=kartresmi                        harita kartlarının resmi (MapPictures.cs, pencere ister)
///   -- --test=guncelleme                       oyunun kendini güncellemesi (--klasor verilirse resimli)
///   -- --test=acilis                           oyunun açılışı: sırayla logolar ve resimler, süreleri, tuşla geçme (OpeningTests.cs)
///   -- --test=kayit                            hata kaydı: hatalar, donma, gizlilik, dosya düzeni (JournalTests.cs)
///   -- --test=macuyari                         macOS izin uyarısı, her bilgisayarda zorlanır (MacNoticeTests.cs; --klasor verilirse resimli)
/// Testlerde kayıt tutulmaz; istenirse --kayit=C:/... klasörüne yazılır.
///   -- --test=atissesi                         her silahın ateş sesi: başlaması, gürlüğü, kırpılması, uzaktan ve ağdan duyulması (SoundTests.cs)
///   -- --test=dogrula                          dosya doğrulama, ayar sıfırlama, eski ayar dosyası ve kare sınırı
///   -- --test=yuk --sure=20                    işlemcinin bir kareye harcadığı süre ve ayrılan bellek (--fixed-fps 60 ile)
/// </summary>
public partial class Tests : Node
{
    private readonly Dictionary<string, string> _args = [];
    private Main _main = null!;
    private int _failed;
    private readonly ErrorCounter _errors = new();

    /// <summary>Testler fareyi yakalamasın (girdi testi dışında).</summary>
    public static bool Quiet { get; private set; }

    public void Setup(Main main, string[] args)
    {
        _main = main;
        foreach (string arg in args)
        {
            string[] parts = arg.TrimStart('-').Split('=', 2);
            _args[parts[0]] = parts.Length > 1 ? parts[1] : "";
        }
        Quiet = _args["test"] != "girdi";
        if (_args.TryGetValue("kalite", out string? quality)) TownLight.Quality = (Quality)int.Parse(quality); // 0 düşük, 1 orta, 2 yüksek
        GameSettings.ReadOnly = true;
        if (_args["test"].StartsWith("yetenek") || _args.ContainsKey("yetenek")) Skills.Turn(true); // Teslimde kapalıdır; yalnız bu denemeler açar.
        if (_args["test"] != "macuyari") EpicAccess.MacMayAsk = false; // Mac'teki bağlantı denemeleri düğme bekleyip takılmasın.
        (GameSettings.Weapon, GameSettings.Pistol) = (WeaponKind.Carbine, WeaponKind.Pistol); // Denemeler BOZKURT ve ATMACA'nın sayılarıyla ölçer.
        GameSettings.Language = _args.GetValueOrDefault("dil") == "gokturk" ? Language.Gokturk : Language.Turkish;
    }

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        OS.AddLogger(_errors);
        try
        {
            await Ticks(5);
            // Botların yol ağı ilk karelerde hazır olmayabilir; hazır olmadan sorulan yol boş döner.
            await Until(() => NavigationServer3D.MapGetIterationId(_main.Map.NavigationMap) > 1, 10f);
            switch (_args["test"])
            {
                case "kurallar": await Rules(); break;
                case "kapmaca": await Zones(); break;
                case "ikibolge": await ZonePair(); break;
                case "bicak": await Slots(); break;
                case "bicaklar": await KnifeLooks(); break;
                case "desen": await Skins(); break;
                case "desenresim": await SkinLook(); break;
                case "bayrak": await Flags(); break;
                case "yerdeki": await Dropped(); break;
                case "muzik": await Music(); break;
                case "ses": await Hear(); break;
                case "atissesi": await GunLevels(); break;
                case "takim": await Sides(); break;
                case "karakter": await Casts(); break;
                case "karakterekran": Skills.Turn(true); await InBoth(CastSheets); break;
                case "yetenek": await SkillsAll(); break;
                case "yetenekceri": await CeriSkills(); break;
                case "yetenektunga": await TungaSkills(); break;
                case "yetenekgoz": await SightSkills(); break;
                case "yetenekresimp2": await ThingPictures(); break;
                case "yetenekresimp3": await SightPictures(); break;
                case "yetenekresim": await SkillPictures(); break;
                case "yeteneknesne": await ThingRoom(); break;
                case "yetenekgozcu": await SightRoom(); break;
                case "yetenekoda": await SkillRoom(); break;
                case "yetenekkarma": await MixedSkills(); break;
                case "yetenekbot": await BotAnswers(); break;
                case "yetenekdenge": await SkillBalance(); break;
                case "yolkesen": await Blocked(); break;
                case "yetenekkarmaoda": await MixedRoom(); break;
                case "yetenektoygar": await ToygarAll(); break;
                case "yetenekfirlama": await DashEverywhere(); break;
                case "yetenektoygarresim": await ToygarPictures(); break;
                case "yetenektoygaroda": await ToygarRoom(); break;
                case "yetenekbarlas": await (_args.ContainsKey("rol") ? BarlasRoom() : BarlasAlone()); break;
                case "yetenekbarlasgoz": await BarlasView(); break;
                case "yetenekbarlasresim": await BarlasPictures(); break;
                case "deathmatch": await Alone(); break;
                case "asist": await AssistRules(); break;
                case "dmresim": await InBoth(AloneLook); break;
                case "seviye": await Levels(); break;
                case "tanitim": await Trailer(); break;
                case "asker": await SoldierLook(); break;
                case "ayak": await Slide(); break;
                case "karakterler": await Wardrobe(); break;
                case "olcek": await Proportions(); break;
                case "durus": await Stances(); break;
                case "film": await Film(); break;
                case "gezinti": await Walk(); break;
                case "tablo": await PaintingCheck(); break;
                case "harita2": await MapCheck(); break;
                case "kartresmi": await CardPictures(); break;
                case "nisangahresmi": await CrosshairGrounds(); break;
                case "dokum": await Dump(); break;
                case "bakis": await Gaze(); break;
                case "yollar": await Paths(); break;
                case "isaret": Marks(); break;
                case "dayan": await Endure(); break;
                case "onalti": await Formation(); break;
                case "botlar": await Bots(); break;
                case "dagilim": await Dispersal(); break;
                case "girdi": await RealInput(); break;
                case "tepki": await Response(); break;
                case "resim": await Pictures(); break;
                case "gosterge": await InBoth(HudStates); break;
                case "liste": await InBoth(GunList); break;
                case "yerlesim": await InBoth(Arrangement); break;
                case "silah": await Hands(); break;
                case "silahlar": await Arms(); break;
                case "elde": await Hold(); break;
                case "modeller": await Models(); break;
                case "modelyuk": await ModelLoads(); break;
                case "cephane": await Arsenals(); break;
                case "gizli": await Hidden(); break;
                case "secme": await InBoth(PickerLook); break;
                case "sacma": await Pellets(); break;
                case "ekranlar": await InBoth(Screens); break;
                case "acilis": await Beginning(); break;
                case "dil": await Tongues(); break;
                case "hiz": await Speed(); break;
                case "olcu": await Measure(); break;
                case "kare": await Frames(); break;
                case "guncelleme": await Updating(); break;
                case "kayit": await Journals(); break;
                case "macuyari": await MacNotice(); break;
                case "nisangah": await Crosshairs(); break;
                case "dogrula": await Checking(); break;
                case "yuk": await Load(); break;
                case "sayim": await Costs(); break;
                case "bomba": await Bombs(); break;
                case "bombaoda": await BombRoom(); break;
                case "oda": await Room(); break;
                case "kalabalik": await Crowd(); break;
                case "bekleyen": await Waiting(); break;
                case "kopma": await Crash(); break;
                case "donma": await Freezing(); break;
                case "kod": await Code(); break;
                case "baglanti": await Problems(); break;
                default: Check(false, $"bilinmeyen test: {_args["test"]}"); break;
            }
        }
        catch (Exception e)
        {
            _failed++;
            GD.PrintErr(e);
        }
        OS.RemoveLogger(_errors);
        Check(_errors.Count == 0, _errors.Count == 0 ? "çalışırken hata çıkmadı" : $"{_errors.Count} hata çıktı, ilki: {_errors.First}");
        GD.Print(_failed == 0 ? "SONUÇ: TAMAM" : $"SONUÇ: {_failed} HATA");
        GetTree().Quit(_failed == 0 ? 0 : 1);
    }

    // ---------------------------------------------------------------- Kurallar

    /// <summary>Meydanın duvar dibindeki düz ve boş şerit; +X yönünde uzanır.</summary>

    private async Task Rules()
    {
        // Paketleme betikleri bu denemeyi paketten çıkan oyunda koşar.
        if (OS.HasFeature("template"))
            foreach (Characters.Look shut in Estergon.Characters.All.Where(c => !c.Ready))
                Check(!SealedModel.Has(shut.File) && !ResourceLoader.Exists($"res://Varliklar/asker/{shut.File}.res") && !ResourceLoader.Exists($"res://Varliklar/ekran/karakter/{shut.File}.webp"), $"{shut.Name} kapalı, dosyaları pakette yok");

        SpeedUp(8);
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 }, captureMouse: false);
        Soldier me = match.LocalSoldier!, enemy = match.Soldiers[1];
        PlayerController player = match.Player!;
        WeaponSpec gun = me.Weapon.Spec;
        Silence(match); // Rakip sabit hedef olsun.
        await Until(() => !match.Frozen, 5f);
        Unmarked(match);

        const float east = -Mathf.Pi / 2f; // +X yönü
        Vector3 start = Open;

        async Task<float> Travel(SoldierCommand cmd, int ticks)
        {
            me.Spawn(start, east);
            player.OnSpawn(east);
            player.Scripted = new SoldierCommand { Yaw = east };
            await Ticks(20);
            player.Scripted = cmd;
            await Ticks(20); // hızlansın
            Vector3 from = me.GlobalPosition;
            await Ticks(ticks);
            return from.DistanceTo(me.GlobalPosition) / (ticks / 60f);
        }

        var forward = new Vector2(0f, -1f);
        Near(await Travel(new SoldierCommand { Yaw = east, Move = forward }, 60), 7.8f, 0.1f, "başka tuşa basmadan hız");
        Near(await Travel(new SoldierCommand { Yaw = east, Move = forward, Silent = true }, 60), 5.6f, 0.1f, "Shift ile sessiz ilerleme hızı");
        Check(me.Silent, "Shift basılıyken sessiz");
        Near(await Travel(new SoldierCommand { Yaw = east, Move = forward, Aim = true }, 60), Soldier.AimSpeed, 0.1f, "nişanda hız");
        Near(await Travel(new SoldierCommand { Yaw = east, Move = forward, Aim = true, Silent = true }, 60), Soldier.AimSpeed, 0.1f, "sessizken nişanda hız");
        Check(me.Silent && me.AimAmount > 0.99f, "sessiz ilerlerken nişan alınır");
        Near(await Travel(new SoldierCommand { Yaw = east, Move = forward, Crouch = true }, 60), Soldier.CrouchSpeed, 0.1f, "eğilerek hız");
        Check(me.Crouching && me.EyeHeight < 1.15f * Soldier.Scale, $"eğilince göz alçalır ({me.EyeHeight:0.00} m)");

        // Kayma: bir kez olur, bittikten 3 saniye sonra yeniden kayılır.
        me.Spawn(start, east);
        player.OnSpawn(east);
        player.Scripted = new SoldierCommand { Yaw = east };
        await Ticks(20);
        Vector3 slideFrom = me.GlobalPosition;
        player.Scripted = new SoldierCommand { Yaw = east, Move = forward, Slide = true }; // Tuşa sürekli basılıyor.
        int slides = 0, began = -1, ended = -1, again = -1;
        float far = 0f;
        for (int tick = 0; tick < 300; tick++)
        {
            bool was = me.Sliding;
            if (ended >= 0 && tick % 40 == 0) player.Scripted = new SoldierCommand { Yaw = player.Scripted!.Value.Yaw + Mathf.Pi, Move = forward, Slide = true }; // Duvara varmasın
            await Ticks(1);
            if (me.Sliding && !was) { slides++; if (slides == 1) began = tick; else if (slides == 2) again = tick; }
            if (!me.Sliding && was && ended < 0) { ended = tick; far = slideFrom.DistanceTo(me.GlobalPosition); player.Scripted = new SoldierCommand { Yaw = east + Mathf.Pi, Move = forward, Slide = true }; }
        }
        Near((ended - began) / 60f, Soldier.SlideTime, 0.06f, "kayma süresi");
        Check(far is > 3.5f and < 7f, $"kayma {far:0.0} m ilerletir");
        Near((again - ended) / 60f, Soldier.SlideRest, 0.08f, "yeniden kaymak için bekleme");

        me.Spawn(start, east);
        player.Scripted = new SoldierCommand { Yaw = east };
        await Ticks(20);
        float ground = me.GlobalPosition.Y, peak = ground;
        player.Scripted = new SoldierCommand { Yaw = east, Jump = true };
        await Ticks(2);
        player.Scripted = new SoldierCommand { Yaw = east };
        for (int i = 0; i < 60; i++) { await Ticks(1); peak = Mathf.Max(peak, me.GlobalPosition.Y); }
        Check(peak - ground is > 0.8f * Soldier.Scale and < 1.05f * Soldier.Scale, $"zıplama yüksekliği {peak - ground:0.00} m");
        Check(me.IsOnFloor(), "zıpladıktan sonra yere iner");

        // Silah: 10 m ötedeki sabit rakibe nişan al.
        me.Spawn(start, east);
        enemy.Spawn(start + new Vector3(10f, 0f, 0f), -east);
        await Ticks(110); // doğuş koruması bitsin
        SoldierCommand AimAt(Vector3 point)
        {
            Vector3 to = point - me.EyePosition;
            return new SoldierCommand { Yaw = Mathf.Atan2(-to.X, -to.Z), Pitch = Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()), Aim = true };
        }
        player.Scripted = AimAt(enemy.ChestPosition);
        await Ticks(20);
        Near(me.AimAmount, 1f, 0.01f, "nişan tam oturur");
        player.Scripted = AimAt(enemy.ChestPosition) with { Fire = true };
        await Ticks(1);
        player.Scripted = AimAt(enemy.ChestPosition);
        await Ticks(2);
        Near(enemy.Health, 100f - gun.Damage(10f, false), 0.6f, "gövde vuruşu hasarı");
        Check(me.Weapon.Magazine == gun.MagazineSize - 1, "tek dokunuş tek mermi");

        await Ticks(8); // iki mermi arası süre dolsun
        float before = enemy.Health;
        player.Scripted = AimAt(enemy.EyePosition) with { Fire = true };
        await Ticks(1);
        player.Scripted = AimAt(enemy.ChestPosition);
        await Ticks(2);
        Near(before - enemy.Health, gun.Damage(10f, true), 1f, "kafa vuruşu iki kat");

        player.Scripted = AimAt(enemy.ChestPosition) with { Fire = true };
        await Until(() => !enemy.Alive, 3f);
        Check(!enemy.Alive && me.Kills == 1 && match.ScoreOf(Team.Blue) == 1, "öldürme skora yazılır");
        await Until(() => me.Weapon.Reloading, 5f);
        Check(me.Weapon.Magazine == 0, "şarjör bitince kendiliğinden değişir");
        player.Scripted = new SoldierCommand { Yaw = east };
        await Until(() => !me.Weapon.Reloading, 4f);
        Check(me.Weapon.Magazine == gun.MagazineSize, "şarjör dolar");
        Check(me.Weapon.Reserve == gun.StartReserve - gun.MagazineSize, $"yedekten düşer ({me.Weapon.Reserve})");
        await Until(() => enemy.Alive, 6f);
        Check(enemy.Alive && enemy.Health >= Soldier.MaxHealth, "rakip tam canla yeniden doğar");

        var fresh = new Weapon();
        fresh.Equip(WeaponKind.Sniper);
        while (!fresh.Tick(1f / 60f, new SoldierCommand { Fire = true }, true)) { }
        Near(fresh.SpreadDegrees(0f, 1f), 0f, 0.001f, "atıştan hemen sonra da dürbünlü mermi sapmaz");
        Check(fresh.SpreadDegrees(0f, 0f) > 1f, "keskin nişancı dürbünsüz sapar");
        foreach (WeaponSpec spec in Arsenal.All.Where(s => s.Class != GunClass.Sniper))
        {
            fresh.Equip(spec.Kind);
            Check(fresh.SpreadDegrees(0f, 0f) == 0f && fresh.SpreadDegrees(1f, 0f) > 3f, $"{spec.Name}: mermi sekmez, yalnız zıplama saptırır");
        }

        // Atış hızı
        me.Spawn(start, east);
        int shots = match.Shots;
        player.Scripted = new SoldierCommand { Yaw = east, Fire = true };
        await Ticks(120);
        Near(match.Shots - shots, 120f / 60f / gun.FireInterval, 1.1f, "2 saniyede atış sayısı");

        // Siper mermiyi keser
        me.Spawn(Place.Cover.Near, Mathf.Pi);
        enemy.Spawn(Place.Cover.Behind, 0f);
        await Ticks(110);
        player.Scripted = AimAt(enemy.GlobalPosition + Vector3.Up * 0.5f) with { Fire = true };
        await Ticks(40);
        Check(enemy.Health >= Soldier.MaxHealth, "siper arkasındaki vurulmaz");

        await Moving(match);

        // Basamağa takılmaz
        (Vector3 foot, float uphill) = Place.Step;
        me.Spawn(foot, uphill);
        player.Scripted = new SoldierCommand { Yaw = uphill };
        await Ticks(20);
        player.Scripted = new SoldierCommand { Yaw = uphill, Move = forward };
        await Ticks(60);
        Vector3 climbed = me.GlobalPosition - foot;
        Check((climbed with { Y = 0f }).Length() > 3.8f && climbed.Y > 0.15f, $"basamağa takılmadan çıkılır ({(climbed with { Y = 0f }).Length():0.0} m ileri, {climbed.Y:0.00} m yukarı)");

        // Can yenilenmesi
        me.Spawn(start, east);
        player.Scripted = new SoldierCommand { Yaw = east };
        await Ticks(100);
        match.ApplyDamage(enemy, me, 60f, false);
        Near(me.Health, 40f, 0.1f, "hasar cana işler");
        await Ticks(60 * 9);
        Near(me.Health, 100f, 0.1f, "can bir süre sonra yenilenir");

        // Yol bulma: her iki takım her önemli noktaya ulaşabilmeli
        int unreachable = 0;
        foreach (Team team in new[] { Team.Blue, Team.Red })
        foreach (Vector3 spawn in _main.Map.SpawnsOf(team))
        foreach (Vector3 spot in _main.Map.HotSpots)
        {
            Vector3[] path = NavigationServer3D.MapGetPath(_main.Map.NavigationMap, spawn, spot, true);
            if (path.Length > 1 && path[^1].DistanceTo(spot) < 1.3f) continue;
            if (unreachable++ < 6) GD.Print($"  yol yok: {spawn} -> {spot}, son: {(path.Length > 0 ? path[^1] : "boş")}");
        }
        Check(unreachable == 0, $"tüm doğuş noktalarından tüm hedeflere yol var ({_main.Map.HotSpots.Count} hedef)");
    }

    // ---------------------------------------------------------------- Klavye ve fare

    private async Task RealInput()
    {
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 1 });
        Soldier me = match.LocalSoldier!;
        foreach (BotController bot in match.Soldiers[1].GetChildren().OfType<BotController>()) bot.SetPhysicsProcess(false);
        await Until(() => !match.Frozen, 5f);
        me.Spawn(Open, -Mathf.Pi / 2f);
        match.Player!.OnSpawn(-Mathf.Pi / 2f);
        await Ticks(5);
        Check(Input.MouseMode == Input.MouseModeEnum.Captured, "maçta fare yakalanır");

        Key crouch = OS.HasFeature("macos") ? Key.Alt : Key.Ctrl; // GameSettings.RegisterInput
        void Press(Key key, bool down) => Input.ParseInputEvent(new InputEventKey
        {
            PhysicalKeycode = key, Keycode = key, Pressed = down, // Gerçek klavyede basılı değiştirici tuş öteki tuşların olayında da yazar.
            AltPressed = Input.IsPhysicalKeyPressed(Key.Alt), CtrlPressed = Input.IsPhysicalKeyPressed(Key.Ctrl), ShiftPressed = Input.IsPhysicalKeyPressed(Key.Shift),
        });
        static void Click(MouseButton button, bool down) => Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = down });

        Vector3 from = me.GlobalPosition;
        Press(Key.W, true);
        await Ticks(40);
        Near(me.HorizontalSpeed, Soldier.RunSpeed, 0.1f, "başka tuşa basmadan tam hız");
        Press(Key.Shift, true);
        await Ticks(12);
        Near(me.HorizontalSpeed, Soldier.SilentSpeed, 0.1f, "Shift basılıyken sessiz hız");
        Check(me.Silent, "Shift sessiz ilerletir");
        Press(Key.Shift, false);
        Press(Key.W, false);
        await Ticks(12);
        Check(me.GlobalPosition.X - from.X > 2f && !me.Silent, $"W ileri götürür ({me.GlobalPosition.X - from.X:0.0} m)");
        from = me.GlobalPosition;
        Press(Key.D, true);
        await Ticks(25);
        Press(Key.D, false);
        await Ticks(12);
        Check(me.GlobalPosition.Z - from.Z > 0.8f, "D sağa götürür");

        float yaw = me.Cmd.Yaw, pitch = me.Cmd.Pitch;
        Input.ParseInputEvent(new InputEventMouseMotion { Relative = new Vector2(200f, -100f), ScreenRelative = new Vector2(200f, -100f) });
        await Ticks(4);
        float turn = PlayerController.RadiansPerPixel * GameSettings.Sensitivity, right = -Mathf.AngleDifference(yaw, me.Cmd.Yaw), up = me.Cmd.Pitch - pitch;
        Check(Mathf.Abs(right - 200f * turn) < 0.005f, $"fare sağa: hassasiyet kadar sağa döner ({Mathf.RadToDeg(right):0.0}°)");
        Check(Mathf.Abs(up - 100f * turn) < 0.005f, $"fare yukarı: hassasiyet kadar yukarı bakar ({Mathf.RadToDeg(up):0.0}°)");

        Click(MouseButton.Right, true);
        await Ticks(15);
        Check(me.AimAmount > 0.9f, "sağ tık nişan aldırır");
        ulong pressed = Engine.GetPhysicsFrames();
        Click(MouseButton.Left, true);
        await Ticks(20);
        Click(MouseButton.Left, false);
        Click(MouseButton.Right, false);
        ulong held = Engine.GetPhysicsFrames() - pressed;
        await Ticks(3);
        Check(me.Weapon.Magazine is > 24 and < 30, $"sol tık ateş eder ({30 - me.Weapon.Magazine} mermi, {held} adım)");
        Press(Skills.On ? Key.V : Key.R, true);
        await Ticks(4);
        Press(Skills.On ? Key.V : Key.R, false);
        Check(me.Weapon.Reloading, "R şarjör değiştirir");
        Press(crouch, true);
        await Ticks(20);
        Check(me.Crouching, $"{crouch} eğilir");
        Press(Key.Space, true);
        await Ticks(6);
        Press(Key.Space, false);
        Check(!me.IsOnFloor() && me.Crouching, $"{crouch} basılıyken Boşluk zıplatır, eğik kalır");
        await Until(() => me.IsOnFloor(), 2f);
        Press(crouch, false);
        await Ticks(20);
        Press(Key.W, true);
        Press(Key.C, true);
        await Ticks(6);
        Check(me.Sliding, "yürürken C kaydırır");
        await Ticks(60);
        Check(!me.Sliding, "C basılı kalınca kayma yinelenmez");
        Press(Key.C, false);
        Press(Key.W, false);

        async Task Escape()
        {
            Press(Key.Escape, true);
            await Ticks(4);
            Press(Key.Escape, false);
            await Ticks(4);
        }
        await Escape();
        Check(GetTree().Paused && Input.MouseMode == Input.MouseModeEnum.Visible, "Esc duraklatır ve fareyi bırakır");
        await Escape();
        Check(!GetTree().Paused && Input.MouseMode == Input.MouseModeEnum.Captured, $"Esc devam ettirir (duraklı: {GetTree().Paused}, fare: {Input.MouseMode}, pencere önde: {GetWindow().HasFocus()})");
        _main.ShowMenu();
        await Ticks(5);
        Check(_main.Match is null && Input.MouseMode == Input.MouseModeEnum.Visible, "menüye dönülür");
        _main.StartMatch(new MatchSettings { TeamSize = 2 });
        await Ticks(10);
        Check(_main.Match!.Soldiers.Count == 4, "yeni maç açılır");
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    // ---------------------------------------------------------------- Botlar

    private async Task Bots()
    {
        int size = int.Parse(_args.GetValueOrDefault("takim", "8"));
        float seconds = float.Parse(_args.GetValueOrDefault("sure", "180"));
        var difficulty = (Difficulty)int.Parse(_args.GetValueOrDefault("zorluk", "1"));
        SpeedUp(int.Parse(_args.GetValueOrDefault("hiz", "30")));

        GameMode mode = _args.GetValueOrDefault("tur") switch { "kapmaca" => GameMode.Conquest, "deathmatch" => GameMode.Deathmatch, _ => GameMode.TeamBattle };
        bool zones = mode == GameMode.Conquest;
        Match match = _main.StartMatch(new MatchSettings { Mode = mode, TeamSize = size, Difficulty = difficulty, AllBots = true, TimeLimit = seconds }, captureMouse: false);
        var taken = new int[match.Map.Plan.Zones.Length];
        var held = new float[taken.Length];
        var kills = new int[Arsenal.All.Count];
        var used = new float[Arsenal.All.Count];
        match.ZoneChanged += c => { if (c.Owner is not null) taken[c.Zone.Index]++; };
        int early = 0, deaths = 0;
        match.Damaged += d =>
        {
            if (!d.Fatal) return;
            deaths++;
            if (d.Victim.Age < 4f) early++;
            if (d.Attacker != d.Victim) kills[(int)d.Kind]++;
        };
        var distance = new float[size * 2];
        Vector3[] last = match.Soldiers.Select(s => s.GlobalPosition).ToArray();
        int outside = 0, ticks = 0;
        var steps = new List<double>();
        ulong started = Time.GetTicksUsec(), previous = started;
        while (!match.Over && Time.GetTicksUsec() - started < 120_000_000)
        {
            await Ticks(1);
            ticks++;
            ulong clock = Time.GetTicksUsec();
            steps.Add((clock - previous) / 1000.0);
            foreach (Zone z in match.Zones) if (z.Owner is not null) held[z.Index] += 1f / 60f;
            previous = clock;
            for (int i = 0; i < last.Length; i++)
            {
                Vector3 now = match.Soldiers[i].GlobalPosition;
                float step = now.DistanceTo(last[i]);
                if (step < 1f) distance[i] += step;
                last[i] = now;
                if (match.Soldiers[i].Alive) used[(int)match.Soldiers[i].Weapon.Kind] += 1f / 60f;
                if (Mathf.Abs(now.X) > match.Map.HalfX || Mathf.Abs(now.Z) > match.Map.HalfZ || now.Y < -1f) outside++;
            }
        }
        float played = ticks / 60f;
        GD.Print($"{size}v{size}, zorluk {difficulty}: {played:0} sn, skor {match.ScoreOf(Team.Blue)}-{match.ScoreOf(Team.Red)}");
        GD.Print($"  mermi {match.Shots}, isabet %{100f * match.Hits / Math.Max(1, match.Shots):0.0}, kafadan %{100f * match.Headshots / Math.Max(1, match.Hits):0.0}");
        GD.Print($"  ölüm {deaths}, doğduktan sonraki 4 saniyede %{100f * early / Math.Max(1, deaths):0}; asker başına ömür {played * size * 2 / Math.Max(1, deaths):0} sn");
        GD.Print($"  ortalama yol {distance.Average():0} m, en az {distance.Min():0} m, takılma {match.StuckCount}");
        GD.Print("  silahlar (dakikada öldürme): " + string.Join(", ", Arsenal.All.Select((w, i) => (w.Name, Kills: kills[i], Time: used[i])).Where(w => w.Time > 0f).Select(w => $"{w.Name} {w.Kills / Math.Max(0.01f, w.Time / 60f):0.00} ({w.Kills}, {w.Time:0} sn)")));
        if (zones)
        {
            GD.Print($"  bölge alma: {string.Join(", ", match.Zones.Select(z => $"{z.Letter} {taken[z.Index]}"))}; sahipli geçen süre: {string.Join(", ", match.Zones.Select(z => $"{z.Letter} %{100f * held[z.Index] / played:0}"))}");
            Check(taken.Min() >= 1 && taken.Sum() >= 4, "botlar bütün bölgeleri ele geçiriyor");
            Check(match.Soldiers.Sum(s => s.Captures) >= taken.Sum(), "alanlar skor tablosuna yazılıyor");
        }
        steps.Sort();
        GD.Print($"  adım süresi: ortalama {steps.Average():0.00} ms, %99 {steps[(int)(steps.Count * 0.99)]:0.00} ms, en uzun {steps[^1]:0.0} ms (60 Hz sınırı 16,7 ms); test {(previous - started) / 1e6:0} sn sürdü");
        Check(match.Over, "maç kurallara göre bitti");
        Check(match.Soldiers.Sum(s => s.Kills) >= size, "botlar birbirini bulup savaşıyor");
        Check(distance.Min() > played * (zones ? 0.25f : 0.4f), "yerinde sayan bot yok");
        Check(outside == 0, "harita dışına çıkan yok");
        Check(match.StuckCount < played * size * 2 / 45f, "takılma seyrek");
    }

    // ---------------------------------------------------------------- Ekran görüntüleri

    private async Task Pictures()
    {
        string folder = _args["klasor"];
        GD.Print($"açılış {Time.GetTicksMsec() / 1000f:0.0} sn");
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 4 }, captureMouse: false);
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        foreach (Soldier s in match.Soldiers)
        foreach (BotController bot in s.GetChildren().OfType<BotController>()) bot.SetPhysicsProcess(false);
        await Until(() => !match.Frozen, 5f);

        async Task Pose(Vector3 position, float yawDegrees, SoldierCommand cmd, float wait)
        {
            float yaw = Mathf.DegToRad(yawDegrees);
            me.Spawn(position, yaw);
            player.OnSpawn(yaw);
            player.Scripted = cmd with { Yaw = yaw };
            await Seconds(wait);
        }

        Soldier friend = match.Soldiers[1], foe = match.Soldiers[4], foe2 = match.Soldiers[5];
        foe.Spawn(Field + new Vector3(0.4f, 0f, 8f), 0f);
        foe2.Spawn(Field + new Vector3(1.4f, 0f, 11.8f), 0f);
        friend.Spawn(Field + new Vector3(1.1f, 0f, 2.2f), Mathf.Pi);

        foreach ((string place, Vector3 eye, Vector3 look) in Views(match.Map))
        {
            await Pose(eye - Vector3.Up * 1.6f, Mathf.RadToDeg(Mathf.Atan2(eye.X - look.X, eye.Z - look.Z)), default, 0.6f);
            await Shoot(folder, $"2-{place.Replace(' ', '-')}");
        }
        await Pose(Field, 180f, new SoldierCommand { Aim = true, Fire = true }, 0.75f);
        await Shoot(folder, "3-nisan-ates");
        await Pose(Field, 177f, new SoldierCommand { Fire = true }, 0.35f);
        await Shoot(folder, "4-kalcadan-ates");
        await Pose(match.Map.SpawnsOf(Team.Red)[0], Mathf.RadToDeg(match.Map.SpawnYaw(Team.Red)), new SoldierCommand { Reload = true, Fire = true }, 0.9f);
        await Shoot(folder, "8-kirmizi-us");

        var overview = new Camera3D { Fov = 60f, Far = 500f };
        AddChild(overview);
        overview.LookAtFromPosition(new Vector3(-34f, 86f, 84f), new Vector3(0f, 0f, 4f), Vector3.Up);
        overview.MakeCurrent();
        await Seconds(0.4f);
        await Shoot(folder, "9-kusbakisi");
        overview.QueueFree();

        // Askerlere yakından bakış
        friend.Spawn(Open, -Mathf.Pi / 2f);
        foe.Spawn(Open + new Vector3(0.3f, 0f, 1.6f), -Mathf.Pi / 2f);
        var close = new Camera3D { Fov = 45f };
        AddChild(close);
        close.LookAtFromPosition(Open + new Vector3(2.9f, 1.45f, -0.4f), Open + new Vector3(0.1f, 0.95f, 0.8f), Vector3.Up);
        close.MakeCurrent();
        await Seconds(0.5f);
        await Shoot(folder, "10-askerler");
        await Seconds(0.2f);
        friend.Model.Fire();
        foe.Model.Fire();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await Shoot(folder, "11-ates");

        // Gölgedeki askerler seçilebiliyor mu? Yakından uzağa bir mavi, bir kırmızı
        close.Fov = 50f;
        (string Name, Vector3 From, Vector3 At, Vector3 Step)[] lanes =
        [
            ("12-serit", Open + new Vector3(0f, 1.57f, 0f), Open + new Vector3(3.5f, 0f, 0f), new Vector3(2.2f, 0f, 0f)),
            ("13-yol", Field + new Vector3(0f, 1.57f, -3.5f), Field, new Vector3(0f, 0f, 2.2f)),
        ];
        foreach ((string name, Vector3 from, Vector3 at, Vector3 step) in lanes)
        {
            for (int i = 1; i < 8; i++) match.Soldiers[i].Spawn(at + step * (i < 4 ? i * 2 : i * 2 - 7) + step.Cross(Vector3.Up).Normalized() * (i / 4 * 1.4f), Mathf.Atan2(from.X - at.X, from.Z - at.Z) + Mathf.Pi);
            close.LookAtFromPosition(from, at + step * 4f + Vector3.Up, Vector3.Up);
            await Seconds(0.4f);
            await Shoot(folder, name);
        }
        close.QueueFree();
    }

    /// <summary>
    /// Silahların her hâli: duruş, nişan, ateş, iki tür şarjör, kaldırma, koşu; sonra diğer askerlerin elinde.
    /// Yalnız biri için --silah=1..8 (9: yalnız dışarıdan), başka görüş açısı için --fov=80.
    /// </summary>
    private async Task Hands()
    {
        string folder = _args["klasor"];
        int only = int.Parse(_args.GetValueOrDefault("silah", "0"));
        GameSettings.Fov = float.Parse(_args.GetValueOrDefault("fov", "100"));
        Match match = _main.StartMatch(new MatchSettings { TeamSize = 4 }, captureMouse: false);
        Silence(match);
        await Until(() => !match.Frozen, 5f);
        if (only is 0 or 6) await Outside(match, folder);
        foreach (GunModel gun in GunModel.All)
            if (only == 0 ? Arsenal.Shown(gun.Kind) : only == (int)gun.Kind + 1) await Inside(match, gun, folder);
        await Changing(match);
        Check(true, "silah hareketleri görüntülendi");
    }

    /// <summary>Bir silahın oyuncunun gözünden görünüşü.</summary>
    private async Task Inside(Match match, GunModel gun, string folder)
    {
        Soldier me = match.LocalSoldier!;
        PlayerController player = match.Player!;
        const float yaw = -Mathf.Pi / 2f;
        var idle = new SoldierCommand { Yaw = yaw, Slot = Give(me, gun.Kind) };
        Task Shot(string name) => Shoot(folder, $"{gun.Name}-{name}");

        void Restart(SoldierCommand cmd)
        {
            Give(me, gun.Kind);
            me.Spawn(Open, yaw);
            player.OnSpawn(yaw);
            player.Scripted = cmd;
        }

        Restart(idle);
        await Seconds(0.25f);
        await Shot("1-kaldirma");
        await Seconds(1f);
        await Shot("2-durus");
        player.Scripted = idle with { Fire = true };
        await Seconds(gun.Kind == WeaponKind.Sniper ? 0.06f : 0.3f);
        await Shot("3-ates");
        for (int i = 1; i <= 3 && gun.Kind == WeaponKind.Sniper; i++)
        {
            await Seconds(0.3f);
            await Shot($"3-kol-{i}");
        }
        Restart(idle);
        await Seconds(1.1f);
        player.Scripted = idle with { Aim = true };
        await Until(() => me.AimAmount > 0.65f, 1f);
        await Shot("4-nisan-gecis");
        await Seconds(1.2f);
        await Shot("4-nisan");
        player.Scripted = idle with { Aim = true, Move = new Vector2(1f, 0f) };
        for (int i = 0; i < 12; i++)
        {
            player.Scripted = idle with { Aim = true, Move = new Vector2(1f, 0f), Yaw = yaw - 0.02f * i, Pitch = 0.008f * i };
            await Ticks(1);
        }
        await Shot("4-nisan-donus");
        player.Scripted = idle with { Aim = true, Fire = true };
        await Seconds(gun.Kind == WeaponKind.Sniper ? 0.05f : 0.3f);
        await Shot("5-nisan-ates");
        player.Scripted = idle with { Move = new Vector2(0f, -1f) };
        await Seconds(0.8f);
        await Shot("6-kosu");
        if (gun.Kind == WeaponKind.Knife) return;

        Restart(idle);
        await Seconds(1.1f);
        player.Scripted = idle with { Fire = true };
        await Until(() => me.Weapon.Magazine < me.Weapon.Spec.MagazineSize, 1f);
        player.Scripted = idle with { Reload = true };
        for (int i = 1; i <= 5; i++)
        {
            await Until(() => me.Weapon.Reloading && me.Weapon.ReloadShare >= i * 0.17f - 0.02f, 4f);
            await Shot($"7-sarjor-{i}");
        }
        Restart(idle with { Fire = true });
        await Until(() => me.Weapon.Reloading, 10f);
        for (int i = 1; i <= 5; i++)
        {
            await Until(() => me.Weapon.ReloadShare >= i * 0.17f - 0.02f, 4f);
            await Shot($"8-bos-sarjor-{i}");
        }
        Restart(idle);
        await Seconds(1.1f);
        var scene = (Node3D)player.View.FindChild(gun.Kind.ToString(), true, false);
        GunModel.Dress(scene, Team.Red);
        await Shot("9-kirmizi-takim");
        GunModel.Dress(scene, Team.Blue);
    }

    /// <summary>Silah yerinde değişince görünüm uyar; dürbün katmanı değişince, durunca ve ölünce kalkar.</summary>
    private async Task Changing(Match match)
    {
        Soldier me = match.LocalSoldier!, other = match.Soldiers[1];
        PlayerController player = match.Player!;
        Scope scope = player.View.GetChildren().OfType<Scope>().Single();
        me.Spawn(Open + new Vector3(8f, 0f, 5f), 0f);
        other.Spawn(Open, 0f);
        player.OnSpawn(0f);
        player.Scripted = new SoldierCommand { Aim = true };
        foreach (GunModel gun in GunModel.All.Where(gun => Arsenal.Shown(gun.Kind)).Reverse().Append(GunModel.Of(WeaponKind.Sniper)))
        {
            HeldSlot slot = Give(me, gun.Kind);
            player.Scripted = new SoldierCommand { Aim = true, Slot = slot };
            other.Cmd = other.Cmd with { Slot = Give(other, gun.Kind) };
            await Seconds(0.8f);
            string shown = string.Join("+", GunModel.All.Where(g => player.View.FindChild(g.Kind.ToString(), true, false) is Node3D n && n.IsVisibleInTree()).Select(g => g.Name));
            Check(shown == (gun.Scoped ? "" : gun.Name) && scope.Visible == gun.Scoped, $"{gun.Name}: elde görünen \"{shown}\", dürbün {(scope.Visible ? "açık" : "kapalı")}");
            Check(other.Model.FindChild("Govde", true, false) is MeshInstance3D body && body.Mesh == gun.Body, $"{gun.Name}: diğer askerin elinde de değişir");
        }
        float miss = -1f, spread = 0f; // Merminin vardığı yerin ekranın ortasından uzaklığı ve silahın o anki dağılması (piksel)
        void OnShot(ShotInfo shot)
        {
            if (shot.Shooter != me) return;
            Vector2 middle = GetViewport().GetVisibleRect().Size / 2f;
            miss = player.Camera.UnprojectPosition(shot.To).DistanceTo(middle);
            float degrees = me.Spread;
            spread = middle.Y * Mathf.DegToRad(degrees) / Mathf.Tan(Mathf.DegToRad(player.Camera.Fov / 2f));
        }
        match.ShotFired += OnShot;
        player.Scripted = new SoldierCommand { Aim = true, Fire = true };
        await Until(() => miss >= 0f, 1f);
        match.ShotFired -= OnShot;
        player.Scripted = new SoldierCommand { Aim = true };
        Check(miss >= 0f && miss <= spread + 0.5f, $"mermi artının ortasına gider (sapma {miss:0.0}, silahın dağılması {spread:0.0} piksel)");
        GetTree().Paused = true;
        Check(!scope.Visible, "oyun durunca dürbün kalkar");
        GetTree().Paused = false;
        Check(scope.Visible, "oyun sürünce dürbün geri gelir");
        me.Die(me.GlobalPosition + Vector3.Right);
        await Seconds(0.2f);
        Check(!scope.Visible, "ölünce dürbün kalkar");
    }

    /// <summary>Altı ana silah iki takımın askerlerinde: hazır, nişan, şarjör, koşu, eğilme ve ölüm.</summary>
    private async Task Outside(Match match, string folder)
    {
        CanvasLayer ui = _main.GetChildren().OfType<CanvasLayer>().First();
        ui.Visible = false;
        match.LocalSoldier!.Spawn(match.Map.SpawnsOf(Team.Red)[0], 0f);
        const float yaw = -Mathf.Pi / 2f;
        Soldier[] row = [match.Soldiers[1], match.Soldiers[2], match.Soldiers[3], match.Soldiers[4], match.Soldiers[5], match.Soldiers[6]];
        var camera = new Camera3D { Fov = 40f, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off };
        AddChild(camera);
        camera.MakeCurrent();

        async Task Pose(string name, SoldierCommand cmd, float wait, float height = 1.25f)
        {
            for (int i = 0; i < row.Length; i++)
            {
                row[i].Weapon.Equip(Arsenal.Mains[i].Kind);
                row[i].Spawn(Open + new Vector3(i * 2f, 0f, 0f), yaw);
                row[i].Cmd = cmd with { Yaw = yaw };
            }
            if (cmd.Reload)
            {
                foreach (Soldier s in row) s.Cmd.Fire = true;
                await Ticks(2);
                foreach (Soldier s in row) s.Cmd.Fire = false;
                await Until(() => row.All(s => s.Weapon.Reloading), 3f);
            }
            if (name == "olum") foreach (Soldier s in row) s.Die(s.GlobalPosition + Vector3.Right * 5f);
            await Seconds(wait);
            Engine.TimeScale = 0; // Koşanlar resim çekilirken kadrajdan çıkmasın.
            for (int i = 0; i < row.Length; i++)
            {
                Vector3 at = row[i].GlobalPosition, middle = at + new Vector3(0.25f, height, 0f) * Soldier.Scale;
                camera.LookAtFromPosition(at + new Vector3(1.7f, 1.45f, 1.3f) * Soldier.Scale, middle, Vector3.Up);
                foreach (Soldier other in row) other.Model.Scale = Vector3.One * (other == row[i] ? Soldier.Scale : 0.001f);
                await Shoot(folder, $"disari-{name}-{GunModel.All[i % 3].Name}-{(i < 3 ? "mavi" : "kirmizi")}");
            }
            Engine.TimeScale = 1;
            foreach (Soldier s in row) s.Model.Scale = Vector3.One * Soldier.Scale;
        }

        await Pose("hazir", default, 0.6f);
        await Pose("nisan", new SoldierCommand { Aim = true }, 0.8f);
        await Pose("sarjor", new SoldierCommand { Reload = true }, 0.25f);
        await Pose("kosu", new SoldierCommand { Move = new Vector2(0f, -1f) }, 0.5f);
        await Pose("egil", new SoldierCommand { Aim = true, Crouch = true }, 0.8f, 0.8f);
        await Pose("olum", default, 0.9f, 0.3f);
        ui.Visible = true;
        camera.QueueFree();
        match.Player!.Camera.MakeCurrent();
    }

    private async Task Speed()
    {
        // 8v8 gerçek maçta kare süresi (dikey eşitleme kapalı): oyuncu mavi üsten kırmızı üsse 12 metrede bir durup ileri bakar.
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        int size = int.Parse(_args.GetValueOrDefault("takim", "8"));
        Match match = _main.StartMatch(new MatchSettings { TeamSize = size }, captureMouse: false);
        await Until(() => !match.Frozen, 5f);
        Vector3[] road = NavigationServer3D.MapGetPath(match.Map.NavigationMap, match.Map.SpawnsOf(Team.Blue)[0], match.Map.SpawnsOf(Team.Red)[0], true);
        float length = 0f;
        for (int i = 1; i < road.Length; i++) length += road[i].DistanceTo(road[i - 1]);
        Vector3 Along(float distance)
        {
            for (int i = 1; i < road.Length; i++)
            {
                float step = road[i].DistanceTo(road[i - 1]);
                if (distance <= step) return road[i - 1].Lerp(road[i], distance / Mathf.Max(step, 0.01f));
                distance -= step;
            }
            return road[^1];
        }

        Rid view = GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(view, true);
        var frames = new List<double>();
        double card = 0.0, draw = 0.0, worst = 0.0, memory = 0.0, worked = 0.0;
        Vector3 worstPlace = default;
        for (float at = 0f; at < length - 6f; at += 12f)
        {
            Vector3 place = Along(at), ahead = Along(at + 6f) - place;
            float yaw = Mathf.Atan2(-ahead.X, -ahead.Z);
            match.LocalSoldier!.Spawn(place + Vector3.Up * 0.05f, yaw);
            match.Player!.Scripted = new SoldierCommand { Yaw = yaw };
            await Seconds(0.4f); // yeni yere alışma sayılmaz
            double total = 0.0;
            int count = 0;
            TimeSpan busy = System.Environment.CpuUsage.TotalTime;
            ulong previous = Time.GetTicksUsec(), until = previous + 1_500_000;
            while (previous < until)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                ulong now = Time.GetTicksUsec();
                frames.Add((now - previous) / 1000.0);
                total += frames[^1];
                count++;
                card += RenderingServer.ViewportGetMeasuredRenderTimeGpu(view);
                draw += RenderingServer.ViewportGetMeasuredRenderTimeCpu(view) + RenderingServer.GetFrameSetupTimeCpu();
                previous = now;
            }
            worked += (System.Environment.CpuUsage.TotalTime - busy).TotalMilliseconds;
            memory = Math.Max(memory, RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) / 1048576.0);
            if (total / count > worst) (worst, worstPlace) = (total / count, place);
        }
        frames.Sort();
        double fps = 1000.0 / frames.Average();
        GD.Print($"{size}v{size}, {GetWindow().Size.X}x{GetWindow().Size.Y}, kalite {TownLight.Quality}: ortalama {fps:0} FPS, en yavaş yer {1000.0 / worst:0} FPS ({worstPlace.X:0}, {worstPlace.Z:0}), en yavaş %1 kare {frames[(int)(frames.Count * 0.99)]:0.0} ms, en uzun {frames[^1]:0.0} ms, ekran kartı {card / frames.Count:0.0} ms, işlemcide bütün iş {worked / frames.Count:0.0} ms, işlemcide çizim {draw / frames.Count:0.0} ms, görüntü belleği {memory:0} MB");
        Check(fps > 60.0, "en az 60 FPS");
    }

    /// <summary>Menüleri düğmelerine basarak gezer.</summary>
    private async Task Screens()
    {
        double orphans = Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount);
        string folder = _args.GetValueOrDefault("klasor", "");
        async Task Press(string button)
        {
            Button? found = _main.Menu.ButtonNamed(button);
            Check(found is { Disabled: false }, $"\"{button}\" düğmesi var ve basılabiliyor");
            found?.EmitSignal(BaseButton.SignalName.Pressed);
            await Seconds(0.25f);
        }
        _main.Menu.ShowLoading();
        _main.Menu.Loading(0.64f);
        await Seconds(0.3f);
        Inside(_main.Menu, "m1-yukleme");
        await Shoot(folder, "m1-yukleme");
        _main.Menu.ShowBroken(Packs.Broken("varlik_sahne.pck"));
        await Seconds(0.3f);
        Inside(_main.Menu, "m10-eksik-dosya");
        await Shoot(folder, "m10-eksik-dosya");
        _main.Menu.ShowTitle();
        await Seconds(0.3f);
        Inside(_main.Menu, "m2-baslik");
        await Shoot(folder, "m2-baslik");
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Space, Keycode = Key.Space, Pressed = true });
        await Seconds(0.4f);
        Check(_main.Menu.ButtonNamed(Words.Of("AYARLAR")) is not null, "başlıkta tuşa basınca ana menü açılır");
        Inside(_main.Menu, "m3-menu");
        await Shoot(folder, "m3-menu");
        await Press(Words.Of("AYARLAR"));
        await SettingsTour(folder, "m4-ayarlar");
        await CrosshairScreen();
        _main.Menu.ShowMain();
        _main.Menu.ShowSolo();
        await Seconds(0.25f);
        Inside(_main.Menu, "m5-botlar");
        await Shoot(folder, "m5-botlar");
        await Press(Words.Of("TAKIM SAVAŞI"));
        Check(GameSettings.Mode == GameMode.TeamBattle, "oyun türü menüden seçilir");
        await Press(Words.Of("BÖLGE KAPMACA"));
        await Press(Words.Of("GERİ"));
        _main.Menu.ShowJoin(Words.Problem("Bu kodla açık bir oda bulunamadı. Kodu ve odanın açık olduğunu denetleyin."));
        await Seconds(0.25f);
        Inside(_main.Menu, "m6-katil");
        await Shoot(folder, "m6-katil");
        _main.Menu.ShowHost();
        await Seconds(0.25f);
        Inside(_main.Menu, "m7-oda-kur");
        await Shoot(folder, "m7-oda-kur");
        await Press(Words.Of("AYNI EV / AYNI AĞ"));
        await Until(() => _main.Net.Active, 5f);
        await Seconds(0.3f);
        Check(_main.Net.IsHost && _main.Menu.Texts.Contains(_main.Net.RoomCode), "oda kurulur, adresi ekranda yazar");
        Inside(_main.Menu, "m8-oda");
        await Shoot(folder, "m8-oda");
        await Press(Words.Of("TAKIM SAVAŞI"));
        Check(_main.Net.Settings.Mode == GameMode.TeamBattle && _main.Menu.Texts.Contains(Words.Of("TAKIM SAVAŞI")), "odada oyun türü değişir");
        await Press(Words.Of("BÖLGE KAPMACA"));
        await Press(Words.Of("BAŞLAT"));
        Match match = _main.Match!;
        Check(match.Online && match.Authority, "odadan maç başlar");
        await Until(() => !match.Frozen, 5f);
        await Escape();
        await Tidy(_main.Menu, "m11-durakla");
        await Shoot(folder, "m11-durakla");
        await Press(Words.Of("AYARLAR"));
        await SettingsTour(folder, "m12-macta");
        await Choose(_main.Menu, "OYUN");
        Check(!_main.Menu.Texts.Contains(Words.Of("BOT SEVİYESİ")), "odadayken bot seviyesi görünmez");
        await Escape();
        await Escape();
        Check(!_main.Menu.Visible, "ayarlardan Esc ile önce menüye, sonra oyuna dönülür");
        foreach (Zone zone in match.Zones) (zone.Owner, zone.Progress) = (Team.Blue, 1f);
        while (match.ScoreOf(Team.Blue) < match.Settings.ScoreLimit && !match.Over)
        {
            await Ticks(1);
            foreach (Soldier s in match.Soldiers.Where(s => s.Team == Team.Red)) match.ApplyDamage(match.LocalSoldier!, s, 999f, false);
            if (match.Soldiers.All(s => s.Team == Team.Blue || !s.Alive)) Engine.TimeScale = 6;
        }
        Engine.TimeScale = 1;
        await Seconds(0.5f);
        Inside(_main.Menu, "m9-sonuc");
        await Shoot(folder, "m9-sonuc");
        await Press(Words.Of("ODAYA DÖN"));
        Check(_main.Match is null && _main.Net.Active, "maçtan odaya dönülür");
        await Press(Words.Of("ODADAN ÇIK"));
        Check(!_main.Net.Active && _main.Menu.ButtonNamed(Words.Of("AYARLAR")) is not null, "odadan ana menüye çıkılır");
        // Kurulup ekrana eklenmeyen düğme ya da yazı hiç silinmez, her açılışta bir yenisi birikir.
        await Seconds(0.3f);
        double lost = Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount) - orphans;
        Check(lost <= 0.0, $"ekranlardan bellekte kalan parça yok ({lost:0})");
    }

    private async Task Shoot(string folder, string name)
    {
        if (folder.Length == 0) return;
        name += _suffix;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Error error = GetViewport().GetTexture().GetImage().SavePng($"{folder}/{name}.png");
        Check(error == Error.Ok, $"{name}.png");
    }

    // ---------------------------------------------------------------- Yardımcılar

    /// <summary>Adım süresi (1/60 sn) aynı kalır; yalnızca adımlar daha sık atılır.</summary>
    private static void SpeedUp(int speed)
    {
        Engine.PhysicsTicksPerSecond = 60 * speed;
        Engine.TimeScale = speed;
        Engine.MaxPhysicsStepsPerFrame = 60;
    }

    private async Task Ticks(int count)
    {
        for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private async Task Seconds(float seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    /// <summary>
    /// İçinde bulunulan karenin ekran hesabı (_Process) bitene dek bekler. Bilgisayar yavaşlayınca bir kareye çok fizik adımı
    /// sığar; ekranda görünen şey adım sayarak beklenirse hesaplanmadan okunur.
    /// </summary>
    private Task Drawn() => Seconds(0f); // Sayaçlar kare hesabından sonra işler.

    /// <summary>Doğuş korumasının bitmesini bekler. Sayaçla beklenmez: uzayan bir kare sayacı oyundan önce bitirir.</summary>
    private Task Exposed(Soldier soldier) => Until(() => soldier is { Alive: true, Protected: false }, 10f);

    private async Task Until(Func<bool> condition, float timeout)
    {
        for (int i = 0; i < timeout * 60f && !condition(); i++) await Ticks(1);
    }

    private void Near(float actual, float expected, float tolerance, string name) =>
        Check(Mathf.Abs(actual - expected) <= tolerance, $"{name}: {actual:0.00} (beklenen {expected:0.00})");

    private void Check(bool ok, string name)
    {
        if (!ok) _failed++;
        GD.Print($"{(ok ? "[+]" : "[HATA]")} {name}");
    }
}

/// <summary>Test sırasında çıkan motor ve kod hatalarını sayar; hata varken test geçmiş sayılmaz.</summary>
public partial class ErrorCounter : Logger
{
    private int _count;
    public int Count => _count;
    public string First { get; private set; } = "";

    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        if (errorType == (int)ErrorType.Warning) return;
        if (System.Threading.Interlocked.Increment(ref _count) == 1) First = rationale.Length > 0 ? rationale : code;
    }
}
