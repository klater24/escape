using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace escape.Levels;

    public enum DoorAppearance
    {
        Wall,
        Door,
        Locked,
        Pattern,
        BlownOpen
    }
    public enum DoorDirection
    {
        Up,
        Left,
        Right,
        Down
    }
public class RoomExterior
{
    private readonly Texture2D _texture;
    private readonly Vector2 _position;
    private readonly float _scale;


    public RoomExterior(Texture2D texture, Vector2 position, float scale = 2f)
    {
        _texture = texture;
        _position = position;
        _scale = scale;
    }

    public void DrawOpening( SpriteBatch spriteBatch, Texture2D doorsAtlas, DoorAppearance appearance, DoorDirection direction)
    {
        const int doorSize = 32;

        Rectangle source = new Rectangle((int)appearance * doorSize, (int)direction * doorSize, doorSize, doorSize);

        Vector2 markerPosition = direction switch
        {
            DoorDirection.Up => new Vector2(112, 0),
            DoorDirection.Left => new Vector2(0, 72),
            DoorDirection.Right => new Vector2(224, 72),
            DoorDirection.Down => new Vector2(112, 144),

            _ => throw new ArgumentOutOfRangeException(
                nameof(direction))
        };

        Vector2 drawPosition = _position + markerPosition * _scale;

        spriteBatch.Draw(doorsAtlas, drawPosition, source, Color.White, 0f, Vector2.Zero, _scale, SpriteEffects.None, 0f);
    }


    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Draw(_texture, _position, null, Color.White, 0f, Vector2.Zero, _scale, SpriteEffects.None, 0f);
    }
}
