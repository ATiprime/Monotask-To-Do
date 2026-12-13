using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

internal sealed class WeederForm : FloatingWidgetForm
{
    private const int QuickListMaxItems = 5;
    private const int QuickListTextLimit = 120;
    private const int DefaultClientHeight = 532;
    private const int MinClientHeight = 292;

    private readonly TodoListControl list;
    private readonly AddBar addBar;
    private readonly ActionButton action;
    private readonly WidgetNotice notice;

    private bool resizing;
    private bool resizeHot;
    private int resizeStartY;
    private int resizeStartHeight;

    public WeederForm()
        : base(WidgetThemes.Weeder, new WidgetStorage("weeder-list"),
            "除草器", "双击编辑 · 右键发送 · 拖底边调高度")
    {
        ClientSize = new Size(S(364), S(DefaultClientHeight));

        list = new TodoListControl(T, false, true, true);
        list.MaxTextLength = 240;
        list.HoverMarquee = true;
        list.EmptyTitle = "没有杂草";
        list.EmptyHint = "添加事项后，勾选并一键清除";
        list.Changed += delegate { OnItemsChanged(); };
        list.RowContextRequested += ShowItemMenu;
        Controls.Add(list);

        action = new ActionButton(T);
        action.Label = "暂无已勾选项";
        action.Enabled = false;
        action.Click += delegate { OnAction(); };
        Controls.Add(action);

        addBar = new AddBar(T, "添加事项，回车确认");
        addBar.AddRequested += delegate { AddItem(); };
        Controls.Add(addBar);

        notice = new WidgetNotice(T);
        notice.Dismissed += delegate { addBar.FocusInput(); };
        Controls.Add(notice);

        list.ValidateText = delegate(int index, string text)
        {
            if (HasDuplicate(text, index))
            {
                ShowDuplicateNotice();
                return false;
            }
            return true;
        };

        LayoutChildren();
    }

