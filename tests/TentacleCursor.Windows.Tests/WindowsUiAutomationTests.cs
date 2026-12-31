using System.Windows.Forms;
using TentacleCursor.App;
using TentacleCursor.Core;
using Xunit;

namespace TentacleCursor.Windows.Tests;

public class WindowsUiAutomationTests
{
    [Fact]
    public void Win32_GetCursorPos_Succeeds()
    {
        bool ok = Win32Native.GetCursorPos(out var pt);
        Assert.True(ok);
        Assert.InRange(pt.X, -20000, 20000);
        Assert.InRange(pt.Y, -20000, 20000);
    }

    [Fact]
    public void UiAutomationScanner_DiscoversButtonAndGlideActivatesIt()
    {
        Exception? threadEx = null;
        int clickCount = 0;

        var staThread = new Thread(() =>
        {
            try
            {
                using var form = new Form
                {
                    Text = "Tentacle Test Window",
                    StartPosition = FormStartPosition.Manual,
                    Left = 100,
                    Top = 100,
                    Width = 500,
                    Height = 360,
                    ShowInTaskbar = false
                };

                var btn = new Button
                {
                    Name = "MagicButton",
                    Text = "Click Me",
                    Left = 220,
                    Top = 120,
                    Width = 120,
                    Height = 44
                };
                btn.Click += (_, _) => clickCount++;
                form.Controls.Add(btn);
                form.Show();
                Application.DoEvents();

                var targets = UiAutomationScanner.ScanWindow(form.Handle);
                var discovered = targets.FirstOrDefault(t => t.Label == "Click Me");
                Assert.NotNull(discovered);

                var anchor = new Point2D(discovered!.Rect.Left - 120, discovered.Rect.CenterY);
                var ctrl = new TentacleController(new TentacleConfig(TriggerDistance: 36, LineTolerance: 24));

                var r1 = ctrl.Update(anchor, targets, 1000);
                Assert.Contains(r1.Tentacles, t => t.Label == "Click Me");

                var r2 = ctrl.Update(new Point2D(anchor.X + 42, anchor.Y), targets, 1040);
                Assert.NotNull(r2.TriggeredTarget);
                Assert.Equal("Click Me", r2.TriggeredTarget!.Label);

                bool invoked = UiAutomationScanner.TryActivate(r2.TriggeredTarget!, allowMouseFallback: false);
                Application.DoEvents();

                Assert.True(invoked);
                Assert.Equal(1, clickCount);
                form.Close();
            }
            catch (Exception ex)
            {
                threadEx = ex;
            }
        });

        staThread.SetApartmentState(ApartmentState.STA);
        staThread.Start();
        Assert.True(staThread.Join(TimeSpan.FromSeconds(15)), "STA UI Automation test timed out");
        if (threadEx is not null)
            throw threadEx;
    }
}
