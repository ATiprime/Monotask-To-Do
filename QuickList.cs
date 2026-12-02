using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;


internal sealed class QuickListForm : FloatingWidgetForm
{
	public QuickListForm()
		: base(WidgetThemes.Quick, new WidgetStorage("quick-list"), "快捷清单", "双击编辑 · 拖动排序 · 跨天转入除草器")
	{
		base.ClientSize = new Size(base.S(364f), base.S(420f));
		this.list = new TodoListControl(this.T, true, false, false);
		this.list.MaxTextLength = 120;
		this.list.EmptyTitle = "清单是空的";
		this.list.EmptyHint = "在下方添加待办，双击可编辑";
		this.list.SetBounds(base.S(12f), base.S(64f), base.S(340f), base.S(266f));
		this.list.Changed += delegate(object param0, EventArgs param1)
		{
			this.OnItemsChanged();
		};
		base.Controls.Add(this.list);
		this.addBar = new AddBar(this.T, "添加待办，回车确认");
		this.addBar.SetBounds(base.S(12f), base.S(338f), base.S(340f), base.S(46f));
		this.addBar.AddRequested += delegate(object param0, EventArgs param1)
		{
			this.AddItem();
		};
		base.Controls.Add(this.addBar);
		WidgetNote widgetNote = new WidgetNote(this.T, "任务分解到半个小时内完成");
		widgetNote.SetBounds(base.S(12f), base.S(390f), base.S(340f), base.S(20f));
		base.Controls.Add(widgetNote);
		this.dayTimer = new Timer();
		this.dayTimer.Interval = 10000;
		this.dayTimer.Tick += delegate(object param0, EventArgs param1)
		{
			this.CheckDayRollover();
		};
		this.dayTimer.Start();
	}

