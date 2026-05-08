namespace PrettyFly;

public class FlyTextEntry
{
    public required string Text { get; init; }
    public required FlyTextCategory Category { get; init; }
    public required FlyTextType? FlyTextType { get; init; }
    public required bool IsCrit { get; init; }
    public required bool IsDirectHit { get; init; }
    public required uint Color { get; init; }
    public float MaxLifetime { get; init; } = 2.0f;
    public float Age { get; set; }
    public nint ObjectAddress { get; init; }
    public uint IconId { get; init; }

    public AnimationType AnimationType { get; init; } = AnimationType.Vertical;
    public float SpawnOffsetX { get; init; }
    public float VelocityX { get; init; }

    public bool IsExpired => Age >= MaxLifetime;
    public float Alpha => MathF.Max(0f, 1f - Age / MaxLifetime);

    // Cached by the renderer on first draw (Vector2.Zero = not yet computed).
    public Vector2 TextSize { get; set; }
}
