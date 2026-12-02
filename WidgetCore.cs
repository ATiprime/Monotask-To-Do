using System;
using System.Collections.Generic;
using System.Diagnostics;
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

	[DllImport("user32.dll")]
	public static extern bool EnumWindows(NativeMethods.EnumWindowsProc callback, IntPtr lParam);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetWindowTextLength(IntPtr hWnd);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

	public const int WM_NCLBUTTONDOWN = 161;

	public const int HTCAPTION = 2;

	public const int SW_RESTORE = 9;

	public const int GCL_STYLE = -26;

	public const int CS_DROPSHADOW = 131072;

	public const int EM_SETCUEBANNER = 5377;

	public const int WM_SETICON = 128;

	public const int ICON_SMALL = 0;

	public const int ICON_BIG = 1;

	public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
}


internal static class Ui
{
	public static void Init()
	{
		try
		{
			using (Graphics graphics = Graphics.FromHwnd(IntPtr.Zero))
			{
				Ui.Scale = graphics.DpiX / 96f;
			}
		}
		catch
		{
			Ui.Scale = 1f;
		}
		if (Ui.Scale < 1f)
		{
			Ui.Scale = 1f;
		}
	}

	public static int Px(float value)
	{
		return (int)Math.Round((double)(value * Ui.Scale));
	}

	public static Color Mix(Color a, Color b, float amount)
	{
		if (amount < 0f)
		{
			amount = 0f;
		}
		if (amount > 1f)
		{
			amount = 1f;
		}
		return Color.FromArgb((int)Math.Round((double)((float)a.R + (float)(b.R - a.R) * amount)), (int)Math.Round((double)((float)a.G + (float)(b.G - a.G) * amount)), (int)Math.Round((double)((float)a.B + (float)(b.B - a.B) * amount)));
	}

	public static Color Alpha(Color color, int alpha)
	{
		return Color.FromArgb(alpha, (int)color.R, (int)color.G, (int)color.B);
	}

	public static GraphicsPath RoundRect(RectangleF rect, float radius)
	{
		GraphicsPath graphicsPath = new GraphicsPath();
		float num = radius * 2f;
		if (num > rect.Width)
		{
			num = rect.Width;
		}
		if (num > rect.Height)
		{
			num = rect.Height;
		}
		GraphicsPath graphicsPath2;
		if (num <= 0.1f)
		{
			graphicsPath.AddRectangle(rect);
			graphicsPath.CloseFigure();
			graphicsPath2 = graphicsPath;
		}
		else
		{
			float x = rect.X;
			float y = rect.Y;
			float width = rect.Width;
			float height = rect.Height;
			graphicsPath.AddArc(x, y, num, num, 180f, 90f);
			graphicsPath.AddArc(x + width - num, y, num, num, 270f, 90f);
			graphicsPath.AddArc(x + width - num, y + height - num, num, num, 0f, 90f);
			graphicsPath.AddArc(x, y + height - num, num, num, 90f, 90f);
			graphicsPath.CloseFigure();
			graphicsPath2 = graphicsPath;
		}
		return graphicsPath2;
	}

	public static void FillRound(Graphics g, Brush brush, RectangleF rect, float radius)
	{
		using (GraphicsPath graphicsPath = Ui.RoundRect(rect, radius))
		{
			g.FillPath(brush, graphicsPath);
		}
	}

	public static void DrawRound(Graphics g, Pen pen, RectangleF rect, float radius)
	{
		using (GraphicsPath graphicsPath = Ui.RoundRect(rect, radius))
		{
			g.DrawPath(pen, graphicsPath);
		}
	}

	public static float Scale = 1f;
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
}


internal static class WidgetFonts
{
	private static string PickFamily()
	{
		try
		{
			using (InstalledFontCollection installedFontCollection = new InstalledFontCollection())
			{
				bool flag = false;
				bool flag2 = false;
				foreach (FontFamily fontFamily in installedFontCollection.Families)
				{
					if (string.Equals(fontFamily.Name, "Microsoft YaHei UI", StringComparison.OrdinalIgnoreCase))
					{
						flag = true;
						break;
					}
					if (string.Equals(fontFamily.Name, "Microsoft YaHei", StringComparison.OrdinalIgnoreCase))
					{
						flag2 = true;
					}
				}
				if (flag)
				{
					return "Microsoft YaHei UI";
				}
				if (flag2)
				{
					return "Microsoft YaHei";
				}
			}
		}
		catch
		{
		}
		return "Segoe UI";
	}

	private static readonly string FamilyName = WidgetFonts.PickFamily();

	public static readonly Font Title = new Font(WidgetFonts.FamilyName, 11.2f, FontStyle.Bold, GraphicsUnit.Point);

	public static readonly Font Subtitle = new Font(WidgetFonts.FamilyName, 8.1f, FontStyle.Regular, GraphicsUnit.Point);

	public static readonly Font Count = new Font(WidgetFonts.FamilyName, 8.2f, FontStyle.Bold, GraphicsUnit.Point);

	public static readonly Font Row = new Font(WidgetFonts.FamilyName, 10.1f, FontStyle.Regular, GraphicsUnit.Point);

	public static readonly Font RowDone = new Font(WidgetFonts.FamilyName, 10.1f, FontStyle.Strikeout, GraphicsUnit.Point);

	public static readonly Font Input = new Font(WidgetFonts.FamilyName, 9.7f, FontStyle.Regular, GraphicsUnit.Point);

	public static readonly Font Action = new Font(WidgetFonts.FamilyName, 9.3f, FontStyle.Bold, GraphicsUnit.Point);

	public static readonly Font Empty = new Font(WidgetFonts.FamilyName, 9.8f, FontStyle.Bold, GraphicsUnit.Point);

	public static readonly Font EmptyHint = new Font(WidgetFonts.FamilyName, 8.4f, FontStyle.Regular, GraphicsUnit.Point);

	public static readonly Font Note = new Font(WidgetFonts.FamilyName, 8.5f, FontStyle.Regular, GraphicsUnit.Point);

	public static readonly Font Date = new Font(WidgetFonts.FamilyName, 7f, FontStyle.Regular, GraphicsUnit.Point);

	public static readonly Font DateItalic = new Font(WidgetFonts.FamilyName, 7f, FontStyle.Italic, GraphicsUnit.Point);
}


internal sealed class TodoItem
{
	public TodoItem(string text, bool done)
		: this(text, done, DateTime.Today)
	{
	}

	public TodoItem(string text, bool done, DateTime added)
	{
		this.Text = text;
		this.Done = done;
		this.Added = ((added == DateTime.MinValue) ? DateTime.Today : added);
	}

	public TodoItem Clone()
	{
		return new TodoItem(this.Text, this.Done, this.Added);
	}

	public string Text;

	public bool Done;

	public DateTime Added;
}


internal sealed class WidgetStorage
{
	public WidgetStorage(string key)
	{
		string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FloatingTodoWidgets");
		Directory.CreateDirectory(text);
		this.filePath = Path.Combine(text, key + ".dat");
	}

	public void Load()
	{
		this.Items.Clear();
		this.X = int.MinValue;
		this.Y = int.MinValue;
		this.WindowHeight = int.MinValue;
		this.LastRunDate = DateTime.MinValue;
		this.Pinned = true;
		try
		{
			if (File.Exists(this.filePath))
			{
				string[] array = File.ReadAllLines(this.filePath, Encoding.UTF8);
				if (array.Length != 0 && !(array[0] != "floating-todo-widget-v1"))
				{
					int i = 1;
					while (i < array.Length)
					{
						string text = array[i];
						if (text.StartsWith("x=", StringComparison.Ordinal))
						{
							int num;
							if (int.TryParse(text.Substring(2), out num))
							{
								this.X = num;
							}
						}
						else if (text.StartsWith("y=", StringComparison.Ordinal))
						{
							int num;
							if (int.TryParse(text.Substring(2), out num))
							{
								this.Y = num;
							}
						}
						else if (text.StartsWith("pinned=", StringComparison.Ordinal))
						{
							this.Pinned = text.Substring(7) != "0";
						}
						else if (text.StartsWith("h=", StringComparison.Ordinal))
						{
							int num;
							if (int.TryParse(text.Substring(2), out num))
							{
								this.WindowHeight = num;
							}
						}
						else if (text.StartsWith("d=", StringComparison.Ordinal))
						{
							DateTime dateTime;
							if (DateTime.TryParseExact(text.Substring(2), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dateTime))
							{
								this.LastRunDate = dateTime;
							}
						}
						else if (text.StartsWith("i=", StringComparison.Ordinal))
						{
							string text2 = text.Substring(2);
							int num2 = text2.IndexOf('|');
							if (num2 == 1)
							{
								try
								{
									bool flag = text2[0] == '1';
									string text3 = text2.Substring(2);
									string text4 = text3;
									DateTime dateTime2 = DateTime.MinValue;
									int num3 = text3.IndexOf('|');
									if (num3 >= 0)
									{
										text4 = text3.Substring(0, num3);
										string text5 = text3.Substring(num3 + 1);
										DateTime dateTime;
										if (DateTime.TryParseExact(text5, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dateTime))
										{
											dateTime2 = dateTime;
										}
									}
									string @string = Encoding.UTF8.GetString(Convert.FromBase64String(text4));
									if (@string.Trim().Length > 0)
									{
										this.Items.Add(new TodoItem(@string, flag, (dateTime2 == DateTime.MinValue) ? DateTime.Today : dateTime2));
									}
								}
								catch
								{
								}
							}
						}
					}
				}
			}
		}
		catch
		{
		}
	}

