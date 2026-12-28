using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Estergon;

/// <summary>Bir öldürmeye yardım edenler (çok vuran önce); öldürme bildiriminin hemen ardından gelir.</summary>
public readonly record struct AssistInfo(Soldier Attacker, Soldier Victim, Soldier[] Helpers);

/// <summary>
/// Hasar defteri: askerin bu yaşamında eksilen canının ne kadarı kimin vurmasından? Yalnız oda sahibinde dolar.
/// Can dolarken paylar aynı oranda küçülür, tam dolunca silinir.
/// </summary>
public sealed class Wounds
{
    private readonly List<(Soldier By, float Amount)> _shares = [];

    public float From(Soldier by) => _shares.Find(s => s.By == by).Amount;

    public void Add(Soldier by, float amount)
    {
        int i = _shares.FindIndex(s => s.By == by);
        if (i < 0) _shares.Add((by, amount));
        else _shares[i] = (by, _shares[i].Amount + amount);
    }

    /// <summary>Can before'dan after'a doldu; yeni canı geri verir.</summary>
    public float Heal(float before, float after)
    {
        if (after >= Soldier.MaxHealth) _shares.Clear();
        float left = (Soldier.MaxHealth - after) / Mathf.Max(0.001f, Soldier.MaxHealth - before);
        for (int i = 0; i < _shares.Count; i++) _shares[i] = (_shares[i].By, _shares[i].Amount * left);
        return after;
    }

    /// <summary>Yerine başkası geçen ya da takımı değişen oyuncunun payı düşer.</summary>
    public void Forget(Soldier by) => _shares.RemoveAll(s => s.By == by);

    public void Clear() => _shares.Clear();
}

/// <summary>Asist (yardım): birini yaralayanın hakkı, öldürmeyi başkası yapınca kaybolmaz.</summary>
public partial class Match
{
    /// <summary>Asist için verilmesi gereken hasar, tam canın oranı.</summary>
    public const float AssistShare = 0.4f;

    public event Action<AssistInfo>? Assisted;

    /// <summary>Deathmatch'te sınıra ulaşan her zaman birincidir; asist yalnız altındaki sıralamayı değiştirir.</summary>
    private (bool Reached, int Points, int Survived) Standing(Soldier s) => (Settings.Solo && s.Kills >= Settings.ScoreLimit, s.Points, -s.Deaths);

    /// <summary>Yerine başkası geçen ya da takımı değişen askerin asist ve hasar kaydını siler: ne eski vuruşu sayılır ne aldığı yara.</summary>
    public void ForgetAssists(Soldier soldier)
    {
        soldier.Assists = 0;
        soldier.Wounds.Clear();
        foreach (Soldier other in _soldiers) other.Wounds.Forget(soldier);
    }

    /// <summary>Oda sahibinde, her öldürmeden sonra: yeterince hasar vermiş olanlara asist yazar. Kendini öldürende asist olmaz.</summary>
    private void CountAssists(Soldier attacker, Soldier victim, Team side)
    {
        if (attacker == victim) return;
        const float need = Soldier.MaxHealth * AssistShare - 0.01f; // Ondalık yuvarlama payı
        int[] helpers = [.. _soldiers.Where(s => s != attacker && s != victim && s.Active && (Settings.Solo || s.Team == side) && victim.Wounds.From(s) >= need).OrderByDescending(victim.Wounds.From).Select(s => s.Id)];
        if (helpers.Length == 0) return;
        foreach (int id in helpers) RewardAssist(_soldiers[id]);
        _net?.SendAssists(attacker.Id, victim.Id, helpers);
        ShowAssists(attacker.Id, victim.Id, helpers);
    }

    /// <summary>Asistleri yazar ve gösterir (konukta: oda sahibinden gelen haber).</summary>
    public void ShowAssists(int attackerId, int victimId, int[] helperIds)
    {
        if (attackerId < 0 || attackerId >= _soldiers.Count || victimId < 0 || victimId >= _soldiers.Count) return;
        Soldier[] helpers = [.. helperIds.Where(id => id >= 0 && id < _soldiers.Count).Select(id => _soldiers[id])];
        if (helpers.Length == 0) return;
        foreach (Soldier helper in helpers) helper.Assists++;
        Assisted?.Invoke(new AssistInfo(_soldiers[attackerId], _soldiers[victimId], helpers));
    }
}

/// <summary>Nişangâhın altındaki kısa bildirim: oyuncunun asist yaptığı kişi. Görünüşü öldürme akışının satırıyla aynıdır.</summary>
public partial class AssistNote : VBoxContainer
{
    private const int Rows = 3;
    private const float Stay = 2.6f, FadeTime = 0.4f;

    private sealed class Row
    {
        public PanelContainer Box = null!;
        public Label Name = null!;
        public BotTag Bot = null!;
        public float Left;
    }

    private readonly List<Row> _rows = [];

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 4);
        SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        GrowHorizontal = GrowDirection.Both;
        GrowVertical = GrowDirection.End;
        OffsetTop = OffsetBottom = 156f; // Hasar yönü yayının (138) altı
        for (int i = 0; i < Rows; i++) _rows.Add(Build());
    }

    private Row Build()
    {
        var row = new Row { Box = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false, SizeFlagsHorizontal = SizeFlags.ShrinkCenter } };
        StyleBoxFlat back = Ui.Box(HudLook.Dark, 14);
        back.ContentMarginTop = back.ContentMarginBottom = 1f;
        row.Box.AddThemeStyleboxOverride("panel", back);
        HBoxContainer line = Ui.Row(12);
        row.Box.AddChild(line);
        line.AddChild(HudLook.Soft(Ui.Text(Words.Of("ASİST"), 21, Palette.Accent, font: Ui.Bold), 3));
        line.AddChild(row.Bot = new BotTag(21));
        line.AddChild(row.Name = HudLook.Soft(Ui.Text("", 21), 3));
        AddChild(row.Box);
        return row;
    }

    public void Add(Soldier victim)
    {
        Row row = _rows[0];
        _rows.RemoveAt(0);
        _rows.Add(row);
        MoveChild(row.Box, Rows - 1);
        row.Bot.Visible = victim.IsBot;
        HudLook.Fit(row.Name, victim.DisplayName, 200f - BotTag.Room(victim, 21, 12f));
        row.Name.AddThemeColorOverride("font_color", HudLook.Name(victim.Team));
        row.Box.Modulate = Colors.White;
        row.Box.Visible = true;
        row.Left = Stay;
    }

    public override void _Process(double delta)
    {
        foreach (Row row in _rows)
        {
            if (row.Left <= 0f) continue;
            row.Left -= (float)delta;
            if (row.Left < FadeTime) row.Box.Modulate = new Color(1f, 1f, 1f, Mathf.Max(0f, row.Left / FadeTime));
            if (row.Left <= 0f) row.Box.Visible = false;
        }
    }
}
