using CommunityToolkit.Mvvm.ComponentModel;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.Klondike;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.ViewModels;

public sealed partial class KlondikeTileViewModel : GameTileViewModel
{
    private readonly AppServices? _services;

    public KlondikeTileViewModel(AppServices? services = null)
        : base(GameCatalog.Klondike)
    {
        _services = services;
        DrawThree = services?.Settings.Current.KlondikeDrawThree ?? false;
        if (services is not null)
        {
            services.Statistics.Changed += (_, _) => OnPropertyChanged(nameof(StatisticsText));
        }
    }

    /// <summary>Draw 3 instead of Draw 1. Remembered between runs.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatisticsText))]
    public partial bool DrawThree { get; set; }

    public KlondikeOptions Options => new(DrawCount: DrawThree ? 3 : 1);

    public override string StatisticsText =>
        _services is null ? "" : Describe(_services.Statistics.Get(KlondikeViewModel.StatisticsKeyFor(Options)), Options.DrawCount);

    public override ObservableObject CreateGame(INavigator navigator) =>
        new KlondikeViewModel(navigator, Options, _services?.Statistics);

    partial void OnDrawThreeChanged(bool value)
    {
        if (_services is { } services && services.Settings.Current.KlondikeDrawThree != value)
        {
            services.Settings.Current.KlondikeDrawThree = value;
            services.Settings.Save();
        }
    }

    internal static string Describe(GameRecord record, int drawCount)
    {
        if (record.Played == 0)
        {
            return $"No Draw {drawCount} games played yet.";
        }

        var parts = new List<string>
        {
            $"Draw {drawCount}: played {record.Played}",
            $"won {record.Won} ({record.WinPercent}%)",
            $"streak {record.CurrentStreak} (best {record.BestStreak})",
        };

        if (record.BestTime is { } time)
        {
            parts.Add($"best time {KlondikeViewModel.FormatTime(time)}");
        }

        if (record.BestScore is { } score)
        {
            parts.Add($"best score {score}");
        }

        return string.Join("  ·  ", parts);
    }
}
