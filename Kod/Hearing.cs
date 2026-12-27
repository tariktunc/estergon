using Godot;

namespace Estergon;

/// <summary>
/// Seslerin oyuncuya ulaşma yolu. Dinleyici o an bakılan kameradır (ölünce de ölüm kamerası). Sağ-sol ayrımını motor yapar
/// (gücü project.godot, 3d_panning_strength: 1 iken tam yandaki ses öbür kulakta hiç duyulmaz ve kulaklıkta yorar); arkadan gelen
/// ses hafif, araya duvar giren ses çok boğuk duyulsun diye ses başlarken uygun yola (AudioBus) verilir.
/// </summary>
public static class Hearing
{
    public const string Open = "Master", Behind = "Arka", Walled = "Duvar";

    /// <summary>Boğuk yolları bir kez kurar; ikisi de ana yola bağlıdır, oyunun ses ayarına uyar. Üst üste binen atışlar kırpılmasın diye çıkış sınırlanır.</summary>
    public static void Build()
    {
        if (AudioServer.GetBusIndex(Behind) >= 0) return;
        AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -0.5f });
        Add(Behind, new AudioEffectHighShelfFilter { CutoffHz = 1400f, Gain = 0.35f });
        Add(Walled, new AudioEffectLowPassFilter { CutoffHz = 750f, Db = AudioEffectFilter.FilterDB.Filter12Db });
    }

    private static void Add(string name, AudioEffect effect)
    {
        int bus = AudioServer.BusCount;
        AudioServer.AddBus();
        AudioServer.SetBusName(bus, name);
        AudioServer.SetBusSend(bus, Open);
        AudioServer.AddBusEffect(bus, effect);
    }

    public static bool Reaches(Node3D world, Vector3 place, float reach) =>
        world.GetViewport().GetCamera3D() is not { } ear || ear.GlobalPosition.DistanceSquaredTo(place) < reach * reach;

    private static readonly PhysicsRayQueryParameters3D Ray = new() { CollisionMask = Layers.World };

    /// <summary>Bu noktadan gelen sesin yolu: açık, arkada ya da duvarın ardında. Uzun süren sesler arada bir yeniden sormalıdır.</summary>
    public static string BusAt(Node3D world, Vector3 place)
    {
        if (world.GetViewport().GetCamera3D() is not { } ear) return Open;
        Vector3 way = place - ear.GlobalPosition;
        float far = way.Length();
        if (far < 1f) return Open;
        way /= far;
        (Ray.From, Ray.To) = (ear.GlobalPosition, place - way * 0.15f);
        using Godot.Collections.Dictionary hit = world.GetWorld3D().DirectSpaceState.IntersectRay(Ray);
        if (hit.Count > 0) return Walled;
        return way.Dot(ear.GlobalBasis.Z) > 0.35f ? Behind : Open; // Kameranın +Z'si arkasıdır.
    }
}
