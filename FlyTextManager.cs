using Dalamud.Game.Gui.FlyText;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Plugin.Services;
using Lumina.Excel;
using PrettyFly.Configuration;
using PrettyFly.GameInterop;
using LuminaAction = Lumina.Excel.Sheets.Action;

namespace PrettyFly;

public class FlyTextManager : IDisposable
{
    private readonly List<FlyTextEntry> _entries = [];
    private readonly Configuration.Configuration _config;
    private static readonly Random Rng = new();
    private readonly IFlyTextGui _flyTextGui;
    private readonly IObjectTable _objectTable;
    private readonly IFramework _framework;
    private readonly CombatEventListener _combatListener;
    private readonly ExcelSheet<LuminaAction>? _actionSheet;
    private readonly Dictionary<nint, int> _lastAbilityByTarget = new();
    private readonly Queue<nint> _abilityTargetOrder = new();
    private const int AbilityTargetCacheCapacity = 128;
    private readonly Queue<(FlyTextEntry Entry, float SpawnAt)> _pendingTest = new();
    private float _testElapsed;

    public IReadOnlyList<FlyTextEntry> Entries => _entries;

    public FlyTextManager(
        Configuration.Configuration config,
        IFlyTextGui flyTextGui,
        IObjectTable objectTable,
        IFramework framework,
        CombatEventListener combatListener,
        IDataManager dataManager)
    {
        _config = config;
        _flyTextGui = flyTextGui;
        _objectTable = objectTable;
        _framework = framework;
        _combatListener = combatListener;
        _actionSheet = dataManager.GetExcelSheet<LuminaAction>();

        _flyTextGui.FlyTextCreated += OnFlyTextCreated;
        _combatListener.OnFlyText += OnFlyText;
        _framework.Update += OnFrameworkUpdate;
    }

    private void OnFlyText(CombatEventListener.FlyTextEvent e)
    {
        if (!_config.Enabled) return;

        var localAddress = _objectTable.LocalPlayer?.Address ?? nint.Zero;
        if (localAddress == nint.Zero) return;

        var isOutgoing = e.SourceAddress == localAddress && e.TargetAddress != localAddress;
        var isIncoming = e.TargetAddress == localAddress;

        if (!isOutgoing && !isIncoming) return;

        if (_config.QuietMode && e.Val1 != 0) return;

        var category = Categorize(e.Kind, isOutgoing);
        if (category is null) return;

        var objectAddress = category.Value switch
        {
            FlyTextCategory.OutgoingDamage or FlyTextCategory.OutgoingHeal => e.TargetAddress,
            FlyTextCategory.IncomingHeal => localAddress,
            _ => nint.Zero
        };

        var isHot = e.Kind is FlyTextKind.Healing or FlyTextKind.HealingCrit && e.ActionKind == 0;
        var flyTextType = category.Value == FlyTextCategory.IncomingHeal && !isHot
            ? FlyTextType.IncomingHeal
            : DeriveType(e.Kind, isOutgoing, e.IsDoT, isHot);
        var typeConfig = ResolveTypeConfig(flyTextType);
        if (typeConfig?.Hidden == true) return;

        // Cache outgoing ability action IDs per target so DoT ticks can look them up.
        if (isOutgoing && e.ActionId != 0 && flyTextType == FlyTextType.Ability)
        {
            if (!_lastAbilityByTarget.ContainsKey(e.TargetAddress))
                _abilityTargetOrder.Enqueue(e.TargetAddress);
            _lastAbilityByTarget[e.TargetAddress] = e.ActionId;
            if (_lastAbilityByTarget.Count > AbilityTargetCacheCapacity)
                _lastAbilityByTarget.Remove(_abilityTargetOrder.Dequeue());
        }

        var effectiveActionId = e.ActionId != 0 ? e.ActionId
            : e.IsDoT && _lastAbilityByTarget.TryGetValue(e.TargetAddress, out var cached) ? cached : 0;

        var isCrit = IsCritKind(e.Kind);
        var isDh   = IsDirectHitKind(e.Kind);

        var fountainSpread = typeConfig?.FountainSpread ?? 80f;
        var animType = typeConfig?.AnimationType ?? AnimationType.Vertical;
        if (typeConfig?.MakeCritsBigger == true && (isCrit || isDh))
            animType = AnimationType.Float;

        var spawnOffsetX = (float)(Rng.NextDouble() * 2.0 - 1.0) * 20f;
        var velocityX = animType switch
        {
            AnimationType.Fountain => (float)(Rng.NextDouble() * 2.0 - 1.0) * fountainSpread,
            AnimationType.Float   => (float)(Rng.NextDouble() * 2.0 - 1.0) * 60f,
            _                      => 0f
        };

        _entries.Add(new FlyTextEntry
        {
            Text          = FormatValue(e.Val1, _config.TruncateLargeNumbers),
            Category      = category.Value,
            FlyTextType   = flyTextType,
            IsCrit        = isCrit,
            IsDirectHit   = isDh,
            ObjectAddress = objectAddress,
            IconId        = ResolveIconId(effectiveActionId),
            Color         = ResolveEntryColor(typeConfig, effectiveActionId, e.Kind),
            MaxLifetime   = _config.EntryLifetime,
            AnimationType = animType,
            SpawnOffsetX  = spawnOffsetX,
            VelocityX     = velocityX
        });
    }

