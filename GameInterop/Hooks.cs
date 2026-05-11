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
        var sourceAddress = (nint) source;
        var targetAddress = (nint) target;

        // DoT ticks: game reports source == target (affected entity, not original caster).
        var isDot = source == target && actionKind == 0 && option == 0 && kind == FlyTextKind.AutoAttackOrDot;
        var isHotTick = actionKind == 0 && targetAddress != localAddress && sourceAddress != localAddress
                        && kind is FlyTextKind.Healing or FlyTextKind.HealingCrit;
        var isOwnedCompanion = source != null
                               && _config.ShowCompanionFlyText
                               && (source->GameObject.SubKind == (byte) BattleNpcSubKind.Pet
                                   || source->GameObject.SubKind == (byte) BattleNpcSubKind.Buddy)
                               && source->CompanionOwnerId == localPlayer.GameObjectId;

        if ((isDot && targetAddress != localAddress) || isHotTick || isOwnedCompanion)
            sourceAddress = localAddress;

        if (sourceAddress != localAddress && targetAddress != localAddress)
        {
            if (!_bystanderFilter.ShouldSuppress(source, target))
                _hook.Original(target, source, kind, option, actionKind, actionId, val1, val2, val3);
            return;
        }

        // Non-combat kinds: only call Original (so FlyTextCreated fires) when the target is the
        // local player
        if (!_config.SuppressNative || (targetAddress == localAddress && !IsReplacedCombatKind(kind)))
            _hook.Original(target, source, kind, option, actionKind, actionId, val1, val2, val3);

        OnFlyText?.Invoke(new FlyTextEvent(kind, sourceAddress, targetAddress, localAddress, val1, isDot, actionKind,
            actionId));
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
        nint LocalAddress, int Val1, bool IsDoT, byte ActionKind, int ActionId);

    private delegate void AddToScreenLogWithScreenLogKindDelegate(Character* target, Character* source,
        FlyTextKind kind, byte option, byte actionKind, int actionId, int val1, int val2, int val3);
}