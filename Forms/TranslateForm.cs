using freeload.Services;

namespace freeload.Forms
{
    /// <summary>
    /// 快速翻译窗口
    /// </summary>
    public class TranslateForm : Form
    {
        private readonly TranslateService _translateService;
        private readonly TextBox _inputBox;
        private readonly TextBox _outputBox;
        private readonly Button _translateBtn;
        private readonly Label _statusLabel;

        public TranslateForm(TranslateService translateService)
        {
            _translateService = translateService;

            // 窗口设置 - 悬浮框样式
            Text = "翻译";
            Size = new Size(320, 250);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            BackColor = Color.FromArgb(45, 45, 48);
            Region = CreateRoundedRegion(320, 250, 10);

            // 输入框
            _inputBox = new TextBox
            {
                Location = new Point(10, 10),
                Size = new Size(300, 70),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Microsoft YaHei", 9),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White
            };
            _inputBox.KeyDown += InputBox_KeyDown;
            Controls.Add(_inputBox);

            // 翻译按钮
            _translateBtn = new Button
            {
                Text = "翻译",
                Location = new Point(10, 88),
                Size = new Size(60, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 122, 204),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei", 9)
            };
            _translateBtn.FlatAppearance.BorderSize = 0;
            _translateBtn.Click += TranslateBtn_Click;
            Controls.Add(_translateBtn);

            // 状态标签
            _statusLabel = new Label
            {
                Text = "Ctrl+Enter 翻译",
                Location = new Point(80, 92),
                AutoSize = true,
                ForeColor = Color.Gray,
                Font = new Font("Microsoft YaHei", 8)
            };
            Controls.Add(_statusLabel);

            // 输出框
            _outputBox = new TextBox
            {
                Location = new Point(10, 120),
                Size = new Size(300, 80),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                ReadOnly = true,
                Font = new Font("Microsoft YaHei", 9),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(37, 37, 38),
                ForeColor = Color.LightGreen
            };
            Controls.Add(_outputBox);

            // 底部按钮
            var copyBtn = new Button
            {
                Text = "复制",
                Location = new Point(10, 210),
                Size = new Size(50, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei", 8)
            };
            copyBtn.FlatAppearance.BorderSize = 0;
            copyBtn.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(_outputBox.Text))
                {
                    Clipboard.SetText(_outputBox.Text);
                    _statusLabel.Text = "已复制";
                    _statusLabel.ForeColor = Color.LightGreen;
                }
            };
            Controls.Add(copyBtn);

            var clearBtn = new Button
            {
                Text = "清空",
                Location = new Point(65, 210),
                Size = new Size(50, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei", 8)
            };
            clearBtn.FlatAppearance.BorderSize = 0;
            clearBtn.Click += (s, e) =>
            {
                _inputBox.Clear();
                _outputBox.Clear();
                _statusLabel.Text = "Ctrl+Enter 翻译";
                _statusLabel.ForeColor = Color.Gray;
            };
            Controls.Add(clearBtn);
            
            // 历史按钮
            var historyBtn = new Button
            {
                Text = "历史",
                Location = new Point(260, 210),
                Size = new Size(50, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei", 8)
            };
            historyBtn.FlatAppearance.BorderSize = 0;
            historyBtn.Click += HistoryBtn_Click;
            Controls.Add(historyBtn);

            // Esc 关闭
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                    Hide();
            };

            // 失去焦点时隐藏
            Deactivate += (s, e) => Hide();
        }

        private void InputBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                TranslateBtn_Click(sender, e);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private async void TranslateBtn_Click(object? sender, EventArgs e)
        {
            string text = _inputBox.Text.Trim();
            if (string.IsNullOrEmpty(text))
            {
                _statusLabel.Text = "请输入要翻译的文本";
                return;
            }

            _translateBtn.Enabled = false;
            _statusLabel.Text = "翻译中...";
            _statusLabel.ForeColor = Color.Blue;

            try
            {
                string result = await _translateService.TranslateAsync(text);
                _outputBox.Text = result;
                _statusLabel.Text = "翻译完成";
                _statusLabel.ForeColor = Color.Green;
            }
            catch (Exception ex)
            {
                _statusLabel.Text = $"翻译失败: {ex.Message}";
                _statusLabel.ForeColor = Color.Red;
            }
            finally
            {
                _translateBtn.Enabled = true;
            }
        }
        
        private void HistoryBtn_Click(object? sender, EventArgs e)
        {
            var history = _translateService.GetHistory(20);
            if (history.Count == 0)
            {
                MessageBox.Show("暂无翻译历史", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            
            // 创建历史记录菜单
            var menu = new ContextMenuStrip();
            menu.BackColor = Color.FromArgb(45, 45, 48);
            menu.ForeColor = Color.White;
            
            foreach (var item in history)
            {
                string sourcePreview = item.SourceText.Length > 30 
                    ? item.SourceText.Substring(0, 30) + "..." 
                    : item.SourceText;
                string transPreview = item.TranslatedText.Length > 30 
                    ? item.TranslatedText.Substring(0, 30) + "..." 
                    : item.TranslatedText;
                    
                var menuItem = new ToolStripMenuItem($"{sourcePreview} → {transPreview}");
                menuItem.Tag = item;
                menuItem.Click += (s, args) =>
                {
                    var historyItem = (TranslateHistoryItem)((ToolStripMenuItem)s!).Tag!;
                    _inputBox.Text = historyItem.SourceText;
                    _outputBox.Text = historyItem.TranslatedText;
                };
                menu.Items.Add(menuItem);
            }
            
            menu.Items.Add(new ToolStripSeparator());
            var clearItem = new ToolStripMenuItem("清空历史");
            clearItem.Click += (s, args) =>
            {
                if (MessageBox.Show("确定清空所有翻译历史？", "确认", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    _translateService.ClearHistory();
                }
            };
            menu.Items.Add(clearItem);
            
            menu.Show(this, new Point(260, 235));
        }

        public void ShowAndFocus(string? initialText = null)
        {
            if (!string.IsNullOrEmpty(initialText))
            {
                _inputBox.Text = initialText;
            }
            
            // 显示在鼠标位置附近
            var mousePos = Cursor.Position;
            var screen = Screen.FromPoint(mousePos).WorkingArea;
            
            int x = mousePos.X - Width / 2;
            int y = mousePos.Y - 20;
            
            if (x < screen.Left) x = screen.Left;
            if (x + Width > screen.Right) x = screen.Right - Width;
            if (y < screen.Top) y = screen.Top;
            if (y + Height > screen.Bottom) y = screen.Bottom - Height;
            
            Location = new Point(x, y);
            Show();
            _inputBox.Focus();
        }

        private static System.Drawing.Region CreateRoundedRegion(int width, int height, int radius)
        {
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(0, 0, radius * 2, radius * 2, 180, 90);
            path.AddArc(width - radius * 2, 0, radius * 2, radius * 2, 270, 90);
            path.AddArc(width - radius * 2, height - radius * 2, radius * 2, radius * 2, 0, 90);
            path.AddArc(0, height - radius * 2, radius * 2, radius * 2, 90, 90);
            path.CloseAllFigures();
            return new System.Drawing.Region(path);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
        }
    }
}
