using escape.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace escape.Sprites;

internal sealed class PlayerSprites
{
    private const float PlayerScale = 3f;

    private readonly AnimatedSprite[] _attacking = new AnimatedSprite[3];
    private readonly AnimatedSprite[] _walking = new AnimatedSprite[3];
    private readonly StaticSprite[] _idle = new StaticSprite[3];
    private readonly AnimatedSprite _damaged;

    public PlayerSprites(Texture2D spriteSheet, Texture2D attackSheet, Vector2 position)
    {
        _walking[0] = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(0, 4, 5), position, scale: PlayerScale);
        _walking[1] = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(0, 0, 1), position, scale: PlayerScale);
        _walking[2] = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(0, 2, 3), position, scale: PlayerScale);
        Rectangle[] attackUpFrame = { new(1, 109, 16, 16), new(18, 97, 16, 28), new(35, 98, 16, 27), new(52, 106, 16, 19) };
        Rectangle[] attackDownFrame = { new(1, 47, 16, 16), new(18, 47, 16, 27), new(35, 47, 16, 23), new(52, 47, 16, 19) };
        Rectangle[] attackSideFrame = { new(1, 77, 16, 16), new(18, 77, 27, 16), new(46, 77, 23, 16), new(70, 77, 19, 16) };
        _attacking[0] = SpriteFactory.CreateAnimatedSprite(attackSheet, attackUpFrame, position, scale: PlayerScale);
        _attacking[1] = SpriteFactory.CreateAnimatedSprite(attackSheet, attackDownFrame, position, scale: PlayerScale);
        _attacking[2] = SpriteFactory.CreateAnimatedSprite(attackSheet, attackSideFrame, position, scale: PlayerScale);
        foreach (var sprite in _attacking)
            sprite.AnchorBodySize = new Vector2(16, 16);
        _attacking[0].FrameAnchor = new Vector2(0, 1);
        _idle[0] = SpriteFactory.CreateStaticSprite(spriteSheet, Frame(4, 0), position, scale: PlayerScale);
        _idle[1] = SpriteFactory.CreateStaticSprite(spriteSheet, Frame(0, 0), position, scale: PlayerScale);
        _idle[2] = SpriteFactory.CreateStaticSprite(spriteSheet, Frame(2, 0), position, scale: PlayerScale);
        _damaged = SpriteFactory.CreateAnimatedSprite(spriteSheet, Frames(8, 1, 3), position, scale: PlayerScale);
    }

    private static Rectangle Frame(int column, int row)
    {
        return new Rectangle(1 + column * 17, 1 + row * 17, 16, 16);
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
        _attacking[2].SetSpriteEffects(effects);
        _attacking[2].FrameAnchor = facesLeft ? Vector2.UnitX : Vector2.Zero;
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
        {
            sprite.Reset();
            sprite.SetSpriteEffects(SpriteEffects.None);
        }
        foreach (var sprite in _walking)
        {
            sprite.Reset();
            sprite.SetSpriteEffects(SpriteEffects.None);
        }
        _damaged.Reset();
        _attacking[2].FrameAnchor = Vector2.Zero;
    }

    public void Update(PlayerState state, Direction direction, GameTime gameTime)
    {
        if (state != PlayerState.Idle)
            Select(state, direction)?.Update(gameTime);
    }

    public void Draw(PlayerState state, Direction direction, SpriteBatch spriteBatch) =>
        Select(state, direction)?.Draw(spriteBatch);

    private ISprite? Select(PlayerState state, Direction direction)
    {
        int index = direction switch
        {
            Direction.Up => 0,
            Direction.Down => 1,
            _ => 2
        };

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
