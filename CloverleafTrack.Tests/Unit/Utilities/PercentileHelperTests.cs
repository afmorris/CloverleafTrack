using CloverleafTrack.Web.Utilities;
using FluentAssertions;

namespace CloverleafTrack.Tests.Unit.Utilities;

public class PercentileHelperTests
{
    // -------------------------------------------------------------------------
    // Bucket boundaries (colors must match issue #19 / #21's shared table exactly)
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData(1, "#8fc4f5")]
    [InlineData(14, "#8fc4f5")]
    [InlineData(15, "#6fa9e8")]
    [InlineData(34, "#6fa9e8")]
    [InlineData(35, "#5f96d4")]
    [InlineData(47, "#5f96d4")]
    [InlineData(48, "#a2aabb")]
    [InlineData(50, "#a2aabb")]
    [InlineData(52, "#a2aabb")]
    [InlineData(53, "#d98d84")]
    [InlineData(65, "#d98d84")]
    [InlineData(66, "#e8897d")]
    [InlineData(84, "#e8897d")]
    [InlineData(85, "#f09a8b")]
    [InlineData(100, "#f09a8b")]
    public void GetTextColor_ReturnsCorrectBucket(int percentile, string expectedHex)
    {
        PercentileHelper.GetTextColor(percentile).Should().Be(expectedHex);
    }

    [Fact]
    public void GetTextColor_ClampsBelowRange()
    {
        PercentileHelper.GetTextColor(0).Should().Be(PercentileHelper.GetTextColor(1));
    }

    [Fact]
    public void GetTextColor_ClampsAboveRange()
    {
        PercentileHelper.GetTextColor(101).Should().Be(PercentileHelper.GetTextColor(100));
    }

    [Theory]
    [InlineData(1, "#5aa3ea")]
    [InlineData(100, "#ef8272")]
    public void GetFillColor_ReturnsCorrectBucket(int percentile, string expectedHex)
    {
        PercentileHelper.GetFillColor(percentile).Should().Be(expectedHex);
    }

    // -------------------------------------------------------------------------
    // Mark cell contrast: text-gray-900 (light) / text-white (dark) on the 22% tint, WCAG AA 4.5:1
    // -------------------------------------------------------------------------

    public static TheoryData<int, string, string> TintedCells()
    {
        // Row backgrounds the tint sits on: card, row hover, gold (rank 1) row and its hover.
        string[] light = ["#ffffff", "#f9fafb", "#fffbeb", "#fef3c7"];
        string[] dark = ["#1f2937", "#374151", "#2c2c33", "#352e30"];
        var data = new TheoryData<int, string, string>();
        foreach (var percentile in new[] { 1, 15, 35, 48, 53, 66, 85 })
        {
            foreach (var row in light) data.Add(percentile, row, "#111827");
            foreach (var row in dark) data.Add(percentile, row, "#ffffff");
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(TintedCells))]
    public void MarkText_IsReadableOnTintedCell(int percentile, string rowHex, string textHex)
    {
        const double alpha = 0x38 / 255.0;
        var fill = Rgb(PercentileHelper.GetFillColor(percentile));
        var row = Rgb(rowHex);
        var cell = fill.Zip(row, (f, r) => f * alpha + r * (1 - alpha)).ToArray();

        var (a, b) = (Luminance(cell), Luminance(Rgb(textHex)));
        var contrast = (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);

        contrast.Should().BeGreaterThanOrEqualTo(4.5);
    }

    private static double[] Rgb(string hex) =>
        [Convert.ToInt32(hex[1..3], 16), Convert.ToInt32(hex[3..5], 16), Convert.ToInt32(hex[5..7], 16)];

    private static double Luminance(double[] rgb)
    {
        var c = rgb.Select(v => v / 255).Select(v => v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4)).ToArray();
        return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2];
    }

    // -------------------------------------------------------------------------
    // OrdinalSuffix
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData(1, "st")]
    [InlineData(2, "nd")]
    [InlineData(3, "rd")]
    [InlineData(4, "th")]
    [InlineData(11, "th")]
    [InlineData(12, "th")]
    [InlineData(13, "th")]
    [InlineData(21, "st")]
    [InlineData(22, "nd")]
    [InlineData(23, "rd")]
    [InlineData(97, "th")]
    [InlineData(100, "th")]
    public void OrdinalSuffix_ReturnsCorrectSuffix(int n, string expected)
    {
        PercentileHelper.OrdinalSuffix(n).Should().Be(expected);
    }

    // -------------------------------------------------------------------------
    // GetBucketLabel / GetReading
    // -------------------------------------------------------------------------

    [Theory]
    [InlineData(1, "far below median")]
    [InlineData(20, "below median")]
    [InlineData(40, "slightly below median")]
    [InlineData(50, "at median")]
    [InlineData(60, "slightly above median")]
    [InlineData(75, "above median")]
    [InlineData(97, "far above median")]
    public void GetBucketLabel_ReturnsCorrectLabel(int percentile, string expectedLabel)
    {
        PercentileHelper.GetBucketLabel(percentile).Should().Be(expectedLabel);
    }

    [Fact]
    public void GetReading_MatchesIssueExample()
    {
        PercentileHelper.GetReading(97).Should().Be("97th percentile of program history — far above median");
    }

    [Fact]
    public void GetReading_UsesCorrectOrdinalForFirstPercentile()
    {
        PercentileHelper.GetReading(1).Should().Be("1st percentile of program history — far below median");
    }
}
