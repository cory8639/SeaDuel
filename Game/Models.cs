namespace Pearl;

public enum ShellType { Live, Blank }
public enum Difficulty { Normal, Hard }

public class EmptyChamberException : Exception
{
    public EmptyChamberException() : base("Барабан пуст.") { }
}

public class Player
{
    public const int MaxHealth = 6;
    private int health;
    private readonly List<GameItem> items = new();
    public string Name { get; }
    public int Health
    {
        get => health;
        private set => health = Math.Clamp(value, 0, MaxHealth);
    }
    public IReadOnlyList<GameItem> Items => items.AsReadOnly();
    public bool Skip { get; internal set; }
    public bool Boost { get; internal set; }
    public Player(string name)
    {
        Name = name;
        Health = MaxHealth;
    }
    internal void ChangeHealth(int amount) => Health += amount;
    internal void Deal(IEnumerable<GameItem> hand)
    {
        items.Clear();
        items.AddRange(hand);
    }
    internal void Spend(int index) => items.RemoveAt(index);
}

public abstract class GameItem
{
    public abstract string Name { get; }
    public abstract string Hint { get; }
    public virtual bool CanUse(GameEngine game) => true;
    internal abstract string Apply(GameEngine game);
}

public class SpyglassItem : GameItem
{
    public override string Name => "Подзорная труба";
    public override string Hint => "Узнать ближайший заряд";
    public override bool CanUse(GameEngine game) => game.Known == null;
    internal override string Apply(GameEngine game) => game.Inspect();
}

public class HarpoonItem : GameItem
{
    public override string Name => "Гарпун";
    public override string Hint => "Ваша следующая боевая пуля нанесёт 2 урона";
    public override bool CanUse(GameEngine game) => !game.Current.Boost;
    internal override string Apply(GameEngine game)
    {
        game.Current.Boost = true;
        return "гарпун заряжен";
    }
}

public class RumItem : GameItem
{
    public override string Name => "Ром";
    public override string Hint => "Вернуть 1 HP, максимум 6";
    public override bool CanUse(GameEngine game) => game.Current.Health < Player.MaxHealth;
    internal override string Apply(GameEngine game)
    {
        game.Current.ChangeHealth(1);
        return "ром, +1 HP";
    }
}

public class AnchorChainItem : GameItem
{
    public override string Name => "Якорная цепь";
    public override string Hint => "Противник пропустит один ход";
    public override bool CanUse(GameEngine game) => !game.Other.Skip;
    internal override string Apply(GameEngine game)
    {
        game.Other.Skip = true;
        return "цепь, противник пропустит ход";
    }
}

public class OverboardItem : GameItem
{
    public override string Name => "Выброс за борт";
    public override string Hint => "Убрать ближайший заряд без выстрела";
    internal override string Apply(GameEngine game) => game.Discard();
}
