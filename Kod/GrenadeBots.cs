using Godot;

namespace Estergon;

/// <summary>
/// Botların bombayla işi: kaybettiği hedefin son yerine ya da gireceği bölgeye atar, ateşten kaçınır,
/// kör olunca hedefini yitirip sersemler.
/// </summary>
public partial class BotController
{
    // Uzaklık sınırları: kendi dibine atmasın, erişemeyeceği yeri denemesin.
    private const float LobFar = 24f;
    private static float LobNear(GrenadeKind kind) => kind switch { GrenadeKind.Fire => 6.5f, GrenadeKind.Flash => 7f, _ => 9f };
    /// <summary>Aklındaki atış tutmazsa bu kadar yürüdükten sonra yeniden dener (saniye) ve en çok bu kadar dener.</summary>
    private const float LobAgain = 0.6f;
    private const int LobTries = 4;

    /// <summary>Seviyeye göre atma olasılığı ve iki bomba arasındaki en kısa süre.</summary>
    private (float Chance, float Gap) _nerve = (0.45f, 14f);
    private GrenadeKind? _lob;
    private Vector3 _lobAt;
    private float _lobYaw, _lobPitch, _lobFor, _lobRest;
    private float _awayFor, _dazeTimer, _dazeYaw;
    private Zone? _screened; // Girişine bomba düşünülmüş bölge
    private GrenadeKind _flush;
    private Vector3 _flushAt;
    private float _flushFor, _flushNext; // Aklındaki atışı bu kadar süre daha düşünür; sıradaki denemeye kalan süre
    private int _flushTries;

    /// <summary>Test ölçümleri: o anki hedefi ve bir askeri görüp göremediği.</summary>
    public Soldier? Target => _target;
    public bool Sees(Soldier other) => CanSee(other);

    private void ForgetBombs()
    {
        _lob = null;
        _awayFor = _flushFor = 0f;
        _screened = null;
        _lobRest = _rng.RandfRange(2f, 8f);
    }

    /// <summary>Hedefini gözden yitirince son görüldüğü yere bazen bomba atar; uzaksa menzile girene kadar aklında tutar.</summary>
    private void FlushOut(Vector3 at)
    {
        if (_rng.Randf() > _nerve.Chance) return;
        float distance = Flat(at - _soldier.GlobalPosition).Length();
        // Yakındakine el bombası atılmaz, kendisi de içinde kalır; ateş ya da flaş atar.
        if (Draw(distance < LobNear(GrenadeKind.Frag) ? 0f : 0.42f, 0.16f, 0.42f, 0f) is { } kind) Mean(kind, at, 7f);
    }

    /// <summary>Atmayı aklına koyar; yeri ve zamanı ThinkBombs kollar.</summary>
    private void Mean(GrenadeKind kind, Vector3 at, float patience) => (_flush, _flushAt, _flushFor, _flushNext, _flushTries) = (kind, at, patience, 0f, LobTries);

    /// <summary>Kalan bombalardan rastgele biri; paylar türlerin olasılığıdır.</summary>
    private GrenadeKind? Draw(float frag, float flash, float fire, float smoke)
    {
        Vector4 odds = new(frag, flash, fire, smoke);
        float sum = 0f;
        for (int i = 0; i < GrenadeRules.Kinds; i++) sum += odds[i] = _soldier.Belt.Of((GrenadeKind)i) > 0 ? odds[i] : 0f;
        float pick = _rng.Randf() * sum;
        for (int i = 0; i < GrenadeRules.Kinds; i++)
            if (odds[i] > 0f && (pick -= odds[i]) <= 0f) return (GrenadeKind)i;
        return null;
    }

    /// <summary>Saniyede birkaç kez: aklındaki atış için yer uygun mu, yaklaştığı bölge perdelenmeli mi?</summary>
    private void ThinkBombs(float dt)
    {
        if (_soldier.Cutting) return; // Bomba, keskiyi kapatırdı.
        _flushFor -= dt;
        _flushNext -= dt;
        CoverEntry();
        // Yeni bomba atmışsa vazgeçmez; eli boşalana kadar aklında tutar.
        if (_flushFor <= 0f || _flushNext > 0f || _lobRest > 0f || _target is not null || _lob is not null) return;
        float distance = Flat(_flushAt - _soldier.GlobalPosition).Length();
        if (distance > LobFar - 2f) return;
        if (distance < LobNear(_flush) || PlanLob(_flush, _flushAt) || --_flushTries <= 0) _flushFor = 0f;
        _flushNext = LobAgain; // Aynı yerden yeniden denemenin yararı yok; biraz yürüsün.
    }

