using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

internal sealed class QuickListForm : FloatingWidgetForm
{
    private const int MaxItems = 5;
    private readonly TodoListControl list;
    private readonly AddBar addBar;
    private readonly WidgetNote note;
    private readonly Timer dayTimer;

    private bool transferring;

    public QuickListForm()
        : base(WidgetThemes.Quick, new WidgetStorage("quick-list"),
            "快捷清单", "双击编辑 · 拖动排序 · 跨天转入除草器")
    {
        ClientSize = new Size(S(364), S(420));

        list = new TodoListControl(T, true, false, false);
        list.MaxTextLength = 120;
        list.EmptyTitle = "清单是空的";
        list.EmptyHint = "在下方添加待办，双击可编辑";
        list.SetBounds(S(12), S(64), S(340), S(266));
        list.Changed += delegate { OnItemsChanged(); };
        Controls.Add(list);

        addBar = new AddBar(T, "添加待办，回车确认");
        addBar.SetBounds(S(12), S(338), S(340), S(46));
        addBar.AddRequested += delegate { AddItem(); };
        Controls.Add(addBar);

        note = new WidgetNote(T, "任务分解到半个小时内完成");
        note.SetBounds(S(12), S(390), S(340), S(20));
        Controls.Add(note);

        // 运行中每 10 秒检查一次日期，跨过 0 点就立刻把清单转入除草器。
        dayTimer = new Timer();
        dayTimer.Interval = 10000;
        dayTimer.Tick += delegate { CheckDayRollover(); };
        dayTimer.Start();
    }

    protected override void OnStateReady()
    {
        list.Items = Storage.Items;
        UpdateChrome();
        CheckDayRollover();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WidgetBridge.WmCopyData)
        {
            string text;
            if (!WidgetBridge.TryReadTodo(m, out text))
            {
                m.Result = (IntPtr)WidgetBridge.ResultError;
                return;
            }
            m.Result = (IntPtr)AcceptFromWeeder(text);
            return;
        }
        base.WndProc(ref m);
    }

    private int AcceptFromWeeder(string raw)
    {
        if (Storage.Items.Count >= MaxItems) return WidgetBridge.ResultFull;
        string text = Clean(Storage.Items, raw);
        if (text.Length == 0) return WidgetBridge.ResultError;

        list.CommitEdit();
        Storage.Items.Add(new TodoItem(text, false));
        Storage.AddedTotal++;
        list.RefreshItems(false);
        UpdateChrome();
        Storage.Save();
        return WidgetBridge.ResultOk;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        addBar.FocusInput();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        dayTimer.Stop();
        dayTimer.Dispose();
        // 还有待办没转成功时保留旧日期，下次打开会继续尝试；
        // 没有待办或已经检查过今天，则记录今天，避免同一天重复检查。
        if (Storage.LastRunDate == DateTime.MinValue || Storage.Items.Count == 0)
        {
            Storage.LastRunDate = DateTime.Today;
        }
        Storage.Save();
        base.OnFormClosing(e);
    }

    // 快捷清单打开时与运行中都会调用：
    // 1. 首次升级没有日期记录，只把今天记为基准，避免误搬已有待办；
    // 2. 上次运行不是今天（0 点时未运行），打开即把清单全部转入除草器；
    // 3. 运行中跨过 0 点，由定时器触发同样的转入。
    private void CheckDayRollover()
    {
        if (transferring) return;
        DateTime today = DateTime.Today;
        if (Storage.LastRunDate == DateTime.MinValue)
        {
            Storage.LastRunDate = today;
            Storage.Save();
            return;
        }
        if (Storage.LastRunDate.Date >= today) return;
        TransferAllToWeeder(today);
    }

    private void TransferAllToWeeder(DateTime today)
    {
        transferring = true;
        try
        {
            list.CommitEdit();
            bool allMoved = true;

            if (Storage.Items.Count > 0)
            {
                IntPtr weeder = WidgetBridge.FindWindowByTitle("除草器");
                if (weeder != IntPtr.Zero)
                {
                    // 除草器在运行：逐条交给它自己接收，避免两个进程同时写同一个文件。
                    List<TodoItem> moved = new List<TodoItem>();
                    for (int i = 0; i < Storage.Items.Count; i++)
                    {
                        TodoItem item = Storage.Items[i];
                        if (WidgetBridge.SendItem(weeder, item.Text,
                            item.Done, item.Added) == WidgetBridge.ResultOk)
                        {
                            moved.Add(item);
                        }
                        else
                        {
                            allMoved = false;
                        }
                    }
                    for (int i = 0; i < moved.Count; i++)
                    {
                        Storage.Items.Remove(moved[i]);
                    }
                }
                else
                {
                    // 除草器进程在启动中但窗口还没就绪时先不动，等定时器稍后重试，
                    // 避免它随后保存旧内存数据把刚追加的待办覆盖掉。
                    if (WeederProcessRunning())
                    {
                        allMoved = false;
                    }
                    else
                    {
                        // 除草器没在运行：直接追加到它的数据文件，下次打开就能看到。
                        WidgetStorage weederStorage = new WidgetStorage("weeder-list");
                        weederStorage.Load();
                        for (int i = 0; i < Storage.Items.Count; i++)
                        {
                            TodoItem source = Storage.Items[i];
                            string text = Clean(Storage.Items, source.Text);
                            if (text.Length == 0) continue;
                            weederStorage.Items.Add(
                                new TodoItem(text, source.Done, source.Added));
                        }
                        if (weederStorage.Save())
                        {
                            Storage.Items.Clear();
                        }
                        else
                        {
                            allMoved = false;
                        }
                    }
                }
            }

            if (allMoved) Storage.LastRunDate = today;
            Storage.Save();
            list.RefreshItems(false);
            UpdateChrome();
        }
        finally
        {
            transferring = false;
        }
    }

    private static bool WeederProcessRunning()
    {
        try
        {
            return Process.GetProcessesByName("WeederList").Length > 0;
        }
        catch
        {
            return false;
        }
    }

    private void AddItem()
    {
        if (Storage.Items.Count >= MaxItems) return;
        string text = Clean(Storage.Items, addBar.InputText);
        if (text.Length == 0) return;
        Storage.Items.Add(new TodoItem(text, false));
        Storage.AddedTotal++;
        addBar.ClearInput();
        UpdateChrome();
        list.RefreshItems(false);
        Storage.Save();
        addBar.FocusInput();
    }

    private static string Clean(System.Collections.Generic.List<TodoItem> items, string raw)
    {
        if (raw == null) return "";
        string text = raw.Trim();
        if (text.Length > 120) text = text.Substring(0, 120);
        return text;
    }

    private void OnItemsChanged()
    {
        UpdateChrome();
        Storage.Save();
    }

    private void UpdateChrome()
    {
        int count = Storage.Items.Count;
        Header.CountText = count + " / " + MaxItems;
        note.Leading = "累计添加 " + Storage.AddedTotal + " 项";
        bool canAdd = count < MaxItems;
        addBar.SetCue(canAdd ? "添加待办，回车确认" : "已达 5 项上限");
        addBar.CanAdd = canAdd;
    }
}

internal static class QuickListProgram
{
    [STAThread]
    private static void Main()
    {
        try
        {
            NativeMethods.SetProcessDPIAware();
            if (!AppBootstrap.Claim("FloatingQuickListWidget_v1", "快捷清单")) return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Ui.Init();
            Application.Run(new QuickListForm());
        }
        catch (Exception ex)
        {
            MessageBox.Show("快捷清单启动失败：\r\n" + ex.Message,
                "快捷清单", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
