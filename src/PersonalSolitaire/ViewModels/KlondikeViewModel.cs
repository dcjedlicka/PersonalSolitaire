using System.Windows;
using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// The Klondike game screen. Everything generic (selection, drag, hints, animation, statistics) lives in
/// <see cref="CardGameViewModel"/>; this adds the stock click, slot labels, and dealing from the stock.
/// </summary>
public sealed class KlondikeViewModel : CardGameViewModel
{
    public KlondikeViewModel(INavigator navigator, KlondikeOptions options, StatisticsService? statistics = null)
        : this(navigator, new KlondikeGame(Deck.NewSeed(), options), statistics)
    {
    }

    internal KlondikeViewModel(INavigator navigator, KlondikeGame game, StatisticsService? statistics = null)
        : base(navigator, game, new KlondikeLayout(game.Options.DrawCount), statistics)
    {
    }

    public KlondikeOptions Options => Klondike.Options;

    public override string Title => $"Klondike · Draw {Options.DrawCount}";

    public override string StatisticsKey => StatisticsKeyFor(Options);

    public override bool ShowScore => Options.Scoring == ScoringMode.Standard;

    /// <summary>The statistics key for these options, such as "klondike-draw3".</summary>
    public static string StatisticsKeyFor(KlondikeOptions options) => $"klondike-draw{options.DrawCount}";

    private KlondikeGame Klondike => (KlondikeGame)Game;

    /// <summary>Cards fly out from the stock.</summary>
    protected override Point DealOrigin => KlondikeLayout.PilePosition(PileId.Stock);

    protected override ISolitaireGame CreateGame(int seed) => new KlondikeGame(seed, Options);

    protected override bool IsActivatedByClick(PileId id) => id.Kind == PileKind.Stock;

    protected override string SlotLabelFor(PileId id) => id.Kind switch
    {
        PileKind.Stock => Klondike.CanRecycle ? "↻" : "",
        PileKind.Foundation => "A",
        PileKind.Tableau => "K",
        _ => "",
    };

    /// <summary>Tableau cards land one at a time in deal order; the stock stays put.</summary>
    protected override TimeSpan DealDelay(PileId pile, int index) =>
        pile.Kind == PileKind.Tableau ? DealStagger * DealOrder(pile.Index, index) : TimeSpan.Zero;

    /// <summary>Order in which the deal puts this tableau card down (row by row, left to right).</summary>
    private static int DealOrder(int column, int row) => row * 7 - row * (row - 1) / 2 + (column - row);
}
