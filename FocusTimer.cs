using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class FocusSession
{
    public const int DurationMinutes = 25;
    public const int TotalSeconds = DurationMinutes * 60;
}

// 专注窗口自己的小设置：背景虚化程度和顶部提示条的位置。
// 单独存一个文件，避免影响快捷清单和除草器的数据格式。
internal sealed class FocusSettings
{
    private const string Header = "monotask-focus-settings-v1";
    private readonly string filePath;

    public int Blur = 50;
    public int TopBarX = int.MinValue;
    public int TopBarY = int.MinValue;

    public FocusSettings()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FloatingTodoWidgets");
        Directory.CreateDirectory(dir);
        filePath = Path.Combine(dir, "focus-settings.dat");
    }

    public void Load()
    {
        try
        {
            if (!File.Exists(filePath)) return;
            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.StartsWith("blur=", StringComparison.Ordinal))
                {
                    int value;
                    if (int.TryParse(line.Substring(5), out value))
                    {
                        Blur = Math.Max(0, Math.Min(100, value));
                    }
                }
                else if (line.StartsWith("topx=", StringComparison.Ordinal))
                {
                    int value;
                    if (int.TryParse(line.Substring(5), out value)) TopBarX = value;
                }
                else if (line.StartsWith("topy=", StringComparison.Ordinal))
                {
                    int value;
                    if (int.TryParse(line.Substring(5), out value)) TopBarY = value;
                }
            }
        }
        catch
        {
        }
    }

    public void Save()
    {
        try
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(Header);
            builder.AppendLine("blur=" + Blur.ToString());
            if (TopBarX != int.MinValue) builder.AppendLine("topx=" + TopBarX.ToString());
            if (TopBarY != int.MinValue) builder.AppendLine("topy=" + TopBarY.ToString());
            File.WriteAllText(filePath, builder.ToString(), new UTF8Encoding(false));
        }
        catch
        {
        }
    }
}


internal sealed class FocusForm : FloatingWidgetForm
{
    private readonly FocusDial dial;
    private readonly ActionButton action;
    private readonly WidgetNotice notice;
    private readonly System.Windows.Forms.Timer ticker;
    private readonly System.Windows.Forms.Timer previewTimer;
    private readonly FocusSettings settings;
    private readonly BlurSlider blur;

    private FocusWallpaperForm wallpaper;
    private FocusTopBar topBar;
    private DesktopEscapeWatcher escapeWatcher;
    private DateTime endTime;
    private bool running;
    private string task = "";

    public FocusForm()
        : base(WidgetThemes.Focus, new WidgetStorage("focus-timer"),
            "专注", "25 分钟 · 桌面壁纸模式")
    {
        settings = new FocusSettings();
        settings.Load();

        ClientSize = new Size(S(364), S(436));

        dial = new FocusDial(T);
        dial.SetBounds(S(12), S(62), S(340), S(250));
        Controls.Add(dial);

        blur = new BlurSlider(T);
        blur.Value = settings.Blur;
        blur.SetBounds(S(12), S(316), S(340), S(50));
        blur.ValueCommitted += delegate
        {
            settings.Blur = blur.Value;
            settings.Save();
        };
        Controls.Add(blur);

        action = new ActionButton(T);
        action.Label = "开始专注";
        action.SetBounds(S(12), S(372), S(340), S(44));
        action.Click += delegate { StartFocus(); };
        Controls.Add(action);

        notice = new WidgetNotice(T);
        notice.Dismissed += delegate { RefreshPreview(); action.Focus(); };
        Controls.Add(notice);

        ticker = new System.Windows.Forms.Timer();
        ticker.Interval = 250;
        ticker.Tick += delegate { Tick(); };

        previewTimer = new System.Windows.Forms.Timer();
        previewTimer.Interval = 3000;
        previewTimer.Tick += delegate
        {
            if (!running) RefreshPreview();
        };
    }

    protected override Point GetDefaultLocation()
    {
        // 快捷清单和除草器分别常驻右上和右侧，专注窗口首次打开放在屏幕中间，
        // 避免被它们挡住；之后会记住用户拖动后的位置。
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        return new Point(
            area.Left + (area.Width - Width) / 2,
            area.Top + (area.Height - Height) / 2);
    }

    protected override void OnStateReady()
    {
        dial.SetReady();
        RefreshPreview();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        previewTimer.Start();
        action.Focus();
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        if (!running) RefreshPreview();
    }

    private void RefreshPreview()
    {
        task = FocusSource.CurrentTask();
        dial.TaskText = task;
        dial.Invalidate();
    }

