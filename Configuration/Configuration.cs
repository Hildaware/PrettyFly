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
        set { X = value.X; Y = value.Y; }
    }
}

[Serializable]
public class FlyTextTypeConfig
{
    public bool Hidden { get; set; }
    public bool HideFading { get; set; }
    public float FontSize { get; set; } = 24f;
    public uint Color { get; set; } = 0xFFFFFFFF;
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
    public int Version { get; set; } = 1;

    public bool Enabled { get; set; } = true;
    public bool SuppressNative { get; set; } = true;
    public bool QuietMode { get; set; }
    public bool TruncateLargeNumbers { get; set; } = true;

    public float NameplateYOffset { get; set; }

    public bool AttachIncomingHealToNameplate { get; set; } = true;

    public float EntryLifetime { get; set; } = 2.0f;
    public float FloatSpeed { get; set; } = 50f;

    public FlyTextZone IncomingDamageZone { get; set; } = new() { X = 960, Y = 550 };
    public FlyTextZone IncomingHealZone { get; set; } = new() { X = 960, Y = 500 };
    public FlyTextZone IncomingBuffDebuffZone { get; set; } = new() { X = 960, Y = 450 };

    // IM_COL32(R, G, B, A) packing: A<<24 | B<<16 | G<<8 | R
    public uint ColorNormal { get; set; } = 0xFFFFFFFF;   // white
    public uint ColorCrit { get; set; } = 0xFF00FFFF;     // yellow
    public uint ColorHeal { get; set; } = 0xFF00FF00;     // green
    public uint ColorMiss { get; set; } = 0xFF808080;     // grey

    // Attack type palette (used when ColorMode == ByAttackType; element takes priority)
    public uint AttackTypeColorPhysical { get; set; } = 0xFFC8C8C8; // light gray
    public uint AttackTypeColorMagic    { get; set; } = 0xFFFF6432; // blue (unaspected magic)
    public uint AttackTypeColorDarkness { get; set; } = 0xFFFF00BB; // purple
    public uint AttackTypeColorUnknown  { get; set; } = 0xFFFFFFFF; // white fallback

    // Element colors (Fire, Ice, etc. — override attack type when Aspect != 0)
    public uint ElementColorFire    { get; set; } = 0xFF1E64FF; // orange-red   R=255 G=100 B=30
    public uint ElementColorIce     { get; set; } = 0xFFFFC864; // ice blue     R=100 G=200 B=255
    public uint ElementColorWind    { get; set; } = 0xFF64DC64; // green        R=100 G=220 B=100
    public uint ElementColorEarth   { get; set; } = 0xFF3C78B4; // brown        R=180 G=120 B=60
    public uint ElementColorThunder { get; set; } = 0xFFDC64B4; // purple       R=180 G=100 B=220
    public uint ElementColorWater   { get; set; } = 0xFFDC8232; // blue         R=50  G=130 B=220
    public uint ElementColorHoly    { get; set; } = 0xFF64DCFF; // gold-white   R=255 G=220 B=100

    public FlyTextTypeConfig DoTConfig { get; set; } = new()
    {
        Color = 0xFFB469FF, FontSize = 16f,
        ColorMode = ColorMode.ByAttackType,
        OverrideFloatSpeed = true, FloatSpeed = 80f,
        ShowIcon = true, MakeCritsBigger = true, CritScale = 1.5f,
        AnimationType = AnimationType.Fountain, FountainSpread = 120f
    };
    public FlyTextTypeConfig AutoAttackConfig { get; set; } = new() { Color = 0xFFFFFFFF, Hidden = true };
    public FlyTextTypeConfig AbilityConfig { get; set; } = new()
    {
        Color = 0xFF00BBFF, FontSize = 32f,
        ColorMode = ColorMode.ByAttackType,
        MakeCritsBigger = true, CritScale = 1.5f,
        ShowIcon = true,
        AnimationType = AnimationType.Fountain, FountainSpread = 80f
    };
    public FlyTextTypeConfig IncomingHealConfig { get; set; } = new()
    {
        Color = 0xFF00FF00,
        ShowIcon = true, MakeCritsBigger = true, CritScale = 1.5f
    };

    public FlyTextTypeConfig IncomingDamageConfig { get; set; } = new()
    {
        Color = 0xFF5A5AFF,  // 255, 90, 90
        ColorMode = ColorMode.ByAttackType,
        ShowIcon = true, MakeCritsBigger = true, CritScale = 1.5f
    };

    public FlyTextTypeConfig HoTConfig { get; set; } = new()
    {
        Color = 0xFF00FF00, FontSize = 20f,
        OverrideFloatSpeed = true, FloatSpeed = 80f,
        ShowIcon = true, MakeCritsBigger = true, CritScale = 1.5f,
        AnimationType = AnimationType.Fountain, FountainSpread = 120f
    };

    public FlyTextTypeConfig BuffConfig { get; set; } = new()
    {
        Color = 0xFFFA6E6E,  // 110, 110, 250
        ShowIcon = true, HideFading = true
    };

    public FlyTextTypeConfig DebuffConfig { get; set; } = new()
    {
        Color = 0xFF5A5AFF,  // 255, 90, 90
        ShowIcon = true, HideFading = true
    };

    public void Save(IDalamudPluginInterface pi) => pi.SavePluginConfig(this);
}
