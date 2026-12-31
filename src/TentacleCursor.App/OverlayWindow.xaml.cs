using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using TentacleCursor.Core;
using WinForms = System.Windows.Forms;

namespace TentacleCursor.App;

public partial class OverlayWindow : Window
{
    private const int HotkeyId = 9001;
    private readonly TentacleController _controller = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly List<(Point2D Pos, long StartMs)> _ripples = [];

    private volatile List<TargetCandidate> _cachedTargets = [];
    private readonly CancellationTokenSource _cts = new();
    private WinForms.NotifyIcon? _trayIcon;
    private WinForms.ToolStripMenuItem? _toggleMenuItem;
    private System.Drawing.Icon? _activeIcon;
    private System.Drawing.Icon? _pausedIcon;
    private IntPtr _hwnd;
    private HwndSource? _hwndSource;
    private double _dpiScaleX = 1.0;
    private double _dpiScaleY = 1.0;

    private static readonly SolidColorBrush BaseBrush = new(System.Windows.Media.Color.FromArgb(145, 56, 189, 248));
    private static readonly SolidColorBrush ActiveBrush = new(System.Windows.Media.Color.FromArgb(250, 34, 211, 238));

    public OverlayWindow()
    {
        InitializeComponent();
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;

        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        Win32Native.MakeWindowClickThrough(_hwnd);

        var source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget is not null)
        {
            _dpiScaleX = source.CompositionTarget.TransformToDevice.M11;
            _dpiScaleY = source.CompositionTarget.TransformToDevice.M22;
        }

        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProc);
        Win32Native.RegisterHotKey(_hwnd, HotkeyId, Win32Native.MOD_CONTROL | Win32Native.MOD_ALT, Win32Native.VK_T);

        SetupTrayIcon();
        _ = Task.Run(() => ScanLoopAsync(_cts.Token));
        CompositionTarget.Rendering += OnRenderFrame;
    }

    private void SetupTrayIcon()
    {
        int iconPx = Math.Max(32, (int)Math.Round(16 * Math.Max(_dpiScaleX, _dpiScaleY)));
        _activeIcon = TrayIconFactory.CreateTentacleIcon(active: true, size: iconPx);
        _pausedIcon = TrayIconFactory.CreateTentacleIcon(active: false, size: iconPx);

        var menu = new WinForms.ContextMenuStrip();
        _toggleMenuItem = new WinForms.ToolStripMenuItem("Active (Ctrl+Alt+T)") { Checked = true };
        _toggleMenuItem.Click += (_, _) => ToggleEnabled();

        var autoClickItem = new WinForms.ToolStripMenuItem("Glide-to-Click") { Checked = true };
        autoClickItem.Click += (_, _) =>
        {
            var next = _controller.Config with { AutoClick = !_controller.Config.AutoClick };
            _controller.UpdateConfig(next);
            autoClickItem.Checked = next.AutoClick;
        };

        var quitItem = new WinForms.ToolStripMenuItem("Quit");
        quitItem.Click += (_, _) => System.Windows.Application.Current.Shutdown();

        menu.Items.Add(_toggleMenuItem);
        menu.Items.Add(autoClickItem);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(quitItem);

        _trayIcon = new WinForms.NotifyIcon
        {
            Text = "Tentacle Cursor — Active (Ctrl+Alt+T)",
            Icon = _activeIcon,
            ContextMenuStrip = menu,
            Visible = true
        };
        _trayIcon.MouseClick += (_, args) =>
        {
            if (args.Button == WinForms.MouseButtons.Left)
                ToggleEnabled();
        };
    }

    private void ToggleEnabled()
    {
        var next = _controller.Config with { Enabled = !_controller.Config.Enabled };
        _controller.UpdateConfig(next);
        if (_toggleMenuItem is not null)
            _toggleMenuItem.Checked = next.Enabled;
        if (_trayIcon is not null)
        {
            _trayIcon.Icon = next.Enabled ? _activeIcon : _pausedIcon;
            _trayIcon.Text = next.Enabled
                ? "Tentacle Cursor — Active (Ctrl+Alt+T)"
                : "Tentacle Cursor — Paused (Ctrl+Alt+T)";
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32Native.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            ToggleEnabled();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private async Task ScanLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            if (_controller.Config.Enabled)
            {
                var fg = Win32Native.GetForegroundWindow();
                var scanned = UiAutomationScanner.ScanWindow(fg, _hwnd);
                _cachedTargets = scanned;
            }
            try
            {
                await Task.Delay(160, ct);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
    }

    private System.Windows.Point ToOverlayDip(Point2D screenPx) => new(
        (screenPx.X / _dpiScaleX) - Left,
        (screenPx.Y / _dpiScaleY) - Top
    );

    private void OnRenderFrame(object? sender, EventArgs e)
    {
        OverlayCanvas.Children.Clear();
        long nowMs = _clock.ElapsedMilliseconds;

        if (Win32Native.IsAnyMouseButtonDown())
        {
            _controller.SetPaused(true);
            return;
        }

        _controller.SetPaused(false);
        if (!Win32Native.GetCursorPos(out var pt))
            return;

        var cursor = new Point2D(pt.X, pt.Y);
        var result = _controller.Update(cursor, _cachedTargets, nowMs);

        if (result.TriggeredTarget is not null)
        {
            var target = result.TriggeredTarget;
            _ripples.Add((target.AttachPoint, nowMs));
            _ = Task.Run(() => UiAutomationScanner.TryActivate(target));
        }

        if (_controller.Config.Enabled && result.Tentacles.Count > 0)
        {
            var originDip = ToOverlayDip(cursor);
            var anchor = result.Anchor ?? cursor;

            for (int i = 0; i < result.Tentacles.Count; i++)
            {
                var t = result.Tentacles[i];
                bool isActive = t.Id == result.ActiveId;
                var endDip = ToOverlayDip(t.AttachPoint);

                double dx = endDip.X - originDip.X;
                double dy = endDip.Y - originDip.Y;
                double dist = double.Hypot(dx, dy);
                if (dist < 1) continue;

                double nx = -dy / dist;
                double ny = dx / dist;
                double swayAmp = Math.Min(18.0, dist * 0.12) * (1.0 - t.Charge * 0.85);
                double wave = Math.Sin(nowMs * 0.004 + i * 1.7) * swayAmp;
                var ctrlDip = new System.Windows.Point(
                    (originDip.X + endDip.X) / 2.0 + nx * wave,
                    (originDip.Y + endDip.Y) / 2.0 + ny * wave);

                var figure = new PathFigure { StartPoint = originDip };
                figure.Segments.Add(new QuadraticBezierSegment(ctrlDip, endDip, true));
                var geometry = new PathGeometry([figure]);

                OverlayCanvas.Children.Add(new System.Windows.Shapes.Path
                {
                    Data = geometry,
                    Stroke = isActive ? ActiveBrush : BaseBrush,
                    StrokeThickness = isActive ? 2.5 + t.Charge * 2.5 : 1.5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                });

                double adx = t.AttachPoint.X - anchor.X;
                double ady = t.AttachPoint.Y - anchor.Y;
                double aLen = double.Hypot(adx, ady);
                if (aLen > 1)
                {
                    double gateDist = Math.Min(t.RequiredAlong, aLen * 0.85);
                    var gateDip = ToOverlayDip(new Point2D(
                        anchor.X + (adx / aLen) * gateDist,
                        anchor.Y + (ady / aLen) * gateDist));
                    double r = isActive ? 4.5 + t.Charge * 2.0 : 3.0;
                    var dot = new Ellipse { Width = r * 2, Height = r * 2, Fill = isActive ? ActiveBrush : BaseBrush };
                    Canvas.SetLeft(dot, gateDip.X - r);
                    Canvas.SetTop(dot, gateDip.Y - r);
                    OverlayCanvas.Children.Add(dot);
                }

                double tr = isActive ? 6.0 : 4.0;
                var ring = new Ellipse
                {
                    Width = tr * 2,
                    Height = tr * 2,
                    Stroke = isActive ? ActiveBrush : BaseBrush,
                    StrokeThickness = isActive ? 2.0 : 1.25
                };
                Canvas.SetLeft(ring, endDip.X - tr);
                Canvas.SetTop(ring, endDip.Y - tr);
                OverlayCanvas.Children.Add(ring);
            }
        }

        _ripples.RemoveAll(r => nowMs - r.StartMs >= 360);
        foreach (var (pos, startMs) in _ripples)
        {
            double p = (nowMs - startMs) / 360.0;
            double r = 6.0 + p * 26.0;
            var dip = ToOverlayDip(pos);
            var ripple = new Ellipse
            {
                Width = r * 2,
                Height = r * 2,
                Stroke = ActiveBrush,
                StrokeThickness = Math.Max(0.5, 2.5 * (1.0 - p)),
                Opacity = 1.0 - p
            };
            Canvas.SetLeft(ripple, dip.X - r);
            Canvas.SetTop(ripple, dip.Y - r);
            OverlayCanvas.Children.Add(ripple);
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        CompositionTarget.Rendering -= OnRenderFrame;
        _cts.Cancel();
        if (_hwnd != IntPtr.Zero)
            Win32Native.UnregisterHotKey(_hwnd, HotkeyId);
        _hwndSource?.RemoveHook(WndProc);
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        _activeIcon?.Dispose();
        _pausedIcon?.Dispose();
    }
}
