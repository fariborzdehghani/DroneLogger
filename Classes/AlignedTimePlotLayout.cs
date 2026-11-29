using ScottPlot;
using ScottPlot.LayoutEngines;
using ScottPlot.Panels;

namespace DroneLogger.Classes;

internal sealed class AlignedTimePlotLayout(Plot other) : ILayoutEngine
{
    private readonly Automatic automatic = new();

    public Layout GetLayout(PixelRect figureRect, Plot plot)
    {
        Layout local = automatic.GetLayout(figureRect, plot);
        float peerHeight = other.LastRender.Layout.FigureRect.Height;
        var peerFigure = new PixelRect(figureRect.TopLeft,
            new PixelSize(figureRect.Width, peerHeight > 0 ? peerHeight : figureRect.Height));
        Layout peer = automatic.GetLayout(peerFigure, other);
        float left = Math.Max(local.DataRect.Left, peer.DataRect.Left);
        float right = Math.Min(local.DataRect.Right, peer.DataRect.Right);

        // Share the space for vertical axes and external legends. Keep each
        // plot's own top and bottom layout so it can use its available height.
        var data = new PixelRect(new Pixel(left, local.DataRect.Top),
            new Pixel(right, local.DataRect.Bottom));
        return new Layout(figureRect, data, local.PanelSizes, local.PanelOffsets);
    }

    public static void AddLegend(Plot plot)
    {
        var standard = plot.ShowLegend(Edge.Right);
        plot.Remove(standard);
        standard.Legend.FontSize = 12;
        plot.Axes.AddPanel(new OverviewLegendPanel(standard.Legend)
        {
            Edge = Edge.Right,
            Padding = new PixelPadding(4, 4),
        });
    }

    public static void SizeLegends(Plot first, Plot second)
    {
        var legends = first.Axes.GetPanels().Concat(second.Axes.GetPanels()).OfType<OverviewLegendPanel>().ToArray();
        float width = 0;
        foreach (var panel in legends)
        {
            using var image = panel.Legend.GetImage();
            width = Math.Max(width, image.Width + panel.Padding.Horizontal);
        }

        // Measure outside the last plot bounds, then reserve one width for both.
        foreach (var panel in legends)
            panel.MinimumSize = panel.MaximumSize = width;
    }

    private sealed class OverviewLegendPanel(Legend legend) : LegendPanel(legend)
    {
        public override void Render(RenderPack render, float size, float offset)
        {
            PixelRect panel = GetPanelRect(render.DataRect, size, offset);
            PixelRect figure = render.ScaledFigureRect;
            // Short plots can use the full height of the margin for legend entries.
            var bounds = new PixelRect(new Pixel(panel.Left, figure.Top), new Pixel(panel.Right, figure.Bottom));
            bool wasVisible = Legend.IsVisible;
            try
            {
                Legend.IsVisible = true;
                Legend.Render(render.Canvas, bounds, Alignment);
            }
            finally { Legend.IsVisible = wasVisible; }
        }
    }
}