    /// <summary>Alınacak bölgeye yaklaşırken bir kez sis ya da flaş atmayı düşünür; doğunca ya da yeni atınca önce dinlenmesi biter.</summary>
    private void CoverEntry()
    {
        if (_target is not null || _lobRest > 0f || _flushFor > 0f || Objective is not { } zone || zone == _screened || zone.Safe(_soldier.Team)) return;
        if (Flat(zone.Center - _soldier.GlobalPosition).Length() is < 9f or > LobFar - 2f) return;
        _screened = zone;
        if (_rng.Randf() < _nerve.Chance * 1.4f && Draw(0f, 0.5f, 0f, 0.5f) is { } kind) Mean(kind, zone.Spots[_rng.RandiRange(0, zone.Spots.Count - 1)], 4f);
    }

    /// <summary>Atışı hesaplar; bomba oraya gitmiyorsa, yakına düşüyorsa ya da dosta zarar verecekse vazgeçer.</summary>
    private bool PlanLob(GrenadeKind kind, Vector3 at)
    {
        Grenades bombs = _match.Grenades;
        if (_lobRest > 0f || _lob is not null || _soldier.Belt.Of(kind) == 0 || bombs.Full || !_soldier.IsOnFloor()) return false;
        float distance = Flat(at - _soldier.GlobalPosition).Length();
        float near = LobNear(kind);
        if (distance < near || distance > LobFar) return false;
        if (kind is GrenadeKind.Flash or GrenadeKind.Fire)
            foreach (Soldier friend in _match.Soldiers)
                if (friend != _soldier && friend.Alive && !_match.Hostile(_soldier, friend) && friend.GlobalPosition.DistanceTo(at) < 6f) return false;

        float yaw = YawTo(at - _soldier.GlobalPosition), rise = at.Y - _soldier.EyePosition.Y;
        Vector3 way = Flat(at - _soldier.GlobalPosition) / distance;
        float reach = distance * (kind == GrenadeKind.Fire ? 1f : 0.65f); // Yanıcı dışındakiler önüne düşüp yuvarlanır.
        for (int i = 0; i < 4; i++)
        {
            const float g = 9.8f, v2 = GrenadeRules.Speed * GrenadeRules.Speed;
            float root = v2 * v2 - g * (g * reach * reach + 2f * rise * v2);
            if (root < 0f) return false;
            float climb = Mathf.Atan((v2 - Mathf.Sqrt(root)) / (g * reach)), pitch = climb - GrenadeRules.Lift;
            if (Barred(way, climb, reach))
            {
                reach = Mathf.Min(reach * 1.3f, LobFar); // Uzağa atılan daha yüksekten geçer.
                continue;
            }
            (Vector3 from, Vector3 velocity) = bombs.Aim(_soldier, yaw, pitch);
            velocity -= Flat(_soldier.Velocity) * GrenadeRules.Carry; // Atarken durmuş olacak.
            Vector3 end = bombs.Predict(kind, from, velocity);
            if (end.DistanceTo(at) > (kind == GrenadeKind.Smoke ? 4f : 2.8f) || end.DistanceTo(_soldier.GlobalPosition) < near - 0.5f)
            {
                // Sekip aştıysa ya da kısa kaldıysa o oranda düzelt; duvara çarpan atış birkaç denemede bırakılır.
                reach = Mathf.Clamp(reach * Mathf.Clamp(distance / Mathf.Max(1f, Flat(end - _soldier.GlobalPosition).Dot(way)), 0.6f, 1.3f), 3f, LobFar);
                continue;
            }
            (_lob, _lobAt, _lobYaw, _lobPitch, _lobFor) = (kind, at, yaw, pitch, 0f);
            _soldier.Belt.Select(kind);
            return true;
        }
        return false;
    }

    /// <summary>Atışın önü kapalı mı? Bütün uçuşu hesaplamadan önce yayın ilk beşte dördüne üç ışınla bakılır.</summary>
    private bool Barred(Vector3 way, float climb, float reach)
    {
        Vector3 from = _soldier.EyePosition;
        for (int i = 1; i <= 3; i++)
        {
            float along = reach * 0.27f * i, t = along / (GrenadeRules.Speed * Mathf.Cos(climb));
            Vector3 to = _soldier.EyePosition + way * along + Vector3.Up * (GrenadeRules.Speed * Mathf.Sin(climb) - 4.9f * t) * t;
            if (_match.Grenades.Trace(from, to, out _, out _)) return true;
            from = to;
        }
        return false;
    }

