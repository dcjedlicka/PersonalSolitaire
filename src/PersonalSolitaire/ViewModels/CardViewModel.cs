using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Piles;

namespace PersonalSolitaire.ViewModels;

/// <summary>A card as drawn on the board: what it is, which way up, and its offset within its pile.</summary>
public sealed record CardViewModel(Card Card, bool IsFaceUp, PileId PileId, int Index, double X, double Y);
