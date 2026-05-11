using Dalamud.Configuration;
using Dalamud.Interface.FontIdentifier;
using Dalamud.Plugin;

namespace PrettyFly.Configuration;

[Serializable]
public class FlyTextZone
{
    public float X { get; set; }
    public float Y { get; set; }

    public Vector2 Position
    {
        get => new(X, Y);
        set
        {
            X = value.X;
            Y = value.Y;
        }
    }
}

[Serializable]
public class FlyTextTypeConfig
{
    public uint Color = FlyTextColor.ToImCol32(FlyTextColor.White);
    public bool Hidden { get; set; }
    public bool HideFading { get; set; }
    public float FontSize { get; set; } = 24f;
    public ColorMode ColorMode { get; set; } = ColorMode.Custom;
    public bool OverrideFloatSpeed { get; set; }
    public float FloatSpeed { get; set; } = 50f;
    public bool MakeCritsBigger { get; set; }
    public float CritScale { get; set; } = 1.4f;
    public bool ShowIcon { get; set; }
    public SingleFontSpec? CustomFont { get; set; }
    public AnimationType AnimationType { get; set; } = AnimationType.Vertical;
    public float FountainSpread { get; set; } = 80f;
}

[Serializable]
public class Configuration : IPluginConfiguration
{
    public uint AttackTypeColorDarkness = FlyTextColor.ToImCol32(FlyTextColor.DarknessPurple);
    public uint AttackTypeColorMagic = FlyTextColor.ToImCol32(FlyTextColor.MagicBlue);

    // Attack type palette (used when ColorMode == ByAttackType; element takes priority)
    public uint AttackTypeColorPhysical = FlyTextColor.ToImCol32(FlyTextColor.LightGray);
    public uint AttackTypeColorUnknown = FlyTextColor.ToImCol32(FlyTextColor.White);
    public uint ElementColorEarth = FlyTextColor.ToImCol32(FlyTextColor.EarthBrown);

    // Element colors (Fire, Ice, etc. — override attack type when Aspect != 0)
    public uint ElementColorFire = FlyTextColor.ToImCol32(FlyTextColor.FireOrange);
    public uint ElementColorHoly = FlyTextColor.ToImCol32(FlyTextColor.HolyGold);
    public uint ElementColorIce = FlyTextColor.ToImCol32(FlyTextColor.IceBlue);
    public uint ElementColorThunder = FlyTextColor.ToImCol32(FlyTextColor.ThunderPurple);
    public uint ElementColorWater = FlyTextColor.ToImCol32(FlyTextColor.WaterBlue);
    public uint ElementColorWind = FlyTextColor.ToImCol32(FlyTextColor.WindGreen);

    public bool Enabled { get; set; } = true;
    public bool SuppressNative { get; set; } = true;
    public bool QuietMode { get; set; }
    public bool TruncateLargeNumbers { get; set; } = true;

    public bool FilterAllBystanders { get; set; }
    public bool FilterNpcToNpc { get; set; }
    public bool FilterPartyToNpc { get; set; }
    public bool FilterOtherPlayersToNpc { get; set; }
    public bool FilterOtherPlayersToOtherPlayers { get; set; }
    public bool ShowCompanionFlyText { get; set; }

    public float NameplateYOffset { get; set; }

    public bool AttachIncomingHealToNameplate { get; set; } = true;

    public float EntryLifetime { get; set; } = 2.0f;
    public float FloatSpeed { get; set; } = 50f;

    public FlyTextZone IncomingDamageZone { get; set; } = new() {X = 960, Y = 550};
    public FlyTextZone IncomingHealZone { get; set; } = new() {X = 960, Y = 500};
    public FlyTextZone IncomingBuffDebuffZone { get; set; } = new() {X = 960, Y = 450};

    public uint ColorNormal { get; set; } = FlyTextColor.ToImCol32(FlyTextColor.White);
    public uint ColorCrit { get; set; } = FlyTextColor.ToImCol32(FlyTextColor.Yellow);
    public uint ColorHeal { get; set; } = FlyTextColor.ToImCol32(FlyTextColor.Green);
    public uint ColorMiss { get; set; } = FlyTextColor.ToImCol32(FlyTextColor.Gray);

    public FlyTextTypeConfig DoTConfig { get; set; } = new()
    {
        Color = FlyTextColor.ToImCol32(FlyTextColor.HotPink), FontSize = 16f,
        ColorMode = ColorMode.ByAttackType,
        OverrideFloatSpeed = true, FloatSpeed = 80f,
        ShowIcon = true, MakeCritsBigger = true, CritScale = 1.5f,
        AnimationType = AnimationType.Fountain, FountainSpread = 120f
    };

    public FlyTextTypeConfig AutoAttackConfig { get; set; } = new()
    {
        Color =
            FlyTextColor.ToImCol32(FlyTextColor.White),
        Hidden = true
    };

    public FlyTextTypeConfig AbilityConfig { get; set; } = new()
    {
        Color = FlyTextColor.ToImCol32(FlyTextColor.Gold), FontSize = 32f,
        ColorMode = ColorMode.ByAttackType,
        MakeCritsBigger = true, CritScale = 1.5f,
        ShowIcon = true,
        AnimationType = AnimationType.Fountain, FountainSpread = 80f
    };

    public FlyTextTypeConfig IncomingHealConfig { get; set; } = new()
    {
        Color = FlyTextColor.ToImCol32(FlyTextColor.Green),
        ShowIcon = true, MakeCritsBigger = true, CritScale = 1.5f
    };

    public FlyTextTypeConfig IncomingDamageConfig { get; set; } = new()
    {
        Color = FlyTextColor.ToImCol32(FlyTextColor.SoftRed),
        ColorMode = ColorMode.ByAttackType,
        ShowIcon = false, MakeCritsBigger = true, CritScale = 1.5f
    };

    public FlyTextTypeConfig HoTConfig { get; set; } = new()
    {
        Color = FlyTextColor.ToImCol32(FlyTextColor.Green), FontSize = 20f,
        OverrideFloatSpeed = true, FloatSpeed = 80f,
        ShowIcon = true, MakeCritsBigger = true, CritScale = 1.5f,
        AnimationType = AnimationType.Fountain, FountainSpread = 120f
    };

    public FlyTextTypeConfig BuffConfig { get; set; } = new()
    {
        Color = FlyTextColor.ToImCol32(FlyTextColor.SlateBlue),
        ShowIcon = true, HideFading = true
    };

    public FlyTextTypeConfig DebuffConfig { get; set; } = new()
    {
        Color = FlyTextColor.ToImCol32(FlyTextColor.SoftRed),
        ShowIcon = true, HideFading = true
    };

    public int Version { get; set; } = 1;

    public void Save(IDalamudPluginInterface pi)
    {
        pi.SavePluginConfig(this);
    }
}