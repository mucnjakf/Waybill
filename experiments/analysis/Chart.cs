using System.Globalization;
using ScottPlot;
using ScottPlot.TickGenerators;

namespace Waybill.Analysis;

/// <summary>A figure for the thesis: 16 cm wide at 300 dpi, the stages always in the same colours and shapes.</summary>
public sealed class Chart : IDisposable
{
    private const int Width = 605;
    private const int Height = 340;
    private const double DotsPerInch = 300;
    private const double UnitsPerInch = 96;

    /// <summary>How far the stages stand apart within a category.</summary>
    private const double Spread = 0.26;

    /// <summary>With more categories than this, a number at every median would crowd the figure.</summary>
    private const int MostCategoriesWithNumbers = 3;

    /// <summary>With more points than this, markers would hide the line.</summary>
    private const int MostPointsWithMarkers = 12;

    private static readonly Color Ink = Color.FromHex("#191919");
    private static readonly Color Muted = Color.FromHex("#666666");
    private static readonly Color Grid = Color.FromHex("#e4e4e4");

    private readonly Plot plot = new();
    private readonly bool logarithmic;
    private readonly List<double> drawn = [];

    private Chart(string yTitle, bool logarithmic, string? note)
    {
        this.logarithmic = logarithmic;
        plot.Font.Set("Arial");
        plot.Axes.Color(Muted);
        plot.Axes.Left.Label.Text = yTitle;
        plot.Axes.Left.Label.ForeColor = Ink;
        plot.Axes.Left.Label.Bold = false;
        plot.Axes.Left.Label.FontSize = 12;
        plot.Axes.Bottom.Label.ForeColor = Ink;
        plot.Axes.Bottom.Label.Bold = false;
        plot.Axes.Bottom.Label.FontSize = 12;
        plot.Axes.Right.IsVisible = false;
        plot.Axes.Top.IsVisible = false;
        plot.Grid.XAxisStyle.IsVisible = false;
        plot.Grid.YAxisStyle.MajorLineStyle.Color = Grid;
        if (note is not null)
        {
            plot.Axes.Title.Label.Text = note;
            plot.Axes.Title.Label.ForeColor = Ink;
            plot.Axes.Title.Label.FontSize = 12;
        }
    }

    /// <summary>Every trial as a dot and the median as a line, for each stage in each category.</summary>
    /// <param name="yTitle">What is measured, with its unit.</param>
    /// <param name="categories">The names along the bottom, with the values of each stage in each.</param>
    /// <param name="logarithmic">For values that differ by orders of magnitude.</param>
    /// <param name="note">Printed above the figure, such as that it is no result.</param>
    public static Chart Dots(
        string yTitle,
        IReadOnlyList<(
            string Name,
            IReadOnlyDictionary<string, IReadOnlyList<double>> Values
        )> categories,
        bool logarithmic = false,
        string? note = null
    )
    {
        var chart = new Chart(yTitle, logarithmic, note);
        foreach (var (index, style) in StageStyle.All.Index())
        {
            foreach (var (position, category) in categories.Index())
            {
                chart.DrawTrials(
                    position + ((index - 1) * Spread),
                    category.Values.GetValueOrDefault(style.Stage) ?? [],
                    style,
                    categories.Count <= MostCategoriesWithNumbers
                );
            }
        }

        chart.plot.Axes.Bottom.TickGenerator = new NumericManual(
            [.. Enumerable.Range(0, categories.Count).Select(position => (double)position)],
            [.. categories.Select(category => category.Name)]
        );
        chart.plot.Axes.Bottom.MajorTickStyle.Length = 0;
        chart.Finish(-0.5, categories.Count - 0.5);
        return chart;
    }

