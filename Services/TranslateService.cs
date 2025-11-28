using System.Net;
using System.Text;
using System.Web;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using Newtonsoft.Json.Linq;

namespace freeload.Services
{
    /// <summary>
    /// 翻译服务 - 百度翻译API（带历史记录）
    /// </summary>
    public class TranslateService
    {
        private const string AppId = "20251127002507319";
        private const string SecretKey = "pAOw_YXMYmK0H1DzCB3s";
        private const string ApiUrl = "https://fanyi-api.baidu.com/api/trans/vip/translate";
        private readonly string _dbPath;

        public TranslateService()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls13;
            _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "translate.db");
            InitDatabase();
        }
        
        private void InitDatabase()
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS TranslateHistory (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SourceText TEXT NOT NULL,
                    TranslatedText TEXT NOT NULL,
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
                )";
            command.ExecuteNonQuery();
        }

        /// <summary>
        /// 翻译文本
        /// </summary>
        public async Task<string> TranslateAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            try
            {
                // 百度翻译API
                string from = IsEnglish(text) ? "en" : "zh";
                string to = from == "en" ? "zh" : "en";
                
                // 生成签名
                string salt = DateTime.Now.Ticks.ToString();
                string sign = ComputeMD5(AppId + text + salt + SecretKey);
                
                string url = $"{ApiUrl}?q={HttpUtility.UrlEncode(text)}&from={from}&to={to}&appid={AppId}&salt={salt}&sign={sign}";

                using var client = new WebClient();
                client.Encoding = Encoding.UTF8;
                
                var response = await client.DownloadStringTaskAsync(url);
                var json = JObject.Parse(response);

                // 检查错误
                if (json["error_code"] != null)
                {
                    return $"翻译失败: {json["error_msg"]}";
                }

                // 获取翻译结果
                var results = json["trans_result"] as JArray;
                if (results != null && results.Count > 0)
                {
                    var sb = new StringBuilder();
                    foreach (var item in results)
                    {
                        sb.AppendLine(item["dst"]?.ToString());
                    }
                    string result = sb.ToString().Trim();
                    
                    // 保存到历史记录
                    SaveToHistory(text, result);
                    
                    return result;
                }

                return "翻译失败: 无结果";
            }
            catch (Exception ex)
            {
                return $"翻译失败: {ex.Message}";
            }
        }
        
        private void SaveToHistory(string source, string translated)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO TranslateHistory (SourceText, TranslatedText) VALUES (@source, @translated)";
            command.Parameters.AddWithValue("@source", source);
            command.Parameters.AddWithValue("@translated", translated);
            command.ExecuteNonQuery();

            // 只保留最近200条
            var cleanCommand = connection.CreateCommand();
            cleanCommand.CommandText = @"
                DELETE FROM TranslateHistory 
                WHERE Id NOT IN (SELECT Id FROM TranslateHistory ORDER BY Id DESC LIMIT 200)";
            cleanCommand.ExecuteNonQuery();
        }
        
        public List<TranslateHistoryItem> GetHistory(int limit = 50)
        {
            var items = new List<TranslateHistoryItem>();

            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, SourceText, TranslatedText, CreatedAt FROM TranslateHistory ORDER BY Id DESC LIMIT @limit";
            command.Parameters.AddWithValue("@limit", limit);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                items.Add(new TranslateHistoryItem
                {
                    Id = reader.GetInt32(0),
                    SourceText = reader.GetString(1),
                    TranslatedText = reader.GetString(2),
                    CreatedAt = reader.GetDateTime(3)
                });
            }

            return items;
        }
        
        public void ClearHistory()
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            connection.Open();

            var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM TranslateHistory";
            command.ExecuteNonQuery();
        }

        private static string ComputeMD5(string input)
        {
            using var md5 = MD5.Create();
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            byte[] hash = md5.ComputeHash(bytes);
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }

        private bool IsEnglish(string text)
        {
            int englishCount = 0;
            int totalLetters = 0;

            foreach (char c in text)
            {
                if (char.IsLetter(c))
                {
                    totalLetters++;
                    if (c <= 127) englishCount++;
                }
            }

            return totalLetters > 0 && (double)englishCount / totalLetters > 0.5;
        }
    }
    
    public class TranslateHistoryItem
    {
        public int Id { get; set; }
        public string SourceText { get; set; } = string.Empty;
        public string TranslatedText { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
