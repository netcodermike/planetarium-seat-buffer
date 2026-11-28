using System.Text.Json;

try
{
    if (args.Length != 1) throw new ArgumentException("Pass one JSON input file");
    using var data = JsonDocument.Parse(File.ReadAllText(args[0]));
    Console.WriteLine(JsonSerializer.Serialize(Analyze(data.RootElement)));
    return 0;
}
catch (Exception error) when (error is IOException or JsonException or FormatException
                               or ArgumentException or InvalidOperationException
                               or KeyNotFoundException or ArithmeticException or IndexOutOfRangeException)
{
    Console.Error.WriteLine(error.Message);
    return 2;
}

static object Analyze(JsonElement input)
{
    int gap = input.GetProperty("empty_seats_between_groups").GetInt32();
    if (gap < 0) throw new ArgumentException("The buffer must be a non-negative integer.");
    var labels = new HashSet<string>(StringComparer.Ordinal);
    var rows = new List<(string Label, bool[] Empty, bool[] Occupied)>();
    foreach (var row in input.GetProperty("rows").EnumerateArray())
    {
        string label = RequiredText(row, "row");
        int size = row.GetProperty("seats").GetInt32();
        if (!labels.Add(label) || size < 1 || size > 500)
            throw new ArgumentException("Rows need unique labels and between 1 and 500 seats.");
        var reserved = new bool[size];
        foreach (var item in row.GetProperty("keep_empty").EnumerateArray())
        {
            int seat = item.GetInt32();
            if (seat < 1 || seat > size || reserved[seat - 1])
                throw new ArgumentException($"Reserved seats for row {label} must be valid and distinct.");
            reserved[seat - 1] = true;
        }
        rows.Add((label, reserved, new bool[size]));
    }
    if (rows.Count == 0) throw new ArgumentException("Supply at least one seating row.");

    var groups = new HashSet<string>(StringComparer.Ordinal);
    var placements = new List<object>();
    var unplaced = new List<object>();
    long seatedPeople = 0, unseatedPeople = 0;
    foreach (var item in input.GetProperty("groups").EnumerateArray())
    {
        string group = RequiredText(item, "group");
        int people = item.GetProperty("people").GetInt32();
        if (!groups.Add(group) || people <= 0)
            throw new ArgumentException("Groups need unique labels and positive sizes.");
        bool placed = false;
        foreach (var row in rows)
        {
            int start = FindBlock(row.Empty, row.Occupied, people, gap);
            if (start < 0) continue;
            Array.Fill(row.Occupied, true, start, people);
            placements.Add(new { group, people, row = row.Label, first_seat = start + 1, last_seat = start + people });
            seatedPeople += people;
            placed = true;
            break;
        }
        if (placed) continue;
        unseatedPeople += people;
        unplaced.Add(new { group, people });
    }

    long unused = rows.Sum(row => (long)Enumerable.Range(0, row.Empty.Length)
        .Count(index => !row.Empty[index] && !row.Occupied[index]));
    return new { seated_people = seatedPeople, unseated_people = unseatedPeople,
        unused_unreserved_seats = unused, placements, unplaced };
}

static int FindBlock(bool[] reserved, bool[] occupied, int length, int requestedGap)
{
    int size = reserved.Length;
    int gap = Math.Min(requestedGap, size);
    for (int start = 0; start <= size - length; start++)
    {
        int end = start + length;
        bool clear = true;
        for (int seat = Math.Max(0, start - gap); seat < Math.Min(size, end + gap); seat++)
        {
            if (!occupied[seat] && (seat < start || seat >= end || !reserved[seat])) continue;
            clear = false;
            break;
        }
        if (clear) return start;
    }
    return -1;
}

static string RequiredText(JsonElement row, string key)
{
    var value = row.GetProperty(key).GetString()?.Trim();
    return !string.IsNullOrEmpty(value) ? value : throw new ArgumentException($"Supply {key}.");
}
