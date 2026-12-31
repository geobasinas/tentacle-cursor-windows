namespace TentacleCursor.Core;

public readonly record struct Point2D(double X, double Y)
{
    public double DistanceTo(Point2D other) => double.Hypot(X - other.X, Y - other.Y);
}

public readonly record struct Rect2D(double Left, double Top, double Width, double Height)
{
    public double Right => Left + Width;
    public double Bottom => Top + Height;
    public double CenterX => Left + Width / 2.0;
    public double CenterY => Top + Height / 2.0;

    public Point2D NearestPoint(Point2D p) => new(
        Math.Clamp(p.X, Left, Right),
        Math.Clamp(p.Y, Top, Bottom)
    );
}

public sealed record TargetCandidate(
    string Id,
    Rect2D Rect,
    string Label = "",
    object? NativeHandle = null
);

public sealed class TentacleState
{
    public required string Id { get; init; }
    public required Rect2D Rect { get; set; }
    public string Label { get; init; } = "";
    public object? NativeHandle { get; init; }
    public Point2D AttachPoint { get; set; }
    public double Distance { get; set; }
    public double AngleDeg { get; set; }
    public double Charge { get; set; }
    public double AlongDist { get; set; }
    public double PerpDist { get; set; }
    public double RequiredAlong { get; set; }
}

public sealed record TentacleConfig(
    bool Enabled = true,
    bool AutoClick = true,
    int MaxTentacles = 5,
    double MaxRadius = 280.0,
    double MinDistance = 14.0,
    double TriggerDistance = 36.0,
    double TriggerRatio = 0.42,
    double LineTolerance = 24.0,
    double MinAngleSeparationDeg = 24.0,
    long CooldownMs = 480
);

public sealed record TentacleUpdateResult(
    IReadOnlyList<TentacleState> Tentacles,
    string? ActiveId,
    TentacleState? TriggeredTarget,
    Point2D? Anchor
);
