using System.Linq;
using System.Threading.Tasks;
using Godot;
using Intro = Estergon.Opening; // Tests.Opening() silah denemesidir

namespace Estergon;

/// <summary>--test=acilis: logolar ve resimler sırayla ve tek tek gelir, süreler tutar, basış hepsini geçer ama başlığı geçmez.</summary>
public partial class Tests
{
    private async Task Beginning()
    {
        Menu menu = _main.Menu;
        int all = Intro.Slides.Length;
        Check(Intro.Of(_main, true) is null, "testte açılış yoktur");

        // Beklenerek: yükleme ilk logonun altında biter
        ulong began = Time.GetTicksMsec();
        float Passed() => (Time.GetTicksMsec() - began) / 1000f;
        Intro opening = Intro.Start(_main);
        menu.ShowLoading();
        menu.Loading(0.85f);
        await Intro.StillAsync();
        Check(opening.Shown == 1, $"ilk logo hemen belirir ({Passed():0.00} sn)");
        menu.Loading(1f);
        Task end = opening.EndAsync();
        int most = 0;
        while (!end.IsCompleted)
        {
            most = Mathf.Max(most, Brands().Length);
            await Frame();
        }
        await end;
        menu.ShowTitle();
        Check(most == 1, $"iki yapımcı logosu hiçbir karede birlikte görünmez (en çok {most})");
        Check(opening.Shown == all, $"logoların ve resimlerin hepsi gösterilir ({opening.Shown})");
        Near(Passed(), Intro.Slides.Sum(s => s.Time), 0.25f, "toplam süre");
        for (int i = 0; i < 90 && IsInstanceValid(opening); i++) await Frame();
        Check(!IsInstanceValid(opening), "son resim başlığın üstünde eriyip gider");
        Check(menu.AnyKey, "başlık bir tuş bekler");

        // Tuşla ve fareyle, her aşamada
        for (int stage = 1; stage <= all; stage++)
            foreach (bool mouse in new[] { false, true })
            {
                InputEvent Press(bool down, bool held = false) => mouse ? new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = down } : new InputEventKey { PhysicalKeycode = Key.Space, Keycode = Key.Space, Pressed = down, Echo = held };
                opening = Intro.Start(_main);
                menu.ShowLoading();
                menu.Loading(1f);
                while (opening.Shown < stage) await Frame();
                await Frame();
                began = Time.GetTicksMsec();
                Input.ParseInputEvent(Press(true));
                await Intro.StillAsync();
                await opening.EndAsync();
                menu.ShowTitle();
                Check(Passed() < 0.3f && opening.Shown == stage, $"{Intro.Slides[stage - 1].Art} dururken {(mouse ? "fare" : "tuş")} doğrudan başlığa geçirir ({Passed():0.00} sn)");
                if (!mouse) Input.ParseInputEvent(Press(true, held: true));
                for (int i = 0; i < 30; i++) await Frame();
                Check(menu.AnyKey && Brands().Length == 0, "aynı basış, sürse de başlığı geçmez");
                Input.ParseInputEvent(Press(false));
                await Frame();
            }

        // Yavaş yükleme: logolardan sonra çubuk görünür, resim sona doğru gelir
        opening = Intro.Start(_main);
        menu.ShowLoading();
        menu.Loading(0.2f);
        float logos = Intro.Slides.Where(s => s.Logo).Sum(s => s.Time);
        await Seconds(logos + 0.6f);
        Check(opening.Shown == Intro.Slides.Count(s => s.Logo) && Brands().Length == 0, "yükleme yavaşsa logolardan sonra yükleme ekranı görünür");
        menu.Loading(0.85f);
        await Intro.StillAsync();
        Check(opening.Shown == Intro.Slides.Count(s => s.Logo) + 1, "resim yüklemenin sonuna doğru gelir");
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        await opening.EndAsync();
        menu.ShowTitle();
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left });
        await Frame();

        // Dosyalar bozuk: açılış iletinin üstünde kalmaz
        opening = Intro.Start(_main);
        menu.ShowLoading();
        await Frame();
        menu.ShowBroken(Packs.Broken("varlik_sahne.pck"));
        await Frame();
        await Frame();
        Check(!Intro.Active && !IsInstanceValid(opening) && Brands().Length == 0, "dosyalar bozuksa açılış hemen kalkar");

        // Sonraki harita yüklemeleri
        string[] seen = new string[4];
        for (int i = 0; i < seen.Length; i++)
        {
            menu.ShowLoading(Maps.All[0]);
            menu.Loading(1f);
            Check(Intro.StillAsync().IsCompleted && !Intro.Active, "harita yüklemesi beklemez");
            await Frame();
            string[] brands = Brands();
            Check(brands.Length == 1, $"harita yüklemesinde tek yapımcı logosu durur ({string.Join(", ", brands)})");
            seen[i] = brands.FirstOrDefault("");
            Placed(menu);
        }
        Check(seen[0] != seen[1] && seen[0] == seen[2] && seen[1] == seen[3], "iki logo sırayla gelir");
        menu.HideAll();
    }

    private Control[] LogosShown() => [.. GetTree().GetNodesInGroup(Logos.Group).Cast<Control>().Where(l => l.IsVisibleInTree() && !l.IsQueuedForDeletion() && !Gone(l))];

    /// <summary>Üst düğümlerinden biri siliniyor.</summary>
    private static bool Gone(Node node)
    {
        for (Node? n = node; n is not null; n = n.GetParent())
            if (n.IsQueuedForDeletion()) return true;
        return false;
    }

    private string[] Brands() => [.. LogosShown().Select(l => l.Name.ToString()).Where(n => n.StartsWith("logo_blakfy"))];

    /// <summary>Logolar ekranın içinde, birbirine ve yazılara değmeden durur.</summary>
    private void Placed(Menu menu)
    {
        Control[] logos = LogosShown();
        Control[] others = [.. menu.FindChildren("*", "Label", true, false).Concat(menu.FindChildren("*", "ProgressBar", true, false)).Cast<Control>().Where(l => l.IsVisibleInTree() && !Gone(l))];
        Rect2 screen = menu.GetViewportRect();
        Check(logos.Length == 2 && logos.All(l => l.Size.X > 0f && screen.Encloses(l.GetGlobalRect())), $"yükleme ekranındaki logolar ekranın içinde ({logos.Length})");
        Check(!logos.Any(l => logos.Concat(others).Any(o => o != l && o.GetGlobalRect().Intersects(l.GetGlobalRect()))), "logolar birbirine ve yazılara değmez");
    }
}
