using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework;
using escape.Interfaces;
using escape.Projectiles;
using escape.Levels;
using escape.Items;

namespace escape.Inputs;

public class KeyboardController : IController
{
    private Game1 _game;
    private Player _player;
    private KeyboardState previousState;
    private KeyboardState currentState;
    private Dictionary<Keys, ICommand> pressedCommands;
    private Dictionary<Keys, ICommand> heldCommands;
    private ProjectileManager _projectiles;
    private readonly LevelManager _levelManager;


    public KeyboardController(Game1 game, Player player, ProjectileManager projectiles, LevelManager levelManager)
    {
        _game = game;
        _player = player;
        _projectiles = projectiles;
        _levelManager = levelManager;

        previousState = new KeyboardState();
        currentState = Keyboard.GetState();
        pressedCommands = new Dictionary<Keys, ICommand>();
        heldCommands = new Dictionary<Keys, ICommand>();
    }
    public void Initialize()
    {
        var moveUp = new MoveCommand(_player, Direction.Up);
        var moveDown = new MoveCommand(_player, Direction.Down);
        var moveLeft = new MoveCommand(_player, Direction.Left);
        var moveRight = new MoveCommand(_player, Direction.Right);

        heldCommands[Keys.W] = moveUp;
        heldCommands[Keys.Up] = moveUp;
        heldCommands[Keys.S] = moveDown;
        heldCommands[Keys.Down] = moveDown;
        heldCommands[Keys.A] = moveLeft;
        heldCommands[Keys.Left] = moveLeft;
        heldCommands[Keys.D] = moveRight;
        heldCommands[Keys.Right] = moveRight;

        pressedCommands[Keys.Z] = new AttackCommand(_player);
        pressedCommands[Keys.N] = new AttackCommand(_player);

        pressedCommands[Keys.E] = new DamageSelfCommand(_player);
        var itemUse = new EquippedItemUse(
            _player, _game.Inventory, _projectiles, () => _game.States.CanUpdateGameplay, _game.TrySpendRupees);
        pressedCommands[Keys.X] = new UseEquippedItemCommand(itemUse);
        
        pressedCommands[Keys.D1] = new UseItemCommand(ItemType.Bow, itemUse);
        pressedCommands[Keys.D2] = new UseItemCommand(ItemType.Bomb, itemUse);
        pressedCommands[Keys.D3] = new UseItemCommand(ItemType.Boomerang, itemUse);

        pressedCommands[Keys.F1] = new ChangeRoomCommand(_levelManager, "Room1", new Vector2(100, 100));
        pressedCommands[Keys.F2] = new ChangeRoomCommand(_levelManager, "Room2", new Vector2(100, 100));
        pressedCommands[Keys.F3] = new ChangeRoomCommand(_levelManager, "Room3", new Vector2(100, 100));
        
    }
    public void Update() => Update(Keyboard.GetState());

    public void Update(KeyboardState keyboardState)
    {
        previousState = currentState;
        currentState = keyboardState;
        if (Pressed(Keys.Q)) { _game.Exit(); return; }
        if (Pressed(Keys.M)) { _game.ToggleMusicMute(); return; }
        if (Pressed(Keys.R)) { _game.Reset(); return; }
        if (Pressed(Keys.P)) { _game.States.TogglePause(); return; }
        if (Pressed(Keys.Enter)) { _game.ToggleInventory(); return; }
        if (!_game.States.CanUpdateGameplay || _player.IsDefeated) return;
        if (Pressed(Keys.Space)) _player.Jump();
        bool moving = false;

        foreach (var key in heldCommands.Keys)
        {
            if (currentState.IsKeyDown(key))
            {
                moving = true;
                heldCommands[key].Execute();
            }
        }
        if (!moving)
        {
            _player.StopMoving();
        }
        foreach (var key in pressedCommands.Keys)
        {
            if (_player.IsDefeated || !_game.States.CanUpdateGameplay) break;
            if (currentState.IsKeyDown(key) &&
                previousState.IsKeyUp(key))
            {
                pressedCommands[key].Execute();
            }
        }
    }

    private bool Pressed(Keys key) => currentState.IsKeyDown(key) && previousState.IsKeyUp(key);
}
