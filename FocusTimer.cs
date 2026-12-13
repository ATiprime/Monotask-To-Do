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

internal sealed class FocusForm : FloatingWidgetForm
{
    private readonly FocusDial dial;
    private readonly ActionButton action;
    private readonly WidgetNotice notice;
    private readonly System.Windows.Forms.Timer ticker;
    private readonly System.Windows.Forms.Timer previewTimer;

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
        ClientSize = new Size(S(364), S(392));

        dial = new FocusDial(T);
        dial.SetBounds(S(12), S(62), S(340), S(250));
        Controls.Add(dial);

        action = new ActionButton(T);
        action.Label = "开始专注";
        action.SetBounds(S(12), S(320), S(340), S(44));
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

        Rectangle focusScreen = Screen.FromControl(this).Bounds;
        Rectangle virtualBounds = SystemInformation.VirtualScreen;
        endTime = DateTime.UtcNow.AddSeconds(FocusSession.TotalSeconds);

        // 先把主窗口藏起来，桌面上只留下壁纸层和顶部提示条。
        Hide();

        try
        {
            FocusWallpaperForm wall = new FocusWallpaperForm(T,
                virtualBounds, focusScreen, task);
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

            FocusTopBar bar = new FocusTopBar(T, focusScreen, task);
            topBar = bar;
            bar.FinishRequested += delegate { FinishFocus(); };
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

    public static string CurrentPath()
    {
        try
        {
            StringBuilder value = new StringBuilder(1024);
            if (SystemParametersInfo(SPI_GETDESKWALLPAPER, value.Capacity, value, 0))
            {
                string path = value.ToString();
                if (path.Length > 0 && File.Exists(path)) return path;
            }
        }
        catch
        {
        }

        try
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                @"Control Panel\Desktop"))
            {
                if (key != null)
                {
                    string path = key.GetValue("WallPaper") as string;
                    if (!string.IsNullOrEmpty(path) && File.Exists(path)) return path;
                }
            }
        }
        catch
        {
        }

        return "";
    }

    public static Bitmap Render(Size size, Color tint)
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

            Blur(full, Math.Max(6, Math.Min(size.Width, size.Height) / 42));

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

    private Bitmap backdrop;
    private Size backdropSize;
    private int remainingSeconds = FocusSession.TotalSeconds;
    private bool completed;

    public FocusWallpaperForm(WidgetTheme theme, Rectangle virtualBounds,
        Rectangle focusScreen, string task)
    {
        T = theme;
        this.virtualBounds = virtualBounds;
        this.focusScreen = focusScreen;
        taskText = task == null ? "" : task;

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
                : "点顶部 × 结束专注 · 不影响正常使用其他软件",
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
        backdrop = WallpaperBackdrop.Render(Size, T.Accent);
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

// 顶部提示条：置顶、很窄、不抢焦点；默认整条鼠标穿透，只有右侧的
// × / 完成按钮能点到，所以不会挡住标题栏或托盘。
internal sealed class FocusTopBar : Form
{
    private readonly WidgetTheme T;
    private readonly Rectangle focusScreen;
    private readonly string taskText;

    private RectangleF closeRect;
    private bool closeHot;
    private bool closeDown;
    private int remainingSeconds = FocusSession.TotalSeconds;
    private bool completed;

    public event EventHandler FinishRequested;

    public FocusTopBar(WidgetTheme theme, Rectangle focusScreen, string task)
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
        Bounds = new Rectangle(
            focusScreen.Left + (focusScreen.Width - width) / 2,
            focusScreen.Top + Ui.Px(12), width, height);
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

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_NCHITTEST)
        {
            int packed = m.LParam.ToInt32();
            int x = (short)(packed & 0xFFFF);
            int y = (short)((packed >> 16) & 0xFFFF);
            Point client = PointToClient(new Point(x, y));
            if (!closeRect.Contains(client))
            {
                m.Result = new IntPtr(NativeMethods.HTTRANSPARENT);
                return;
            }
        }
        base.WndProc(ref m);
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
        bool hot = closeRect.Contains(e.Location);
        if (hot != closeHot)
        {
            closeHot = hot;
            Cursor = hot ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (closeHot)
        {
            closeHot = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && closeRect.Contains(e.Location))
        {
            closeDown = true;
            Invalidate();
            return;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            bool onButton = closeRect.Contains(e.Location);
            closeDown = false;
            Invalidate();
            if (onButton) RequestFinish();
            return;
        }
        base.OnMouseUp(e);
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
}

// 只在“桌面是前台窗口”时接管 Esc：看着专注壁纸按 Esc 可以结束，
// 在其他软件里按 Esc 仍然交给那个软件，不干扰正常工作。
internal sealed class DesktopEscapeWatcher : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const int VK_ESCAPE = 0x1B;

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public int vkCode;
        public int scanCode;
        public int flags;
        public int time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn,
        IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode,
        IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern int GetWindowThreadProcessId(IntPtr hWnd, out int processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder name, int maxCount);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string moduleName);

    private readonly HookProc proc;
    private readonly Action onEscape;
    private readonly int currentProcessId;
    private IntPtr hook;

    public DesktopEscapeWatcher(Action onEscape)
    {
        this.onEscape = onEscape;
        proc = Callback;
        currentProcessId = Process.GetCurrentProcess().Id;
        hook = SetWindowsHookEx(WH_KEYBOARD_LL, proc, GetModuleHandle(null), 0);
    }

    private IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 &&
            (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN))
        {
            KBDLLHOOKSTRUCT data = (KBDLLHOOKSTRUCT)Marshal.PtrToStructure(
                lParam, typeof(KBDLLHOOKSTRUCT));
            if (data.vkCode == VK_ESCAPE && IsDesktopForeground())
            {
                if (onEscape != null) onEscape();
                return (IntPtr)1;
            }
        }
        return CallNextHookEx(hook, nCode, wParam, lParam);
    }

    private bool IsDesktopForeground()
    {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return true;

        int pid;
        GetWindowThreadProcessId(hwnd, out pid);
        if (pid == currentProcessId) return true;

        StringBuilder name = new StringBuilder(64);
        GetClassName(hwnd, name, name.Capacity);
        string cls = name.ToString();
        return cls == "Progman" || cls == "WorkerW" || cls == "SysListView32";
    }

    public void Dispose()
    {
        if (hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(hook);
            hook = IntPtr.Zero;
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
