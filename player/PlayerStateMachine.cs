namespace escape;

internal enum PlayerState
{
    Idle,
    Walking,
    Attacking,
    Damaged
}

internal sealed class PlayerStateMachine
{
    private const float AttackDuration = 0.48f;
    private const float DamageDuration = 0.72f;
    private const float DamageCooldown = 5f;
    private const float SwordActiveStart = 0.12f;
    private const float SwordActiveEnd = 0.36f;

    private float _stateTime;
    private float _damageCooldown;

    public PlayerState Current { get; private set; } = PlayerState.Idle;
    public bool CanStartAction => Current is PlayerState.Idle or PlayerState.Walking;
    public bool CanTakeDamage => _damageCooldown <= 0f;
    public bool IsSwordActive => Current == PlayerState.Attacking &&
        _stateTime >= SwordActiveStart && _stateTime < SwordActiveEnd;

    public void Walk() => Enter(PlayerState.Walking);
    public void Idle() => Enter(PlayerState.Idle);
    public void StartAttack() => Enter(PlayerState.Attacking);

    public void StartDamage()
    {
        _damageCooldown = DamageCooldown;
        Enter(PlayerState.Damaged);
    }

    public void StopMoving()
    {
        if (Current == PlayerState.Walking)
            Idle();
    }

    public void CancelAttack()
    {
        if (Current == PlayerState.Attacking)
            Idle();
    }

    public void Reset()
    {
        _damageCooldown = 0f;
        Idle();
    }

    public void Update(float elapsedSeconds)
    {
        _damageCooldown = MathF.Max(0f, _damageCooldown - elapsedSeconds);

        if (Current is PlayerState.Attacking or PlayerState.Damaged)
        {
            _stateTime += elapsedSeconds;
            float duration = Current == PlayerState.Attacking ? AttackDuration : DamageDuration;
            if (_stateTime >= duration)
                Idle();
        }
    }

    private void Enter(PlayerState state)
    {
        Current = state;
        _stateTime = 0f;
    }
}
