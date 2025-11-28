using freeload.Services;

namespace freeload.Forms
{
    /// <summary>
    /// 剪贴板历史窗口
    /// </summary>
    public class ClipboardForm : Form
    {
        private readonly ClipboardService _clipboardService;
        private readonly ListBox _listBox;
        private readonly TextBox _searchBox;
        private readonly PictureBox _previewBox;
        private readonly Panel _previewPanel;
        private List<ClipboardItem> _items = new();

        public ClipboardForm(ClipboardService clipboardService)
        {
            _clipboardService = clipboardService;
            
            // 窗口设置 - 悬浮框样式
            Text = "剪贴板历史";
            Size = new Size(350, 320);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            BackColor = Color.FromArgb(45, 45, 48);
            
            // 添加圆角和阴影效果
            Region = CreateRoundedRegion(350, 320, 10);
            
            // 搜索框
            _searchBox = new TextBox
            {
                Location = new Point(10, 10),
                Size = new Size(330, 25),
                PlaceholderText = "搜索... (Esc关闭)",
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei", 9)
            };
            _searchBox.TextChanged += SearchBox_TextChanged;
            Controls.Add(_searchBox);

            // 列表
            _listBox = new ListBox
            {
                Location = new Point(10, 42),
                Size = new Size(330, 230),
                Font = new Font("Microsoft YaHei", 9),
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(37, 37, 38),
                ForeColor = Color.White
            };
            _listBox.DoubleClick += ListBox_DoubleClick;
            _listBox.KeyDown += ListBox_KeyDown;
            _listBox.SelectedIndexChanged += ListBox_SelectedIndexChanged;
            Controls.Add(_listBox);
            
            // 图片预览面板（初始隐藏）
            _previewPanel = new Panel
            {
                Location = new Point(360, 10),
                Size = new Size(200, 200),
                BackColor = Color.FromArgb(37, 37, 38),
                Visible = false
            };
            Controls.Add(_previewPanel);
            
            _previewBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(37, 37, 38)
            };
            _previewPanel.Controls.Add(_previewBox);
            
            // 右键选中图片显示预览
            _listBox.MouseDown += ListBox_MouseDown;

            // 底部提示
            var tipLabel = new Label
            {
                Text = "双击复制 | 右键预览图片 | Del删除",
                Location = new Point(10, 280),
                Size = new Size(250, 20),
                ForeColor = Color.Gray,
                Font = new Font("Microsoft YaHei", 8)
            };
            Controls.Add(tipLabel);

            // 清空按钮
            var btnClear = new Button
            {
                Text = "清空",
                Location = new Point(280, 278),
                Size = new Size(55, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei", 8)
            };
            btnClear.FlatAppearance.BorderSize = 0;
            btnClear.Click += BtnClear_Click;
            Controls.Add(btnClear);

            // 快捷键
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                    Hide();
            };

            // 失去焦点时隐藏
            Deactivate += (s, e) => Hide();

            LoadHistory();
        }

        private void LoadHistory()
        {
            _items = _clipboardService.GetHistory();
            RefreshList();
        }

        private void RefreshList()
        {
            _listBox.Items.Clear();
            foreach (var item in _items)
            {
                string display;
                if (item.IsImage)
                {
                    display = "🖼️ [图片] " + Path.GetFileName(item.Content);
                }
                else
                {
                    display = item.Content.Length > 50 
                        ? item.Content.Substring(0, 50).Replace("\n", " ").Replace("\r", "") + "..."
                        : item.Content.Replace("\n", " ").Replace("\r", "");
                }
                _listBox.Items.Add(display);
            }
        }

        private void SearchBox_TextChanged(object? sender, EventArgs e)
        {
            string keyword = _searchBox.Text.ToLower();
            if (string.IsNullOrEmpty(keyword))
            {
                LoadHistory();
            }
            else
            {
                _items = _clipboardService.GetHistory()
                    .Where(x => !x.IsImage && x.Content.ToLower().Contains(keyword))
                    .ToList();
                RefreshList();
            }
        }
        
        private void ListBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_listBox.SelectedIndex >= 0 && _listBox.SelectedIndex < _items.Count)
            {
                var item = _items[_listBox.SelectedIndex];
                if (item.IsImage)
                {
                    // 显示图片预览
                    var image = _clipboardService.GetImage(item.Content);
                    if (image != null)
                    {
                        _previewBox.Image?.Dispose();
                        _previewBox.Image = image;
                        _previewPanel.Visible = true;
                        // 扩展窗口宽度
                        Size = new Size(570, 320);
                        Region = CreateRoundedRegion(570, 320, 10);
                    }
                }
                else
                {
                    // 隐藏预览
                    _previewPanel.Visible = false;
                    Size = new Size(350, 320);
                    Region = CreateRoundedRegion(350, 320, 10);
                }
            }
        }
        
        private void ListBox_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                int index = _listBox.IndexFromPoint(e.Location);
                if (index >= 0 && index < _items.Count && _items[index].IsImage)
                {
                    _listBox.SelectedIndex = index;
                    // 直接触发选中事件显示右侧预览
                }
            }
        }

        private void ListBox_DoubleClick(object? sender, EventArgs e)
        {
            CopySelected();
        }

        private void ListBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CopySelected();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete)
            {
                DeleteSelected();
                e.Handled = true;
            }
        }

        private void CopySelected()
        {
            if (_listBox.SelectedIndex >= 0 && _listBox.SelectedIndex < _items.Count)
            {
                var item = _items[_listBox.SelectedIndex];
                
                if (item.IsImage)
                {
                    var image = _clipboardService.GetImage(item.Content);
                    if (image != null)
                    {
                        Clipboard.SetImage(image);
                    }
                }
                else
                {
                    Clipboard.SetText(item.Content);
                }
                Hide();
            }
        }

        private void DeleteSelected()
        {
            if (_listBox.SelectedIndex >= 0 && _listBox.SelectedIndex < _items.Count)
            {
                var item = _items[_listBox.SelectedIndex];
                _clipboardService.DeleteItem(item.Id);
                LoadHistory();
            }
        }

        private void BtnClear_Click(object? sender, EventArgs e)
        {
            if (MessageBox.Show("确定要清空所有剪贴板历史吗？", "确认", 
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _clipboardService.ClearAll();
                LoadHistory();
            }
        }

        public void ShowAndFocus()
        {
            LoadHistory();
            // 显示在鼠标位置附近
            var mousePos = Cursor.Position;
            var screen = Screen.FromPoint(mousePos).WorkingArea;
            
            int x = mousePos.X - Width / 2;
            int y = mousePos.Y - 20;
            
            // 确保不超出屏幕
            if (x < screen.Left) x = screen.Left;
            if (x + Width > screen.Right) x = screen.Right - Width;
            if (y < screen.Top) y = screen.Top;
            if (y + Height > screen.Bottom) y = screen.Bottom - Height;
            
            Location = new Point(x, y);
            Show();
            _searchBox.Focus();
            _searchBox.SelectAll();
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
