using System.Drawing.Drawing2D;
using System.Drawing.Text;
using MySqlConnector;

namespace Pearl;

public class AuthForm : Form
{
    public int? UserId { get; private set; }
    public string? Username { get; private set; }

    private readonly Color mint = Color.FromArgb(138, 240, 226);
    private readonly Color hairPink = Color.FromArgb(255, 165, 212);
    private readonly Color deepPlum = Color.FromArgb(58, 49, 92);
    private readonly Color abyssBot = Color.FromArgb(14, 11, 28);
    private readonly Color darkInk = Color.FromArgb(17, 14, 34);

    private PrivateFontCollection? customFonts;
    private readonly Font uiFontSmall;
    private readonly Font uiFontBody;
    private readonly Font uiFontBtn;
    private readonly Font uiFontTitle;

    private readonly Label lblTitle;
    private readonly Label lblSubtitle;
    private readonly Label lblUser;
    private readonly Label lblPass;
    private readonly Label lblPass2;
    private readonly Label lblStatus;

    private readonly TextBox txtUser;
    private readonly TextBox txtPass;
    private readonly TextBox txtPass2;

    private readonly PixelButton btnAction;
    private readonly PixelButton btnSwitch;
    private readonly PixelButton btnCancel;

    private bool isRegisterMode;