    private void StartFocus()
    {
        if (running) return;
        RefreshPreview();
        if (task.Length == 0)
        {
            notice.ShowNotice("快捷清单里还没有待办，先添加一项再开始专注", this);
            return;
        }

        running = true;
        previewTimer.Stop();
        dial.SetReady();
        action.Label = "专注中…";
        action.Enabled = false;
        blur.Enabled = false;

        Rectangle focusScreen = Screen.FromControl(this).Bounds;
        Rectangle virtualBounds = SystemInformation.VirtualScreen;
        endTime = DateTime.UtcNow.AddSeconds(FocusSession.TotalSeconds);
        int blurPercent = blur.Value;

        // 先把主窗口藏起来，桌面上只留下壁纸层和顶部提示条。
        Hide();

        try
        {
            FocusWallpaperForm wall = new FocusWallpaperForm(T,
                virtualBounds, focusScreen, task, blurPercent);
            wallpaper = wall;
            wall.FormClosed += delegate
            {
                if (wallpaper == wall)
                {
                    wallpaper = null;
                    FinishFocus();
                }
            };
            wall.Show();

            Point? savedBar = null;
            if (settings.TopBarX != int.MinValue && settings.TopBarY != int.MinValue)
            {
                savedBar = new Point(settings.TopBarX, settings.TopBarY);
            }
            FocusTopBar bar = new FocusTopBar(T, focusScreen, task, savedBar);
            topBar = bar;
            bar.FinishRequested += delegate { FinishFocus(); };
            bar.Moved += delegate
            {
                if (bar.IsDisposed) return;
                settings.TopBarX = bar.Left;
                settings.TopBarY = bar.Top;
                settings.Save();
            };
            bar.FormClosed += delegate
            {
                if (topBar == bar)
                {
                    topBar = null;
                    FinishFocus();
                }
            };
            bar.Show();
            bar.UpdateTime(FocusSession.TotalSeconds, false);

            ticker.Start();
            escapeWatcher = new DesktopEscapeWatcher(delegate
            {
                try { BeginInvoke(new Action(FinishFocus)); }
                catch { }
            });
        }
        catch
        {
            // 壁纸层或提示条创建失败时不要让主窗口一直藏着。
            FinishFocus();
        }
    }

    private void Tick()
    {
        if (wallpaper == null && topBar == null)
        {
            ticker.Stop();
            return;
        }

        double remaining = (endTime - DateTime.UtcNow).TotalSeconds;
        if (remaining <= 0.0)
        {
            ticker.Stop();
            if (wallpaper != null) wallpaper.UpdateTime(0, true);
            if (topBar != null) topBar.UpdateTime(0, true);
            PlayDoneSound();
            return;
        }

        int seconds = (int)Math.Ceiling(remaining);
        if (seconds < 0) seconds = 0;
        if (seconds > FocusSession.TotalSeconds) seconds = FocusSession.TotalSeconds;
        if (wallpaper != null) wallpaper.UpdateTime(seconds, false);
        if (topBar != null) topBar.UpdateTime(seconds, false);
    }

    private void FinishFocus()
    {
        if (!running) return;
        running = false;
        ticker.Stop();

        DesktopEscapeWatcher watcher = escapeWatcher;
        escapeWatcher = null;
        if (watcher != null) watcher.Dispose();

        FocusTopBar bar = topBar;
        FocusWallpaperForm wall = wallpaper;
        topBar = null;
        wallpaper = null;
        if (bar != null) bar.Close();
        if (wall != null) wall.Close();

        action.Enabled = true;
        action.Label = "开始专注";
        blur.Enabled = true;
        dial.SetReady();
        Show();
        EnsureTopMostApplied();
        Activate();
        RefreshPreview();
        previewTimer.Start();
        action.Focus();
    }

    private static void PlayDoneSound()
    {
        try
        {
            SystemSounds.Asterisk.Play();
        }
        catch
        {
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        ticker.Stop();
        previewTimer.Stop();
        ticker.Dispose();
        previewTimer.Dispose();
        settings.Blur = blur.Value;
        settings.Save();
        if (escapeWatcher != null)
        {
            escapeWatcher.Dispose();
            escapeWatcher = null;
        }
        if (topBar != null)
        {
            FocusTopBar bar = topBar;
            topBar = null;
            bar.Close();
        }
        if (wallpaper != null)
        {
            FocusWallpaperForm wall = wallpaper;
            wallpaper = null;
            wall.Close();
        }
        base.OnFormClosing(e);
    }
}

internal sealed class FocusDial : Control
{
    private readonly WidgetTheme T;
    private string taskText = "";
    private int remainingSeconds = FocusSession.TotalSeconds;
    private bool completed;

    public FocusDial(WidgetTheme theme)
    {
        T = theme;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = T.Bg;
        TabStop = false;
    }

    public string TaskText
    {
        get { return taskText; }
        set { taskText = value == null ? "" : value; }
    }

    public void SetReady()
    {
        remainingSeconds = FocusSession.TotalSeconds;
        completed = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush bg = new SolidBrush(T.Bg))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        int diameter = Ui.Px(190);
        if (diameter > Width - Ui.Px(16)) diameter = Width - Ui.Px(16);
        float cx = Width / 2f;
        float top = Ui.Px(3);
        RectangleF ring = new RectangleF(cx - diameter / 2f, top, diameter, diameter);
        double fraction = completed
            ? 1.0
            : (double)remainingSeconds / FocusSession.TotalSeconds;

        FocusVisual.DrawRing(g, T, ring, fraction,
            FocusVisual.FormatTime(remainingSeconds), completed);

