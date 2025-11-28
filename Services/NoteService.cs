using Microsoft.Data.Sqlite;

namespace freeload.Services
{
    /// <summary>
    /// 笔记服务 - 快捷笔记的增删改查
    /// </summary>
    public class NoteService
    {
        private readonly string _dbPath;

        public NoteService()
        {
            _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "notes.db");
            InitDatabase();
        }

        private void InitDatabase()
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Notes (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title TEXT,
                    Content TEXT NOT NULL,
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
                )";
            command.ExecuteNonQuery();
        }

        public int AddNote(string content, string? title = null)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO Notes (Title, Content) VALUES (@title, @content);
                SELECT last_insert_rowid();";
            command.Parameters.AddWithValue("@title", title ?? string.Empty);
            command.Parameters.AddWithValue("@content", content);

            return Convert.ToInt32(command.ExecuteScalar());
        }

        public void UpdateNote(int id, string content, string? title = null)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                UPDATE Notes 
                SET Content = @content, Title = @title, UpdatedAt = CURRENT_TIMESTAMP 
                WHERE Id = @id";
            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@title", title ?? string.Empty);
            command.Parameters.AddWithValue("@content", content);
            command.ExecuteNonQuery();
        }

        public void DeleteNote(int id)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM Notes WHERE Id = @id";
            command.Parameters.AddWithValue("@id", id);
            command.ExecuteNonQuery();
        }

        public List<NoteItem> GetAllNotes()
        {
            var notes = new List<NoteItem>();

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Title, Content, CreatedAt, UpdatedAt FROM Notes ORDER BY UpdatedAt DESC";

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                notes.Add(new NoteItem
                {
                    Id = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Content = reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3),
                    UpdatedAt = reader.GetDateTime(4)
                });
            }

            return notes;
        }

        public NoteItem? GetNote(int id)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Title, Content, CreatedAt, UpdatedAt FROM Notes WHERE Id = @id";
            command.Parameters.AddWithValue("@id", id);

            using var reader = command.ExecuteReader();
            if (reader.Read())
            {
                return new NoteItem
                {
                    Id = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Content = reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3),
                    UpdatedAt = reader.GetDateTime(4)
                };
            }

            return null;
        }

        public List<NoteItem> SearchNotes(string keyword)
        {
            var notes = new List<NoteItem>();

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT Id, Title, Content, CreatedAt, UpdatedAt 
                FROM Notes 
                WHERE Title LIKE @keyword OR Content LIKE @keyword
                ORDER BY UpdatedAt DESC";
            command.Parameters.AddWithValue("@keyword", $"%{keyword}%");

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                notes.Add(new NoteItem
                {
                    Id = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Content = reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3),
                    UpdatedAt = reader.GetDateTime(4)
                });
            }

            return notes;
        }
    }

    public class NoteItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
