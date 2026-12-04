using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PersonalSolitaire.Core.Cards;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Core.Piles;
using PersonalSolitaire.Navigation;

namespace PersonalSolitaire.ViewModels;

/// <summary>
/// The Klondike game screen. Holds one <see cref="PileViewModel"/> per pile and refreshes them
/// from the model whenever the game changes. Interaction arrives in phase 5.
/// </summary>
public sealed partial class KlondikeViewModel : ObservableObject
{
    private readonly INavigator _navigator;

    public KlondikeViewModel(INavigator navigator, KlondikeOptions options)
        : this(navigator, options, Deck.NewSeed())
    {
    }

    public KlondikeViewModel(INavigator navigator, KlondikeOptions options, int seed)
    {
        _navigator = navigator;
        Options = options;
        Piles = [.. KlondikeLayout.AllPiles.Select(id => new PileViewModel(id, KlondikeLayout.PilePosition(id)))];
        Game = new KlondikeGame(seed, options);
    }

    public KlondikeOptions Options { get; }

    public IReadOnlyList<PileViewModel> Piles { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DealText))]
    public partial KlondikeGame Game { get; private set; }

    public string Title => $"Klondike · Draw {Options.DrawCount}";

    public string DealText => $"Deal #{Game.Seed}";

    public double BoardWidth => KlondikeLayout.BoardWidth;

    public double BoardHeight => KlondikeLayout.BoardHeight;

    partial void OnGameChanged(KlondikeGame oldValue, KlondikeGame newValue)
    {
        // oldValue is null on the first assignment, despite the generated signature.
        if (oldValue is not null)
        {
            oldValue.StateChanged -= OnGameStateChanged;
        }

        newValue.StateChanged += OnGameStateChanged;
        Refresh();
    }

    private void OnGameStateChanged(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        foreach (var pileVm in Piles)
        {
            var pile = Game.GetPile(pileVm.Id);
            pileVm.Update(pile, KlondikeLayout.CardOffsets(pile, Options.DrawCount));
            pileVm.SlotLabel = SlotLabelFor(pileVm.Id);
        }
    }

    private string SlotLabelFor(PileId id) => id.Kind switch
    {
        PileKind.Stock => Game.CanRecycle ? "↻" : "",
        PileKind.Foundation => "A",
        PileKind.Tableau => "K",
        _ => "",
    };

    [RelayCommand]
    private void NewGame() => Game = new KlondikeGame(Deck.NewSeed(), Options);

    [RelayCommand]
    private void BackToMenu() => _navigator.ShowMenu();
}