        int labelTop = (int)Math.Round(ring.Bottom) + Ui.Px(6);
        if (taskText.Length == 0)
        {
            TextRenderer.DrawText(g, "快捷清单里还没有待办", WidgetFonts.Note,
                new Rectangle(0, labelTop, Width, Ui.Px(18)),
                Ui.Mix(T.Muted, T.Danger, 0.28f),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "先添加一项，再开始专注", WidgetFonts.Note,
                new Rectangle(0, labelTop + Ui.Px(20), Width, Ui.Px(18)),
                T.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix);
        }
        else
        {
            TextRenderer.DrawText(g, "正在专注于", WidgetFonts.Note,
                new Rectangle(0, labelTop, Width, Ui.Px(16)),
                T.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, taskText, WidgetFonts.Task,
                new Rectangle(Ui.Px(10), labelTop + Ui.Px(17),
                    Width - Ui.Px(20), Ui.Px(24)),
                T.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        base.OnPaint(e);
    }
}

// 专注窗口里的「桌面壁纸虚化」拖动条：0 表示不虚化，100 表示最强。
// 只保存在本地，不会影响快捷清单和除草器。
internal sealed class BlurSlider : Control
{
    private readonly WidgetTheme T;
    private int value = 50;
    private bool dragging;

    public event EventHandler ValueChanged;
    public event EventHandler ValueCommitted;

    public BlurSlider(WidgetTheme theme)
    {
        T = theme;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = T.Bg;
        TabStop = false;
        Cursor = Cursors.Hand;
    }

    public int Value
    {
        get { return value; }
        set
        {
            int next = Math.Max(0, Math.Min(100, value));
            if (next == this.value) return;
            this.value = next;
            Invalidate();
            EventHandler handler = ValueChanged;
            if (handler != null) handler(this, EventArgs.Empty);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush bg = new SolidBrush(T.Bg))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        int labelHeight = Ui.Px(20);
        TextFormatFlags flags = TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(g, "桌面壁纸虚化", WidgetFonts.Note,
            new Rectangle(0, 0, Width, labelHeight), T.Muted,
            flags | TextFormatFlags.Left);
        TextRenderer.DrawText(g, value.ToString() + "%", WidgetFonts.Note,
            new Rectangle(0, 0, Width, labelHeight), T.Accent,
            flags | TextFormatFlags.Right);

        int pad = Ui.Px(8);
        int trackHeight = Math.Max(4, Ui.Px(6));
        int trackTop = labelHeight + Ui.Px(8);
        RectangleF track = new RectangleF(pad, trackTop,
            Math.Max(1, Width - pad * 2), trackHeight);
        using (SolidBrush fill = new SolidBrush(Ui.Alpha(T.Border, 190)))
        {
            Ui.FillRound(g, fill, track, trackHeight / 2f);
        }

        float fraction = value / 100f;
        if (fraction > 0.001f)
        {
            RectangleF bar = new RectangleF(track.X, track.Y,
                Math.Max(track.Height, track.Width * fraction), track.Height);
            using (SolidBrush fill = new SolidBrush(T.Accent))
            {
                Ui.FillRound(g, fill, bar, trackHeight / 2f);
            }
        }

        float knobRadius = Math.Max(5f, Ui.Px(7));
        float knobX = track.X + track.Width * fraction;
        knobX = Math.Max(track.X + knobRadius, Math.Min(track.Right - knobRadius, knobX));
        float knobY = track.Y + track.Height / 2f;
        using (SolidBrush fill = new SolidBrush(T.Text))
        {
            g.FillEllipse(fill, knobX - knobRadius, knobY - knobRadius,
                knobRadius * 2f, knobRadius * 2f);
        }
        using (Pen border = new Pen(T.Accent, Math.Max(1.4f, 1.5f * Ui.Scale)))
        {
            g.DrawEllipse(border, knobX - knobRadius, knobY - knobRadius,
                knobRadius * 2f, knobRadius * 2f);
        }

        base.OnPaint(e);
    }

    private void SetFromX(int x)
    {
        int pad = Ui.Px(8);
        int width = Math.Max(1, Width - pad * 2);
        int next = (int)Math.Round((x - pad) * 100.0 / width);
        Value = next;
    }

    private void Commit()
    {
        EventHandler handler = ValueCommitted;
        if (handler != null) handler(this, EventArgs.Empty);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            dragging = true;
            Capture = true;
            SetFromX(e.X);
            return;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (dragging && e.Button == MouseButtons.Left)
        {
            SetFromX(e.X);
            return;
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && dragging)
        {
            dragging = false;
            Capture = false;
            SetFromX(e.X);
            Commit();
            return;
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (dragging && !Capture)
        {
            dragging = false;
            Commit();
        }
    }

    protected override bool IsInputKey(Keys keyData)
    {
        if (keyData == Keys.Left || keyData == Keys.Right ||
            keyData == Keys.Home || keyData == Keys.End)
        {
            return true;
        }
        return base.IsInputKey(keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down)
        {
            Value -= 5;
            Commit();
            e.Handled = true;
            return;
        }
        if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up)
        {
            Value += 5;
            Commit();
            e.Handled = true;
            return;
        }
        if (e.KeyCode == Keys.Home)
        {
            Value = 0;
            Commit();
            e.Handled = true;
            return;
        }
        if (e.KeyCode == Keys.End)
        {
            Value = 100;
            Commit();
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }
}

internal static class FocusVisual
{
    public static string FormatTime(int seconds)
    {
        if (seconds < 0) seconds = 0;
        int minutes = seconds / 60;
        int rest = seconds % 60;
        return minutes.ToString("00") + ":" + rest.ToString("00");
    }

