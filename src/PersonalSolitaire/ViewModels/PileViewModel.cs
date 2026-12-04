using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.ViewModels;

/// <summary>One pile on the board: its position, the cards to draw, and a hint shown when it is empty.</summary>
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

    public ObservableCollection<CardViewModel> Cards { get; } = [];

    /// <summary>Shown in the empty slot, such as "A" on a foundation or "↻" on a stock that can be recycled.</summary>
    [ObservableProperty]
    public partial string SlotLabel { get; set; } = "";

    /// <summary>Replaces the cards with the pile's current contents.</summary>
    public void Update(Pile pile, IReadOnlyList<Point> offsets)
    {
        Cards.Clear();
        for (int i = 0; i < pile.Count; i++)
        {
            var card = pile.Cards[i];
            Cards.Add(new CardViewModel(card.Card, card.IsFaceUp, Id, i, offsets[i].X, offsets[i].Y));
        }
    }
}
