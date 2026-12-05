using System.Windows;
using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.FreeCell;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// The FreeCell game screen. Everything generic lives in <see cref="CardGameViewModel"/>; this adds
/// double-click to a free cell, the "can move N cards" status, and dealing from the middle of the board.
/// </summary>
public sealed class FreeCellViewModel : CardGameViewModel
{
    public const string StatisticsKeyValue = "freecell";

    public FreeCellViewModel(INavigator navigator, FreeCellOptions options, StatisticsService? statistics = null)
        : this(navigator, new FreeCellGame(Deck.NewSeed(), options), statistics)
    {
    }

    internal FreeCellViewModel(INavigator navigator, FreeCellGame game, StatisticsService? statistics = null)
        : base(navigator, game, FreeCellLayout.Instance, statistics)
    {
    }

    public FreeCellOptions Options => FreeCell.Options;

    public override string Title => "FreeCell";

    /// <summary>One key for all FreeCell games: auto-play doesn't change the difficulty enough to split results.</summary>
    public override string StatisticsKey => StatisticsKeyValue;

    private FreeCellGame FreeCell => (FreeCellGame)Game;

    protected override Point DealOrigin => FreeCellLayout.DealOrigin;

    /// <summary>
    /// Tells the player how long a run they can move onto another card right now. (Into an empty
    /// column the limit is lower, because that column can't also serve as temporary space.)
    /// </summary>
    protected override string GetInfoText()
    {
        int count = FreeCell.MaxMovableCards(toEmptyColumn: false);
        return count == 1 ? "Can move 1 card at a time" : $"Can move {count} cards at once";
    }

    protected override ISolitaireGame CreateGame(int seed) => new FreeCellGame(seed, Options);

    protected override string SlotLabelFor(PileId id) => id.Kind == PileKind.Foundation ? "A" : "";

    /// <summary>Double-click sends a card to a foundation if it fits, otherwise a column's top card to a free cell.</summary>
    protected override bool TryDoubleClickMove(PileId pile, int cardCount) =>
        Game.TryAutoMoveToFoundation(pile) || FreeCell.TryMoveToFreeCell(pile);

    /// <summary>
    /// Columns fill left to right, row by row, one card at a time. Cards that safe auto-play sent straight
    /// to a foundation land after the deal.
    /// </summary>
    protected override TimeSpan DealDelay(PileId pile, int index) => pile.Kind switch
    {
        PileKind.Tableau => DealStagger * (index * FreeCellRules.TableauCount + pile.Index),
        PileKind.Foundation => DealStagger * (52 + index),
        _ => TimeSpan.Zero,
    };
}
