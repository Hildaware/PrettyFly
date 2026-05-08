namespace PrettyFly;

public enum AnimationType { Vertical, Fountain, Float }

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
    IncomingHeal,
    IncomingDamage,
    Buff,
    Debuff
}
