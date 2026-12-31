using TentacleCursor.Core;
using Xunit;

namespace TentacleCursor.Core.Tests;

public class TentacleEngineTests
{
    private static TargetCandidate MakeTarget(string id, double left, double top, double w = 80, double h = 32) =>
        new(id, new Rect2D(left, top, w, h), id);

    [Fact]
    public void SelectCandidates_PicksClosestAndDeduplicatesByAngle()
    {
        var cursor = new Point2D(200, 200);
        var targets = new List<TargetCandidate>
        {
            MakeTarget("right-near", 260, 184),
            MakeTarget("right-far", 370, 184),
            MakeTarget("top", 160, 80),
            MakeTarget("left", 50, 184),
            MakeTarget("too-far", 900, 900)
        };

        var chosen = TentacleGeometry.SelectCandidates(cursor, targets, new TentacleConfig(MaxRadius: 280, MaxTentacles: 5));
        Assert.Equal(["right-near", "left", "top"], chosen.Select(c => c.Id).ToArray());
    }

    [Fact]
    public void Controller_TriggersClickWhenGlidingAlongTentacleLine()
    {
        var ctrl = new TentacleController(new TentacleConfig(TriggerDistance: 36, LineTolerance: 24, CooldownMs: 400));
        var targets = new List<TargetCandidate>
        {
            MakeTarget("btn-right", 320, 184),
            MakeTarget("btn-bottom", 160, 320)
        };

        var r1 = ctrl.Update(new Point2D(200, 200), targets, 1000);
        Assert.Equal(2, r1.Tentacles.Count);
        Assert.Null(r1.TriggeredTarget);

        var r2 = ctrl.Update(new Point2D(220, 202), targets, 1020);
        Assert.Equal("btn-right", r2.ActiveId);
        Assert.Null(r2.TriggeredTarget);

        var r3 = ctrl.Update(new Point2D(242, 201), targets, 1040);
        Assert.NotNull(r3.TriggeredTarget);
        Assert.Equal("btn-right", r3.TriggeredTarget!.Id);

        var r4 = ctrl.Update(new Point2D(290, 200), targets, 1100);
        Assert.Null(r4.TriggeredTarget);
    }

    [Fact]
    public void Controller_RejectsPerpendicularMovement()
    {
        var ctrl = new TentacleController(new TentacleConfig(TriggerDistance: 30, LineTolerance: 20));
        var targets = new List<TargetCandidate> { MakeTarget("btn-right", 320, 184) };

        ctrl.Update(new Point2D(200, 200), targets, 1000);
        var res = ctrl.Update(new Point2D(200, 250), targets, 1050);
        Assert.Null(res.TriggeredTarget);
    }

    [Fact]
    public void Controller_RespectsPausedAndDisabledStates()
    {
        var ctrl = new TentacleController();
        var targets = new List<TargetCandidate> { MakeTarget("btn-right", 320, 184) };

        ctrl.SetPaused(true);
        Assert.Empty(ctrl.Update(new Point2D(200, 200), targets, 1000).Tentacles);

        ctrl.SetPaused(false);
        ctrl.UpdateConfig(ctrl.Config with { Enabled = false });
        Assert.Empty(ctrl.Update(new Point2D(200, 200), targets, 1050).Tentacles);
    }
}