    public AuthForm()
    {
        var family = LoadPixelFontFamily();
        uiFontSmall = new Font(family, 9.5f, FontStyle.Bold);
        uiFontBody = new Font(family, 13f, FontStyle.Bold);
        uiFontBtn = new Font(family, 11f, FontStyle.Bold);
        uiFontTitle = new Font(family, 22f, FontStyle.Bold);

        Text = "Sea Duel — Вход";
        ClientSize = new Size(424, 510);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Color.FromArgb(16, 13, 30);
        DoubleBuffered = true;

        lblTitle = new Label
        {
            Text = "ВХОД",
            ForeColor = hairPink,
            Font = uiFontTitle,
            Left = 28,
            Top = 22,
            Width = 368,
            Height = 40,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.Transparent
        };

        lblSubtitle = new Label
        {
            Text = "SEA DUEL // АККАУНТ",
            ForeColor = mint,
            Font = uiFontSmall,
            Left = 28,
            Top = 62,
            Width = 368,
            Height = 20,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.Transparent
        };

        lblUser = new Label
        {
            Text = "ЛОГИН (3–16 СИМВОЛОВ)",
            ForeColor = mint,
            Font = uiFontSmall,
            Left = 36,
            Top = 98,
            Width = 352,
            Height = 20,
            BackColor = Color.Transparent
        };

        txtUser = new TextBox
        {
            Left = 36,
            Top = 120,
            Width = 352,
            Font = uiFontBody,
            BackColor = abyssBot,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        lblPass = new Label
        {
            Text = "ПАРОЛЬ (ОТ 4 СИМВОЛОВ)",
            ForeColor = mint,
            Font = uiFontSmall,
            Left = 36,
            Top = 160,
            Width = 352,
            Height = 20,
            BackColor = Color.Transparent
        };

        txtPass = new TextBox
        {
            Left = 36,
            Top = 182,
            Width = 352,
            Font = uiFontBody,
            BackColor = abyssBot,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            UseSystemPasswordChar = true
        };

        lblPass2 = new Label
        {
            Text = "ПОВТОРИТЕ ПАРОЛЬ",
            ForeColor = mint,
            Font = uiFontSmall,
            Left = 36,
            Top = 222,
            Width = 352,
            Height = 20,
            BackColor = Color.Transparent,
            Visible = false
        };

        txtPass2 = new TextBox
        {
            Left = 36,
            Top = 244,
            Width = 352,
            Font = uiFontBody,
            BackColor = abyssBot,
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            UseSystemPasswordChar = true,
            Visible = false
        };

        lblStatus = new Label
        {
            Text = "",
            ForeColor = hairPink,
            Font = uiFontSmall,
            Left = 36,
            Top = 282,
            Width = 352,
            Height = 36,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.Transparent
        };

        btnAction = new PixelButton
        {
            Text = "ВОЙТИ",
            Left = 36,
            Top = 326,
            Width = 352,
            Height = 46,
            FillColor = mint,
            BorderColor = Color.White,
            ForeColor = darkInk,
            Font = uiFontBtn
        };

        btnSwitch = new PixelButton
        {
            Text = "НЕТ АККАУНТА? РЕГИСТРАЦИЯ",
            Left = 36,
            Top = 382,
            Width = 352,
            Height = 44,
            FillColor = Color.FromArgb(44, 36, 72),
            BorderColor = mint,
            ForeColor = Color.White,
            Font = uiFontSmall
        };

        btnCancel = new PixelButton
        {
            Text = "ОТМЕНА",
            Left = 36,
            Top = 436,
            Width = 352,
            Height = 44,
            FillColor = deepPlum,
            BorderColor = hairPink,
            ForeColor = Color.White,
            Font = uiFontSmall
        };

        Controls.AddRange(new Control[]
        {
            lblTitle, lblSubtitle,
            lblUser, txtUser,
            lblPass, txtPass,
            lblPass2, txtPass2,
            lblStatus,
            btnAction, btnSwitch, btnCancel
        });

        btnSwitch.Click += (_, _) => ToggleMode();
        btnAction.Click += (_, _) => Submit();
        btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        AcceptButton = btnAction;


        Paint += (_, e) =>
        {
            DrawPixelFrame(e.Graphics, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height),
                Color.FromArgb(26, 21, 48), hairPink, mint, notch: 6);
        };

        FormClosed += (_, _) =>
        {
            uiFontSmall.Dispose();
            uiFontBody.Dispose();
            uiFontBtn.Dispose();
            uiFontTitle.Dispose();
            customFonts?.Dispose();
        };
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

    private void ToggleMode()
    {
        isRegisterMode = !isRegisterMode;
        lblPass2.Visible = isRegisterMode;
        txtPass2.Visible = isRegisterMode;
        lblStatus.Text = "";

        Text = isRegisterMode ? "Sea Duel — Регистрация" : "Sea Duel — Вход";
        lblTitle.Text = isRegisterMode ? "РЕГИСТРАЦИЯ" : "ВХОД";
        btnAction.Text = isRegisterMode ? "ЗАРЕГИСТРИРОВАТЬСЯ" : "ВОЙТИ";
        btnAction.FillColor = isRegisterMode ? hairPink : mint;
        btnSwitch.Text = isRegisterMode ? "УЖЕ ЕСТЬ АККАУНТ? ВОЙТИ" : "НЕТ АККАУНТА? РЕГИСТРАЦИЯ";
        btnAction.Invalidate();
    }

    private void Submit()
    {
        lblStatus.Text = "";
        string u = txtUser.Text.Trim();
        string p = txtPass.Text;

        if (isRegisterMode)
        {
            if (u.Length < 3 || !ScoreRepository.ValidName(u))
            {
                lblStatus.Text = "Логин: 3–16 знаков (буквы, цифры, - и _).";
                return;
            }
            if (p.Length < 4 || string.IsNullOrWhiteSpace(p))
            {
                lblStatus.Text = "Пароль не короче 4 символов.";
                return;
            }
            if (p != txtPass2.Text)
            {
                lblStatus.Text = "Пароли не совпадают.";
                return;
            }

            try
            {
                if (!Database.Register(u, p))
                {
                    lblStatus.Text = "Такой игрок уже есть.";
                    return;
                }
                int createdId = Database.Login(u, p);
                if (createdId <= 0)
                {
                    lblStatus.Text = "Повторите вход в созданный аккаунт.";
                    return;
                }
                UserId = createdId;
                Username = u;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (MySqlException)
            {
                lblStatus.Text = "Сервер MySQL недоступен.";
            }
        }
        else
        {
            if (u.Length == 0 || string.IsNullOrWhiteSpace(p))
            {
                lblStatus.Text = "Введите логин и пароль.";
                return;
            }

            try
            {
                int id = Database.Login(u, p);
                if (id == -1)
                {
                    lblStatus.Text = "Неверный логин или пароль.";
                    return;
                }
                UserId = id;
                Username = u;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (MySqlException)
            {
                lblStatus.Text = "Сервер MySQL недоступен.";
            }
        }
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
            g.Clear(Parent?.BackColor ?? Color.FromArgb(26, 21, 48));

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