    private void OnFlyTextCreated(
        ref FlyTextKind kind,
        ref int val1,
        ref int val2,
        ref SeString text1,
        ref SeString text2,
        ref uint color,
        ref uint icon,
        ref uint damageTypeIcon,
        ref float yOffset,
        ref bool handled)
    {
        if (!_config.Enabled) return;

        if (_config.SuppressNative)
            handled = true;

        // All numeric combat events are handled by CombatEventListener via AddToScreenLogWithScreenLogKind.
        // Only create entries here for non-combat kinds (buffs, debuffs, miss, dodge).
        if (_config.QuietMode && kind is not (FlyTextKind.Invulnerable or FlyTextKind.DebuffInvulnerable)) return;

        var category = CategorizeNonCombat(kind);
        if (category is null) return;

        var flyTextType = kind is FlyTextKind.Buff or FlyTextKind.BuffFading ? FlyTextType.Buff
            : category == FlyTextCategory.IncomingBuffDebuff                 ? FlyTextType.Debuff
            : category == FlyTextCategory.IncomingDamage                     ? FlyTextType.IncomingDamage
            : (FlyTextType?)null;

        var typeConfig = flyTextType.HasValue ? ResolveTypeConfig(flyTextType) : null;
        if (typeConfig?.Hidden == true) return;
        if (typeConfig?.HideFading == true && kind is FlyTextKind.BuffFading or FlyTextKind.DebuffFading) return;

        var animType = typeConfig?.AnimationType ?? AnimationType.Vertical;
        var fountainSpread = typeConfig?.FountainSpread ?? 80f;
        var spawnOffsetX = (float)(Rng.NextDouble() * 2.0 - 1.0) * 20f;
        var velocityX = animType switch
        {
            AnimationType.Fountain => (float)(Rng.NextDouble() * 2.0 - 1.0) * fountainSpread,
            AnimationType.Float    => (float)(Rng.NextDouble() * 2.0 - 1.0) * 60f,
            _                       => 0f
        };

        _entries.Add(new FlyTextEntry
        {
            Text          = BuildText(kind, val1, text1),
            Category      = category.Value,
            FlyTextType   = flyTextType,
            IsCrit        = false,
            IsDirectHit   = false,
            ObjectAddress = nint.Zero,
            IconId        = icon,
            Color         = ResolveEntryColor(typeConfig, 0, kind),
            MaxLifetime   = _config.EntryLifetime,
            AnimationType = animType,
            SpawnOffsetX  = spawnOffsetX,
            VelocityX     = velocityX
        });
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        var delta = (float)framework.UpdateDelta.TotalSeconds;

        if (_pendingTest.Count > 0)
        {
            _testElapsed += delta;
            while (_pendingTest.TryPeek(out var pending) && _testElapsed >= pending.SpawnAt)
            {
                _pendingTest.Dequeue();
                _entries.Add(pending.Entry);
            }
        }

        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            _entries[i].Age += delta;
            if (_entries[i].IsExpired)
                _entries.RemoveAt(i);
        }
    }

    public void SpawnTest()
    {
        _pendingTest.Clear();
        _testElapsed = 0f;

        FlyTextEntry[] entries = [
            MakeTestEntry(FlyTextType.IncomingDamage, "1,234"),
            MakeTestEntry(FlyTextType.IncomingDamage, "5,678", isCrit: true),
            MakeTestEntry(FlyTextType.IncomingDamage, "892"),
            MakeTestEntry(FlyTextType.Buff,           "Protect"),
            MakeTestEntry(FlyTextType.Buff,           "Rampart"),
            MakeTestEntry(FlyTextType.Debuff,         "Poison"),
            MakeTestEntry(FlyTextType.Debuff,         "Slow"),
            MakeTestEntry(FlyTextType.IncomingHeal,   "3,456"),
            MakeTestEntry(FlyTextType.IncomingHeal,   "1,234", isCrit: true),
            MakeTestEntry(FlyTextType.IncomingHeal,   "879")
        ];

        const float interval = 0.15f;
        for (var i = 0; i < entries.Length; i++)
            _pendingTest.Enqueue((entries[i], i * interval));
    }

    private FlyTextEntry MakeTestEntry(FlyTextType type, string text, bool isCrit = false)
    {
        var typeConfig = ResolveTypeConfig(type);
        var animType = typeConfig?.AnimationType ?? AnimationType.Vertical;
        var fountainSpread = typeConfig?.FountainSpread ?? 80f;
        var spawnOffsetX = (float)(Rng.NextDouble() * 2.0 - 1.0) * 20f;
        var velocityX = animType switch
        {
            AnimationType.Fountain => (float)(Rng.NextDouble() * 2.0 - 1.0) * fountainSpread,
            AnimationType.Float    => (float)(Rng.NextDouble() * 2.0 - 1.0) * 60f,
            _                       => 0f
        };
        var category = type switch
        {
            FlyTextType.Buff or FlyTextType.Debuff         => FlyTextCategory.IncomingBuffDebuff,
            FlyTextType.IncomingHeal or FlyTextType.HoT    => FlyTextCategory.IncomingHeal,
            _                                               => FlyTextCategory.IncomingDamage
        };
        return new FlyTextEntry
        {
            Text          = text,
            Category      = category,
            FlyTextType   = type,
            IsCrit        = isCrit,
            IsDirectHit   = false,
            ObjectAddress = nint.Zero,
            Color         = typeConfig?.Color ?? _config.ColorNormal,
            MaxLifetime   = _config.EntryLifetime,
            AnimationType = animType,
            SpawnOffsetX  = spawnOffsetX,
            VelocityX     = velocityX
        };
    }

    private uint ResolveEntryColor(FlyTextTypeConfig? typeConfig, int actionId, FlyTextKind kind)
    {
        if (typeConfig == null) return ResolveColor(kind);
        if (typeConfig.ColorMode == ColorMode.ByAttackType)
        {
            var attackColor = ResolveAttackTypeColor(actionId);
            if (attackColor.HasValue) return attackColor.Value;
        }
        return typeConfig.Color;
    }

    private uint ResolveIconId(int actionId)
    {
        if (actionId <= 0 || _actionSheet == null) return 0;
        return _actionSheet.GetRow((uint)actionId).Icon;
    }

    private uint? ResolveAttackTypeColor(int actionId)
    {
        if (actionId <= 0 || _actionSheet == null) return null;
        var row = _actionSheet.GetRow((uint)actionId);

        // Element/aspect takes priority over attack type
        if (row.Aspect != 0)
        {
            return row.Aspect switch
            {
                1 => _config.ElementColorFire,
                2 => _config.ElementColorIce,
                3 => _config.ElementColorWind,
                4 => _config.ElementColorEarth,
                5 => _config.ElementColorThunder,
                6 => _config.ElementColorWater,
                7 => _config.ElementColorHoly,
                _ => _config.AttackTypeColorMagic
            };
        }

        return row.AttackType.RowId switch
        {
            0 => null,
            1 => _config.AttackTypeColorPhysical,
            5 => _config.AttackTypeColorDarkness,
            _ => _config.AttackTypeColorMagic
        };
    }

    private FlyTextTypeConfig? ResolveTypeConfig(FlyTextType? type) => type switch
    {
        FlyTextType.DoT          => _config.DoTConfig,
        FlyTextType.AutoAttack   => _config.AutoAttackConfig,
        FlyTextType.Ability      => _config.AbilityConfig,
        FlyTextType.HoT           => _config.HoTConfig,
        FlyTextType.IncomingHeal  => _config.IncomingHealConfig,
        FlyTextType.IncomingDamage => _config.IncomingDamageConfig,
        FlyTextType.Buff          => _config.BuffConfig,
        FlyTextType.Debuff       => _config.DebuffConfig,
        _                        => null
    };

    private static FlyTextType? DeriveType(FlyTextKind kind, bool isOutgoing, bool isDot, bool isHot)
    {
        if (isHot) return FlyTextType.HoT;
        if (!isOutgoing) return FlyTextType.IncomingDamage;
        if (isDot) return FlyTextType.DoT;
        return kind switch
        {
            FlyTextKind.AutoAttackOrDot or FlyTextKind.AutoAttackOrDotCrit or
            FlyTextKind.AutoAttackOrDotDh or FlyTextKind.AutoAttackOrDotCritDh
                => FlyTextType.AutoAttack,
            _ => FlyTextType.Ability
        };
    }

    private static bool IsCritKind(FlyTextKind kind) => kind is
        FlyTextKind.DamageCrit or FlyTextKind.DamageCritDh or
        FlyTextKind.AutoAttackOrDotCrit or FlyTextKind.AutoAttackOrDotCritDh or
        FlyTextKind.CriticalHit4 or FlyTextKind.HealingCrit;

    private static bool IsDirectHitKind(FlyTextKind kind) => kind is
        FlyTextKind.DamageDh or FlyTextKind.DamageCritDh or
        FlyTextKind.AutoAttackOrDotDh or FlyTextKind.AutoAttackOrDotCritDh;

    private static FlyTextCategory? Categorize(FlyTextKind kind, bool isOutgoing) => kind switch
    {
        FlyTextKind.Healing or FlyTextKind.HealingCrit
            => isOutgoing ? FlyTextCategory.OutgoingHeal : FlyTextCategory.IncomingHeal,

        FlyTextKind.Damage or FlyTextKind.DamageCrit or
        FlyTextKind.DamageDh or FlyTextKind.DamageCritDh or
        FlyTextKind.AutoAttackOrDot or FlyTextKind.AutoAttackOrDotCrit or
        FlyTextKind.AutoAttackOrDotDh or FlyTextKind.AutoAttackOrDotCritDh or
        FlyTextKind.CriticalHit4 or FlyTextKind.HpDrain
            => isOutgoing ? FlyTextCategory.OutgoingDamage : FlyTextCategory.IncomingDamage,

        _ => null
    };

    private static FlyTextCategory? CategorizeNonCombat(FlyTextKind kind) => kind switch
    {
        FlyTextKind.Buff or FlyTextKind.BuffFading or
        FlyTextKind.Debuff or FlyTextKind.DebuffFading or
        FlyTextKind.DebuffInvulnerable or FlyTextKind.DebuffResisted or
        FlyTextKind.DebuffNoEffect or FlyTextKind.Invulnerable or
        FlyTextKind.FullyResisted or FlyTextKind.Reflect or
        FlyTextKind.Reflected or FlyTextKind.Resist
            => FlyTextCategory.IncomingBuffDebuff,

        FlyTextKind.Miss or FlyTextKind.NamedMiss or
        FlyTextKind.Dodge or FlyTextKind.NamedDodge
            => FlyTextCategory.IncomingDamage,

        _ => null
    };

    private static string FormatValue(int val, bool truncate)
    {
        if (!truncate || val < 10_000)
            return val.ToString("N0");

        if (val >= 1_000_000)
        {
            var m = val / 1_000_000;
            var tenths = val % 1_000_000 / 100_000;
            return tenths > 0 ? $"{m}.{tenths}m" : $"{m}m";
        }
        else
        {
            var k = val / 1_000;
            var tenths = val % 1_000 / 100;
            return tenths > 0 ? $"{k}.{tenths}k" : $"{k}k";
        }
    }

    private static string BuildText(FlyTextKind kind, int val1, SeString text1) => kind switch
    {
        FlyTextKind.Miss or FlyTextKind.NamedMiss => "MISS",
        FlyTextKind.Dodge or FlyTextKind.NamedDodge => "DODGE",
        _ when val1 > 0 => val1.ToString("N0"),
        _ => text1.TextValue
    };

    private uint ResolveColor(FlyTextKind kind) => kind switch
    {
        FlyTextKind.DamageCrit or FlyTextKind.DamageCritDh or
        FlyTextKind.AutoAttackOrDotCrit or FlyTextKind.AutoAttackOrDotCritDh or
        FlyTextKind.CriticalHit4 or FlyTextKind.HealingCrit
            => _config.ColorCrit,

        FlyTextKind.Healing => _config.ColorHeal,

        FlyTextKind.Miss or FlyTextKind.NamedMiss or
        FlyTextKind.Dodge or FlyTextKind.NamedDodge or
        FlyTextKind.FullyResisted or FlyTextKind.Invulnerable or
        FlyTextKind.DebuffInvulnerable
            => _config.ColorMiss,

        _ => _config.ColorNormal
    };

    public void Dispose()
    {
        _flyTextGui.FlyTextCreated -= OnFlyTextCreated;
        _combatListener.OnFlyText -= OnFlyText;
        _framework.Update -= OnFrameworkUpdate;
        GC.SuppressFinalize(this);
    }
}
