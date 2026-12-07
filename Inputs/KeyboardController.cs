using escape.Interfaces;
using Microsoft.Xna.Framework.Input;

namespace escape.Inputs;

public class KeyboardController : IController
{
    private readonly IReadOnlyDictionary<Keys, ICommand> _priorityCommands;
    private readonly IReadOnlyDictionary<Keys, ICommand> _heldCommands;
    private readonly IReadOnlyDictionary<Keys, ICommand> _pressedCommands;
    private readonly (Keys Key, ICommand Command) _beforeHeldCommand;
    private readonly Func<bool> _canRunGameplayCommands;
    private readonly ICommand _noHeldKeysCommand;
    private KeyboardState _previousState;
    private KeyboardState _currentState;

    public KeyboardController(
        IReadOnlyDictionary<Keys, ICommand> priorityCommands,
        IReadOnlyDictionary<Keys, ICommand> heldCommands,
        IReadOnlyDictionary<Keys, ICommand> pressedCommands,
        (Keys Key, ICommand Command) beforeHeldCommand,
        Func<bool> canRunGameplayCommands,
        ICommand noHeldKeysCommand)
    {
        _priorityCommands = priorityCommands;
        _heldCommands = heldCommands;
        _pressedCommands = pressedCommands;
        _beforeHeldCommand = beforeHeldCommand;
        _canRunGameplayCommands = canRunGameplayCommands;
        _noHeldKeysCommand = noHeldKeysCommand;
    }

    public void Initialize() => _currentState = Keyboard.GetState();

    public void Update() => Update(Keyboard.GetState());

    public void Update(KeyboardState keyboardState)
    {
        _previousState = _currentState;
        _currentState = keyboardState;

        foreach (var (key, command) in _priorityCommands)
        {
            if (Pressed(key))
            {
                command.Execute();
                return;
            }
        }

        if (!_canRunGameplayCommands()) return;

        if (Pressed(_beforeHeldCommand.Key))
            _beforeHeldCommand.Command.Execute();

        bool anyHeldKeys = false;
        foreach (var (key, command) in _heldCommands)
        {
            if (_currentState.IsKeyDown(key))
            {
                anyHeldKeys = true;
                command.Execute();
            }
        }

        if (!anyHeldKeys)
            _noHeldKeysCommand.Execute();

        foreach (var (key, command) in _pressedCommands)
        {
            if (!_canRunGameplayCommands()) break;
            if (Pressed(key))
                command.Execute();
        }
    }

    private bool Pressed(Keys key) => _currentState.IsKeyDown(key) && _previousState.IsKeyUp(key);
}
