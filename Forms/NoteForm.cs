using freeload.Services;

namespace freeload.Forms
{
    /// <summary>
    /// 快捷笔记窗口
    /// </summary>
    public class NoteForm : Form
    {
        private readonly NoteService _noteService;
        private readonly ListBox _noteList;
        private readonly TextBox _titleBox;
        private readonly TextBox _contentBox;
        private readonly TextBox _searchBox;
        private int _currentNoteId = -1;
        private bool _isModified = false;

        public NoteForm(NoteService noteService)
        {
            _noteService = noteService;

            // 窗口设置 - 悬浮框样式
            Text = "笔记";
            Size = new Size(450, 350);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            KeyPreview = true;
            BackColor = Color.FromArgb(45, 45, 48);
            Region = CreateRoundedRegion(450, 350, 10);

            // 左侧面板 - 笔记列表
            var leftPanel = new Panel
            {
                Location = new Point(5, 5),
                Size = new Size(130, 340),
                BackColor = Color.FromArgb(37, 37, 38)
            };
            Controls.Add(leftPanel);

            // 搜索框
            _searchBox = new TextBox
            {
                Location = new Point(3, 3),
                Size = new Size(124, 22),
                PlaceholderText = "搜索...",
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei", 8)
            };
            _searchBox.TextChanged += SearchBox_TextChanged;
            leftPanel.Controls.Add(_searchBox);

            // 新建按钮
            var newBtn = new Button
            {
                Text = "+ 新建",
                Location = new Point(3, 28),
                Size = new Size(124, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 122, 204),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei", 8)
            };
            newBtn.FlatAppearance.BorderSize = 0;
            newBtn.Click += NewBtn_Click;
            leftPanel.Controls.Add(newBtn);

            // 笔记列表
            _noteList = new ListBox
            {
                Location = new Point(3, 55),
                Size = new Size(124, 280),
                Font = new Font("Microsoft YaHei", 8),
                BorderStyle = BorderStyle.None,
                BackColor = Color.FromArgb(37, 37, 38),
                ForeColor = Color.White
            };
            _noteList.SelectedIndexChanged += NoteList_SelectedIndexChanged;
            leftPanel.Controls.Add(_noteList);

            // 右侧面板 - 编辑区
            var rightPanel = new Panel
            {
                Location = new Point(140, 5),
                Size = new Size(305, 340),
                BackColor = Color.FromArgb(45, 45, 48)
            };
            Controls.Add(rightPanel);

            // 标题
            _titleBox = new TextBox
            {
                Location = new Point(5, 5),
                Size = new Size(295, 25),
                Font = new Font("Microsoft YaHei", 10),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White,
                PlaceholderText = "标题 (可选)"
            };
            _titleBox.TextChanged += (s, e) => _isModified = true;
            rightPanel.Controls.Add(_titleBox);

            // 内容
            _contentBox = new TextBox
            {
                Location = new Point(5, 35),
                Size = new Size(295, 260),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Microsoft YaHei", 9),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(37, 37, 38),
                ForeColor = Color.White
            };
            _contentBox.TextChanged += (s, e) => _isModified = true;
            rightPanel.Controls.Add(_contentBox);

            // 底部按钮
            var saveBtn = new Button
            {
                Text = "保存",
                Location = new Point(5, 302),
                Size = new Size(50, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 122, 204),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei", 8)
            };
            saveBtn.FlatAppearance.BorderSize = 0;
            saveBtn.Click += SaveBtn_Click;
            rightPanel.Controls.Add(saveBtn);

            var deleteBtn = new Button
            {
                Text = "删除",
                Location = new Point(60, 302),
                Size = new Size(50, 25),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 65),
                ForeColor = Color.White,
                Font = new Font("Microsoft YaHei", 8)
            };
            deleteBtn.FlatAppearance.BorderSize = 0;
            deleteBtn.Click += DeleteBtn_Click;
            rightPanel.Controls.Add(deleteBtn);

