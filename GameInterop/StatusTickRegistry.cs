namespace PrettyFly.GameInterop;

// One declared HoT/DoT entry. ActionId drives both the rendered icon (Action.Icon) and the
// element/attack-type color resolution (Action.Aspect / Action.AttackType). ActionId == 0
// means "no canonical player action" — attribution still works but icon and color fall back
// to defaults.
public sealed record TickStatus(uint StatusId, uint ActionId, string Name);

// Player-castable HoTs and DoTs (current through 7.x), sourced from the FFXIV Status + Action
// excel sheets. Multiple status row IDs (PvP, "of the Seventh Dawn" event variants) map to
// the same action — that's intentional, false positives are bounded to "this is mine and it's
// a tick" which is exactly what we want.
public static class StatusTickRegistry
{
    public enum TickKind
    {
        Hot,
        Dot
    }

    public static readonly IReadOnlyList<TickStatus> Hots =
    [
        // White Mage
        new(StatusId: 158, ActionId: 137, Name: "Regen"),
        new(StatusId: 897, ActionId: 137, Name: "Regen (variant)"),
        new(StatusId: 1330, ActionId: 137, Name: "Regen (variant)"),
        new(StatusId: 150, ActionId: 133, Name: "Medica II"),
        new(StatusId: 739, ActionId: 3569, Name: "Asylum (older)"),
        new(StatusId: 1911, ActionId: 3569, Name: "Asylum"),
        new(StatusId: 3683, ActionId: 34681, Name: "Star Prism"),
        new(StatusId: 3880, ActionId: 37010, Name: "Medica III"),
        new(StatusId: 3986, ActionId: 37010, Name: "Medica III (variant)"),
        new(StatusId: 3987, ActionId: 37010, Name: "Medica III of the Seventh Dawn"),
        new(StatusId: 3904, ActionId: 37011, Name: "Divine Aura (via Divine Caress)"),

        // Astrologian
        new(StatusId: 835, ActionId: 3595, Name: "Aspected Benefic"),
        new(StatusId: 836, ActionId: 3601, Name: "Aspected Helios"),
        new(StatusId: 1891, ActionId: 16557, Name: "Horoscope Helios (primed)"),
        new(StatusId: 3894, ActionId: 37030, Name: "Helios Conjunction"),
        new(StatusId: 2598, ActionId: 0, Name: "Crest of Time Returned"),
        new(StatusId: 2862, ActionId: 0, Name: "Crest of Time Returned (variant)"),

        // Scholar
        new(StatusId: 315, ActionId: 16537, Name: "Whispering Dawn"),
        new(StatusId: 1223, ActionId: 7438, Name: "Fey Union"),
        new(StatusId: 1835, ActionId: 16151, Name: "Aurora"),
        new(StatusId: 2065, ActionId: 16151, Name: "Aurora (variant)"),
        new(StatusId: 1868, ActionId: 16517, Name: "Everlasting Flight"),
        new(StatusId: 2030, ActionId: 16517, Name: "Everlasting Flight (variant)"),
        new(StatusId: 3230, ActionId: 16517, Name: "Everlasting Flight (variant)"),
        new(StatusId: 1874, ActionId: 16550, Name: "Angel's Whisper"),
        new(StatusId: 2495, ActionId: 23272, Name: "Angel's Snack"),
        new(StatusId: 1944, ActionId: 188, Name: "Sacred Soil (HoT portion)"),
        new(StatusId: 2637, ActionId: 188, Name: "Sacred Soil (variant)"),
        new(StatusId: 3884, ActionId: 37014, Name: "Seraphism"),
        new(StatusId: 3885, ActionId: 37014, Name: "Seraphism (variant)"),

        // Sage
        new(StatusId: 2617, ActionId: 24288, Name: "Physis"),
        new(StatusId: 2620, ActionId: 24302, Name: "Physis II"),
        new(StatusId: 2938, ActionId: 24298, Name: "Kerakeia (via Kerachole)"),

        // Summoner
        new(StatusId: 184, ActionId: 171, Name: "Sustain"),

        // Companion
        new(StatusId: 237, ActionId: 828, Name: "Choco Regen")
    ];

