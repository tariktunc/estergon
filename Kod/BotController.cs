using Godot;

namespace KasabaCephesi;

/// <summary>
/// Bot beyni. Görür, duyar, tepki süresi kadar bekler, nişanını yavaşça oturtur ve kısa seriler atar.
/// Duvar arkasını bilmez: hedefi yalnızca görüş hattı açıkken takip eder.
/// Kapmacada takımca paylaşarak bölgelere gider, bölge alınana kadar içinde kalır.
/// </summary>
public partial class BotController : Node
{
    /// <summary>Hatalar derecedir; NearMiss metredir, yakında da ıskalatır (derece yakında birkaç santim eder).</summary>
    private readonly record struct Skill(float Reaction, float BaseError, float FirstError, float NearMiss, float TurnSpeed, float BurstPause, float HeadChance);

    private const float SightRange = 65f, HearRange = 32f;

    private readonly RandomNumberGenerator _rng = new();
    private Match _match = null!;
    private Soldier _soldier = null!;
    private Skill _skill;

    private Soldier? _target;
    private bool _aimHead;
    private float _visibleFor, _lostFor;
    private Vector3 _lastSeen;
    private Vector2 _error, _errorGoal;
    private float _errorTimer;
    private int _burstLeft;
    private float _burstPause;
    private float _think;

    private Vector3[] _path = [];
    private int _pathIndex;
    private Vector3 _goal;
    private float _repath, _wait;
    private bool _investigating;
    private Vector3? _watch;
    private Zone? _kept; // Nöbet kararı verilmiş bölge

    private float _holdLeft; // Kendi bölgesinde nöbet süresi

    private float _strafe, _strafeTimer;
    private float _stuckTimer;
    private Vector3 _stuckFrom;
    private float _jumpFor;
    private float _yaw, _pitch;

    /// <summary>Kapmacada gittiği ya da tuttuğu bölge.</summary>
    public Zone? Objective { get; private set; }

    /// <summary>Hedef bölgenin içinde ve bölge henüz tam bizim değil.</summary>
    private bool Capturing => Objective is { } zone && !zone.Safe(_soldier.Team) && zone.Contains(_soldier.GlobalPosition);

    public void Setup(Match match, Soldier soldier, Difficulty difficulty)
    {
        _match = match;
        _soldier = soldier;
        _rng.Seed = (ulong)(31337 + soldier.Id * 6151);
        Level = difficulty;
        _think = _rng.Randf() * 0.15f;
    }

    /// <summary>Botun seviyesi; maç sürerken de değişebilir.</summary>
    public Difficulty Level
    {
        set => _skill = value switch
        {
            Difficulty.Easy => new Skill(0.95f, 3.3f, 9f, 0.65f, 3.0f, 0.95f, 0.02f),
            Difficulty.Hard => new Skill(0.22f, 0.55f, 2.4f, 0f, 10f, 0.2f, 0.3f),
            _ => new Skill(0.6f, 1.45f, 5.2f, 0.5f, 5.6f, 0.45f, 0.10f),
        };
    }

    public override void _Ready()
    {
        ProcessPhysicsPriority = -1;
        _match.ShotFired += OnShotHeard;
        _match.Damaged += OnDamaged;
    }

    public override void _ExitTree()
    {
        _match.ShotFired -= OnShotHeard;
        _match.Damaged -= OnDamaged;
    }

    /// <summary>Her doğuşta silah seçer: çoğu karabina, bazıları makineli, az sayıda keskin nişancı.</summary>
    public WeaponKind PickWeapon() => _rng.Randf() switch { < 0.52f => WeaponKind.Carbine, < 0.86f => WeaponKind.Smg, _ => WeaponKind.Sniper };

    public void OnSpawn(float yaw)
    {
        _yaw = yaw;
        _pitch = 0f;
        _target = null;
        _path = [];
        _investigating = false;
        _wait = _rng.Randf() * 0.6f;
        _stuckFrom = _soldier.GlobalPosition;
        _stuckTimer = 0f;
        _holdLeft = 0f;
        Objective = null;
        PickGoal();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_soldier.Alive || _match.Frozen) return;
        float dt = (float)delta;

        _think -= dt;
        if (_think <= 0f)
        {
            _think = 0.12f;
            LookForTarget();
        }