            var tipLabel = new Label
            {
                Text = "Ctrl+S保存 | Esc关闭",
                Location = new Point(120, 306),
                AutoSize = true,
                ForeColor = Color.Gray,
                Font = new Font("Microsoft YaHei", 8)
            };
            rightPanel.Controls.Add(tipLabel);

            // 快捷键
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    SaveIfModified();
                    Hide();
                }
                else if (e.Control && e.KeyCode == Keys.S)
                {
                    SaveBtn_Click(s, e);
                    e.Handled = true;
                }
                else if (e.Control && e.KeyCode == Keys.N)
                {
                    NewBtn_Click(s, e);
                    e.Handled = true;
                }
            };

            // 失去焦点时保存并隐藏
            Deactivate += (s, e) =>
            {
                SaveIfModified();
                Hide();
            };

            LoadNotes();
        }

        private List<NoteItem> _notes = new();

        private void LoadNotes()
        {
            _notes = _noteService.GetAllNotes();
            RefreshNoteList();
        }

        private void RefreshNoteList()
        {
            _noteList.Items.Clear();
            foreach (var note in _notes)
            {
                string display = string.IsNullOrEmpty(note.Title)
                    ? (note.Content.Length > 20 ? note.Content.Substring(0, 20) + "..." : note.Content)
                    : note.Title;
                _noteList.Items.Add(display.Replace("\n", " ").Replace("\r", ""));
            }
        }

        private void SearchBox_TextChanged(object? sender, EventArgs e)
        {
            string keyword = _searchBox.Text.Trim();
            if (string.IsNullOrEmpty(keyword))
            {
                LoadNotes();
            }
            else
            {
                _notes = _noteService.SearchNotes(keyword);
                RefreshNoteList();
            }
        }

        private void NoteList_SelectedIndexChanged(object? sender, EventArgs e)
        {
            SaveIfModified();

            if (_noteList.SelectedIndex >= 0 && _noteList.SelectedIndex < _notes.Count)
            {
                var note = _notes[_noteList.SelectedIndex];
                _currentNoteId = note.Id;
                _titleBox.Text = note.Title;
                _contentBox.Text = note.Content;
                _isModified = false;
            }
        }

        private void NewBtn_Click(object? sender, EventArgs e)
        {
            SaveIfModified();
            _currentNoteId = -1;
            _titleBox.Clear();
            _contentBox.Clear();
            _contentBox.Focus();
            _isModified = false;
        }

        private void SaveBtn_Click(object? sender, EventArgs e)
        {
            SaveCurrentNote();
        }

        private void SaveCurrentNote()
        {
            string content = _contentBox.Text.Trim();
            if (string.IsNullOrEmpty(content))
                return;

            string title = _titleBox.Text.Trim();

            if (_currentNoteId == -1)
            {
                _currentNoteId = _noteService.AddNote(content, title);
            }
            else
            {
                _noteService.UpdateNote(_currentNoteId, content, title);
            }

            _isModified = false;
            LoadNotes();

            // 选中当前笔记
            for (int i = 0; i < _notes.Count; i++)
            {
                if (_notes[i].Id == _currentNoteId)
                {
                    _noteList.SelectedIndex = i;
                    break;
                }
            }
        }

        private void SaveIfModified()
        {
            if (_isModified && !string.IsNullOrEmpty(_contentBox.Text.Trim()))
            {
                SaveCurrentNote();
            }
        }

        private void DeleteBtn_Click(object? sender, EventArgs e)
        {
            if (_currentNoteId == -1)
                return;

            if (MessageBox.Show("确定要删除这条笔记吗？", "确认",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _noteService.DeleteNote(_currentNoteId);
                _currentNoteId = -1;
                _titleBox.Clear();
                _contentBox.Clear();
                _isModified = false;
                LoadNotes();
            }
        }

        public void ShowAndFocus()
        {
            LoadNotes();
            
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
            
            if (_notes.Count == 0)
            {
                _contentBox.Focus();
            }
            else
            {
                _noteList.Focus();
            }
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
                SaveIfModified();
                Hide();
            }
        }
    }
}