    public static readonly IReadOnlyList<TickStatus> Dots =
    [
        // White Mage
        new(StatusId: 143, ActionId: 121, Name: "Aero"),
        new(StatusId: 144, ActionId: 132, Name: "Aero II"),
        new(StatusId: 798, ActionId: 3572, Name: "Aero III (legacy)"),
        new(StatusId: 1871, ActionId: 16532, Name: "Dia"),

        // Astrologian
        new(StatusId: 838, ActionId: 3599, Name: "Combust"),
        new(StatusId: 843, ActionId: 3608, Name: "Combust II"),
        new(StatusId: 1881, ActionId: 16554, Name: "Combust III"),

        // Scholar
        new(StatusId: 179, ActionId: 164, Name: "Bio"),
        new(StatusId: 189, ActionId: 178, Name: "Bio II"),
        new(StatusId: 1895, ActionId: 16540, Name: "Biolysis"),
        new(StatusId: 3089, ActionId: 16540, Name: "Biolysis (variant)"),

        // Sage
        new(StatusId: 2614, ActionId: 24283, Name: "Eukrasian Dosis (via Dosis)"),
        new(StatusId: 2615, ActionId: 24306, Name: "Eukrasian Dosis II"),
        new(StatusId: 2616, ActionId: 24312, Name: "Eukrasian Dosis III"),
        new(StatusId: 3108, ActionId: 24312, Name: "Eukrasian Dosis III (variant)"),
        new(StatusId: 3976, ActionId: 24312, Name: "Eukrasian Dosis III (variant)"),
        new(StatusId: 2650, ActionId: 24312, Name: "Leveilleur Dosis III"),
        new(StatusId: 3897, ActionId: 24297, Name: "Eukrasian Dyskrasia"),

        // Black Mage
        new(StatusId: 161, ActionId: 144, Name: "Thunder"),
        new(StatusId: 162, ActionId: 148, Name: "Thunder II"),
        new(StatusId: 163, ActionId: 153, Name: "Thunder III"),
        new(StatusId: 1210, ActionId: 7420, Name: "Thunder IV"),
        new(StatusId: 1324, ActionId: 144, Name: "Thunder (variant)"),
        new(StatusId: 2075, ActionId: 148, Name: "Thunder II (variant)"),
        new(StatusId: 3871, ActionId: 36986, Name: "High Thunder"),
        new(StatusId: 3872, ActionId: 36986, Name: "High Thunder (variant)"),

        // Summoner
        new(StatusId: 3225, ActionId: 659, Name: "Slipstream (ground DoT)"),

        // Bard
        new(StatusId: 124, ActionId: 100, Name: "Venomous Bite"),
        new(StatusId: 129, ActionId: 113, Name: "Windbite"),
        new(StatusId: 1200, ActionId: 7406, Name: "Caustic Bite"),
        new(StatusId: 1201, ActionId: 7407, Name: "Stormbite"),
        new(StatusId: 1321, ActionId: 7406, Name: "Caustic Bite (variant)"),
        new(StatusId: 1322, ActionId: 7407, Name: "Stormbite (variant)"),

        // Machinist
        new(StatusId: 1866, ActionId: 16499, Name: "Bioblaster"),
        new(StatusId: 2019, ActionId: 16499, Name: "Bioblaster (variant)"),

        // Gunbreaker
        new(StatusId: 1837, ActionId: 16153, Name: "Sonic Break"),
        new(StatusId: 1838, ActionId: 16159, Name: "Bow Shock"),

        // Dragoon
        new(StatusId: 118, ActionId: 88, Name: "Chaos Thrust"),
        new(StatusId: 1312, ActionId: 88, Name: "Chaos Thrust (variant)"),
        new(StatusId: 2719, ActionId: 25772, Name: "Chaotic Spring"),

        // Monk
        new(StatusId: 246, ActionId: 66, Name: "Demolish"),
        new(StatusId: 1309, ActionId: 66, Name: "Demolish (variant)"),

        // Ninja
        new(StatusId: 501, ActionId: 2270, Name: "Doton"),

        // Samurai
        new(StatusId: 1228, ActionId: 7489, Name: "Higanbana"),
        new(StatusId: 1319, ActionId: 7489, Name: "Higanbana (variant)")
    ];

    private static readonly Dictionary<uint, uint> HotIndex = BuildIndex(Hots);
    private static readonly Dictionary<uint, uint> DotIndex = BuildIndex(Dots);

    public static bool Contains(TickKind kind, uint statusId)
    {
        return Index(kind).ContainsKey(statusId);
    }

    public static uint GetActionId(TickKind kind, uint statusId)
    {
        return Index(kind).TryGetValue(statusId, out var actionId) ? actionId : 0;
    }

    private static Dictionary<uint, uint> Index(TickKind kind)
    {
        return kind == TickKind.Hot ? HotIndex : DotIndex;
    }

    private static Dictionary<uint, uint> BuildIndex(IReadOnlyList<TickStatus> entries)
    {
        var dict = new Dictionary<uint, uint>(entries.Count);
        foreach (var e in entries)
            dict[e.StatusId] = e.ActionId;
        return dict;
    }
}
