using Pearl;

void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
}
GameEngine Make(int seed) => new("Маяк", Difficulty.Normal, seed);
GameEngine With(ShellType type) => Enumerable.Range(0,100).Select(Make).First(g => g.Peek()==type);

var g = With(ShellType.Blank);
g.Human.Deal(new GameItem[]{new SpyglassItem(),new AnchorChainItem(),new HarpoonItem()});
g.UseItem(0);
Check(g.Known == ShellType.Blank, "Труба");
g.UseItem(0);
g.UseItem(0);
g.Shoot(true);
Check(g.Current == g.Human && g.Bot.Skip && g.Human.Boost && g.Known==null, "Жемчужина в себя");
g.Shoot(false);
Check(g.Current == g.Human && !g.Bot.Skip, "Цепь");
g = With(ShellType.Blank);
g.Shoot(false);
Check(g.Current == g.Bot && g.Bot.Health==6, "Жемчужина в бота");
g = With(ShellType.Live);
g.Human.Deal(new GameItem[]{new HarpoonItem()});
g.UseItem(0);
g.Shoot(false);
Check(g.Bot.Health==4 && !g.Human.Boost, "Гарпун");
g.Bot.Deal(new GameItem[]{new RumItem(),new RumItem(),new RumItem()});
for(int i=0;i<3;i++) g.UseItem(0);
Check(g.Bot.Health==6 && g.Bot.Items.Count==1, "Ром");
g = Make(10);
for(int i=0;i<6;i++)
{
    g.Human.Deal(new GameItem[]{new OverboardItem()});
    g.UseItem(0);
}
Check(g.Round==2 && g.Human.Items.Count==3 && g.Live+g.Blanks==6 && g.Live is >=1 and <=5, "Перезарядка");
try { for(int i=0;i<7;i++) g.Discard(); throw new Exception("Пустой барабан"); }
catch(EmptyChamberException) {}
Check(!ScoreRepository.ValidName("") && !ScoreRepository.ValidName("a;b") && !ScoreRepository.ValidName(new string('a',17)), "Имя");
string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid()+".txt");
try
{
    var repo = new ScoreRepository(path);
    Check(repo.Load().Count==0,"Нет файла");
    File.WriteAllText(path,"oops\nX;abc;Hard\n");
    foreach(int n in new[]{120,160,110,130,150,140}) repo.Save(new("Маяк",n,Difficulty.Normal));
    Check(new ScoreRepository(path).Load().Select(x=>x.Points).SequenceEqual(new[]{160,150,140,130,120}) && File.ReadAllLines(path).Length==5,"Топ-5");
}
finally { File.Delete(path); }

foreach(Difficulty mode in Enum.GetValues<Difficulty>())
{
    int wins=0;
    for(int seed=0;seed<1000;seed++)
    {
        g = new GameEngine("Маяк",mode,seed);
        bool hard = mode==Difficulty.Hard;
        Check(g.Live+g.Blanks==6 && g.Live is >=1 and <=5 && g.Bot.Items.Count==(hard?3:2) && g.Human.Items.Count==(hard?2:3),"Режим");
        for(int step=0; !g.Over; step++)
        {
            Check(step<500 && g.Live+g.Blanks is >=1 and <=6,"Цикл");
            if(g.Current==g.Bot) g.BotStep();
            else
            {
                var item = g.Human.Items.FirstOrDefault(x=>x.CanUse(g));
                if(item!=null) g.UseItem(g.Human.Items.ToList().IndexOf(item));
                else g.Shoot(g.Live==0 || g.Known==ShellType.Blank);
            }
        }
        Check(g.Score==(g.Bot.Health==0 ? (hard?200:100)+10*g.Human.Health : 0),"Очки");
        if(g.Score>0) wins++;
    }
    Console.WriteLine($"{mode}  {wins}/1000 wins");
}
for (int seed=0; seed<100; seed++)
{
    g = Make(seed);
    g.Human.Deal(new GameItem[] {new RumItem(), new RumItem(), new SpyglassItem()});
    g.Human.ChangeHealth(-2);
    g.UseItem(0);
    Check(g.Human.Health==5 && g.Human.Items[0] is RumItem,"Две копии рома");
    g.UseItem(1);
    g.Human.Boost=true;
    g.Bot.Skip=true;
    var json=g.SaveJson();
    var copy=GameEngine.Restore(json);
    Check(copy.SaveJson()==json && copy.Shoot(false)==g.Shoot(false),"Загрузка и выстрел");
    g.Shoot(false);
    Check(GameEngine.Restore(g.SaveJson()).Current.Name=="Капитан","Очередь бота");
}
g=Make(1);
g.Human.Deal(new GameItem[]{new OverboardItem()});
g.UseItem(0);
Check(!g.LastActionWasShot && g.Live+g.Blanks==5,"Выброс не является выстрелом");
try { GameEngine.Restore("{}"); throw new Exception("Сбой проверки снимка"); }
catch (InvalidDataException) {}
Console.WriteLine("OK");