    public static void DrawRing(Graphics g, WidgetTheme theme, RectangleF ring,
        double fraction, string time, bool completed)
    {
        if (fraction < 0.0) fraction = 0.0;
        if (fraction > 1.0) fraction = 1.0;

        float thickness = Ui.Px(9);
        using (Pen track = new Pen(theme.Border, thickness))
        {
            track.StartCap = LineCap.Round;
            track.EndCap = LineCap.Round;
            g.DrawEllipse(track, ring);
        }

        if (fraction > 0.001)
        {
            Color color = theme.Accent;
            using (Pen arc = new Pen(color, thickness))
            {
                arc.StartCap = LineCap.Round;
                arc.EndCap = LineCap.Round;
                if (fraction >= 0.9999)
                {
                    g.DrawEllipse(arc, ring);
                }
                else
                {
                    g.DrawArc(arc, ring, -90f, (float)(360.0 * fraction));
                }
            }
        }

        Color textColor = completed ? theme.Accent : theme.Text;
        TextRenderer.DrawText(g, time, WidgetFonts.Timer, Rectangle.Round(ring),
            textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix);
    }
}

internal static class FocusSource
{
    // 快捷清单第一条就是优先级最高的待办；每次从磁盘读取，清单进程刚添加的也能拿到。
    public static string CurrentTask()
    {
        try
        {
            WidgetStorage quick = new WidgetStorage("quick-list");
            quick.Load();
            for (int i = 0; i < quick.Items.Count; i++)
            {
                string text = quick.Items[i].Text;
                if (text == null) continue;
                text = text.Trim();
                if (text.Length > 0) return text;
            }
        }
        catch
        {
        }
        return "";
    }
}

// 把当前桌面壁纸铺满屏幕，再做缩放模糊、压暗和淡蓝色叠加，
// 生成专注时使用的背景图。每次开始专注时重新生成，换壁纸后自动跟着变。
internal static class WallpaperBackdrop
{
    private const int SPI_GETDESKWALLPAPER = 0x0073;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SystemParametersInfo(
        int action, int param, StringBuilder value, int winIni);

    // 自动提取壁纸：优先当前壁纸路径，读不到时依次尝试系统转码缓存
    // 和主题缓存，兼容幻灯片、Windows 聚焦等没有直接文件路径的情况。
    public static string CurrentPath()
    {
        string path = Clean(QuerySystemWallpaper());
        if (Usable(path)) return path;

        path = Clean(QueryRegistryWallpaper());
        if (Usable(path)) return path;

        string appData = Environment.GetFolderPath(
            Environment.SpecialFolder.ApplicationData);
        if (appData.Length > 0)
        {
            // 系统把当前壁纸（包括幻灯片/聚焦）渲染成这个缓存文件。
            path = Path.Combine(appData,
                @"Microsoft\Windows\Themes\TranscodedWallpaper");
            if (Usable(path)) return path;

            path = NewestCachedWallpaper(
                Path.Combine(appData, @"Microsoft\Windows\Themes\CachedFiles"));
            if (Usable(path)) return path;
        }

        return "";
    }

    private static string QuerySystemWallpaper()
    {
        try
        {
            StringBuilder value = new StringBuilder(1024);
            if (SystemParametersInfo(SPI_GETDESKWALLPAPER, value.Capacity, value, 0))
            {
                return value.ToString();
            }
        }
        catch
        {
        }
        return "";
    }

    private static string QueryRegistryWallpaper()
    {
        try
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                @"Control Panel\Desktop"))
            {
                if (key != null) return key.GetValue("WallPaper") as string;
            }
        }
        catch
        {
        }
        return "";
    }

    private static string NewestCachedWallpaper(string folder)
    {
        try
        {
            if (!Directory.Exists(folder)) return "";
            string best = "";
            DateTime bestTime = DateTime.MinValue;
            foreach (string file in Directory.GetFiles(folder))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".jpg" && ext != ".jpeg" &&
                    ext != ".png" && ext != ".bmp")
                {
                    continue;
                }
                DateTime time = File.GetLastWriteTimeUtc(file);
                if (time <= bestTime) continue;
                bestTime = time;
                best = file;
            }
            return best;
        }
        catch
        {
            return "";
        }
    }

    private static string Clean(string path)
    {
        if (path == null) return "";
        path = path.Trim();
        if (path.Length >= 2 && path[0] == '"' && path[path.Length - 1] == '"')
        {
            path = path.Substring(1, path.Length - 2).Trim();
        }
        return path;
    }

    private static bool Usable(string path)
    {
        try
        {
            return !string.IsNullOrEmpty(path) &&
                File.Exists(path) &&
                new FileInfo(path).Length > 0;
        }
        catch
        {
            return false;
        }
    }

    public static Bitmap Render(Size size, Color tint, int blurPercent)
    {
        if (size.Width <= 0 || size.Height <= 0) return null;
        string path = CurrentPath();
        if (path.Length == 0) return null;

        Bitmap full = null;
        try
        {
            using (Image source = Image.FromFile(path))
            {
                full = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(full))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingMode = CompositingMode.SourceCopy;

                    // 和桌面「填充」一致：按比例放大到铺满，再居中裁掉多余部分。
                    double scale = Math.Max(
                        (double)size.Width / source.Width,
                        (double)size.Height / source.Height);
                    int width = (int)Math.Ceiling(source.Width * scale);
                    int height = (int)Math.Ceiling(source.Height * scale);
                    g.DrawImage(source,
                        (size.Width - width) / 2,
                        (size.Height - height) / 2,
                        width, height);
                }
            }

            int blur = Math.Max(0, Math.Min(100, blurPercent));
            if (blur > 0)
            {
                // 50% 对应原来的模糊程度；0% 保留原图，100% 最强。
                int factor = (int)Math.Round(1.0 + blur * 0.82);
                Blur(full, Math.Max(2, factor));
            }

            using (Graphics g = Graphics.FromImage(full))
            {
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(180, 5, 8, 14)))
                {
                    g.FillRectangle(dark, 0, 0, size.Width, size.Height);
                }
                using (SolidBrush blue = new SolidBrush(Color.FromArgb(30, tint)))
                {
                    g.FillRectangle(blue, 0, 0, size.Width, size.Height);
                }
            }

            return full;
        }
        catch
        {
            if (full != null) full.Dispose();
            return null;
        }
    }

    private static void Blur(Bitmap target, int factor)
    {
        int smallWidth = Math.Max(4, target.Width / factor);
        int smallHeight = Math.Max(4, target.Height / factor);

        using (Bitmap small = new Bitmap(smallWidth, smallHeight,
            PixelFormat.Format32bppPArgb))
        {
            using (Graphics g = Graphics.FromImage(small))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(target, 0, 0, smallWidth, smallHeight);
            }

            // 再缩一半又放大回来，消除一次性缩放留下的块状边缘。
            int tinyWidth = Math.Max(2, smallWidth / 2);
            int tinyHeight = Math.Max(2, smallHeight / 2);
            using (Bitmap tiny = new Bitmap(tinyWidth, tinyHeight,
                PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(tiny))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(small, 0, 0, tinyWidth, tinyHeight);
                }
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(tiny, 0, 0, smallWidth, smallHeight);
                }
            }

            using (Graphics g = Graphics.FromImage(target))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(small, 0, 0, target.Width, target.Height);
            }
        }
    }
}

