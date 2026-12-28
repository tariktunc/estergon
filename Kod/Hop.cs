using Godot;

namespace Estergon;

/// <summary>Zıplama ve havada yön verme: art arda zıplarken hız korunur, dönerek en çok HopLimit katına çıkar.</summary>
public partial class Soldier
{
    /// <summary>Zıplayarak varılabilecek en yüksek hız, yerdeki hızının katı olarak.</summary>
    public const float HopLimit = 1.1f;

    /// <summary>Yere inmeden bu kadar önce basılan zıplama unutulmaz; indikten sonra bu kadar süre fazla hız korunur (sn).</summary>
    private const float JumpMemory = 0.1f, HopGrace = 0.07f;
    /// <summary>Havada hız yitirmeden dönüş (radyan/sn) ve yana basıp dönerken kazanılan hız (m/sn²).</summary>
    private const float AirTurn = 2.4f, AirGain = 1f;

    private float _jumpAsked, _groundFor, _airPace;

    private void ResetHop() => (_jumpAsked, _groundFor, _airPace) = (0f, 1f, 0f);

    /// <summary>Bu adımda yerden kalkılıyor mu? Eğilen de zıplar, havada da eğik kalır.</summary>
    private bool Hop(float dt, bool grounded)
    {
        _groundFor = grounded ? _groundFor + dt : 0f;
        _jumpAsked = Cmd.Jump ? JumpMemory : _jumpAsked - dt;
        if (!grounded || _jumpAsked <= 0f || Sliding || Skill.Dash) return false;
        _jumpAsked = 0f;
        return true;
    }

    /// <summary>Yatay hızın bu adımdaki yeni değeri. grounded: ayak yere basıyor ve zıplanmıyor.</summary>
    private Vector3 Glide(Vector3 speed, Vector3 wish, bool grounded, float dt)
    {
        float now = speed.Length(), pace = wish.Length(), limit = Skills.On ? SkillTable.TopHop : float.PositiveInfinity;
        if (Skill.Slowed) _airPace = pace; // Yavaşlayan, zıplayarak eski hızını sürdüremez.
        bool free = pace > 0.1f && !Aiming && !Crouching; // Eğilen ve nişan alan zıplayarak hızlanamaz.
        if (grounded)
        {
            if (_groundFor > HopGrace) _airPace = pace;
            else if (free) wish *= Mathf.Clamp(now, pace, Mathf.Min(limit, Mathf.Max(pace, _airPace) * HopLimit)) / pace;
            return speed.MoveToward(wish, GroundAccel * dt);
        }

        float angle = pace > 0.1f && now > 0.5f ? speed.SignedAngleTo(wish, Vector3.Up) : Mathf.Pi;
        if (Mathf.Abs(angle) > 2f) return speed.MoveToward(wish, AirAccel * dt); // Tuşu bırakan ya da geri basan yavaşlar.
        float top = Mathf.Min(limit, (free ? Mathf.Max(pace, _airPace) : pace) * HopLimit), next = now;
        if (now > top) next = Mathf.MoveToward(now, top, AirAccel * dt);
        else if (now < pace) next = Mathf.MoveToward(now, pace, AirAccel * dt);
        else if (free && Mathf.Abs(angle) > 0.05f && Mathf.Abs(Cmd.Move.X) > 0.1f) next = Mathf.Min(now + AirGain * dt, top);
        return speed.Rotated(Vector3.Up, Mathf.Clamp(angle, -AirTurn * dt, AirTurn * dt)) * (next / now);
    }
}
