using Microsoft.Data.Sqlite;

namespace freeload.Services
{
    /// <summary>
    /// 剪贴板历史服务 - 监听并记录剪贴板内容（支持文字和图片）
    /// </summary>
    public class ClipboardService : IDisposable
    {
        private readonly string _dbPath;
        private readonly string _imagePath;
        private readonly System.Windows.Forms.Timer _timer;
        private string _lastContentHash = string.Empty;

        public event Action<string>? OnNewClip;

        public ClipboardService()
        {
            _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "clipboard.db");
            _imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "clipboard_images");
            
            // 创建图片存储目录
            if (!Directory.Exists(_imagePath))
            {
                Directory.CreateDirectory(_imagePath);
            }
            
            InitDatabase();

            // 使用定时器轮询剪贴板（比钩子更稳定）
            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 500; // 每500ms检查一次
            _timer.Tick += CheckClipboard;
        }

        private void InitDatabase()
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS ClipboardHistory (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Content TEXT NOT NULL,
                    ContentType TEXT DEFAULT 'text',
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
                )";
            command.ExecuteNonQuery();
            
            // 添加 ContentType 列（如果不存在）
            try
            {
                var alterCommand = connection.CreateCommand();
                alterCommand.CommandText = "ALTER TABLE ClipboardHistory ADD COLUMN ContentType TEXT DEFAULT 'text'";
                alterCommand.ExecuteNonQuery();
            }
            catch { /* 列已存在 */ }
        }

        public void Start()
        {
            _timer.Start();
        }

        public void Stop()
        {
            _timer.Stop();
        }

        private void CheckClipboard(object? sender, EventArgs e)
        {
            try
            {
                string currentHash = "";
                
                if (Clipboard.ContainsText())
                {
                    string text = Clipboard.GetText();
                    currentHash = "text:" + text.GetHashCode();
                    
                    if (currentHash != _lastContentHash)
                    {
                        _lastContentHash = currentHash;
                        SaveToDatabase(text, "text");
                        OnNewClip?.Invoke(text);
                    }
                }
                else if (Clipboard.ContainsImage())
                {
                    var image = Clipboard.GetImage();
                    if (image != null)
                    {
                        // 用图片内容生成哈希，避免重复保存
                        string imageHash = GetImageHash(image);
                        currentHash = "image:" + imageHash;
                        
                        if (currentHash != _lastContentHash)
                        {
                            _lastContentHash = currentHash;
                            string imageName = $"clip_{DateTime.Now:yyyyMMdd_HHmmss}.png";
                            string fullPath = Path.Combine(_imagePath, imageName);
                            image.Save(fullPath, System.Drawing.Imaging.ImageFormat.Png);
                            SaveToDatabase(fullPath, "image");
                            OnNewClip?.Invoke("[图片]");
                        }
                    }
                }
            }
            catch
            {
                // 剪贴板被其他程序占用时忽略
            }
        }

        private void SaveToDatabase(string content, string contentType)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO ClipboardHistory (Content, ContentType) VALUES (@content, @type)";
            command.Parameters.AddWithValue("@content", content);
            command.Parameters.AddWithValue("@type", contentType);
            command.ExecuteNonQuery();

            // 只保留最近500条
            var cleanCommand = connection.CreateCommand();
            cleanCommand.CommandText = @"
                DELETE FROM ClipboardHistory 
                WHERE Id NOT IN (SELECT Id FROM ClipboardHistory ORDER BY Id DESC LIMIT 500)";
            cleanCommand.ExecuteNonQuery();
        }

        public List<ClipboardItem> GetHistory(int limit = 50)
        {
            var items = new List<ClipboardItem>();

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, Content, ContentType, CreatedAt FROM ClipboardHistory ORDER BY Id DESC LIMIT @limit";
            command.Parameters.AddWithValue("@limit", limit);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                items.Add(new ClipboardItem
                {
                    Id = reader.GetInt32(0),
                    Content = reader.GetString(1),
                    ContentType = reader.IsDBNull(2) ? "text" : reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3)
                });
            }

            return items;
        }
        
        public Image? GetImage(string imagePath)
        {
            if (File.Exists(imagePath))
            {
                return Image.FromFile(imagePath);
            }
            return null;
        }
        
        private static string GetImageHash(Image image)
        {
            // 简单哈希：用图片尺寸和部分像素值
            using var bitmap = new Bitmap(image);
            int hash = image.Width * 10000 + image.Height;
            
            // 采样几个像素点
            int stepX = Math.Max(1, bitmap.Width / 10);
            int stepY = Math.Max(1, bitmap.Height / 10);
            
            for (int x = 0; x < bitmap.Width; x += stepX)
            {
                for (int y = 0; y < bitmap.Height; y += stepY)
                {
                    var pixel = bitmap.GetPixel(x, y);
                    hash = hash * 31 + pixel.ToArgb();
                }
            }
            
            return hash.ToString("X");
        }

        public void DeleteItem(int id)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM ClipboardHistory WHERE Id = @id";
            command.Parameters.AddWithValue("@id", id);
            command.ExecuteNonQuery();
        }

        public void ClearAll()
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM ClipboardHistory";
            command.ExecuteNonQuery();
        }

        public void Dispose()
        {
            _timer.Stop();
            _timer.Dispose();
        }
    }

    public class ClipboardItem
    {
        public int Id { get; set; }
        public string Content { get; set; } = string.Empty;
        public string ContentType { get; set; } = "text";
        public DateTime CreatedAt { get; set; }
        
        public bool IsImage => ContentType == "image";
    }
}