// 桌面壁纸层：铺满整个虚拟屏幕，但始终压在所有普通窗口下面，
// 也不接收鼠标、不抢焦点，所以用户照常打开别的软件，只是桌面上多了一层专注背景。
internal sealed class FocusWallpaperForm : Form
{
    private readonly WidgetTheme T;
    private readonly Rectangle virtualBounds;
    private readonly Rectangle focusScreen;
    private readonly string taskText;
    private readonly int blurPercent;

    private Bitmap backdrop;
    private Size backdropSize;
    private int remainingSeconds = FocusSession.TotalSeconds;
    private bool completed;

    public FocusWallpaperForm(WidgetTheme theme, Rectangle virtualBounds,
        Rectangle focusScreen, string task, int blurPercent)
    {
        T = theme;
        this.virtualBounds = virtualBounds;
        this.focusScreen = focusScreen;
        taskText = task == null ? "" : task;
        this.blurPercent = Math.Max(0, Math.Min(100, blurPercent));

        Text = "专注壁纸";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = virtualBounds;
        BackColor = T.Bg;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        TopMost = false;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
    }

    protected override bool ShowWithoutActivation
    {
        get { return true; }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW |
                NativeMethods.WS_EX_NOACTIVATE |
                NativeMethods.WS_EX_TRANSPARENT;
            return cp;
        }
    }

    public void UpdateTime(int seconds, bool done)
    {
        if (seconds < 0) seconds = 0;
        if (seconds > FocusSession.TotalSeconds) seconds = FocusSession.TotalSeconds;
        if (remainingSeconds == seconds && completed == done) return;
        remainingSeconds = seconds;
        completed = done;
        Invalidate();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // 放到 Z 序最底部：普通窗口和任务栏都在它上面，桌面就像换了壁纸。
        NativeMethods.SetWindowPos(Handle, NativeMethods.HwndBottom,
            0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE |
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        Rectangle focus = new Rectangle(
            focusScreen.Left - virtualBounds.Left,
            focusScreen.Top - virtualBounds.Top,
            focusScreen.Width,
            focusScreen.Height);

        DrawBackdrop(g, focus);

        int contentWidth = Math.Min(Ui.Px(880), Math.Max(Ui.Px(240), focus.Width - Ui.Px(120)));
        int labelHeight = Ui.Px(28);
        int taskHeight = Ui.Px(86);
        int timerHeight = Ui.Px(72);
        int barHeight = Math.Max(3, Ui.Px(4));
        int hintHeight = Ui.Px(22);
        int gap = Ui.Px(10);

        int total = labelHeight + gap + taskHeight + gap + timerHeight +
            gap + barHeight + gap + hintHeight;
        int top = focus.Top + (focus.Height - total) / 2;
        int cx = focus.Left + focus.Width / 2;

        string label = completed ? "25 分钟专注完成" : "正在专注于";
        string main = completed ? "起来活动一下" : taskText;
        TextFormatFlags center = TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
            TextFormatFlags.NoPrefix;

        Rectangle labelRect = new Rectangle(cx - contentWidth / 2, top,
            contentWidth, labelHeight);
        TextRenderer.DrawText(g, label, WidgetFonts.WallLabel, labelRect,
            completed ? T.Accent : T.Muted,
            center | TextFormatFlags.SingleLine);

        Rectangle taskRect = new Rectangle(cx - contentWidth / 2,
            labelRect.Bottom + gap, contentWidth, taskHeight);
        TextRenderer.DrawText(g, main, WidgetFonts.WallTask, taskRect,
            completed ? T.Accent : T.Text,
            center | TextFormatFlags.WordBreak);

        Rectangle timerRect = new Rectangle(cx - contentWidth / 2,
            taskRect.Bottom + gap, contentWidth, timerHeight);
        TextRenderer.DrawText(g, FocusVisual.FormatTime(remainingSeconds),
            WidgetFonts.WallTime, timerRect, T.Accent,
            center | TextFormatFlags.SingleLine);

        int barWidth = Math.Min(Ui.Px(360), contentWidth - Ui.Px(40));
        RectangleF track = new RectangleF(cx - barWidth / 2f,
            timerRect.Bottom + gap, barWidth, barHeight);
        using (SolidBrush fill = new SolidBrush(Ui.Alpha(T.Border, 190)))
        {
            Ui.FillRound(g, fill, track, barHeight / 2f);
        }
        double fraction = completed
            ? 0.0
            : (double)remainingSeconds / FocusSession.TotalSeconds;
        if (fraction > 0.001)
        {
            RectangleF bar = new RectangleF(track.X, track.Y,
                (float)(track.Width * fraction), track.Height);
            using (SolidBrush fill = new SolidBrush(T.Accent))
            {
                Ui.FillRound(g, fill, bar, barHeight / 2f);
            }
        }

        Rectangle hintRect = new Rectangle(cx - contentWidth / 2,
            (int)Math.Round(track.Bottom) + gap, contentWidth, hintHeight);
        TextRenderer.DrawText(g, completed
                ? "打开顶部的「完成」回到专注窗口"
                : "拖动顶部提示条可移动 · 点 × 结束专注",
            WidgetFonts.WallHint, hintRect,
            completed ? T.Accent : Ui.Alpha(T.Muted, 210),
            center | TextFormatFlags.SingleLine);

        base.OnPaint(e);
    }

    private Bitmap Backdrop()
    {
        if (backdrop != null && backdropSize == Size) return backdrop;
        if (backdrop != null)
        {
            backdrop.Dispose();
            backdrop = null;
        }
        backdropSize = Size;
        backdrop = WallpaperBackdrop.Render(Size, T.Accent, blurPercent);
        return backdrop;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && backdrop != null)
        {
            backdrop.Dispose();
            backdrop = null;
        }
        base.Dispose(disposing);
    }

    private void DrawBackdrop(Graphics g, Rectangle focus)
    {
        Bitmap photo = Backdrop();
        float cx = focus.Left + focus.Width / 2f;
        float cy = focus.Top + focus.Height / 2f;

        if (photo != null)
        {
            g.DrawImageUnscaled(photo, 0, 0);

            // 中心压暗一圈，让待办和倒计时在照片上也清楚。
            float shadeRadius = Math.Max(focus.Width, focus.Height) * 0.46f;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(cx - shadeRadius, cy - shadeRadius,
                    shadeRadius * 2f, shadeRadius * 2f);
                using (PathGradientBrush shade = new PathGradientBrush(path))
                {
                    shade.CenterColor = Color.FromArgb(104, 3, 6, 12);
                    shade.SurroundColors = new Color[]
                    {
                        Color.FromArgb(0, 3, 6, 12)
                    };
                    g.FillPath(shade, path);
                }
            }

            // 一点很淡的蓝色柔光，和暗蓝主题呼应。
            float glowRadius = Math.Max(focus.Width, focus.Height) * 0.64f;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(cx - glowRadius, cy - glowRadius,
                    glowRadius * 2f, glowRadius * 2f);
                using (PathGradientBrush glow = new PathGradientBrush(path))
                {
                    glow.CenterColor = Ui.Alpha(T.Accent, 24);
                    glow.SurroundColors = new Color[]
                    {
                        Color.FromArgb(0, T.Accent)
                    };
                    g.FillPath(glow, path);
                }
            }
        }
        else
        {
            // 读不到壁纸（或文件损坏）时退回纯色渐变，不影响专注。
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new RectangleF(0, 0, Width, Height),
                Color.FromArgb(9, 12, 21),
                Color.FromArgb(17, 26, 46),
                62f))
            {
                g.FillRectangle(bg, ClientRectangle);
            }

            float radius = Math.Max(focus.Width, focus.Height) * 0.62f;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(cx - radius, cy - radius, radius * 2f, radius * 2f);
                using (PathGradientBrush glow = new PathGradientBrush(path))
                {
                    glow.CenterColor = Ui.Alpha(T.Accent, 30);
                    glow.SurroundColors = new Color[]
                    {
                        Color.FromArgb(0, T.Accent)
                    };
                    g.FillPath(glow, path);
                }
            }
        }

        // 右下角再压一层很淡的暗角，避免大面积纯色显得平。
        using (GraphicsPath path = new GraphicsPath())
        {
            float r = Math.Max(Width, Height) * 0.78f;
            path.AddEllipse(Width - r * 0.72f, Height - r * 0.72f, r, r);
            using (PathGradientBrush shade = new PathGradientBrush(path))
            {
                shade.CenterColor = Color.FromArgb(38, 0, 0, 0);
                shade.SurroundColors = new Color[] { Color.FromArgb(0, 0, 0, 0) };
                g.FillPath(shade, path);
            }
        }
    }
}

