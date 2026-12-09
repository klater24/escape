using escape.Items;
using escape.Interfaces;

namespace escape.Interfaces;

public enum DoorState
{
    Open,
    Locked,
    Bombable,
    PuzzleLocked,
    Bombed
}

public class DoorStateMachine
{
    public DoorState CurrentState { get; private set; }

    public bool IsLocked => CurrentState == DoorState.Locked;
    public bool IsBombable => CurrentState == DoorState.Bombable;
    public bool WasBombed => CurrentState == DoorState.Bombed;
    public bool IsPuzzleLocked => CurrentState == DoorState.PuzzleLocked;
    public DoorStateMachine(string? initialState = "Open")
    {
        CurrentState = ParseState(initialState);
    }

    public bool CanTraverse(IInventory inventory)
    {
        if (IsBombable || IsPuzzleLocked)
            return false;

        if (IsLocked)
            return inventory.HasItem(ItemType.Key);

        return true;
    }

    public bool TryUnlock(IInventory inventory)
    {
        if (IsBombable || IsPuzzleLocked)
            return false;

        if (!IsLocked)
            return true;

        if (!inventory.RemoveItem(ItemType.Key))
            return false;

        CurrentState = DoorState.Open;
        return true;
    }

    public bool TryBomb()
    {
        if (!IsBombable)
            return false;

        CurrentState = DoorState.Bombed;
        return true;
    }

    public void RestoreOpening()
    {
        CurrentState = DoorState.Open;
    }

    public void RestoreBombed()
    {
        CurrentState = DoorState.Bombed;
    }

    private static DoorState ParseState(string? state)
    {
        if (string.IsNullOrWhiteSpace(state))
            return DoorState.Open;

        return state.Trim().ToLowerInvariant() switch
        {
            "open" => DoorState.Open,
            "locked" => DoorState.Locked,
            "bombable" => DoorState.Bombable,
            "bombed" => DoorState.Bombed,
            "puzzlelocked" => DoorState.PuzzleLocked,
            _ => DoorState.Open
        };
    }
}
