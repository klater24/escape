using Microsoft.Xna.Framework;

namespace escape.Interfaces;

public class Door
{
    public Rectangle Bounds { get; }
    public string NextRoom { get; }
    public string NextDoor { get; }
    public string Id { get; }
    public string Direction { get; }

    // The state machine owns the door's current state.
    public DoorStateMachine StateMachine { get; }

    // Convenience properties for existing code.
    public bool IsLocked => StateMachine.IsLocked;
    public bool IsPuzzleLocked => StateMachine.IsPuzzleLocked;
    public bool IsBombable => StateMachine.IsBombable;
    public bool WasBombed => StateMachine.WasBombed;

    public Door(Rectangle bounds, string nextDoor, string nextRoom, string id = "", 
                string type = "Open", string direction = "")
    {
        Bounds = bounds;
        NextDoor = nextDoor;
        NextRoom = nextRoom;
        Id = id;
        Direction = direction;

        StateMachine = new DoorStateMachine(type);
    }

    public bool CanTraverse(IInventory inventory)
    {
        return StateMachine.CanTraverse(inventory);
    }

    public bool TryUnlock(IInventory inventory)
    {
        return StateMachine.TryUnlock(inventory);
    }

    public bool TryBomb(Rectangle blastBounds)
    {
        if (!Bounds.Intersects(blastBounds))
            return false;

        return StateMachine.TryBomb();
    }

    public void RestoreOpening()
    {
        StateMachine.RestoreOpening();
    }

    public void RestoreBombed()
    {
        StateMachine.RestoreBombed();
    }
}
