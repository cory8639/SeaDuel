namespace Pearl;

public sealed class ConnectionForm : Form
{
    public ConnectionForm()
    {
        Text = "Sea Duel • MySQL";
        ClientSize = new Size(530, 355);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.FromArgb(27, 21, 51);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);
        var title = new Label { Text = "Подключение к MySQL", Font = new Font("Segoe UI", 17, FontStyle.Bold),
            ForeColor = Color.Aquamarine, Bounds = new Rectangle(24,18,480,46) };
        var help = new Label { Text = "1. Запустите MySQL и выполните Game/db.sql в Workbench.\n2. Вставьте generated password для sea_duel_app.\n3. После подключения войдите в аккаунт игрока.",
            Bounds = new Rectangle(24,70,490,83) };
        var label = new Label { Text = "Пароль sea_duel_app                       Порт localhost", Bounds = new Rectangle(24,157,480,26) };
        var password = new TextBox { UseSystemPasswordChar = true, Bounds = new Rectangle(24,185,295,30) };
        var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = Database.Port, Bounds = new Rectangle(335,185,165,30) };
        var status = new Label { ForeColor = Color.LightPink, Text = Database.Error, Bounds = new Rectangle(24,222,480,50) };
        var connect = new Button { Text = "Подключиться к game_db", Bounds = new Rectangle(24,282,476,46),
            FlatStyle = FlatStyle.Flat, BackColor = Color.Aquamarine, ForeColor = BackColor };
        Controls.AddRange(new Control[]{title,help,label,password,port,status,connect});
        AcceptButton = connect;
        connect.Click += (_,_) =>
        {
            if (password.Text.Length == 0) { status.Text = "Введите пароль подключения."; return; }
            Database.Password = password.Text;
            Database.Port = (uint)port.Value;
            if (Database.TestConnection()) DialogResult = DialogResult.OK;
            else status.Text = Database.Error;
        };
    }
}