    /// <summary>One line per stage.</summary>
    /// <param name="xTitle">What runs along the bottom, with its unit.</param>
    /// <param name="yTitle">What is measured, with its unit.</param>
    /// <param name="lines">The points of every stage; points without a finite value are left out.</param>
    /// <param name="limit">A limit to draw across the figure, with its name.</param>
    /// <param name="logarithmic">For values that differ by orders of magnitude.</param>
    /// <param name="note">Printed above the figure, such as that it is no result.</param>
    public static Chart Lines(
        string xTitle,
        string yTitle,
        IReadOnlyDictionary<string, IReadOnlyList<(double X, double Y)>> lines,
        (double Value, string Name)? limit = null,
        bool logarithmic = false,
        string? note = null
    )
    {
        var chart = new Chart(yTitle, logarithmic, note);
        chart.plot.Axes.Bottom.Label.Text = xTitle;
        if (limit is { } known)
        {
            var line = chart.plot.Add.HorizontalLine(chart.YOf(known.Value), 1.5f, Muted);
            line.LinePattern = LinePattern.Dashed;
            chart.drawn.Add(chart.YOf(known.Value));
        }

        foreach (var style in StageStyle.All)
        {
            var points = lines[style.Stage].Where(point => double.IsFinite(point.Y)).ToList();
            if (points.Count == 0)
            {
                continue;
            }

            double[] heights = [.. points.Select(point => chart.YOf(point.Y))];
            chart.drawn.AddRange(heights);
            var line = chart.plot.Add.Scatter([.. points.Select(point => point.X)], heights);
            line.Color = style.Color;
            line.LineWidth = 2;
            line.MarkerShape = style.Shape;
            line.MarkerSize = points.Count <= MostPointsWithMarkers ? 8 : 0;
        }

        var all = lines.Values.SelectMany(points => points).Select(point => point.X).ToList();
        var margin = (all.Max() - all.Min()) * 0.03;
        chart.Finish(all.Min() - margin, all.Max() + margin);
        if (limit is { } named)
        {
            var label = chart.plot.Add.Text(named.Name, all.Min(), chart.YOf(named.Value));
            label.LabelFontColor = Muted;
            label.LabelFontSize = 11;
            label.LabelAlignment = Alignment.LowerLeft;
        }

        return chart;
    }

    public void Dispose() => plot.Dispose();

    public void Save(string file)
    {
        plot.ScaleFactor = DotsPerInch / UnitsPerInch;
        plot.SavePng(
            file,
            (int)(Width * DotsPerInch / UnitsPerInch),
            (int)(Height * DotsPerInch / UnitsPerInch)
        );
    }

    private void DrawTrials(
        double x,
        IReadOnlyList<double> values,
        StageStyle style,
        bool withNumber
    )
    {
        double[] finite = [.. values.Where(double.IsFinite)];
        if (finite.Length > 0)
        {
            double[] heights = [.. finite.Select(YOf)];
            drawn.AddRange(heights);
            var dots = plot.Add.ScatterPoints([.. finite.Select(_ => x)], heights);
            dots.Color = style.Color.WithAlpha(0.55);
            dots.MarkerShape = style.Shape;
            dots.MarkerSize = 8;
        }

        var median = values.Count == 0 ? double.NaN : Median.Of(values);
        if (!double.IsFinite(median))
        {
            return;
        }

        var bar = plot.Add.Line(x - (Spread * 0.4), YOf(median), x + (Spread * 0.4), YOf(median));
        bar.LineColor = Ink;
        bar.LineWidth = 2;
        bar.MarkerSize = 0;
        if (withNumber)
        {
            var number = plot.Add.Text(Format(median), x, YOf(median));
            number.LabelFontColor = Ink;
            number.LabelFontSize = 11;
            number.LabelAlignment = Alignment.LowerCenter;
            number.OffsetY = -6;
        }
    }

    private void Finish(double left, double right)
    {
        if (logarithmic)
        {
            var lowest = (int)Math.Floor(drawn.Min());
            var highest = (int)Math.Ceiling(drawn.Max());
            double[] decades =
            [
                .. Enumerable.Range(lowest, highest - lowest + 1).Select(one => (double)one),
            ];
            plot.Axes.Left.TickGenerator = new NumericManual(
                decades,
                [.. decades.Select(decade => Format(Math.Pow(10, decade)))]
            );
            plot.Axes.SetLimits(left, right, lowest, highest + 0.15);
        }
        else
        {
            plot.Axes.SetLimits(left, right, 0, Math.Max(drawn.Max() * 1.1, double.Epsilon));
        }

        plot.Legend.ManualItems.AddRange(
            StageStyle.All.Select(style => new LegendItem
            {
                LabelText = style.Name,
                LabelFontColor = Ink,
                MarkerShape = style.Shape,
                MarkerColor = style.Color,
                MarkerSize = 8,
            })
        );
        plot.Legend.Orientation = Orientation.Horizontal;
        plot.Legend.OutlineWidth = 0;
        plot.Legend.Padding = new PixelPadding(0);
        plot.Legend.Margin = new PixelPadding(0);
        plot.Legend.TightHorizontalWrapping = true;
        plot.Axes.Left.MinorTickStyle.Length = 0;
        plot.Axes.Bottom.MinorTickStyle.Length = 0;
        plot.Legend.ShadowColor = Colors.Transparent;
        plot.ShowLegend(Edge.Top);
    }

    private double YOf(double value) => logarithmic ? Math.Log10(Math.Max(value, 0.001)) : value;

    private static string Format(double value) =>
        value.ToString(
            value >= 100 || value == Math.Round(value) ? "#,0"
                : value >= 1 ? "0.0"
                : "0.00",
            CultureInfo.InvariantCulture
        );
}
