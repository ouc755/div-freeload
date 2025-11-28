using NHotkey;
using NHotkey.WindowsForms;
using freeload.Services;
using freeload.Forms;

namespace freeload
{
    /// <summary>
    /// 主应用上下文 - 管理托盘图标和全局快捷键
    /// </summary>
    public class MainContext : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly ClipboardService _clipboardService;
        private readonly TranslateService _translateService;
        private readonly NoteService _noteService;
        private readonly ClipboardForm _clipboardForm;
        private readonly TranslateForm _translateForm;
        private readonly NoteForm _noteForm;

        public MainContext()
        {
            // 初始化服务
            _clipboardService = new ClipboardService();
            _translateService = new TranslateService();
            _noteService = new NoteService();

            // 初始化窗口（隐藏状态）
            _clipboardForm = new ClipboardForm(_clipboardService);
            _translateForm = new TranslateForm(_translateService);
            _noteForm = new NoteForm(_noteService);

            // 创建托盘图标
            _trayIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application, // 使用系统默认图标
                Text = "FreeLoad - 轻量工具箱",
                Visible = true,
                ContextMenuStrip = CreateContextMenu()
            };

            _trayIcon.DoubleClick += (s, e) => ShowClipboardHistory();

            // 注册全局快捷键
            RegisterHotkeys();

            // 启动剪贴板监听
            _clipboardService.Start();

            // 显示启动提示
            _trayIcon.ShowBalloonTip(2000, "FreeLoad 已启动", 
                "快捷键:\nCtrl+Shift+V - 剪贴板历史\nCtrl+Shift+T - 翻译\nCtrl+Shift+N - 笔记", 
                ToolTipIcon.Info);
        }

        private ContextMenuStrip CreateContextMenu()
        {
            var menu = new ContextMenuStrip();

            var clipboardItem = new ToolStripMenuItem("剪贴板历史 (&C)", null, (s, e) => ShowClipboardHistory());
            clipboardItem.ShortcutKeyDisplayString = "Ctrl+Shift+V";
            menu.Items.Add(clipboardItem);

            var translateItem = new ToolStripMenuItem("快速翻译 (&T)", null, (s, e) => ShowTranslate());
            translateItem.ShortcutKeyDisplayString = "Ctrl+Shift+T";
            menu.Items.Add(translateItem);

            var noteItem = new ToolStripMenuItem("快捷笔记 (&N)", null, (s, e) => ShowNote());
            noteItem.ShortcutKeyDisplayString = "Ctrl+Shift+N";
            menu.Items.Add(noteItem);

            menu.Items.Add(new ToolStripSeparator());

            menu.Items.Add(new ToolStripMenuItem("关于 (&A)", null, (s, e) =>
            {
                MessageBox.Show(
                    "FreeLoad v1.0\n\n" +
                    "一个轻量级的效率工具箱\n\n" +
                    "功能:\n" +
                    "• 剪贴板历史 (Ctrl+Shift+V)\n" +
                    "• 快速翻译 (Ctrl+Shift+T)\n" +
                    "• 快捷笔记 (Ctrl+Shift+N)",
                    "关于 FreeLoad",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }));

            menu.Items.Add(new ToolStripMenuItem("退出 (&X)", null, (s, e) => Exit()));

            return menu;
        }

        private void RegisterHotkeys()
        {
            try
            {
                // Ctrl+Shift+V - 剪贴板历史
                HotkeyManager.Current.AddOrReplace("ClipboardHistory", 
                    Keys.V | Keys.Control | Keys.Shift, ShowClipboardHistory);

                // Ctrl+Shift+T - 翻译
                HotkeyManager.Current.AddOrReplace("Translate", 
                    Keys.T | Keys.Control | Keys.Shift, ShowTranslate);

                // Ctrl+Shift+N - 笔记
                HotkeyManager.Current.AddOrReplace("Note", 
                    Keys.N | Keys.Control | Keys.Shift, ShowNote);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"注册快捷键失败: {ex.Message}\n\n可能与其他程序冲突，请检查。", 
                    "警告", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowClipboardHistory(object? sender, HotkeyEventArgs e)
        {
            ShowClipboardHistory();
            e.Handled = true;
        }

        private void ShowClipboardHistory()
        {
            if (_clipboardForm.Visible)
            {
                _clipboardForm.Hide();
            }
            else
            {
                _clipboardForm.ShowAndFocus();
            }
        }

        private void ShowTranslate(object? sender, HotkeyEventArgs e)
        {
            ShowTranslate();
            e.Handled = true;
        }

        private void ShowTranslate()
        {
            if (_translateForm.Visible)
            {
                _translateForm.Hide();
            }
            else
            {
                // 尝试获取当前选中的文本
                string? selectedText = null;
                try
                {
                    if (Clipboard.ContainsText())
                    {
                        // 可以选择自动翻译剪贴板内容
                    }
                }
                catch { }

                _translateForm.ShowAndFocus(selectedText);
            }
        }

        private void ShowNote(object? sender, HotkeyEventArgs e)
        {
            ShowNote();
            e.Handled = true;
        }

        private void ShowNote()
        {
            if (_noteForm.Visible)
            {
                _noteForm.Hide();
            }
            else
            {
                _noteForm.ShowAndFocus();
            }
        }

        private void Exit()
        {
            // 清理资源
            _clipboardService.Stop();
            _clipboardService.Dispose();
            
            HotkeyManager.Current.Remove("ClipboardHistory");
            HotkeyManager.Current.Remove("Translate");
            HotkeyManager.Current.Remove("Note");

            _trayIcon.Visible = false;
            _trayIcon.Dispose();

            _clipboardForm.Dispose();
            _translateForm.Dispose();
            _noteForm.Dispose();

            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _trayIcon?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
