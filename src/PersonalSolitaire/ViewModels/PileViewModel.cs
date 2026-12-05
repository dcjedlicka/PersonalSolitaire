using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.ViewModels;

/// <summary>One pile on the board: its position and size, the cards to draw, and hints for the player.</summary>
public sealed partial class PileViewModel : ObservableObject
{
    public PileViewModel(PileId id, Point position)
    {
        Id = id;
        X = position.X;
        Y = position.Y;
    }

    public PileId Id { get; }

    public double X { get; }

    public double Y { get; }

    /// <summary>Width of the area the pile covers, including fanned cards.</summary>
    [ObservableProperty]
    public partial double Width { get; private set; } = KlondikeLayout.CardWidth;

    /// <summary>Height of the area the pile covers, including fanned cards.</summary>
    [ObservableProperty]
    public partial double Height { get; private set; } = KlondikeLayout.CardHeight;

    public Rect Bounds => new(X, Y, Width, Height);

    public ObservableCollection<CardViewModel> Cards { get; } = [];

    /// <summary>Shown in the empty slot, such as "A" on a foundation or "↻" on a stock that can be recycled.</summary>
    [ObservableProperty]
    public partial string SlotLabel { get; set; } = "";

    /// <summary>Gold outline: a dragged card would land here, or a hint points here.</summary>
    [ObservableProperty]
    public partial bool IsDropTarget { get; set; }

    /// <summary>Drawing order on the board. Raised when cards arrive, so they slide in above other piles.</summary>
    [ObservableProperty]
    public partial int ZIndex { get; set; }

    /// <summary>Replaces the cards and recomputes the area the pile covers.</summary>
    public void SetCards(IReadOnlyList<CardViewModel> cards)
    {
        Cards.Clear();
        double width = KlondikeLayout.CardWidth;
        double height = KlondikeLayout.CardHeight;
        foreach (var card in cards)
        {
            Cards.Add(card);
            width = Math.Max(width, card.X + KlondikeLayout.CardWidth);
            height = Math.Max(height, card.Y + KlondikeLayout.CardHeight);
        }

        Width = width;
        Height = height;
    }
}
