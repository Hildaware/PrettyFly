namespace PrettyFly;

public enum AnimationType
{
    Vertical,
    Fountain,
    Float
}

public enum ColorMode
{
    Custom,
    ByAttackType
}

public enum FlyTextCategory
{
    OutgoingDamage,
    OutgoingHeal,
    IncomingDamage,
    IncomingHeal,
    IncomingBuffDebuff
}

public enum FlyTextType
{
    DoT,
    AutoAttack,
    Ability,
    HoT,
    IncomingHeal,
    IncomingDamage,
    Buff,
    Debuff
}

public static class FlyTextColor
{
    public const string White = "FFFFFF";
    public const string Black = "000000";
    public const string Yellow = "FFFF00";
    public const string Green = "00FF00";
    public const string Gray = "808080";
    public const string LightGray = "C8C8C8";
    public const string MagicBlue = "3264FF";
    public const string DarknessPurple = "BB00FF";
    public const string FireOrange = "FF641E";
    public const string IceBlue = "64C8FF";
    public const string WindGreen = "64DC64";
    public const string EarthBrown = "B4783C";
    public const string ThunderPurple = "B464DC";
    public const string WaterBlue = "3282DC";
    public const string HolyGold = "FFDC64";
    public const string HotPink = "FF69B4";
    public const string Gold = "FFBB00";
    public const string SoftRed = "FF5A5A";
    public const string SlateBlue = "6E6EFA";

    public static uint ToImCol32(string hex, byte alpha = 0xFF)
    {
        var rgb = Convert.ToUInt32(hex, 16);
        var r = (rgb >> 16) & 0xFF;
        var g = (rgb >> 8) & 0xFF;
        var b = rgb & 0xFF;
        return ((uint) alpha << 24) | (b << 16) | (g << 8) | r;
    }
}