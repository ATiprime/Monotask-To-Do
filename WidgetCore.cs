using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static class NativeMethods
{
    public const int WM_NCLBUTTONDOWN = 0x00A1;
    public const int HTCAPTION = 0x0002;
    public const int SW_RESTORE = 9;
    public const int GCL_STYLE = -26;
    public const int CS_DROPSHADOW = 0x00020000;
    public const int EM_SETCUEBANNER = 0x1501;
    public const int WM_SETICON = 0x0080;
    public const int ICON_SMALL = 0;
    public const int ICON_BIG = 1;
    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint SWP_SHOWWINDOW = 0x0040;
    public const int GWL_EXSTYLE = -20;
    public const int WS_EX_TOPMOST = 0x00000008;
    public const int WS_EX_TRANSPARENT = 0x00000020;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int WS_EX_NOACTIVATE = 0x08000000;
    public const int WM_NCHITTEST = 0x0084;
    public const int HTTRANSPARENT = -1;

    public static readonly IntPtr HwndTopMost = new IntPtr(-1);
    public static readonly IntPtr HwndBottom = new IntPtr(1);

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter,
        int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    public static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

    [DllImport("user32.dll")]
    public static extern int GetClassLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    public static extern int SetClassLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    public static extern bool SetProcessDPIAware();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindow(string className, string windowName);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);
}

internal static class Ui
{
    public static float Scale = 1f;

    public static void Init()
    {
        try
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            {
                Scale = g.DpiX / 96f;
            }
        }
        catch
        {
            Scale = 1f;
        }
        if (Scale < 1f) Scale = 1f;
    }

    public static int Px(float value)
    {
        return (int)Math.Round(value * Scale);
    }

    public static Color Mix(Color a, Color b, float amount)
    {
        if (amount < 0f) amount = 0f;
        if (amount > 1f) amount = 1f;
        return Color.FromArgb(
            (int)Math.Round(a.R + (b.R - a.R) * amount),
            (int)Math.Round(a.G + (b.G - a.G) * amount),
            (int)Math.Round(a.B + (b.B - a.B) * amount));
    }

    public static Color Alpha(Color color, int alpha)
    {
        return Color.FromArgb(alpha, color.R, color.G, color.B);
    }

    public static GraphicsPath RoundRect(RectangleF rect, float radius)
    {
        GraphicsPath path = new GraphicsPath();
        float diameter = radius * 2f;
        if (diameter > rect.Width) diameter = rect.Width;
        if (diameter > rect.Height) diameter = rect.Height;
        if (diameter <= 0.1f)
        {
            path.AddRectangle(rect);
            path.CloseFigure();
            return path;
        }
        float x = rect.X;
        float y = rect.Y;
        float w = rect.Width;
        float h = rect.Height;
        path.AddArc(x, y, diameter, diameter, 180f, 90f);
        path.AddArc(x + w - diameter, y, diameter, diameter, 270f, 90f);
        path.AddArc(x + w - diameter, y + h - diameter, diameter, diameter, 0f, 90f);
        path.AddArc(x, y + h - diameter, diameter, diameter, 90f, 90f);
        path.CloseFigure();
        return path;
    }

    public static void FillRound(Graphics g, Brush brush, RectangleF rect, float radius)
    {
        using (GraphicsPath path = RoundRect(rect, radius))
        {
            g.FillPath(brush, path);
        }
    }

    public static void DrawRound(Graphics g, Pen pen, RectangleF rect, float radius)
    {
        using (GraphicsPath path = RoundRect(rect, radius))
        {
            g.DrawPath(pen, path);
        }
    }
}

internal sealed class WidgetTheme
{
    public Color Bg;
    public Color Surface;
    public Color SurfaceHover;
    public Color Border;
    public Color Row;
    public Color RowHover;
    public Color Text;
    public Color Muted;
    public Color Accent;
    public Color AccentSoft;
    public Color Danger;
    public Color CheckBorder;
}

internal static class WidgetThemes
{
    public static readonly WidgetTheme Quick = new WidgetTheme
    {
        Bg = Color.FromArgb(21, 22, 26),
        Surface = Color.FromArgb(29, 31, 37),
        SurfaceHover = Color.FromArgb(37, 40, 47),
        Border = Color.FromArgb(45, 48, 56),
        Row = Color.FromArgb(27, 29, 35),
        RowHover = Color.FromArgb(35, 38, 45),
        Text = Color.FromArgb(243, 241, 235),
        Muted = Color.FromArgb(139, 142, 151),
        Accent = Color.FromArgb(231, 168, 92),
        AccentSoft = Color.FromArgb(44, 34, 22),
        Danger = Color.FromArgb(224, 108, 108),
        CheckBorder = Color.FromArgb(79, 83, 94)
    };

    public static readonly WidgetTheme Weeder = new WidgetTheme
    {
        Bg = Color.FromArgb(18, 23, 19),
        Surface = Color.FromArgb(26, 32, 27),
        SurfaceHover = Color.FromArgb(35, 43, 37),
        Border = Color.FromArgb(42, 51, 44),
        Row = Color.FromArgb(25, 31, 26),
        RowHover = Color.FromArgb(33, 41, 35),
        Text = Color.FromArgb(240, 243, 236),
        Muted = Color.FromArgb(137, 150, 140),
        Accent = Color.FromArgb(116, 192, 142),
        AccentSoft = Color.FromArgb(27, 42, 32),
        Danger = Color.FromArgb(224, 122, 122),
        CheckBorder = Color.FromArgb(76, 90, 79)
    };

    // 专注计时器用暗蓝色，和它的桌面壁纸保持同一色系。
    public static readonly WidgetTheme Focus = new WidgetTheme
    {
        Bg = Color.FromArgb(12, 16, 26),
        Surface = Color.FromArgb(20, 27, 41),
        SurfaceHover = Color.FromArgb(28, 37, 55),
        Border = Color.FromArgb(39, 50, 72),
        Row = Color.FromArgb(18, 24, 37),
        RowHover = Color.FromArgb(26, 34, 50),
        Text = Color.FromArgb(235, 240, 249),
        Muted = Color.FromArgb(132, 145, 168),
        Accent = Color.FromArgb(92, 136, 206),
        AccentSoft = Color.FromArgb(24, 36, 58),
        Danger = Color.FromArgb(224, 122, 122),
        CheckBorder = Color.FromArgb(70, 85, 110)
    };
}

internal static class WidgetFonts
{
    private static readonly string FamilyName = PickFamily();

