namespace DungeonCrawlerMVP.Graph;

public class DungeonGraph
{
    // Primary data structure: Undirected cyclic graph stored as an adjacency list
    private readonly Dictionary<Room, List<Room>> _adjacencyList = new();

    public Room? StartRoom { get; set; }
    public Room? BossRoom { get; set; }
    public IEnumerable<Room> Rooms => _adjacencyList.Keys;
    public int RoomCount => _adjacencyList.Count;

    public int EdgeCount => _adjacencyList.Values.Sum(neighbors => neighbors.Count) / 2;
    public int CycleCount => Math.Max(0, EdgeCount - RoomCount + 1);

    public void AddRoom(Room room)
    {
        if (!_adjacencyList.ContainsKey(room))
            _adjacencyList[room] = new List<Room>();
    }

    public void AddUndirectedEdge(Room a, Room b)
    {
        AddRoom(a);
        AddRoom(b);

        if (!_adjacencyList[a].Contains(b))
            _adjacencyList[a].Add(b);

        if (!_adjacencyList[b].Contains(a))
            _adjacencyList[b].Add(a);
    }

    public bool HasEdge(Room a, Room b) =>
        _adjacencyList.TryGetValue(a, out var neighbors) && neighbors.Contains(b);

    public IReadOnlyList<Room> GetNeighbors(Room room) =>
        _adjacencyList.TryGetValue(room, out var neighbors) ? neighbors : Array.Empty<Room>();

    public Dictionary<Room, int> GetShortestDistancesBfs(Room source)
    {
        var distances = new Dictionary<Room, int> { [source] = 0 };
        var queue = new Queue<Room>();
        queue.Enqueue(source);

        while (queue.Count > 0)
        {
            Room current = queue.Dequeue();
            int nextDist = distances[current] + 1;

            foreach (Room neighbor in GetNeighbors(current))
            {
                if (!distances.ContainsKey(neighbor))
                {
                    distances[neighbor] = nextDist;
                    queue.Enqueue(neighbor);
                }
            }
        }

        return distances;
    }

    public bool IsConnected() =>
        StartRoom is not null && GetShortestDistancesBfs(StartRoom).Count == RoomCount;
}