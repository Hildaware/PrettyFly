using Dalamud.Game.Gui.FlyText;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace PrettyFly.GameInterop;

// Hooks AddToScreenLogWithScreenLogKind — the game function that fires for every combat event.
public sealed unsafe class CombatEventListener : IDisposable
{
    private readonly BystanderFilter _bystanderFilter;
    private readonly Configuration.Configuration _config;

    private readonly Hook<AddToScreenLogWithScreenLogKindDelegate> _hook;
    private readonly IObjectTable _objectTable;

    public CombatEventListener(IGameInteropProvider gameInterop, IObjectTable objectTable,
        BystanderFilter bystanderFilter, Configuration.Configuration config)
    {
        _objectTable = objectTable;
        _bystanderFilter = bystanderFilter;
        _config = config;
        _hook = gameInterop.HookFromSignature<AddToScreenLogWithScreenLogKindDelegate>(
            "E8 ?? ?? ?? ?? BF ?? ?? ?? ?? EB 39",
            Detour);
        _hook.Enable();
    }

    public void Dispose()
    {
        _hook.Dispose();
    }

    public event Action<FlyTextEvent>? OnFlyText;

    private void Detour(Character* target, Character* source, FlyTextKind kind, byte option,
        byte actionKind, int actionId, int val1, int val2, int val3)
    {
        var localPlayer = _objectTable.LocalPlayer;
        if (localPlayer == null)
        {
            _hook.Original(target, source, kind, option, actionKind, actionId, val1, val2, val3);
            return;
        }

        var localAddress = localPlayer.Address;
        var localId = localPlayer.GameObjectId;
        var targetAddress = (nint) target;
        var isDot = IsDotTick(source, target, kind, option, actionKind);
        var (sourceAddress, tickStatusId) = ResolveEffectiveSource(source, target, kind,
            actionKind, isDot, localAddress, localId);

        if (sourceAddress != localAddress && targetAddress != localAddress)
        {
            ForwardBystander(target, source, kind, option, actionKind, actionId, val1, val2, val3);
            return;
        }

        // For non-combat kinds (buffs/debuffs/miss/dodge) targeting us, let the game render
        // its native fly text so IFlyTextGui.FlyTextCreated fires downstream.
        if (!_config.SuppressNative || (targetAddress == localAddress && !IsReplacedCombatKind(kind)))
            _hook.Original(target, source, kind, option, actionKind, actionId, val1, val2, val3);

        OnFlyText?.Invoke(new FlyTextEvent(kind, sourceAddress, targetAddress, localAddress,
            val1, isDot, actionKind, actionId, tickStatusId));
    }

    private void ForwardBystander(Character* target, Character* source, FlyTextKind kind,
        byte option, byte actionKind, int actionId, int val1, int val2, int val3)
    {
        if (_config.SuppressNative) return;
        if (_bystanderFilter.ShouldSuppress(source, target)) return;
        _hook.Original(target, source, kind, option, actionKind, actionId, val1, val2, val3);
    }

    // DoT/HoT ticks are reported with source == target (the affected entity, not the original
    // caster). Attribute the tick to the local player only when our status registry confirms
    // we're the actual caster — without this, other healers'/dotters' ticks on third parties
    // get falsely credited to us and render above their nameplates. Returns the matched status
    // ID so downstream rendering can look up the correct status icon.
    private (nint Source, uint TickStatusId) ResolveEffectiveSource(Character* source,
        Character* target, FlyTextKind kind, byte actionKind, bool isDot, nint localAddress,
        ulong localId)
    {
        var tickStatusId = ResolveOwnedTickStatusId(source, target, kind, actionKind, isDot,
            localAddress, localId);
        if (tickStatusId != 0) return (localAddress, tickStatusId);
        if (IsOwnedCompanion(source, localId)) return (localAddress, 0);
        return ((nint) source, 0);
    }

    private static uint ResolveOwnedTickStatusId(Character* source, Character* target,
        FlyTextKind kind, byte actionKind, bool isDot, nint localAddress, ulong localId)
    {
        if (source != target || actionKind != 0) return 0;
        if ((nint) target == localAddress) return 0;

        if (isDot)
            return MemoryHelpers.GetOwnedTickStatusId(target, localId,
                StatusTickRegistry.TickKind.Dot);
        if (kind is not (FlyTextKind.Healing or FlyTextKind.HealingCrit)) return 0;

        return MemoryHelpers.GetOwnedTickStatusId(target, localId, StatusTickRegistry.TickKind.Hot);
    }

    private static bool IsDotTick(Character* source, Character* target, FlyTextKind kind,
        byte option, byte actionKind)
    {
        return source == target && actionKind == 0 && option == 0
               && kind == FlyTextKind.AutoAttackOrDot;
    }

    private bool IsOwnedCompanion(Character* source, ulong localId)
    {
        if (source == null || !_config.ShowCompanionFlyText) return false;
        var sub = source->GameObject.SubKind;
        if (sub != (byte) BattleNpcSubKind.Pet && sub != (byte) BattleNpcSubKind.Buddy) return false;
        return source->CompanionOwnerId == localId;
    }

    private static bool IsReplacedCombatKind(FlyTextKind kind)
    {
        return kind is
            FlyTextKind.Damage or FlyTextKind.DamageCrit or
            FlyTextKind.DamageDh or FlyTextKind.DamageCritDh or
            FlyTextKind.AutoAttackOrDot or FlyTextKind.AutoAttackOrDotCrit or
            FlyTextKind.AutoAttackOrDotDh or FlyTextKind.AutoAttackOrDotCritDh or
            FlyTextKind.CriticalHit4 or FlyTextKind.HpDrain or
            FlyTextKind.Healing or FlyTextKind.HealingCrit;
    }

    public record struct FlyTextEvent(FlyTextKind Kind, nint SourceAddress, nint TargetAddress,
        nint LocalAddress, int Val1, bool IsDoT, byte ActionKind, int ActionId, uint TickStatusId);

    private delegate void AddToScreenLogWithScreenLogKindDelegate(Character* target, Character* source,
        FlyTextKind kind, byte option, byte actionKind, int actionId, int val1, int val2, int val3);
}