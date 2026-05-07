using Dalamud.Game.Gui.FlyText;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace PrettyFly.GameInterop;

// Hooks AddToScreenLogWithScreenLogKind — the game function that fires for every combat event.
// Signature and field layout break on game patches; isolate all changes here.
public sealed unsafe class CombatEventListener : IDisposable
{
    public record struct FlyTextEvent(
        FlyTextKind Kind,
        nint SourceAddress,
        nint TargetAddress,
        int Val1,
        bool IsDoT,
        byte ActionKind,
        int ActionId);

    private delegate void AddToScreenLogWithScreenLogKindDelegate(
        Character* target,
        Character* source,
        FlyTextKind kind,
        byte option,
        byte actionKind,
        int actionId,
        int val1,
        int val2,
        int val3);

    public event Action<FlyTextEvent>? OnFlyText;

    private readonly Hook<AddToScreenLogWithScreenLogKindDelegate> _hook;
    private readonly IObjectTable _objectTable;
    private readonly Configuration.Configuration _config;

    public CombatEventListener(IGameInteropProvider gameInterop, IObjectTable objectTable, Configuration.Configuration config)
    {
        _objectTable = objectTable;
        _config = config;
        _hook = gameInterop.HookFromSignature<AddToScreenLogWithScreenLogKindDelegate>(
            "E8 ?? ?? ?? ?? BF ?? ?? ?? ?? EB 39",
            Detour);
        _hook.Enable();
    }

    private void Detour(
        Character* target,
        Character* source,
        FlyTextKind kind,
        byte option,
        byte actionKind,
        int actionId,
        int val1,
        int val2,
        int val3)
    {
        var localPlayer = _objectTable.LocalPlayer;
        if (localPlayer == null)
        {
            _hook.Original(target, source, kind, option, actionKind, actionId, val1, val2, val3);
            return;
        }

        var localAddress  = localPlayer.Address;
        var sourceAddress = (nint)source;
        var targetAddress = (nint)target;

        // DoT ticks: game reports source == target (affected entity, not original caster).
        var isDot = kind == FlyTextKind.AutoAttackOrDot && option == 0 && actionKind == 0 && source == target;

        // HoT source remap: periodic heal ticks have actionKind == 0; remap so outgoing HoTs on party members are caught.
        var isHotTick = (kind == FlyTextKind.Healing || kind == FlyTextKind.HealingCrit) && actionKind == 0;

        if (isDot     && targetAddress != localAddress) sourceAddress = localAddress;
        if (isHotTick && targetAddress != localAddress && sourceAddress != localAddress) sourceAddress = localAddress;

        var isOurs = sourceAddress == localAddress || targetAddress == localAddress;

        // Combat kinds we replace with custom entries — suppress native when isOurs.
        var isCombatKind = kind is
            FlyTextKind.Damage or FlyTextKind.DamageCrit or
            FlyTextKind.DamageDh or FlyTextKind.DamageCritDh or
            FlyTextKind.AutoAttackOrDot or FlyTextKind.AutoAttackOrDotCrit or
            FlyTextKind.AutoAttackOrDotDh or FlyTextKind.AutoAttackOrDotCritDh or
            FlyTextKind.CriticalHit4 or FlyTextKind.HpDrain or
            FlyTextKind.Healing or FlyTextKind.HealingCrit;

        // Non-combat kinds: only call Original (so FlyTextCreated fires) when the target is the
        // local player — prevents outgoing debuff applications (e.g. Dia on an enemy) from
        // appearing in the custom buff/debuff zone.
        if (!isOurs || !_config.SuppressNative || (!isCombatKind && targetAddress == localAddress))
            _hook.Original(target, source, kind, option, actionKind, actionId, val1, val2, val3);

        if (!isOurs) return;

        OnFlyText?.Invoke(new FlyTextEvent(kind, sourceAddress, targetAddress, val1, isDot, actionKind, actionId));
    }

    public void Dispose() => _hook.Dispose();
}
