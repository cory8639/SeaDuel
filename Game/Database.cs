using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace Pearl;

public record TopPlayerRow(string Username, int BestScore);
public record PlayerStats(int TotalGames, int Wins, int BestScore, DateTime? LastGame);

public static class Database
{
    public static string Password { private get; set; } = Environment.GetEnvironmentVariable("SEA_DUEL_DB_PASSWORD") ?? "";
    public static uint Port { get; set; } = 3306;
    public static string Error { get; private set; } = "";
    public static bool Configured => Password.Length > 0;
    private static string ConnectionString => new MySqlConnectionStringBuilder
    {
        Server = Environment.GetEnvironmentVariable("SEA_DUEL_DB_SOCKET") ?? "localhost", Database = "game_db", UserID = "sea_duel_app",
        Password = Password, Port = Port, ConnectionTimeout = 4, DefaultCommandTimeout = 8
    }.ConnectionString;

    public static bool TestConnection()
    {
        if (!Configured) return false;
        try
        {
            using var conn = new MySqlConnection(ConnectionString);
            conn.Open();
            using var probe = new MySqlCommand(@"SELECT u.id,g.score,s.session_id,s.state_json
                FROM users u LEFT JOIN game_sessions g ON u.id=g.user_id
                LEFT JOIN saves s ON u.id=s.user_id LIMIT 0", conn);
            probe.ExecuteNonQuery();
            Error = "";
            return true;
        }
        catch (MySqlException ex)
        {
            Error = ex.Number switch
            {
                1045 => "Проверьте пароль sea_duel_app, это не пароль root.",
                1044 or 1049 or 1054 or 1146 or 1142 => "Выполните Game/db.sql целиком в MySQL Workbench.",
                _ => $"MySQL №{ex.Number}. Проверьте запуск сервера и порт."
            };
            return false;
        }
    }

    // 16 байт соли и 32 байта результата помещаются в CHAR(64) в Base64.
    private static byte[] Derive(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, 600000, HashAlgorithmName.SHA256, 32);

    private static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        return Convert.ToBase64String(salt.Concat(Derive(password, salt)).ToArray());
    }

    public static bool Register(string username, string password)
    {
        using var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new MySqlCommand(
            "INSERT INTO users (username, password_hash) VALUES (@u, @p)", conn);
        cmd.Parameters.AddWithValue("@u", username);
        cmd.Parameters.AddWithValue("@p", Hash(password));

        try
        {
            cmd.ExecuteNonQuery();
            return true;
        }
        catch (MySqlException e) when (e.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            return false;
        }
    }

    public static int Login(string username, string password)
    {
        using var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new MySqlCommand(
            "SELECT id, password_hash FROM users WHERE username = @u", conn);
        cmd.Parameters.AddWithValue("@u", username);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return -1;
        int id = reader.GetInt32(0);
        string saved = reader.GetString(1);
        reader.Close();
        // Совместимость с прежними аккаунтами. После входа обновляем формат.
        if (saved.Length == 64 && saved.All(Uri.IsHexDigit))
        {
            if (!CryptographicOperations.FixedTimeEquals(Convert.FromHexString(saved),
                SHA256.HashData(Encoding.UTF8.GetBytes(password)))) return -1;
            using var update = new MySqlCommand("UPDATE users SET password_hash=@p WHERE id=@id", conn);
            update.Parameters.AddWithValue("@id", id);
            update.Parameters.AddWithValue("@p", Hash(password));
            update.ExecuteNonQuery();
            return id;
        }
        Span<byte> bytes = stackalloc byte[48];
        if (!Convert.TryFromBase64String(saved, bytes, out int size) || size != 48) return -1;
        return CryptographicOperations.FixedTimeEquals(bytes[16..], Derive(password, bytes[..16].ToArray())) ? id : -1;
    }

