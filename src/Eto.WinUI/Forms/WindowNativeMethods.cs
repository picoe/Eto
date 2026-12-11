using System.Runtime.InteropServices;

namespace Eto.WinUI.Forms;

static class WindowNativeMethods
{
	public const int GWLP_HWNDPARENT = -8;
	public const int GWL_STYLE = -16;
	public const int GWL_EXSTYLE = -20;
	public const int WS_EX_TOOLWINDOW = 0x00000080;
	public const int WS_EX_APPWINDOW = 0x00040000;
	public const int WS_EX_NOACTIVATE = 0x08000000;
	public const int WS_EX_LAYERED = 0x00080000;
	public const uint LWA_ALPHA = 0x2;
	public const int SW_SHOWNOACTIVATE = 4;
	public const int SW_SHOWNA = 8;

	[DllImport("user32.dll", SetLastError = true)]
	public static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

	[DllImport("user32.dll", SetLastError = true)]
	public static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool EnableWindow(IntPtr hWnd, [MarshalAs(UnmanagedType.Bool)] bool bEnable);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool IsWindowEnabled(IntPtr hWnd);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

	[DllImport("user32.dll")]
	public static extern IntPtr GetForegroundWindow();

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool SetForegroundWindow(IntPtr hWnd);

	[DllImport("user32.dll")]
	public static extern IntPtr GetFocus();

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool IsChild(IntPtr hWndParent, IntPtr hWnd);

	[DllImport("user32.dll")]
	public static extern uint GetDpiForWindow(IntPtr hWnd);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

	[DllImport("user32.dll")]
	public static extern short GetKeyState(int nVirtKey);

	[StructLayout(LayoutKind.Sequential)]
	public struct RECT
	{
		public int Left, Top, Right, Bottom;
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	public static extern IntPtr FindWindowEx(IntPtr hWndParent, IntPtr hWndChildAfter, string? lpszClass, string? lpszWindow);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

	public const int WM_GETMINMAXINFO = 0x0024;
	public const int WM_NCDESTROY = 0x0082;
	public const int WM_SETICON = 0x0080;
	public const int WM_DPICHANGED = 0x02E0;
	public const int ICON_SMALL = 0;
	public const int ICON_BIG = 1;
	public const int SM_CXICON = 11;
	public const int SM_CXSMICON = 49;

	[DllImport("user32.dll")]
	public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	public static extern int GetSystemMetricsForDpi(int nIndex, uint dpi);

	[StructLayout(LayoutKind.Sequential)]
	public struct POINT
	{
		public int X, Y;
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct MINMAXINFO
	{
		public POINT ptReserved;
		public POINT ptMaxSize;
		public POINT ptMaxPosition;
		public POINT ptMinTrackSize;
		public POINT ptMaxTrackSize;
	}

	public delegate IntPtr SubclassProc(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam, UIntPtr idSubclass, IntPtr refData);

	[DllImport("comctl32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool SetWindowSubclass(IntPtr hWnd, SubclassProc pfnSubclass, UIntPtr uIdSubclass, IntPtr dwRefData);

	[DllImport("comctl32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool RemoveWindowSubclass(IntPtr hWnd, SubclassProc pfnSubclass, UIntPtr uIdSubclass);

	[DllImport("comctl32.dll")]
	public static extern IntPtr DefSubclassProc(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	public const int DWMWA_NCRENDERING_POLICY = 2;
	public const int DWMWA_CLOAK = 13;
	public const int DWMWA_BORDER_COLOR = 34;
	public const int DWMNCRP_USEWINDOWSTYLE = 0;
	public const int DWMNCRP_ENABLED = 2;
	public const long WS_BORDER = 0x00800000;
	public const long WS_DLGFRAME = 0x00400000;
	public const long WS_THICKFRAME = 0x00040000;
	public const uint SWP_NOSIZE = 0x0001;
	public const uint SWP_NOMOVE = 0x0002;
	public const uint SWP_NOZORDER = 0x0004;
	public const uint SWP_NOACTIVATE = 0x0010;
	public const uint SWP_FRAMECHANGED = 0x0020;

	[StructLayout(LayoutKind.Sequential)]
	public struct MARGINS
	{
		public int Left, Right, Top, Bottom;
		public MARGINS(int all) => Left = Right = Top = Bottom = all;
	}

	[DllImport("dwmapi.dll")]
	public static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref MARGINS margins);

	[DllImport("user32.dll")]
	public static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);
	public const int DWMWA_COLOR_DEFAULT = unchecked((int)0xFFFFFFFF);
	public const int DWMWA_COLOR_NONE = unchecked((int)0xFFFFFFFE);

	[DllImport("dwmapi.dll")]
	public static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

	public static bool IsKeyDown(int virtualKey) => (GetKeyState(virtualKey) & 0x8000) != 0;

	[StructLayout(LayoutKind.Sequential)]
	struct DispatcherQueueOptions
	{
		public int dwSize;
		public int threadType;
		public int apartmentType;
	}

	[DllImport("CoreMessaging.dll")]
	static extern int CreateDispatcherQueueController(DispatcherQueueOptions options, out IntPtr dispatcherQueueController);

	static IntPtr s_systemDispatcherQueueController;
	static Windows.UI.Composition.Compositor? s_systemCompositor;

	/// <summary>Compositor for the system visuals behind a window, such as its backdrop.</summary>
	public static Windows.UI.Composition.Compositor SystemCompositor
	{
		get
		{
			if (s_systemCompositor != null)
				return s_systemCompositor;
			// the system compositor needs a system dispatcher queue, which WinUI's thread doesn't have
			if (Windows.System.DispatcherQueue.GetForCurrentThread() == null)
			{
				var options = new DispatcherQueueOptions
				{
					dwSize = Marshal.SizeOf<DispatcherQueueOptions>(),
					threadType = 2, // DQTYPE_THREAD_CURRENT
					apartmentType = 2 // DQTAT_COM_STA
				};
				CreateDispatcherQueueController(options, out s_systemDispatcherQueueController);
			}
			return s_systemCompositor = new Windows.UI.Composition.Compositor();
		}
	}

	public static bool IsKeyToggled(int virtualKey) => (GetKeyState(virtualKey) & 0x1) != 0;
}
