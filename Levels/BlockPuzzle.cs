using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using escape.Blocks;
using escape.Interfaces;
using escape.Sprites;

namespace escape.Levels;

public class BlockPuzzleData
{
    public string DoorId { get; set; } = "";
    public List<PuzzleTile> Targets { get; set; } = new();
}

public class PuzzleTile
{
    public int Column { get; set; }
    public int Row { get; set; }
}

internal sealed class BlockPuzzle
{
    public const int TileSize = 48;
    public static readonly Rectangle Interior = new(96, 96, 576, 336);

    private readonly HashSet<Point> _targets;
    private readonly Door _door;
    private readonly IReadOnlyList<Block> _blocks;
    private readonly HashSet<string> _solvedDoors;
    private readonly List<ISprite> _picture = new();
    private readonly SpriteFont _font;

    public bool HasClue { get; set; }

    public BlockPuzzle(BlockPuzzleData data, Door door, IReadOnlyList<Block> blocks,
        HashSet<string> solvedDoors, Texture2D atlas, SpriteFont font, IReadOnlyList<string> tileMap)
    {
        _door = door;
        _blocks = blocks;
        _solvedDoors = solvedDoors;
        _font = font;
        _targets = data.Targets.Select(tile => new Point(
            Interior.X + tile.Column * TileSize, Interior.Y + tile.Row * TileSize)).ToHashSet();
        if (_targets.Count == 0 || _targets.Count != blocks.Count)
            throw new ArgumentException($"Puzzle for {door.Id} needs one distinct target per movable block.");

        const int cellSize = 12;
        for (int row = 0; row < Interior.Height / TileSize; row++)
        {
            string[] tiles = tileMap[row].Split(')', StringSplitOptions.RemoveEmptyEntries);
            for (int column = 0; column < Interior.Width / TileSize; column++)
            {
                Point position = new(Interior.X + column * TileSize, Interior.Y + row * TileSize);
                string tile = _targets.Contains(position) ? "wood" : tiles[column] == "(B" ? "brick" : "stone";
                _picture.Add(SpriteFactory.CreateBlockSprite(atlas, tile,
                    new Vector2(608 + column * cellSize, 20 + row * cellSize), cellSize / 32f));
            }
        }

        if (_solvedDoors.Contains(_door.Id))
            _door.RestoreOpening();
    }

    public void CheckArrangement()
    {
        if (!_door.IsPuzzleLocked || !_targets.SetEquals(_blocks.Select(block => block.Bounds.Location)))
            return;

        _door.RestoreOpening();
        _solvedDoors.Add(_door.Id);
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        if (HasClue && _door.IsPuzzleLocked)
        {
            spriteBatch.DrawString(_font, "Puzzle clue", new Vector2(608, 0), Color.White);
            foreach (ISprite sprite in _picture)
                sprite.Draw(spriteBatch);
        }

        if (!_door.IsPuzzleLocked)
            spriteBatch.DrawString(_font, "Puzzle door open", new Vector2(570, 12), Color.LightGreen);
    }
}
