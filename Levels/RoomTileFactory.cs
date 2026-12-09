using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using escape.Blocks;
using escape.Enemies;
using escape.Interfaces;
using escape.Items;
using escape.Sprites;

namespace escape.Levels;

public class RoomTileFactory
{
    private readonly Texture2D _blockAtlas;
    private readonly Texture2D _itemAtlas;
    private readonly ContentManager _content;

    private readonly Dictionary<string, Func<Vector2, IItem>> _itemFactories;

    public RoomTileFactory(
        Texture2D blockAtlas,
        Texture2D itemAtlas,
        ContentManager content)
    {
        _blockAtlas = blockAtlas;
        _itemAtlas = itemAtlas;
        _content = content;

        // Initialize item factories once.
        _itemFactories = new Dictionary<string, Func<Vector2, IItem>>
        {
            ["Triforce"] = position => new Triforce(
                new AnimatedSprite(
                    _itemAtlas,
                    new[]
                    {
                        new Rectangle(272, 0, 16, 16),
                        new Rectangle(272, 16, 16, 16)
                    },
                    position, 0.25f, 2f),
                position),

            ["Book"] = position => new Book(
                ItemSprites.CreateBook(_itemAtlas, position, 2f), position),

            ["PuzzleClue"] = position => new Book(
                ItemSprites.CreateBook(_itemAtlas, position, 2f), position),

            ["Key"] = position => new Key(
                ItemSprites.CreateKey(_itemAtlas, position, 2f), position),

            ["Watch"] = position => new Watch(
                ItemSprites.CreateWatch(_itemAtlas, position, 2f), position),

            ["Heart"] = position => new Heart(
                ItemSprites.CreateHeart(_itemAtlas, position, 2f), position),

            ["Potion"] = position => new Potion(
                ItemSprites.CreatePotion(_itemAtlas, position, 2f), position),

            ["HeartContainer"] = position => new HeartContainer(
                ItemSprites.CreateHeartContainer(_itemAtlas, position, 2f), position),

            ["Rupee"] = position => new Rupee(
                ItemSprites.CreateRupee(_itemAtlas, position, 2f), position),

            ["Bomb"] = position => new InventoryPickup(
                ItemSprites.CreateBomb(_itemAtlas, position, 2f),
                position, ItemType.Bomb),

            ["Arrow"] = position => new InventoryPickup(
                ItemSprites.CreateArrow(_itemAtlas, position, 2f),
                position, ItemType.Arrow),

            ["Bow"] = position => new InventoryPickup(
                ItemSprites.CreateBow(_itemAtlas, position, 2f),
                position, ItemType.Bow),

            ["Boomerang"] = position => new InventoryPickup(
                ItemSprites.CreateBoomerang(_itemAtlas, position, 2f),
                position, ItemType.Boomerang),

            ["Map"] = position => new InventoryPickup(
                ItemSprites.CreateMap(_itemAtlas, position, 2f),
                position, ItemType.Map),

            ["Compass"] = position => new InventoryPickup(
                ItemSprites.CreateCompass(_itemAtlas, position, 2f),
                position, ItemType.Compass)
        };
    }

    // Creates the room floor.
    public List<Block> CreateFloor()
    {
        const int columns = 12;
        const int rows = 7;
        const float tileSize = 48f;
        const float tileScale = 1.5f;

        const float startX = 96f;
        const float startY = 96f;

        List<Block> floorTiles = new();

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                Vector2 position = new(
                    startX + column * tileSize,
                    startY + row * tileSize);

                floorTiles.Add(new Block(
                    _blockAtlas,
                    "stone",
                    position,
                    tileScale,
                    false));
            }
        }

        return floorTiles;
    }

    // Creates blocks.
    public Block CreateBlock(string type, Vector2 position, float scale)
    {
        bool isSolid = type is "water" or "brick" or "metal" or "wood";
        bool isMovable = type == "wood";

        return new Block(
            _blockAtlas,
            type,
            position,
            scale,
            isSolid,
            isMovable);
    }

    // Creates enemies.
    public IEnemy CreateEnemy(string type, Vector2 position)
    {
        string animation = type == "Boss" ? "SorcererAttack" : type;

        ISprite sprite = SpriteFactory.CreateEnemySprite(
            _content, animation, position);

        return type switch
        {
            "Run" => new EnemyA(sprite, position),
            "DemonFlying" => new EnemyB(sprite, position),
            "ManaSeed" => new EnemyC(sprite, position),
            "Boss" => new Boss(sprite, position),
            _ => throw new ArgumentException(
                $"Unknown enemy type: {type}")
        };
    }

    // Creates items.
    public IItem CreateItem(string type, Vector2 position)
    {
        if (_itemFactories.TryGetValue(type, out var factory))
        {
            return factory(position);
        }

        throw new ArgumentException($"Unknown item type: {type}");
    }
}