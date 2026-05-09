using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Vector3 = FFXIVClientStructs.FFXIV.Common.Math.Vector3;

namespace PrettyFly.GameInterop;

// Direct game-memory reads via FFXIVClientStructs pointers.
// Field offsets and vtable slots can shift on patches — isolate changes here.
public static unsafe class MemoryHelpers
{
    public static Vector3? GetNamePlateWorldPosition(nint objectAddress)
    {
        if (objectAddress == nint.Zero) return null;

        var go = (GameObject*) objectAddress;
        Vector3 pos;
        go->GetNamePlateWorldPosition(&pos);
        return new Vector3(pos.X, pos.Y, pos.Z);
    }

    // TODO: Remove
    public static Vector3? GetPosition(nint objectAddress)
    {
        if (objectAddress == nint.Zero) return null;

        var go = (GameObject*) objectAddress;
        return new Vector3(go->Position.X, go->Position.Y, go->Position.Z);
    }
}