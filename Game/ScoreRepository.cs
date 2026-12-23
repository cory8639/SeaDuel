namespace Pearl;

public record ScoreEntry(string Name, int Points, Difficulty Mode);

public class ScoreRepository
{
    private string path = "";
    public string FilePath
    {
        get => path;
        private set => path = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Пустой путь") : Path.GetFullPath(value);
    }

    public ScoreRepository(string filePath) => FilePath = filePath;

    public static bool ValidName(string name) => name.Length is >= 1 and <= 16
        && name.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')
        && name.Any(char.IsLetterOrDigit);

    private static List<ScoreEntry> Top(IEnumerable<ScoreEntry> scores) =>
        scores.OrderByDescending(s => s.Points).Take(5).ToList();

    public List<ScoreEntry> Load()
    {
        var scores = new List<ScoreEntry>();
        try
        {
            foreach (string line in File.ReadLines(FilePath))
            {
                string[] fields = line.Split(';');
                if (fields.Length == 3 && ValidName(fields[0]) &&
                    int.TryParse(fields[1], out int points) && points > 0 &&
                    fields[2] is "Normal" or "Hard")
                    scores.Add(new ScoreEntry(fields[0], points, Enum.Parse<Difficulty>(fields[2])));
            }
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
        return Top(scores);
    }

    public void Save(ScoreEntry entry)
    {
        if (!ValidName(entry.Name) || entry.Points <= 0 || !Enum.IsDefined(entry.Mode))
            throw new ArgumentException("Неверная запись");
        List<ScoreEntry> scores = Load();
        scores.Add(entry);
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string temp = FilePath + ".tmp";
        File.WriteAllLines(temp, Top(scores).Select(s => $"{s.Name};{s.Points};{s.Mode}"));
        File.Move(temp, FilePath, true);
    }
}
