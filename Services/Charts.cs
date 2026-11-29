using System.Globalization;
using System.Net;
using System.Text;
using ExpenseManager.Models;

namespace ExpenseManager.Services;

public static class Charts
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static string N(double value)
    {
        return value.ToString("0.####", Inv);
    }

    private static string Enc(string value)
    {
        return WebUtility.HtmlEncode(value);
    }

    public static string Compact(double value)
    {
        var abs = Math.Abs(value);
        var scaled = value;
        var suffix = "";

        if (abs >= 1e9)
        {
            scaled = value / 1e9;
            suffix = "B";
        }
        else if (abs >= 1e6)
        {
            scaled = value / 1e6;
            suffix = "M";
        }
        else if (abs >= 1e3)
        {
            scaled = value / 1e3;
            suffix = "K";
        }

        return Math.Round(scaled, 1, MidpointRounding.AwayFromZero).ToString("0.#", Inv) + suffix;
    }

    private static double NiceMax(double value)
    {
        var p = Math.Pow(10, Math.Floor(Math.Log10(value)));
        var n = value / p;
        var step = n <= 1 ? 1 : n <= 2 ? 2 : n <= 5 ? 5 : 10;
        return step * p;
    }

    private static List<decimal> CategorySums(List<Expense> expenses, List<Category> categories)
    {
        return categories
            .Select(c => expenses.Where(e => e.Category == c.Name).Sum(e => e.Amount ?? 0))
            .ToList();
    }

    public static string Donut(List<Expense> expenses, List<Category> categories)
    {
        var sums = CategorySums(expenses, categories);
        var total = sums.Sum();
        var offset = 25.0;
        var segments = new StringBuilder();

        if (total > 0)
        {
            for (var i = 0; i < categories.Count; i++)
            {
                var percent = (double)(sums[i] / total * 100);

                if (percent > 0)
                {
                    var dash = Math.Max(percent - (percent < 100 ? 0.8 : 0), 0.1);

                    segments.Append("<circle cx=\"21\" cy=\"21\" r=\"15.9155\" fill=\"none\" stroke=\"" + Enc(categories[i].Color) + "\" stroke-width=\"4.2\"")
                        .Append(" stroke-dasharray=\"" + N(dash) + " " + N(100 - dash) + "\" stroke-dashoffset=\"" + N(offset) + "\">")
                        .Append("<title>" + Enc(categories[i].Name) + ": " + Format.Money(sums[i]) + "</title></circle>");

                    offset -= percent;
                }
            }
        }

        return "<svg viewBox=\"0 0 42 42\" role=\"img\" aria-label=\"Spending by category\">"
            + "<circle cx=\"21\" cy=\"21\" r=\"15.9155\" fill=\"none\" stroke=\"var(--line)\" stroke-width=\"4.2\"/>"
            + segments
            + "<text x=\"21\" y=\"20\" text-anchor=\"middle\" font-size=\"3.2\" fill=\"var(--muted)\">Total</text>"
            + "<text x=\"21\" y=\"25.6\" text-anchor=\"middle\" font-size=\"5.4\" font-weight=\"800\" fill=\"var(--text)\">$" + Compact((double)total) + "</text>"
            + "</svg>";
    }

    public static string Legend(List<Expense> expenses, List<Category> categories)
    {
        var sums = CategorySums(expenses, categories);
        var total = sums.Sum();
        var html = new StringBuilder();

        for (var i = 0; i < categories.Count; i++)
        {
            var percent = total > 0 ? Math.Round((double)(sums[i] / total * 100), 0, MidpointRounding.AwayFromZero) : 0;

            html.Append("<div><i style=\"background: " + Enc(categories[i].Color) + "\"></i><span>" + Enc(categories[i].Name) + "</span><b>" + N(percent) + "%</b></div>");
        }

        return html.ToString();
    }

    public static string Trend(List<Expense> expenses, DateTime today)
    {
        var first = new DateTime(today.Year, today.Month, 1);
        var months = Enumerable.Range(0, 6).Select(i => first.AddMonths(i - 5)).ToList();
        var labels = months.Select(m => m.ToString("MMM", Us)).ToList();
        var essential = new decimal[6];
        var nonEssential = new decimal[6];

        foreach (var e in expenses)
        {
            if (!e.Date.HasValue)
            {
                continue;
            }

            var date = e.Date.Value;
            var index = months.FindIndex(m => m.Year == date.Year && m.Month == date.Month);

            if (index < 0)
            {
                continue;
            }

            if (e.Type == "essential")
            {
                essential[index] += e.Amount ?? 0;
            }
            else
            {
                nonEssential[index] += e.Amount ?? 0;
            }
        }

        var max = NiceMax((double)Math.Max(Math.Max(essential.Max(), nonEssential.Max()), 1m));
        const double W = 640, H = 250, L = 52, R = 16, T = 14, B = 32;
        var innerW = W - L - R;
        var innerH = H - T - B;

        double X(int i) => L + i * innerW / (months.Count - 1);
        double Y(decimal v) => T + (1 - (double)v / max) * innerH;

        string LinePath(decimal[] values)
        {
            var parts = new List<string>();

            for (var i = 0; i < values.Length; i++)
            {
                if (i == 0)
                {
                    parts.Add("M" + N(X(0)) + " " + N(Y(values[0])));
                    continue;
                }

                var mid = (X(i - 1) + X(i)) / 2;
                parts.Add("C" + N(mid) + " " + N(Y(values[i - 1])) + " " + N(mid) + " " + N(Y(values[i])) + " " + N(X(i)) + " " + N(Y(values[i])));
            }

            return string.Join(" ", parts);
        }

        string AreaPath(decimal[] values)
        {
            return LinePath(values) + " L" + N(X(values.Length - 1)) + " " + N(T + innerH) + " L" + N(X(0)) + " " + N(T + innerH) + " Z";
        }

        string Dots(decimal[] values, string color, string name)
        {
            var html = new StringBuilder();

            for (var i = 0; i < values.Length; i++)
            {
                html.Append("<circle cx=\"" + N(X(i)) + "\" cy=\"" + N(Y(values[i])) + "\" r=\"4\" fill=\"var(--card)\" stroke=\"" + color + "\" stroke-width=\"2.5\">")
                    .Append("<title>" + name + " · " + labels[i] + ": " + Format.Money(values[i]) + "</title></circle>");
            }

            return html.ToString();
        }

        string Gradient(string id, string color)
        {
            return "<linearGradient id=\"" + id + "\" x1=\"0\" y1=\"0\" x2=\"0\" y2=\"1\">"
                + "<stop offset=\"0\" style=\"stop-color: " + color + "; stop-opacity: 0.38\"/>"
                + "<stop offset=\"1\" style=\"stop-color: " + color + "; stop-opacity: 0\"/>"
                + "</linearGradient>";
        }

        var grid = new StringBuilder();

        for (var k = 0; k <= 4; k++)
        {
            var y = T + innerH * k / 4;

            grid.Append("<line x1=\"" + N(L) + "\" x2=\"" + N(W - R) + "\" y1=\"" + N(y) + "\" y2=\"" + N(y) + "\" stroke=\"var(--line)\" stroke-dasharray=\"4 5\"/>")
                .Append("<text x=\"" + N(L - 8) + "\" y=\"" + N(y + 4) + "\" text-anchor=\"end\" font-size=\"11\" fill=\"var(--muted)\">$" + Compact(max * (4 - k) / 4) + "</text>");
        }

        var xLabels = new StringBuilder();

        for (var i = 0; i < labels.Count; i++)
        {
            xLabels.Append("<text x=\"" + N(X(i)) + "\" y=\"" + N(H - 8) + "\" text-anchor=\"middle\" font-size=\"12\" fill=\"var(--muted)\">" + labels[i] + "</text>");
        }

        return "<svg viewBox=\"0 0 " + N(W) + " " + N(H) + "\" role=\"img\" aria-label=\"Monthly spending trend\">"
            + "<defs>" + Gradient("g1", "var(--a)") + Gradient("g2", "var(--a2)") + "</defs>"
            + grid
            + xLabels
            + "<path d=\"" + AreaPath(nonEssential) + "\" fill=\"url(#g2)\"/>"
            + "<path d=\"" + LinePath(nonEssential) + "\" fill=\"none\" stroke=\"var(--a2)\" stroke-width=\"3\" stroke-linecap=\"round\"/>"
            + "<path d=\"" + AreaPath(essential) + "\" fill=\"url(#g1)\"/>"
            + "<path d=\"" + LinePath(essential) + "\" fill=\"none\" stroke=\"var(--a)\" stroke-width=\"3\" stroke-linecap=\"round\"/>"
            + Dots(nonEssential, "var(--a2)", "Non-essential")
            + Dots(essential, "var(--a)", "Essential")
            + "</svg>";
    }
}
