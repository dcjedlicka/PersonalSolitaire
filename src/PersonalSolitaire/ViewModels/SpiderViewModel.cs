using System.Windows;
using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.Spider;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// The Spider game screen. Everything generic lives in <see cref="CardGameViewModel"/>; this adds dealing from
/// the stock (staggered across the columns), double-click to the best column, and the deals-left status.
/// </summary>
public sealed class SpiderViewModel : CardGameViewModel
{
    public const string FillColumnsMessage = "Fill every empty column before dealing.";

    /// <summary>Gap between the ten cards of a stock deal landing, left to right.</summary>
    private static readonly TimeSpan StockDealStagger = TimeSpan.FromMilliseconds(45);

    public SpiderViewModel(INavigator navigator, SpiderOptions options, StatisticsService? statistics = null)
        : this(navigator, new SpiderGame(Deck.NewSeed(), options), statistics)
    {
    }

    internal SpiderViewModel(INavigator navigator, SpiderGame game, StatisticsService? statistics = null)
        : base(navigator, game, SpiderLayout.Instance, statistics)
    {
    }

    public SpiderOptions Options => Spider.Options;

    public override string Title => $"Spider · {SuitsText(Options.SuitCount)}";

    public override string StatisticsKey => StatisticsKeyFor(Options);

    public override bool ShowScore => true;

    /// <summary>The statistics key for these options, such as "spider-2suit".</summary>
    public static string StatisticsKeyFor(SpiderOptions options) => $"spider-{options.SuitCount}suit";

    /// <summary>"1 Suit", "2 Suits" or "4 Suits".</summary>
    public static string SuitsText(int suitCount) => suitCount == 1 ? "1 Suit" : $"{suitCount} Suits";

    private SpiderGame Spider => (SpiderGame)Game;

    /// <summary>Cards fly out from the stock.</summary>
    protected override Point DealOrigin => SpiderLayout.PilePosition(PileId.Stock);

    protected override bool DoubleClickMovesRuns => true;

    protected override ISolitaireGame CreateGame(int seed) => new SpiderGame(seed, Options);

    protected override bool IsActivatedByClick(PileId id) => id.Kind == PileKind.Stock;

    /// <summary>Double-click sends a card (and the run on top of it) to its best column.</summary>
    protected override bool TryDoubleClickMove(PileId pile, int cardCount) => Spider.TryMoveToBestColumn(pile, cardCount);

    protected override TimeSpan ActivationArrivalDelay(PileId activated, PileId pile, int index) =>
        activated.Kind == PileKind.Stock && pile.Kind == PileKind.Tableau ? StockDealStagger * pile.Index : TimeSpan.Zero;

    protected override string ActivationRefusedMessage(PileId pile) =>
        pile.Kind == PileKind.Stock && !Spider.Stock.IsEmpty && !Spider.CanDeal ? FillColumnsMessage : "";

    protected override string GetInfoText()
    {
        string deals = Spider.DealsLeft switch
        {
            0 => "No deals left",
            1 => "1 deal left",
            var n => $"{n} deals left",
        };

        return $"{deals}  ·  {Spider.CompletedRuns} of {SpiderRules.FoundationCount} runs complete";
    }

    /// <summary>Columns fill left to right, row by row, one card at a time; the stock stays put.</summary>
    protected override TimeSpan DealDelay(PileId pile, int index) =>
        pile.Kind == PileKind.Tableau ? DealStagger * (index * SpiderRules.TableauCount + pile.Index) : TimeSpan.Zero;
}
