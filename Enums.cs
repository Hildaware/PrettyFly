namespace PrettyFly;

public enum AnimationType { Vertical, Fountain, Bam }

public enum ColorMode { Custom, ByAttackType }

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
    IncomingHeal
}
