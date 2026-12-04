using escape.Interfaces;

namespace escape.Inputs;

public sealed class MoveCommand : ICommand
{
    private readonly Player _player;
    private readonly Direction _direction;

    public MoveCommand(Player player, Direction direction)
    {
        _player = player;
        _direction = direction;
    }

    public void Execute() => _player.Move(_direction);
}