    protected override Point GetDefaultLocation()
    {
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        int x = area.Right - Width * 2 - S(36);
        if (x < area.Left + S(20)) x = area.Left + S(20);
        return new Point(x, area.Top + S(20));
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WidgetBridge.WmCopyData)
        {
            string text;
            bool done;
            DateTime added;
            if (WidgetBridge.TryReadItem(m, out text, out done, out added))
            {
                m.Result = (IntPtr)AcceptFromQuickList(text, done, added);
                return;
            }
            if (WidgetBridge.TryReadTodo(m, out text))
            {
                m.Result = (IntPtr)AcceptFromQuickList(text, false, DateTime.Today);
                return;
            }
            m.Result = (IntPtr)WidgetBridge.ResultError;
            return;
        }
        base.WndProc(ref m);
    }

    // 快捷清单跨天转入时通过 WM_COPYDATA 交到这里，由除草器自己写盘并刷新界面。
    private int AcceptFromQuickList(string raw, bool done, DateTime added)
    {
        string text = raw == null ? "" : raw.Trim();
        if (text.Length == 0) return WidgetBridge.ResultError;
        if (text.Length > 240) text = text.Substring(0, 240);

        Storage.Items.Add(new TodoItem(text, done, added));
        UpdateChrome();
        list.RefreshItems(false);
        list.ScrollToEnd();
        Storage.Save();
        return WidgetBridge.ResultOk;
    }

    protected override void OnStateReady()
    {
        if (Storage.WindowHeight > 0)
        {
            ApplyClientHeight(Storage.WindowHeight);
            ClampToWorkingArea();
        }
        list.Items = Storage.Items;
        if (Storage.ScrollOffset > 0) list.ScrollOffset = Storage.ScrollOffset;
        UpdateChrome();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        addBar.FocusInput();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutChildren();
    }

    private void LayoutChildren()
    {
        if (list == null || action == null || addBar == null) return;

        int height = ClientSize.Height;
        int listHeight = height - S(176);
        if (listHeight < S(116)) listHeight = S(116);

        list.SetBounds(S(12), S(64), S(340), listHeight);
        action.SetBounds(S(12), height - S(104), S(340), S(40));
        addBar.SetBounds(S(12), height - S(56), S(340), S(46));
    }

    private int MaxClientHeight
    {
        get
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            int max = area.Bottom - Top;
            if (max > area.Height) max = area.Height;
            int minimum = S(MinClientHeight);
            if (max < minimum) max = minimum;
            return max;
        }
    }

    private void ApplyClientHeight(int value)
    {
        int minimum = S(MinClientHeight);
        int maximum = MaxClientHeight;
        if (value < minimum) value = minimum;
        if (value > maximum) value = maximum;
        if (ClientSize.Height == value) return;
        ClientSize = new Size(ClientSize.Width, value);
    }

    private void ClampToWorkingArea()
    {
        Rectangle area = Screen.FromControl(this).WorkingArea;
        if (Bottom > area.Bottom) Top = area.Bottom - Height;
        if (Top < area.Top) Top = area.Top;
    }

    private bool IsResizeHit(Point point)
    {
        return point.Y >= ClientSize.Height - S(12);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (resizing)
        {
            int target = resizeStartHeight + (Cursor.Position.Y - resizeStartY);
            ApplyClientHeight(target);
            Invalidate();
            return;
        }

        bool hot = IsResizeHit(e.Location);
        if (hot != resizeHot)
        {
            resizeHot = hot;
            Cursor = hot ? Cursors.SizeNS : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (resizing) return;
        if (resizeHot)
        {
            resizeHot = false;
            Cursor = Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && IsResizeHit(e.Location))
        {
            list.CommitEdit();
            resizing = true;
            resizeHot = true;
            resizeStartY = Cursor.Position.Y;
            resizeStartHeight = ClientSize.Height;
            Capture = true;
            Cursor = Cursors.SizeNS;
            Invalidate();
            return;
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (resizing)
        {
            resizing = false;
            Capture = false;
            resizeHot = IsResizeHit(e.Location);
            Cursor = resizeHot ? Cursors.SizeNS : Cursors.Default;
            Storage.WindowHeight = ClientSize.Height;
            Persist();
            Invalidate();
            return;
        }
        base.OnMouseUp(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int cx = ClientSize.Width / 2;
        int y = ClientSize.Height - S(4);
        int half = S(10);
        Color color = (resizeHot || resizing)
            ? T.Accent
            : Ui.Alpha(T.Muted, 105);
        using (Pen pen = new Pen(color, Math.Max(1.1f, 1.3f * Ui.Scale)))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            g.DrawLine(pen, cx - half, y, cx + half, y);
            g.DrawLine(pen, cx - Ui.Px(5), y - Ui.Px(3),
                cx + Ui.Px(5), y - Ui.Px(3));
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        Storage.WindowHeight = ClientSize.Height;
        Storage.ScrollOffset = list.ScrollOffset;
        Storage.Save();
        base.OnFormClosing(e);
    }

    private void AddItem()
    {
        string raw = addBar.InputText;
        string text = raw == null ? "" : raw.Trim();
        if (text.Length == 0) return;
        if (text.Length > 240) text = text.Substring(0, 240);
        if (HasDuplicate(text, -1))
        {
            ShowDuplicateNotice();
            return;
        }

        Storage.Items.Add(new TodoItem(text, false));
        addBar.ClearInput();
        UpdateChrome();
        list.ScrollToEnd();
        Storage.Save();
        addBar.FocusInput();
    }

    private void ShowDuplicateNotice()
    {
        notice.ShowNotice("已有相同待办哦", this);
    }

    private bool HasDuplicate(string text, int exceptIndex)
    {
        for (int i = 0; i < Storage.Items.Count; i++)
        {
            if (i == exceptIndex) continue;
            string existing = Storage.Items[i].Text;
            if (existing != null &&
                string.Equals(existing.Trim(), text, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private void ShowItemMenu(int index, Point location)
    {
        if (index < 0 || index >= Storage.Items.Count) return;
        TodoItem item = Storage.Items[index];

        ContextMenuStrip menu = WidgetMenu.Create(T);
        ToolStripMenuItem send = WidgetMenu.CreateItem(T, "发送到快捷清单", false);
        send.Click += delegate { SendToQuickList(item); };
        menu.Items.Add(send);

        menu.Show(list, location);
    }

    private void SendToQuickList(TodoItem item)
    {
        if (item == null || Storage.Items.IndexOf(item) < 0) return;

        IntPtr target = WidgetBridge.FindWindowByTitle("快捷清单");
        if (target != IntPtr.Zero)
        {
            int result = WidgetBridge.SendTodo(target, item.Text);
            if (result == WidgetBridge.ResultFull)
            {
                ShowQuickListFull();
                return;
            }
            if (result != WidgetBridge.ResultOk)
            {
                MessageBox.Show("没能发送到快捷清单，请稍后重试。",
                    "发送失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
        }
        else
        {
            // 快捷清单没在运行时没有进程会回写这份数据，直接写入再启动它。
            WidgetStorage quick = new WidgetStorage("quick-list");
            quick.Load();
            if (quick.Items.Count >= QuickListMaxItems)
            {
                ShowQuickListFull();
                return;
            }
            string text = item.Text == null ? "" : item.Text.Trim();
            if (text.Length == 0) return;
            if (text.Length > QuickListTextLimit)
            {
                text = text.Substring(0, QuickListTextLimit);
            }
            quick.Items.Add(new TodoItem(text, false));
            quick.AddedTotal++;
            quick.Save();
            LaunchQuickList();
        }

        RemoveItem(item);
    }

    private void RemoveItem(TodoItem item)
    {
        int index = Storage.Items.IndexOf(item);
        if (index < 0) return;
        Storage.Items.RemoveAt(index);
        list.RefreshItems(false);
        UpdateChrome();
        Storage.Save();
        addBar.FocusInput();
    }

    private void ShowQuickListFull()
    {
        MessageBox.Show("快捷清单已经有 5 项了，先完成或删除一项再发送。",
            "快捷清单已满", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static void LaunchQuickList()
    {
        try
        {
            string dir = Path.GetDirectoryName(Application.ExecutablePath);
            if (string.IsNullOrEmpty(dir)) return;
            string exe = Path.Combine(dir, "QuickList.exe");
            if (File.Exists(exe)) Process.Start(exe);
        }
        catch
        {
        }
    }

    private void OnItemsChanged()
    {
        UpdateChrome();
        Storage.Save();
    }

    private void OnAction()
    {
        ClearChecked();
    }

    private void ClearChecked()
    {
        int checkedCount = CountChecked();
        if (checkedCount == 0) return;

        Storage.Items.RemoveAll(delegate(TodoItem item) { return item.Done; });

        list.RefreshItems(true);
        UpdateChrome();
        Storage.Save();
        addBar.FocusInput();
    }

    private int CountChecked()
    {
        int count = 0;
        for (int i = 0; i < Storage.Items.Count; i++)
        {
            if (Storage.Items[i].Done) count++;
        }
        return count;
    }

    private void UpdateChrome()
    {
        int total = Storage.Items.Count;
        int checkedCount = CountChecked();
        Header.CountText = total + " 项";

        if (checkedCount > 0)
        {
            action.Label = "一键清除已勾选 · " + checkedCount;
            action.Enabled = true;
        }
        else
        {
            action.Label = "暂无已勾选项";
            action.Enabled = false;
        }

        addBar.SetCue("添加事项，回车确认");
        addBar.CanAdd = true;
    }
}

internal static class WeederListProgram
{
    [STAThread]
    private static void Main()
    {
        try
        {
            NativeMethods.SetProcessDPIAware();
            if (!AppBootstrap.Claim("FloatingWeederListWidget_v1", "除草器")) return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Ui.Init();
            Application.Run(new WeederForm());
        }
        catch (Exception ex)
        {
            MessageBox.Show("除草器启动失败：\r\n" + ex.Message,
                "除草器", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
