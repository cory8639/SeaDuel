using System.Text.Json;

namespace Pearl;

// Храним только состояние матча. Окно и таймеры создаются заново.
public record PlayerState(int Hp, bool Boost, bool Skip, string[] Items)
{
    public static PlayerState From(Player p) =>
        new(p.Health, p.Boost, p.Skip, p.Items.Select(x => x.GetType().Name).ToArray());

    public void Restore(Player p)
    {
        if (Hp is < 1 or > Player.MaxHealth || Items == null || Items.Length > 3)
            throw new InvalidDataException();
        p.ChangeHealth(Hp - p.Health);
        p.Boost = Boost;
        p.Skip = Skip;
        p.Deal(Items.Select(Create));
    }

    private static GameItem Create(string code) => code switch
    {
        nameof(RumItem) => new RumItem(),
        nameof(HarpoonItem) => new HarpoonItem(),
        nameof(SpyglassItem) => new SpyglassItem(),
        nameof(AnchorChainItem) => new AnchorChainItem(),
        nameof(OverboardItem) => new OverboardItem(),
        _ => throw new InvalidDataException()
    };
}

public record SaveState(int Version, string Name, Difficulty Mode, int Round, bool HumanTurn,
    ShellType[] Charges, ShellType? Known, PlayerState Human, PlayerState Bot);

public partial class GameEngine
{
    public string SaveJson()
    {
        if (Over) throw new InvalidOperationException("Партия уже окончена.");
        return JsonSerializer.Serialize(new SaveState(1, Human.Name, Mode, Round, Current == Human,
            chamber.ToArray(), Known, PlayerState.From(Human), PlayerState.From(Bot)));
    }

    public static GameEngine Restore(string json)
    {
        var s = JsonSerializer.Deserialize<SaveState>(json);
        if (s == null || s.Version != 1 || string.IsNullOrWhiteSpace(s.Name) || s.Name.Length > 50 ||
            !Enum.IsDefined(s.Mode) || s.Round < 1 || s.Round == int.MaxValue ||
            s.Human == null || s.Bot == null || s.Charges == null ||
            s.Charges.Length is < 1 or > 6 || s.Charges.Any(x => !Enum.IsDefined(x)) ||
            (s.Known.HasValue && s.Known != s.Charges[0]))
            throw new InvalidDataException();
        return new GameEngine(s);
    }

    // Здесь нельзя вызывать Reload — он затрёт сохранённый порядок.
    private GameEngine(SaveState s)
    {
        random = new Random();
        Human = new Player(s.Name);
        Mode = s.Mode;
        Round = s.Round;
        s.Human.Restore(Human);
        s.Bot.Restore(Bot);
        Current = s.HumanTurn ? Human : Bot;
        chamber.AddRange(s.Charges);
        Known = s.Known;
    }
}
