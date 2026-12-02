using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;


internal sealed class WeederForm : FloatingWidgetForm
{
	public WeederForm()
		: base(WidgetThemes.Weeder, new WidgetStorage("weeder-list"), "除草器", "双击编辑 · 右键发送 · 拖底边调高度")
	{
		base.ClientSize = new Size(base.S(364f), base.S(532f));
		this.list = new TodoListControl(this.T, false, true, true);
		this.list.MaxTextLength = 240;
		this.list.EmptyTitle = "没有杂草";
		this.list.EmptyHint = "添加事项后，勾选并一键清除";
		this.list.Changed += delegate(object param0, EventArgs param1)
		{
			this.OnItemsChanged();
		};
		this.list.RowContextRequested += this.ShowItemMenu;
		base.Controls.Add(this.list);
		this.action = new ActionButton(this.T);
		this.action.Label = "暂无已勾选项";
		this.action.Enabled = false;
		this.action.Click += delegate(object param0, EventArgs param1)
		{
			this.OnAction();
		};
		base.Controls.Add(this.action);
		this.addBar = new AddBar(this.T, "添加事项，回车确认");
		this.addBar.AddRequested += delegate(object param0, EventArgs param1)
		{
			this.AddItem();
		};
		base.Controls.Add(this.addBar);
		this.LayoutChildren();
		this.undoTimer = new Timer();
		this.undoTimer.Interval = 5000;
		this.undoTimer.Tick += delegate(object param0, EventArgs param1)
		{
			this.undoTimer.Stop();
			this.undoItems = null;
			this.undoCount = 0;
			this.UpdateChrome();
		};
	}

