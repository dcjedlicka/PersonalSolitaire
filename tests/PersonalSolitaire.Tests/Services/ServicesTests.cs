using System.IO;
using PersonalSolitaire.Services;

namespace PersonalSolitaire.Tests.Services;

public class SettingsServiceTests
{
    [Fact]
    public void Settings_round_trip_through_the_file()
    {
        using var temp = new TempFolder();
        var store = new JsonFileStore<AppSettings>(temp.File("settings.json"));
        var settings = new SettingsService(store);

        settings.Current.LastGameId = "klondike";
        settings.Current.KlondikeDrawThree = true;
        settings.Current.Window = new WindowPlacement(10, 20, 900, 700, IsMaximized: true);
        settings.Save();

        var reloaded = new SettingsService(store).Current;
        Assert.Equal("klondike", reloaded.LastGameId);
        Assert.True(reloaded.KlondikeDrawThree);
        Assert.Equal(new WindowPlacement(10, 20, 900, 700, true), reloaded.Window);
    }

    [Fact]
    public void A_missing_or_corrupt_file_gives_defaults()
    {
        using var temp = new TempFolder();
        string path = temp.File("settings.json");

        Assert.Null(new JsonFileStore<AppSettings>(path).Load().LastGameId);

        File.WriteAllText(path, "{ not json");
        Assert.Null(new JsonFileStore<AppSettings>(path).Load().LastGameId);
    }

    [Fact]
    public void Saving_creates_the_folder()
    {
        using var temp = new TempFolder();
        string path = Path.Combine(temp.Path, "nested", "settings.json");

        new JsonFileStore<AppSettings>(path).Save(new AppSettings());

        Assert.True(File.Exists(path));
    }
}

public class StatisticsServiceTests
{
    private const string Key = "klondike-draw1";

    [Fact]
    public void Starts_and_wins_are_counted()
    {
        using var temp = new TempFolder();
        var stats = Create(temp);

        stats.RecordStart(Key);
        stats.RecordWin(Key, score: 500, TimeSpan.FromSeconds(200), moves: 120);
        stats.RecordStart(Key);

        var record = stats.Get(Key);
        Assert.Equal(2, record.Played);
        Assert.Equal(1, record.Won);
        Assert.Equal(50, record.WinPercent);
        Assert.True(record.InProgress);
    }

    [Fact]
    public void Bests_keep_the_best_values_and_report_improvements()
    {
        using var temp = new TempFolder();
        var stats = Create(temp);

        stats.RecordStart(Key);
        var first = stats.RecordWin(Key, 500, TimeSpan.FromSeconds(200), 120);
        stats.RecordStart(Key);
        var second = stats.RecordWin(Key, 400, TimeSpan.FromSeconds(150), 130);

        Assert.Equal(new WinResult(false, false, false), first); // nothing to beat on the first win
        Assert.Equal(new WinResult(NewBestTime: true, NewBestScore: false, NewFewestMoves: false), second);
        var record = stats.Get(Key);
        Assert.Equal(500, record.BestScore);
        Assert.Equal(TimeSpan.FromSeconds(150), record.BestTime);
        Assert.Equal(120, record.FewestMoves);
    }

    [Fact]
    public void Abandoning_a_game_ends_the_streak()
    {
        using var temp = new TempFolder();
        var stats = Create(temp);

        for (int i = 0; i < 3; i++)
        {
            stats.RecordStart(Key);
            stats.RecordWin(Key, null, TimeSpan.FromMinutes(5), 100);
        }

        stats.RecordStart(Key); // abandoned
        stats.RecordStart(Key);

        var record = stats.Get(Key);
        Assert.Equal(0, record.CurrentStreak);
        Assert.Equal(3, record.BestStreak);
    }

    [Fact]
    public void Unscored_wins_leave_best_score_empty()
    {
        using var temp = new TempFolder();
        var stats = Create(temp);

        stats.RecordStart(Key);
        stats.RecordWin(Key, null, TimeSpan.FromMinutes(5), 100);

        Assert.Null(stats.Get(Key).BestScore);
    }

    [Fact]
    public void Variants_are_kept_separately_and_survive_a_reload()
    {
        using var temp = new TempFolder();
        var stats = Create(temp);

        stats.RecordStart("klondike-draw1");
        stats.RecordStart("klondike-draw3");
        stats.RecordWin("klondike-draw3", 100, TimeSpan.FromMinutes(4), 90);

        var reloaded = Create(temp);
        Assert.Equal(1, reloaded.Get("klondike-draw1").Played);
        Assert.Equal(0, reloaded.Get("klondike-draw1").Won);
        Assert.Equal(1, reloaded.Get("klondike-draw3").Won);
        Assert.Equal(0, reloaded.Get("unknown").Played);
    }

    [Fact]
    public void Changes_raise_Changed()
    {
        using var temp = new TempFolder();
        var stats = Create(temp);
        int changes = 0;
        stats.Changed += (_, _) => changes++;

        stats.RecordStart(Key);
        stats.RecordWin(Key, 1, TimeSpan.FromMinutes(1), 1);

        Assert.Equal(2, changes);
    }

    private static StatisticsService Create(TempFolder temp) =>
        new(new JsonFileStore<StatisticsData>(temp.File("statistics.json")));
}
