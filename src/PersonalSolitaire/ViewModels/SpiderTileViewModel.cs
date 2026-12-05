using CommunityToolkit.Mvvm.ComponentModel;
using PersonalSolitaire.Core.Games;
using PersonalSolitaire.Core.Games.Spider;
using PersonalSolitaire.Navigation;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.ViewModels;

public sealed partial class SpiderTileViewModel : GameTileViewModel
{
    private readonly AppServices? _services;

    public SpiderTileViewModel(AppServices? services = null)
        : base(GameCatalog.Spider)
    {
        _services = services;
        SuitCount = Valid(services?.Settings.Current.SpiderSuitCount ?? 1);
        if (services is not null)
        {
            services.Statistics.Changed += (_, _) => OnPropertyChanged(nameof(StatisticsText));
        }
    }

    /// <summary>1, 2 or 4 suits. Remembered between runs.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OneSuit), nameof(TwoSuits), nameof(FourSuits), nameof(StatisticsText))]
    public partial int SuitCount { get; set; }

    /// <summary>For the radio buttons: true when this suit count is chosen; setting it true chooses it.</summary>
    public bool OneSuit
    {
        get => SuitCount == 1;
        set => Choose(1, value);
    }

    public bool TwoSuits
    {
        get => SuitCount == 2;
        set => Choose(2, value);
    }

    public bool FourSuits
    {
        get => SuitCount == 4;
        set => Choose(4, value);
    }

    public SpiderOptions Options => new(SuitCount);

    public override string StatisticsText =>
        _services is null ? "" : Describe(_services.Statistics.Get(SpiderViewModel.StatisticsKeyFor(Options)), SuitCount);

    public override ObservableObject CreateGame(INavigator navigator) =>
        new SpiderViewModel(navigator, Options, _services?.Statistics);

    partial void OnSuitCountChanged(int value)
    {
        if (_services is { } services && services.Settings.Current.SpiderSuitCount != value)
        {
            services.Settings.Current.SpiderSuitCount = value;
            services.Settings.Save();
        }
    }

    internal static string Describe(GameRecord record, int suitCount)
    {
        string suits = suitCount == 1 ? "1 suit" : $"{suitCount} suits";
        if (record.Played == 0)
        {
            return $"No {suits} games played yet.";
        }

        var parts = new List<string>
        {
            $"{char.ToUpperInvariant(suits[0])}{suits[1..]}: played {record.Played}",
            $"won {record.Won} ({record.WinPercent}%)",
            $"streak {record.CurrentStreak} (best {record.BestStreak})",
        };

        if (record.BestTime is { } time)
        {
            parts.Add($"best time {CardGameViewModel.FormatTime(time)}");
        }

        if (record.BestScore is { } score)
        {
            parts.Add($"best score {score}");
        }

        return string.Join("  ·  ", parts);
    }

    /// <summary>A suit count from settings, or 1 if the file held something Spider doesn't offer.</summary>
    private static int Valid(int suitCount) => suitCount is 1 or 2 or 4 ? suitCount : 1;

    private void Choose(int suitCount, bool chosen)
    {
        if (chosen)
        {
            SuitCount = suitCount;
        }
    }
}
