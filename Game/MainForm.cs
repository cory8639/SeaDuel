using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using MySqlConnector;

namespace Pearl;

public class MainForm : Form
{
    private readonly Color mint = Color.FromArgb(138, 240, 226);
    private readonly Color hairPink = Color.FromArgb(255, 165, 212);
    private readonly Color deepPlum = Color.FromArgb(58, 49, 92);
    private readonly Color abyssTop = Color.FromArgb(26, 21, 50);
    private readonly Color abyssBot = Color.FromArgb(14, 11, 28);
    private readonly Color darkInk = Color.FromArgb(17, 14, 34);

    private int? currentUserId;
    private string? currentUserName;
    private long? currentSessionId;
    private bool sessionClosed = true;
    private bool hasSave;
    private bool Profile => currentUserId.HasValue;
    private readonly Dictionary<string,string> lastLine = new();

    private PrivateFontCollection? customFonts;
    private readonly Font uiFontSmall;
    private readonly Font uiFontBody;
    private readonly Font uiFontBtn;
    private readonly Font uiFontTitle;
    private readonly Font uiFontEnd;

    private readonly DoubleBufferedPanel stage = new() { Dock = DockStyle.Fill };
    private readonly Panel hudTop = new() { Height = 46, Dock = DockStyle.Top, BackColor = Color.FromArgb(17, 14, 34) };
    private readonly Label hudLabel = new() { Dock = DockStyle.Fill, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 0, 0), AutoEllipsis = true };
    private readonly PixelButton hudMenuBtn;

    private readonly DoubleBufferedPanel dialogBox = new() { Height = 192, BackColor = Color.FromArgb(18, 15, 34), Cursor = Cursors.Hand };
    private readonly Label speakerLabel = new() { Left = 28, Top = 10, Width = 360, Height = 24, ForeColor = Color.FromArgb(138, 240, 226) };
    private readonly Label dialogText = new() { Left = 28, Top = 36, Height = 78, ForeColor = Color.FromArgb(255, 165, 212) };
    private readonly Panel actionsBar = new() { Left = 24, Top = 122, Height = 56, BackColor = Color.Transparent };
    private readonly ToolTip itemTooltip = new() { InitialDelay = 120, ReshowDelay = 80, AutoPopDelay = 8000 };

    private readonly Panel menuOverlay = new() { Dock = DockStyle.Fill, BackColor = Color.FromArgb(16, 13, 30) };
    private readonly DoubleBufferedPanel menuCard = new() { Size = new Size(396, 512), BackColor = Color.FromArgb(16, 13, 30) };

    private readonly DoubleBufferedPanel endOverlay = new() { Dock = DockStyle.Fill, Visible = false, BackColor = Color.FromArgb(10, 8, 18) };
    private readonly Label endTitle = new() { ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
    private readonly Label endSubtitle = new() { ForeColor = Color.FromArgb(138, 240, 226), TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
    private readonly PixelButton endBtn;

    private readonly System.Windows.Forms.Timer typewriterTimer = new() { Interval = 16 };
    private readonly System.Windows.Forms.Timer shakeTimer = new() { Interval = 26 };
    private readonly System.Windows.Forms.Timer gunTimer = new() { Interval = 16 };
    private readonly System.Windows.Forms.Timer fadeTimer = new() { Interval = 26 };
    private readonly System.Windows.Forms.Timer botTimer = new();

    private readonly Image? bgImg, capIdle, capScared, capGun, capWait, capAimSelf, capAimPlayer, gunTable;
    private readonly Dictionary<Image, float> capOffsetY = new();
    private readonly Dictionary<Image, float> capScale = new();
    private Image? currentCapImg, nextCapImg;
    private float capAlpha = 1f;
    private bool alignDebug;

    private string fullDialog = "";
    private int dialogIndex;
    private Action? onDialogDone;

    private readonly Queue<string> introQueue = new();
    private Action? onIntroFinished;
    private bool inIntro;
    private int matchSession;

    private int shakeTicks;
    private int shakeOffsetX, shakeOffsetY;

    private float gunCurrentY, gunTargetY;
    private bool gunInitialized;
    private bool gunVisibleOnTable;
    private Action? onGunArrived;

    private bool busy;
    private bool botRunning;
    private bool inventoryMode;

    private GameEngine game = null!;
    private string nickname = "Игрок";

    private readonly Dictionary<string, Queue<string>> shuffledPools = new();

    private static readonly string[] BotToYouPool =
    [
        "Твоя очередь тонуть.",
        "Посмотрим, крепкие ли рёбра.",
        "Не моргай !!",
        "Думаешь, там холостой?",
        "Сделаем дыру побольше.",
        "Рискнём твоей шкурой."
    ];

    private static readonly string[] BotToSelfPool =
    [
        "Ладно, проверю удачу.",
        "Если пусто — не скучай.",
        "Холодный металл не врёт.",
        "так уж и быть.",
        "Сыграем на нервах."
    ];

    private static readonly string[] BotItemPool =
    [
        "У меня есть кое-что.",
        "Не всё здесь решает барабан.",
        "Маленькая хитрость.",
        "Поможет удержаться на плаву..."
    ];

    private static readonly string[] ReactPlayerHitPool =
    [
        "Больно... Но я ещё стою.",
        "Мимо кассы всё равно не уйдёшь.",
        "Кровь на палубе — дурной знак.",
        "Запомнила."
    ];

    private static readonly string[] ReactPlayerBlankPool =
    [
        "Пусто. Рука дрогнула?",
        "Жемчужина. Скучно.",
        "В этот раз повезло."
    ];

    private static readonly string[] TurnBackPool =
    [
        "Бери.",
        "Снова ты.",
        "Не засыпай.",
        "Твой ход."
    ];

    public MainForm()
    {
        var family = LoadPixelFontFamily();
        uiFontSmall = new Font(family, 10.5f, FontStyle.Bold);
        uiFontBody = new Font(family, 15.5f, FontStyle.Bold);
        uiFontBtn = new Font(family, 12f, FontStyle.Bold);
        uiFontTitle = new Font(family, 28f, FontStyle.Bold);
        uiFontEnd = new Font(family, 36f, FontStyle.Bold);

        hudLabel.Font = uiFontSmall;
        speakerLabel.Font = uiFontSmall;
        dialogText.Font = uiFontBody;
        endTitle.Font = uiFontEnd;
        endSubtitle.Font = uiFontBody;

        hudMenuBtn = new PixelButton
        {
            Text = "В МЕНЮ",
            Width = 116,
            Dock = DockStyle.Right,
            FillColor = Color.FromArgb(46, 38, 76),
            BorderColor = mint,
            ForeColor = Color.White,
            Font = uiFontSmall
        };

        endBtn = new PixelButton
        {
            Text = "В ГЛАВНОЕ МЕНЮ",
            Width = 280,
            Height = 54,
            FillColor = mint,
            BorderColor = Color.White,
            ForeColor = darkInk,
            Font = uiFontBtn
        };

        Text = "Sea Duel v0.8";
        var work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 800);
        int targetW = Math.Min(1160, Math.Max(920, work.Width - 70));
        int targetH = Math.Min(740, Math.Max(620, work.Height - 70));
        MinimumSize = new Size(880, 600);
        ClientSize = new Size(targetW, targetH);
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;

        bgImg = LoadArt("bg.png", trimEmpty: false);
        capIdle = LoadCaptainSprite("cap_idle.png");
        capScared = LoadCaptainSprite("cap_scared.png");
        capGun = LoadCaptainSprite("cap_gun.png");
        capWait = LoadCaptainSprite("cap_wait.png");
        capAimSelf = LoadCaptainSprite("cap_aim_self.png");
        capAimPlayer = LoadCaptainSprite("cap_aim_player.png");
        gunTable = LoadArt("gun_table.png", trimEmpty: true);

        if (capIdle != null) { capOffsetY[capIdle] = 0.000f; capScale[capIdle] = 1.00f; }
        if (capWait != null) { capOffsetY[capWait] = 0.042f; capScale[capWait] = 1.00f; }
        if (capScared != null) { capOffsetY[capScared] = 0.001f; capScale[capScared] = 1.00f; }
        if (capGun != null) { capOffsetY[capGun] = -0.002f; capScale[capGun] = 1.06f; }
        if (capAimSelf != null) { capOffsetY[capAimSelf] = 0.000f; capScale[capAimSelf] = 1.00f; }
        if (capAimPlayer != null) { capOffsetY[capAimPlayer] = 0.001f; capScale[capAimPlayer] = 1.00f; }

        currentCapImg = capIdle;

        hudTop.Paint += (_, e) =>
        {
            ConfigurePixelGraphics(e.Graphics);
            e.Graphics.Clear(Color.FromArgb(18, 14, 34));
            using var line = new SolidBrush(mint);
            e.Graphics.FillRectangle(line, 0, hudTop.Height - 3, hudTop.Width, 3);
        };
        hudMenuBtn.Margin = new Padding(8, 7, 10, 7);
        hudMenuBtn.Click += (_, _) =>
        {
            if (LeaveMatch()) ShowHome();
        };
        hudTop.Controls.Add(hudLabel);
        hudTop.Controls.Add(hudMenuBtn);

        dialogBox.Paint += (_, e) =>
        {
            DrawPixelFrame(e.Graphics, new Rectangle(0, 0, dialogBox.Width, dialogBox.Height),
                Color.FromArgb(22, 18, 42), mint, hairPink, notch: 5);

            using var bar = new SolidBrush(hairPink);
            e.Graphics.FillRectangle(bar, 10, 14, 5, dialogBox.Height - 28);

            using var sep = new SolidBrush(Color.FromArgb(110, 138, 240, 226));
            e.Graphics.FillRectangle(sep, 24, 114, dialogBox.Width - 48, 3);
        };
        dialogBox.Click += (_, _) => OnDialogClicked();
        dialogText.Click += (_, _) => OnDialogClicked();
        speakerLabel.Click += (_, _) => OnDialogClicked();
        dialogBox.Controls.AddRange(new Control[] { speakerLabel, dialogText, actionsBar });

        menuCard.Paint += (_, e) =>
        {
            DrawPixelFrame(e.Graphics, new Rectangle(0, 0, menuCard.Width, menuCard.Height),
                Color.FromArgb(26, 21, 48), hairPink, mint, notch: 6);
        };
        menuOverlay.Controls.Add(menuCard);

        endOverlay.Paint += (_, e) =>
        {
            var cardRect = new Rectangle(
                Math.Max(24, endOverlay.Width / 2 - 294),
                Math.Max(24, endOverlay.Height / 2 - 154),
                Math.Min(588, endOverlay.Width - 48),
                300);
            bool won = game != null && game.Score > 0;
            DrawPixelFrame(e.Graphics, cardRect, Color.FromArgb(20, 16, 38),
                won ? mint : hairPink, won ? hairPink : mint, notch: 6);
        };
        endBtn.Click += (_, _) => { StopTimers(); endOverlay.Visible = false; ShowHome(); };
        endOverlay.Controls.AddRange(new Control[] { endTitle, endSubtitle, endBtn });

        stage.Controls.AddRange(new Control[] { menuOverlay, endOverlay, hudTop, dialogBox });
        Controls.Add(stage);

        stage.Paint += OnStagePaint;
        Resize += (_, _) => LayoutScene();
        LayoutScene();

        typewriterTimer.Tick += (_, _) =>
        {
            if (dialogIndex < fullDialog.Length)
                dialogText.Text = fullDialog[..++dialogIndex];
            else
            {
                typewriterTimer.Stop();
                onDialogDone?.Invoke();
            }
        };

        shakeTimer.Tick += (_, _) =>
        {
            if (--shakeTicks <= 0)
            {
                shakeTimer.Stop();
                shakeOffsetX = 0;
                shakeOffsetY = 0;
                stage.Invalidate();
                return;
            }
            shakeOffsetX = Random.Shared.Next(-14, 15);
            shakeOffsetY = Random.Shared.Next(-10, 11);
            stage.Invalidate();
        };

        gunTimer.Tick += (_, _) =>
        {
            gunCurrentY += (gunTargetY - gunCurrentY) * 0.18f;
            if (Math.Abs(gunTargetY - gunCurrentY) < 1.5f)
            {
                gunCurrentY = gunTargetY;
                gunTimer.Stop();
                var cb = onGunArrived;
                onGunArrived = null;
                cb?.Invoke();
            }
            stage.Invalidate();
        };

        fadeTimer.Tick += (_, _) =>
        {
            capAlpha += 0.22f;
            if (capAlpha >= 1f)
            {
                capAlpha = 1f;
                currentCapImg = nextCapImg ?? currentCapImg;
                fadeTimer.Stop();
            }
            stage.Invalidate();
        };

        botTimer.Tick += (_, _) =>
        {
            botTimer.Stop();
            if (!botRunning) _ = RunBotTurnAsync();
        };

        FormClosing += (_, e) => e.Cancel = !LeaveMatch();

        FormClosed += (_, _) =>
        {
            StopTimers();
            itemTooltip.Dispose();
            uiFontSmall.Dispose();
            uiFontBody.Dispose();
            uiFontBtn.Dispose();
            uiFontTitle.Dispose();
            uiFontEnd.Dispose();
            customFonts?.Dispose();
            bgImg?.Dispose();
            capIdle?.Dispose();
            capScared?.Dispose();
            capGun?.Dispose();
            capWait?.Dispose();
            capAimSelf?.Dispose();
            capAimPlayer?.Dispose();
            gunTable?.Dispose();
        };

        Shown += (_, _) => OpenAuthDialog();
    }

    private void OpenAuthDialog()
    {
        if (!Database.TestConnection())
        {
            using var setup = new ConnectionForm();
            if (setup.ShowDialog(this) != DialogResult.OK)
            {
                if (!Profile) Close();
                return;
            }
        }
        using var auth = new AuthForm();
        if (auth.ShowDialog(this) == DialogResult.OK && auth.UserId is > 0 && auth.Username != null)
        {
            currentUserId = auth.UserId;
            currentUserName = nickname = auth.Username;
        }
        if (Profile) ShowHome();
        else Close();
    }

    private static bool StorageError(Exception e) => e is MySqlException or IOException
        or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException;

    private void StorageWarning(Exception e)
    {
        string reason = e is MySqlException sql
            ? $"Ошибка MySQL №{sql.Number}. Проверьте сервер и выполните Game/db.sql."
            : "Не удалось прочитать или записать данные игры. Проверьте файл и доступ к папке.";
        MessageBox.Show(this, reason, "Sea Duel");
    }

    private void CompleteMatch()
    {
        if (sessionClosed) return;
        if (currentSessionId is long id && currentUserId is int uid)
            Database.EndSession(id, uid, game.Score, game.Score > 0 ? "win" : "lose");
        else throw new InvalidDataException();
        sessionClosed = true;
        currentSessionId = null;
    }

    // Движок выполняет действие целиком до ожидания анимации.
    private bool LeaveMatch()
    {
        if (sessionClosed || game == null) return true;
        StopTimers();
        while (true)
        {
            try
            {
                if (game.Over) CompleteMatch();
                else if (currentSessionId is long id && currentUserId is int uid)
                    Database.SaveGame(uid, id, game);
                else throw new InvalidDataException();
                break;
            }
            catch (Exception e) when (StorageError(e))
            {
                if (MessageBox.Show(this, "Запись не удалась. Повторить? «Нет» — выйти без последних изменений.",
                    "Сохранение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.No) break;
            }
        }
        sessionClosed = true;
        currentSessionId = null;
        return true;
    }

    private void ContinueMatch()
    {
        try
        {
            if (currentUserId is int uid)
            {
                var row = Database.LoadGame(uid);
                if (row == null) { ShowHome(); return; }
                game = GameEngine.Restore(row.Value.Json);
                currentSessionId = row.Value.Id;
            }
            else return;
        }
        catch (Exception e) when (StorageError(e)) { StorageWarning(e); return; }
        StopTimers();
        nickname = game.Human.Name;
        sessionClosed = inventoryMode = busy = false;
        menuOverlay.Visible = endOverlay.Visible = false;
        hudTop.Visible = dialogBox.Visible = true;
        LayoutScene();
        UpdateHud();
        bool bot = game.Current == game.Bot;
        SetCaptainSprite(bot ? capGun : capWait, false);
        actionsBar.Controls.Clear();
        speakerLabel.Text = "ПАРТИЯ ВОССТАНОВЛЕНА";
        dialogText.Text = bot ? "Ход капитана." : "Ваш ход.";
        if (bot) { botTimer.Interval = 700; botTimer.Start(); }
        else RenderPlayerActions();
    }

    private FontFamily LoadPixelFontFamily()
    {
        try
        {
            string fontPath = Path.Combine(AppContext.BaseDirectory, "Assets", "pixel.ttf");
            if (File.Exists(fontPath))
            {
                customFonts = new PrivateFontCollection();
                customFonts.AddFontFile(fontPath);
                if (customFonts.Families.Length > 0)
                    return customFonts.Families[0];
            }
        }
        catch { }

        return new FontFamily("Consolas");
    }

    private static void ConfigurePixelGraphics(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.None;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
    }

    private static void DrawPixelFrame(Graphics g, Rectangle rect, Color fill, Color outerBorder, Color innerBorder, int notch = 4)
    {
        ConfigurePixelGraphics(g);
        if (rect.Width <= notch * 2 || rect.Height <= notch * 2) return;

        Point[] outer =
        [
            new(rect.Left + notch, rect.Top),
            new(rect.Right - notch - 1, rect.Top),
            new(rect.Right - 1, rect.Top + notch),
            new(rect.Right - 1, rect.Bottom - notch - 1),
            new(rect.Right - notch - 1, rect.Bottom - 1),
            new(rect.Left + notch, rect.Bottom - 1),
            new(rect.Left, rect.Bottom - notch - 1),
            new(rect.Left, rect.Top + notch)
        ];

        using var fillBrush = new SolidBrush(fill);
        g.FillPolygon(fillBrush, outer);

        using var dotBrush = new SolidBrush(Color.FromArgb(20, 255, 255, 255));
        for (int y = rect.Top + notch + 4; y < rect.Bottom - notch - 4; y += 8)
        {
            for (int x = rect.Left + notch + 6; x < rect.Right - notch - 6; x += 12)
            {
                if (((x + y) / 4) % 3 == 0)
                    g.FillRectangle(dotBrush, x, y, 2, 2);
            }
        }

        using var outerPen = new Pen(outerBorder, 3);
        g.DrawPolygon(outerPen, outer);

        var innerRect = new Rectangle(rect.Left + 6, rect.Top + 6, rect.Width - 12, rect.Height - 12);
        if (innerRect.Width > 8 && innerRect.Height > 8)
        {
            using var innerPen = new Pen(Color.FromArgb(120, innerBorder), 1);
            g.DrawRectangle(innerPen, innerRect);
        }
    }

    private PixelButton MakeActionButton(string text, Color fill, Color border, Color fg, Action onClick, string? tooltip = null)
    {
        var b = new PixelButton
        {
            Text = text,
            Height = 48,
            FillColor = fill,
            BorderColor = border,
            ForeColor = fg,
            Font = uiFontBtn
        };
        b.Click += (_, _) => onClick();
        if (!string.IsNullOrWhiteSpace(tooltip))
            itemTooltip.SetToolTip(b, tooltip);
        return b;
    }

    private void LayoutActionsBar()
    {
        var buttons = actionsBar.Controls.OfType<Control>().ToList();
        if (buttons.Count == 0) return;

        const int gap = 14;
        int availW = Math.Max(200, actionsBar.Width);
        int totalGap = gap * (buttons.Count - 1);
        int btnW = Math.Max(110, (availW - totalGap) / buttons.Count);
        int usedW = btnW * buttons.Count + totalGap;
        int startX = Math.Max(0, (availW - usedW) / 2);

        for (int i = 0; i < buttons.Count; i++)
        {
            buttons[i].SetBounds(startX + i * (btnW + gap), 4, btnW, 48);
        }
    }

    private string NextShuffled(string key, string[] source)
    {
        if (!shuffledPools.TryGetValue(key, out var queue) || queue.Count == 0)
        {
            var copy = source.ToList();
            for (int i = copy.Count - 1; i > 0; i--)
            {
                int j = Random.Shared.Next(i + 1);
                (copy[i], copy[j]) = (copy[j], copy[i]);
            }
            if (lastLine.TryGetValue(key, out var previous) && copy[0] == previous)
            {
                int other = copy.FindIndex(x => x != previous);
                if (other > 0) (copy[0], copy[other]) = (copy[other], copy[0]);
            }
            queue = new Queue<string>(copy);
            shuffledPools[key] = queue;
        }
        return lastLine[key] = queue.Dequeue();
    }

    private static string DescribeItem(string itemName)
    {
        string n = itemName.ToLowerInvariant();
        if (n.Contains("труб")) return "Подзорная труба: показывает следующий заряд в барабане.";
        if (n.Contains("гарпун")) return "Гарпун: следующая пуля наносит 2 урона вместо 1.";
        if (n.Contains("ром")) return "Ром: лечит +1 HP (максимум 6).";
        if (n.Contains("цеп")) return "Якорная цепь: капитан пропускает следующий ход.";
        if (n.Contains("борт")) return "Выброс за борт: сбрасывает текущий заряд из начала барабана.";
        return $"{itemName}: предмет.";
    }

    private static string CleanActionText(string raw, bool isPlayer)
    {
        string core = raw.Split(" • Новый барабан")[0].Split(" • ").Last();

        if (core.Contains("труб", StringComparison.OrdinalIgnoreCase))
        {
            string shell = core.Contains("пул", StringComparison.OrdinalIgnoreCase) ? "Пуля" : "Жемчужина";
            return isPlayer ? $"Вы смотрите в трубу: {shell}." : "Капитан смотрит в трубу.";
        }
        if (core.Contains("гарпун", StringComparison.OrdinalIgnoreCase))
            return isPlayer ? "Вы заряжаете гарпун — следующий урон ×2." : "Капитан заряжает гарпун.";
        if (core.Contains("ром", StringComparison.OrdinalIgnoreCase))
            return isPlayer ? "Вы выпиваете ром (+1 HP)." : "Капитан пьёт ром (+1 HP).";
        if (core.Contains("цеп", StringComparison.OrdinalIgnoreCase))
            return isPlayer ? "Вы сковываете капитана цепью." : "Капитан сковывает вас цепью.";
        if (core.Contains("борт", StringComparison.OrdinalIgnoreCase))
        {
            string shell = core.Contains("пул", StringComparison.OrdinalIgnoreCase) ? "пуля" : "жемчужина";
            return isPlayer ? $"Выбросили текущий заряд за борт ({shell})." : $"Капитан выбросил заряд за борт ({shell}).";
        }
        return core;
    }

    private string FormatShotOutcome(string raw)
    {
        if (!game.LastShotWasLive) return "Жемчужина.";
        int dmg = Math.Max(1, game.LastShotDamage);
        return $"Пуля. −{dmg} HP";
    }

    private string SpriteName(Image? i) =>
        i == capIdle ? "idle"
        : i == capScared ? "scared"
        : i == capWait ? "wait"
        : i == capGun ? "gun"
        : i == capAimSelf ? "aim_self"
        : i == capAimPlayer ? "aim_player"
        : "?";

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F2)
        {
            alignDebug = !alignDebug;
            Text = alignDebug
                ? $"Sea Duel [ALIGN: {SpriteName(currentCapImg)} y={GetOffsetFrac(currentCapImg):0.000}f s={GetScaleFrac(currentCapImg):0.00}f]"
                : "Sea Duel v0.8";
            return true;
        }

        if (alignDebug && ActiveControl is not TextBox && currentCapImg != null)
        {
            Image target = nextCapImg != null && fadeTimer.Enabled ? nextCapImg : currentCapImg;

            if (keyData == Keys.Up || keyData == Keys.Down)
            {
                float step = keyData == Keys.Down ? 0.002f : -0.002f;
                capOffsetY[target] = GetOffsetFrac(target) + step;
                Text = $"[ALIGN] {SpriteName(target)} y={capOffsetY[target]:0.000}f s={GetScaleFrac(target):0.00}f";
                stage.Invalidate();
                return true;
            }
            if (keyData == Keys.Oemplus || keyData == Keys.Add || keyData == Keys.OemMinus || keyData == Keys.Subtract)
            {
                float step = (keyData == Keys.Oemplus || keyData == Keys.Add) ? 0.02f : -0.02f;
                capScale[target] = Math.Clamp(GetScaleFrac(target) + step, 0.50f, 1.50f);
                Text = $"[ALIGN] {SpriteName(target)} y={capOffsetY[target]:0.000}f s={GetScaleFrac(target):0.00}f";
                stage.Invalidate();
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private float GetOffsetFrac(Image? img) =>
        img != null && capOffsetY.TryGetValue(img, out float o) ? o : 0f;

    private float GetScaleFrac(Image? img) =>
        img != null && capScale.TryGetValue(img, out float s) ? s : 1f;

    private int GetOffsetFor(Image? img, int sceneH) =>
        (int)Math.Round(sceneH * GetOffsetFrac(img));

    private void StopTimers()
    {
        matchSession++;
        botRunning = false;
        typewriterTimer.Stop();
        shakeTimer.Stop();
        gunTimer.Stop();
        fadeTimer.Stop();
        botTimer.Stop();
        onGunArrived = null;
        onDialogDone = null;
        inIntro = false;
        introQueue.Clear();
        shakeOffsetX = 0;
        shakeOffsetY = 0;
    }

    private static Image? LoadArt(string file, bool trimEmpty)
    {
        try
        {
            string p = Path.Combine(AppContext.BaseDirectory, "Assets", file);
            if (!File.Exists(p)) return null;
            using var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var ms = new MemoryStream();
            fs.CopyTo(ms);
            ms.Position = 0;
            using var raw = Image.FromStream(ms);
            var bmp = new Bitmap(raw);
            if (!trimEmpty) return bmp;

            var cropped = TrimEmptyBounds(bmp);
            bmp.Dispose();
            return cropped;
        }
        catch { return null; }
    }

    private static Bitmap? LoadCaptainSprite(string file)
    {
        using var trimmed = LoadArt(file, trimEmpty: true) as Bitmap;
        if (trimmed == null) return null;

        const int canvasW = 720;
        const int canvasH = 620;
        var canvas = new Bitmap(canvasW, canvasH, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(canvas);
        ConfigurePixelGraphics(g);
        g.Clear(Color.Transparent);

        float scale = Math.Min((canvasW - 40f) / trimmed.Width, (canvasH - 36f) / trimmed.Height);
        int drawW = Math.Max(1, (int)(trimmed.Width * scale));
        int drawH = Math.Max(1, (int)(trimmed.Height * scale));
        int x = (canvasW - drawW) / 2;
        int y = canvasH - drawH - 12;

        g.DrawImage(trimmed, new Rectangle(x, y, drawW, drawH));
        return canvas;
    }

    private static Bitmap TrimEmptyBounds(Bitmap src)
    {
        int w = src.Width;
        int h = src.Height;
        int minX = w, minY = h, maxX = -1, maxY = -1;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = src.GetPixel(x, y);
                bool isEmpty = c.A < 12 || (c.R > 248 && c.G > 248 && c.B > 248 && c.A < 250);
                if (!isEmpty)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
        }

        if (maxX < minX || maxY < minY)
            return new Bitmap(src);

        int pad = 6;
        minX = Math.Max(0, minX - pad);
        minY = Math.Max(0, minY - pad);
        maxX = Math.Min(w - 1, maxX + pad);
        maxY = Math.Min(h - 1, maxY + pad);

        var rect = new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
        return src.Clone(rect, PixelFormat.Format32bppArgb);
    }

    private (int topReserve, int sceneH, int gunMinY, int gunCenterY, int gunMaxY) GetSceneMetrics(int w, int h)
    {
        int topReserve = hudTop.Visible ? hudTop.Height : 0;
        int bottomReserve = dialogBox.Visible ? dialogBox.Height + 16 : 0;
        int sceneH = Math.Max(280, h - topReserve - bottomReserve);

        int gunH = Math.Max(110, (int)(sceneH * 0.24f));
        int gunMinY = topReserve + (int)(sceneH * 0.49f);
        int gunCenterY = topReserve + (int)(sceneH * 0.62f);
        int gunMaxY = Math.Max(gunCenterY, topReserve + sceneH - gunH - 4);
        return (topReserve, sceneH, gunMinY, gunCenterY, gunMaxY);
    }

    private void LayoutScene()
    {
        int w = stage.ClientSize.Width;
        int h = stage.ClientSize.Height;
        if (w <= 0 || h <= 0) return;

        int dlgW = Math.Min(w - 36, 1040);
        int dlgX = (w - dlgW) / 2;
        int dlgY = h - dialogBox.Height - 10;
        dialogBox.SetBounds(dlgX, dlgY, dlgW, dialogBox.Height);
        dialogText.Width = Math.Max(280, dlgW - 56);
        actionsBar.SetBounds(24, 124, Math.Max(280, dlgW - 48), 56);
        LayoutActionsBar();

        var (_, _, _, gunCenterY, _) = GetSceneMetrics(w, h);
        if (!gunInitialized)
        {
            gunCurrentY = gunCenterY;
            gunTargetY = gunCenterY;
            gunInitialized = true;
        }

        endTitle.SetBounds(60, h / 2 - 126, w - 120, 72);
        endSubtitle.SetBounds(60, h / 2 - 44, w - 120, 52);
        endBtn.Location = new Point((w - endBtn.Width) / 2, h / 2 + 36);

        menuCard.Location = new Point((w - menuCard.Width) / 2, (h - menuCard.Height) / 2);

        stage.Invalidate();
    }

    private void OnStagePaint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        ConfigurePixelGraphics(g);
        int w = stage.ClientSize.Width;
        int h = stage.ClientSize.Height;
        if (w <= 0 || h <= 0) return;

        g.Clear(darkInk);

        var (topReserve, sceneH, _, _, _) = GetSceneMetrics(w, h);

        if (bgImg != null)
        {
            var bgRect = new Rectangle(shakeOffsetX - 10, topReserve + shakeOffsetY - 6, w + 20, sceneH + 16);
            g.DrawImage(bgImg, bgRect);
        }

        if (currentCapImg != null)
        {
            float sc = GetScaleFrac(currentCapImg);
            int capAreaW = (int)(w * 0.60f * sc);
            int capAreaH = (int)(sceneH * 0.74f * sc);
            int curOffset = GetOffsetFor(currentCapImg, sceneH);
            var curBounds = new Rectangle(
                (w - capAreaW) / 2 + shakeOffsetX / 2,
                topReserve + (int)(sceneH * 0.02f) + curOffset + shakeOffsetY / 2,
                capAreaW,
                capAreaH);

            DrawFittedImage(g, currentCapImg, curBounds, alignBottom: true, alpha: 1f);

            if (nextCapImg != null && nextCapImg != currentCapImg && capAlpha < 1f)
            {
                float nextSc = GetScaleFrac(nextCapImg);
                int nextAreaW = (int)(w * 0.60f * nextSc);
                int nextAreaH = (int)(sceneH * 0.74f * nextSc);
                int nextOffset = GetOffsetFor(nextCapImg, sceneH);
                var nextBounds = new Rectangle(
                    (w - nextAreaW) / 2 + shakeOffsetX / 2,
                    topReserve + (int)(sceneH * 0.02f) + nextOffset + shakeOffsetY / 2,
                    nextAreaW,
                    nextAreaH);
                DrawFittedImage(g, nextCapImg, nextBounds, alignBottom: true, alpha: capAlpha);
            }
        }

        if (gunVisibleOnTable && gunTable != null)
        {
            int gunW = Math.Max(220, (int)(w * 0.28f));
            int gunH = Math.Max(110, (int)(sceneH * 0.24f));
            var gunBounds = new Rectangle(
                (w - gunW) / 2 + shakeOffsetX / 2,
                (int)Math.Round(gunCurrentY) + shakeOffsetY / 2,
                gunW,
                gunH);

            DrawFittedImage(g, gunTable, gunBounds, alignBottom: false, alpha: 1f);
        }
    }

    private static void DrawFittedImage(Graphics g, Image img, Rectangle bounds, bool alignBottom, float alpha)
    {
        if (img.Width <= 0 || img.Height <= 0) return;
        float scale = Math.Min((float)bounds.Width / img.Width, (float)bounds.Height / img.Height);
        int drawW = Math.Max(1, (int)(img.Width * scale));
        int drawH = Math.Max(1, (int)(img.Height * scale));
        int x = bounds.X + (bounds.Width - drawW) / 2;
        int y = alignBottom ? bounds.Bottom - drawH : bounds.Y + (bounds.Height - drawH) / 2;
        var dest = new Rectangle(x, y, drawW, drawH);

        if (alpha >= 0.999f)
        {
            g.DrawImage(img, dest);
            return;
        }
        using var attrs = new ImageAttributes();
        attrs.SetColorMatrix(new ColorMatrix { Matrix33 = alpha });
        g.DrawImage(img, dest, 0, 0, img.Width, img.Height, GraphicsUnit.Pixel, attrs);
    }

    private void SetCaptainSprite(Image? target, bool showGunOnTable)
    {
        gunVisibleOnTable = showGunOnTable && gunTable != null;
        Image? resolved = target ?? capIdle;

        if (resolved == currentCapImg && capAlpha >= 1f)
        {
            if (alignDebug) Text = $"Sea Duel [ALIGN: {SpriteName(resolved)}]";
            stage.Invalidate();
            return;
        }
        nextCapImg = resolved;
        capAlpha = 0f;
        fadeTimer.Start();
        if (alignDebug) Text = $"Sea Duel [ALIGN: {SpriteName(resolved)}]";
        stage.Invalidate();
    }

    private void AnimateGun(string from, string to, Action? onDone = null)
    {
        if (gunTable == null)
        {
            onDone?.Invoke();
            return;
        }
        var (_, _, gunMinY, gunCenterY, gunMaxY) = GetSceneMetrics(stage.ClientSize.Width, stage.ClientSize.Height);
        gunCurrentY = from switch
        {
            "captain" => gunMinY,
            "player" => gunMaxY,
            _ => gunCenterY
        };
        gunTargetY = to switch
        {
            "captain" => gunMinY,
            "player" => gunMaxY,
            _ => gunCenterY
        };
        onGunArrived = onDone;
        gunVisibleOnTable = true;
        gunTimer.Start();
        stage.Invalidate();
    }

    private bool IsLiveHit(string msg) => game.LastActionWasShot && game.LastShotWasLive;

    private void ShakeOnLiveShot(string msg)
    {
        if (!IsLiveHit(msg)) return;
        shakeTicks = 12;
        shakeTimer.Start();
    }

    private void TypeDialog(string speaker, string text, bool isSpeech, Action? after = null, int startIndex = 0)
    {
        speakerLabel.Text = speaker.ToUpperInvariant();
        dialogText.ForeColor = isSpeech ? hairPink : Color.White;
        fullDialog = text;
        dialogIndex = Math.Clamp(startIndex, 0, text.Length);
        dialogText.Text = text[..dialogIndex];
        onDialogDone = after;
        typewriterTimer.Start();
    }

    private async Task WaitTypewriterAndReadAsync(int extraReadMs, int session)
    {
        while (typewriterTimer.Enabled && session == matchSession)
            await Task.Delay(25);
        if (session == matchSession)
            await Task.Delay(extraReadMs);
    }

    private void OnDialogClicked()
    {
        if (!inIntro) return;
        if (typewriterTimer.Enabled)
        {
            typewriterTimer.Stop();
            dialogIndex = fullDialog.Length;
            dialogText.Text = fullDialog;
            return;
        }
        AdvanceIntro();
    }

    private void StartIntro(IEnumerable<string> lines, Action onFinished)
    {
        introQueue.Clear();
        foreach (var line in lines) introQueue.Enqueue(line);
        onIntroFinished = onFinished;
        inIntro = true;
        actionsBar.Controls.Clear();
        AdvanceIntro();
    }

    private void AdvanceIntro()
    {
        if (introQueue.Count == 0)
        {
            inIntro = false;
            var cb = onIntroFinished;
            onIntroFinished = null;
            cb?.Invoke();
            return;
        }
        string line = introQueue.Dequeue();
        TypeDialog("Капитан", line, isSpeech: true);
    }

    private void ShowHome()
    {
        StopTimers();
        busy = false;
        inventoryMode = false;
        endOverlay.Visible = false;
        hudTop.Visible = false;
        dialogBox.Visible = false;
        gunVisibleOnTable = false;

        menuCard.Size = new Size(396, 524);
        try { hasSave = currentUserId is int uid && Database.LoadGame(uid) != null; }
        catch (Exception e) when (StorageError(e)) { hasSave = false; StorageWarning(e); }
        menuCard.Controls.Clear();
        menuCard.Location = new Point((stage.ClientSize.Width - menuCard.Width) / 2, (stage.ClientSize.Height - menuCard.Height) / 2);

        var title = new Label { Text = "SEA DUEL", ForeColor = hairPink, Font = uiFontTitle, Dock = DockStyle.Top, Height = 72, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
        menuCard.Controls.Add(title);

        string userLine = $"MySQL • {currentUserName}";
        var userLbl = new Label { Text = userLine, ForeColor = mint, Font = uiFontSmall, Left = 24, Top = 68, Width = 348, Height = 24, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
        menuCard.Controls.Add(userLbl);

        void AddMenuBtn(string text, int top, Color fill, Color border, Color fg, Action act)
        {
            var btn = new PixelButton
            {
                Text = text,
                Left = 44,
                Top = top,
                Width = 308,
                Height = 46,
                FillColor = fill,
                BorderColor = border,
                ForeColor = fg,
                Font = uiFontBtn
            };
            btn.Click += (_, _) => act();
            menuCard.Controls.Add(btn);
        }

        if (hasSave) AddMenuBtn("ПРОДОЛЖИТЬ", 100, mint, Color.White, darkInk, ContinueMatch);
        int offset = hasSave ? 54 : 0;
        AddMenuBtn("НОВАЯ ИГРА", 100 + offset, mint, Color.White, darkInk, ShowSetup);
        AddMenuBtn("ПРАВИЛА", 154 + offset, Color.FromArgb(44, 36, 72), mint, Color.White, ShowRules);
        AddMenuBtn("РЕКОРДЫ", 208 + offset, Color.FromArgb(44, 36, 72), mint, Color.White, ShowRecords);
        AddMenuBtn("МОЯ СТАТИСТИКА", 262 + offset, Color.FromArgb(44, 36, 72), mint, Color.White, ShowMyStats);
        AddMenuBtn("СМЕНИТЬ АККАУНТ", 316 + offset, Color.FromArgb(52, 40, 82), hairPink, Color.White, OpenAuthDialog);
        AddMenuBtn("ВЫХОД", 370 + offset, Color.FromArgb(36, 28, 56), hairPink, Color.White, Close);

        var footer = new Label { Text = "KNAUTS // V0.8", ForeColor = mint, Font = uiFontSmall, Dock = DockStyle.Bottom, Height = 36, TextAlign = ContentAlignment.MiddleCenter, BackColor = Color.Transparent };
        menuCard.Controls.Add(footer);

        menuOverlay.Visible = true;
        menuOverlay.BringToFront();
        SetCaptainSprite(capIdle, false);
        stage.Invalidate();
    }

    private void ShowSetup()
    {
        menuCard.Size = new Size(424, 428);
        menuCard.Controls.Clear();
        menuCard.Location = new Point((stage.ClientSize.Width - menuCard.Width) / 2, (stage.ClientSize.Height - menuCard.Height) / 2);

        var title = new Label { Text = "КТО НА ВАХТЕ?", ForeColor = hairPink, Font = uiFontTitle, Left = 28, Top = 18, Width = 368, Height = 48, BackColor = Color.Transparent };
        var lbl = new Label { Text = "ИМЯ ИГРОКА", ForeColor = mint, Font = uiFontSmall, Left = 28, Top = 76, Width = 368, Height = 24, BackColor = Color.Transparent };
        var input = new TextBox
        {
            Text = currentUserName ?? nickname,
            ReadOnly = Profile,
            Left = 28,
            Top = 104,
            Width = 368,
            Font = uiFontBody,
            BackColor = abyssBot,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        void Start(Difficulty mode)
        {
            string name = input.Text.Trim();
            if (!Profile && !ScoreRepository.ValidName(name))
            {
                MessageBox.Show(this, "Введите 1–16 символов без пробелов (буквы, цифры, '-' или '_').");
                input.Focus();
                return;
            }
            nickname = name;
            StartMatch(mode);
        }

        var normalBtn = new PixelButton { Text = "NORMAL", Left = 28, Top = 166, Width = 368, Height = 50, FillColor = mint, BorderColor = Color.White, ForeColor = darkInk, Font = uiFontBtn };
        normalBtn.Click += (_, _) => Start(Difficulty.Normal);

        var hardBtn = new PixelButton { Text = "HARD", Left = 28, Top = 228, Width = 368, Height = 50, FillColor = hairPink, BorderColor = Color.White, ForeColor = darkInk, Font = uiFontBtn };
        hardBtn.Click += (_, _) => Start(Difficulty.Hard);

        var backBtn = new PixelButton { Text = "НАЗАД", Left = 28, Top = 342, Width = 368, Height = 46, FillColor = deepPlum, BorderColor = mint, ForeColor = Color.White, Font = uiFontBtn };
        backBtn.Click += (_, _) => ShowHome();

        menuCard.Controls.AddRange(new Control[] { title, lbl, input, normalBtn, hardBtn, backBtn });
        input.Focus();
        input.SelectAll();
    }

    private void ShowRules() => MessageBox.Show(this,
           "Sea Duel — пошаговая револьверная дуэль с предметами (идея вдохновлена игрой Buckshot Roulette).\n\n" +
           "Цель игры: свести HP капитана к 0 раньше, чем обнулится твоё HP (максимум 6).\n\n" +
           "Как проходит ход:\n" +
           "• В начале каждого раунда барабан оружия заряжается случайной смесью пуль и жемчужин.\n" +
           "• Нужно выстрелить — в капитана или в себя, попутно используя предметы которые могут помочь.\n" +
           "• Пуля наносит −1 HP (с гарпуном −2 HP).\n" +
           "• Жемчужина — холостой заряд. Выстрел жемчужиной в себя сохраняет тебе ход.\n" +
           "• Когда барабан опустеет, начинается новая перезарядка и раздача предметов.\n\n" +
           "Предметы (можно навести курсор в инвентаре для подсказки):\n" +
           "• Подзорная труба — показывает следующий заряд в барабане.\n" +
           "• Гарпун — удваивает урон следующей пули.\n" +
           "• Ром — восстанавливает +1 HP (но не выше 6).\n" +
           "• Якорная цепь — капитан пропускает следующий ход.\n" +
           "• Выброс за борт — сбрасывает текущий заряд из начала барабана.\n\n" +
           "Режимы сложности:\n" +
           "• Normal — видно HP и состав барабана после перезарядки.\n" +
           "• Hard — HP скрыты, состав объявляется при зарядке. За победу 200 очков вместо 100, плюс 10 за каждый HP.\n\n" +
           "При выходе в меню или закрытии окна партия сохраняется. Сохранения, статистика и рейтинг хранятся в MySQL.",
           "Правила Sea Duel");

    private void ShowRecords()
    {
        try
        {
            var top = Database.GetTopPlayers();
            string table = top.Count == 0
                ? "Завершённых партий в базе пока нет."
                : string.Join("\n", top.Select((r, i) => $"{i + 1}. {r.Username} • {r.BestScore}"));
            MessageBox.Show(this, table, "Топ-5 игроков (MySQL)");
        }
        catch (MySqlException)
        {
            MessageBox.Show(this, "MySQL недоступна. Проверьте подключение и повторите попытку", "MySQL");
            ShowHome();
        }
    }

    private void ShowMyStats()
    {
        if (!currentUserId.HasValue)
        {
            MessageBox.Show(this, "Войдите в аккаунт.", "Моя статистика");
            return;
        }

        try
        {
            var st = Database.GetMyStats(currentUserId.Value);
            string lastGame = st.LastGame.HasValue ? st.LastGame.Value.ToString("dd.MM.yyyy HH:mm") : "—";
            string msg =
                $"Игрок: {currentUserName}\n" +
                $"Всего партий: {st.TotalGames}\n" +
                $"Побед: {st.Wins}\n" +
                $"Лучший счёт: {st.BestScore}\n" +
                $"Последняя игра: {lastGame}";
            MessageBox.Show(this, msg, "Моя статистика");
        }
        catch (MySqlException)
        {
            MessageBox.Show(this, "MySQL недоступна. Проверьте подключение и повторите попытку", "MySQL");
            ShowHome();
        }
    }

    private void StartMatch(Difficulty mode)
    {
        if (Profile)
        {
            try { hasSave = Database.LoadGame(currentUserId!.Value) != null; }
            catch (Exception ex) when (StorageError(ex)) { StorageWarning(ex); return; }
        }
        if (hasSave && MessageBox.Show(this, "Заменить незавершённую партию?", "Новая игра",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;
        StopTimers();
        int session = matchSession;

        menuOverlay.Visible = false;
        endOverlay.Visible = false;
        hudTop.Visible = true;
        dialogBox.Visible = true;
        busy = true;
        inventoryMode = false;
        currentSessionId = null;
        game = new GameEngine(nickname, mode);
        try
        {
            if (currentUserId is int uid)
                currentSessionId = Database.StartSession(uid, game);
            else throw new InvalidDataException();
            sessionClosed = false;
        }
        catch (Exception e) when (StorageError(e))
        {
            StorageWarning(e);
            ShowHome();
            return;
        }

        UpdateHud();
        gunInitialized = false;
        LayoutScene();

        var (_, _, _, gunCenterY, _) = GetSceneMetrics(stage.ClientSize.Width, stage.ClientSize.Height);
        gunCurrentY = gunCenterY;
        SetCaptainSprite(capIdle, showGunOnTable: true);

        StartIntro(new[]
        {
            "Шторм снаружи, тишина здесь. (кликни, чтобы продолжить)",
            "В барабане смесь пуль и жемчужин. Кто дрогнет первым — пойдёт ко дну.",
            "Бери револьвер."
        }, () => _ = BeginAfterIntroAsync(session));
    }

    private async Task BeginAfterIntroAsync(int session)
    {
        if (session != matchSession) return;

        if (game.Mode == Difficulty.Hard)
        {
            TypeDialog(
                "Барабан",
                $"Барабан №{game.Round}: пуль — {game.Live}, жемчужин — {game.Blanks}.",
                isSpeech: false);
            await WaitTypewriterAndReadAsync(1500, session);
            if (session != matchSession) return;
        }

        AnimateGun("center", "player", () =>
        {
            if (session != matchSession) return;
            gunVisibleOnTable = false;
            busy = false;
            SetCaptainSprite(capWait, showGunOnTable: false);
            RenderPlayerActions();
        });
    }

    private void UpdateHud()
    {
        bool isHard = game.Mode == Difficulty.Hard;
        string known = game.Current == game.Human && game.Known.HasValue
            ? $"  |  Далее: {GameEngine.Describe(game.Known.Value)}"
            : "";

        string hpPart = isHard
            ? $"Вы{(game.Human.Boost ? " ×2" : "")}{(game.Human.Skip ? " [цепь]" : "")}   •   Капитан{(game.Bot.Boost ? " ×2" : "")}{(game.Bot.Skip ? " [цепь]" : "")}"
            : $"Вы: {game.Human.Health}/6 HP{(game.Human.Boost ? " ×2" : "")}{(game.Human.Skip ? " [цепь]" : "")}   •   Капитан: {game.Bot.Health}/6 HP{(game.Bot.Boost ? " ×2" : "")}{(game.Bot.Skip ? " [цепь]" : "")}";

        string deckPart = isHard
            ? ""
            : $"   •   Барабан №{game.Round}: пуль {game.Live}, жемчуг {game.Blanks}";

        hudLabel.Text = $"{hpPart}{deckPart}   •   {game.Mode}{known}";
    }

    private async Task ShowReloadNoticeIfNeededAsync(int session)
    {
        if (!game.JustReloaded || game.Over) return;
        game.ConsumeReloadFlag();

        if (game.Mode == Difficulty.Hard)
        {
            TypeDialog(
                "Перезарядка",
                $"Барабан №{game.Round}: пуль — {game.Live}, жемчужин — {game.Blanks}.",
                isSpeech: false);
            await WaitTypewriterAndReadAsync(1500, session);
            return;
        }

        string itemsText = game.LastPlayerDealtItems.Count > 0
            ? $" Новые предметы: {string.Join(", ", game.LastPlayerDealtItems)}."
            : "";

        TypeDialog(
            "Перезарядка",
            $"Барабан №{game.Round}: пуль — {game.Live}, жемчужин — {game.Blanks}.{itemsText}",
            isSpeech: false);

        await WaitTypewriterAndReadAsync(1500, session);
    }

    private void RenderPlayerActions()
    {
        actionsBar.Controls.Clear();
        if (busy || botRunning || inIntro || game.Over || game.Current != game.Human) return;

        if (!inventoryMode)
        {
            actionsBar.Controls.Add(MakeActionButton("В КАПИТАНА", hairPink, Color.White, darkInk, () => _ = PlayerShootAsync(false)));
            actionsBar.Controls.Add(MakeActionButton($"ПРЕДМЕТЫ ({game.Human.Items.Count})", abyssTop, mint, Color.White, () =>
            {
                inventoryMode = true;
                RenderPlayerActions();
            }));
            actionsBar.Controls.Add(MakeActionButton("В СЕБЯ", mint, Color.White, darkInk, () => _ = PlayerShootAsync(true)));
        }
        else
        {
            for (int i = 0; i < game.Human.Items.Count; i++)
            {
                int idx = i;
                var item = game.Human.Items[i];
                var btn = MakeActionButton(item.Name.ToUpperInvariant(), Color.FromArgb(42, 34, 70), mint, mint, () => _ = PlayerUseItemAsync(idx), DescribeItem(item.Name));
                actionsBar.Controls.Add(btn);
            }
            var back = MakeActionButton("НАЗАД", deepPlum, hairPink, Color.White, () =>
            {
                inventoryMode = false;
                RenderPlayerActions();
            });
            actionsBar.Controls.Add(back);
        }

        LayoutActionsBar();
    }

    private async Task PlayerShootAsync(bool self)
    {
        int session = matchSession;
        busy = true;
        inventoryMode = false;
        actionsBar.Controls.Clear();

        TypeDialog("Выстрел", self ? "Вы наводите на себя..." : "Вы наводите на неё...", isSpeech: false);
        await WaitTypewriterAndReadAsync(650, session);
        if (session != matchSession) return;

        string msg;
        try { msg = game.Shoot(self); }
        catch (EmptyChamberException ex)
        {
            MessageBox.Show(this, ex.Message);
            LeaveMatch();
            ShowHome();
            return;
        }

        bool isBullet = IsLiveHit(msg);
        UpdateHud();
        if (isBullet)
        {
            ShakeOnLiveShot(msg);
            if (!self) SetCaptainSprite(capScared, showGunOnTable: false);
        }

        TypeDialog("Результат", FormatShotOutcome(msg), isSpeech: false);
        await WaitTypewriterAndReadAsync(950, session);
        if (session != matchSession) return;

        if (game.Over) { await FinishMatchAsync(msg, session); return; }

        await ShowReloadNoticeIfNeededAsync(session);
        if (session != matchSession) return;

        if (!self && game.Current == game.Bot)
        {
            string react = isBullet
                ? NextShuffled("reactHit", ReactPlayerHitPool)
                : NextShuffled("reactBlank", ReactPlayerBlankPool);
            TypeDialog("Капитан", react, isSpeech: true);
            await WaitTypewriterAndReadAsync(950, session);
            if (session != matchSession) return;
        }

        if (game.Current == game.Bot)
        {
            bool gunDone = false;
            AnimateGun("player", "captain", () => gunDone = true);
            while (!gunDone && session == matchSession) await Task.Delay(20);
            if (session != matchSession) return;
            gunVisibleOnTable = false;
            stage.Invalidate();

            if (!botRunning)
            {
                botTimer.Interval = 220;
                botTimer.Start();
            }
        }
        else
        {
            busy = false;
            botRunning = false;
            gunVisibleOnTable = false;
            SetCaptainSprite(capWait, showGunOnTable: false);
            TypeDialog("Капитан", NextShuffled("turnBack", TurnBackPool), isSpeech: true, RenderPlayerActions);
        }
    }

    private async Task PlayerUseItemAsync(int index)
    {
        int session = matchSession;
        busy = true;
        inventoryMode = false;
        actionsBar.Controls.Clear();

        var selected = game.Human.Items[index];
        bool allowed = selected.CanUse(game);
        string raw;
        try { raw = game.UseItem(index); }
        catch (EmptyChamberException ex)
        {
            MessageBox.Show(this, ex.Message);
            LeaveMatch();
            ShowHome();
            return;
        }

        UpdateHud();
        TypeDialog("Предмет", allowed ? CleanActionText(raw, isPlayer: true) : "Сейчас нельзя. " + selected.Hint, isSpeech: false);
        await WaitTypewriterAndReadAsync(1000, session);
        if (session != matchSession) return;

        if (game.JustReloaded && !game.Over)
        {
            await ShowReloadNoticeIfNeededAsync(session);
            if (session != matchSession) return;
        }
        else
        {
            game.ConsumeReloadFlag();
        }

        busy = false;
        RenderPlayerActions();
    }

    private async Task RunBotTurnAsync()
    {
        if (botRunning) return;
        botRunning = true;
        int session = matchSession;

        try
        {
            if (game.Over || game.Current != game.Bot) return;
            busy = true;
            actionsBar.Controls.Clear();

            bool onlyPearlsLeft = game.Mode == Difficulty.Normal && game.Live == 0 && game.Blanks > 0;
            SetCaptainSprite(capGun, showGunOnTable: false);

            string msg;
            try { msg = game.BotStep(); }
            catch (EmptyChamberException ex)
            {
                MessageBox.Show(this, ex.Message);
                LeaveMatch();
                ShowHome();
                return;
            }

            bool isShot = game.LastActionWasShot;

            if (!isShot)
            {
                if (!onlyPearlsLeft)
                {
                    TypeDialog("Капитан", NextShuffled("botItem", BotItemPool), isSpeech: true);
                    await WaitTypewriterAndReadAsync(800, session);
                    if (session != matchSession) return;
                }

                UpdateHud();
                TypeDialog("Предмет", CleanActionText(msg, isPlayer: false), isSpeech: false);
                await WaitTypewriterAndReadAsync(onlyPearlsLeft ? 350 : 1000, session);
                if (session != matchSession) return;

                if (game.Over) { await FinishMatchAsync(msg, session); return; }
                await ShowReloadNoticeIfNeededAsync(session);
                if (session != matchSession) return;

                if (game.Current == game.Bot)
                {
                    botRunning = false;
                    botTimer.Interval = onlyPearlsLeft ? 140 : 320;
                    botTimer.Start();
                }
                else
                {
                    busy = false;
                    botRunning = false;
                    gunVisibleOnTable = false;
                    SetCaptainSprite(capWait, showGunOnTable: false);
                    TypeDialog("Капитан", NextShuffled("turnBack", TurnBackPool), isSpeech: true, RenderPlayerActions);
                }
                return;
            }

            bool aimedAtSelf = game.LastTargetWasSelf;

            if (!onlyPearlsLeft)
            {
                string line = aimedAtSelf
                    ? NextShuffled("botSelf", BotToSelfPool)
                    : NextShuffled("botYou", BotToYouPool);

                TypeDialog("Капитан", line, isSpeech: true);
                await WaitTypewriterAndReadAsync(750, session);
                if (session != matchSession) return;
            }

            const string aimPrefix = "Она наводит пистолет на ";
            TypeDialog("Выстрел", aimPrefix + "...", isSpeech: false);
            await WaitTypewriterAndReadAsync(onlyPearlsLeft ? 220 : 650, session);
            if (session != matchSession) return;

            Image? aimSprite = aimedAtSelf ? (capAimSelf ?? capGun) : (capAimPlayer ?? capGun);
            SetCaptainSprite(aimSprite, showGunOnTable: false);

            string fullAimLine = aimedAtSelf
                ? aimPrefix + "себя."
                : aimPrefix + "вас.";
            TypeDialog("Выстрел", fullAimLine, isSpeech: false, startIndex: aimPrefix.Length);
            await WaitTypewriterAndReadAsync(onlyPearlsLeft ? 320 : 950, session);
            if (session != matchSession) return;

            bool isBullet = IsLiveHit(msg);
            UpdateHud();
            ShakeOnLiveShot(msg);
            if (aimedAtSelf && isBullet)
                SetCaptainSprite(capScared, showGunOnTable: false);

            TypeDialog("Результат", FormatShotOutcome(msg), isSpeech: false);
            await WaitTypewriterAndReadAsync(onlyPearlsLeft ? 350 : 1150, session);
            if (session != matchSession) return;

            if (game.Over) { await FinishMatchAsync(msg, session); return; }
            await ShowReloadNoticeIfNeededAsync(session);
            if (session != matchSession) return;

            if (game.Current == game.Bot)
            {
                botRunning = false;
                botTimer.Interval = onlyPearlsLeft ? 160 : 360;
                botTimer.Start();
            }
            else
            {
                busy = false;
                botRunning = false;
                gunVisibleOnTable = false;
                SetCaptainSprite(capWait, showGunOnTable: false);
                TypeDialog("Капитан", NextShuffled("turnBack", TurnBackPool), isSpeech: true, RenderPlayerActions);
            }
        }
        finally
        {
            if (session != matchSession || game.Over || game.Current != game.Bot)
                botRunning = false;
        }
    }

    private async Task FinishMatchAsync(string lastAction, int session)
    {
        busy = false;
        botRunning = false;
        actionsBar.Controls.Clear();
        bool won = game.Score > 0;
        while (!sessionClosed)
        {
            try { CompleteMatch(); }
            catch (Exception e) when (StorageError(e))
            {
                if (MessageBox.Show(this, "Не удалось записать итог. Повторить? «Нет» — выйти без записи.",
                    "Итог", MessageBoxButtons.YesNo) == DialogResult.No)
                {
                    sessionClosed = true;
                    currentSessionId = null;
                }
            }
        }
        if (won)
        {
            SetCaptainSprite(capIdle, showGunOnTable: false);
            TypeDialog("Капитан", $"Ладно, твоя взяла. +{game.Score} очков.", isSpeech: true);
            await WaitTypewriterAndReadAsync(1500, session);
            if (session != matchSession) return;

            endOverlay.BackColor = Color.FromArgb(18, 14, 34);
            endTitle.ForeColor = mint;
            endTitle.Text = "ПОБЕДА";
            endSubtitle.Text = $"Победа! +{game.Score} очков.";
        }
        else
        {
            endOverlay.BackColor = Color.FromArgb(8, 6, 14);
            endTitle.ForeColor = hairPink;
            endTitle.Text = "GAME OVER";
            endSubtitle.Text = "На дне бездна.";
        }

        endOverlay.Invalidate();
        endOverlay.Visible = true;
        endOverlay.BringToFront();
    }

    private sealed class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    private sealed class PixelButton : Button
    {
        public Color FillColor { get; set; } = Color.FromArgb(44, 36, 72);
        public Color BorderColor { get; set; } = Color.FromArgb(138, 240, 226);

        private bool hovered;
        private bool pressed;

        public PixelButton()
        {
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hovered = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hovered = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            ConfigurePixelGraphics(g);
            g.Clear(Parent?.BackColor ?? Color.FromArgb(18, 15, 34));

            int shift = pressed ? 2 : 0;
            var rect = new Rectangle(0, shift, Width, Math.Max(4, Height - shift));
            const int notch = 3;

            Color fill = FillColor;
            if (!Enabled)
                fill = Color.FromArgb(34, 30, 48);
            else if (pressed)
                fill = ControlPaint.Dark(FillColor, 0.16f);
            else if (hovered)
                fill = ControlPaint.Light(FillColor, 0.14f);

            Point[] poly =
            [
                new(rect.Left + notch, rect.Top),
                new(rect.Right - notch - 1, rect.Top),
                new(rect.Right - 1, rect.Top + notch),
                new(rect.Right - 1, rect.Bottom - notch - 1),
                new(rect.Right - notch - 1, rect.Bottom - 1),
                new(rect.Left + notch, rect.Bottom - 1),
                new(rect.Left, rect.Bottom - notch - 1),
                new(rect.Left, rect.Top + notch)
            ];

            using var bgBrush = new SolidBrush(fill);
            g.FillPolygon(bgBrush, poly);

            if (!pressed && Enabled)
            {
                using var shadowBrush = new SolidBrush(Color.FromArgb(90, 8, 6, 16));
                g.FillRectangle(shadowBrush, rect.Left + notch, rect.Bottom - 3, rect.Width - notch * 2, 3);
            }

            using var borderPen = new Pen(hovered ? Color.White : BorderColor, hovered ? 3 : 2);
            g.DrawPolygon(borderPen, poly);

            TextRenderer.DrawText(
                g,
                Text,
                Font,
                rect,
                Enabled ? ForeColor : Color.FromArgb(135, 130, 155),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}
