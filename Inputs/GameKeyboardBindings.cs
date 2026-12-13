using escape.Interfaces;
using escape.Items;
using escape.Levels;
using escape.Projectiles;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using escape.Economy;

namespace escape.Inputs;

internal static class GameKeyboardBindings
{
    public static KeyboardController Create(
        Game1 game, Player player, ProjectileManager projectiles, LevelManager levelManager)
    {
        var priorityCommands = new Dictionary<Keys, ICommand>
        {
            [Keys.Q] = new ActionCommand(game.Exit),
            [Keys.M] = new ActionCommand(game.ToggleMusicMute),
            [Keys.R] = new ActionCommand(game.Reset),
            [Keys.P] = new ActionCommand(() => game.States.TogglePause()),
            [Keys.Enter] = new ActionCommand(game.ToggleInventory)
        };
        var heldCommands = new Dictionary<Keys, ICommand>();
        var pressedCommands = new Dictionary<Keys, ICommand>();

        var moveUp = new MoveCommand(player, Direction.Up);
        var moveDown = new MoveCommand(player, Direction.Down);
        var moveLeft = new MoveCommand(player, Direction.Left);
        var moveRight = new MoveCommand(player, Direction.Right);

        heldCommands[Keys.W] = moveUp;
        heldCommands[Keys.Up] = moveUp;
        heldCommands[Keys.S] = moveDown;
        heldCommands[Keys.Down] = moveDown;
        heldCommands[Keys.A] = moveLeft;
        heldCommands[Keys.Left] = moveLeft;
        heldCommands[Keys.D] = moveRight;
        heldCommands[Keys.Right] = moveRight;

        pressedCommands[Keys.Z] = new AttackCommand(player);
        pressedCommands[Keys.N] = new AttackCommand(player);

        pressedCommands[Keys.E] = new DamageSelfCommand(player);
        var itemUse = new EquippedItemUse(
            player, game.Inventory, projectiles, () => game.States.CanUpdateGameplay, game.Wallet.TrySpend);
        pressedCommands[Keys.X] = new UseEquippedItemCommand(itemUse);

        pressedCommands[Keys.D1] = new UseItemCommand(ItemType.Bow, itemUse);
        pressedCommands[Keys.D2] = new UseItemCommand(ItemType.Bomb, itemUse);
        pressedCommands[Keys.D3] = new UseItemCommand(ItemType.Boomerang, itemUse);

        pressedCommands[Keys.F1] = new ChangeRoomCommand(levelManager, "Room1", new Vector2(100, 100));
        pressedCommands[Keys.F2] = new ChangeRoomCommand(levelManager, "Room2", new Vector2(100, 100));
        pressedCommands[Keys.F3] = new ChangeRoomCommand(levelManager, "Room3", new Vector2(100, 100));

        return new KeyboardController(
            priorityCommands, heldCommands, pressedCommands,
            (Keys.Space, new ActionCommand(player.Jump)),
            () => game.States.CanUpdateGameplay && !player.IsDefeated,
            new ActionCommand(player.StopMoving));
    }
}
