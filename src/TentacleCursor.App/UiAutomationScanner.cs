using System.Windows.Automation;
using TentacleCursor.Core;

namespace TentacleCursor.App;

public static class UiAutomationScanner
{
    private static readonly Condition ClickableCondition = new OrCondition(
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink),
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem),
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TabItem),
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.CheckBox),
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.RadioButton),
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem),
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.SplitButton),
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ComboBox)
    );

    public static List<TargetCandidate> ScanWindow(IntPtr windowHandle, IntPtr excludeWindowHandle = default)
    {
        var results = new List<TargetCandidate>();
        if (windowHandle == IntPtr.Zero || windowHandle == excludeWindowHandle)
            return results;

        try
        {
            var root = AutomationElement.FromHandle(windowHandle);
            if (root is null) return results;

            var condition = new AndCondition(
                new PropertyCondition(AutomationElement.IsEnabledProperty, true),
                new PropertyCondition(AutomationElement.IsOffscreenProperty, false),
                ClickableCondition
            );

            var elements = root.FindAll(TreeScope.Descendants, condition);
            for (int i = 0; i < elements.Count && results.Count < 160; i++)
            {
                var el = elements[i];
                try
                {
                    var bounds = el.Current.BoundingRectangle;
                    if (bounds.IsEmpty || double.IsInfinity(bounds.Width) || double.IsInfinity(bounds.Height))
                        continue;
                    if (bounds.Width < 4 || bounds.Height < 4 || bounds.Width > 1400 || bounds.Height > 400)
                        continue;

                    int[] runtimeId = el.GetRuntimeId();
                    string id = runtimeId is { Length: > 0 }
                        ? string.Join("-", runtimeId)
                        : $"uia-{i}-{(int)bounds.Left}-{(int)bounds.Top}";

                    results.Add(new TargetCandidate(
                        Id: id,
                        Rect: new Rect2D(bounds.Left, bounds.Top, bounds.Width, bounds.Height),
                        Label: el.Current.Name ?? "",
                        NativeHandle: el
                    ));
                }
                catch (ElementNotAvailableException)
                {
                }
            }
        }
        catch
        {
        }

        return results;
    }

    public static bool TryActivate(TentacleState target, bool allowMouseFallback = true)
    {
        if (target.NativeHandle is AutomationElement el)
        {
            try
            {
                if (el.TryGetCurrentPattern(InvokePattern.Pattern, out object? invokeObj) &&
                    invokeObj is InvokePattern invoke)
                {
                    invoke.Invoke();
                    return true;
                }

                if (el.TryGetCurrentPattern(TogglePattern.Pattern, out object? toggleObj) &&
                    toggleObj is TogglePattern toggle)
                {
                    toggle.Toggle();
                    return true;
                }

                if (el.TryGetCurrentPattern(SelectionItemPattern.Pattern, out object? selObj) &&
                    selObj is SelectionItemPattern sel)
                {
                    sel.Select();
                    return true;
                }
            }
            catch
            {
            }
        }

        if (allowMouseFallback)
        {
            Win32Native.SendClickAt((int)target.AttachPoint.X, (int)target.AttachPoint.Y);
            return true;
        }

        return false;
    }
}