// 顶部提示条：置顶、很窄、不抢焦点；整条都可以拖动，
// 右侧 × / 完成按钮负责结束，所以不会挡住标题栏或托盘。
internal sealed class FocusTopBar : Form
{
    private readonly WidgetTheme T;
    private readonly Rectangle focusScreen;
    private readonly string taskText;

    private RectangleF closeRect;
    private bool closeHot;
    private bool closeDown;
    private bool dragging;
    private Point dragStart;
    private Point dragOrigin;
    private int remainingSeconds = FocusSession.TotalSeconds;
    private bool completed;

    public event EventHandler FinishRequested;
    public event EventHandler Moved;

    public FocusTopBar(WidgetTheme theme, Rectangle focusScreen, string task,
        Point? savedPosition)
    {
        T = theme;
        this.focusScreen = focusScreen;
        taskText = task == null ? "" : task;

        Text = "专注提示";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = T.Surface;
        DoubleBuffered = true;
        TopMost = true;
        KeyPreview = true;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);

        int width = Math.Min(Ui.Px(470), Math.Max(Ui.Px(260), focusScreen.Width - Ui.Px(64)));
        int height = Ui.Px(40);
        Point start = savedPosition.HasValue
            ? savedPosition.Value
            : new Point(focusScreen.Left + (focusScreen.Width - width) / 2,
                focusScreen.Top + Ui.Px(12));
        start.X = Math.Max(focusScreen.Left,
            Math.Min(focusScreen.Right - width, start.X));
        start.Y = Math.Max(focusScreen.Top,
            Math.Min(focusScreen.Bottom - height, start.Y));
        Bounds = new Rectangle(start.X, start.Y, width, height);
    }

    protected override bool ShowWithoutActivation
    {
        get { return true; }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW |
                NativeMethods.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    public void UpdateTime(int seconds, bool done)
    {
        if (seconds < 0) seconds = 0;
        if (seconds > FocusSession.TotalSeconds) seconds = FocusSession.TotalSeconds;
        if (remainingSeconds == seconds && completed == done) return;
        remainingSeconds = seconds;
        completed = done;
        LayoutCloseButton();
        Invalidate();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // TopMost 在首次显示时偶尔不生效，显式再置顶一次。
        NativeMethods.SetWindowPos(Handle, NativeMethods.HwndTopMost,
            0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE |
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
        LayoutCloseButton();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        using (GraphicsPath path = Ui.RoundRect(
            new RectangleF(0, 0, Width, Height), Height / 2f))
        {
            Region = new Region(path);
        }
        LayoutCloseButton();
    }

    private void LayoutCloseButton()
    {
        int h = Ui.Px(24);
        if (completed)
        {
            closeRect = new RectangleF(Width - Ui.Px(68), (Height - Ui.Px(28)) / 2f,
                Ui.Px(58), Ui.Px(28));
        }
        else
        {
            closeRect = new RectangleF(Width - h - Ui.Px(8),
                (Height - h) / 2f, h, h);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using (SolidBrush fill = new SolidBrush(T.Surface))
        {
            g.FillRectangle(fill, ClientRectangle);
        }
        using (Pen border = new Pen(Ui.Mix(T.Border, T.Accent, 0.42f), 1f))
        {
            Ui.DrawRound(g, border,
                new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), Height / 2f);
        }

        int pad = Ui.Px(16);
        float dot = Math.Max(3f, Ui.Px(4));
        float dotCx = pad + dot;
        float dotCy = Height / 2f;
        using (SolidBrush brush = new SolidBrush(T.Accent))
        {
            g.FillEllipse(brush, dotCx - dot, dotCy - dot, dot * 2f, dot * 2f);
        }

        int x = (int)(dotCx + dot) + Ui.Px(8);
        string label = completed ? "时间到" : "专注中";
        Size labelSize = TextRenderer.MeasureText(g, label, WidgetFonts.BarLabel,
            new Size(int.MaxValue, Height), TextFormatFlags.NoPadding |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        Rectangle labelRect = new Rectangle(x, 0, labelSize.Width + Ui.Px(4), Height);
        TextRenderer.DrawText(g, label, WidgetFonts.BarLabel, labelRect,
            completed ? T.Accent : T.Muted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix);
        x = labelRect.Right + Ui.Px(6);

        string time = FocusVisual.FormatTime(remainingSeconds);
        Size timeSize = TextRenderer.MeasureText(g, time, WidgetFonts.BarTime,
            new Size(int.MaxValue, Height), TextFormatFlags.NoPadding |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        Rectangle timeRect = new Rectangle(x, 0, timeSize.Width + Ui.Px(4), Height);
        TextRenderer.DrawText(g, time, WidgetFonts.BarTime, timeRect, T.Accent,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix);
        x = timeRect.Right + Ui.Px(10);

        string caption = completed ? "25 分钟到了，起来活动一下" : taskText;
        int textRight = (int)closeRect.Left - Ui.Px(10);
        if (textRight > x)
        {
            Rectangle captionRect = new Rectangle(x, 0, textRight - x, Height);
            TextRenderer.DrawText(g, caption, WidgetFonts.BarLabel, captionRect,
                T.Muted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        if (completed)
        {
            Color fill = closeDown ? Ui.Mix(T.Accent, T.Bg, 0.3f)
                : (closeHot ? Ui.Mix(T.Accent, Color.White, 0.12f) : T.Accent);
            using (SolidBrush brush = new SolidBrush(fill))
            {
                Ui.FillRound(g, brush, closeRect, closeRect.Height / 2f);
            }
            TextRenderer.DrawText(g, "完成", WidgetFonts.BarButton,
                Rectangle.Round(closeRect), T.Bg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix);
        }
        else
        {
            if (closeHot || closeDown)
            {
                using (SolidBrush brush = new SolidBrush(
                    closeDown ? Ui.Alpha(T.Accent, 70) : Ui.Alpha(T.Accent, 34)))
                {
                    g.FillEllipse(brush, closeRect);
                }
            }
            Color mark = closeHot ? T.Text : T.Muted;
            using (Pen pen = new Pen(mark, Math.Max(1.4f, 1.5f * Ui.Scale)))
            {
                float inset = closeRect.Width * 0.34f;
                float l = closeRect.Left + inset;
                float t = closeRect.Top + inset;
                float r = closeRect.Right - inset;
                float b = closeRect.Bottom - inset;
                g.DrawLine(pen, l, t, r, b);
                g.DrawLine(pen, l, b, r, t);
            }
        }

        base.OnPaint(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (dragging)
        {
            Point now = Cursor.Position;
            int x = dragOrigin.X + (now.X - dragStart.X);
            int y = dragOrigin.Y + (now.Y - dragStart.Y);
            x = Math.Max(focusScreen.Left,
                Math.Min(focusScreen.Right - Width, x));
            y = Math.Max(focusScreen.Top,
                Math.Min(focusScreen.Bottom - Height, y));
            Location = new Point(x, y);
            return;
        }

        bool hot = closeRect.Contains(e.Location);
        if (hot != closeHot)
        {
            closeHot = hot;
            Invalidate();
        }
        Cursor = hot ? Cursors.Hand : Cursors.SizeAll;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (dragging) return;
        if (closeHot)
        {
            closeHot = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if (closeRect.Contains(e.Location))
            {
                closeDown = true;
                Invalidate();
                return;
            }

            dragging = true;
            dragStart = Cursor.Position;
            dragOrigin = Location;
            Capture = true;
            Cursor = Cursors.SizeAll;
            return;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            if (dragging)
            {
                dragging = false;
                Capture = false;
                Cursor = Cursors.SizeAll;
                RequestMoved();
                return;
            }

            bool onButton = closeRect.Contains(e.Location);
            closeDown = false;
            Invalidate();
            if (onButton) RequestFinish();
            return;
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (dragging && !Capture)
        {
            dragging = false;
            RequestMoved();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            RequestFinish();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void RequestFinish()
    {
        EventHandler handler = FinishRequested;
        if (handler != null) handler(this, EventArgs.Empty);
    }

    private void RequestMoved()
    {
        if (IsDisposed) return;
        EventHandler handler = Moved;
        if (handler != null) handler(this, EventArgs.Empty);
    }
}

// 只在“桌面是前台窗口”时接管 Esc：看着专注壁纸按 Esc 可以结束，
// 在其他软件里按 Esc 仍然交给那个软件，不干扰正常工作。
//
// 这里刻意不用 WH_KEYBOARD_LL 全局键盘钩子：低级钩子会把整台机器的每次按键
// 都送进本进程的托管回调，回调稍有延迟，所有程序打字都会跟着卡。
// 改成按固定间隔轮询 GetAsyncKeyState，本进程不再插在其它程序的输入链路上。
internal sealed class DesktopEscapeWatcher : IDisposable
{
    private const int VK_ESCAPE = 0x1B;
    private const int PollInterval = 50;

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern int GetWindowThreadProcessId(IntPtr hWnd, out int processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder name, int maxCount);

    private readonly Action onEscape;
    private readonly int currentProcessId;
    private readonly StringBuilder className = new StringBuilder(64);
    private System.Windows.Forms.Timer timer;
    private bool escapeDown;

    public DesktopEscapeWatcher(Action onEscape)
    {
        this.onEscape = onEscape;
        currentProcessId = Process.GetCurrentProcess().Id;

        timer = new System.Windows.Forms.Timer();
        timer.Interval = PollInterval;
        timer.Tick += delegate { PollEscape(); };
        timer.Start();
    }

    private void PollEscape()
    {
        bool down = (GetAsyncKeyState(VK_ESCAPE) & 0x8000) != 0;

        if (!down)
        {
            escapeDown = false;
            return;
        }

        // 长按只触发一次。
        if (escapeDown) return;
        escapeDown = true;

        if (!IsDesktopForeground()) return;
        if (onEscape != null) onEscape();
    }

    private bool IsDesktopForeground()
    {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return true;

        int pid;
        GetWindowThreadProcessId(hwnd, out pid);
        if (pid == currentProcessId) return true;

        className.Length = 0;
        GetClassName(hwnd, className, className.Capacity);
        string cls = className.ToString();
        return cls == "Progman" || cls == "WorkerW" || cls == "SysListView32";
    }

    public void Dispose()
    {
        if (timer != null)
        {
            timer.Stop();
            timer.Dispose();
            timer = null;
        }
    }
}

internal static class FocusTimerProgram
{
    [STAThread]
    private static void Main()
    {
        try
        {
            NativeMethods.SetProcessDPIAware();
            if (!AppBootstrap.Claim("FloatingFocusTimerWidget_v1", "专注")) return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Ui.Init();
            Application.Run(new FocusForm());
        }
        catch (Exception ex)
        {
            MessageBox.Show("专注计时器启动失败：\r\n" + ex.Message,
                "专注", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
