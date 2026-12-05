using System.Globalization;
using System.Windows;
using System.Windows.Media;
using PersonalSolitaire.Core.Cards;

namespace PersonalSolitaire.Controls;

/// <summary>
/// Draws one playing card, face or back, scaled to whatever size it is given (designed at 100×140).
/// Everything is drawn in code, so no image assets are needed. Any game can use it.
/// </summary>
public sealed class CardControl : FrameworkElement
{
    public static readonly DependencyProperty CardProperty = DependencyProperty.Register(
        nameof(Card), typeof(Card?), typeof(CardControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsFaceUpProperty = DependencyProperty.Register(
        nameof(IsFaceUp), typeof(bool), typeof(CardControl),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IsHighlightedProperty = DependencyProperty.Register(
        nameof(IsHighlighted), typeof(bool), typeof(CardControl),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Pen HighlightPen = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(0xFF, 0xC1, 0x07)), 3));
    private static readonly Brush FaceBrush = Frozen(new SolidColorBrush(Color.FromRgb(0xFD, 0xFD, 0xFB)));
    private static readonly Brush RedInk = Frozen(new SolidColorBrush(Color.FromRgb(0xC6, 0x28, 0x28)));
    private static readonly Brush BlackInk = Frozen(new SolidColorBrush(Color.FromRgb(0x1A, 0x1A, 0x1A)));
    private static readonly Brush CourtFill = Frozen(new SolidColorBrush(Color.FromRgb(0xFF, 0xF4, 0xD6)));
    private static readonly Pen EdgePen = Frozen(new Pen(new SolidColorBrush(Color.FromRgb(0x8A, 0x8A, 0x8A)), 1));
    private static readonly Brush BackBrush = Frozen(new SolidColorBrush(Color.FromRgb(0x2F, 0x5D, 0x9E)));
    private static readonly Pen BackInnerPen = Frozen(new Pen(Brushes.White, 1.5));
    private static readonly Brush BackPattern = CreateBackPattern();

    private static readonly Typeface RankFace = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    private static readonly Typeface SuitFace = new(new FontFamily("Segoe UI Symbol"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

    /// <summary>Pip positions for 2–10 as (column, row): column 0/0.5/1 = left/center/right, row 0–1 top to bottom.</summary>
    private static readonly Dictionary<Rank, (double Col, double Row)[]> PipLayouts = new()
    {
        [Rank.Two] = [(0.5, 0), (0.5, 1)],
        [Rank.Three] = [(0.5, 0), (0.5, 0.5), (0.5, 1)],
        [Rank.Four] = [(0, 0), (1, 0), (0, 1), (1, 1)],
        [Rank.Five] = [(0, 0), (1, 0), (0.5, 0.5), (0, 1), (1, 1)],
        [Rank.Six] = [(0, 0), (1, 0), (0, 0.5), (1, 0.5), (0, 1), (1, 1)],
        [Rank.Seven] = [(0, 0), (1, 0), (0.5, 0.25), (0, 0.5), (1, 0.5), (0, 1), (1, 1)],
        [Rank.Eight] = [(0, 0), (1, 0), (0.5, 0.25), (0, 0.5), (1, 0.5), (0.5, 0.75), (0, 1), (1, 1)],
        [Rank.Nine] = [(0, 0), (1, 0), (0, 1 / 3.0), (1, 1 / 3.0), (0.5, 0.5), (0, 2 / 3.0), (1, 2 / 3.0), (0, 1), (1, 1)],
        [Rank.Ten] = [(0, 0), (1, 0), (0.5, 1 / 6.0), (0, 1 / 3.0), (1, 1 / 3.0), (0, 2 / 3.0), (1, 2 / 3.0), (0.5, 5 / 6.0), (0, 1), (1, 1)],
    };

    public Card? Card
    {
        get => (Card?)GetValue(CardProperty);
        set => SetValue(CardProperty, value);
    }

    public bool IsFaceUp
    {
        get => (bool)GetValue(IsFaceUpProperty);
        set => SetValue(IsFaceUpProperty, value);
    }

    /// <summary>Draws a gold outline, used to show the selected card(s).</summary>
    public bool IsHighlighted
    {
        get => (bool)GetValue(IsHighlightedProperty);
        set => SetValue(IsHighlightedProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth;
        double h = ActualHeight;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        var outline = new Rect(0.5, 0.5, w - 1, h - 1);
        double radius = w * 0.08;

        if (!IsFaceUp || Card is not { } card)
        {
            DrawBack(dc, outline, radius);
        }
        else
        {
            DrawFace(dc, card, outline, radius, w, h);
        }

        if (IsHighlighted)
        {
            var ring = new Rect(1.5, 1.5, w - 3, h - 3);
            dc.DrawRoundedRectangle(null, HighlightPen, ring, radius, radius);
        }
    }

    private void DrawFace(DrawingContext dc, Card card, Rect outline, double radius, double w, double h)
    {

        double dip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        Brush ink = card.Color == CardColor.Red ? RedInk : BlackInk;

        dc.DrawRoundedRectangle(FaceBrush, EdgePen, outline, radius, radius);

        DrawCornerIndex(dc, card, ink, w, h, dip);
        dc.PushTransform(new RotateTransform(180, w / 2, h / 2));
        DrawCornerIndex(dc, card, ink, w, h, dip);
        dc.Pop();

        if (card.Rank == Rank.Ace)
        {
            DrawGlyph(dc, card.Suit.Symbol().ToString(), SuitFace, w * 0.55, ink, new Point(w / 2, h / 2), dip);
        }
        else if (card.Rank >= Rank.Jack)
        {
            DrawCourt(dc, card, ink, w, h, dip);
        }
        else
        {
            DrawPips(dc, card, ink, w, h, dip);
        }
    }

    private static void DrawCornerIndex(DrawingContext dc, Card card, Brush ink, double w, double h, double dip)
    {
        double cx = w * 0.12;
        DrawGlyph(dc, card.Rank.ShortName(), RankFace, w * 0.17, ink, new Point(cx, h * 0.085), dip, condense: card.Rank == Rank.Ten);
        DrawGlyph(dc, card.Suit.Symbol().ToString(), SuitFace, w * 0.15, ink, new Point(cx, h * 0.195), dip);
    }

    private static void DrawPips(DrawingContext dc, Card card, Brush ink, double w, double h, double dip)
    {
        string symbol = card.Suit.Symbol().ToString();
        double left = w * 0.33;
        double span = w * 0.34;
        double top = h * 0.2;
        double height = h * 0.6;

        foreach (var (col, row) in PipLayouts[card.Rank])
        {
            var center = new Point(left + col * span, top + row * height);
            bool upsideDown = row > 0.5;
            if (upsideDown)
            {
                dc.PushTransform(new RotateTransform(180, center.X, center.Y));
            }

            DrawGlyph(dc, symbol, SuitFace, w * 0.2, ink, center, dip);

            if (upsideDown)
            {
                dc.Pop();
            }
        }
    }

    private static void DrawCourt(DrawingContext dc, Card card, Brush ink, double w, double h, double dip)
    {
        var frame = new Rect(w * 0.24, h * 0.17, w * 0.52, h * 0.66);
        dc.DrawRoundedRectangle(CourtFill, new Pen(ink, 1), frame, w * 0.03, w * 0.03);

        DrawGlyph(dc, card.Rank.ShortName(), RankFace, w * 0.36, ink, new Point(w / 2, h * 0.43), dip);
        DrawGlyph(dc, card.Suit.Symbol().ToString(), SuitFace, w * 0.2, ink, new Point(w / 2, h * 0.64), dip);
    }

    private static void DrawBack(DrawingContext dc, Rect outline, double radius)
    {
        dc.DrawRoundedRectangle(BackBrush, EdgePen, outline, radius, radius);

        double inset = outline.Width * 0.07;
        var inner = Rect.Inflate(outline, -inset, -inset);
        dc.DrawRoundedRectangle(BackPattern, BackInnerPen, inner, radius * 0.6, radius * 0.6);
    }

    /// <summary>Draws text centered on <paramref name="center"/> by its actual ink bounds, so glyphs line up exactly.</summary>
    private static void DrawGlyph(DrawingContext dc, string text, Typeface face, double size, Brush ink, Point center, double dip, bool condense = false)
    {
        var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, size, ink, dip);
        var geometry = formatted.BuildGeometry(new Point(0, 0));
        var bounds = geometry.Bounds;
        if (bounds.IsEmpty)
        {
            return;
        }

        double scaleX = condense ? 0.82 : 1.0;
        var transform = new TransformGroup();
        transform.Children.Add(new TranslateTransform(-bounds.X - bounds.Width / 2, -bounds.Y - bounds.Height / 2));
        transform.Children.Add(new ScaleTransform(scaleX, 1));
        transform.Children.Add(new TranslateTransform(center.X, center.Y));

        dc.PushTransform(transform);
        dc.DrawGeometry(ink, null, geometry);
        dc.Pop();
    }

    private static Brush CreateBackPattern()
    {
        var tile = new DrawingGroup();
        using (var ctx = tile.Open())
        {
            ctx.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x24, 0x4C, 0x86)), null, new Rect(0, 0, 10, 10));
            var diamond = new StreamGeometry();
            using (var g = diamond.Open())
            {
                g.BeginFigure(new Point(5, 0), isFilled: false, isClosed: true);
                g.LineTo(new Point(10, 5), isStroked: true, isSmoothJoin: false);
                g.LineTo(new Point(5, 10), isStroked: true, isSmoothJoin: false);
                g.LineTo(new Point(0, 5), isStroked: true, isSmoothJoin: false);
            }

            ctx.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromRgb(0x6E, 0x9A, 0xD6)), 0.8), diamond);
        }

        var brush = new DrawingBrush(tile)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 10, 10),
            ViewportUnits = BrushMappingMode.Absolute,
            Stretch = Stretch.None,
        };
        return Frozen(brush);
    }

    private static T Frozen<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
