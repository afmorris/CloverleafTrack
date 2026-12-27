using CloverleafTrack.Services;
using CloverleafTrack.Web.Utilities;
using FluentAssertions;

namespace CloverleafTrack.Tests.Unit.Services;

public class DistanceFormatTests
{
    [Theory]
    [InlineData(219.5, "18-03.50")]
    [InlineData(60, "5-00.00")]
    [InlineData(3271, "272-07.00")]
    [InlineData(10.5, "0-10.50")]
    [InlineData(143.999, "12-00.00")] // rounds to a whole foot, never "11-12.00"
    public void EveryLength_IsFeetDashInches(double inches, string expected)
    {
        PageText.Distance(inches).Should().Be(expected);
        PerformanceFormatHelper.ParseDistance(expected).Should().BeApproximately(inches, 0.005, "the admin forms read back what they show");
    }

    [Fact]
    public void OldRecaps_AreShownTheNewWay() =>
        PageText.StandardDistances("Won at 29' 5.5\" and 5′ 0″, ran 4:02.05, lost 27.5-109.5, now 18-03.50.").Should().Be("Won at 29-05.50 and 5-00.00, ran 4:02.05, lost 27.5-109.5, now 18-03.50.");
}