    public static (long Id, string Json)? LoadGame(int uid)
    {
        using var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new MySqlCommand(@"SELECT s.session_id, s.state_json
            FROM saves s JOIN game_sessions g ON g.id=s.session_id AND g.user_id=s.user_id
            WHERE s.user_id=@u AND g.ended_at IS NULL AND s.state_json IS NOT NULL", conn);
        cmd.Parameters.AddWithValue("@u", uid);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;
        return (reader.GetInt64(0), reader.GetString(1));
    }

    // Одна незавершённая партия на профиль. Замена происходит целиком или никак.
    public static long StartSession(int uid, GameEngine game)
    {
        using var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();
        using var old = new MySqlCommand(@"UPDATE game_sessions SET ended_at=NOW(), result='quit'
            WHERE user_id=@u AND ended_at IS NULL", conn, tx);
        old.Parameters.AddWithValue("@u", uid);
        old.ExecuteNonQuery();
        using var cmd = new MySqlCommand(
            "INSERT INTO game_sessions (user_id,difficulty) VALUES (@u,@d)", conn, tx);
        cmd.Parameters.AddWithValue("@u", uid);
        cmd.Parameters.AddWithValue("@d", game.Mode.ToString().ToLowerInvariant());
        cmd.ExecuteNonQuery();
        long id = cmd.LastInsertedId;
        WriteSave(conn, tx, uid, id, game);
        tx.Commit();
        return id;
    }

    private static void WriteSave(MySqlConnection conn, MySqlTransaction tx, int uid, long id, GameEngine game)
    {
        using var cmd = new MySqlCommand(@"INSERT INTO saves
          (user_id,session_id,round_num,human_hp,bot_hp,difficulty,state_json)
          VALUES (@u,@id,@r,@hp,@bot,@d,@json)
          ON DUPLICATE KEY UPDATE session_id=@id,round_num=@r,human_hp=@hp,
          bot_hp=@bot,difficulty=@d,state_json=@json",conn,tx);
        cmd.Parameters.AddWithValue("@u",uid);
        cmd.Parameters.AddWithValue("@id",id);
        cmd.Parameters.AddWithValue("@r",game.Round);
        cmd.Parameters.AddWithValue("@hp",game.Human.Health);
        cmd.Parameters.AddWithValue("@bot",game.Bot.Health);
        cmd.Parameters.AddWithValue("@d",game.Mode.ToString().ToLowerInvariant());
        cmd.Parameters.AddWithValue("@json",game.SaveJson());
        cmd.ExecuteNonQuery();
    }

    public static void SaveGame(int uid, long id, GameEngine game)
    {
        using var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();
        using var check = new MySqlCommand(@"SELECT id FROM game_sessions
          WHERE id=@id AND user_id=@u AND ended_at IS NULL FOR UPDATE",conn,tx);
        check.Parameters.AddWithValue("@id",id);
        check.Parameters.AddWithValue("@u",uid);
        if (check.ExecuteScalar() == null) throw new InvalidDataException("Партия уже закрыта.");
        WriteSave(conn,tx,uid,id,game);
        tx.Commit();
    }

    public static void EndSession(long id, int uid, int score, string result)
    {
        using var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();
        using var cmd = new MySqlCommand(@"UPDATE game_sessions SET ended_at=NOW(), score=@s, result=@r
            WHERE id=@id AND user_id=@u AND ended_at IS NULL",conn,tx);
        cmd.Parameters.AddWithValue("@s",score);
        cmd.Parameters.AddWithValue("@r",result);
        cmd.Parameters.AddWithValue("@id",id);
        cmd.Parameters.AddWithValue("@u",uid);
        if (cmd.ExecuteNonQuery()!=1) throw new InvalidDataException("Партия уже закрыта.");
        using var clear = new MySqlCommand("DELETE FROM saves WHERE session_id=@id AND user_id=@u",conn,tx);
        clear.Parameters.AddWithValue("@id",id);
        clear.Parameters.AddWithValue("@u",uid);
        clear.ExecuteNonQuery();
        tx.Commit();
    }

    public static List<TopPlayerRow> GetTopPlayers()
    {
        var list = new List<TopPlayerRow>();
        using var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new MySqlCommand(@"
            SELECT u.username, MAX(s.score) AS best_score
            FROM game_sessions s
            JOIN users u ON u.id = s.user_id
            WHERE s.ended_at IS NOT NULL AND s.result='win'
            GROUP BY u.id, u.username
            ORDER BY best_score DESC, u.id ASC
            LIMIT 5;", conn);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new TopPlayerRow(reader.GetString(0), reader.GetInt32(1)));
        }
        return list;
    }

    public static PlayerStats GetMyStats(int userId)
    {
        using var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new MySqlCommand(@"
            SELECT
                COUNT(*),
                COALESCE(SUM(CASE WHEN result = 'win' THEN 1 ELSE 0 END), 0),
                COALESCE(MAX(score), 0),
                MAX(ended_at)
            FROM game_sessions
            WHERE user_id = @uid AND ended_at IS NOT NULL AND result IN ('win','lose');", conn);
        cmd.Parameters.AddWithValue("@uid", userId);

        using var reader = cmd.ExecuteReader();
        reader.Read();
        return new PlayerStats(
            TotalGames: Convert.ToInt32(reader.GetValue(0)),
            Wins: Convert.ToInt32(reader.GetValue(1)),
            BestScore: Convert.ToInt32(reader.GetValue(2)),
            LastGame: reader.IsDBNull(3) ? null : reader.GetDateTime(3)
        );
    }
}
