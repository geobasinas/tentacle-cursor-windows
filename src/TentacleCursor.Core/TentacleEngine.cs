namespace TentacleCursor.Core;

public static class TentacleGeometry
{
    public static double NormalizeAngleDeg(double deg)
    {
        double a = deg % 360.0;
        return a < 0 ? a + 360.0 : a;
    }

    public static double AngleDiffDeg(double a, double b)
    {
        double diff = Math.Abs(NormalizeAngleDeg(a) - NormalizeAngleDeg(b));
        return diff > 180.0 ? 360.0 - diff : diff;
    }

    public static List<TentacleState> SelectCandidates(
        Point2D cursor,
        IReadOnlyList<TargetCandidate> targets,
        TentacleConfig? config = null)
    {
        config ??= new TentacleConfig();
        var scored = new List<TentacleState>();

        foreach (var target in targets)
        {
            if (target.Rect.Width <= 0 || target.Rect.Height <= 0)
                continue;

            var nearest = target.Rect.NearestPoint(cursor);
            double distEdge = cursor.DistanceTo(nearest);
            var center = new Point2D(target.Rect.CenterX, target.Rect.CenterY);
            double distCenter = cursor.DistanceTo(center);

            if (distEdge > config.MaxRadius)
                continue;
            if (distEdge < config.MinDistance && distCenter < config.MinDistance)
                continue;

            var attach = distEdge > 2.0 ? nearest : center;
            double angleDeg = Math.Atan2(attach.Y - cursor.Y, attach.X - cursor.X) * 180.0 / Math.PI;

            scored.Add(new TentacleState
            {
                Id = target.Id,
                Rect = target.Rect,
                Label = target.Label,
                NativeHandle = target.NativeHandle,
                AttachPoint = attach,
                Distance = cursor.DistanceTo(attach),
                AngleDeg = angleDeg,
                RequiredAlong = config.TriggerDistance
            });
        }

        scored.Sort((a, b) => a.Distance.CompareTo(b.Distance));

        var chosen = new List<TentacleState>(Math.Min(config.MaxTentacles, scored.Count));
        foreach (var cand in scored)
        {
            if (chosen.Count >= config.MaxTentacles)
                break;

            bool tooClose = chosen.Any(existing =>
                AngleDiffDeg(existing.AngleDeg, cand.AngleDeg) < config.MinAngleSeparationDeg);

            if (!tooClose)
                chosen.Add(cand);
        }

        return chosen;
    }
}

public sealed class TentacleController
{
    public TentacleConfig Config { get; private set; }
    public bool Paused { get; private set; }

    private Point2D? _anchor;
    private List<TentacleState> _tentacles = [];
    private long _lastClickMs = long.MinValue / 2;
    private string? _lockedId;

    public TentacleController(TentacleConfig? config = null)
    {
        Config = config ?? new TentacleConfig();
    }

    public void UpdateConfig(TentacleConfig config)
    {
        Config = config;
        if (!Config.Enabled)
            Reset();
    }

    public void SetPaused(bool paused)
    {
        Paused = paused;
        if (Paused)
            Reset();
    }

    public void Reset()
    {
        _anchor = null;
        _tentacles.Clear();
        _lockedId = null;
    }

    public TentacleUpdateResult Update(
        Point2D cursor,
        IReadOnlyList<TargetCandidate> targets,
        long nowMs)
    {
        if (!Config.Enabled || Paused)
        {
            Reset();
            return new TentacleUpdateResult(Array.Empty<TentacleState>(), null, null, null);
        }

        bool inCooldown = (nowMs - _lastClickMs) < Config.CooldownMs;

        if (_anchor is null || _tentacles.Count == 0)
        {
            _anchor = cursor;
            _tentacles = TentacleGeometry.SelectCandidates(cursor, targets, Config);
            return new TentacleUpdateResult(_tentacles, null, null, _anchor);
        }

        var anchor = _anchor.Value;
        var byId = new Dictionary<string, TargetCandidate>(targets.Count);
        foreach (var t in targets)
            byId[t.Id] = t;

        double dxMove = cursor.X - anchor.X;
        double dyMove = cursor.Y - anchor.Y;
        double moveLen = double.Hypot(dxMove, dyMove);

        TentacleState? best = null;
        double bestScore = double.NegativeInfinity;

        foreach (var tentacle in _tentacles)
        {
            if (byId.TryGetValue(tentacle.Id, out var fresh))
            {
                tentacle.Rect = fresh.Rect;
                var pt = fresh.Rect.NearestPoint(anchor);
                tentacle.AttachPoint = pt;
                tentacle.Distance = anchor.DistanceTo(pt);
            }

            double vx = tentacle.AttachPoint.X - anchor.X;
            double vy = tentacle.AttachPoint.Y - anchor.Y;
            double vLen = double.Hypot(vx, vy);
            if (vLen < 1.0)
            {
                tentacle.Charge = 0;
                continue;
            }

            double ux = vx / vLen;
            double uy = vy / vLen;
            double along = dxMove * ux + dyMove * uy;
            double perp = Math.Abs(dxMove * -uy + dyMove * ux);

            tentacle.AlongDist = along;
            tentacle.PerpDist = perp;

            double requiredAlong = Math.Min(
                Config.TriggerDistance,
                Math.Max(12.0, vLen * Config.TriggerRatio));
            tentacle.RequiredAlong = requiredAlong;

            if (along > 4.0 && perp <= Config.LineTolerance)
            {
                double alignment = moveLen > 0 ? along / moveLen : 0;
                if (alignment >= 0.72)
                {
                    double charge = Math.Clamp(along / requiredAlong, 0.0, 1.0);
                    tentacle.Charge = charge;
                    double score = charge * 100.0 - perp;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = tentacle;
                    }
                }
                else
                {
                    tentacle.Charge = 0;
                }
            }
            else
            {
                tentacle.Charge = 0;
            }
        }

        if (best is not null && best.Charge >= 1.0 && !inCooldown && Config.AutoClick)
        {
            _lastClickMs = nowMs;
            var triggered = new TentacleState
            {
                Id = best.Id,
                Rect = best.Rect,
                Label = best.Label,
                NativeHandle = best.NativeHandle,
                AttachPoint = best.AttachPoint,
                Distance = best.Distance,
                AngleDeg = best.AngleDeg,
                Charge = 1.0,
                AlongDist = best.AlongDist,
                PerpDist = best.PerpDist,
                RequiredAlong = best.RequiredAlong
            };

            _anchor = cursor;
            _tentacles = TentacleGeometry.SelectCandidates(cursor, targets, Config);
            _lockedId = null;

            return new TentacleUpdateResult(_tentacles, triggered.Id, triggered, _anchor);
        }

        bool shouldReanchor =
            (best is null && moveLen > Config.LineTolerance * 1.35) ||
            moveLen > Config.MaxRadius * 0.65;

        if (shouldReanchor)
        {
            _anchor = cursor;
            _tentacles = TentacleGeometry.SelectCandidates(cursor, targets, Config);
            _lockedId = null;
        }
        else
        {
            _lockedId = best?.Id;
        }

        return new TentacleUpdateResult(_tentacles, _lockedId, null, _anchor);
    }
}
