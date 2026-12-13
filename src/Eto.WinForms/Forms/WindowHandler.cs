using Eto.WinForms.Forms;
using Eto.WinForms.Drawing;

namespace Eto.WinForms.Forms
{
	public interface IWindowHandler
	{
		swf.ToolTip ToolTips { get; }

		swf.IWin32Window Win32Window { get; }

		/// <summary>
		/// Raises Closing on the window and the windows it owns because its owner is closing, which can't be cancelled.
		/// </summary>
#if NET
		void RaiseClosingFromOwner() { }
#else
		void RaiseClosingFromOwner();
#endif
	}

	public class WindowHandler : Window.IWindowHandler
	{
		internal static readonly object MovableByWindowBackground_Key = new object();
		internal static readonly object IsClosing_Key = new object();
		internal static readonly object MonitorKeys_Key = new object();
		internal static readonly object KeyMonitor_Key = new object();
		internal static readonly object Closeable_Key = new object();

		public Window FromPoint(PointF point)
		{
			var screenPoint = point.LogicalToScreen();
			var windowHandle = Win32.WindowFromPoint(new Win32.POINT(screenPoint.X, screenPoint.Y));
			if (windowHandle == IntPtr.Zero)
				return null;
			windowHandle = Win32.GetAncestor(windowHandle, Win32.GA.GA_ROOT);
			
			foreach (var window in Application.Instance.Windows)
			{
				if (window.NativeHandle == windowHandle)
				{
					return window;
				}
			}
			return null;
		}
	}

