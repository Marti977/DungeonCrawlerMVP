namespace DungeonCrawlerMVP.UI;

public class LeaderboardManager
{
    private const int MaxEntries = 10;
    private readonly string _filePath;
    private readonly List<LeaderboardEntry> _entries = new();

    public IReadOnlyList<LeaderboardEntry> Entries => _entries;

    public LeaderboardManager(string filePath = "leaderboard.txt")
    {
        _filePath = filePath;
        Load();
    }

    public void Load()
    {
        _entries.Clear();
        if (!File.Exists(_filePath)) return;

        foreach (string line in File.ReadAllLines(_filePath))
        {
            if (LeaderboardEntry.TryParse(line.Trim(), out var entry) && entry is not null)
                _entries.Add(entry);
        }

        SortAndTrim();
    }

    /// <summary>
    /// Records a completed attempt, saves the top 10 to disk, and returns the 1-based rank (or -1 if outside top 10).
    /// </summary>
    public int RecordAttempt(string playerName, int floorReached, int enemiesKilled, float durationSeconds)
    {
        string cleanName = string.IsNullOrWhiteSpace(playerName)
            ? "Player"
            : playerName.Trim().Replace("|", "");

        var newEntry = new LeaderboardEntry(
            cleanName,
            floorReached,
            enemiesKilled,
            durationSeconds,
            DateTime.Now.ToString("yyyy-MM-dd")
        );

        _entries.Add(newEntry);
        SortAndTrim();
        Save();

        int index = _entries.IndexOf(newEntry);
        return index >= 0 ? index + 1 : -1;
    }

    private void SortAndTrim()
    {
        var sorted = _entries
            .OrderByDescending(e => e.FloorReached)
            .ThenByDescending(e => e.EnemiesKilled)
            .ThenBy(e => e.DurationSeconds)
            .Take(MaxEntries)
            .ToList();

        _entries.Clear();
        _entries.AddRange(sorted);
    }

    private void Save()
    {
        File.WriteAllLines(_filePath, _entries.Select(e => e.ToFileLine()));
    }
}