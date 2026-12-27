using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Estergon;

/// <summary>
/// Harita değiştirme. Bellekte tek harita durur: seçilen harita farklıysa yükleme ekranı açılır, dosyalar arka planda gelir,
/// eskisi silinir, yenisi kurulur. Harita aynıysa hiçbir adım beklemez ve maç hemen açılır.
/// </summary>
public partial class Main
{
    /// <summary>Menü her açıldığında artar; yükleme bitince değişmişse maç açılmaz.</summary>
    private int _mapTicket;
    private Task _mapWork = Task.CompletedTask;

    /// <summary>Testin haritası (--harita=1).</summary>
    private static int TestMap(string[] args)
    {
        if (args.FirstOrDefault(a => a.StartsWith("--harita=")) is not { } arg) return 0;
        if (int.TryParse(arg.Split('=')[1], out int map) && map >= 0 && map < Maps.All.Length)
        {
            GD.Print($"harita: {Maps.All[map].Name}");
            return map;
        }
        // Başka haritada koşup "TAMAM" demesin.
        GD.Print($"[HATA] {arg}: böyle bir harita yok (0-{Maps.All.Length - 1})\nSONUÇ: 1 HATA");
        System.Environment.Exit(1);
        return 0;
    }

    private async void OnSoloMatch()
    {
        MatchSettings settings = SoloMatch();
        if (await OpenMapAsync(settings.Map)) StartMatch(settings);
    }

    private async void OnRoomMatch(MatchSettings settings, Slot[] slots)
    {
        if (!await OpenMapAsync(settings.Map)) return;
        Launch(settings, slots, Net);
        Net.MatchOpened();
    }

    /// <summary>Haritayı gerekirse yükleme ekranıyla değiştirir. Bu sırada menüye ya da odaya dönüldüyse false.</summary>
    public async Task<bool> OpenMapAsync(int index)
    {
        MapPlan plan = Maps.Of(index);
        if (_mapWork.IsCompleted && Map.Plan == plan) return true;
        EndMatch();
        OpenMenu(() => _menu.ShowLoading(plan));
        int ticket = _mapTicket;
        // Aynı anda tek yükleme: yarıda bırakılan önceki iş kendi dosyalarını bitirir.
        Task before = _mapWork;
        Task work = _mapWork = ChangeMap(before, plan, ticket);
        await work;
        return ticket == _mapTicket && Map.Plan == plan;
    }

    private async Task ChangeMap(Task before, MapPlan plan, int ticket)
    {
        await before;
        if (ticket != _mapTicket || Map.Plan == plan) return;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        List<Resource> kept = await FetchAsync([.. plan.Files], share => { if (ticket == _mapTicket) _menu.Loading(0.8f * share); });
        if (ticket != _mapTicket) return;
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); // Çubuk son hâliyle görünsün; kurulum kareyi uzatır.
        if (ticket != _mapTicket) return;
        uint old = NavigationServer3D.MapGetIterationId(Map.NavigationMap);
        SwapMap(plan);
        GC.KeepAlive(kept);
        _menu.Loading(1f);
        // Deathmatch doğuş yerleri maç kurulurken yol ağını sorar; ağ hazır olana kadar en çok iki saniye beklenir.
        for (int i = 0; i < 120 && (i < 2 || !PathsReady(old)); i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    /// <summary>
    /// Yeni haritanın yol ağı yanıt veriyor mu? old eski haritanın ağ sayacıdır: sayaç artmadıysa yanıt eski haritadandır;
    /// yalnız eski ağın silinmesiyle de arttığı için yol ayrıca sorulur.
    /// </summary>
    private bool PathsReady(uint old)
    {
        if (NavigationServer3D.MapGetIterationId(Map.NavigationMap) == old) return false;
        Vector3[] path = NavigationServer3D.MapGetPath(Map.NavigationMap, Map.HotSpots[0], Map.HotSpots[1], true);
        return path.Length > 1 && path[^1].DistanceTo(Map.HotSpots[1]) < 1.5f;
    }

    /// <summary>Eski haritayı bellekten siler, yenisini kurar. Maç açıkken çağrılmaz; yol ağı birkaç fizik adımı sonra hazır olur.</summary>
    private void SwapMap(MapPlan plan)
    {
        if (Map.Plan == plan) return;
        RemoveChild(Map);
        Map.Free();
        Map = null!;
        Collect();
        Map = new TownMap { Name = "Kasaba", Plan = plan };
        AddChild(Map);
    }

    /// <summary>C# tarafında kalan sarmalayıcılar bırakılmadan motor dokuları ve ağları silmez.</summary>
    private static void Collect()
    {
        for (int i = 0; i < 2; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    /// <summary>Dosyaları arka planda yükler; oyun bu sırada kare çizmeyi ve ağa yanıt vermeyi sürdürür.</summary>
    private async Task<List<Resource>> FetchAsync(string[] files, Action<float> progress)
    {
        // Hepsi birden istenirse motorun bütün iş parçacıkları yüklemeyle dolar; gölgelendirici derlemesine yer kalmaz ve ilk açılış donar.
        int together = Math.Max(1, OS.GetProcessorCount() / 2), asked = 0;
        var kept = new List<Resource>();
        for (int done = 0; done < files.Length;)
        {
            for (; asked < Math.Min(files.Length, done + together); asked++) ResourceLoader.LoadThreadedRequest(files[asked]);
            if (ResourceLoader.LoadThreadedGetStatus(files[done]) == ResourceLoader.ThreadLoadStatus.InProgress)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                continue;
            }
            kept.Add(ResourceLoader.LoadThreadedGet(files[done]));
            done++;
            progress(done / (float)files.Length);
        }
        return kept;
    }
}