	public abstract class WindowHandler<TControl, TWidget, TCallback> : WindowsPanel<TControl, TWidget, TCallback>, Window.IHandler, IWindowHandler, Win32.KeyMonitor.ITarget
		where TControl : swf.Form
		where TWidget : Window
		where TCallback : Window.ICallback
	{
		MenuBar menu;
		Icon icon;
		Eto.Forms.ToolBar toolBar;
		swf.Panel menuHolder;
		swf.Panel content;
		swf.Panel toolbarHolder;
		readonly swf.ToolTip tooltips = new swf.ToolTip();
		bool resizable;
		bool clientWidthSet;
		bool clientHeightSet;

		public bool ShowShellDropForWindow
		{
			get => AllowDrop;
			set => AllowDrop = value;
		}

		public virtual bool IsAttached => false;
		public override swf.Control ContainerContentControl
		{
			get { return content; }
		}

		public swf.ToolTip ToolTips
		{
			get { return tooltips; }
		}

		public swf.IWin32Window Win32Window
		{
			get { return Control; }
		}

		public override Size ClientSize
		{
			get
			{
				return (Widget.Loaded ? content.Size : content.MinimumSize).ToEto();
			}
			set
			{
				if (Widget.Loaded)
				{
					var size = DeviceUnitsToLogical(Control.Size - content.Size);
					Control.Size = LogicalToDeviceUnits(new Size(value.Width + size.Width, value.Height + size.Height));
				}
				else
				{
					content.MinimumSize = content.MaximumSize = LogicalToDeviceUnits(value);
				}
				clientWidthSet = value.Width != -1;
				clientHeightSet = value.Height != -1;
			}
		}

		public bool MovableByWindowBackground
		{
			get => Widget.Properties.Get<bool>(WindowHandler.MovableByWindowBackground_Key);
			set
			{
				if (Widget.Properties.TrySet(WindowHandler.MovableByWindowBackground_Key, value))
				{
					if (value)
						Widget.MouseDown += Content_MouseDown;
					else
						Widget.MouseDown -= Content_MouseDown;
				}
			}
		}

		private void Content_MouseDown(object sender, MouseEventArgs e)
		{
			if (e.Buttons == MouseButtons.Primary)
			{
				Win32.ReleaseCapture();
				Win32.SendMessage(Control.Handle, Win32.WM.NCLBUTTONDOWN, (IntPtr)Win32.HT.CAPTION, IntPtr.Zero);
				e.Handled = true;
			}
		}

		public override Size GetPreferredSize(Size availableSize, bool useCache)
		{
			// the native size includes the window decorations, menu and toolbar
			var size = base.GetPreferredSize(availableSize, useCache);
			var nativeSize = GetNativePreferredSize(availableSize);
			var userSize = UserPreferredSize;
			if (userSize.Width < 0)
				size.Width = Math.Max(size.Width, nativeSize.Width);
			if (userSize.Height < 0)
				size.Height = Math.Max(size.Height, nativeSize.Height);
			return size;
		}

		protected override bool SetMinimumSize(Size size)
		{
			var sdsize = LogicalToDeviceUnits(Size.Max(size, MinimumSize));
			if (Control.MinimumSize != sdsize)
			{
				Control.MinimumSize = sdsize;
				return true;
			}
			return false;
		}

		protected override void Initialize()
		{
			// must be before any WindowStateChanged handler so the state is correct when it is raised
			Control.Resize += Control_ResizeFullScreen;

			if (IsAttached)
				return;

			// show shell drop images for the entire window
			ShowShellDropForWindow = true;

			Control.KeyPreview = !ApplicationHandler.BubbleKeyEvents;
			Control.FormBorderStyle = DefaultWindowStyle;
			resizable = Control.FormBorderStyle.IsResizable();
			content = new ContentPanel(this)
			{
				AutoSize = true,
				AutoSizeMode = swf.AutoSizeMode.GrowAndShrink,
				Dock = swf.DockStyle.Fill
			};
			Control.Controls.Add(content);

			toolbarHolder = new swf.Panel
			{
				Dock = swf.DockStyle.Top,
				AutoSizeMode = swf.AutoSizeMode.GrowAndShrink,
				AutoSize = true
			};
			Control.Controls.Add(toolbarHolder);

			menuHolder = new swf.Panel
			{
				AutoSizeMode = swf.AutoSizeMode.GrowAndShrink,
				AutoSize = true,
				Dock = swf.DockStyle.Top
			};
			Control.Controls.Add(menuHolder);

			Control.Load += Control_Load;
			Control.Size = sd.Size.Empty;

			base.Initialize();
		}

		/// <summary>
		/// Holds the window's content, sizing to it the way Eto measures it.
		/// </summary>
		/// <remarks>
		/// WinForms only measures a docked child that auto sizes, which a control with a size set by the user doesn't.
		/// </remarks>
		protected class ContentPanel : swf.Panel
		{
			readonly WindowHandler<TControl, TWidget, TCallback> handler;

			readonly swf.Layout.LayoutEngine contentLayout = new WindowsControl.ContentLayoutEngine();

			public ContentPanel(WindowHandler<TControl, TWidget, TCallback> handler) => this.handler = handler;

			public override swf.Layout.LayoutEngine LayoutEngine => handler?.ContainerContentControl == this ? contentLayout : base.LayoutEngine;

			public override sd.Size GetPreferredSize(sd.Size proposedSize)
			{
				var size = (handler.ContainerContentControl == this ? handler.GetContentPreferredSize() : null) ?? base.GetPreferredSize(proposedSize);
				if (MaximumSize.Width > 0)
					size.Width = Math.Min(size.Width, MaximumSize.Width);
				if (MaximumSize.Height > 0)
					size.Height = Math.Min(size.Height, MaximumSize.Height);
				return new sd.Size(Math.Max(size.Width, MinimumSize.Width), Math.Max(size.Height, MinimumSize.Height));
			}
		}

		sd.Size? GetContentPreferredSize()
		{
			var contentHandler = Widget?.Content.GetWindowsHandler();
			if (contentHandler == null || content == null)
				return null;
			var padding = ContainerContentControl.Padding.Size;
			// a width set by the user is kept, so measure the content to fit it, e.g. so labels wrap
			var width = GetClientWidthSet();
			var available = Size.Empty;
			if (width != null)
				available.Width = Math.Max(1, DeviceUnitsToLogical(width.Value - padding.Width));
			var size = LogicalToDeviceUnits(contentHandler.GetPreferredSize(available)) + padding;
			if (width != null)
				size.Width = width.Value;
			return size;
		}

		int? GetClientWidthSet()
		{
			if (!clientWidthSet)
				return null;
			// a client size set before loading is held by our minimum and maximum size
			if (content.MaximumSize.Width > 0)
				return content.MaximumSize.Width;
			// until loaded it can be held to the minimum size of a border it no longer has, see Control_Load
			var userWidth = UserPreferredSize.Width;
			if (!Widget.Loaded && userWidth >= 0)
				return LogicalToDeviceUnits(userWidth) - (Control.Width - Control.ClientSize.Width);
			return Control.ClientSize.Width;
		}

		void Control_Load(object sender, EventArgs e)
		{
			// ensure we auto size to the content
			if ((!clientWidthSet || !clientHeightSet) /*&& Control.AutoSize*/ && contentSize != null)
			{
				var sz = contentSize.Value; // Content.GetPreferredSize().ToSD();
				var min = new Size();
				if (!clientWidthSet)
					min.Width = sz.Width;
				if (!clientHeightSet)
					min.Height = sz.Height;
				ContainerContentControl.MinimumSize = LogicalToDeviceUnits(min);
			}
			// turn off auto sizing so user can then resize the forms
			// windows holds a window to the minimum size of one with a border when it's sized or created, even when
			// it no longer has one, and auto sizing only grows, so apply the size it should be now
			var size = Control.Size;
			var autoSize = Control.AutoSize ? Control.PreferredSize : size;
			var userSize = UserPreferredSize;
			size.Width = userSize.Width >= 0 ? LogicalToDeviceUnits(userSize.Width) : autoSize.Width;
			size.Height = userSize.Height >= 0 ? LogicalToDeviceUnits(userSize.Height) : autoSize.Height;
			Control.AutoSize = false;
			Control.Size = size;
			content.MinimumSize = content.MaximumSize = sd.Size.Empty;
			ContainerContentControl.MinimumSize = sd.Size.Empty;

			Callback.OnLoadComplete(Widget, EventArgs.Empty);
		}

		public override Size Size
		{
			get
			{
				return base.Size;
			}
			set
			{
				base.Size = value;
				clientWidthSet = value.Width != -1;
				clientHeightSet = value.Height != -1;
			}
		}

		public override void OnLoadComplete(EventArgs e)
		{
			if (IsAttached)
				return;
			base.OnLoadComplete(e);

			if ((!clientWidthSet || !clientHeightSet))// && Control.AutoSize)
			{
				var availableSize = ClientSize;
				if (!clientWidthSet)
					availableSize.Width = 0;
				if (!clientHeightSet)
					availableSize.Height = 0;
				contentSize = Size.Ceiling(Content?.GetPreferredSize(availableSize) ?? Size.Empty);
			}
		}
		Size? contentSize;

		protected override void SetContent(Control control, swf.Control contentControl)
		{
			contentControl.Dock = swf.DockStyle.Fill;
			ContainerContentControl.Controls.Add(contentControl);
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case Window.ClosedEvent:
					Control.FormClosed += (sender, e) => Callback.OnClosed(Widget, EventArgs.Empty);
					break;
				case Window.ClosingEvent:
					Control.FormClosing += Control_FormClosing;
					break;
				case Eto.Forms.Control.ShownEvent:
					Control.Shown += delegate
					{
						Callback.OnShown(Widget, EventArgs.Empty);
					};
					break;
				case Eto.Forms.Control.GotFocusEvent:
					Control.Activated += delegate
					{
						Callback.OnGotFocus(Widget, EventArgs.Empty);
					};
					break;
				case Eto.Forms.Control.LostFocusEvent:
					// Closing and disposing a window in the same turn queues this after the dispose, so skip it then.
					Control.Deactivate += (sender, e) => Application.Instance.AsyncInvoke(() =>
					{
						if (!Widget.IsDisposed)
							Callback.OnLostFocus(Widget, EventArgs.Empty);
					});
					break;
				case Window.WindowStateChangedEvent:
					var oldState = Control.WindowState;
					Control.Resize += (sender, e) =>
					{
						if (Control.WindowState != oldState)
						{
							oldState = Control.WindowState;
							if (!changingFullScreen)
								Callback.OnWindowStateChanged(Widget, EventArgs.Empty);
							if (!Closeable)
								SetSystemMenu();
						}
					};
					break;
				case Window.LocationChangedEvent:
					Control.LocationChanged += (sender, e) => Callback.OnLocationChanged(Widget, EventArgs.Empty);
					break;
				case Window.PreviewKeyDownEvent:
				case Window.PreviewKeyUpEvent:
					AttachKeyMonitor();
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		bool MonitorKeys
		{
			get => Widget.Properties.Get<bool>(WindowHandler.MonitorKeys_Key);
			set => Widget.Properties.Set(WindowHandler.MonitorKeys_Key, value);
		}

		IDisposable KeyMonitor
		{
			get => Widget.Properties.Get<IDisposable>(WindowHandler.KeyMonitor_Key);
			set => Widget.Properties.Set(WindowHandler.KeyMonitor_Key, value);
		}

		/// <summary>
		/// Both preview key events share a single registration, since the underlying hook reports key
		/// down and key up together. Raising a callback nobody subscribed to is harmless.
		/// </summary>
		/// <remarks>
		/// The registration goes in a process wide list, so it is deferred until the window is loaded
		/// and dropped again when it unloads. A window that is never shown never registers, and one
		/// that is closed lets go without waiting for a Dispose that may never come.
		/// </remarks>
		void AttachKeyMonitor()
		{
			MonitorKeys = true;
			if (Widget.Loaded)
				RegisterKeyMonitor();
		}

		void RegisterKeyMonitor()
		{
			if (KeyMonitor == null)
				KeyMonitor = Win32.KeyMonitor.Register(this);
		}

		IntPtr Win32.KeyMonitor.ITarget.KeyMonitorHandle => Control.IsHandleCreated ? Control.Handle : IntPtr.Zero;

		void Win32.KeyMonitor.ITarget.OnKeyMonitorKey(int virtualKey, bool isKeyDown)
		{
			var key = ((swf.Keys)virtualKey).ToEto();
			if (isKeyDown)
				Callback.OnPreviewKeyDown(Widget, new KeyMonitorEventArgs(key, KeyEventType.KeyDown));
			else
				Callback.OnPreviewKeyUp(Widget, new KeyMonitorEventArgs(key, KeyEventType.KeyUp));
		}

		void DetachKeyMonitor()
		{
			var monitor = KeyMonitor;
			if (monitor == null)
				return;
			monitor.Dispose();
			KeyMonitor = null;
		}

		public override bool DetachEvent(string id)
		{
			switch (id)
			{
				case Window.PreviewKeyDownEvent:
				case Window.PreviewKeyUpEvent:
					// one registration serves both, so only give it up when neither is still wanted
					var other = id == Window.PreviewKeyDownEvent ? Window.PreviewKeyUpEvent : Window.PreviewKeyDownEvent;
					if (!IsEventHandled(other))
					{
						MonitorKeys = false;
						DetachKeyMonitor();
					}
					return true;
				default:
					return base.DetachEvent(id);
			}
		}

		public override void OnLoad(EventArgs e)
		{
			base.OnLoad(e);
			if (MonitorKeys)
				RegisterKeyMonitor();
		}

		public override void OnUnLoad(EventArgs e)
		{
			base.OnUnLoad(e);
			DetachKeyMonitor();
		}

		protected override void Dispose(bool disposing)
		{
			// disposing a form doesn't raise FormClosed, so unload like other platforms; it can't be cancelled so skip Closing
			if (disposing && Widget.Loaded)
				Callback.OnClosed(Widget, EventArgs.Empty);
			DetachKeyMonitor();
			base.Dispose(disposing);
		}

		bool IsClosing
		{
			get => Widget.Properties.Get<bool>(WindowHandler.IsClosing_Key);
			set => Widget.Properties.Set(WindowHandler.IsClosing_Key, value);
		}

		private void Control_FormClosing(object sender, swf.FormClosingEventArgs e)
		{
			// WinForms asks owned forms before their owner and lets them cancel it, but one that hides itself instead of
			// closing would then keep its owner open for good, so they are told once their owner is certain to close
			if (e.CloseReason == swf.CloseReason.FormOwnerClosing)
				return;

			IsClosing = true;
			var args = new CancelEventArgs(e.Cancel);
			Callback.OnClosing(Widget, args);

			// Application.QuitMode handles everything else, but the OS can end the session without asking us
			if (!args.Cancel && e.CloseReason == swf.CloseReason.WindowsShutDown)
			{
				var app = ((ApplicationHandler)Application.Instance.Handler);
				app.Callback.OnTerminating(app.Widget, args);
			}

			e.Cancel = args.Cancel;
			IsClosing = !e.Cancel;
			
			if (!e.Cancel)
			{
				RaiseOwnedClosing();
				InternalClosing();
			}
		}

		void RaiseOwnedClosing()
		{
			var owned = Application.Instance.Windows
				.Where(r => ReferenceEquals(r.Owner, Widget) && r.Loaded)
				.Select(r => r.Handler)
				.OfType<IWindowHandler>()
				.Reverse()
				.ToList();
			foreach (var window in owned)
				window.RaiseClosingFromOwner();
		}

		void IWindowHandler.RaiseClosingFromOwner()
		{
			Callback.OnClosing(Widget, new CancelEventArgs());
			RaiseOwnedClosing();
		}

		internal virtual void InternalClosing()
		{
		}

		public MenuBar Menu
		{
			get
			{
				return menu;
			}
			set
			{
				menuHolder.SuspendLayout();
				if (menu != null)
					menuHolder.Controls.Remove((swf.MenuStrip)menu.ControlObject);

				if (value == null)
				{
					Control.MainMenuStrip = null;
				}
				else
				{
					var c = (swf.MenuStrip)value.ControlObject;
					c.Dock = swf.DockStyle.Top;
					menuHolder.Controls.Add(c);
					Control.MainMenuStrip = c;
				}
				menuHolder.ResumeLayout();
				menu = value;
			}
		}

		protected virtual swf.FormBorderStyle DefaultWindowStyle
		{
			get { return swf.FormBorderStyle.Fixed3D; }
		}

		public virtual bool Resizable
		{
			get { return resizable; }
			set
			{
				if (value != resizable)
				{
					// applied when leaving full screen
					if (fullScreenWindowStyle == null)
						Control.FormBorderStyle = Control.FormBorderStyle.ToEto().ToSWF(value, DefaultWindowStyle);
					resizable = value;
				}
			}
		}

		public virtual bool Maximizable
		{
			get => Control.MaximizeBox;
			set
			{
				if (Maximizable != value)
				{
					Control.MaximizeBox = value;
					SetSystemMenu();
				}
			}
		}

		public virtual bool Minimizable
		{
			get => Control.MinimizeBox;
			set
			{
				if (Minimizable != value)
				{
					Control.MinimizeBox = value;
					SetSystemMenu();
				}
			}
		}

		public virtual bool Closeable
		{
			get => Widget.Properties.Get<bool>(WindowHandler.Closeable_Key, true);
			set
			{
				if (Widget.Properties.TrySet(WindowHandler.Closeable_Key, value, true))
				{
					// when the window is maximized/minimized the state of the close button is lost.
					HandleEvent(Window.WindowStateChangedEvent);
					SetSystemMenu();
				}
			}
		}

		bool closeableHooked;

		void SetSystemMenu()
		{
			var useSystemMenu = Closeable || Minimizable || Maximizable;
			Control.ControlBox = useSystemMenu;

			// a new handle gets a fresh system menu
			if (!Closeable && !closeableHooked)
			{
				closeableHooked = true;
				Control.HandleCreated += (sender, e) => SetCloseMenuItem();
			}

			// creating the handle here would keep a window that's never shown alive
			if (Control.IsHandleCreated)
				SetCloseMenuItem();
		}

		void SetCloseMenuItem()
		{
			var sysMenu = Win32.GetSystemMenu(Control.Handle, false);
			if (sysMenu != IntPtr.Zero)
			{
				var closeFlags = Closeable ? Win32.MF.BYCOMMAND : Win32.MF.GRAYED;
				Win32.EnableMenuItem(sysMenu, Win32.SC.CLOSE, closeFlags);
			}
		}

		public virtual bool ShowInTaskbar
		{
			get { return Control.ShowInTaskbar; }
			set { Control.ShowInTaskbar = value; }
		}

		bool? showShadow;

		// windows can't drop the shadow from a bordered window, only add one to a borderless window
		public bool ShowShadow
		{
			get => showShadow ?? WindowStyle != WindowStyle.None;
			set
			{
				showShadow = value;
				if (Control is EtoFormBase form)
					form.DropShadow = value;
			}
		}

		public virtual bool Topmost
		{
			get { return Control.TopMost; }
			set { Control.TopMost = value; }
		}

		public Eto.Forms.ToolBar ToolBar
		{
			get => toolBar;
			set
			{
				toolbarHolder.SuspendLayout();
				if (toolBar != null)
					toolbarHolder.Controls.Remove((swf.Control)toolBar.ControlObject);
				toolBar = value;
				if (toolBar != null)
				{
					var c = ((swf.Control)toolBar.ControlObject);
					c.Dock = swf.DockStyle.Top;
					toolbarHolder.Controls.Add(c);
				}
				toolbarHolder.ResumeLayout();
			}
		}

		public void Close()
		{
			if (!IsClosing)
				Control.Close();
		}

		public Icon Icon
		{
			get => icon;
			set
			{
				icon = value;
				Control.Icon = ((IWindowsIconSource)icon.Handler).GetIcon();
				if (!Control.ShowIcon)
				{
					// For dialogs we don't show an icon by default and need to enable it here
					Control.ShowIcon = true;
				}
			}
		}

		public string Title
		{
			get => Control.Text;
			set => Control.Text = value;
		}

		public new Point Location
		{
			get => Control.DeviceUnitsToLogical(Control.Location);
			set
			{
				Control.Location = Control.LogicalToDeviceUnits(value);
				Control.StartPosition = swf.FormStartPosition.Manual;
			}
		}

		public Rectangle Bounds
		{
			get => new Rectangle(Location, Size);
			set
			{
				// Form.Bounds sets the location and size in a single operation.
				UserPreferredSize = value.Size;
				Control.Bounds = new sd.Rectangle(LogicalToDeviceUnits(value.Location), LogicalToDeviceUnits(value.Size));
				Control.StartPosition = swf.FormStartPosition.Manual;
				clientWidthSet = value.Width != -1;
				clientHeightSet = value.Height != -1;
			}
		}

		public virtual WindowState WindowState
		{
			get
			{
				switch (Control.WindowState)
				{
					case swf.FormWindowState.Maximized:
						return fullScreenWindowStyle != null ? WindowState.FullScreen : WindowState.Maximized;
					case swf.FormWindowState.Minimized:
						return WindowState.Minimized;
					case swf.FormWindowState.Normal:
						return WindowState.Normal;
					default:
						throw new NotSupportedException();
				}
			}
			set
			{
				switch (value)
				{
					case WindowState.FullScreen:
						EnterFullScreen();
						break;
					case WindowState.Maximized:
						if (!ExitFullScreen(swf.FormWindowState.Maximized))
							Control.WindowState = swf.FormWindowState.Maximized;
						break;
					case WindowState.Minimized:
						// stays full screen so restoring the window returns to it
						Control.WindowState = swf.FormWindowState.Minimized;
						break;
					case WindowState.Normal:
						if (!ExitFullScreen(swf.FormWindowState.Normal))
							Control.WindowState = swf.FormWindowState.Normal;
						break;
					default:
						throw new NotSupportedException();
				}
			}
		}

		// the style to restore when leaving full screen, or null when not full screen
		WindowStyle? fullScreenWindowStyle;
		Rectangle fullScreenRestoreBounds;
		swf.FormWindowState fullScreenPreviousState;
		bool changingFullScreen;
		bool allowFullScreenToggle;

		public bool AllowFullScreenToggle
		{
			get => allowFullScreenToggle;
			set
			{
				if (allowFullScreenToggle == value)
					return;
				allowFullScreenToggle = value;
				if (value)
					Widget.KeyDown += Widget_KeyDownFullScreen;
				else
					Widget.KeyDown -= Widget_KeyDownFullScreen;
			}
		}

		void Widget_KeyDownFullScreen(object sender, KeyEventArgs e)
		{
			if (e.Handled || e.KeyData != Keys.F11)
				return;
			e.Handled = true;
			if (WindowState == WindowState.FullScreen)
				ExitFullScreen(fullScreenPreviousState);
			else
				EnterFullScreen();
		}

		void EnterFullScreen()
		{
			if (fullScreenWindowStyle != null)
			{
				if (Control.WindowState == swf.FormWindowState.Minimized)
					Control.WindowState = swf.FormWindowState.Maximized;
				return;
			}
			fullScreenPreviousState = Control.WindowState == swf.FormWindowState.Maximized ? swf.FormWindowState.Maximized : swf.FormWindowState.Normal;
			ChangeFullScreen(() =>
			{
				// a borderless window only covers the taskbar when it is maximized after removing the border
				Control.WindowState = swf.FormWindowState.Normal;
				fullScreenRestoreBounds = Widget.Bounds;
				fullScreenWindowStyle = WindowStyle;
				Control.FormBorderStyle = swf.FormBorderStyle.None;
				Control.WindowState = swf.FormWindowState.Maximized;
			});
		}

		bool ExitFullScreen(swf.FormWindowState state)
		{
			if (fullScreenWindowStyle == null)
				return false;
			ChangeFullScreen(() =>
			{
				Control.WindowState = swf.FormWindowState.Normal;
				RestoreFromFullScreen();
				Control.WindowState = state;
			});
			return true;
		}

		void RestoreFromFullScreen()
		{
			var style = fullScreenWindowStyle.Value;
			fullScreenWindowStyle = null;
			Control.FormBorderStyle = style.ToSWF(resizable, DefaultWindowStyle);
		}

		void ChangeFullScreen(Action action)
		{
			// raise a single state change rather than one for each step
			changingFullScreen = true;
			try
			{
				action();
			}
			finally
			{
				changingFullScreen = false;
			}
			Callback.OnWindowStateChanged(Widget, EventArgs.Empty);
		}

		void Control_ResizeFullScreen(object sender, EventArgs e)
		{
			// e.g. Win+Down un-maximizes the window, so it is no longer full screen
			if (!changingFullScreen && fullScreenWindowStyle != null && Control.WindowState == swf.FormWindowState.Normal)
				RestoreFromFullScreen();
		}

		public Rectangle RestoreBounds
		{
			get
			{
				if (fullScreenWindowStyle != null)
					return fullScreenRestoreBounds;
				if (WindowState == WindowState.Normal || Control.RestoreBounds.IsEmpty)
					return Widget.Bounds;
				return Control.RestoreBounds.ToEto();
			}
		}

		public double Opacity
		{
			get
			{
				return Control.AllowTransparency ? Control.Opacity : 1.0;
			}
			set
			{
				Control.AllowTransparency = Math.Abs(value - 1.0) > 0.01f;
				Control.Opacity = value;
			}
		}

		public WindowStyle WindowStyle
		{
			get { return fullScreenWindowStyle ?? Control.FormBorderStyle.ToEto(); }
			set
			{
				// applied when leaving full screen
				if (fullScreenWindowStyle != null)
					fullScreenWindowStyle = value;
				else
					Control.FormBorderStyle = value.ToSWF(resizable, DefaultWindowStyle);
			}
		}

		public virtual void BringToFront()
		{
			RestoreFromMinimized();

			var hWnd = NativeHandle;
			if (hWnd != IntPtr.Zero)
				Win32.SetWindowPos(hWnd, Win32.HWND_TOP, 0, 0, 0, 0, Win32.SWP.NOSIZE | Win32.SWP.NOMOVE | Win32.SWP.NOACTIVATE);
		}

		public void SendToBack() => Control.SendToBack();

		public override void Focus()
		{
			RestoreFromMinimized();

			base.Focus();
		}

		private void RestoreFromMinimized()
		{
			if (Control.WindowState == swf.FormWindowState.Minimized)
			{
				var placement = new Win32.WINDOWPLACEMENT();
				if (Win32.GetWindowPlacement(NativeHandle, ref placement) && placement.flags.HasFlag(Win32.WPF.RESTORETOMAXIMIZED))
					Control.WindowState = swf.FormWindowState.Maximized;
				else
					Control.WindowState = swf.FormWindowState.Normal;
			}
		}

		public virtual void SetOwner(Window owner)
		{
			Control.Owner = owner.ToSWF();
		}

		public Screen Screen => swf.Screen.FromControl(Control).ToEto();

		public override bool Visible
		{
			get { return Control.Visible; }
			set
			{
				//if (Visible != value)
				{
					Control.Visible = value;
				//	if (Widget.Loaded && value)
				//		Callback.OnShown(Widget, EventArgs.Empty);
				}
			}
		}

		public float LogicalPixelSize
		{
			get
			{
#if NET9_0_OR_GREATER
				return Control.DeviceDpi / 96f;
#else
				return 1f;
#endif
			}
		}

		public bool AutoSize
		{
			get => Control.AutoSize;
			set
			{
				// TODO: not quite working as intended yet on winforms, user can't resize after this is turned on..
				Control.AutoSizeMode = swf.AutoSizeMode.GrowAndShrink;
				Control.AutoSize = value;
			}
		}
	}
}
