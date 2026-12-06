using escape.Interfaces;
using escape.Collisions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using escape.Sprites;
using System;
public enum Direction
{
    Up,
    Down,
    Left,
    Right
}
public enum State
{
    Idle,
    Walking,
    Attacking,
    Damaged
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
            UpdateSpritePositions();
        }
    }
    internal Action<Vector2>? BeforeTopDownMove { get; set; }

    // The obstacles that the player can collide with
    public IReadOnlyList<ISolidCollider> Obstacles { get; set; }
        = Array.Empty<ISolidCollider>();
    private Direction facingDirection;
    private readonly escape.SideScrollingMovement _sideMovement = new();
    public bool IsSideScrolling { get; private set; }

    private bool CanStartAction =>
        !IsDefeated && currentState != State.Attacking && currentState != State.Damaged;

    private int FacingSpriteIndex => facingDirection switch
    {
        Direction.Up => 0,
        Direction.Down => 1,
        _ => 2
    };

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
    //Index 0 for Up, Index 1 for down, Index 2 for side
    private AnimatedSprite[] attackUDS = new AnimatedSprite[3];
    private AnimatedSprite[] walkingUDS = new AnimatedSprite[3];
    private StaticSprite[] idleUDS = new StaticSprite[3];
    private AnimatedSprite damaged;
    private State currentState;
    private float attackTimer, damageTimer;
    private const float AttackDuration = 0.48f;
    private const float MovementSpeed = 1.5f;
    private const float damageDuration = 0.72f;
    private const float DamageCooldown = 5f;
    private float damageCooldownTimer;
    private const float SwordActiveStart = 0.12f;
    private const float SwordActiveEnd = 0.36f;
    public SwordHitbox Sword { get; }
    public bool IsAttacking => !IsDefeated && currentState == State.Attacking;
    public bool IsSwordActive => IsAttacking &&
        attackTimer >= SwordActiveStart && attackTimer < SwordActiveEnd;

        public Player(Vector2 intiPos, Texture2D spriteSheet, Texture2D attackSheet)
        {
        facingDirection = Direction.Down;
        currentState = State.Idle;
        _initialPosition = intiPos;
        Sword = new SwordHitbox(this);

        //walk
        walkingUDS[0] = new AnimatedSprite(spriteSheet, Frames(0, 4, 5), intiPos);
        walkingUDS[1] = new AnimatedSprite(spriteSheet, Frames(0, 0, 1), intiPos);
        walkingUDS[2] = new AnimatedSprite(spriteSheet, Frames(0, 2, 3), intiPos);
        Texture2D swordSheet = attackSheet;
        Rectangle[] attackUpFrame = { new(1, 109, 16, 16), new(18, 97, 16, 28), new(35, 98, 16, 27), new(52, 106, 16, 19) };
        Rectangle[] attackDownFrame = { new(1, 47, 16, 16), new(18, 47, 16, 27), new(35, 47, 16, 23), new(52, 47, 16, 19) };
        Rectangle[] attackSideFrame = { new(1, 77, 16, 16), new(18, 77, 27, 16), new(46, 77, 23, 16), new(70, 77, 19, 16) };
        //attack
        attackUDS[0] = new AnimatedSprite(swordSheet, attackUpFrame, intiPos);
        attackUDS[1] = new AnimatedSprite(swordSheet, attackDownFrame, intiPos);
        attackUDS[2] = new AnimatedSprite(swordSheet, attackSideFrame, intiPos);
        foreach (var sprite in attackUDS)
            sprite.AnchorBodySize = new Vector2(16, 16);
        attackUDS[0].FrameAnchor = new Vector2(0, 1);
        //idle
        idleUDS[0] = new StaticSprite(spriteSheet, Frame(4, 0), intiPos);
        idleUDS[1] = new StaticSprite(spriteSheet, Frame(0, 0), intiPos);
        idleUDS[2] = new StaticSprite(spriteSheet, Frame(2, 0), intiPos);
        //damage
        damaged = new AnimatedSprite(spriteSheet, Frames(8, 1, 3), intiPos);
        Position = intiPos;
    }

    private Rectangle Frame(int column, int row)
    {
        return new Rectangle(1 + column * 17, 1 + row * 17, 16, 16);
    }

    private Rectangle[] Frames(int row, int startColumn, int endColumn)
    {
        Rectangle[] frames = new Rectangle[endColumn - startColumn + 1];

        for (int x = startColumn; x <= endColumn; x++)
        {
            frames[x - startColumn] = Frame(x, row);
        }

        return frames;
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

        currentState = State.Walking;
        facingDirection = direct;
        UpdateHorizontalSpriteFacing(direct);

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
        {
            Vector2 displacement = movement * MovementSpeed;
            BeforeTopDownMove?.Invoke(displacement);
            EnvironmentCollisionResolver.Move(this, displacement, Obstacles);
        }
    }

    private void UpdateHorizontalSpriteFacing(Direction direction)
    {
        if (direction != Direction.Left && direction != Direction.Right)
            return;

        bool facesLeft = direction == Direction.Left;
        SpriteEffects effects = facesLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        walkingUDS[2].SetSpriteEffects(effects);
        attackUDS[2].SetSpriteEffects(effects);
        attackUDS[2].FrameAnchor = facesLeft ? Vector2.UnitX : Vector2.Zero;
        idleUDS[2].SetSpriteEffects(effects);
    }

    public Direction GetFacingDirection()
    {
        return facingDirection;
    }
    public void Attack()
    {
        if (!CanStartAction) return;

        currentState = State.Attacking;
        attackTimer = 0f;
        Sword.Reset();
        foreach (var sprite in attackUDS)
            sprite.Reset();
        UpdateSpritePositions();
    }
    public void Walk()
    {
        if (IsDefeated) return;
        currentState = State.Walking;
    }
    public void Idle()
    {
        if (IsDefeated) return;
        currentState = State.Idle;
    }
    public void Damage()
    {
        if (IsDefeated || damageCooldownTimer > 0f)
            return;
        Health = Math.Max(Health - 0.5f, 0f);
        CancelAttack();
        damageCooldownTimer = DamageCooldown;
        currentState = State.Damaged;
        damageTimer = 0f;
        damaged.Reset();
        damaged.Position = Position;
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
        if (currentState == State.Walking)
        {
            currentState = State.Idle;
        }
    }
    public void Reset()
    {
        SetSideScrolling(false);
        MaxHealth = StartingHealth;
        Health = MaxHealth;
        facingDirection = Direction.Down;
        currentState = State.Idle;
        damageCooldownTimer = 0f;
        damageTimer = 0f;
        attackTimer = 0f;
        Sword.Reset();
        foreach (var sprite in attackUDS)
        {
            sprite.Reset();
            sprite.SetSpriteEffects(SpriteEffects.None);
        }
        foreach (var sprite in walkingUDS)
        {
            sprite.Reset();
            sprite.SetSpriteEffects(SpriteEffects.None);
        }
        damaged.Reset();
        attackUDS[2].FrameAnchor = Vector2.Zero;
        Position = _initialPosition;
    }

    public void CancelAttack()
    {
        attackTimer = 0f;
        Sword.Reset();
        if (currentState == State.Attacking)
            currentState = State.Idle;
    }

    public void Update(GameTime gameTime)
    {
        if (IsDefeated) return;
        // Gravity keeps running during attacks and damage so the player cannot hover
        if (IsSideScrolling) _sideMovement.Update(this, Obstacles, gameTime);
        damageCooldownTimer = MathF.Max(
            0f,
            damageCooldownTimer - (float)gameTime.ElapsedGameTime.TotalSeconds
        );

        if (currentState == State.Walking)
        {
            walkingUDS[FacingSpriteIndex].Update(gameTime);
        }
        else if (currentState == State.Attacking)
        {
            attackTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            attackUDS[FacingSpriteIndex].Update(gameTime);

            if (attackTimer >= AttackDuration)
            {
                attackTimer = 0f;
                currentState = State.Idle;
            }
        }
        else if (currentState == State.Damaged)
        {
            damageTimer += (float)gameTime.ElapsedGameTime.TotalSeconds;

            damaged.Update(gameTime);

            if (damageTimer >= damageDuration)
            {
                damageTimer = 0f;
                currentState = State.Idle;
            }
        }
    }

    private void UpdateSpritePositions()
    {
        idleUDS[0].Position = Position;
        idleUDS[1].Position = Position;
        idleUDS[2].Position = Position;

        walkingUDS[0].Position = Position;
        walkingUDS[1].Position = Position;
        walkingUDS[2].Position = Position;

        attackUDS[0].Position = Position;
        attackUDS[1].Position = Position;
        attackUDS[2].Position = Position;

        damaged.Position = Position;
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        ISprite? sprite = currentState switch
        {
            State.Idle => idleUDS[FacingSpriteIndex],
            State.Walking => walkingUDS[FacingSpriteIndex],
            State.Attacking => attackUDS[FacingSpriteIndex],
            State.Damaged => damaged,
            _ => null
        };

        sprite?.Draw(spriteBatch);
    }
}
