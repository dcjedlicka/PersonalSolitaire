using CommunityToolkit.Mvvm.ComponentModel;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.FreeCell;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.ViewModels;

public sealed partial class FreeCellTileViewModel : GameTileViewModel
{
    private readonly AppServices? _services;

    public FreeCellTileViewModel(AppServices? services = null)
        : base(GameCatalog.FreeCell)
    {
        _services = services;
        AutoPlay = services?.Settings.Current.FreeCellAutoPlay ?? true;
        if (services is not null)
        {
            services.Statistics.Changed += (_, _) => OnPropertyChanged(nameof(StatisticsText));
        }
    }

    /// <summary>Send cards to the foundations automatically once nothing can need them. Remembered between runs.</summary>
    [ObservableProperty]
    public partial bool AutoPlay { get; set; }

    public FreeCellOptions Options => new(AutoPlaySafeCards: AutoPlay);

    public override string StatisticsText =>
        _services is null ? "" : Describe(_services.Statistics.Get(FreeCellViewModel.StatisticsKeyValue));

    public override ObservableObject CreateGame(INavigator navigator) =>
        new FreeCellViewModel(navigator, Options, _services?.Statistics);

    partial void OnAutoPlayChanged(bool value)
    {
        if (_services is { } services && services.Settings.Current.FreeCellAutoPlay != value)
        {
            services.Settings.Current.FreeCellAutoPlay = value;
            services.Settings.Save();
        }
    }

    internal static string Describe(GameRecord record)
    {
        if (record.Played == 0)
        {
            return "No FreeCell games played yet.";
        }

        var parts = new List<string>
        {
            $"Played {record.Played}",
            $"won {record.Won} ({record.WinPercent}%)",
            $"streak {record.CurrentStreak} (best {record.BestStreak})",
        };

        if (record.BestTime is { } time)
        {
            parts.Add($"best time {CardGameViewModel.FormatTime(time)}");
        }

        if (record.FewestMoves is { } moves)
        {
            parts.Add($"fewest moves {moves}");
        }

        return string.Join("  ·  ", parts);
    }
}
