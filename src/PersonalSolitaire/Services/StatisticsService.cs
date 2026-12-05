using System.Text.Json.Serialization;

namespace PersonalSolitaire.Services;

/// <summary>Results for one game variant, such as Klondike Draw 3.</summary>
public sealed class GameRecord
{
    public int Played { get; set; }

    public int Won { get; set; }

    public int CurrentStreak { get; set; }

    public int BestStreak { get; set; }

    public int? BestScore { get; set; }

    public double? BestTimeSeconds { get; set; }

    public int? FewestMoves { get; set; }

    /// <summary>
    /// A game was started and not yet won. If another game starts while this is set, the earlier one
    /// was abandoned (even across app restarts), which ends the winning streak.
    /// </summary>
    public bool InProgress { get; set; }

    [JsonIgnore]
    public TimeSpan? BestTime => BestTimeSeconds is { } s ? TimeSpan.FromSeconds(s) : null;

    [JsonIgnore]
    public int WinPercent => Played == 0 ? 0 : (int)Math.Round(100.0 * Won / Played);
}

public sealed class StatisticsData
{
    public Dictionary<string, GameRecord> Games { get; set; } = [];
}

/// <summary>Which personal bests a win set.</summary>
public sealed record WinResult(bool NewBestTime, bool NewBestScore, bool NewFewestMoves);

/// <summary>Counts games played and won per variant, with streaks and bests, saved after every change.</summary>
public sealed class StatisticsService
{
    private readonly JsonFileStore<StatisticsData> _store;
    private readonly StatisticsData _data;

    public StatisticsService(JsonFileStore<StatisticsData> store)
    {
        _store = store;
        _data = store.Load();
    }

    public event EventHandler? Changed;

    /// <summary>The record for <paramref name="key"/>; an empty one if it has never been played.</summary>
    public GameRecord Get(string key) => _data.Games.TryGetValue(key, out var record) ? record : new GameRecord();

    /// <summary>Call when a game gets its first move.</summary>
    public void RecordStart(string key)
    {
        var record = GetOrAdd(key);
        if (record.InProgress)
        {
            record.CurrentStreak = 0;
        }

        record.InProgress = true;
        record.Played++;
        Save();
    }

    /// <summary>Call once when a game is won. <paramref name="score"/> is null when the game is not scored.</summary>
    public WinResult RecordWin(string key, int? score, TimeSpan time, int moves)
    {
        var record = GetOrAdd(key);
        record.InProgress = false;
        record.Won++;
        record.CurrentStreak++;
        record.BestStreak = Math.Max(record.BestStreak, record.CurrentStreak);

        bool newBestTime = record.BestTimeSeconds is not { } best || time.TotalSeconds < best;
        if (newBestTime)
        {
            record.BestTimeSeconds = time.TotalSeconds;
        }

        bool newBestScore = score is { } s && (record.BestScore is not { } bestScore || s > bestScore);
        if (newBestScore)
        {
            record.BestScore = score;
        }

        bool newFewestMoves = record.FewestMoves is not { } fewest || moves < fewest;
        if (newFewestMoves)
        {
            record.FewestMoves = moves;
        }

        Save();

        // The first win sets every best trivially; only report bests that beat an earlier win.
        bool hadEarlierWin = record.Won > 1;
        return new WinResult(hadEarlierWin && newBestTime, hadEarlierWin && newBestScore, hadEarlierWin && newFewestMoves);
    }

    private GameRecord GetOrAdd(string key)
    {
        if (!_data.Games.TryGetValue(key, out var record))
        {
            record = new GameRecord();
            _data.Games[key] = record;
        }

        return record;
    }

    private void Save()
    {
        _store.Save(_data);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