	protected override Point GetDefaultLocation()
	{
		Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
		int num = workingArea.Right - base.Width * 2 - base.S(36f);
		if (num < workingArea.Left + base.S(20f))
		{
			num = workingArea.Left + base.S(20f);
		}
		return new Point(num, workingArea.Top + base.S(20f));
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 74)
		{
			string text;
			bool flag;
			DateTime dateTime;
			if (WidgetBridge.TryReadItem(m, out text, out flag, out dateTime))
			{
				m.Result = (IntPtr)this.AcceptFromQuickList(text, flag, dateTime);
			}
			else if (WidgetBridge.TryReadTodo(m, out text))
			{
				m.Result = (IntPtr)this.AcceptFromQuickList(text, false, DateTime.Today);
			}
			else
			{
				m.Result = (IntPtr)0;
			}
		}
		else
		{
			base.WndProc(ref m);
		}
	}

	private int AcceptFromQuickList(string raw, bool done, DateTime added)
	{
		string text = ((raw == null) ? "" : raw.Trim());
		int num;
		if (text.Length == 0)
		{
			num = 0;
		}
		else
		{
			if (text.Length > 240)
			{
				text = text.Substring(0, 240);
			}
			this.CancelUndo();
			this.Storage.Items.Add(new TodoItem(text, done, added));
			this.UpdateChrome();
			this.list.RefreshItems(false);
			this.list.ScrollToEnd();
			this.Storage.Save();
			num = 1;
		}
		return num;
	}

	protected override void OnStateReady()
	{
		if (this.Storage.WindowHeight > 0)
		{
			this.ApplyClientHeight(this.Storage.WindowHeight);
			this.ClampToWorkingArea();
		}
		this.list.Items = this.Storage.Items;
		this.UpdateChrome();
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		this.addBar.FocusInput();
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		this.LayoutChildren();
	}

	private void LayoutChildren()
	{
		if (this.list != null && this.action != null && this.addBar != null)
		{
			int height = base.ClientSize.Height;
			int num = height - base.S(176f);
			if (num < base.S(116f))
			{
				num = base.S(116f);
			}
			this.list.SetBounds(base.S(12f), base.S(64f), base.S(340f), num);
			this.action.SetBounds(base.S(12f), height - base.S(104f), base.S(340f), base.S(40f));
			this.addBar.SetBounds(base.S(12f), height - base.S(56f), base.S(340f), base.S(46f));
		}
	}

	private int MaxClientHeight
	{
		get
		{
			Rectangle workingArea = Screen.FromControl(this).WorkingArea;
			int num = workingArea.Bottom - base.Top;
			if (num > workingArea.Height)
			{
				num = workingArea.Height;
			}
			int num2 = base.S(292f);
			if (num < num2)
			{
				num = num2;
			}
			return num;
		}
	}

	private void ApplyClientHeight(int value)
	{
		int num = base.S(292f);
		int maxClientHeight = this.MaxClientHeight;
		if (value < num)
		{
			value = num;
		}
		if (value > maxClientHeight)
		{
			value = maxClientHeight;
		}
		if (base.ClientSize.Height != value)
		{
			base.ClientSize = new Size(base.ClientSize.Width, value);
		}
	}

	private void ClampToWorkingArea()
	{
		Rectangle workingArea = Screen.FromControl(this).WorkingArea;
		if (base.Bottom > workingArea.Bottom)
		{
			base.Top = workingArea.Bottom - base.Height;
		}
		if (base.Top < workingArea.Top)
		{
			base.Top = workingArea.Top;
		}
	}

	private bool IsResizeHit(Point point)
	{
		return point.Y >= base.ClientSize.Height - base.S(12f);
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (this.resizing)
		{
			int num = this.resizeStartHeight + (Cursor.Position.Y - this.resizeStartY);
			this.ApplyClientHeight(num);
			base.Invalidate();
		}
		else
		{
			bool flag = this.IsResizeHit(e.Location);
			if (flag != this.resizeHot)
			{
				this.resizeHot = flag;
				this.Cursor = (flag ? Cursors.SizeNS : Cursors.Default);
				base.Invalidate();
			}
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		if (!this.resizing)
		{
			if (this.resizeHot)
			{
				this.resizeHot = false;
				this.Cursor = Cursors.Default;
				base.Invalidate();
			}
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		if (e.Button == MouseButtons.Left && this.IsResizeHit(e.Location))
		{
			this.list.CommitEdit();
			this.resizing = true;
			this.resizeHot = true;
			this.resizeStartY = Cursor.Position.Y;
			this.resizeStartHeight = base.ClientSize.Height;
			base.Capture = true;
			this.Cursor = Cursors.SizeNS;
			base.Invalidate();
		}
		else
		{
			base.OnMouseDown(e);
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		if (this.resizing)
		{
			this.resizing = false;
			base.Capture = false;
			this.resizeHot = this.IsResizeHit(e.Location);
			this.Cursor = (this.resizeHot ? Cursors.SizeNS : Cursors.Default);
			this.Storage.WindowHeight = base.ClientSize.Height;
			base.Persist();
			base.Invalidate();
		}
		else
		{
			base.OnMouseUp(e);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		int num = base.ClientSize.Width / 2;
		int num2 = base.ClientSize.Height - base.S(4f);
		int num3 = base.S(10f);
		Color color = ((this.resizeHot || this.resizing) ? this.T.Accent : Ui.Alpha(this.T.Muted, 105));
		using (Pen pen = new Pen(color, Math.Max(1.1f, 1.3f * Ui.Scale)))
		{
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			graphics.DrawLine(pen, num - num3, num2, num + num3, num2);
			graphics.DrawLine(pen, num - Ui.Px(5f), num2 - Ui.Px(3f), num + Ui.Px(5f), num2 - Ui.Px(3f));
		}
	}

	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		this.undoTimer.Stop();
		this.undoTimer.Dispose();
		this.Storage.WindowHeight = base.ClientSize.Height;
		this.Storage.Save();
		base.OnFormClosing(e);
	}

	private void AddItem()
	{
		string inputText = this.addBar.InputText;
		string text = ((inputText == null) ? "" : inputText.Trim());
		if (text.Length != 0)
		{
			if (text.Length > 240)
			{
				text = text.Substring(0, 240);
			}
			this.CancelUndo();
			this.Storage.Items.Add(new TodoItem(text, false));
			this.addBar.ClearInput();
			this.UpdateChrome();
			this.list.ScrollToEnd();
			this.Storage.Save();
			this.addBar.FocusInput();
		}
	}

	private void ShowItemMenu(int index, Point location)
	{
		if (index >= 0 && index < this.Storage.Items.Count)
		{
			TodoItem item = this.Storage.Items[index];
			ContextMenuStrip contextMenuStrip = WidgetMenu.Create(this.T);
			ToolStripMenuItem toolStripMenuItem = WidgetMenu.CreateItem(this.T, "发送到快捷清单", false);
			toolStripMenuItem.Click += delegate(object param0, EventArgs param1)
			{
				this.SendToQuickList(item);
			};
			contextMenuStrip.Items.Add(toolStripMenuItem);
			contextMenuStrip.Show(this.list, location);
		}
	}

	private void SendToQuickList(TodoItem item)
	{
		if (item != null && this.Storage.Items.IndexOf(item) >= 0)
		{
			IntPtr intPtr = WidgetBridge.FindWindowByTitle("快捷清单");
			if (intPtr != IntPtr.Zero)
			{
				int num = WidgetBridge.SendTodo(intPtr, item.Text);
				if (num == 2)
				{
					this.ShowQuickListFull();
					return;
				}
				if (num != 1)
				{
					MessageBox.Show("没能发送到快捷清单，请稍后重试。", "发送失败", MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
					return;
				}
			}
			else
			{
				WidgetStorage widgetStorage = new WidgetStorage("quick-list");
				widgetStorage.Load();
				if (widgetStorage.Items.Count >= 5)
				{
					this.ShowQuickListFull();
					return;
				}
				string text = ((item.Text == null) ? "" : item.Text.Trim());
				if (text.Length == 0)
				{
					return;
				}
				if (text.Length > 120)
				{
					text = text.Substring(0, 120);
				}
				widgetStorage.Items.Add(new TodoItem(text, false));
				widgetStorage.Save();
				WeederForm.LaunchQuickList();
			}
			this.RemoveItem(item);
		}
	}

	private void RemoveItem(TodoItem item)
	{
		int num = this.Storage.Items.IndexOf(item);
		if (num >= 0)
		{
			this.CancelUndo();
			this.Storage.Items.RemoveAt(num);
			this.list.RefreshItems(false);
			this.UpdateChrome();
			this.Storage.Save();
			this.addBar.FocusInput();
		}
	}

	private void ShowQuickListFull()
	{
		MessageBox.Show("快捷清单已经有 5 项了，先完成或删除一项再发送。", "快捷清单已满", MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
	}

	private static void LaunchQuickList()
	{
		try
		{
			string directoryName = Path.GetDirectoryName(Application.ExecutablePath);
			if (!string.IsNullOrEmpty(directoryName))
			{
				string text = Path.Combine(directoryName, "QuickList.exe");
				if (File.Exists(text))
				{
					Process.Start(text);
				}
			}
		}
		catch
		{
		}
	}

	private void OnItemsChanged()
	{
		this.CancelUndo();
		this.UpdateChrome();
		this.Storage.Save();
	}

	private void OnAction()
	{
		if (this.undoItems != null)
		{
			this.UndoClear();
		}
		else
		{
			this.ClearChecked();
		}
	}

	private void ClearChecked()
	{
		int num = this.CountChecked();
		if (num != 0)
		{
			this.undoItems = new List<TodoItem>();
			for (int i = 0; i < this.Storage.Items.Count; i++)
			{
				this.undoItems.Add(this.Storage.Items[i].Clone());
			}
			this.undoCount = num;
			this.Storage.Items.RemoveAll((TodoItem item) => item.Done);
			this.undoTimer.Stop();
			this.undoTimer.Start();
			this.list.RefreshItems(true);
			this.UpdateChrome();
			this.Storage.Save();
			this.addBar.FocusInput();
		}
	}

	private void UndoClear()
	{
		if (this.undoItems != null)
		{
			this.Storage.Items.Clear();
			for (int i = 0; i < this.undoItems.Count; i++)
			{
				this.Storage.Items.Add(this.undoItems[i].Clone());
			}
			this.undoItems = null;
			this.undoCount = 0;
			this.undoTimer.Stop();
			this.list.RefreshItems(true);
			this.UpdateChrome();
			this.Storage.Save();
			this.addBar.FocusInput();
		}
	}

	private void CancelUndo()
	{
		if (this.undoItems != null)
		{
			this.undoItems = null;
			this.undoCount = 0;
			this.undoTimer.Stop();
		}
	}

	private int CountChecked()
	{
		int num = 0;
		for (int i = 0; i < this.Storage.Items.Count; i++)
		{
			if (this.Storage.Items[i].Done)
			{
				num++;
			}
		}
		return num;
	}

	private void UpdateChrome()
	{
		int count = this.Storage.Items.Count;
		int num = this.CountChecked();
		this.Header.CountText = count + " 项";
		if (this.undoItems != null)
		{
			this.action.Label = "已清除 " + this.undoCount + " 项 · 点此撤回";
			this.action.Enabled = true;
		}
		else if (num > 0)
		{
			this.action.Label = "一键清除已勾选 · " + num;
			this.action.Enabled = true;
		}
		else
		{
			this.action.Label = "暂无已勾选项";
			this.action.Enabled = false;
		}
		this.addBar.SetCue("添加事项，回车确认");
		this.addBar.CanAdd = true;
	}

	private const int QuickListMaxItems = 5;

	private const int QuickListTextLimit = 120;

	private const int DefaultClientHeight = 532;

	private const int MinClientHeight = 292;

	private readonly TodoListControl list;

	private readonly AddBar addBar;

	private readonly ActionButton action;

	private readonly Timer undoTimer;

	private List<TodoItem> undoItems;

	private int undoCount;

	private bool resizing;

	private bool resizeHot;

	private int resizeStartY;

	private int resizeStartHeight;
}


internal static class WeederListProgram
{
	[STAThread]
	private static void Main()
	{
		try
		{
			NativeMethods.SetProcessDPIAware();
			if (AppBootstrap.Claim("FloatingWeederListWidget_v1", "除草器"))
			{
				Application.EnableVisualStyles();
				Application.SetCompatibleTextRenderingDefault(false);
				Ui.Init();
				Application.Run(new WeederForm());
			}
		}
		catch (Exception ex)
		{
			MessageBox.Show("除草器启动失败：\r\n" + ex.Message, "除草器", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
	}
}
