using System.Globalization;
using CloverleafTrack.ViewModels.Athletes;

namespace CloverleafTrack.Services;

public record ProgressMark(DateTime Date, double Value, string Formatted, string YearLabel);

/// <summary>
/// The athlete page chart. The axis is the real one for both kinds of event: a bigger number is always higher, so a longer throw
/// climbs and a faster time drops. (CareerChartGeometry, still used by the career wrap, flips times instead.)
/// </summary>
public static class ProgressChartBuilder
{
    private const double Left = 60, RightPad = 22, Top = 24, BottomPad = 32;
    private const double CharWidth = 6.6;

    private static readonly double[] TimeSteps = [.05, .1, .2, .5, 1, 2, 5, 10, 15, 30, 60, 120, 300];
    private static readonly double[] InchSteps = [1, 2, 3, 6, 12, 24, 36, 60, 120, 180, 240, 360, 600];

    public static ProgressChartViewModel Build(IReadOnlyList<ProgressMark> marks, bool isField, double? median, double width, double height)
    {
        var values = marks.Select(m => m.Value).ToList();
        if (median.HasValue) values.Add(median.Value);
        var low = values.Min();
        var high = values.Max();
        if (high - low < 1e-9)
        {
            var pad = isField ? 6 : Math.Max(.1, low * .01);
            low -= pad;
            high += pad;
        }

        var bottom = height - BottomPad;
        double Y(double value) => Math.Round(Top + (high - value) / (high - low) * (bottom - Top), 1);
        double X(int index) => marks.Count == 1
            ? Math.Round((Left + width - RightPad) / 2, 1)
            : Math.Round(Left + index * (width - RightPad - Left) / (marks.Count - 1), 1);

        var best = isField ? marks.Max(m => m.Value) : marks.Min(m => m.Value);
        var bestIndex = marks.ToList().FindIndex(m => m.Value.Equals(best));
        var points = marks.Select((m, i) => new ProgressPointViewModel
        {
            X = X(i),
            Y = Y(m.Value),
            Label = $"{m.Formatted}, {m.Date.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)}",
            IsBest = i == bestIndex
        }).ToList();

        var years = marks.Select((m, i) => (m.YearLabel, Point: points[i])).GroupBy(x => x.YearLabel).ToList();
        var chart = new ProgressChartViewModel
        {
            Width = width,
            Height = height,
            Points = points,
            Ticks = Ticks(low, high, isField).Select(v => new ProgressTickViewModel { Position = Y(v), Label = TickLabel(v, isField) }).ToList(),
            Lines = years.Where(g => g.Count() > 1)
                .Select(g => string.Join(' ', g.Select(x => FormattableString.Invariant($"{x.Point.X},{x.Point.Y}")))).ToList(),
            Years = YearLabels(years.Select(g => (g.Key, (g.First().Point.X + g.Last().Point.X) / 2)).ToList())
        };

        if (median.HasValue)
        {
            var y = Y(median.Value);
            chart.MedianY = y;
            chart.MedianLabel = "School median, " + (isField ? AthletePageBuilder.Primes(FormatInches(median.Value)) : FormatTime(median.Value));
            // The label sits under its line at whichever end has the dots farther away from it.
            var labelWidth = chart.MedianLabel.Length * CharWidth;
            double Clearance(Func<ProgressPointViewModel, bool> near) =>
                points.Where(near).Select(p => Math.Abs(p.Y - (y + 10))).DefaultIfEmpty(double.MaxValue).Min();
            chart.MedianLabelAtRight = Clearance(p => p.X > width - RightPad - labelWidth) > Clearance(p => p.X < Left + labelWidth);
        }

        return chart;
    }

    /// <summary>Two to four round numbers inside the range, or as near to that as the range allows.</summary>
    internal static List<double> Ticks(double low, double high, bool isField)
    {
        foreach (var step in isField ? InchSteps : TimeSteps)
        {
            var first = (long)Math.Ceiling(low / step - 1e-9);
            var last = (long)Math.Floor(high / step + 1e-9);
            if (last - first + 1 <= 4)
                return Enumerable.Range(0, (int)Math.Max(0, last - first + 1)).Select(i => (first + i) * step).ToList();
        }

        return [];
    }

    internal static string TickLabel(double value, bool isField)
    {
        if (isField)
        {
            var inches = (int)Math.Round(value);
            return inches % 12 == 0 ? $"{inches / 12}′" : $"{inches / 12}′ {inches % 12}″";
        }

        // Whole seconds drop the hundredths, so "10:05" fits the margin.
        var text = FormatTime(value);
        return value >= 60 && text.EndsWith(".00") ? text[..^3] : text;
    }

    /// <summary>Full class names, or "So", "Jr" when they would run into each other.</summary>
    private static List<ProgressTickViewModel> YearLabels(List<(string Label, double X)> years)
    {
        bool Fits(Func<string, string> name) => years.Zip(years.Skip(1))
            .All(p => p.Second.X - p.First.X > (name(p.First.Label).Length + name(p.Second.Label).Length) / 2.0 * CharWidth + 6);
        Func<string, string> show = Fits(l => l) ? l => l : ShortYear;

        var result = new List<ProgressTickViewModel>();
        var end = double.MinValue;
        foreach (var (label, x) in years)
        {
            var half = show(label).Length * CharWidth / 2;
            if (x - half < end + 4) continue;
            result.Add(new ProgressTickViewModel { Position = Math.Round(x, 1), Label = show(label) });
            end = x + half;
        }

        return result;
    }

    private static string ShortYear(string label) => label switch
    {
        "Freshman" => "Fr",
        "Sophomore" => "So",
        "Junior" => "Jr",
        "Senior" => "Sr",
        _ => label
    };

    private static string FormatInches(double inches)
    {
        var rounded = Math.Round(inches, 2);
        return string.Create(CultureInfo.InvariantCulture, $"{Math.Floor(rounded / 12):0}' {rounded % 12:0.##}\"");
    }

    private static string FormatTime(double seconds)
    {
        var hundredths = (long)Math.Round(seconds * 100);
        return hundredths >= 6000
            ? string.Create(CultureInfo.InvariantCulture, $"{hundredths / 6000}:{hundredths % 6000 / 100.0:00.00}")
            : string.Create(CultureInfo.InvariantCulture, $"{hundredths / 100.0:0.00}");
    }
}
