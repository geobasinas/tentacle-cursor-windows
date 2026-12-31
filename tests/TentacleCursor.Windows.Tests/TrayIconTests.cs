using TentacleCursor.App;
using Xunit;

namespace TentacleCursor.Windows.Tests;

public class TrayIconTests
{
    [Theory]
    [InlineData(true, 32)]
    [InlineData(false, 64)]
    public void CreateTentacleIcon_ReturnsHighDpiIcon(bool active, int size)
    {
        using var icon = TrayIconFactory.CreateTentacleIcon(active, size);
        Assert.NotNull(icon);
        Assert.Equal(size, icon.Width);
        Assert.Equal(size, icon.Height);
    }
}
