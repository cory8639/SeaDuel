namespace Pearl;

public partial class GameEngine
{
    private readonly List<ShellType> chamber = new();
    private readonly Random random;
    private int round;

    public int Round
    {
        get => round;
        private set => round = value > 0 ? value : throw new ArgumentOutOfRangeException();
    }

    public Player Human { get; }
    public Player Bot { get; } = new("Капитан");
    public Player Current { get; private set; }
    public Player Other => Current == Human ? Bot : Human;
    public Difficulty Mode { get; }
    public int Live => chamber.Count(x => x == ShellType.Live);
    public int Blanks => chamber.Count - Live;
    public ShellType? Known { get; private set; }
    public bool Over => Human.Health == 0 || Bot.Health == 0;
    public int Score => Bot.Health == 0 ? Human.Health * 10 + (Mode == Difficulty.Hard ? 200 : 100) : 0;

    public bool LastActionWasShot { get; private set; }
    public bool LastTargetWasSelf { get; private set; }
    public int LastShotDamage { get; private set; }
    public bool LastShotWasLive { get; private set; }

    public IReadOnlyList<string> LastPlayerDealtItems { get; private set; } = Array.Empty<string>();
    public bool JustReloaded { get; private set; }

    public void ConsumeReloadFlag() => JustReloaded = false;

    public GameEngine(string name, Difficulty mode, int? seed = null)
    {
        Human = new Player(name);
        Current = Human;
        Mode = mode;
        random = seed.HasValue ? new Random(seed.Value) : new Random();
        Reload();
        JustReloaded = false;
    }

    private void Reload()
    {
        Round++;
        chamber.Clear();
        Known = null;

        // Усиление и цепь действуют до срабатывания, даже между барабанами.

        const int total = 6;
        int live = random.Next(1, total); // 1..5 боевых пуль
        int blanks = total - live;

        for (int i = 0; i < live; i++) chamber.Add(ShellType.Live);
        for (int i = 0; i < blanks; i++) chamber.Add(ShellType.Blank);

        ShellType[] shuffled = chamber.ToArray();
        random.Shuffle(shuffled);
        chamber.Clear();
        chamber.AddRange(shuffled);

        bool hard = Mode == Difficulty.Hard;
        var dealt = Draw(hard ? 2 : 3).ToList();
        LastPlayerDealtItems = dealt.Select(x => x.Name).ToList();
        Human.Deal(dealt);
        Bot.Deal(Draw(hard ? 3 : 2));
        JustReloaded = true;
    }

    private IEnumerable<GameItem> Draw(int count)
    {
        var hand = new List<GameItem>();

        for (int i = 0; i < count; i++)
        {
            GameItem item = random.Next(5) switch
            {
                0 => new RumItem(),
                1 => new SpyglassItem(),
                2 => new HarpoonItem(),
                3 => new AnchorChainItem(),
                _ => new OverboardItem()
            };

            hand.Add(item);
        }

        return hand;
    }

    internal ShellType Peek()
    {
        if (chamber.Count == 0) throw new EmptyChamberException();
        return chamber[0];
    }

    private ShellType Take()
    {
        ShellType shell = Peek();
        chamber.RemoveAt(0);
        Known = null;
        return shell;
    }

    public static string Describe(ShellType shell) => shell == ShellType.Live ? "пуля" : "жемчужина";

    internal string Inspect()
    {
        Known = Peek();
        return Current == Human ? "труба → " + Describe(Known.Value) : "смотрит в трубу";
    }

    internal string Discard() => "за борт → " + Describe(Take());

    private string Finish(string message)
    {
        if (!Over && chamber.Count == 0)
        {
            Reload();
            message += $" • Новый барабан №{Round}";
        }
        return message;
    }

    public string UseItem(int index)
    {
        if (Over || index < 0 || index >= Current.Items.Count) return "Предмет недоступен.";
        LastActionWasShot = false;
        GameItem item = Current.Items[index];
        if (!item.CanUse(this)) return item.Hint;
        string result = item.Apply(this);
        Current.Spend(index);
        return Finish(Current.Name + " • " + result);
    }

    public string Shoot(bool self)
    {
        if (Over) return "Партия окончена.";
        Player target = self ? Current : Other;
        ShellType shell = Take();
        LastActionWasShot = true;
        LastTargetWasSelf = self;
        LastShotWasLive = shell == ShellType.Live;
        LastShotDamage = 0;

        string result = $"{Current.Name} → {(self ? "себя" : target.Name)} • {Describe(shell)}";
        if (LastShotWasLive)
        {
            int damage = Current.Boost ? 2 : 1;
            LastShotDamage = damage;
            target.ChangeHealth(-damage);
            result += $" −{damage} HP";
            Current.Boost = false;
        }

        bool keepTurn = self && shell == ShellType.Blank;
        if (!Over && !keepTurn)
        {
            if (Other.Skip)
            {
                result += $" • {Other.Name} пропускает ход";
                Other.Skip = false;
            }
            else
            {
                Current = Other;
            }
        }
        return Finish(result);
    }

    public string BotStep()
    {
        if (Over || Current != Bot) return "Ход недоступен.";

        if (Mode == Difficulty.Normal && Live == 0 && Blanks > 0)
        {
            bool self = random.Next(100) < 25;
            return Shoot(self);
        }

        bool hard = Mode == Difficulty.Hard;
        for (int i = 0; i < Bot.Items.Count; i++)
        {
            GameItem item = Bot.Items[i];
            if (!item.CanUse(this)) continue;
            if (item is OverboardItem && (hard || Known != null || Blanks <= Live)) continue;
            if (item is SpyglassItem && (Live == 0 || Blanks == 0)) continue;
            if (item is AnchorChainItem && (Known == ShellType.Blank || Live == 0 || Human.Skip)) continue;
            return UseItem(i);
        }

        bool selfShot = Known == ShellType.Blank ||
            (Known == null && (Live == 0 || (hard && Blanks > 2 * Live)));
        return Shoot(selfShot);
    }
}
