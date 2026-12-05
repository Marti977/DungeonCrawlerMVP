namespace DungeonCrawlerMVP.UI;

public record LeaderboardEntry(
    string PlayerName,
    int FloorReached,
    int EnemiesKilled,
    float DurationSeconds,
    string Date
)
{
    public string FormattedTime
    {
        get
        {
            int totalSeconds = (int)DurationSeconds;
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"{minutes:D2}:{seconds:D2}";
        }
    }

    public string ToFileLine() =>
        $"{PlayerName}|{FloorReached}|{EnemiesKilled}|{DurationSeconds:F1}|{Date}";

    public static bool TryParse(string line, out LeaderboardEntry? entry)
    {
        entry = null;
        string[] parts = line.Split('|');
        if (parts.Length != 5) return false;

        if (!int.TryParse(parts[1], out int floor) ||
            !int.TryParse(parts[2], out int kills) ||
            !float.TryParse(parts[3], out float duration))
        {
            return false;
        }

        entry = new LeaderboardEntry(parts[0], floor, kills, duration, parts[4]);
        return true;
    }
}