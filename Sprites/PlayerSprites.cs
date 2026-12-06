using escape.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace escape.Sprites;

internal sealed class PlayerSprites
{
    private const float PlayerScale = 3f;
    private const int FrameSize = 16;
    private const int DownAttackRow = 2;
    private const int SideAttackRow = 4;
    private const int UpAttackRow = 6;

    private readonly Texture2D _spriteSheet;
    private readonly AnimatedSprite[] _attacking = new AnimatedSprite[3];
    private readonly AnimatedSprite[] _walking = new AnimatedSprite[3];
    private readonly StaticSprite[] _idle = new StaticSprite[3];
    private readonly AnimatedSprite _damaged;

    public PlayerSprites(Texture2D spriteSheet, Vector2 position)
    {
        _spriteSheet = spriteSheet;
        _walking[0] = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(0, 4, 5), position, scale: PlayerScale);
        _walking[1] = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(0, 0, 1), position, scale: PlayerScale);
        _walking[2] = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(0, 2, 3), position, scale: PlayerScale);
        _attacking[0] = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(UpAttackRow, 0, 3), position, scale: PlayerScale);
        _attacking[1] = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(DownAttackRow, 0, 3), position, scale: PlayerScale);
        _attacking[2] = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(SideAttackRow, 0, 3), position, scale: PlayerScale);
        _idle[0] = SpriteFactory.CreateStaticSprite(spriteSheet, Frame(4, 0), position, scale: PlayerScale);
        _idle[1] = SpriteFactory.CreateStaticSprite(spriteSheet, Frame(0, 0), position, scale: PlayerScale);
        _idle[2] = SpriteFactory.CreateStaticSprite(spriteSheet, Frame(2, 0), position, scale: PlayerScale);
        _damaged = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(8, 1, 3), position, scale: PlayerScale);
    }

    private static Rectangle Frame(int column, int row)
    {
        return new Rectangle(1 + column * 17, 1 + row * 17, FrameSize, FrameSize);
    }

    private static Rectangle[] Frames(int row, int startColumn, int endColumn)
    {
        Rectangle[] frames = new Rectangle[endColumn - startColumn + 1];

        for (int x = startColumn; x <= endColumn; x++)
        {
            frames[x - startColumn] = Frame(x, row);
        }

        return frames;
    }

    public void Face(Direction direction)
    {
        if (direction != Direction.Left && direction != Direction.Right)
            return;

        bool facesLeft = direction == Direction.Left;
        SpriteEffects effects = facesLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        _walking[2].SetSpriteEffects(effects);
        _idle[2].SetSpriteEffects(effects);
    }

    public void SetPosition(Vector2 position)
    {
        foreach (var sprite in _idle)
            sprite.Position = position;
        foreach (var sprite in _walking)
            sprite.Position = position;
        foreach (var sprite in _attacking)
            sprite.Position = position;

        _damaged.Position = position;
    }

    public void StartAttack(Vector2 position)
    {
        foreach (var sprite in _attacking)
        {
            sprite.Reset();
            sprite.Position = position;
        }
    }

    public void StartDamage(Vector2 position)
    {
        _damaged.Reset();
        _damaged.Position = position;
    }

    public void Reset()
    {
        foreach (var sprite in _attacking)
            sprite.Reset();
        foreach (var sprite in _walking)
        {
            sprite.Reset();
            sprite.SetSpriteEffects(SpriteEffects.None);
        }
        _damaged.Reset();
    }

    public void Update(PlayerState state, Direction direction, GameTime gameTime)
    {
        if (state != PlayerState.Idle)
            Select(state, direction)?.Update(gameTime);
    }

    public void Draw(PlayerState state, Direction direction, SpriteBatch spriteBatch)
    {
        if (state == PlayerState.Attacking)
        {
            var body = _attacking[DirectionIndex(direction)];
            var effects = direction == Direction.Left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            body.SetSpriteEffects(effects);
            body.Draw(spriteBatch);

            if (body.CurrentFrame != 0)
                DrawSword(body, direction, effects, spriteBatch);
            return;
        }

        Select(state, direction)?.Draw(spriteBatch);
    }

    private void DrawSword(AnimatedSprite body, Direction direction, SpriteEffects effects, SpriteBatch spriteBatch)
    {
        // The sword cells sit one row below their corresponding body cells.
        var (bodyRow, offset) = direction switch
        {
            Direction.Up => (UpAttackRow, -Vector2.UnitY),
            Direction.Down => (DownAttackRow, Vector2.UnitY),
            Direction.Left => (SideAttackRow, -Vector2.UnitX),
            _ => (SideAttackRow, Vector2.UnitX)
        };
        var source = Frame(body.CurrentFrame, bodyRow + 1);
        var position = body.Position + offset * (FrameSize * PlayerScale);
        spriteBatch.Draw(_spriteSheet, position, source, Color.White, 0f,
            Vector2.Zero, PlayerScale, effects, 0f);
    }

    private static int DirectionIndex(Direction direction) => direction switch
    {
        Direction.Up => 0,
        Direction.Down => 1,
        _ => 2
    };

    private ISprite? Select(PlayerState state, Direction direction)
    {
        int index = DirectionIndex(direction);

        return state switch
        {
            PlayerState.Idle => _idle[index],
            PlayerState.Walking => _walking[index],
            PlayerState.Attacking => _attacking[index],
            PlayerState.Damaged => _damaged,
            _ => null
        };
    }
}
