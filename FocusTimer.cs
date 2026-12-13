using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Media;
using System.Windows.Forms;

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
    private readonly System.Windows.Forms.Timer startTimer;
    private readonly System.Windows.Forms.Timer previewTimer;

    private FocusOverlayForm overlay;
    private DateTime endTime;
    private bool running;
    private string task = "";

    public FocusForm()
        : base(WidgetThemes.Focus, new WidgetStorage("focus-timer"),
            "专注", "全屏专注 25 分钟 · Esc 结束")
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

        // 先隐藏主窗口，等桌面重绘后再截图做虚化背景，避免把自己截进去。
        startTimer = new System.Windows.Forms.Timer();
        startTimer.Interval = 220;
        startTimer.Tick += delegate { BeginOverlay(); };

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
        Hide();
        startTimer.Start();
    }

    private void BeginOverlay()
    {
        startTimer.Stop();
        if (!running) return;

        try
        {
            Rectangle virtualBounds = SystemInformation.VirtualScreen;
            Rectangle focusScreen = Screen.FromControl(this).Bounds;
            Bitmap background = FocusOverlayForm.CaptureBlurred(virtualBounds);

            FocusOverlayForm created = new FocusOverlayForm(T, background,
                virtualBounds, focusScreen, task);
            overlay = created;
            created.FinishRequested += delegate { FinishFocus(); };
            created.FormClosed += delegate
            {
                // 用户用 Alt+F4 等方式关掉全屏层时也要把主窗口恢复出来。
                if (overlay != null)
                {
                    overlay = null;
                    FinishFocus();
                }
            };

            endTime = DateTime.UtcNow.AddSeconds(FocusSession.TotalSeconds);
            created.Show();
            created.Activate();
            ticker.Start();
            UpdateOverlay();
        }
        catch
        {
            // 全屏层创建失败时不要让主窗口一直藏着。
            FinishFocus();
        }
    }

    private void Tick()
    {
        if (overlay == null)
        {
            ticker.Stop();
            return;
        }

        double remaining = (endTime - DateTime.UtcNow).TotalSeconds;
        if (remaining <= 0.0)
        {
            ticker.Stop();
            overlay.UpdateTime(0, true);
            PlayDoneSound();
            return;
        }
        UpdateOverlay();
    }

    private void UpdateOverlay()
    {
        if (overlay == null) return;
        double remaining = (endTime - DateTime.UtcNow).TotalSeconds;
        int seconds = (int)Math.Ceiling(remaining);
        if (seconds < 0) seconds = 0;
        if (seconds > FocusSession.TotalSeconds) seconds = FocusSession.TotalSeconds;
        overlay.UpdateTime(seconds, false);
    }

    private void FinishFocus()
    {
        if (!running) return;
        running = false;
        ticker.Stop();
        startTimer.Stop();

        if (overlay != null)
        {
            FocusOverlayForm closing = overlay;
            overlay = null;
            closing.Close();
        }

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
        startTimer.Stop();
        previewTimer.Stop();
        ticker.Dispose();
        startTimer.Dispose();
        previewTimer.Dispose();
        if (overlay != null)
        {
            FocusOverlayForm closing = overlay;
            overlay = null;
            closing.Close();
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

internal sealed class FocusOverlayForm : Form
{
    private readonly WidgetTheme T;
    private readonly Bitmap background;
    private readonly Rectangle virtualBounds;
    private readonly Rectangle focusScreen;
    private readonly string taskText;

    private RectangleF card;
    private RectangleF button;
    private bool buttonHot;
    private bool buttonDown;
    private int remainingSeconds = FocusSession.TotalSeconds;
    private bool completed;

    public event EventHandler FinishRequested;

    public FocusOverlayForm(WidgetTheme theme, Bitmap background,
        Rectangle virtualBounds, Rectangle focusScreen, string task)
    {
        T = theme;
        this.background = background;
        this.virtualBounds = virtualBounds;
        this.focusScreen = focusScreen;
        taskText = task == null ? "" : task;

        Text = "专注";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = virtualBounds;
        BackColor = Color.Black;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        TopMost = true;
        KeyPreview = true;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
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
        // 快捷清单和除草器默认也是置顶窗口；显式把自己提到置顶组最前面，
        // 否则全屏虚化层会被它们挡住。
        NativeMethods.SetWindowPos(Handle, NativeMethods.HwndTopMost,
            0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE |
            NativeMethods.SWP_SHOWWINDOW);
        Activate();
        Focus();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutCard();
    }

    private void LayoutCard()
    {
        int cardWidth = Math.Min(Ui.Px(560), Math.Max(Ui.Px(300), Width - Ui.Px(80)));
        int cardHeight = Math.Min(Ui.Px(370), Math.Max(Ui.Px(300), focusScreen.Height - Ui.Px(48)));
        float cx = focusScreen.Left - virtualBounds.Left + focusScreen.Width / 2f;
        float cy = focusScreen.Top - virtualBounds.Top + focusScreen.Height / 2f;
        card = new RectangleF(cx - cardWidth / 2f, cy - cardHeight / 2f,
            cardWidth, cardHeight);

        int bw = Ui.Px(184);
        int bh = Ui.Px(40);
        button = new RectangleF(cx - bw / 2f, card.Bottom - Ui.Px(68), bw, bh);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        if (background != null)
        {
            g.DrawImageUnscaled(background, 0, 0);
        }
        else
        {
            using (SolidBrush bg = new SolidBrush(T.Bg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }
        }

        using (SolidBrush dim = new SolidBrush(Color.FromArgb(150, 5, 8, 6)))
        {
            g.FillRectangle(dim, ClientRectangle);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;

        for (int i = 5; i >= 1; i--)
        {
            RectangleF shadow = card;
            shadow.Inflate(i * Ui.Px(2), i * Ui.Px(2));
            shadow.Offset(0f, Ui.Px(3));
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(10 * i, 0, 0, 0)))
            {
                Ui.FillRound(g, brush, shadow, Ui.Px(20) + i);
            }
        }

        using (SolidBrush fill = new SolidBrush(T.Surface))
        {
            Ui.FillRound(g, fill, card, Ui.Px(20));
        }
        using (Pen border = new Pen(Ui.Alpha(T.Border, 235), 1f))
        {
            Ui.DrawRound(g, border, card, Ui.Px(20));
        }

        int pillWidth = Ui.Px(78);
        int pillHeight = Ui.Px(26);
        RectangleF pill = new RectangleF(card.X + (card.Width - pillWidth) / 2f,
            card.Y + Ui.Px(22), pillWidth, pillHeight);
        using (SolidBrush fill = new SolidBrush(T.AccentSoft))
        {
            Ui.FillRound(g, fill, pill, pillHeight / 2f);
        }
        using (Pen border = new Pen(Ui.Mix(T.Border, T.Accent, 0.55f), 1f))
        {
            Ui.DrawRound(g, border, pill, pillHeight / 2f);
        }
        TextRenderer.DrawText(g, completed ? "已完成" : "专注中", WidgetFonts.OverlaySmall,
            Rectangle.Round(pill), T.Accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix);

        int diameter = Ui.Px(180);
        float cx = card.X + card.Width / 2f;
        RectangleF ring = new RectangleF(cx - diameter / 2f,
            card.Y + Ui.Px(58), diameter, diameter);
        double fraction = completed
            ? 1.0
            : (double)remainingSeconds / FocusSession.TotalSeconds;
        FocusVisual.DrawRing(g, T, ring, fraction,
            FocusVisual.FormatTime(remainingSeconds), completed);

        string message = completed
            ? "25 分钟到了，起来活动一下"
            : "正在专注于" + taskText;
        Rectangle taskRect = new Rectangle(
            (int)card.X + Ui.Px(36),
            (int)Math.Round(ring.Bottom) + Ui.Px(14),
            Math.Max(Ui.Px(40), (int)card.Width - Ui.Px(72)),
            Ui.Px(46));
        TextRenderer.DrawText(g, message, WidgetFonts.OverlayTask, taskRect,
            completed ? T.Accent : T.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

        Color buttonColor = buttonDown
            ? Ui.Mix(T.Accent, T.Bg, 0.28f)
            : (buttonHot ? Ui.Mix(T.Accent, Color.White, 0.14f) : T.Accent);
        using (SolidBrush fill = new SolidBrush(buttonColor))
        {
            Ui.FillRound(g, fill, button, button.Height / 2f);
        }
        TextRenderer.DrawText(g, completed ? "完成" : "结束专注", WidgetFonts.Action,
            Rectangle.Round(button), T.Bg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix);

        TextRenderer.DrawText(g, completed ? "按 Esc 关闭" : "按 Esc 结束专注",
            WidgetFonts.OverlaySmall,
            new Rectangle((int)card.X, (int)card.Bottom - Ui.Px(26),
                (int)card.Width, Ui.Px(18)),
            T.Muted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix);
        base.OnPaint(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool hot = button.Contains(e.Location);
        if (hot != buttonHot)
        {
            buttonHot = hot;
            Cursor = hot ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (buttonHot)
        {
            buttonHot = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && button.Contains(e.Location))
        {
            buttonDown = true;
            Invalidate();
            return;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            bool onButton = button.Contains(e.Location);
            buttonDown = false;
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

    public static Bitmap CaptureBlurred(Rectangle bounds)
    {
        Bitmap result = null;
        try
        {
            int width = Math.Max(1, bounds.Width);
            int height = Math.Max(1, bounds.Height);
            using (Bitmap full = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(full))
                {
                    g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0,
                        new Size(width, height), CopyPixelOperation.SourceCopy);
                }

                int factor = Math.Max(8, Ui.Px(14));
                int smallWidth = Math.Max(8, width / factor);
                int smallHeight = Math.Max(8, height / factor);
                using (Bitmap small = new Bitmap(smallWidth, smallHeight,
                    PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(small))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(full, new Rectangle(0, 0, smallWidth, smallHeight));
                    }

                    result = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                    using (Graphics g = Graphics.FromImage(result))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(small, new Rectangle(0, 0, width, height));
                    }
                }
            }
        }
        catch
        {
            if (result != null)
            {
                result.Dispose();
                result = null;
            }
        }
        return result;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && background != null)
        {
            background.Dispose();
        }
        base.Dispose(disposing);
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