    public static readonly Font Title = new Font(FamilyName, 11.2f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font Subtitle = new Font(FamilyName, 8.1f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Count = new Font(FamilyName, 8.2f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font Row = new Font(FamilyName, 10.1f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font RowDone = new Font(FamilyName, 10.1f, FontStyle.Strikeout, GraphicsUnit.Point);
    public static readonly Font Input = new Font(FamilyName, 9.7f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Action = new Font(FamilyName, 9.3f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font Empty = new Font(FamilyName, 9.8f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font EmptyHint = new Font(FamilyName, 8.4f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Note = new Font(FamilyName, 8.5f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font Date = new Font(FamilyName, 7.0f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font DateItalic = new Font(FamilyName, 7.0f, FontStyle.Italic, GraphicsUnit.Point);
    public static readonly Font Task = new Font(FamilyName, 10.2f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font Timer = new Font(FamilyName, 31f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font OverlayTitle = new Font(FamilyName, 10.5f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font OverlayTask = new Font(FamilyName, 14f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font OverlaySmall = new Font(FamilyName, 8.6f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font WallLabel = new Font(FamilyName, 11f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font WallTask = new Font(FamilyName, 25f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font WallTime = new Font(FamilyName, 43f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font WallHint = new Font(FamilyName, 9.3f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font BarLabel = new Font(FamilyName, 8.8f, FontStyle.Regular, GraphicsUnit.Point);
    public static readonly Font BarTime = new Font(FamilyName, 9.8f, FontStyle.Bold, GraphicsUnit.Point);
    public static readonly Font BarButton = new Font(FamilyName, 8.6f, FontStyle.Bold, GraphicsUnit.Point);

    private static string PickFamily()
    {
        try
        {
            using (InstalledFontCollection fonts = new InstalledFontCollection())
            {
                bool yaheiUi = false;
                bool yahei = false;
                foreach (FontFamily family in fonts.Families)
                {
                    if (string.Equals(family.Name, "Microsoft YaHei UI", StringComparison.OrdinalIgnoreCase))
                    {
                        yaheiUi = true;
                        break;
                    }
                    if (string.Equals(family.Name, "Microsoft YaHei", StringComparison.OrdinalIgnoreCase))
                    {
                        yahei = true;
                    }
                }
                if (yaheiUi) return "Microsoft YaHei UI";
                if (yahei) return "Microsoft YaHei";
            }
        }
        catch
        {
        }
        return "Segoe UI";
    }
}

internal sealed class TodoItem
{
    public string Text;
    public bool Done;
    public DateTime Added;

    public TodoItem(string text, bool done)
        : this(text, done, DateTime.Today)
    {
    }

    public TodoItem(string text, bool done, DateTime added)
    {
        Text = text;
        Done = done;
        Added = added == DateTime.MinValue ? DateTime.Today : added;
    }

    public TodoItem Clone()
    {
        return new TodoItem(Text, Done, Added);
    }
}

internal sealed class WidgetStorage
{
    private const string Header = "floating-todo-widget-v1";
    private readonly string filePath;

    public readonly List<TodoItem> Items = new List<TodoItem>();
    public int X = int.MinValue;
    public int Y = int.MinValue;
    public int WindowHeight = int.MinValue;
    // 关闭时列表滚动到的位置，下次打开还原到同一处。
    public int ScrollOffset = int.MinValue;
    // 上一次运行/检查跨天的日期。快捷清单用它判断是否需要把待办转入除草器。
    public DateTime LastRunDate = DateTime.MinValue;
    // 快捷清单从 1.2 起累计添加过的待办数（本地统计，只增不减）。
    public int AddedTotal;
    public bool Pinned = true;

    public WidgetStorage(string key)
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "FloatingTodoWidgets");
        Directory.CreateDirectory(dir);
        filePath = Path.Combine(dir, key + ".dat");
    }

    public void Load()
    {
        Items.Clear();
        X = int.MinValue;
        Y = int.MinValue;
        WindowHeight = int.MinValue;
        ScrollOffset = int.MinValue;
        LastRunDate = DateTime.MinValue;
        AddedTotal = 0;
        Pinned = true;

        try
        {
            if (!File.Exists(filePath)) return;
            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            if (lines.Length == 0 || lines[0] != Header) return;

            bool hasAddedTotal = false;
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.StartsWith("x=", StringComparison.Ordinal))
                {
                    int value;
                    if (int.TryParse(line.Substring(2), out value)) X = value;
                }
                else if (line.StartsWith("y=", StringComparison.Ordinal))
                {
                    int value;
                    if (int.TryParse(line.Substring(2), out value)) Y = value;
                }
                else if (line.StartsWith("pinned=", StringComparison.Ordinal))
                {
                    Pinned = line.Substring(7) != "0";
                }
                else if (line.StartsWith("h=", StringComparison.Ordinal))
                {
                    int value;
                    if (int.TryParse(line.Substring(2), out value)) WindowHeight = value;
                }
                else if (line.StartsWith("s=", StringComparison.Ordinal))
                {
                    int value;
                    if (int.TryParse(line.Substring(2), out value)) ScrollOffset = value;
                }
                else if (line.StartsWith("d=", StringComparison.Ordinal))
                {
                    DateTime parsed;
                    if (DateTime.TryParseExact(line.Substring(2), "yyyy-MM-dd",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                    {
                        LastRunDate = parsed;
                    }
                }
                else if (line.StartsWith("a=", StringComparison.Ordinal))
                {
                    int value;
                    if (int.TryParse(line.Substring(2), out value) && value >= 0)
                    {
                        AddedTotal = value;
                    }
                    hasAddedTotal = true;
                }
                else if (line.StartsWith("i=", StringComparison.Ordinal))
                {
                    string payload = line.Substring(2);
                    int bar = payload.IndexOf('|');
                    if (bar != 1) continue;
                    try
                    {
                        bool done = payload[0] == '1';
                        string rest = payload.Substring(2);
                        string encodedText = rest;
                        DateTime added = DateTime.MinValue;
                        int dateSeparator = rest.IndexOf('|');
                        if (dateSeparator >= 0)
                        {
                            encodedText = rest.Substring(0, dateSeparator);
                            string datePart = rest.Substring(dateSeparator + 1);
                            DateTime parsed;
                            if (DateTime.TryParseExact(datePart, "yyyy-MM-dd",
                                CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
                            {
                                added = parsed;
                            }
                        }
                        string text = Encoding.UTF8.GetString(
                            Convert.FromBase64String(encodedText));
                        if (text.Trim().Length > 0)
                        {
                            // 旧数据没有日期字段，升级后按当天补记，之后随正常保存写盘。
                            Items.Add(new TodoItem(text, done,
                                added == DateTime.MinValue ? DateTime.Today : added));
                        }
                    }
                    catch
                    {
                    }
                }
            }

            // 升级到带统计的版本时没有 a= 字段，用现有待办数作为起点，
            // 避免清单里明明有 5 项却显示「累计添加 0 项」。
            if (!hasAddedTotal) AddedTotal = Items.Count;
        }
        catch
        {
        }
    }

    public bool Save()
    {
        try
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(Header);
            builder.AppendLine("x=" + X.ToString());
            builder.AppendLine("y=" + Y.ToString());
            builder.AppendLine("pinned=" + (Pinned ? "1" : "0"));
            if (WindowHeight > 0) builder.AppendLine("h=" + WindowHeight.ToString());
            if (ScrollOffset >= 0) builder.AppendLine("s=" + ScrollOffset.ToString());
            if (LastRunDate != DateTime.MinValue)
            {
                builder.AppendLine("d=" + LastRunDate.ToString(
                    "yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            if (AddedTotal > 0) builder.AppendLine("a=" + AddedTotal.ToString());
            for (int i = 0; i < Items.Count; i++)
            {
                TodoItem item = Items[i];
                string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(item.Text));
                builder.Append("i=");
                builder.Append(item.Done ? "1" : "0");
                builder.Append("|");
                builder.Append(encoded);
                builder.Append("|");
                builder.AppendLine(item.Added.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            File.WriteAllText(filePath, builder.ToString(), new UTF8Encoding(false));
            return true;
        }
        catch
        {
            return false;
        }
    }
}

internal static class AppBootstrap
{
    private static Mutex heldMutex;

    public static bool Claim(string mutexName, string windowTitle)
    {
        bool created;
        heldMutex = new Mutex(true, mutexName, out created);
        if (!created)
        {
            heldMutex.Dispose();
            heldMutex = null;
            IntPtr existing = NativeMethods.FindWindow(null, windowTitle);
            if (existing != IntPtr.Zero)
            {
                NativeMethods.ShowWindow(existing, NativeMethods.SW_RESTORE);
                NativeMethods.SetForegroundWindow(existing);
            }
            return false;
        }
        return true;
    }
}

// 两个小部件是独立进程，把除草器里的待办移到快捷清单需要跨进程通信。
// 这里用 WM_COPYDATA 把文字直接交给快捷清单窗口，由它自己校验上限、
// 截断长度、写盘并刷新界面，避免两个进程同时写同一个 dat 文件。
internal struct CopyDataStruct
{
    public IntPtr dwData;
    public int cbData;
    public IntPtr lpData;
}

internal static class WidgetBridge
{
    public const int WmCopyData = 0x004A;
    public const int ResultError = 0;
    public const int ResultOk = 1;
    public const int ResultFull = 2;

    private const int SmtoAbortIfHung = 0x0002;
    private const int SendTimeoutMilliseconds = 2000;

    // “MTQ1” 作为普通文本消息标记，“MTQ2” 表示带完成状态和添加日期的待办。
    private static readonly IntPtr Magic = (IntPtr)0x4D545131;
    private static readonly IntPtr MagicItem = (IntPtr)0x4D545132;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTimeout(IntPtr hWnd, int msg, IntPtr wParam,
        ref CopyDataStruct lParam, int flags, int timeout, out IntPtr result);

    public static IntPtr FindWindowByTitle(string title)
    {
        IntPtr found = IntPtr.Zero;
        NativeMethods.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
        {
            int length = NativeMethods.GetWindowTextLength(hWnd);
            if (length <= 0) return true;
            StringBuilder builder = new StringBuilder(length + 1);
            NativeMethods.GetWindowText(hWnd, builder, builder.Capacity);
            if (string.Equals(builder.ToString(), title, StringComparison.Ordinal))
            {
                found = hWnd;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    public static int SendTodo(IntPtr target, string text)
    {
        return SendPayload(target, Magic, text == null ? "" : text);
    }

    // 快捷清单跨天转入时连完成状态和原始添加日期一起交给除草器。
    public static int SendItem(IntPtr target, string text, bool done, DateTime added)
    {
        string encoded = Convert.ToBase64String(
            Encoding.UTF8.GetBytes(text == null ? "" : text));
        string payload = (done ? "1" : "0") + "|" +
            added.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "|" + encoded;
        return SendPayload(target, MagicItem, payload);
    }

    private static int SendPayload(IntPtr target, IntPtr magic, string payload)
    {
        if (target == IntPtr.Zero) return ResultError;
        byte[] bytes = Encoding.UTF8.GetBytes(payload);
        if (bytes.Length == 0 || bytes.Length > 4096) return ResultError;

        IntPtr buffer = Marshal.AllocHGlobal(bytes.Length);
        try
        {
            Marshal.Copy(bytes, 0, buffer, bytes.Length);
            CopyDataStruct data = new CopyDataStruct();
            data.dwData = magic;
            data.cbData = bytes.Length;
            data.lpData = buffer;

            IntPtr result;
            IntPtr sent = SendMessageTimeout(target, WmCopyData, IntPtr.Zero,
                ref data, SmtoAbortIfHung, SendTimeoutMilliseconds, out result);
            if (sent == IntPtr.Zero) return ResultError;
            return result.ToInt32();
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    public static bool TryReadTodo(Message message, out string text)
    {
        return TryReadPayload(message, Magic, out text);
    }

    public static bool TryReadItem(Message message, out string text, out bool done,
        out DateTime added)
    {
        text = "";
        done = false;
        added = DateTime.Today;

        string payload;
        if (!TryReadPayload(message, MagicItem, out payload)) return false;
        string[] parts = payload.Split(new char[] { '|' }, 3);
        if (parts.Length != 3) return false;

        done = parts[0] == "1";
        DateTime parsed;
        if (DateTime.TryParseExact(parts[1], "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
        {
            added = parsed;
        }
        try
        {
            text = Encoding.UTF8.GetString(Convert.FromBase64String(parts[2]));
        }
        catch
        {
            return false;
        }
        return text.Length > 0;
    }

    private static bool TryReadPayload(Message message, IntPtr magic, out string payload)
    {
        payload = "";
        if (message.LParam == IntPtr.Zero) return false;
        CopyDataStruct data = (CopyDataStruct)Marshal.PtrToStructure(
            message.LParam, typeof(CopyDataStruct));
        if (data.dwData != magic) return false;
        if (data.cbData <= 0 || data.cbData > 16384 || data.lpData == IntPtr.Zero) return false;

        byte[] bytes = new byte[data.cbData];
        Marshal.Copy(data.lpData, bytes, 0, bytes.Length);
        int length = 0;
        while (length < bytes.Length && bytes[length] != 0) length++;
        payload = Encoding.UTF8.GetString(bytes, 0, length);
        return true;
    }
}

internal sealed class WidgetMenuColors : ProfessionalColorTable
{
    private readonly WidgetTheme T;

    public WidgetMenuColors(WidgetTheme theme)
    {
        T = theme;
        UseSystemColors = false;
    }

    public override Color ToolStripDropDownBackground { get { return T.Surface; } }
    public override Color ImageMarginGradientBegin { get { return T.Surface; } }
    public override Color ImageMarginGradientMiddle { get { return T.Surface; } }
    public override Color ImageMarginGradientEnd { get { return T.Surface; } }
    public override Color MenuBorder { get { return T.Border; } }
    public override Color MenuItemBorder { get { return Ui.Mix(T.Border, T.Accent, 0.45f); } }
    public override Color MenuItemSelected { get { return T.SurfaceHover; } }
    public override Color MenuItemSelectedGradientBegin { get { return T.SurfaceHover; } }
    public override Color MenuItemSelectedGradientEnd { get { return T.SurfaceHover; } }
    public override Color SeparatorDark { get { return T.Border; } }
    public override Color SeparatorLight { get { return T.Bg; } }
}

internal static class WidgetMenu
{
    public static ContextMenuStrip Create(WidgetTheme theme)
    {
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.ShowImageMargin = false;
        menu.ShowCheckMargin = false;
        menu.BackColor = theme.Surface;
        menu.ForeColor = theme.Text;
        menu.Font = WidgetFonts.Input;
        menu.Padding = new Padding(Ui.Px(4), Ui.Px(4), Ui.Px(4), Ui.Px(4));
        menu.DropShadowEnabled = true;
        ToolStripProfessionalRenderer renderer =
            new ToolStripProfessionalRenderer(new WidgetMenuColors(theme));
        renderer.RoundedEdges = false;
        menu.Renderer = renderer;
        return menu;
    }

    public static ToolStripMenuItem CreateItem(WidgetTheme theme, string text, bool danger)
    {
        ToolStripMenuItem item = new ToolStripMenuItem(text);
        item.ForeColor = danger ? theme.Danger : theme.Text;
        item.Padding = new Padding(Ui.Px(10), Ui.Px(4), Ui.Px(14), Ui.Px(4));
        return item;
    }
}

internal abstract class FloatingWidgetForm : Form
{
    protected readonly WidgetTheme T;
    protected readonly WidgetStorage Storage;
    protected readonly WidgetHeader Header;

    private bool pinned = true;
    private Icon smallIcon;

    protected FloatingWidgetForm(WidgetTheme theme, WidgetStorage storage, string title, string subtitle)
    {
        T = theme;
        Storage = storage;

        Text = title;
        Icon = LoadAppIcon();
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = true;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = T.Bg;
        DoubleBuffered = true;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);

        Header = new WidgetHeader(T, title, subtitle);
        Header.PinClicked += delegate { SetPinned(!pinned, true); };
        Header.CloseClicked += delegate { Close(); };
        Controls.Add(Header);
    }

    protected int S(float value)
    {
        return Ui.Px(value);
    }

    public bool IsPinned
    {
        get { return pinned; }
    }

    protected void SetPinned(bool value, bool save)
    {
        pinned = value;
        TopMost = value;
        Header.Pinned = value;
        if (save)
        {
            Storage.Pinned = value;
            Storage.Save();
        }
    }

    // WinForms 在窗口第一次显示时可能把 TopMost 应用得过早，
    // 窗口真正出现后又落回普通层（专注窗口就遇到过）。这里在显示后
    // 检查一次实际的扩展样式，缺失时重新应用。
    protected void EnsureTopMostApplied()
    {
        if (!pinned) return;
        try
        {
            int style = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
            if ((style & NativeMethods.WS_EX_TOPMOST) == 0)
            {
                // 直接再赋一次 true 不会生效（字段已经是 true），
                // 先置 false 再置 true 才会真正调用 SetWindowPos。
                TopMost = false;
                TopMost = true;
            }
        }
        catch
        {
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        EnsureTopMostApplied();
    }

    protected virtual Point GetDefaultLocation()
    {
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        return new Point(area.Right - Width - S(20), area.Top + S(20));
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int style = NativeMethods.GetClassLong(Handle, NativeMethods.GCL_STYLE);
            NativeMethods.SetClassLong(Handle, NativeMethods.GCL_STYLE,
                style | NativeMethods.CS_DROPSHADOW);
        }
        catch
        {
        }
        ApplyTaskbarIcon();
    }

    // WinForms 自带的默认窗口图标是一张彩色方块占位图（内嵌在
    // System.Windows.Forms.dll 里），并不会使用 EXE 的图标资源，
    // 所以任务栏和 Alt+Tab 一直显示占位图。这里改为读取随 EXE
    // 一起打包的 app.ico 资源，并把 32 px / 16 px 两档图标直接
    // 设为窗口图标，保证任务栏显示程序自己的图标。
    private static Icon LoadIconFrame(int size)
    {
        try
        {
            System.IO.Stream stream = typeof(FloatingWidgetForm).Assembly
                .GetManifestResourceStream("app.ico");
            if (stream != null)
            {
                using (stream)
                {
                    return new Icon(stream, size, size);
                }
            }
        }
        catch
        {
        }
        return null;
    }

    private static Icon LoadAppIcon()
    {
        Icon icon = LoadIconFrame(32);
        if (icon != null) return icon;
        try
        {
            icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (icon != null) return icon;
        }
        catch
        {
        }
        return SystemIcons.Application;
    }

    private void ApplyTaskbarIcon()
    {
        try
        {
            if (smallIcon == null) smallIcon = LoadIconFrame(16);
            if (smallIcon != null)
            {
                NativeMethods.SendMessage(Handle, NativeMethods.WM_SETICON,
                    (IntPtr)NativeMethods.ICON_SMALL, smallIcon.Handle);
            }
        }
        catch
        {
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Storage.Load();
        SetPinned(Storage.Pinned, false);
        Location = ResolveLocation();
        OnStateReady();
    }

    private Point ResolveLocation()
    {
        Point location;
        if (Storage.X == int.MinValue || Storage.Y == int.MinValue)
        {
            location = GetDefaultLocation();
        }
        else
        {
            location = new Point(Storage.X, Storage.Y);
            Rectangle desired = new Rectangle(location, Size);
            bool visible = false;
            foreach (Screen screen in Screen.AllScreens)
            {
                Rectangle intersect = Rectangle.Intersect(desired, screen.WorkingArea);
                if (intersect.Width >= S(60) && intersect.Height >= S(28))
                {
                    visible = true;
                    break;
                }
            }

            if (!visible)
            {
                location = GetDefaultLocation();
            }
            else
            {
                Rectangle area = Screen.FromRectangle(desired).WorkingArea;
                if (location.X + Width > area.Right) location.X = area.Right - Width;
                if (location.X < area.Left) location.X = area.Left;
                if (location.Y + Height > area.Bottom) location.Y = area.Bottom - Height;
                if (location.Y < area.Top) location.Y = area.Top;
            }
        }
        return location;
    }

    protected virtual void OnStateReady()
    {
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Header.Bounds = new Rectangle(1, 1, Math.Max(1, ClientSize.Width - 2), S(56));
        if (Width > 0 && Height > 0)
        {
            using (GraphicsPath path = Ui.RoundRect(
                new RectangleF(0f, 0f, Width, Height), S(16)))
            {
                Region = new Region(path);
            }
        }
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using (SolidBrush bg = new SolidBrush(T.Bg))
        {
            e.Graphics.FillRectangle(bg, ClientRectangle);
        }

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF border = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using (Pen pen = new Pen(Ui.Mix(T.Border, T.Accent, 0.12f), 1f))
        {
            Ui.DrawRound(e.Graphics, pen, border, S(16));
        }
        base.OnPaint(e);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        Storage.X = Left;
        Storage.Y = Top;
        Storage.Pinned = pinned;
        Storage.Save();
        base.OnFormClosing(e);
    }

    protected void Persist()
    {
        Storage.X = Left;
        Storage.Y = Top;
        Storage.Pinned = pinned;
        Storage.Save();
    }
}

internal sealed class WidgetHeader : Control
{
    private readonly WidgetTheme T;
    private readonly string title;
    private readonly string subtitle;
    private string countText = "";
    private bool pinned = true;
    private int hot;
    private int down;

    public event EventHandler PinClicked;
    public event EventHandler CloseClicked;

    public WidgetHeader(WidgetTheme theme, string title, string subtitle)
    {
        T = theme;
        this.title = title;
        this.subtitle = subtitle;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = T.Bg;
        TabStop = false;
        Cursor = Cursors.Default;
    }

    public string TitleText
    {
        get { return title; }
    }

    public string CountText
    {
        get { return countText; }
        set
        {
            if (countText == value) return;
            countText = value == null ? "" : value;
            Invalidate();
        }
    }

    public bool Pinned
    {
        get { return pinned; }
        set
        {
            if (pinned == value) return;
            pinned = value;
            Invalidate();
        }
    }

    private int ButtonSize
    {
        get { return Ui.Px(28); }
    }

    private Rectangle PinRect
    {
        get
        {
            int size = ButtonSize;
            int y = (Height - size) / 2;
            int x = Width - Ui.Px(12) - size * 2 - Ui.Px(6);
            return new Rectangle(x, y, size, size);
        }
    }

    private Rectangle CloseRect
    {
        get
        {
            int size = ButtonSize;
            int y = (Height - size) / 2;
            int x = Width - Ui.Px(12) - size;
            return new Rectangle(x, y, size, size);
        }
    }

    private int HitTest(Point point)
    {
        if (CloseRect.Contains(point)) return 2;
        if (PinRect.Contains(point)) return 1;
        return 0;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int next = HitTest(e.Location);
        if (next != hot)
        {
            hot = next;
            Cursor = hot == 0 ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (down == 0 && hot != 0)
        {
            hot = 0;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        int hit = HitTest(e.Location);
        if (hit == 0)
        {
            Form form = FindForm();
            if (form != null)
            {
                NativeMethods.ReleaseCapture();
                NativeMethods.SendMessage(form.Handle, NativeMethods.WM_NCLBUTTONDOWN,
                    (IntPtr)NativeMethods.HTCAPTION, IntPtr.Zero);
            }
            return;
        }
        down = hit;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        int hit = HitTest(e.Location);
        int pressed = down;
        down = 0;
        Invalidate();
        if (pressed == 0 || pressed != hit) return;
        if (pressed == 1 && PinClicked != null) PinClicked(this, EventArgs.Empty);
        else if (pressed == 2 && CloseClicked != null) CloseClicked(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush bg = new SolidBrush(T.Bg))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        int accentX = Ui.Px(14);
        int accentY = Ui.Px(14);
        int accentW = Ui.Px(3);
        int accentH = Height - Ui.Px(28);
        if (accentH > Ui.Px(28)) accentH = Ui.Px(28);
        using (SolidBrush accent = new SolidBrush(T.Accent))
        {
            Ui.FillRound(g, accent,
                new RectangleF(accentX, accentY, accentW, accentH),
                accentW / 2f);
        }

        int textX = Ui.Px(25);
        int rightLimit = PinRect.Left - Ui.Px(10);
        int countWidth = 0;
        if (countText.Length > 0)
        {
            Size measured = TextRenderer.MeasureText(countText, WidgetFonts.Count,
                new Size(1000, 200), TextFormatFlags.NoPadding);
            countWidth = measured.Width + Ui.Px(16);
        }

        int titleWidth = rightLimit - countWidth - textX;
        if (titleWidth < Ui.Px(40)) titleWidth = Ui.Px(40);
        TextRenderer.DrawText(g, title, WidgetFonts.Title,
            new Rectangle(textX, Ui.Px(7), titleWidth, Ui.Px(23)),
            T.Text,
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        TextRenderer.DrawText(g, subtitle, WidgetFonts.Subtitle,
            new Rectangle(textX, Ui.Px(29), titleWidth, Ui.Px(17)),
            T.Muted,
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (countText.Length > 0)
        {
            Rectangle countRect = new Rectangle(
                rightLimit - countWidth,
                (Height - Ui.Px(19)) / 2,
                countWidth,
                Ui.Px(19));
            using (SolidBrush fill = new SolidBrush(T.Surface))
            using (Pen border = new Pen(T.Border, 1f))
            {
                Ui.FillRound(g, fill, countRect, countRect.Height / 2f);
                Ui.DrawRound(g, border, countRect, countRect.Height / 2f);
            }
            TextRenderer.DrawText(g, countText, WidgetFonts.Count, countRect,
                T.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }

        DrawButton(g, PinRect, 1, pinned);
        DrawButton(g, CloseRect, 2, false);

        using (Pen divider = new Pen(Ui.Alpha(T.Border, 150), 1f))
        {
            g.DrawLine(divider, Ui.Px(1), Height - 1, Width - Ui.Px(1), Height - 1);
        }
        base.OnPaint(e);
    }

    private void DrawButton(Graphics g, Rectangle rect, int kind, bool active)
    {
        bool isHot = hot == kind;
        bool isDown = down == kind;
        Color fill = kind == 2 && isHot
            ? Ui.Mix(T.Bg, T.Danger, 0.18f)
            : (isHot ? T.SurfaceHover : Color.Empty);
        if (isDown && kind == 2) fill = Ui.Mix(T.Bg, T.Danger, 0.28f);
        else if (isDown) fill = T.SurfaceHover;
        if (fill != Color.Empty)
        {
            using (SolidBrush brush = new SolidBrush(fill))
            {
                Ui.FillRound(g, brush, rect, Ui.Px(8));
            }
        }

        float cx = rect.X + rect.Width / 2f;
        float cy = rect.Y + rect.Height / 2f;
        float s = Ui.Px(1f);

        if (kind == 1)
        {
            Color color = active ? T.Accent : (isHot ? T.Text : T.Muted);
            if (active)
            {
                using (SolidBrush soft = new SolidBrush(T.AccentSoft))
                {
                    Ui.FillRound(g, soft, rect, Ui.Px(8));
                }
            }
            using (SolidBrush brush = new SolidBrush(color))
            using (Pen pen = new Pen(color, 1.7f * s))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.FillEllipse(brush, cx - 3.2f * s, cy - 7.0f * s, 6.4f * s, 6.4f * s);
                PointF[] body = new PointF[]
                {
                    new PointF(cx - 5.1f * s, cy - 0.8f * s),
                    new PointF(cx + 5.1f * s, cy - 0.8f * s),
                    new PointF(cx + 2.4f * s, cy + 3.7f * s),
                    new PointF(cx - 2.4f * s, cy + 3.7f * s)
                };
                g.FillPolygon(brush, body);
                g.DrawLine(pen, cx, cy + 3.5f * s, cx, cy + 7.2f * s);
            }
        }
        else
        {
            Color color = isHot ? T.Danger : T.Muted;
            using (Pen pen = new Pen(color, 1.7f * s))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, cx - 4.2f * s, cy - 4.2f * s, cx + 4.2f * s, cy + 4.2f * s);
                g.DrawLine(pen, cx + 4.2f * s, cy - 4.2f * s, cx - 4.2f * s, cy + 4.2f * s);
            }
        }
    }
}

internal sealed class AddBar : Control
{
    private readonly WidgetTheme T;
    private readonly TextBox input;
    private string cueText;
    private bool canAdd = true;
    private bool plusHot;
    private bool plusDown;

    public event EventHandler AddRequested;

    public AddBar(WidgetTheme theme, string initialCue)
    {
        T = theme;
        cueText = initialCue;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = T.Bg;
        TabStop = false;

        input = new TextBox();
        input.BorderStyle = BorderStyle.None;
        input.BackColor = T.Surface;
        input.ForeColor = T.Text;
        input.Font = WidgetFonts.Input;
        input.AutoSize = false;
        input.ShortcutsEnabled = true;
        input.TextChanged += delegate { Invalidate(); };
        input.GotFocus += delegate { Invalidate(); };
        input.LostFocus += delegate { Invalidate(); };
        input.KeyDown += InputKeyDown;
        Controls.Add(input);
    }

    public bool CanAdd
    {
        get { return canAdd; }
        set
        {
            if (canAdd == value) return;
            canAdd = value;
            input.ReadOnly = !value;
            input.TabStop = value;
            input.ForeColor = value ? T.Text : T.Muted;
            input.Visible = value;
            plusHot = false;
            plusDown = false;
            Cursor = Cursors.Default;
            ApplyCue();
            Invalidate();
        }
    }

    public void SetCue(string cue)
    {
        cueText = cue;
        ApplyCue();
        Invalidate();
    }

    public void FocusInput()
    {
        if (!canAdd) return;
        input.Focus();
        input.Select(input.TextLength, 0);
    }

    public void ClearInput()
    {
        input.Text = "";
    }

    public string InputText
    {
        get { return input.Text; }
    }

    private Rectangle PlusRect
    {
        get
        {
            int size = Ui.Px(30);
            return new Rectangle(Width - Ui.Px(12) - size,
                (Height - size) / 2, size, size);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyCue();
        LayoutInput();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutInput();
    }

    private void LayoutInput()
    {
        if (input == null) return;
        int x = Ui.Px(14);
        int right = PlusRect.Left - Ui.Px(6);
        int width = right - x;
        if (width < Ui.Px(20)) width = Ui.Px(20);
        int textHeight = input.PreferredHeight;
        input.SetBounds(x, (Height - textHeight) / 2 + Ui.Px(1), width, textHeight);
    }

    private void ApplyCue()
    {
        try
        {
            IntPtr handle = input.Handle;
            NativeMethods.SendMessage(handle, NativeMethods.EM_SETCUEBANNER,
                (IntPtr)1, cueText);
        }
        catch
        {
        }
    }

    private void InputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter) return;
        e.SuppressKeyPress = true;
        e.Handled = true;
        TriggerAdd();
    }

    private void TriggerAdd()
    {
        if (!canAdd) return;
        if (input.Text.Trim().Length == 0) return;
        if (AddRequested != null) AddRequested(this, EventArgs.Empty);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool hot = canAdd && PlusRect.Contains(e.Location);
        if (hot != plusHot)
        {
            plusHot = hot;
            Cursor = hot ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (plusHot)
        {
            plusHot = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !canAdd) return;
        if (PlusRect.Contains(e.Location))
        {
            plusDown = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        bool shouldAdd = plusDown && PlusRect.Contains(e.Location);
        plusDown = false;
        Invalidate();
        if (shouldAdd) TriggerAdd();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush bg = new SolidBrush(T.Bg))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        RectangleF field = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        using (SolidBrush fill = new SolidBrush(T.Surface))
        {
            Ui.FillRound(g, fill, field, Ui.Px(12));
        }
        Color borderColor = input.Focused && canAdd
            ? Ui.Mix(T.Border, T.Accent, 0.72f)
            : T.Border;
        using (Pen border = new Pen(borderColor, 1f))
        {
            Ui.DrawRound(g, border, field, Ui.Px(12));
        }

        Rectangle plus = PlusRect;
        Color plusFill = canAdd ? T.Accent : T.SurfaceHover;
        if (plusHot) plusFill = Ui.Mix(plusFill, Color.White, 0.10f);
        if (plusDown) plusFill = Ui.Mix(plusFill, Color.Black, 0.10f);
        using (SolidBrush fill = new SolidBrush(plusFill))
        {
            g.FillEllipse(fill, plus);
        }

        Color plusMark = canAdd ? T.Bg : T.Muted;
        float cx = plus.X + plus.Width / 2f;
        float cy = plus.Y + plus.Height / 2f;
        float arm = Ui.Px(5f);
        using (Pen pen = new Pen(plusMark, 1.9f * Ui.Scale))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            g.DrawLine(pen, cx - arm, cy, cx + arm, cy);
            g.DrawLine(pen, cx, cy - arm, cx, cy + arm);
        }

        if (!canAdd)
        {
            int labelX = Ui.Px(14);
            int labelRight = plus.Left - Ui.Px(8);
            Rectangle labelRect = new Rectangle(labelX, 0,
                Math.Max(Ui.Px(20), labelRight - labelX), Height);
            TextRenderer.DrawText(g, cueText, WidgetFonts.Input, labelRect, T.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix);
        }
        base.OnPaint(e);
    }
}

internal sealed class WidgetNotice : Control
{
    private readonly WidgetTheme T;
    private string message = "";
    private Bitmap backdrop;
    private RectangleF card;
    private RectangleF button;
    private bool buttonHot;
    private bool buttonDown;

    public event EventHandler Dismissed;

    public WidgetNotice(WidgetTheme theme)
    {
        T = theme;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);
        BackColor = T.Bg;
        TabStop = true;
        Visible = false;
    }

    public void ShowNotice(string text, Control host)
    {
        message = text == null ? "" : text;
        if (host == null) return;

        if (Visible) Visible = false;
        Bounds = new Rectangle(Point.Empty, host.ClientSize);
        if (backdrop != null)
        {
            backdrop.Dispose();
            backdrop = null;
        }
        try
        {
            Bitmap shot = new Bitmap(Math.Max(1, host.Width), Math.Max(1, host.Height));
            host.DrawToBitmap(shot,
                new Rectangle(0, 0, shot.Width, shot.Height));
            backdrop = shot;
        }
        catch
        {
            backdrop = null;
        }

        Visible = true;
        BringToFront();
        Focus();
        Invalidate();
    }

    public void Dismiss()
    {
        if (!Visible) return;
        Visible = false;
        if (backdrop != null)
        {
            backdrop.Dispose();
            backdrop = null;
        }
        EventHandler handler = Dismissed;
        if (handler != null) handler(this, EventArgs.Empty);
    }

    private void LayoutNotice()
    {
        int cardWidth = Math.Min(Ui.Px(300), Width - Ui.Px(40));
        if (cardWidth < Ui.Px(200))
        {
            cardWidth = Math.Max(Ui.Px(120), Width - Ui.Px(24));
        }
        int cardHeight = Ui.Px(150);
        float x = (Width - cardWidth) / 2f;
        float y = (Height - cardHeight) / 2f;
        card = new RectangleF(x, y, cardWidth, cardHeight);

        int bw = Ui.Px(96);
        int bh = Ui.Px(34);
        button = new RectangleF(
            x + (cardWidth - bw) / 2f,
            y + cardHeight - bh - Ui.Px(20),
            bw, bh);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutNotice();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        if (backdrop != null)
        {
            g.DrawImageUnscaled(backdrop, 0, 0);
        }
        else
        {
            using (SolidBrush bg = new SolidBrush(T.Bg))
            {
                g.FillRectangle(bg, ClientRectangle);
            }
        }

        using (SolidBrush dim = new SolidBrush(Color.FromArgb(155, 5, 8, 6)))
        {
            g.FillRectangle(dim, ClientRectangle);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        for (int i = 5; i >= 1; i--)
        {
            RectangleF shadow = card;
            shadow.Inflate(i * Ui.Px(2), i * Ui.Px(2));
            shadow.Offset(0f, Ui.Px(3));
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(9 * i, 0, 0, 0)))
            {
                Ui.FillRound(g, brush, shadow, Ui.Px(16) + i);
            }
        }

        using (SolidBrush fill = new SolidBrush(T.SurfaceHover))
        {
            Ui.FillRound(g, fill, card, Ui.Px(16));
        }
        using (Pen border = new Pen(Ui.Alpha(T.Border, 235), 1f))
        {
            Ui.DrawRound(g, border, card, Ui.Px(16));
        }

        float iconSize = Ui.Px(34);
        RectangleF icon = new RectangleF(
            card.X + Ui.Px(20), card.Y + Ui.Px(22), iconSize, iconSize);
        using (SolidBrush soft = new SolidBrush(T.AccentSoft))
        {
            g.FillEllipse(soft, icon);
        }
        TextRenderer.DrawText(g, "!", WidgetFonts.Action, Rectangle.Round(icon),
            T.Accent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix);

        Rectangle textRect = new Rectangle(
            (int)icon.Right + Ui.Px(12),
            (int)card.Y + Ui.Px(18),
            Math.Max(Ui.Px(20), (int)(card.Right - icon.Right - Ui.Px(32))),
            Ui.Px(48));
        TextRenderer.DrawText(g, message, WidgetFonts.Row, textRect, T.Text,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

        Color buttonColor = buttonDown
            ? Ui.Mix(T.Accent, T.Bg, 0.28f)
            : (buttonHot ? Ui.Mix(T.Accent, T.Text, 0.16f) : T.Accent);
        using (SolidBrush fill = new SolidBrush(buttonColor))
        {
            Ui.FillRound(g, fill, button, button.Height / 2f);
        }
        TextRenderer.DrawText(g, "知道了", WidgetFonts.Action,
            Rectangle.Round(button), T.Bg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix);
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
            if (onButton || !card.Contains(e.Location))
            {
                Dismiss();
            }
            else
            {
                Invalidate();
            }
            return;
        }
        base.OnMouseUp(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
            Dismiss();
            return;
        }
        base.OnKeyDown(e);
    }

    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData == Keys.Enter || keyData == Keys.Escape)
        {
            Dismiss();
            return true;
        }
        return base.ProcessDialogKey(keyData);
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
}

internal sealed class WidgetNote : Control
{
    private readonly WidgetTheme T;
    private string leading = "";

    public WidgetNote(WidgetTheme theme, string text)
    {
        T = theme;
        Text = text;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = T.Bg;
        TabStop = false;
    }

    // 底部提示左侧的附加文字，例如快捷清单的累计添加统计。
    public string Leading
    {
        get { return leading; }
        set
        {
            string next = value == null ? "" : value;
            if (leading == next) return;
            leading = next;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        using (SolidBrush bg = new SolidBrush(T.Bg))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        using (Pen line = new Pen(Ui.Alpha(T.Border, 150), 1f))
        {
            g.DrawLine(line, Ui.Px(6), 0.5f, Width - Ui.Px(6), 0.5f);
        }

        Color color = Ui.Mix(T.Muted, T.Text, 0.10f);
        int top = Ui.Px(2);
        int textHeight = Height - Ui.Px(2);
        if (leading.Length == 0)
        {
            TextRenderer.DrawText(g, Text, WidgetFonts.Note,
                new Rectangle(0, top, Width, textHeight), color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        else
        {
            int left = Ui.Px(6);
            Size measured = TextRenderer.MeasureText(leading, WidgetFonts.Note,
                new Size(1000, 100), TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, leading, WidgetFonts.Note,
                new Rectangle(left, top, measured.Width + Ui.Px(2), textHeight),
                Ui.Mix(T.Muted, T.Accent, 0.55f),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix);

            int start = left + measured.Width + Ui.Px(12);
            int width = Math.Max(Ui.Px(20), Width - Ui.Px(6) - start);
            TextRenderer.DrawText(g, Text, WidgetFonts.Note,
                new Rectangle(start, top, width, textHeight), color,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
        base.OnPaint(e);
    }
}

internal sealed class ActionButton : Control
{
    private readonly WidgetTheme T;
    private string label = "";
    private bool hot;
    private bool down;

    public ActionButton(WidgetTheme theme)
    {
        T = theme;
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);
        BackColor = T.Bg;
        TabStop = true;
        Cursor = Cursors.Hand;
    }

    public string Label
    {
        get { return label; }
        set
        {
            if (label == value) return;
            label = value == null ? "" : value;
            Invalidate();
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hot = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hot = false;
        down = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled) return;
        down = true;
        Focus();
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        down = false;
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!Enabled) return;
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            OnClick(EventArgs.Empty);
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

        RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
        Color fill;
        Color border;
        Color text;
        if (!Enabled)
        {
            fill = T.Surface;
            border = T.Border;
            text = T.Muted;
        }
        else
        {
            fill = T.AccentSoft;
            if (hot) fill = Ui.Mix(fill, T.Accent, 0.07f);
            if (down) fill = Ui.Mix(fill, T.Accent, 0.12f);
            border = Ui.Mix(T.Border, T.Accent, 0.55f);
            text = T.Accent;
        }

        using (SolidBrush brush = new SolidBrush(fill))
        {
            Ui.FillRound(g, brush, rect, Ui.Px(10));
        }
        using (Pen pen = new Pen(border, 1f))
        {
            Ui.DrawRound(g, pen, rect, Ui.Px(10));
        }
        TextRenderer.DrawText(g, label, WidgetFonts.Action, ClientRectangle, text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        base.OnPaint(e);
    }
}

internal sealed class TodoListControl : Control
{
    private const int PartNone = 0;
    private const int PartCheck = 1;
    private const int PartDelete = 2;
    private const int PartBody = 3;
    private const int PartScroll = 4;

    private readonly WidgetTheme T;
    private readonly bool allowReorder;
    private readonly bool allowScroll;
    private readonly bool showDate;
    private readonly int rowHeight;
    private readonly int rowGap;

    private List<TodoItem> items = new List<TodoItem>();
    private string emptyTitle = "";
    private string emptyHint = "";

    private int hotIndex = -1;
    private int hotPart = PartNone;
    private int pressedIndex = -1;
    private int pressedPart = PartNone;

    private TextBox editor;
    private int editIndex = -1;
    private int lastBodyIndex = -1;
    private int lastBodyTick;

    private bool pendingDrag;
    private bool dragging;
    private int dragIndex = -1;
    private int dropIndex = -1;
    private float dragStartY;
    private float dragOffsetY;
    private float dragY;

    private float scrollOffset;
    private bool scrollHot;
    private bool scrollDragging;
    private float scrollGrab;

    // 除草器专用：悬停在被省略号截断的待办上时，让文字来回滚动显示完整内容。
    private readonly System.Windows.Forms.Timer marqueeTimer;
    private bool hoverMarquee;
    private int marqueeIndex = -1;
    private int marqueeMax;
    private int marqueeTextWidth;
    private float marqueeOffset;
    private int marqueeDirection = 1;
    private int marqueeHold;
    private int marqueeLastTick;

    public event EventHandler Changed;
    public event Action<int, Point> RowContextRequested;

    public int MaxTextLength { get; set; }

    // 编辑提交前校验；返回 false 时不保存修改，由调用方负责提示。
    public Func<int, string, bool> ValidateText { get; set; }

    public bool HoverMarquee
    {
        get { return hoverMarquee; }
        set
        {
            if (hoverMarquee == value) return;
            hoverMarquee = value;
            if (!value) ResetMarquee();
        }
    }

    public int ScrollOffset
    {
        get { return (int)Math.Round(scrollOffset); }
        set
        {
            scrollOffset = value;
            ClampScroll();
            Invalidate();
        }
    }

    public TodoListControl(WidgetTheme theme, bool allowReorder, bool allowScroll,
        bool showDate)
    {
        T = theme;
        this.allowReorder = allowReorder;
        this.allowScroll = allowScroll;
        this.showDate = showDate;
        rowHeight = Ui.Px(showDate ? 56 : 50);
        rowGap = Ui.Px(4);

        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = T.Bg;
        TabStop = false;

        marqueeTimer = new System.Windows.Forms.Timer();
        marqueeTimer.Interval = 30;
        marqueeTimer.Tick += MarqueeTick;
    }

    public List<TodoItem> Items
    {
        get { return items; }
        set
        {
            CancelEdit();
            ResetMarquee();
            items = value ?? new List<TodoItem>();
            scrollOffset = 0f;
            hotIndex = -1;
            pressedIndex = -1;
            pendingDrag = false;
            dragging = false;
            Invalidate();
        }
    }

    public string EmptyTitle
    {
        get { return emptyTitle; }
        set { emptyTitle = value ?? ""; Invalidate(); }
    }

    public string EmptyHint
    {
        get { return emptyHint; }
        set { emptyHint = value ?? ""; Invalidate(); }
    }

    public void ResetScroll()
    {
        scrollOffset = 0f;
        Invalidate();
    }

    public void RefreshItems(bool resetScroll)
    {
        if (resetScroll) scrollOffset = 0f;
        ClampScroll();
        if (editIndex >= items.Count) CancelEdit();
        if (hotIndex >= items.Count)
        {
            hotIndex = -1;
            hotPart = PartNone;
        }
        Invalidate();
    }

    public void ScrollToEnd()
    {
        if (!allowScroll) return;
        ResetMarquee();
        scrollOffset = MaxScroll;
        Invalidate();
    }

    private void UpdateMarquee(int index, int part)
    {
        if (!hoverMarquee)
        {
            if (marqueeTimer.Enabled) ResetMarquee();
            return;
        }
        if (editIndex >= 0 || dragging || pendingDrag || index < 0 ||
            part != PartBody)
        {
            ResetMarquee();
            return;
        }
        if (index == marqueeIndex) return;

        ResetMarquee();
        string text = items[index].Text;
        if (string.IsNullOrEmpty(text)) return;

        Size measured = TextRenderer.MeasureText(text, TitleFont(index),
            new Size(100000, 100),
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
            TextFormatFlags.NoPrefix);
        int width = TitleTextRect(index, RowRect(index)).Width;
        int overflow = measured.Width - width + Ui.Px(2);
        if (overflow <= 0) return;

        marqueeIndex = index;
        marqueeMax = overflow;
        marqueeTextWidth = measured.Width;
        marqueeLastTick = Environment.TickCount;
        marqueeTimer.Start();
    }

    private void MarqueeTick(object sender, EventArgs e)
    {
        if (!hoverMarquee || editIndex >= 0 || marqueeIndex < 0 ||
            marqueeIndex >= items.Count || marqueeMax <= 0)
        {
            ResetMarquee();
            return;
        }

        int now = Environment.TickCount;
        int elapsed = now - marqueeLastTick;
        marqueeLastTick = now;
        if (elapsed <= 0 || elapsed > 200) elapsed = 30;

        if (marqueeHold > 0)
        {
            marqueeHold -= elapsed;
            if (marqueeHold < 0) marqueeHold = 0;
            return;
        }

        float previous = marqueeOffset;
        marqueeOffset += Ui.Px(58) * (elapsed / 1000f) * marqueeDirection;
        if (marqueeOffset >= marqueeMax)
        {
            marqueeOffset = marqueeMax;
            marqueeDirection = -1;
            marqueeHold = 1100;
        }
        else if (marqueeOffset <= 0f)
        {
            marqueeOffset = 0f;
            marqueeDirection = 1;
            marqueeHold = 800;
        }

        if ((int)Math.Round(previous) != (int)Math.Round(marqueeOffset))
        {
            Invalidate();
        }
    }

    private void ResetMarquee()
    {
        marqueeIndex = -1;
        marqueeMax = 0;
        marqueeTextWidth = 0;
        marqueeOffset = 0f;
        marqueeDirection = 1;
        marqueeHold = 0;
        if (marqueeTimer != null && marqueeTimer.Enabled)
        {
            marqueeTimer.Stop();
            Invalidate();
        }
    }

    public void CommitEdit()
    {
        if (editIndex >= 0) EndEdit(true);
    }

    private int ContentWidth
    {
        get { return Width - (allowScroll ? Ui.Px(8) : 0); }
    }

    private float RowPitch
    {
        get { return rowHeight + rowGap; }
    }

    private float ContentHeight
    {
        get
        {
            if (items.Count == 0) return 0f;
            return items.Count * rowHeight + (items.Count - 1) * rowGap;
        }
    }

    private float MaxScroll
    {
        get
        {
            if (!allowScroll) return 0f;
            float max = ContentHeight - Height;
            return max > 0f ? max : 0f;
        }
    }

    private RectangleF RowRect(int index)
    {
        return new RectangleF(0f, index * RowPitch - scrollOffset,
            ContentWidth, rowHeight);
    }

    private RectangleF CheckRect(int index)
    {
        RectangleF row = RowRect(index);
        int box = Ui.Px(18);
        int x = (int)Math.Round(row.X) + (allowReorder ? Ui.Px(34) : Ui.Px(12));
        return new RectangleF(x, TitleCenterY(row) - box / 2f, box, box);
    }

    private RectangleF DeleteRect(int index)
    {
        RectangleF row = RowRect(index);
        int size = Ui.Px(28);
        return new RectangleF(row.Right - Ui.Px(9) - size,
            TitleCenterY(row) - size / 2f, size, size);
    }

    private float TitleCenterY(RectangleF row)
    {
        return row.Y + (showDate ? Ui.Px(18) : rowHeight / 2f);
    }

    private Rectangle TitleTextRect(int index, RectangleF row)
    {
        int textX = (int)Math.Round(CheckRect(index).Right + Ui.Px(10));
        int textRight = (int)Math.Round(row.Right - Ui.Px(38));
        int textWidth = Math.Max(Ui.Px(10), textRight - textX);
        if (showDate)
        {
            return new Rectangle(textX, (int)Math.Round(row.Y + Ui.Px(6)),
                textWidth, Ui.Px(24));
        }
        return new Rectangle(textX, (int)Math.Round(row.Y + Ui.Px(6)),
            textWidth, (int)Math.Round(row.Height - Ui.Px(12)));
    }

    private Font TitleFont(int index)
    {
        return index >= 0 && index < items.Count && items[index].Done
            ? WidgetFonts.RowDone
            : WidgetFonts.Row;
    }

    private RectangleF GripRect(int index)
    {
        RectangleF row = RowRect(index);
        return new RectangleF(row.X + Ui.Px(10),
            row.Y + Ui.Px(10), Ui.Px(12), rowHeight - Ui.Px(20));
    }

    private int HitRow(Point point)
    {
        if (items.Count == 0) return -1;
        float adjusted = point.Y + scrollOffset;
        if (adjusted < 0f) return -1;
        int index = (int)Math.Floor(adjusted / RowPitch);
        if (index < 0 || index >= items.Count) return -1;
        if (!RowRect(index).Contains(point.X, point.Y)) return -1;
        return index;
    }

    private static bool InflatedContains(RectangleF rect, Point point, int amount)
    {
        RectangleF inflated = rect;
        inflated.Inflate(amount, amount);
        return inflated.Contains(point.X, point.Y);
    }

    private int PartAt(Point point, int index)
    {
        if (index < 0) return PartNone;
        if (InflatedContains(CheckRect(index), point, Ui.Px(5))) return PartCheck;
        if (DeleteRect(index).Contains(point.X, point.Y)) return PartDelete;
        return PartBody;
    }

    private RectangleF ScrollThumbRect()
    {
        if (MaxScroll <= 0f) return RectangleF.Empty;
        float trackHeight = Height;
        float content = ContentHeight;
        float thumbHeight = content <= 0f ? trackHeight : trackHeight * trackHeight / content;
        float minimum = Ui.Px(26);
        if (thumbHeight < minimum) thumbHeight = minimum;
        if (thumbHeight > trackHeight) thumbHeight = trackHeight;
        float top = 0f;
        if (MaxScroll > 0f)
        {
            top = (scrollOffset / MaxScroll) * (trackHeight - thumbHeight);
        }
        return new RectangleF(Width - Ui.Px(6), top, Ui.Px(3), thumbHeight);
    }

    private bool IsScrollHit(Point point)
    {
        if (MaxScroll <= 0f) return false;
        return point.X >= Width - Ui.Px(13);
    }

    public void BeginEdit(int index)
    {
        if (index < 0 || index >= items.Count) return;
        EnsureEditor();

        ResetMarquee();
        pendingDrag = false;
        dragging = false;
        dragIndex = -1;
        pressedIndex = -1;
        pressedPart = PartNone;
        Capture = false;
        Cursor = Cursors.Default;
        hotIndex = -1;
        hotPart = PartNone;

        editIndex = index;
        editor.MaxLength = MaxTextLength > 0 ? MaxTextLength : 32767;
        editor.Text = items[index].Text;
        PositionEditor();
        editor.Visible = true;
        editor.BringToFront();
        editor.Focus();
        editor.SelectAll();
        Invalidate();
    }

    private void EnsureEditor()
    {
        if (editor != null) return;
        editor = new TextBox();
        editor.BorderStyle = BorderStyle.None;
        editor.BackColor = T.RowHover;
        editor.ForeColor = T.Text;
        editor.Font = WidgetFonts.Row;
        editor.AutoSize = false;
        editor.ShortcutsEnabled = true;
        editor.Visible = false;
        editor.KeyDown += EditorKeyDown;
        editor.LostFocus += EditorLostFocus;
        Controls.Add(editor);
    }

    private void EditorLostFocus(object sender, EventArgs e)
    {
        EndEdit(true);
    }

    private void EditorKeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
            EndEdit(true);
        }
        else if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
            EndEdit(false);
        }
    }

    private void PositionEditor()
    {
        if (editor == null || editIndex < 0 || editIndex >= items.Count) return;
        RectangleF row = RowRect(editIndex);
        int textX = (int)Math.Round(CheckRect(editIndex).Right + Ui.Px(10));
        int textRight = (int)Math.Round(row.Right - Ui.Px(38));
        int height = editor.PreferredHeight;
        if (height <= 0) height = Ui.Px(20);
        int top;
        if (showDate)
        {
            top = (int)Math.Round(row.Y + Ui.Px(6) + (Ui.Px(24) - height) / 2f);
        }
        else
        {
            top = (int)Math.Round(row.Y + (row.Height - height) / 2f);
        }
        editor.SetBounds(textX, top,
            Math.Max(Ui.Px(20), textRight - textX), height);
    }

    private void EndEdit(bool commit)
    {
        if (editIndex < 0) return;
        int index = editIndex;
        editIndex = -1;
        string text = editor.Text.Trim();
        editor.Visible = false;
        bool changed = false;
        if (commit && index >= 0 && index < items.Count && text.Length > 0)
        {
            if (MaxTextLength > 0 && text.Length > MaxTextLength)
            {
                text = text.Substring(0, MaxTextLength);
            }
            if (!string.Equals(text, items[index].Text, StringComparison.Ordinal))
            {
                // 先把编辑框收起并重绘，提示层截取到的会是提交前的界面。
                Invalidate();
                Update();
                if (ValidateText != null && !ValidateText(index, text))
                {
                    return;
                }
                items[index].Text = text;
                changed = true;
            }
        }
        Invalidate();
        if (changed) RaiseChanged();
    }

    private void CancelEdit()
    {
        if (editIndex < 0) return;
        editIndex = -1;
        if (editor != null) editor.Visible = false;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (editIndex >= 0)
        {
            Cursor = Cursors.Default;
            return;
        }

        if (scrollDragging)
        {
            ResetMarquee();
            float thumbHeight = ScrollThumbRect().Height;
            float track = Height - thumbHeight;
            float top = e.Y - scrollGrab;
            if (top < 0f) top = 0f;
            if (top > track) top = track;
            float ratio = track <= 0f ? 0f : top / track;
            scrollOffset = ratio * MaxScroll;
            Invalidate();
            return;
        }

        if (pendingDrag && !dragging && e.Button == MouseButtons.Left)
        {
            if (Math.Abs(e.Y - dragStartY) > Ui.Px(4))
            {
                dragging = true;
                dropIndex = ComputeDropIndex(e.Y);
                hotIndex = -1;
                hotPart = PartNone;
                Cursor = Cursors.SizeNS;
                Invalidate();
            }
        }

        if (dragging)
        {
            ResetMarquee();
            dragY = e.Y - dragOffsetY;
            dropIndex = ComputeDropIndex(e.Y);
            Invalidate();
            return;
        }

        int index = -1;
        int part = PartNone;
        bool scroll = IsScrollHit(e.Location);
        if (scroll)
        {
            part = PartScroll;
            index = -1;
        }
        else
        {
            index = HitRow(e.Location);
            if (index >= 0) part = PartAt(e.Location, index);
        }

        bool hotChanged = index != hotIndex || part != hotPart || scroll != scrollHot;
        hotIndex = index;
        hotPart = part;
        scrollHot = scroll;
        UpdateMarquee(index, part);
        if (hotChanged)
        {
            if (part == PartScroll) Cursor = Cursors.Hand;
            else if (part == PartCheck || part == PartDelete) Cursor = Cursors.Hand;
            else if (part == PartBody && allowReorder) Cursor = Cursors.SizeNS;
            else Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (dragging || scrollDragging) return;
        ResetMarquee();
        hotIndex = -1;
        hotPart = PartNone;
        scrollHot = false;
        Cursor = Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;

        if (editIndex >= 0) EndEdit(true);
        ResetMarquee();

        if (IsScrollHit(e.Location))
        {
            RectangleF thumb = ScrollThumbRect();
            if (thumb == RectangleF.Empty) return;
            scrollGrab = e.Y - thumb.Y;
            if (scrollGrab < 0f || scrollGrab > thumb.Height)
            {
                scrollGrab = thumb.Height / 2f;
                float track = Height - thumb.Height;
                float top = e.Y - scrollGrab;
                if (top < 0f) top = 0f;
                if (top > track) top = track;
                scrollOffset = track <= 0f ? 0f : (top / track) * MaxScroll;
            }
            scrollDragging = true;
            Capture = true;
            Invalidate();
            return;
        }

        int index = HitRow(e.Location);
        if (index < 0) return;
        int part = PartAt(e.Location, index);

        if (part == PartBody)
        {
            int now = Environment.TickCount;
            if (index == lastBodyIndex &&
                now - lastBodyTick <= SystemInformation.DoubleClickTime)
            {
                lastBodyIndex = -1;
                BeginEdit(index);
                return;
            }
            lastBodyIndex = index;
            lastBodyTick = now;
        }
        else
        {
            lastBodyIndex = -1;
        }

        pressedIndex = index;
        pressedPart = part;

        if (part == PartCheck || part == PartDelete)
        {
            Capture = true;
            Invalidate();
            return;
        }

        if (part == PartBody && allowReorder)
        {
            pendingDrag = true;
            dragging = false;
            dragIndex = index;
            dragStartY = e.Y;
            dragOffsetY = e.Y - RowRect(index).Y;
            dropIndex = index;
            Capture = true;
            Cursor = Cursors.SizeNS;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (e.Button == MouseButtons.Right)
        {
            if (editIndex >= 0) EndEdit(true);
            int rightIndex = HitRow(e.Location);
            if (rightIndex >= 0 && RowContextRequested != null)
            {
                RowContextRequested(rightIndex, e.Location);
            }
            return;
        }

        if (e.Button != MouseButtons.Left) return;

        if (scrollDragging)
        {
            scrollDragging = false;
            Capture = false;
            Invalidate();
            return;
        }

        if (dragging)
        {
            int from = dragIndex;
            int moved = dragIndex;
            if (dragIndex >= 0 && dragIndex < items.Count)
            {
                TodoItem draggedItem = items[dragIndex];
                items.RemoveAt(dragIndex);
                int insert = dropIndex;
                if (insert < 0) insert = 0;
                if (insert > items.Count) insert = items.Count;
                if (insert == dragIndex) insert = Math.Min(insert, items.Count);
                items.Insert(insert, draggedItem);
                moved = insert;
            }

            dragging = false;
            pendingDrag = false;
            dragIndex = -1;
            pressedIndex = -1;
            pressedPart = PartNone;
            Capture = false;
            Cursor = Cursors.Default;
            Invalidate();
            if (moved != from) RaiseChanged();
            return;
        }

        int index = HitRow(e.Location);
        int part = PartAt(e.Location, index);
        int hitIndex = pressedIndex;
        int hitPart = pressedPart;
        pendingDrag = false;
        pressedIndex = -1;
        pressedPart = PartNone;
        Capture = false;

        if (hitIndex >= 0 && hitIndex == index && hitPart == part)
        {
            if (part == PartCheck)
            {
                if (hitIndex < items.Count)
                {
                    items[hitIndex].Done = !items[hitIndex].Done;
                    Invalidate();
                    RaiseChanged();
                }
            }
            else if (part == PartDelete)
            {
                if (hitIndex < items.Count)
                {
                    items.RemoveAt(hitIndex);
                    ClampScroll();
                    hotIndex = -1;
                    hotPart = PartNone;
                    Invalidate();
                    RaiseChanged();
                }
            }
        }
        else
        {
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (editIndex >= 0) EndEdit(true);
        if (!allowScroll || MaxScroll <= 0f) return;
        ResetMarquee();
        int steps = e.Delta / 120;
        if (steps == 0) steps = e.Delta > 0 ? 1 : -1;
        scrollOffset -= steps * Ui.Px(54);
        ClampScroll();
        Invalidate();
        hotIndex = -1;
        hotPart = PartNone;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        ClampScroll();
    }

    private void ClampScroll()
    {
        float max = MaxScroll;
        if (scrollOffset < 0f) scrollOffset = 0f;
        if (scrollOffset > max) scrollOffset = max;
    }

    private int ComputeDropIndex(float mouseY)
    {
        int target = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (i == dragIndex) continue;
            float middle = RowRect(i).Y + rowHeight / 2f;
            if (mouseY > middle) target++;
        }
        return target;
    }

    private float DropLineY(int target)
    {
        List<int> remaining = new List<int>();
        for (int i = 0; i < items.Count; i++)
        {
            if (i != dragIndex) remaining.Add(i);
        }
        if (remaining.Count == 0) return Height / 2f;
        if (target <= 0)
        {
            return RowRect(remaining[0]).Y - rowGap / 2f;
        }
        if (target >= remaining.Count)
        {
            int last = remaining[remaining.Count - 1];
            return RowRect(last).Bottom + rowGap / 2f;
        }
        int before = remaining[target];
        return RowRect(before).Y - rowGap / 2f;
    }

    private void RaiseChanged()
    {
        if (Changed != null) Changed(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (editIndex >= 0) PositionEditor();
        using (SolidBrush bg = new SolidBrush(T.Bg))
        {
            g.FillRectangle(bg, ClientRectangle);
        }

        if (items.Count == 0)
        {
            DrawEmptyState(g);
        }
        else
        {
            for (int i = 0; i < items.Count; i++)
            {
                RectangleF row = RowRect(i);
                if (row.Bottom < -rowHeight || row.Y > Height + rowHeight) continue;
                if (dragging && i == dragIndex)
                {
                    RectangleF slot = new RectangleF(row.X + 1f, row.Y + 1f,
                        row.Width - 2f, row.Height - 2f);
                    using (Pen dashed = new Pen(Ui.Alpha(T.Border, 210), 1f))
                    {
                        dashed.DashStyle = DashStyle.Dash;
                        Ui.DrawRound(g, dashed, slot, Ui.Px(10));
                    }
                    continue;
                }
                DrawRow(g, i, row, false);
            }
        }

        if (dragging)
        {
            if (dropIndex >= 0)
            {
                float y = DropLineY(dropIndex);
                float x1 = Ui.Px(12);
                float x2 = Math.Max(x1 + Ui.Px(20), ContentWidth - Ui.Px(12));
                using (Pen line = new Pen(T.Accent, Math.Max(1.5f, 1.7f * Ui.Scale)))
                {
                    line.StartCap = LineCap.Round;
                    line.EndCap = LineCap.Round;
                    g.DrawLine(line, x1, y, x2, y);
                }
                using (SolidBrush dot = new SolidBrush(T.Accent))
                {
                    float d = Ui.Px(5);
                    g.FillEllipse(dot, x1 - d / 2f, y - d / 2f, d, d);
                    g.FillEllipse(dot, x2 - d / 2f, y - d / 2f, d, d);
                }
            }

            if (dragIndex >= 0 && dragIndex < items.Count)
            {
                RectangleF ghost = RowRect(dragIndex);
                ghost.Y = dragY;
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(75, 0, 0, 0)))
                {
                    RectangleF shadowRect = ghost;
                    shadowRect.Offset(Ui.Px(1), Ui.Px(4));
                    Ui.FillRound(g, shadow, shadowRect, Ui.Px(10));
                }
                DrawRow(g, dragIndex, ghost, true);
            }
        }

        DrawScrollbar(g);
        base.OnPaint(e);
    }

    private void DrawRow(Graphics g, int index, RectangleF row, bool ghost)
    {
        TodoItem item = items[index];
        bool isHot = !ghost && index == hotIndex;

        Color fill = isHot ? T.RowHover : T.Row;
        if (ghost) fill = T.AccentSoft;
        if (item.Done && !ghost) fill = isHot ? T.RowHover : Ui.Mix(T.Row, T.Bg, 0.16f);

        using (SolidBrush brush = new SolidBrush(fill))
        {
            Ui.FillRound(g, brush, row, Ui.Px(10));
        }
        if (ghost)
        {
            using (Pen border = new Pen(Ui.Mix(T.Accent, T.Bg, 0.18f), 1.2f))
            {
                Ui.DrawRound(g, border, row, Ui.Px(10));
            }
        }

        if (allowReorder)
        {
            Color gripColor = ghost ? T.Muted : Ui.Mix(T.Row, T.Muted, 0.42f);
            using (SolidBrush brush = new SolidBrush(gripColor))
            {
                float dot = Math.Max(1.5f, 1.7f * Ui.Scale);
                float gx = row.X + Ui.Px(14);
                float gy = row.Y + row.Height / 2f - Ui.Px(6);
                for (int c = 0; c < 2; c++)
                {
                    for (int rr = 0; rr < 3; rr++)
                    {
                        g.FillEllipse(brush,
                            gx + c * Ui.Px(4) - dot / 2f,
                            gy + rr * Ui.Px(6) - dot / 2f,
                            dot, dot);
                    }
                }
            }
        }

        RectangleF check = CheckRect(index);
        bool checkHot = isHot && hotPart == PartCheck && !ghost;
        if (item.Done)
        {
            using (SolidBrush fillBrush = new SolidBrush(ghost ? T.Accent : T.Accent))
            {
                Ui.FillRound(g, fillBrush, check, Ui.Px(5));
            }
            Color mark = Ui.Mix(T.Bg, Color.White, 0.88f);
            using (Pen pen = new Pen(mark, Math.Max(1.8f, 2.0f * Ui.Scale)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float x = check.X;
                float y = check.Y;
                g.DrawLine(pen, x + Ui.Px(4.2f), y + Ui.Px(9.2f),
                    x + Ui.Px(7.5f), y + Ui.Px(12.4f));
                g.DrawLine(pen, x + Ui.Px(7.5f), y + Ui.Px(12.4f),
                    x + Ui.Px(13.6f), y + Ui.Px(5.4f));
            }
        }
        else
        {
            Color borderColor = checkHot ? T.Accent : T.CheckBorder;
            using (Pen pen = new Pen(borderColor, Math.Max(1.2f, 1.3f * Ui.Scale)))
            {
                Ui.DrawRound(g, pen, check, Ui.Px(5));
            }
        }

        Font font = item.Done ? WidgetFonts.RowDone : WidgetFonts.Row;
        Color textColor = item.Done
            ? Ui.Mix(T.Row, T.Muted, 0.82f)
            : T.Text;
        if (ghost) textColor = T.Text;

        Rectangle textRect = TitleTextRect(index, row);
        int marqueeShift = (!ghost && index == marqueeIndex)
            ? (int)Math.Round(marqueeOffset)
            : 0;
        if (marqueeShift > 0)
        {
            using (Bitmap buffer = new Bitmap(textRect.Width, textRect.Height))
            using (Graphics bg = Graphics.FromImage(buffer))
            {
                bg.Clear(fill);
                TextRenderer.DrawText(bg, item.Text, font,
                    new Rectangle(-marqueeShift, 0,
                        marqueeTextWidth + Ui.Px(2), textRect.Height),
                    textColor,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                g.DrawImageUnscaled(buffer, textRect.X, textRect.Y);
            }
        }
        else
        {
            TextRenderer.DrawText(g, item.Text, font, textRect, textColor,
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix);
        }

        if (showDate)
        {
            string prefix = "——";
            string added = item.Added.ToString(
                "yyyy-MM-dd", CultureInfo.InvariantCulture);
            Rectangle dateRect = new Rectangle(textRect.X,
                (int)Math.Round(row.Y + Ui.Px(31)), textRect.Width, Ui.Px(17));
            Color dateColor = item.Done
                ? Ui.Mix(fill, T.Muted, 0.52f)
                : Ui.Mix(fill, T.Muted, 0.64f);
            TextFormatFlags dateFlags =
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPrefix;
            Size prefixSize = TextRenderer.MeasureText(g, prefix, WidgetFonts.Date,
                new Size(1000, 100),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(g, prefix, WidgetFonts.Date, dateRect, dateColor,
                dateFlags);
            Rectangle digitsRect = new Rectangle(dateRect.X + prefixSize.Width,
                dateRect.Y, Math.Max(0, dateRect.Width - prefixSize.Width),
                dateRect.Height);
            TextRenderer.DrawText(g, added, WidgetFonts.DateItalic, digitsRect,
                dateColor, dateFlags);
        }

        if (!ghost)
        {
            RectangleF del = DeleteRect(index);
            bool deleteHot = isHot && hotPart == PartDelete;
            Color delColor = deleteHot
                ? T.Danger
                : Ui.Mix(fill, T.Muted, 0.74f);
            float cx = del.X + del.Width / 2f;
            float cy = del.Y + del.Height / 2f;
            float arm = Ui.Px(3.8f);
            using (Pen pen = new Pen(delColor, Math.Max(1.3f, 1.4f * Ui.Scale)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, cx - arm, cy - arm, cx + arm, cy + arm);
                g.DrawLine(pen, cx + arm, cy - arm, cx - arm, cy + arm);
            }
        }
    }

    private void DrawEmptyState(Graphics g)
    {
        float iconSize = Ui.Px(42);
        float cx = ContentWidth / 2f;
        float centerY = Height / 2f - Ui.Px(12);
        RectangleF icon = new RectangleF(cx - iconSize / 2f,
            centerY - iconSize - Ui.Px(6), iconSize, iconSize);

        using (SolidBrush fill = new SolidBrush(T.Surface))
        {
            g.FillEllipse(fill, icon);
        }
        using (Pen border = new Pen(T.Border, 1f))
        {
            g.DrawEllipse(border, icon);
        }
        Color mark = Ui.Mix(T.Surface, T.Accent, 0.9f);
        using (Pen pen = new Pen(mark, Math.Max(1.8f, 2f * Ui.Scale)))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            float x = icon.X;
            float y = icon.Y;
            g.DrawLine(pen, x + icon.Width * 0.29f, y + icon.Height * 0.53f,
                x + icon.Width * 0.45f, y + icon.Height * 0.68f);
            g.DrawLine(pen, x + icon.Width * 0.45f, y + icon.Height * 0.68f,
                x + icon.Width * 0.72f, y + icon.Height * 0.34f);
        }

        if (emptyTitle.Length > 0)
        {
            int width = ContentWidth;
            TextRenderer.DrawText(g, emptyTitle, WidgetFonts.Empty,
                new Rectangle(0, (int)Math.Round(centerY + Ui.Px(2)), width, Ui.Px(22)),
                T.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
        if (emptyHint.Length > 0)
        {
            int width = ContentWidth;
            TextRenderer.DrawText(g, emptyHint, WidgetFonts.EmptyHint,
                new Rectangle(0, (int)Math.Round(centerY + Ui.Px(25)), width, Ui.Px(19)),
                T.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
    }

    private void DrawScrollbar(Graphics g)
    {
        if (!allowScroll || MaxScroll <= 0f) return;
        RectangleF track = new RectangleF(Width - Ui.Px(6), 0f,
            Ui.Px(3), Height);
        using (SolidBrush brush = new SolidBrush(Ui.Alpha(T.Muted, 28)))
        {
            Ui.FillRound(g, brush, track, track.Width / 2f);
        }
        RectangleF thumb = ScrollThumbRect();
        Color color = scrollHot || scrollDragging
            ? Ui.Mix(T.Muted, T.Accent, 0.42f)
            : Ui.Mix(T.Bg, T.Muted, 0.46f);
        using (SolidBrush brush = new SolidBrush(color))
        {
            Ui.FillRound(g, brush, thumb, thumb.Width / 2f);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && marqueeTimer != null)
        {
            marqueeTimer.Stop();
            marqueeTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
