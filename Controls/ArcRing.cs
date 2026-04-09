// Copyright (C) 2026 nps-05
// 
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
// 
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
// 
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <http://www.gnu.org/licenses/>.


using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace RYT.Controls;

/// <summary>
/// A circular progress ring drawn with a thick arc.
/// Progress = 1.0 → full ring. Progress = 0.0 → empty.
/// Includes a warning mode that shifts the colour to red.
/// </summary>
public class ArcRing : Control
{
    // ── Styled Properties ──────────────────────────────────────────────────
    public static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<ArcRing, double>(nameof(Progress), 1.0);

    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<ArcRing, double>(nameof(StrokeThickness), 12.0);

    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<ArcRing, IBrush?>(nameof(TrackBrush));

    public static readonly StyledProperty<IBrush?> ProgressBrushProperty =
        AvaloniaProperty.Register<ArcRing, IBrush?>(nameof(ProgressBrush));

    public static readonly StyledProperty<bool> IsWarningProperty =
        AvaloniaProperty.Register<ArcRing, bool>(nameof(IsWarning));

    // ── CLR Properties ──────────────────────────────────────────────────────
    public double Progress
    {
        get => GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public IBrush? TrackBrush
    {
        get => GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    public IBrush? ProgressBrush
    {
        get => GetValue(ProgressBrushProperty);
        set => SetValue(ProgressBrushProperty, value);
    }

    public bool IsWarning
    {
        get => GetValue(IsWarningProperty);
        set => SetValue(IsWarningProperty, value);
    }

    // ── Static constructor: register render-affecting properties ────────────
    static ArcRing()
    {
        AffectsRender<ArcRing>(
            ProgressProperty,
            StrokeThicknessProperty,
            TrackBrushProperty,
            ProgressBrushProperty,
            IsWarningProperty);
    }

    // ── Render ──────────────────────────────────────────────────────────────
    public override void Render(DrawingContext context)
    {
        var w      = Bounds.Width;
        var h      = Bounds.Height;
        var stroke = StrokeThickness;
        var radius = Math.Min(w, h) / 2.0 - stroke / 2.0;

        if (radius <= 0) return;

        var center = new Point(w / 2.0, h / 2.0);

        // ── Track (background circle) ──────────────────────────────────────
        if (TrackBrush != null)
        {
            var trackPen = new Pen(TrackBrush, stroke);
            context.DrawEllipse(null, trackPen, center, radius, radius);
        }

        // ── Progress arc ───────────────────────────────────────────────────
        var progress = Math.Clamp(Progress, 0.0, 1.0);
        if (progress < 0.001) return;

        IBrush? activeBrush = ProgressBrush;
        if (IsWarning && Application.Current != null && Application.Current.TryGetResource("BrushDanger", null, out var res))
        {
            activeBrush = res as IBrush;
        }

        if (activeBrush == null) return;

        var progressPen = new Pen(activeBrush, stroke, lineCap: PenLineCap.Round);

        if (progress >= 0.9999)
        {
            // Full circle — ArcTo can't handle coincident start/end, draw an ellipse
            context.DrawEllipse(null, progressPen, center, radius, radius);
            return;
        }

        // Arc from 12 o'clock (−π/2) sweeping clockwise
        const double startAngle = -Math.PI / 2.0;
        double sweepAngle = 2.0 * Math.PI * progress;
        double endAngle   = startAngle + sweepAngle;

        var startPt = new Point(
            center.X + radius * Math.Cos(startAngle),
            center.Y + radius * Math.Sin(startAngle));
        var endPt = new Point(
            center.X + radius * Math.Cos(endAngle),
            center.Y + radius * Math.Sin(endAngle));

        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(startPt, isFilled: false);
            ctx.ArcTo(endPt,
                      new Size(radius, radius),
                      rotationAngle: 0,
                      isLargeArc: progress > 0.5,
                      sweepDirection: SweepDirection.Clockwise);
        }

        context.DrawGeometry(null, progressPen, geo);
    }
}

