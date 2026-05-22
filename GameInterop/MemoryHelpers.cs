using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Vector3 = FFXIVClientStructs.FFXIV.Common.Math.Vector3;

namespace PrettyFly.GameInterop;

// Direct game-memory reads via FFXIVClientStructs pointers.
// Field offsets and vtable slots can shift on patches — isolate changes here.
public static unsafe class MemoryHelpers
{
    // Returns the status ID of the first registry-matching status on `target` sourced from
    // `sourceGameObjectId`, or 0 if none. Used both to attribute tick events to the local player
    // and to look up the status's icon for the rendered fly text.
    public static uint GetOwnedTickStatusId(Character* target, ulong sourceGameObjectId,
        StatusTickRegistry.TickKind kind)
    {
        if (target == null || sourceGameObjectId == 0) return 0;
        var sm = target->GetStatusManager();
        if (sm == null) return 0;

        var statuses = sm->Status;
        for (var i = 0; i < statuses.Length; i++)
        {
            ref var s = ref statuses[i];
            if (s.StatusId == 0) continue;
            if (s.SourceObject.ObjectId != sourceGameObjectId) continue;
            if (StatusTickRegistry.Contains(kind, s.StatusId)) return s.StatusId;
        }

        return 0;
    }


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