        var cmd = new SoldierCommand();
        if (_target is not null) Fight(dt, ref cmd);
        else Travel(dt, ref cmd);

        _jumpFor -= dt;
        cmd.Jump = _jumpFor > 0f;
        cmd.Yaw = _yaw;
        cmd.Pitch = _pitch;
        _soldier.Cmd = cmd;
    }

    // ---------------------------------------------------------------- Algı

    private void LookForTarget()
    {
        if (_target is { Alive: false }) _target = null;

        Soldier? best = null;
        float bestScore = float.MaxValue;
        foreach (Soldier other in _match.Soldiers)
        {
            if (!other.Alive || !_match.Hostile(_soldier, other)) continue;
            float distance = _soldier.EyePosition.DistanceTo(other.ChestPosition);
            if (distance > SightRange || !InView(other, distance) || !CanSee(other)) continue;
            float score = other == _target ? distance * 0.6f : distance; // Hedefi boş yere değiştirme.
            if (other.Protected) score += 60f; // Yeni doğanı ancak başka hedef yoksa gözler.
            if (score >= bestScore) continue;
            bestScore = score;
            best = other;
        }

        if (best is null)
        {
            if (_target is null) return;
            _lostFor += 0.12f;
            _visibleFor = 0f;
            if (_lostFor < 0.9f) return;
            Investigate(_lastSeen);
            _target = null;
            return;
        }

        if (best != _target)
        {
            _target = best;
            _visibleFor = 0f;
            _aimHead = _rng.Randf() < _skill.HeadChance;
            _burstLeft = 0;
            _burstPause = 0f;
            _error = RandomError(_skill.FirstError);
        }
        _lostFor = 0f;
        _lastSeen = best.GlobalPosition;
    }

    private bool InView(Soldier other, float distance)
    {
        if (other == _target || distance < 3.5f) return true;
        Vector3 to = other.ChestPosition - _soldier.EyePosition;
        float angle = Mathf.Abs(Mathf.AngleDifference(_yaw, YawTo(to)));
        return angle < Mathf.DegToRad(62f);
    }

    private bool CanSee(Soldier other) => ClearLine(other.ChestPosition) || ClearLine(other.EyePosition);

    private bool ClearLine(Vector3 point)
    {
        var query = PhysicsRayQueryParameters3D.Create(_soldier.EyePosition, point, Layers.World);
        return _soldier.GetWorld3D().DirectSpaceState.IntersectRay(query).Count == 0;
    }

    private void OnShotHeard(ShotInfo shot)
    {
        if (!_soldier.Alive || _target is not null || !_match.Hostile(_soldier, shot.Shooter)) return;
        if (shot.From.DistanceTo(_soldier.GlobalPosition) > HearRange || _rng.Randf() > 0.25f) return;
        if (Objective is null) Investigate(shot.Shooter.GlobalPosition);
        else if (_wait > 0f || Capturing) _watch = shot.Shooter.GlobalPosition; // Görevini bırakmaz, o yana bakar.
    }

    private void OnDamaged(DamageInfo info)
    {
        if (info.Victim != _soldier || info.Fatal || _target is not null || info.Attacker == _soldier) return;
        // Vurulunca o yöne döner; tepki süresi yine işler.
        _yaw = Mathf.LerpAngle(_yaw, YawTo(info.Attacker.GlobalPosition - _soldier.GlobalPosition), 0.55f);
        Investigate(info.Attacker.GlobalPosition);
        _think = Mathf.Min(_think, 0.05f);
    }

    // ---------------------------------------------------------------- Çatışma

    private void Fight(float dt, ref SoldierCommand cmd)
    {
        Soldier target = _target!;
        bool visible = _lostFor <= 0f;
        if (visible && !target.Protected) _visibleFor += dt; // Doğuş koruması biterken nişan hazır olmasın.

        Vector3 point = visible ? (_aimHead ? target.EyePosition : target.ChestPosition) : _lastSeen + Vector3.Up * 1.2f;
        Vector3 to = point - _soldier.EyePosition;
        float distance = to.Length();

        // Hata, takip süresi uzadıkça tabana iner; hızlı hedefte büyür.
        float settle = Mathf.Exp(-_visibleFor * 1.7f);
        float size = Mathf.Lerp(_skill.BaseError, _skill.FirstError, settle) + Mathf.RadToDeg(_skill.NearMiss / Mathf.Max(distance, 4f));
        size *= 1f + target.HorizontalSpeed * 0.06f;
        if (_soldier.Weapon.Kind == WeaponKind.Sniper) size *= 0.6f; // Dürbünle nişan daha oturaklıdır.
        _errorTimer -= dt;
        if (_errorTimer <= 0f)
        {
            _errorTimer = _rng.RandfRange(0.15f, 0.4f);
            _errorGoal = RandomError(size);
        }
        _error = _error.Lerp(_errorGoal, 1f - Mathf.Exp(-6f * dt));

        float wantedYaw = YawTo(to) + Mathf.DegToRad(_error.X);
        float wantedPitch = PitchTo(to) + Mathf.DegToRad(_error.Y);
        TurnTowards(wantedYaw, wantedPitch, _skill.TurnSpeed, dt);

        cmd.Aim = distance > 9f;
        WeaponSpec gun = _soldier.Weapon.Spec;
        cmd.Reload = !visible && _soldier.Weapon.Magazine < gun.MagazineSize * 0.4f;

        bool onTarget = Mathf.Abs(Mathf.AngleDifference(_yaw, wantedYaw)) < Mathf.DegToRad(3f) && Mathf.Abs(_pitch - wantedPitch) < Mathf.DegToRad(3f);
        _burstPause -= dt;
        if (visible && _visibleFor > _skill.Reaction && onTarget && _burstPause <= 0f && !target.Protected)
        {
            if (_burstLeft <= 0) _burstLeft = gun.Kind == WeaponKind.Sniper ? 1 : distance > 30f ? _rng.RandiRange(2, 4) : _rng.RandiRange(4, 8);
            // Keskin nişancı, dürbüne tam oturmadan ateş etmez.
            cmd.Fire = gun.Kind != WeaponKind.Sniper || distance < 6f || _soldier.AimAmount > 0.95f;
        }

        // Yana kay, yakındaysa geri çekil, uzaktaysa yaklaş.
        _strafeTimer -= dt;
        if (_strafeTimer <= 0f)
        {
            _strafeTimer = _rng.RandfRange(0.5f, 1.4f);
            _strafe = _rng.RandiRange(-1, 1);
        }
        (float near, float far) = gun.Kind switch { WeaponKind.Smg => (3f, 13f), WeaponKind.Sniper => (16f, 60f), _ => (5f, 34f) };
        float forward = distance > far ? -0.7f : distance < near ? 0.6f : 0f;
        cmd.Move = SafeMove(new Vector2(_strafe, forward));
        cmd.Crouch = distance > 22f && _strafe == 0f;
        if (!visible)
        {
            if (!Capturing) MoveAlongPath(_lastSeen, dt, ref cmd, faceMovement: false);
            cmd.Sprint = false;
        }
    }

    /// <summary>Match, bu botun mermisi çıktığında çağırır.</summary>
    public void OnFired()
    {
        if (--_burstLeft <= 0) _burstPause = _skill.BurstPause * _rng.RandfRange(0.7f, 1.4f);
    }

    /// <summary>Çatışırken duvara ya da boşluğa doğru yürümesin.</summary>
    private Vector2 SafeMove(Vector2 move)
    {
        if (move == Vector2.Zero) return move;
        Vector3 world = new Basis(Vector3.Up, _yaw) * new Vector3(move.X, 0f, move.Y).Normalized();
        if (Capturing && !Objective!.Contains(_soldier.GlobalPosition + world * 1.2f)) return Vector2.Zero; // Bölgeden taşma.
        Vector3 ahead = _soldier.GlobalPosition + Vector3.Up * 0.5f + world * 1.1f;
        var space = _soldier.GetWorld3D().DirectSpaceState;
        bool wall = space.IntersectRay(PhysicsRayQueryParameters3D.Create(_soldier.GlobalPosition + Vector3.Up * 0.5f, ahead, Layers.World)).Count > 0;
        bool floor = space.IntersectRay(PhysicsRayQueryParameters3D.Create(ahead, ahead + Vector3.Down * 1.3f, Layers.World)).Count > 0;
        if (!wall && floor) return move;
        _strafe = -_strafe;
        return Vector2.Zero;
    }

    // ---------------------------------------------------------------- Dolaşma

    private void Travel(float dt, ref SoldierCommand cmd)
    {
        cmd.Reload = _soldier.Weapon.Magazine < _soldier.Weapon.Spec.MagazineSize * 0.6f;
        if (_holdLeft > 0f) _holdLeft -= dt;
        if (_wait > 0f)
        {
            _wait -= dt;
            if (_watch is { } spot) TurnTowards(YawTo(spot - _soldier.GlobalPosition), 0f, 4.5f, dt);
            else _yaw += Mathf.Sin(_wait * 2.1f) * 0.7f * dt; // Beklerken etrafı tarar.
            cmd.Crouch = Objective is not null && _wait > 0.6f;
            return;
        }

        if (!MoveAlongPath(_goal, dt, ref cmd, faceMovement: true)) return;
        _watch = null;
        _wait = _investigating ? _rng.RandfRange(0.4f, 1.2f) : _rng.RandfRange(0.2f, 2.2f);
        _investigating = false;
        PickGoal();
    }

    private void PickGoal()
    {
        if (_match.Zones.Count > 0) PickZoneGoal();
        else PickPatrolGoal();
    }

    /// <summary>
    /// Kapmacada nereye? Alınmamış ve yakın bölge önceliklidir; arkadaşların gittiği yer ve
    /// zaten bizim olan bölge geri planda kalır, saldırıya uğrayan bölgemiz öne çıkar.
    /// </summary>
    private void PickZoneGoal()
    {
        Team team = _soldier.Team;
        _path = [];
        if (Objective is { } held && held.Contains(_soldier.GlobalPosition))
        {
            if (Capturing || _holdLeft > 0f)
            {
                _goal = SpotIn(held);
                return;
            }
            if (Objective != _kept && _rng.Randf() < 0.3f) // Yeni alınan bölgede bazen nöbet tutulur.
            {
                _kept = held;
                _holdLeft = _rng.RandfRange(4f, 9f);
                _goal = SpotIn(held);
                return;
            }
        }

        Zone best = _match.Zones[0];
        float lowest = float.MaxValue;
        foreach (Zone zone in _match.Zones)
        {
            int friends = _match.BotsHeadingTo(zone, this, team);
            float cost = zone.Center.DistanceTo(_soldier.GlobalPosition) * 0.6f + _rng.Randf() * 14f;
            if (zone.Safe(team)) cost += 34f + friends * 22f;
            else cost += friends * 9f - (zone.Owner == team ? 12f : 0f);
            if (cost >= lowest) continue;
            lowest = cost;
            best = zone;
        }
        Objective = best;
        if (!best.Safe(team)) _kept = null;
        _goal = SpotIn(best);
    }

    /// <summary>Bölgenin içinde yürünebilen rastgele bir nokta.</summary>
    private Vector3 SpotIn(Zone zone)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            Vector3 middle = zone.Spots[_rng.RandiRange(0, zone.Spots.Count - 1)];
            Vector3 way = Vector3.Forward.Rotated(Vector3.Up, _rng.Randf() * Mathf.Tau) * Mathf.Sqrt(_rng.Randf()) * (zone.Radius - 1.6f);
            Vector3 spot = NavigationServer3D.MapGetClosestPoint(_match.Map.NavigationMap, middle + way);
            if (zone.Contains(spot) && Mathf.Abs(spot.Y - middle.Y) < 0.7f) return spot;
        }
        return zone.Spots[0];
    }

    private void PickPatrolGoal()
    {
        // Ön cephe duygusu: düşman tarafındaki ve ortadaki noktalar daha sık seçilir.
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector3 spot = _match.Map.HotSpots[_rng.RandiRange(0, _match.Map.HotSpots.Count - 1)];
            float advance = _match.Map.Advance(_soldier.Team, spot);
            float chance = _match.Settings.Solo ? 1f : advance < 0.25f ? 0.35f : advance < 0.7f ? 1f : 0.7f; // Deathmatch'te cephe yok.
            if (spot.DistanceTo(_soldier.GlobalPosition) < 7f || _rng.Randf() > chance) continue;
            _goal = spot + new Vector3(_rng.RandfRange(-1.2f, 1.2f), 0f, _rng.RandfRange(-1.2f, 1.2f));
            break;
        }
        _path = [];
    }

    private void Investigate(Vector3 position)
    {
        if (Capturing)
        {
            _watch = position; // Bölgeyi bırakmaz, tehlikeye döner.
            _wait = Mathf.Max(_wait, _rng.RandfRange(0.5f, 1.2f));
            return;
        }
        _goal = position;
        _investigating = true;
        _wait = 0f;
        _path = [];
    }

    /// <summary>Hedefe yürür; varınca (ya da yol yoksa) true döner.</summary>
    private bool MoveAlongPath(Vector3 goal, float dt, ref SoldierCommand cmd, bool faceMovement)
    {
        _repath -= dt;
        if (_path.Length == 0 || _repath <= 0f)
        {
            _repath = 1.2f + _rng.Randf() * 0.6f;
            _path = NavigationServer3D.MapGetPath(_match.Map.NavigationMap, _soldier.GlobalPosition, goal, true);
            _pathIndex = 1;
            if (_path.Length < 2) return true;
        }

        while (_pathIndex < _path.Length && Flat(_path[_pathIndex] - _soldier.GlobalPosition).Length() < 0.45f) _pathIndex++;
        if (_pathIndex >= _path.Length) return true;

        Vector3 to = Flat(_path[_pathIndex] - _soldier.GlobalPosition);
        Vector3 heading = (to.Normalized() + Separation()).Normalized();
        if (faceMovement) TurnTowards(YawTo(to), 0f, 4.5f, dt);

        Vector3 local = heading.Rotated(Vector3.Up, -_yaw);
        cmd.Move = new Vector2(local.X, local.Z);
        bool straight = _pathIndex >= _path.Length - 1 || to.Length() > 4f;
        cmd.Sprint = faceMovement && straight && local.Z < -0.9f && Flat(goal - _soldier.GlobalPosition).Length() > 14f;

        CheckStuck(dt);
        return false;
    }

    private Vector3 Separation()
    {
        Vector3 push = Vector3.Zero;
        foreach (Soldier other in _match.Soldiers)
        {
            if (other == _soldier || !other.Alive) continue;
            Vector3 away = Flat(_soldier.GlobalPosition - other.GlobalPosition);
            float distance = away.Length();
            if (distance is > 0.01f and < 1.4f) push += away / distance * (1.4f - distance);
        }
        return push * 0.8f;
    }

    private void CheckStuck(float dt)
    {
        _stuckTimer += dt;
        if (_stuckTimer < 1.4f) return;
        float moved = Flat(_soldier.GlobalPosition - _stuckFrom).Length();
        _stuckTimer = 0f;
        _stuckFrom = _soldier.GlobalPosition;
        if (moved > 0.7f) return;
        _match.StuckCount++;
        _jumpFor = 0.1f;
        _investigating = false;
        PickGoal();
    }

    // ---------------------------------------------------------------- Yardımcılar

    private void TurnTowards(float yaw, float pitch, float speed, float dt)
    {
        float blend = 1f - Mathf.Exp(-speed * 1.6f * dt);
        float limit = speed * 1.25f * dt; // radyan
        _yaw = Mathf.Wrap(_yaw + Mathf.Clamp(Mathf.AngleDifference(_yaw, yaw) * blend, -limit, limit), -Mathf.Pi, Mathf.Pi);
        _pitch = Mathf.Clamp(_pitch + Mathf.Clamp((pitch - _pitch) * blend, -limit, limit), -1.4f, 1.4f);
    }

    private Vector2 RandomError(float degrees)
    {
        float angle = _rng.Randf() * Mathf.Tau;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f) * degrees * _rng.RandfRange(0.35f, 1f);
    }

    private static Vector3 Flat(Vector3 v) => new(v.X, 0f, v.Z);
    private static float YawTo(Vector3 v) => Mathf.Atan2(-v.X, -v.Z);
    private static float PitchTo(Vector3 v) => Mathf.Atan2(v.Y, new Vector2(v.X, v.Z).Length());
}