	public bool Save()
	{
		bool flag;
		try
		{
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine("floating-todo-widget-v1");
			stringBuilder.AppendLine("x=" + this.X.ToString());
			stringBuilder.AppendLine("y=" + this.Y.ToString());
			stringBuilder.AppendLine("pinned=" + (this.Pinned ? "1" : "0"));
			if (this.WindowHeight > 0)
			{
				stringBuilder.AppendLine("h=" + this.WindowHeight.ToString());
			}
			if (this.LastRunDate != DateTime.MinValue)
			{
				stringBuilder.AppendLine("d=" + this.LastRunDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
			}
			for (int i = 0; i < this.Items.Count; i++)
			{
				TodoItem todoItem = this.Items[i];
				string text = Convert.ToBase64String(Encoding.UTF8.GetBytes(todoItem.Text));
				stringBuilder.Append("i=");
				stringBuilder.Append(todoItem.Done ? "1" : "0");
				stringBuilder.Append("|");
				stringBuilder.Append(text);
				stringBuilder.Append("|");
				stringBuilder.AppendLine(todoItem.Added.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
			}
			File.WriteAllText(this.filePath, stringBuilder.ToString(), new UTF8Encoding(false));
			flag = true;
		}
		catch
		{
			flag = false;
		}
		return flag;
	}

	private const string Header = "floating-todo-widget-v1";

	private readonly string filePath;

	public readonly List<TodoItem> Items = new List<TodoItem>();

	public int X = int.MinValue;

	public int Y = int.MinValue;

	public int WindowHeight = int.MinValue;

	public DateTime LastRunDate = DateTime.MinValue;

	public bool Pinned = true;
}


internal static class AppBootstrap
{
	public static bool Claim(string mutexName, string windowTitle)
	{
		bool flag;
		AppBootstrap.heldMutex = new Mutex(true, mutexName, out flag);
		bool flag2;
		if (!flag)
		{
			AppBootstrap.heldMutex.Dispose();
			AppBootstrap.heldMutex = null;
			IntPtr intPtr = NativeMethods.FindWindow(null, windowTitle);
			if (intPtr != IntPtr.Zero)
			{
				NativeMethods.ShowWindow(intPtr, 9);
				NativeMethods.SetForegroundWindow(intPtr);
			}
			flag2 = false;
		}
		else
		{
			flag2 = true;
		}
		return flag2;
	}

	private static Mutex heldMutex;
}


internal struct CopyDataStruct
{
	public IntPtr dwData;

	public int cbData;

	public IntPtr lpData;
}


internal static class WidgetBridge
{
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessageTimeout(IntPtr hWnd, int msg, IntPtr wParam, ref CopyDataStruct lParam, int flags, int timeout, out IntPtr result);

	public static IntPtr FindWindowByTitle(string title)
	{
		IntPtr found = IntPtr.Zero;
		NativeMethods.EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
		{
			int windowTextLength = NativeMethods.GetWindowTextLength(hWnd);
			bool flag;
			if (windowTextLength <= 0)
			{
				flag = true;
			}
			else
			{
				StringBuilder stringBuilder = new StringBuilder(windowTextLength + 1);
				NativeMethods.GetWindowText(hWnd, stringBuilder, stringBuilder.Capacity);
				if (string.Equals(stringBuilder.ToString(), title, StringComparison.Ordinal))
				{
					found = hWnd;
					flag = false;
				}
				else
				{
					flag = true;
				}
			}
			return flag;
		}, IntPtr.Zero);
		return found;
	}

	public static int SendTodo(IntPtr target, string text)
	{
		return WidgetBridge.SendPayload(target, WidgetBridge.Magic, (text == null) ? "" : text);
	}

	public static int SendItem(IntPtr target, string text, bool done, DateTime added)
	{
		string text2 = Convert.ToBase64String(Encoding.UTF8.GetBytes((text == null) ? "" : text));
		string text3 = string.Concat(new string[]
		{
			done ? "1" : "0",
			"|",
			added.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
			"|",
			text2
		});
		return WidgetBridge.SendPayload(target, WidgetBridge.MagicItem, text3);
	}

	private static int SendPayload(IntPtr target, IntPtr magic, string payload)
	{
		int num;
		if (target == IntPtr.Zero)
		{
			num = 0;
		}
		else
		{
			byte[] bytes = Encoding.UTF8.GetBytes(payload);
			if (bytes.Length == 0 || bytes.Length > 4096)
			{
				num = 0;
			}
			else
			{
				IntPtr intPtr = Marshal.AllocHGlobal(bytes.Length);
				try
				{
					Marshal.Copy(bytes, 0, intPtr, bytes.Length);
					CopyDataStruct copyDataStruct = default(CopyDataStruct);
					copyDataStruct.dwData = magic;
					copyDataStruct.cbData = bytes.Length;
					copyDataStruct.lpData = intPtr;
					IntPtr intPtr3;
					IntPtr intPtr2 = WidgetBridge.SendMessageTimeout(target, 74, IntPtr.Zero, ref copyDataStruct, 2, 2000, out intPtr3);
					if (intPtr2 == IntPtr.Zero)
					{
						num = 0;
					}
					else
					{
						num = intPtr3.ToInt32();
					}
				}
				finally
				{
					Marshal.FreeHGlobal(intPtr);
				}
			}
		}
		return num;
	}

	public static bool TryReadTodo(Message message, out string text)
	{
		return WidgetBridge.TryReadPayload(message, WidgetBridge.Magic, out text);
	}

	public static bool TryReadItem(Message message, out string text, out bool done, out DateTime added)
	{
		text = "";
		done = false;
		added = DateTime.Today;
		string text2;
		bool flag;
		if (!WidgetBridge.TryReadPayload(message, WidgetBridge.MagicItem, out text2))
		{
			flag = false;
		}
		else
		{
			string[] array = text2.Split(new char[] { '|' }, 3);
			if (array.Length != 3)
			{
				flag = false;
			}
			else
			{
				done = array[0] == "1";
				DateTime dateTime;
				if (DateTime.TryParseExact(array[1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dateTime))
				{
					added = dateTime;
				}
				try
				{
					text = Encoding.UTF8.GetString(Convert.FromBase64String(array[2]));
				}
				catch
				{
					return false;
				}
				flag = text.Length > 0;
			}
		}
		return flag;
	}

	private static bool TryReadPayload(Message message, IntPtr magic, out string payload)
	{
		payload = "";
		bool flag;
		if (message.LParam == IntPtr.Zero)
		{
			flag = false;
		}
		else
		{
			CopyDataStruct copyDataStruct = (CopyDataStruct)Marshal.PtrToStructure(message.LParam, typeof(CopyDataStruct));
			if (copyDataStruct.dwData != magic)
			{
				flag = false;
			}
			else if (copyDataStruct.cbData <= 0 || copyDataStruct.cbData > 16384 || copyDataStruct.lpData == IntPtr.Zero)
			{
				flag = false;
			}
			else
			{
				byte[] array = new byte[copyDataStruct.cbData];
				Marshal.Copy(copyDataStruct.lpData, array, 0, array.Length);
				int num = 0;
				while (num < array.Length && array[num] != 0)
				{
					num++;
				}
				payload = Encoding.UTF8.GetString(array, 0, num);
				flag = true;
			}
		}
		return flag;
	}

	public const int WmCopyData = 74;

	public const int ResultError = 0;

	public const int ResultOk = 1;

	public const int ResultFull = 2;

	private const int SmtoAbortIfHung = 2;

	private const int SendTimeoutMilliseconds = 2000;

	private static readonly IntPtr Magic = (IntPtr)1297371441;

	private static readonly IntPtr MagicItem = (IntPtr)1297371442;
}


internal abstract class FloatingWidgetForm : Form
{
	protected FloatingWidgetForm(WidgetTheme theme, WidgetStorage storage, string title, string subtitle)
	{
		this.T = theme;
		this.Storage = storage;
		this.Text = title;
		base.Icon = FloatingWidgetForm.LoadAppIcon();
		base.FormBorderStyle = FormBorderStyle.None;
		base.StartPosition = FormStartPosition.Manual;
		base.ShowInTaskbar = true;
		base.MaximizeBox = false;
		base.MinimizeBox = false;
		base.AutoScaleMode = AutoScaleMode.None;
		this.BackColor = this.T.Bg;
		this.DoubleBuffered = true;
		base.SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		this.Header = new WidgetHeader(this.T, title, subtitle);
		this.Header.PinClicked += delegate(object param0, EventArgs param1)
		{
			this.SetPinned(!this.pinned, true);
		};
		this.Header.CloseClicked += delegate(object param0, EventArgs param1)
		{
			base.Close();
		};
		base.Controls.Add(this.Header);
	}

	protected int S(float value)
	{
		return Ui.Px(value);
	}

	public bool IsPinned
	{
		get
		{
			return this.pinned;
		}
	}

	protected void SetPinned(bool value, bool save)
	{
		this.pinned = value;
		base.TopMost = value;
		this.Header.Pinned = value;
		if (save)
		{
			this.Storage.Pinned = value;
			this.Storage.Save();
		}
	}

	protected virtual Point GetDefaultLocation()
	{
		Rectangle workingArea = Screen.PrimaryScreen.WorkingArea;
		return new Point(workingArea.Right - base.Width - this.S(20f), workingArea.Top + this.S(20f));
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		try
		{
			int classLong = NativeMethods.GetClassLong(base.Handle, -26);
			NativeMethods.SetClassLong(base.Handle, -26, classLong | 131072);
		}
		catch
		{
		}
		this.ApplyTaskbarIcon();
	}

	private static Icon LoadIconFrame(int size)
	{
		try
		{
			Stream manifestResourceStream = typeof(FloatingWidgetForm).Assembly.GetManifestResourceStream("app.ico");
			if (manifestResourceStream != null)
			{
				using (manifestResourceStream)
				{
					return new Icon(manifestResourceStream, size, size);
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
		Icon icon = FloatingWidgetForm.LoadIconFrame(32);
		Icon icon2;
		if (icon != null)
		{
			icon2 = icon;
		}
		else
		{
			try
			{
				icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
				if (icon != null)
				{
					return icon;
				}
			}
			catch
			{
			}
			icon2 = SystemIcons.Application;
		}
		return icon2;
	}

	private void ApplyTaskbarIcon()
	{
		try
		{
			if (this.smallIcon == null)
			{
				this.smallIcon = FloatingWidgetForm.LoadIconFrame(16);
			}
			if (this.smallIcon != null)
			{
				NativeMethods.SendMessage(base.Handle, 128, (IntPtr)0, this.smallIcon.Handle);
			}
		}
		catch
		{
		}
	}

	protected override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);
		this.Storage.Load();
		this.SetPinned(this.Storage.Pinned, false);
		base.Location = this.ResolveLocation();
		this.OnStateReady();
	}

	private Point ResolveLocation()
	{
		Point point;
		if (this.Storage.X == -2147483648 || this.Storage.Y == -2147483648)
		{
			point = this.GetDefaultLocation();
		}
		else
		{
			point = new Point(this.Storage.X, this.Storage.Y);
			Rectangle rectangle = new Rectangle(point, base.Size);
			bool flag = false;
			foreach (Screen screen in Screen.AllScreens)
			{
				Rectangle rectangle2 = Rectangle.Intersect(rectangle, screen.WorkingArea);
				if (rectangle2.Width >= this.S(60f) && rectangle2.Height >= this.S(28f))
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				point = this.GetDefaultLocation();
			}
			else
			{
				Rectangle workingArea = Screen.FromRectangle(rectangle).WorkingArea;
				if (point.X + base.Width > workingArea.Right)
				{
					point.X = workingArea.Right - base.Width;
				}
				if (point.X < workingArea.Left)
				{
					point.X = workingArea.Left;
				}
				if (point.Y + base.Height > workingArea.Bottom)
				{
					point.Y = workingArea.Bottom - base.Height;
				}
				if (point.Y < workingArea.Top)
				{
					point.Y = workingArea.Top;
				}
			}
		}
		return point;
	}

	protected virtual void OnStateReady()
	{
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		this.Header.Bounds = new Rectangle(1, 1, Math.Max(1, base.ClientSize.Width - 2), this.S(56f));
		if (base.Width > 0 && base.Height > 0)
		{
			using (GraphicsPath graphicsPath = Ui.RoundRect(new RectangleF(0f, 0f, (float)base.Width, (float)base.Height), (float)this.S(16f)))
			{
				base.Region = new Region(graphicsPath);
			}
		}
		base.Invalidate();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		using (SolidBrush solidBrush = new SolidBrush(this.T.Bg))
		{
			e.Graphics.FillRectangle(solidBrush, base.ClientRectangle);
		}
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		RectangleF rectangleF = new RectangleF(0.5f, 0.5f, (float)base.Width - 1f, (float)base.Height - 1f);
		using (Pen pen = new Pen(Ui.Mix(this.T.Border, this.T.Accent, 0.12f), 1f))
		{
			Ui.DrawRound(e.Graphics, pen, rectangleF, (float)this.S(16f));
		}
		base.OnPaint(e);
	}

	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		this.Storage.X = base.Left;
		this.Storage.Y = base.Top;
		this.Storage.Pinned = this.pinned;
		this.Storage.Save();
		base.OnFormClosing(e);
	}

	protected void Persist()
	{
		this.Storage.X = base.Left;
		this.Storage.Y = base.Top;
		this.Storage.Pinned = this.pinned;
		this.Storage.Save();
	}

	protected readonly WidgetTheme T;

	protected readonly WidgetStorage Storage;

	protected readonly WidgetHeader Header;

	private bool pinned = true;

	private Icon smallIcon;
}


internal sealed class WidgetHeader : Control
{
	public event EventHandler PinClicked;

	public event EventHandler CloseClicked;

	public WidgetHeader(WidgetTheme theme, string title, string subtitle)
	{
		this.T = theme;
		this.title = title;
		this.subtitle = subtitle;
		base.SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		this.BackColor = this.T.Bg;
		base.TabStop = false;
		this.Cursor = Cursors.Default;
	}

	public string TitleText
	{
		get
		{
			return this.title;
		}
	}

	public string CountText
	{
		get
		{
			return this.countText;
		}
		set
		{
			if (!(this.countText == value))
			{
				this.countText = ((value == null) ? "" : value);
				base.Invalidate();
			}
		}
	}

	public bool Pinned
	{
		get
		{
			return this.pinned;
		}
		set
		{
			if (this.pinned != value)
			{
				this.pinned = value;
				base.Invalidate();
			}
		}
	}

	private int ButtonSize
	{
		get
		{
			return Ui.Px(28f);
		}
	}

	private Rectangle PinRect
	{
		get
		{
			int buttonSize = this.ButtonSize;
			int num = (base.Height - buttonSize) / 2;
			int num2 = base.Width - Ui.Px(12f) - buttonSize * 2 - Ui.Px(6f);
			return new Rectangle(num2, num, buttonSize, buttonSize);
		}
	}

	private Rectangle CloseRect
	{
		get
		{
			int buttonSize = this.ButtonSize;
			int num = (base.Height - buttonSize) / 2;
			int num2 = base.Width - Ui.Px(12f) - buttonSize;
			return new Rectangle(num2, num, buttonSize, buttonSize);
		}
	}

	private int HitTest(Point point)
	{
		int num;
		if (this.CloseRect.Contains(point))
		{
			num = 2;
		}
		else if (this.PinRect.Contains(point))
		{
			num = 1;
		}
		else
		{
			num = 0;
		}
		return num;
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		int num = this.HitTest(e.Location);
		if (num != this.hot)
		{
			this.hot = num;
			this.Cursor = ((this.hot == 0) ? Cursors.Default : Cursors.Hand);
			base.Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		if (this.down == 0 && this.hot != 0)
		{
			this.hot = 0;
			this.Cursor = Cursors.Default;
			base.Invalidate();
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left)
		{
			int num = this.HitTest(e.Location);
			if (num == 0)
			{
				Form form = base.FindForm();
				if (form != null)
				{
					NativeMethods.ReleaseCapture();
					NativeMethods.SendMessage(form.Handle, 161, (IntPtr)2, IntPtr.Zero);
				}
			}
			else
			{
				this.down = num;
				base.Invalidate();
			}
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if (e.Button == MouseButtons.Left)
		{
			int num = this.HitTest(e.Location);
			int num2 = this.down;
			this.down = 0;
			base.Invalidate();
			if (num2 != 0 && num2 == num)
			{
				if (num2 == 1 && this.PinClicked != null)
				{
					this.PinClicked(this, EventArgs.Empty);
				}
				else if (num2 == 2 && this.CloseClicked != null)
				{
					this.CloseClicked(this, EventArgs.Empty);
				}
			}
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using (SolidBrush solidBrush = new SolidBrush(this.T.Bg))
		{
			graphics.FillRectangle(solidBrush, base.ClientRectangle);
		}
		int num = Ui.Px(14f);
		int num2 = Ui.Px(14f);
		int num3 = Ui.Px(3f);
		int num4 = base.Height - Ui.Px(28f);
		if (num4 > Ui.Px(28f))
		{
			num4 = Ui.Px(28f);
		}
		using (SolidBrush solidBrush2 = new SolidBrush(this.T.Accent))
		{
			Ui.FillRound(graphics, solidBrush2, new RectangleF((float)num, (float)num2, (float)num3, (float)num4), (float)num3 / 2f);
		}
		int num5 = Ui.Px(25f);
		int num6 = this.PinRect.Left - Ui.Px(10f);
		int num7 = 0;
		if (this.countText.Length > 0)
		{
			num7 = TextRenderer.MeasureText(this.countText, WidgetFonts.Count, new Size(1000, 200), TextFormatFlags.NoPadding).Width + Ui.Px(16f);
		}
		int num8 = num6 - num7 - num5;
		if (num8 < Ui.Px(40f))
		{
			num8 = Ui.Px(40f);
		}
		TextRenderer.DrawText(graphics, this.title, WidgetFonts.Title, new Rectangle(num5, Ui.Px(7f), num8, Ui.Px(23f)), this.T.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		TextRenderer.DrawText(graphics, this.subtitle, WidgetFonts.Subtitle, new Rectangle(num5, Ui.Px(29f), num8, Ui.Px(17f)), this.T.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		if (this.countText.Length > 0)
		{
			Rectangle rectangle = new Rectangle(num6 - num7, (base.Height - Ui.Px(19f)) / 2, num7, Ui.Px(19f));
			using (SolidBrush solidBrush3 = new SolidBrush(this.T.Surface))
			{
				using (Pen pen = new Pen(this.T.Border, 1f))
				{
					Ui.FillRound(graphics, solidBrush3, rectangle, (float)rectangle.Height / 2f);
					Ui.DrawRound(graphics, pen, rectangle, (float)rectangle.Height / 2f);
				}
			}
			TextRenderer.DrawText(graphics, this.countText, WidgetFonts.Count, rectangle, this.T.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		}
		this.DrawButton(graphics, this.PinRect, 1, this.pinned);
		this.DrawButton(graphics, this.CloseRect, 2, false);
		using (Pen pen2 = new Pen(Ui.Alpha(this.T.Border, 150), 1f))
		{
			graphics.DrawLine(pen2, Ui.Px(1f), base.Height - 1, base.Width - Ui.Px(1f), base.Height - 1);
		}
		base.OnPaint(e);
	}

	private void DrawButton(Graphics g, Rectangle rect, int kind, bool active)
	{
		bool flag = this.hot == kind;
		bool flag2 = this.down == kind;
		Color color = ((kind == 2 && flag) ? Ui.Mix(this.T.Bg, this.T.Danger, 0.18f) : (flag ? this.T.SurfaceHover : Color.Empty));
		if (flag2 && kind == 2)
		{
			color = Ui.Mix(this.T.Bg, this.T.Danger, 0.28f);
		}
		else if (flag2)
		{
			color = this.T.SurfaceHover;
		}
		if (color != Color.Empty)
		{
			using (SolidBrush solidBrush = new SolidBrush(color))
			{
				Ui.FillRound(g, solidBrush, rect, (float)Ui.Px(8f));
			}
		}
		float num = (float)rect.X + (float)rect.Width / 2f;
		float num2 = (float)rect.Y + (float)rect.Height / 2f;
		float num3 = (float)Ui.Px(1f);
		if (kind == 1)
		{
			Color color2 = (active ? this.T.Accent : (flag ? this.T.Text : this.T.Muted));
			if (active)
			{
				using (SolidBrush solidBrush2 = new SolidBrush(this.T.AccentSoft))
				{
					Ui.FillRound(g, solidBrush2, rect, (float)Ui.Px(8f));
				}
			}
			using (SolidBrush solidBrush = new SolidBrush(color2))
			{
				using (Pen pen = new Pen(color2, 1.7f * num3))
				{
					pen.StartCap = LineCap.Round;
					pen.EndCap = LineCap.Round;
					g.FillEllipse(solidBrush, num - 3.2f * num3, num2 - 7f * num3, 6.4f * num3, 6.4f * num3);
					PointF[] array = new PointF[]
					{
						new PointF(num - 5.1f * num3, num2 - 0.8f * num3),
						new PointF(num + 5.1f * num3, num2 - 0.8f * num3),
						new PointF(num + 2.4f * num3, num2 + 3.7f * num3),
						new PointF(num - 2.4f * num3, num2 + 3.7f * num3)
					};
					g.FillPolygon(solidBrush, array);
					g.DrawLine(pen, num, num2 + 3.5f * num3, num, num2 + 7.2f * num3);
				}
			}
		}
		else
		{
			Color color2 = (flag ? this.T.Danger : this.T.Muted);
			using (Pen pen = new Pen(color2, 1.7f * num3))
			{
				pen.StartCap = LineCap.Round;
				pen.EndCap = LineCap.Round;
				g.DrawLine(pen, num - 4.2f * num3, num2 - 4.2f * num3, num + 4.2f * num3, num2 + 4.2f * num3);
				g.DrawLine(pen, num + 4.2f * num3, num2 - 4.2f * num3, num - 4.2f * num3, num2 + 4.2f * num3);
			}
		}
	}

	private readonly WidgetTheme T;

	private readonly string title;

	private readonly string subtitle;

	private string countText = "";

	private bool pinned = true;

	private int hot;

	private int down;
}


internal sealed class AddBar : Control
{
	public event EventHandler AddRequested;

	public AddBar(WidgetTheme theme, string initialCue)
	{
		this.T = theme;
		this.cueText = initialCue;
		base.SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		this.BackColor = this.T.Bg;
		base.TabStop = false;
		this.input = new TextBox();
		this.input.BorderStyle = BorderStyle.None;
		this.input.BackColor = this.T.Surface;
		this.input.ForeColor = this.T.Text;
		this.input.Font = WidgetFonts.Input;
		this.input.AutoSize = false;
		this.input.ShortcutsEnabled = true;
		this.input.TextChanged += delegate(object param0, EventArgs param1)
		{
			base.Invalidate();
		};
		this.input.GotFocus += delegate(object param0, EventArgs param1)
		{
			base.Invalidate();
		};
		this.input.LostFocus += delegate(object param0, EventArgs param1)
		{
			base.Invalidate();
		};
		this.input.KeyDown += this.InputKeyDown;
		base.Controls.Add(this.input);
	}

	public bool CanAdd
	{
		get
		{
			return this.canAdd;
		}
		set
		{
			if (this.canAdd != value)
			{
				this.canAdd = value;
				this.input.ReadOnly = !value;
				this.input.TabStop = value;
				this.input.ForeColor = (value ? this.T.Text : this.T.Muted);
				this.input.Visible = value;
				this.plusHot = false;
				this.plusDown = false;
				this.Cursor = Cursors.Default;
				this.ApplyCue();
				base.Invalidate();
			}
		}
	}

	public void SetCue(string cue)
	{
		this.cueText = cue;
		this.ApplyCue();
		base.Invalidate();
	}

	public void FocusInput()
	{
		if (this.canAdd)
		{
			this.input.Focus();
			this.input.Select(this.input.TextLength, 0);
		}
	}

	public void ClearInput()
	{
		this.input.Text = "";
	}

	public string InputText
	{
		get
		{
			return this.input.Text;
		}
	}

	private Rectangle PlusRect
	{
		get
		{
			int num = Ui.Px(30f);
			return new Rectangle(base.Width - Ui.Px(12f) - num, (base.Height - num) / 2, num, num);
		}
	}

	protected override void OnHandleCreated(EventArgs e)
	{
		base.OnHandleCreated(e);
		this.ApplyCue();
		this.LayoutInput();
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		this.LayoutInput();
	}

	private void LayoutInput()
	{
		if (this.input != null)
		{
			int num = Ui.Px(14f);
			int num2 = this.PlusRect.Left - Ui.Px(6f);
			int num3 = num2 - num;
			if (num3 < Ui.Px(20f))
			{
				num3 = Ui.Px(20f);
			}
			int preferredHeight = this.input.PreferredHeight;
			this.input.SetBounds(num, (base.Height - preferredHeight) / 2 + Ui.Px(1f), num3, preferredHeight);
		}
	}

	private void ApplyCue()
	{
		try
		{
			IntPtr handle = this.input.Handle;
			NativeMethods.SendMessage(handle, 5377, (IntPtr)1, this.cueText);
		}
		catch
		{
		}
	}

	private void InputKeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Return)
		{
			e.SuppressKeyPress = true;
			e.Handled = true;
			this.TriggerAdd();
		}
	}

	private void TriggerAdd()
	{
		if (this.canAdd)
		{
			if (this.input.Text.Trim().Length != 0)
			{
				if (this.AddRequested != null)
				{
					this.AddRequested(this, EventArgs.Empty);
				}
			}
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		bool flag = this.canAdd && this.PlusRect.Contains(e.Location);
		if (flag != this.plusHot)
		{
			this.plusHot = flag;
			this.Cursor = (flag ? Cursors.Hand : Cursors.Default);
			base.Invalidate();
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		if (this.plusHot)
		{
			this.plusHot = false;
			this.Cursor = Cursors.Default;
			base.Invalidate();
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left && this.canAdd)
		{
			if (this.PlusRect.Contains(e.Location))
			{
				this.plusDown = true;
				base.Invalidate();
			}
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if (e.Button == MouseButtons.Left)
		{
			bool flag = this.plusDown && this.PlusRect.Contains(e.Location);
			this.plusDown = false;
			base.Invalidate();
			if (flag)
			{
				this.TriggerAdd();
			}
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using (SolidBrush solidBrush = new SolidBrush(this.T.Bg))
		{
			graphics.FillRectangle(solidBrush, base.ClientRectangle);
		}
		RectangleF rectangleF = new RectangleF(0.5f, 0.5f, (float)base.Width - 1f, (float)base.Height - 1f);
		using (SolidBrush solidBrush2 = new SolidBrush(this.T.Surface))
		{
			Ui.FillRound(graphics, solidBrush2, rectangleF, (float)Ui.Px(12f));
		}
		Color color = ((this.input.Focused && this.canAdd) ? Ui.Mix(this.T.Border, this.T.Accent, 0.72f) : this.T.Border);
		using (Pen pen = new Pen(color, 1f))
		{
			Ui.DrawRound(graphics, pen, rectangleF, (float)Ui.Px(12f));
		}
		Rectangle plusRect = this.PlusRect;
		Color color2 = (this.canAdd ? this.T.Accent : this.T.SurfaceHover);
		if (this.plusHot)
		{
			color2 = Ui.Mix(color2, Color.White, 0.1f);
		}
		if (this.plusDown)
		{
			color2 = Ui.Mix(color2, Color.Black, 0.1f);
		}
		using (SolidBrush solidBrush2 = new SolidBrush(color2))
		{
			graphics.FillEllipse(solidBrush2, plusRect);
		}
		Color color3 = (this.canAdd ? this.T.Bg : this.T.Muted);
		float num = (float)plusRect.X + (float)plusRect.Width / 2f;
		float num2 = (float)plusRect.Y + (float)plusRect.Height / 2f;
		float num3 = (float)Ui.Px(5f);
		using (Pen pen2 = new Pen(color3, 1.9f * Ui.Scale))
		{
			pen2.StartCap = LineCap.Round;
			pen2.EndCap = LineCap.Round;
			graphics.DrawLine(pen2, num - num3, num2, num + num3, num2);
			graphics.DrawLine(pen2, num, num2 - num3, num, num2 + num3);
		}
		if (!this.canAdd)
		{
			int num4 = Ui.Px(14f);
			int num5 = plusRect.Left - Ui.Px(8f);
			Rectangle rectangle = new Rectangle(num4, 0, Math.Max(Ui.Px(20f), num5 - num4), base.Height);
			TextRenderer.DrawText(graphics, this.cueText, WidgetFonts.Input, rectangle, this.T.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		}
		base.OnPaint(e);
	}

	private readonly WidgetTheme T;

	private readonly TextBox input;

	private string cueText;

	private bool canAdd = true;

	private bool plusHot;

	private bool plusDown;
}


internal sealed class ActionButton : Control
{
	public ActionButton(WidgetTheme theme)
	{
		this.T = theme;
		base.SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		this.BackColor = this.T.Bg;
		base.TabStop = true;
		this.Cursor = Cursors.Hand;
	}

	public string Label
	{
		get
		{
			return this.label;
		}
		set
		{
			if (!(this.label == value))
			{
				this.label = ((value == null) ? "" : value);
				base.Invalidate();
			}
		}
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		base.OnMouseEnter(e);
		this.hot = true;
		base.Invalidate();
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		this.hot = false;
		this.down = false;
		base.Invalidate();
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left && base.Enabled)
		{
			this.down = true;
			base.Focus();
			base.Invalidate();
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		this.down = false;
		base.Invalidate();
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		base.OnKeyDown(e);
		if (base.Enabled)
		{
			if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Return)
			{
				e.Handled = true;
				e.SuppressKeyPress = true;
				this.OnClick(EventArgs.Empty);
			}
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		using (SolidBrush solidBrush = new SolidBrush(this.T.Bg))
		{
			graphics.FillRectangle(solidBrush, base.ClientRectangle);
		}
		RectangleF rectangleF = new RectangleF(0.5f, 0.5f, (float)base.Width - 1f, (float)base.Height - 1f);
		Color color;
		Color color2;
		Color color3;
		if (!base.Enabled)
		{
			color = this.T.Surface;
			color2 = this.T.Border;
			color3 = this.T.Muted;
		}
		else
		{
			color = this.T.AccentSoft;
			if (this.hot)
			{
				color = Ui.Mix(color, this.T.Accent, 0.07f);
			}
			if (this.down)
			{
				color = Ui.Mix(color, this.T.Accent, 0.12f);
			}
			color2 = Ui.Mix(this.T.Border, this.T.Accent, 0.55f);
			color3 = this.T.Accent;
		}
		using (SolidBrush solidBrush2 = new SolidBrush(color))
		{
			Ui.FillRound(graphics, solidBrush2, rectangleF, (float)Ui.Px(10f));
		}
		using (Pen pen = new Pen(color2, 1f))
		{
			Ui.DrawRound(graphics, pen, rectangleF, (float)Ui.Px(10f));
		}
		TextRenderer.DrawText(graphics, this.label, WidgetFonts.Action, base.ClientRectangle, color3, TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		base.OnPaint(e);
	}

	private readonly WidgetTheme T;

	private string label = "";

	private bool hot;

	private bool down;
}


internal sealed class WidgetNote : Control
{
	public WidgetNote(WidgetTheme theme, string text)
	{
		this.T = theme;
		this.Text = text;
		base.SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		this.BackColor = this.T.Bg;
		base.TabStop = false;
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		using (SolidBrush solidBrush = new SolidBrush(this.T.Bg))
		{
			graphics.FillRectangle(solidBrush, base.ClientRectangle);
		}
		using (Pen pen = new Pen(Ui.Alpha(this.T.Border, 150), 1f))
		{
			graphics.DrawLine(pen, (float)Ui.Px(6f), 0.5f, (float)(base.Width - Ui.Px(6f)), 0.5f);
		}
		Color color = Ui.Mix(this.T.Muted, this.T.Text, 0.1f);
		TextRenderer.DrawText(graphics, this.Text, WidgetFonts.Note, new Rectangle(0, Ui.Px(2f), base.Width, base.Height - Ui.Px(2f)), color, TextFormatFlags.EndEllipsis | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		base.OnPaint(e);
	}

	private readonly WidgetTheme T;
}


internal sealed class WidgetMenuColors : ProfessionalColorTable
{
	public WidgetMenuColors(WidgetTheme theme)
	{
		this.T = theme;
		base.UseSystemColors = false;
	}

	public override Color ToolStripDropDownBackground
	{
		get
		{
			return this.T.Surface;
		}
	}

	public override Color ImageMarginGradientBegin
	{
		get
		{
			return this.T.Surface;
		}
	}

	public override Color ImageMarginGradientMiddle
	{
		get
		{
			return this.T.Surface;
		}
	}

	public override Color ImageMarginGradientEnd
	{
		get
		{
			return this.T.Surface;
		}
	}

	public override Color MenuBorder
	{
		get
		{
			return this.T.Border;
		}
	}

	public override Color MenuItemBorder
	{
		get
		{
			return Ui.Mix(this.T.Border, this.T.Accent, 0.45f);
		}
	}

	public override Color MenuItemSelected
	{
		get
		{
			return this.T.SurfaceHover;
		}
	}

	public override Color MenuItemSelectedGradientBegin
	{
		get
		{
			return this.T.SurfaceHover;
		}
	}

	public override Color MenuItemSelectedGradientEnd
	{
		get
		{
			return this.T.SurfaceHover;
		}
	}

	public override Color SeparatorDark
	{
		get
		{
			return this.T.Border;
		}
	}

	public override Color SeparatorLight
	{
		get
		{
			return this.T.Bg;
		}
	}

	private readonly WidgetTheme T;
}


internal static class WidgetMenu
{
	public static ContextMenuStrip Create(WidgetTheme theme)
	{
		return new ContextMenuStrip
		{
			ShowImageMargin = false,
			ShowCheckMargin = false,
			BackColor = theme.Surface,
			ForeColor = theme.Text,
			Font = WidgetFonts.Input,
			Padding = new Padding(Ui.Px(4f), Ui.Px(4f), Ui.Px(4f), Ui.Px(4f)),
			DropShadowEnabled = true,
			Renderer = new ToolStripProfessionalRenderer(new WidgetMenuColors(theme))
			{
				RoundedEdges = false
			}
		};
	}

	public static ToolStripMenuItem CreateItem(WidgetTheme theme, string text, bool danger)
	{
		return new ToolStripMenuItem(text)
		{
			ForeColor = (danger ? theme.Danger : theme.Text),
			Padding = new Padding(Ui.Px(10f), Ui.Px(4f), Ui.Px(14f), Ui.Px(4f))
		};
	}
}


internal sealed class TodoListControl : Control
{
	public event EventHandler Changed;

	public event Action<int, Point> RowContextRequested;

	public int MaxTextLength { get; set; }

	public TodoListControl(WidgetTheme theme, bool allowReorder, bool allowScroll, bool showDate)
	{
		this.T = theme;
		this.allowReorder = allowReorder;
		this.allowScroll = allowScroll;
		this.showDate = showDate;
		this.rowHeight = Ui.Px((float)(showDate ? 56 : 50));
		this.rowGap = Ui.Px(4f);
		base.SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		this.BackColor = this.T.Bg;
		base.TabStop = false;
	}

	public List<TodoItem> Items
	{
		get
		{
			return this.items;
		}
		set
		{
			this.CancelEdit();
			this.items = value ?? new List<TodoItem>();
			this.scrollOffset = 0f;
			this.hotIndex = -1;
			this.pressedIndex = -1;
			this.pendingDrag = false;
			this.dragging = false;
			base.Invalidate();
		}
	}

	public string EmptyTitle
	{
		get
		{
			return this.emptyTitle;
		}
		set
		{
			this.emptyTitle = value ?? "";
			base.Invalidate();
		}
	}

	public string EmptyHint
	{
		get
		{
			return this.emptyHint;
		}
		set
		{
			this.emptyHint = value ?? "";
			base.Invalidate();
		}
	}

	public void ResetScroll()
	{
		this.scrollOffset = 0f;
		base.Invalidate();
	}

	public void RefreshItems(bool resetScroll)
	{
		if (resetScroll)
		{
			this.scrollOffset = 0f;
		}
		this.ClampScroll();
		if (this.editIndex >= this.items.Count)
		{
			this.CancelEdit();
		}
		if (this.hotIndex >= this.items.Count)
		{
			this.hotIndex = -1;
			this.hotPart = 0;
		}
		base.Invalidate();
	}

	public void ScrollToEnd()
	{
		if (this.allowScroll)
		{
			this.scrollOffset = this.MaxScroll;
			base.Invalidate();
		}
	}

	public void CommitEdit()
	{
		if (this.editIndex >= 0)
		{
			this.EndEdit(true);
		}
	}

	private int ContentWidth
	{
		get
		{
			return base.Width - (this.allowScroll ? Ui.Px(8f) : 0);
		}
	}

	private float RowPitch
	{
		get
		{
			return (float)(this.rowHeight + this.rowGap);
		}
	}

	private float ContentHeight
	{
		get
		{
			float num;
			if (this.items.Count == 0)
			{
				num = 0f;
			}
			else
			{
				num = (float)(this.items.Count * this.rowHeight + (this.items.Count - 1) * this.rowGap);
			}
			return num;
		}
	}

	private float MaxScroll
	{
		get
		{
			float num;
			if (!this.allowScroll)
			{
				num = 0f;
			}
			else
			{
				float num2 = this.ContentHeight - (float)base.Height;
				num = ((num2 > 0f) ? num2 : 0f);
			}
			return num;
		}
	}

	private RectangleF RowRect(int index)
	{
		return new RectangleF(0f, (float)index * this.RowPitch - this.scrollOffset, (float)this.ContentWidth, (float)this.rowHeight);
	}

	private RectangleF CheckRect(int index)
	{
		RectangleF rectangleF = this.RowRect(index);
		int num = Ui.Px(18f);
		int num2 = (int)Math.Round((double)rectangleF.X) + (this.allowReorder ? Ui.Px(34f) : Ui.Px(12f));
		return new RectangleF((float)num2, this.TitleCenterY(rectangleF) - (float)num / 2f, (float)num, (float)num);
	}

	private RectangleF DeleteRect(int index)
	{
		RectangleF rectangleF = this.RowRect(index);
		int num = Ui.Px(28f);
		return new RectangleF(rectangleF.Right - (float)Ui.Px(9f) - (float)num, this.TitleCenterY(rectangleF) - (float)num / 2f, (float)num, (float)num);
	}

	private float TitleCenterY(RectangleF row)
	{
		return row.Y + (this.showDate ? ((float)Ui.Px(18f)) : ((float)this.rowHeight / 2f));
	}

	private RectangleF GripRect(int index)
	{
		RectangleF rectangleF = this.RowRect(index);
		return new RectangleF(rectangleF.X + (float)Ui.Px(10f), rectangleF.Y + (float)Ui.Px(10f), (float)Ui.Px(12f), (float)(this.rowHeight - Ui.Px(20f)));
	}

	private int HitRow(Point point)
	{
		int num;
		if (this.items.Count == 0)
		{
			num = -1;
		}
		else
		{
			float num2 = (float)point.Y + this.scrollOffset;
			if (num2 < 0f)
			{
				num = -1;
			}
			else
			{
				int num3 = (int)Math.Floor((double)(num2 / this.RowPitch));
				if (num3 < 0 || num3 >= this.items.Count)
				{
					num = -1;
				}
				else if (!this.RowRect(num3).Contains((float)point.X, (float)point.Y))
				{
					num = -1;
				}
				else
				{
					num = num3;
				}
			}
		}
		return num;
	}

	private static bool InflatedContains(RectangleF rect, Point point, int amount)
	{
		RectangleF rectangleF = rect;
		rectangleF.Inflate((float)amount, (float)amount);
		return rectangleF.Contains((float)point.X, (float)point.Y);
	}

	private int PartAt(Point point, int index)
	{
		int num;
		if (index < 0)
		{
			num = 0;
		}
		else if (TodoListControl.InflatedContains(this.CheckRect(index), point, Ui.Px(5f)))
		{
			num = 1;
		}
		else if (this.DeleteRect(index).Contains((float)point.X, (float)point.Y))
		{
			num = 2;
		}
		else
		{
			num = 3;
		}
		return num;
	}

	private RectangleF ScrollThumbRect()
	{
		RectangleF rectangleF;
		if (this.MaxScroll <= 0f)
		{
			rectangleF = RectangleF.Empty;
		}
		else
		{
			float num = (float)base.Height;
			float contentHeight = this.ContentHeight;
			float num2 = ((contentHeight <= 0f) ? num : (num * num / contentHeight));
			float num3 = (float)Ui.Px(26f);
			if (num2 < num3)
			{
				num2 = num3;
			}
			if (num2 > num)
			{
				num2 = num;
			}
			float num4 = 0f;
			if (this.MaxScroll > 0f)
			{
				num4 = this.scrollOffset / this.MaxScroll * (num - num2);
			}
			rectangleF = new RectangleF((float)(base.Width - Ui.Px(6f)), num4, (float)Ui.Px(3f), num2);
		}
		return rectangleF;
	}

	private bool IsScrollHit(Point point)
	{
		return this.MaxScroll > 0f && point.X >= base.Width - Ui.Px(13f);
	}

	public void BeginEdit(int index)
	{
		if (index >= 0 && index < this.items.Count)
		{
			this.EnsureEditor();
			this.pendingDrag = false;
			this.dragging = false;
			this.dragIndex = -1;
			this.pressedIndex = -1;
			this.pressedPart = 0;
			base.Capture = false;
			this.Cursor = Cursors.Default;
			this.hotIndex = -1;
			this.hotPart = 0;
			this.editIndex = index;
			this.editor.MaxLength = ((this.MaxTextLength > 0) ? this.MaxTextLength : 32767);
			this.editor.Text = this.items[index].Text;
			this.PositionEditor();
			this.editor.Visible = true;
			this.editor.BringToFront();
			this.editor.Focus();
			this.editor.SelectAll();
			base.Invalidate();
		}
	}

	private void EnsureEditor()
	{
		if (this.editor == null)
		{
			this.editor = new TextBox();
			this.editor.BorderStyle = BorderStyle.None;
			this.editor.BackColor = this.T.RowHover;
			this.editor.ForeColor = this.T.Text;
			this.editor.Font = WidgetFonts.Row;
			this.editor.AutoSize = false;
			this.editor.ShortcutsEnabled = true;
			this.editor.Visible = false;
			this.editor.KeyDown += this.EditorKeyDown;
			this.editor.LostFocus += this.EditorLostFocus;
			base.Controls.Add(this.editor);
		}
	}

	private void EditorLostFocus(object sender, EventArgs e)
	{
		this.EndEdit(true);
	}

	private void EditorKeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Return)
		{
			e.SuppressKeyPress = true;
			e.Handled = true;
			this.EndEdit(true);
		}
		else if (e.KeyCode == Keys.Escape)
		{
			e.SuppressKeyPress = true;
			e.Handled = true;
			this.EndEdit(false);
		}
	}

	private void PositionEditor()
	{
		if (this.editor != null && this.editIndex >= 0 && this.editIndex < this.items.Count)
		{
			RectangleF rectangleF = this.RowRect(this.editIndex);
			int num = (int)Math.Round((double)(this.CheckRect(this.editIndex).Right + (float)Ui.Px(10f)));
			int num2 = (int)Math.Round((double)(rectangleF.Right - (float)Ui.Px(38f)));
			int num3 = this.editor.PreferredHeight;
			if (num3 <= 0)
			{
				num3 = Ui.Px(20f);
			}
			int num4;
			if (this.showDate)
			{
				num4 = (int)Math.Round((double)(rectangleF.Y + (float)Ui.Px(6f) + (float)(Ui.Px(24f) - num3) / 2f));
			}
			else
			{
				num4 = (int)Math.Round((double)(rectangleF.Y + (rectangleF.Height - (float)num3) / 2f));
			}
			this.editor.SetBounds(num, num4, Math.Max(Ui.Px(20f), num2 - num), num3);
		}
	}

	private void EndEdit(bool commit)
	{
		if (this.editIndex >= 0)
		{
			int num = this.editIndex;
			this.editIndex = -1;
			string text = this.editor.Text.Trim();
			this.editor.Visible = false;
			bool flag = false;
			if (commit && num >= 0 && num < this.items.Count && text.Length > 0)
			{
				if (this.MaxTextLength > 0 && text.Length > this.MaxTextLength)
				{
					text = text.Substring(0, this.MaxTextLength);
				}
				if (!string.Equals(text, this.items[num].Text, StringComparison.Ordinal))
				{
					this.items[num].Text = text;
					flag = true;
				}
			}
			base.Invalidate();
			if (flag)
			{
				this.RaiseChanged();
			}
		}
	}

	private void CancelEdit()
	{
		if (this.editIndex >= 0)
		{
			this.editIndex = -1;
			if (this.editor != null)
			{
				this.editor.Visible = false;
			}
			base.Invalidate();
		}
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		base.OnMouseMove(e);
		if (this.editIndex >= 0)
		{
			this.Cursor = Cursors.Default;
		}
		else if (this.scrollDragging)
		{
			float height = this.ScrollThumbRect().Height;
			float num = (float)base.Height - height;
			float num2 = (float)e.Y - this.scrollGrab;
			if (num2 < 0f)
			{
				num2 = 0f;
			}
			if (num2 > num)
			{
				num2 = num;
			}
			float num3 = ((num <= 0f) ? 0f : (num2 / num));
			this.scrollOffset = num3 * this.MaxScroll;
			base.Invalidate();
		}
		else
		{
			if (this.pendingDrag && !this.dragging && e.Button == MouseButtons.Left)
			{
				if (Math.Abs((float)e.Y - this.dragStartY) > (float)Ui.Px(4f))
				{
					this.dragging = true;
					this.dropIndex = this.ComputeDropIndex((float)e.Y);
					this.hotIndex = -1;
					this.hotPart = 0;
					this.Cursor = Cursors.SizeNS;
					base.Invalidate();
				}
			}
			if (this.dragging)
			{
				this.dragY = (float)e.Y - this.dragOffsetY;
				this.dropIndex = this.ComputeDropIndex((float)e.Y);
				base.Invalidate();
			}
			else
			{
				int num4 = 0;
				bool flag = this.IsScrollHit(e.Location);
				int num5;
				if (flag)
				{
					num4 = 4;
					num5 = -1;
				}
				else
				{
					num5 = this.HitRow(e.Location);
					if (num5 >= 0)
					{
						num4 = this.PartAt(e.Location, num5);
					}
				}
				bool flag2 = num5 != this.hotIndex || num4 != this.hotPart || flag != this.scrollHot;
				this.hotIndex = num5;
				this.hotPart = num4;
				this.scrollHot = flag;
				if (flag2)
				{
					if (num4 == 4)
					{
						this.Cursor = Cursors.Hand;
					}
					else if (num4 == 1 || num4 == 2)
					{
						this.Cursor = Cursors.Hand;
					}
					else if (num4 == 3 && this.allowReorder)
					{
						this.Cursor = Cursors.SizeNS;
					}
					else
					{
						this.Cursor = Cursors.Default;
					}
					base.Invalidate();
				}
			}
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		if (!this.dragging && !this.scrollDragging)
		{
			this.hotIndex = -1;
			this.hotPart = 0;
			this.scrollHot = false;
			this.Cursor = Cursors.Default;
			base.Invalidate();
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		base.OnMouseDown(e);
		if (e.Button == MouseButtons.Left)
		{
			if (this.editIndex >= 0)
			{
				this.EndEdit(true);
			}
			if (this.IsScrollHit(e.Location))
			{
				RectangleF rectangleF = this.ScrollThumbRect();
				if (!(rectangleF == RectangleF.Empty))
				{
					this.scrollGrab = (float)e.Y - rectangleF.Y;
					if (this.scrollGrab < 0f || this.scrollGrab > rectangleF.Height)
					{
						this.scrollGrab = rectangleF.Height / 2f;
						float num = (float)base.Height - rectangleF.Height;
						float num2 = (float)e.Y - this.scrollGrab;
						if (num2 < 0f)
						{
							num2 = 0f;
						}
						if (num2 > num)
						{
							num2 = num;
						}
						this.scrollOffset = ((num <= 0f) ? 0f : (num2 / num * this.MaxScroll));
					}
					this.scrollDragging = true;
					base.Capture = true;
					base.Invalidate();
				}
			}
			else
			{
				int num3 = this.HitRow(e.Location);
				if (num3 >= 0)
				{
					int num4 = this.PartAt(e.Location, num3);
					if (num4 == 3)
					{
						int tickCount = Environment.TickCount;
						if (num3 == this.lastBodyIndex && tickCount - this.lastBodyTick <= SystemInformation.DoubleClickTime)
						{
							this.lastBodyIndex = -1;
							this.BeginEdit(num3);
							return;
						}
						this.lastBodyIndex = num3;
						this.lastBodyTick = tickCount;
					}
					else
					{
						this.lastBodyIndex = -1;
					}
					this.pressedIndex = num3;
					this.pressedPart = num4;
					if (num4 == 1 || num4 == 2)
					{
						base.Capture = true;
						base.Invalidate();
					}
					else if (num4 == 3 && this.allowReorder)
					{
						this.pendingDrag = true;
						this.dragging = false;
						this.dragIndex = num3;
						this.dragStartY = (float)e.Y;
						this.dragOffsetY = (float)e.Y - this.RowRect(num3).Y;
						this.dropIndex = num3;
						base.Capture = true;
						this.Cursor = Cursors.SizeNS;
						base.Invalidate();
					}
				}
			}
		}
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		base.OnMouseUp(e);
		if (e.Button == MouseButtons.Right)
		{
			if (this.editIndex >= 0)
			{
				this.EndEdit(true);
			}
			int num = this.HitRow(e.Location);
			if (num >= 0 && this.RowContextRequested != null)
			{
				this.RowContextRequested(num, e.Location);
			}
		}
		else if (e.Button == MouseButtons.Left)
		{
			if (this.scrollDragging)
			{
				this.scrollDragging = false;
				base.Capture = false;
				base.Invalidate();
			}
			else if (this.dragging)
			{
				int num2 = this.dragIndex;
				int num3 = this.dragIndex;
				if (this.dragIndex >= 0 && this.dragIndex < this.items.Count)
				{
					TodoItem todoItem = this.items[this.dragIndex];
					this.items.RemoveAt(this.dragIndex);
					int num4 = this.dropIndex;
					if (num4 < 0)
					{
						num4 = 0;
					}
					if (num4 > this.items.Count)
					{
						num4 = this.items.Count;
					}
					if (num4 == this.dragIndex)
					{
						num4 = Math.Min(num4, this.items.Count);
					}
					this.items.Insert(num4, todoItem);
					num3 = num4;
				}
				this.dragging = false;
				this.pendingDrag = false;
				this.dragIndex = -1;
				this.pressedIndex = -1;
				this.pressedPart = 0;
				base.Capture = false;
				this.Cursor = Cursors.Default;
				base.Invalidate();
				if (num3 != num2)
				{
					this.RaiseChanged();
				}
			}
			else
			{
				int num5 = this.HitRow(e.Location);
				int num6 = this.PartAt(e.Location, num5);
				int num7 = this.pressedIndex;
				int num8 = this.pressedPart;
				this.pendingDrag = false;
				this.pressedIndex = -1;
				this.pressedPart = 0;
				base.Capture = false;
				if (num7 >= 0 && num7 == num5 && num8 == num6)
				{
					if (num6 == 1)
					{
						if (num7 < this.items.Count)
						{
							this.items[num7].Done = !this.items[num7].Done;
							base.Invalidate();
							this.RaiseChanged();
						}
					}
					else if (num6 == 2)
					{
						if (num7 < this.items.Count)
						{
							this.items.RemoveAt(num7);
							this.ClampScroll();
							this.hotIndex = -1;
							this.hotPart = 0;
							base.Invalidate();
							this.RaiseChanged();
						}
					}
				}
				else
				{
					base.Invalidate();
				}
			}
		}
	}

	protected override void OnMouseWheel(MouseEventArgs e)
	{
		base.OnMouseWheel(e);
		if (this.editIndex >= 0)
		{
			this.EndEdit(true);
		}
		if (this.allowScroll && this.MaxScroll > 0f)
		{
			int num = e.Delta / 120;
			if (num == 0)
			{
				num = ((e.Delta > 0) ? 1 : (-1));
			}
			this.scrollOffset -= (float)(num * Ui.Px(54f));
			this.ClampScroll();
			base.Invalidate();
			this.hotIndex = -1;
			this.hotPart = 0;
		}
	}

	protected override void OnResize(EventArgs e)
	{
		base.OnResize(e);
		this.ClampScroll();
	}

	private void ClampScroll()
	{
		float maxScroll = this.MaxScroll;
		if (this.scrollOffset < 0f)
		{
			this.scrollOffset = 0f;
		}
		if (this.scrollOffset > maxScroll)
		{
			this.scrollOffset = maxScroll;
		}
	}

	private int ComputeDropIndex(float mouseY)
	{
		int num = 0;
		for (int i = 0; i < this.items.Count; i++)
		{
			if (i != this.dragIndex)
			{
				float num2 = this.RowRect(i).Y + (float)this.rowHeight / 2f;
				if (mouseY > num2)
				{
					num++;
				}
			}
		}
		return num;
	}

	private float DropLineY(int target)
	{
		List<int> list = new List<int>();
		for (int i = 0; i < this.items.Count; i++)
		{
			if (i != this.dragIndex)
			{
				list.Add(i);
			}
		}
		float num;
		if (list.Count == 0)
		{
			num = (float)base.Height / 2f;
		}
		else if (target <= 0)
		{
			num = this.RowRect(list[0]).Y - (float)this.rowGap / 2f;
		}
		else if (target >= list.Count)
		{
			int num2 = list[list.Count - 1];
			num = this.RowRect(num2).Bottom + (float)this.rowGap / 2f;
		}
		else
		{
			int num3 = list[target];
			num = this.RowRect(num3).Y - (float)this.rowGap / 2f;
		}
		return num;
	}

	private void RaiseChanged()
	{
		if (this.Changed != null)
		{
			this.Changed(this, EventArgs.Empty);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		graphics.SmoothingMode = SmoothingMode.AntiAlias;
		if (this.editIndex >= 0)
		{
			this.PositionEditor();
		}
		using (SolidBrush solidBrush = new SolidBrush(this.T.Bg))
		{
			graphics.FillRectangle(solidBrush, base.ClientRectangle);
		}
		if (this.items.Count == 0)
		{
			this.DrawEmptyState(graphics);
		}
		else
		{
			for (int i = 0; i < this.items.Count; i++)
			{
				RectangleF rectangleF = this.RowRect(i);
				if (rectangleF.Bottom >= (float)(-(float)this.rowHeight) && rectangleF.Y <= (float)(base.Height + this.rowHeight))
				{
					if (this.dragging && i == this.dragIndex)
					{
						RectangleF rectangleF2 = new RectangleF(rectangleF.X + 1f, rectangleF.Y + 1f, rectangleF.Width - 2f, rectangleF.Height - 2f);
						using (Pen pen = new Pen(Ui.Alpha(this.T.Border, 210), 1f))
						{
							pen.DashStyle = DashStyle.Dash;
							Ui.DrawRound(graphics, pen, rectangleF2, (float)Ui.Px(10f));
						}
					}
					else
					{
						this.DrawRow(graphics, i, rectangleF, false);
					}
				}
			}
		}
		if (this.dragging)
		{
			if (this.dropIndex >= 0)
			{
				float num = this.DropLineY(this.dropIndex);
				float num2 = (float)Ui.Px(12f);
				float num3 = Math.Max(num2 + (float)Ui.Px(20f), (float)(this.ContentWidth - Ui.Px(12f)));
				using (Pen pen2 = new Pen(this.T.Accent, Math.Max(1.5f, 1.7f * Ui.Scale)))
				{
					pen2.StartCap = LineCap.Round;
					pen2.EndCap = LineCap.Round;
					graphics.DrawLine(pen2, num2, num, num3, num);
				}
				using (SolidBrush solidBrush2 = new SolidBrush(this.T.Accent))
				{
					float num4 = (float)Ui.Px(5f);
					graphics.FillEllipse(solidBrush2, num2 - num4 / 2f, num - num4 / 2f, num4, num4);
					graphics.FillEllipse(solidBrush2, num3 - num4 / 2f, num - num4 / 2f, num4, num4);
				}
			}
			if (this.dragIndex >= 0 && this.dragIndex < this.items.Count)
			{
				RectangleF rectangleF3 = this.RowRect(this.dragIndex);
				rectangleF3.Y = this.dragY;
				using (SolidBrush solidBrush3 = new SolidBrush(Color.FromArgb(75, 0, 0, 0)))
				{
					RectangleF rectangleF4 = rectangleF3;
					rectangleF4.Offset((float)Ui.Px(1f), (float)Ui.Px(4f));
					Ui.FillRound(graphics, solidBrush3, rectangleF4, (float)Ui.Px(10f));
				}
				this.DrawRow(graphics, this.dragIndex, rectangleF3, true);
			}
		}
		this.DrawScrollbar(graphics);
		base.OnPaint(e);
	}

	private void DrawRow(Graphics g, int index, RectangleF row, bool ghost)
	{
		TodoItem todoItem = this.items[index];
		bool flag = !ghost && index == this.hotIndex;
		Color color = (flag ? this.T.RowHover : this.T.Row);
		if (ghost)
		{
			color = this.T.AccentSoft;
		}
		if (todoItem.Done && !ghost)
		{
			color = (flag ? this.T.RowHover : Ui.Mix(this.T.Row, this.T.Bg, 0.16f));
		}
		using (SolidBrush solidBrush = new SolidBrush(color))
		{
			Ui.FillRound(g, solidBrush, row, (float)Ui.Px(10f));
		}
		if (ghost)
		{
			using (Pen pen = new Pen(Ui.Mix(this.T.Accent, this.T.Bg, 0.18f), 1.2f))
			{
				Ui.DrawRound(g, pen, row, (float)Ui.Px(10f));
			}
		}
		if (this.allowReorder)
		{
			Color color2 = (ghost ? this.T.Muted : Ui.Mix(this.T.Row, this.T.Muted, 0.42f));
			using (SolidBrush solidBrush = new SolidBrush(color2))
			{
				float num = Math.Max(1.5f, 1.7f * Ui.Scale);
				float num2 = row.X + (float)Ui.Px(14f);
				float num3 = row.Y + row.Height / 2f - (float)Ui.Px(6f);
				for (int i = 0; i < 2; i++)
				{
					for (int j = 0; j < 3; j++)
					{
						g.FillEllipse(solidBrush, num2 + (float)(i * Ui.Px(4f)) - num / 2f, num3 + (float)(j * Ui.Px(6f)) - num / 2f, num, num);
					}
				}
			}
		}
		RectangleF rectangleF = this.CheckRect(index);
		bool flag2 = flag && this.hotPart == 1 && !ghost;
		if (todoItem.Done)
		{
			using (SolidBrush solidBrush2 = new SolidBrush(ghost ? this.T.Accent : this.T.Accent))
			{
				Ui.FillRound(g, solidBrush2, rectangleF, (float)Ui.Px(5f));
			}
			Color color3 = Ui.Mix(this.T.Bg, Color.White, 0.88f);
			using (Pen pen2 = new Pen(color3, Math.Max(1.8f, 2f * Ui.Scale)))
			{
				pen2.StartCap = LineCap.Round;
				pen2.EndCap = LineCap.Round;
				float x = rectangleF.X;
				float y = rectangleF.Y;
				g.DrawLine(pen2, x + (float)Ui.Px(4.2f), y + (float)Ui.Px(9.2f), x + (float)Ui.Px(7.5f), y + (float)Ui.Px(12.4f));
				g.DrawLine(pen2, x + (float)Ui.Px(7.5f), y + (float)Ui.Px(12.4f), x + (float)Ui.Px(13.6f), y + (float)Ui.Px(5.4f));
			}
		}
		else
		{
			Color color4 = (flag2 ? this.T.Accent : this.T.CheckBorder);
			using (Pen pen2 = new Pen(color4, Math.Max(1.2f, 1.3f * Ui.Scale)))
			{
				Ui.DrawRound(g, pen2, rectangleF, (float)Ui.Px(5f));
			}
		}
		Font font = (todoItem.Done ? WidgetFonts.RowDone : WidgetFonts.Row);
		Color color5 = (todoItem.Done ? Ui.Mix(this.T.Row, this.T.Muted, 0.82f) : this.T.Text);
		if (ghost)
		{
			color5 = this.T.Text;
		}
		int num4 = (int)Math.Round((double)(rectangleF.Right + (float)Ui.Px(10f)));
		int num5 = (int)Math.Round((double)(row.Right - (float)Ui.Px(38f)));
		int num6 = Math.Max(Ui.Px(10f), num5 - num4);
		Rectangle rectangle;
		if (this.showDate)
		{
			rectangle = new Rectangle(num4, (int)Math.Round((double)(row.Y + (float)Ui.Px(6f))), num6, Ui.Px(24f));
		}
		else
		{
			rectangle = new Rectangle(num4, (int)Math.Round((double)(row.Y + (float)Ui.Px(6f))), num6, (int)Math.Round((double)(row.Height - (float)Ui.Px(12f))));
		}
		TextRenderer.DrawText(g, todoItem.Text, font, rectangle, color5, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
		if (this.showDate)
		{
			string text = "——";
			string text2 = todoItem.Added.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
			Rectangle rectangle2 = new Rectangle(num4, (int)Math.Round((double)(row.Y + (float)Ui.Px(31f))), num6, Ui.Px(17f));
			Color color6 = (todoItem.Done ? Ui.Mix(color, this.T.Muted, 0.52f) : Ui.Mix(color, this.T.Muted, 0.64f));
			TextFormatFlags textFormatFlags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;
			Size size = TextRenderer.MeasureText(g, text, WidgetFonts.Date, new Size(1000, 100), TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
			TextRenderer.DrawText(g, text, WidgetFonts.Date, rectangle2, color6, textFormatFlags);
			Rectangle rectangle3 = new Rectangle(rectangle2.X + size.Width, rectangle2.Y, Math.Max(0, rectangle2.Width - size.Width), rectangle2.Height);
			TextRenderer.DrawText(g, text2, WidgetFonts.DateItalic, rectangle3, color6, textFormatFlags);
		}
		if (!ghost)
		{
			RectangleF rectangleF2 = this.DeleteRect(index);
			Color color7 = ((flag && this.hotPart == 2) ? this.T.Danger : Ui.Mix(color, this.T.Muted, 0.74f));
			float num7 = rectangleF2.X + rectangleF2.Width / 2f;
			float num8 = rectangleF2.Y + rectangleF2.Height / 2f;
			float num9 = (float)Ui.Px(3.8f);
			using (Pen pen2 = new Pen(color7, Math.Max(1.3f, 1.4f * Ui.Scale)))
			{
				pen2.StartCap = LineCap.Round;
				pen2.EndCap = LineCap.Round;
				g.DrawLine(pen2, num7 - num9, num8 - num9, num7 + num9, num8 + num9);
				g.DrawLine(pen2, num7 + num9, num8 - num9, num7 - num9, num8 + num9);
			}
		}
	}

	private void DrawEmptyState(Graphics g)
	{
		float num = (float)Ui.Px(42f);
		float num2 = (float)this.ContentWidth / 2f;
		float num3 = (float)base.Height / 2f - (float)Ui.Px(12f);
		RectangleF rectangleF = new RectangleF(num2 - num / 2f, num3 - num - (float)Ui.Px(6f), num, num);
		using (SolidBrush solidBrush = new SolidBrush(this.T.Surface))
		{
			g.FillEllipse(solidBrush, rectangleF);
		}
		using (Pen pen = new Pen(this.T.Border, 1f))
		{
			g.DrawEllipse(pen, rectangleF);
		}
		Color color = Ui.Mix(this.T.Surface, this.T.Accent, 0.9f);
		using (Pen pen2 = new Pen(color, Math.Max(1.8f, 2f * Ui.Scale)))
		{
			pen2.StartCap = LineCap.Round;
			pen2.EndCap = LineCap.Round;
			float x = rectangleF.X;
			float y = rectangleF.Y;
			g.DrawLine(pen2, x + rectangleF.Width * 0.29f, y + rectangleF.Height * 0.53f, x + rectangleF.Width * 0.45f, y + rectangleF.Height * 0.68f);
			g.DrawLine(pen2, x + rectangleF.Width * 0.45f, y + rectangleF.Height * 0.68f, x + rectangleF.Width * 0.72f, y + rectangleF.Height * 0.34f);
		}
		if (this.emptyTitle.Length > 0)
		{
			int num4 = this.ContentWidth;
			TextRenderer.DrawText(g, this.emptyTitle, WidgetFonts.Empty, new Rectangle(0, (int)Math.Round((double)(num3 + (float)Ui.Px(2f))), num4, Ui.Px(22f)), this.T.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		}
		if (this.emptyHint.Length > 0)
		{
			int num4 = this.ContentWidth;
			TextRenderer.DrawText(g, this.emptyHint, WidgetFonts.EmptyHint, new Rectangle(0, (int)Math.Round((double)(num3 + (float)Ui.Px(25f))), num4, Ui.Px(19f)), this.T.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
		}
	}

	private void DrawScrollbar(Graphics g)
	{
		if (this.allowScroll && this.MaxScroll > 0f)
		{
			RectangleF rectangleF = new RectangleF((float)(base.Width - Ui.Px(6f)), 0f, (float)Ui.Px(3f), (float)base.Height);
			using (SolidBrush solidBrush = new SolidBrush(Ui.Alpha(this.T.Muted, 28)))
			{
				Ui.FillRound(g, solidBrush, rectangleF, rectangleF.Width / 2f);
			}
			RectangleF rectangleF2 = this.ScrollThumbRect();
			Color color = ((this.scrollHot || this.scrollDragging) ? Ui.Mix(this.T.Muted, this.T.Accent, 0.42f) : Ui.Mix(this.T.Bg, this.T.Muted, 0.46f));
			using (SolidBrush solidBrush = new SolidBrush(color))
			{
				Ui.FillRound(g, solidBrush, rectangleF2, rectangleF2.Width / 2f);
			}
		}
	}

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

	private int hotPart = 0;

	private int pressedIndex = -1;

	private int pressedPart = 0;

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
}
