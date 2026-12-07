using Microsoft.Xna.Framework;

namespace escape.Interfaces;

public interface IBlock : ISprite, ISolidCollider
{
    string BlockType { get; }

    bool IsStationary { get; }

    bool IsMovable { get; }

    bool IsActive { get; set; }
}