	protected override void OnStateReady()
	{
		this.list.Items = this.Storage.Items;
		this.UpdateChrome();
		this.CheckDayRollover();
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 74)
		{
			string text;
			if (!WidgetBridge.TryReadTodo(m, out text))
			{
				m.Result = (IntPtr)0;
			}
			else
			{
				m.Result = (IntPtr)this.AcceptFromWeeder(text);
			}
		}
		else
		{
			base.WndProc(ref m);
		}
	}

	private int AcceptFromWeeder(string raw)
	{
		int num;
		if (this.Storage.Items.Count >= 5)
		{
			num = 2;
		}
		else
		{
			string text = QuickListForm.Clean(this.Storage.Items, raw);
			if (text.Length == 0)
			{
				num = 0;
			}
			else
			{
				this.list.CommitEdit();
				this.Storage.Items.Add(new TodoItem(text, false));
				this.list.RefreshItems(false);
				this.UpdateChrome();
				this.Storage.Save();
				num = 1;
			}
		}
		return num;
	}

	protected override void OnShown(EventArgs e)
	{
		base.OnShown(e);
		this.addBar.FocusInput();
	}

	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		this.dayTimer.Stop();
		this.dayTimer.Dispose();
		if (this.Storage.LastRunDate == DateTime.MinValue || this.Storage.Items.Count == 0)
		{
			this.Storage.LastRunDate = DateTime.Today;
		}
		this.Storage.Save();
		base.OnFormClosing(e);
	}

	private void CheckDayRollover()
	{
		if (!this.transferring)
		{
			DateTime today = DateTime.Today;
			if (this.Storage.LastRunDate == DateTime.MinValue)
			{
				this.Storage.LastRunDate = today;
				this.Storage.Save();
			}
			else if (!(this.Storage.LastRunDate.Date >= today))
			{
				this.TransferAllToWeeder(today);
			}
		}
	}

	private void TransferAllToWeeder(DateTime today)
	{
		this.transferring = true;
		try
		{
			this.list.CommitEdit();
			bool flag = true;
			if (this.Storage.Items.Count > 0)
			{
				IntPtr intPtr = WidgetBridge.FindWindowByTitle("除草器");
				if (intPtr != IntPtr.Zero)
				{
					List<TodoItem> list = new List<TodoItem>();
					for (int i = 0; i < this.Storage.Items.Count; i++)
					{
						TodoItem todoItem = this.Storage.Items[i];
						if (WidgetBridge.SendItem(intPtr, todoItem.Text, todoItem.Done, todoItem.Added) == 1)
						{
							list.Add(todoItem);
						}
						else
						{
							flag = false;
						}
					}
					for (int i = 0; i < list.Count; i++)
					{
						this.Storage.Items.Remove(list[i]);
					}
				}
				else if (QuickListForm.WeederProcessRunning())
				{
					flag = false;
				}
				else
				{
					WidgetStorage widgetStorage = new WidgetStorage("weeder-list");
					widgetStorage.Load();
					for (int i = 0; i < this.Storage.Items.Count; i++)
					{
						TodoItem todoItem2 = this.Storage.Items[i];
						string text = QuickListForm.Clean(this.Storage.Items, todoItem2.Text);
						if (text.Length != 0)
						{
							widgetStorage.Items.Add(new TodoItem(text, todoItem2.Done, todoItem2.Added));
						}
					}
					if (widgetStorage.Save())
					{
						this.Storage.Items.Clear();
					}
					else
					{
						flag = false;
					}
				}
			}
			if (flag)
			{
				this.Storage.LastRunDate = today;
			}
			this.Storage.Save();
			this.list.RefreshItems(false);
			this.UpdateChrome();
		}
		finally
		{
			this.transferring = false;
		}
	}

	private static bool WeederProcessRunning()
	{
		bool flag;
		try
		{
			flag = Process.GetProcessesByName("WeederList").Length > 0;
		}
		catch
		{
			flag = false;
		}
		return flag;
	}

	private void AddItem()
	{
		if (this.Storage.Items.Count < 5)
		{
			string text = QuickListForm.Clean(this.Storage.Items, this.addBar.InputText);
			if (text.Length != 0)
			{
				this.Storage.Items.Add(new TodoItem(text, false));
				this.addBar.ClearInput();
				this.UpdateChrome();
				this.list.RefreshItems(false);
				this.Storage.Save();
				this.addBar.FocusInput();
			}
		}
	}

	private static string Clean(List<TodoItem> items, string raw)
	{
		string text;
		if (raw == null)
		{
			text = "";
		}
		else
		{
			string text2 = raw.Trim();
			if (text2.Length > 120)
			{
				text2 = text2.Substring(0, 120);
			}
			text = text2;
		}
		return text;
	}

	private void OnItemsChanged()
	{
		this.UpdateChrome();
		this.Storage.Save();
	}

	private void UpdateChrome()
	{
		int count = this.Storage.Items.Count;
		this.Header.CountText = count + " / " + 5;
		bool flag = count < 5;
		this.addBar.SetCue(flag ? "添加待办，回车确认" : "已达 5 项上限");
		this.addBar.CanAdd = flag;
	}

	private const int MaxItems = 5;

	private readonly TodoListControl list;

	private readonly AddBar addBar;

	private readonly Timer dayTimer;

	private bool transferring;
}


internal static class QuickListProgram
{
	[STAThread]
	private static void Main()
	{
		try
		{
			NativeMethods.SetProcessDPIAware();
			if (AppBootstrap.Claim("FloatingQuickListWidget_v1", "快捷清单"))
			{
				Application.EnableVisualStyles();
				Application.SetCompatibleTextRenderingDefault(false);
				Ui.Init();
				Application.Run(new QuickListForm());
			}
		}
		catch (Exception ex)
		{
			MessageBox.Show("快捷清单启动失败：\r\n" + ex.Message, "快捷清单", MessageBoxButtons.OK, MessageBoxIcon.Hand);
		}
	}
}
