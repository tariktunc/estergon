using System;
using Godot;

namespace Estergon;

/// <summary>Bağlantının ölçüsü: kaybolan paketler ve ağ takılmaları. FPS göstergesinde görünür.</summary>
public partial class Net
{
    /// <summary>Konuk bu kadar süre (sn) durum alamazsa "ağ takılması" sayılır.</summary>
    private const double StallTime = 0.2;

    private bool _streaming;
    private double _stateGap;

    /// <summary>Konukta: durum akışının 200 ms'den uzun kesilme sayısı. Çizim takılması buraya girmez.</summary>
    public int Stalls { get; private set; }

    /// <summary>Oda sahibinden gelirken kaybolan paketlerin payı (yüzde).</summary>
    public int LossPercent => IsClient ? Mathf.RoundToInt(HostClock.Loss * 100.0) : 0;

    private void StreamCame() => (_streaming, _stateGap) = (true, 0.0);
    private void StreamEnds() => (_streaming, _stateGap) = (false, 0.0);

    /// <summary>Durum akışı kesildi mi? Bu bilgisayarın kendi uzun kareleri sayılmaz.</summary>
    private void WatchStream(double delta)
    {
        if (!_streaming) return;
        double before = _stateGap;
        _stateGap += Math.Min(delta, 0.05);
        if (before < StallTime && _stateGap >= StallTime) Stalls++;
    }
}