    /// <summary>Atışı yürütür: döner, pimi çeker, nişan oturunca bırakır. Sürüyorsa true döner.</summary>
    private bool Lobbing(float dt, ref SoldierCommand cmd)
    {
        if (_lobRest > 0f) _lobRest -= dt;
        if (_lob is not { } kind) return false;
        _lobFor += dt;
        GrenadeBelt belt = _soldier.Belt;
        TurnTowards(_lobYaw, _lobPitch, 9f, dt);
        bool aimed = Mathf.Abs(Mathf.AngleDifference(_yaw, _lobYaw)) < 0.035f && Mathf.Abs(_pitch - _lobPitch) < 0.035f;
        cmd.Throw = _lobFor < 1.6f && !(belt.Now == GrenadeBelt.Step.Ready && aimed);
        if (belt.Now != GrenadeBelt.Step.Swing && _lobFor < 2f) return true;

        _lob = null;
        _lobRest = _nerve.Gap * _rng.RandfRange(0.8f, 1.5f);
        cmd.Throw = false;
        // Kendi flaşına bakmaz; patlamayı ve ateşi uzaktan bekler.
        if (kind == GrenadeKind.Flash) _awayFor = GrenadeRules.Fuse(kind) + 0.1f;
        else (_wait, _watch) = (kind == GrenadeKind.Smoke ? 0.8f : 2.4f, _lobAt);
        return true;
    }

    /// <summary>Attığı flaş açılana kadar sırtını döner.</summary>
    private bool LookingAway(float dt)
    {
        if (_awayFor <= 0f) return false;
        _awayFor -= dt;
        TurnTowards(YawTo(_soldier.GlobalPosition - _lobAt), 0f, 8f, dt);
        return true;
    }

    /// <summary>Körken hedefi ve nişanı yoktur: gelişigüzel döner, ağırca geri çekilir.</summary>
    private bool Dazed(float dt, ref SoldierCommand cmd)
    {
        if (!_match.Grenades.Blinded(_soldier)) return false;
        if (_target is not null)
        {
            Investigate(_lastSeen);
            _target = null;
        }
        _lob = null;
        _awayFor = _visibleFor = 0f; // Gözü açılınca tepki süresi baştan işler.
        _dazeTimer -= dt;
        if (_dazeTimer <= 0f)
        {
            _dazeTimer = _rng.RandfRange(0.25f, 0.6f);
            _dazeYaw = _yaw + _rng.RandfRange(-1.1f, 1.1f);
            _strafe = _rng.RandiRange(-1, 1);
        }
        TurnTowards(_dazeYaw, _rng.RandfRange(-0.25f, 0.15f), 2.5f, dt);
        cmd.Move = SafeMove(new Vector2(_strafe * 0.5f, 0.4f));
        cmd.Crouch = true;
        return true;
    }

    /// <summary>Alevin içindeyse en kısa yoldan çıkar, önündeyse sönmesini bekler.</summary>
    private void AvoidFire(ref SoldierCommand cmd)
    {
        Grenades bombs = _match.Grenades;
        if (bombs.Fires == 0) return;
        Vector3 here = _soldier.GlobalPosition;
        if (bombs.Burning(here, 0.75f))
        {
            int shortest = int.MaxValue;
            Vector3 way = Vector3.Zero;
            for (int i = 0; i < 8; i++)
            {
                Vector3 side = Vector3.Forward.Rotated(Vector3.Up, _yaw + i * Mathf.Tau / 8f);
                for (int step = 1; step <= 4 && step < shortest; step++)
                {
                    Vector3 there = here + side * step * 1.1f;
                    if (bombs.Trace(here + Vector3.Up * 0.5f, there + Vector3.Up * 0.5f, out _, out _)) break;
                    if (bombs.Burning(there, 0.75f)) continue;
                    (shortest, way) = (step, side);
                }
            }
            if (way == Vector3.Zero) return;
            Vector3 local = way.Rotated(Vector3.Up, -_yaw);
            cmd.Move = new Vector2(local.X, local.Z);
            cmd.Crouch = false;
        }
        else if (cmd.Move != Vector2.Zero)
        {
            Vector3 ahead = new Basis(Vector3.Up, _yaw) * new Vector3(cmd.Move.X, 0f, cmd.Move.Y).Normalized();
            if (!bombs.Burning(here + ahead * 1.2f, 0.75f) && !bombs.Burning(here + ahead * 0.6f, 0.75f)) return;
            cmd.Move = Vector2.Zero;
            (_stuckTimer, _stuckFrom) = (0f, here); // Bekliyor, takılmış değil.
        }
    }
}
