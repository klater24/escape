using escape.Interfaces;
using escape.Collisions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using escape.Sprites;
using escape;

public enum Direction
{
    Up,
    Down,
    Left,
    Right
}

public class Player : IGameResettable, IMoveCollider
{
    private Vector2 _position;
    private readonly Vector2 _initialPosition;

    public Rectangle Bounds => new Rectangle((int)Position.X, (int)Position.Y, 48, 48);
    public Collision Category => Collision.Player;
    public const int StartingHealth = 3;
    public int MaxHealth { get; private set; } = StartingHealth;
    public float Health { get; private set; } = StartingHealth;
    public bool IsDefeated => Health == 0;
    public bool IsCollisionEnabled => !IsDefeated;
    public Vector2 Position
    {
        get => _position;
        set
        {
            _position = value;
            _sprites.SetPosition(value);
        }
    }
    internal Action<Vector2>? BeforeTopDownMove { get; set; }

    // The obstacles that the player can collide with
    public IReadOnlyList<ISolidCollider> Obstacles { get; set; }
        = Array.Empty<ISolidCollider>();
    private Direction facingDirection;
    private readonly SideScrollingMovement _sideMovement = new();
    private Vector2 _topDownVelocity;
    public bool IsSideScrolling { get; private set; }

    private bool CanStartAction => !IsDefeated && _state.CanStartAction;

    public void SetSideScrolling(bool enabled)
    {
        IsSideScrolling = enabled;
        // Room transitions should never carry a fall or a held movement into the next room
        _sideMovement.Reset();
        StopMoving();
        if (enabled) facingDirection = Direction.Right;
    }

    public void Jump()
    {
        if (IsSideScrolling && CanStartAction)
            _sideMovement.TryJump(this, Obstacles);
    }
    private readonly PlayerSprites _sprites;
    private readonly PlayerStateMachine _state = new();
    private const float TopDownSpeed = 90f; // Pixels per second, equivalent to 1.5 per update at 60 Hz.

    public SwordHitbox Sword { get; }
    public bool IsAttacking => !IsDefeated && _state.Current == PlayerState.Attacking;
    public bool IsSwordActive => IsAttacking && _state.IsSwordActive;

    public Player(Vector2 intiPos, Texture2D spriteSheet)
    {
        facingDirection = Direction.Down;
        _initialPosition = intiPos;
        Sword = new SwordHitbox(this);
        _sprites = SpriteFactory.CreatePlayerSprites(spriteSheet, intiPos);
        Position = intiPos;
    }

    public Vector2 getPosit()
    {
        return Position;
    }
    public void Move(Direction direct)
    {
        if (!CanStartAction) return;
        if (IsSideScrolling && (direct == Direction.Up || direct == Direction.Down))
            return;

        _state.Walk();
        facingDirection = direct;
        _sprites.Face(direct);

        Vector2 movement = direct switch
        {
            Direction.Up => -Vector2.UnitY,
            Direction.Down => Vector2.UnitY,
            Direction.Left => -Vector2.UnitX,
            Direction.Right => Vector2.UnitX,
            _ => Vector2.Zero
        };

        if (IsSideScrolling)
            _sideMovement.SetHorizontalInput(movement.X);
        else
            _topDownVelocity += movement * TopDownSpeed;
    }

    public Direction GetFacingDirection()
    {
        return facingDirection;
    }
    public void Attack()
    {
        if (!CanStartAction) return;

        _state.StartAttack();
        Sword.Reset();
        _sprites.StartAttack(Position);
    }
    public void Walk()
    {
        if (IsDefeated) return;
        _state.Walk();
    }
    public void Idle()
    {
        if (IsDefeated) return;
        _state.Idle();
    }
    public void Damage()
    {
        if (IsDefeated || !_state.CanTakeDamage)
            return;
        Health = Math.Max(Health - 0.5f, 0f);
        CancelAttack();
        _state.StartDamage();
        _sprites.StartDamage(Position);
    }
    public void RestoreHealth(float amount = 0.5f)
    {
        if (IsDefeated || amount <= 0)
            return;

        Health = Math.Min(Health + amount, MaxHealth);
    }

    public void IncreaseMaxHealth(int amount = 1)
    {
        if (amount <= 0)
            return;

        MaxHealth += amount;
        Health += amount;
    }
    public void StopMoving()
    {
        _topDownVelocity = Vector2.Zero;
        _state.StopMoving();
    }

    public void Reset()
    {
        SetSideScrolling(false);
        MaxHealth = StartingHealth;
        Health = MaxHealth;
        facingDirection = Direction.Down;
        _state.Reset();
        Sword.Reset();
        _sprites.Reset();
        Position = _initialPosition;
    }

    public void CancelAttack()
    {
        _state.CancelAttack();
        Sword.Reset();
    }

    public void Update(GameTime gameTime)
    {
        // Held commands supply velocity again each update.
        Vector2 topDownVelocity = _topDownVelocity;
        _topDownVelocity = Vector2.Zero;
        if (IsDefeated) return;

        float elapsedSeconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        // Gravity keeps running during attacks and damage so the player cannot hover
        if (IsSideScrolling)
            _sideMovement.Update(this, Obstacles, gameTime);
        else
        {
            Vector2 displacement = topDownVelocity * elapsedSeconds;
            if (displacement.X != 0f)
            {
                Vector2 horizontal = new(displacement.X, 0f);
                BeforeTopDownMove?.Invoke(horizontal);
                EnvironmentCollisionResolver.Move(this, horizontal, Obstacles);
            }
            if (displacement.Y != 0f)
            {
                Vector2 vertical = new(0f, displacement.Y);
                BeforeTopDownMove?.Invoke(vertical);
                EnvironmentCollisionResolver.Move(this, vertical, Obstacles);
            }
        }

        _sprites.Update(_state.Current, facingDirection, gameTime);
        _state.Update(elapsedSeconds);
    }

    public void Draw(SpriteBatch spriteBatch) =>
        _sprites.Draw(_state.Current, facingDirection, spriteBatch);
}
