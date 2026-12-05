using Eto.GtkSharp.Drawing;
using Eto.GtkSharp.Forms;
using Eto.GtkSharp.Forms.Menu;

namespace Eto.GtkSharp.Forms
{
	public interface IGtkWindow
	{
		bool CloseWindow(Action<CancelEventArgs> closing = null);

		Gtk.Window Control { get; }

		Size UserPreferredSize { get; }

		Window.ICallback Callback { get; }
	}

	interface IGtkOwnedWindow
	{
		// raises Closing on the window and the windows it owns, returning false if any cancelled
		bool RaiseClosing();

		// closes the window and the windows it owns after their owner's Closing was not cancelled
		void CloseFromOwner();
	}

	public class GtkShrinkableVBox : Gtk.Box
	{
		public bool Resizable { get; set; }

		public GtkShrinkableVBox()
			: base(Gtk.Orientation.Vertical, 0)
		{
		}

		public GtkShrinkableVBox(Gtk.Widget child)
		{
			if (child != null)
				PackStart(child, true, true, 0);
		}

#if GTK3
		protected override void OnGetPreferredWidth(out int minimum_width, out int natural_width)
		{
			base.OnGetPreferredWidth(out minimum_width, out natural_width);
			if (Resizable)
				minimum_width = 0;
		}

		protected override void OnGetPreferredHeight(out int minimum_height, out int natural_height)
		{
			base.OnGetPreferredHeight(out minimum_height, out natural_height);

			if (Resizable)
				minimum_height = 0;
		}

#if GTKCORE
		protected override void OnGetPreferredHeightAndBaselineForWidth(int width, out int minimum_height, out int natural_height, out int minimum_baseline, out int natural_baseline)
		{
			base.OnGetPreferredHeightAndBaselineForWidth(width, out minimum_height, out natural_height, out minimum_baseline, out natural_baseline);
			if (Resizable)
				minimum_height = 0;
		}
#endif
#endif
	}

	static class GtkWindow
	{
		internal static readonly object MovableByWindowBackground_Key = new object();
		internal static readonly object DisableAutoSizeUpdate_Key = new object();
		internal static readonly object AutoSizePerformed_Key = new object();
		internal static readonly object AutoSize_Key = new object();
		internal static readonly object Minimizable_Key = new object();
		internal static readonly object Maximizable_Key = new object();
		internal static readonly object AllowFullScreenToggle_Key = new object();
		internal static readonly object ShowShadow_Key = new object();
	}

	public abstract class GtkWindow<TControl, TWidget, TCallback> : GtkPanel<TControl, TWidget, TCallback>, Window.IHandler, IGtkWindow, IGtkOwnedWindow
		where TControl : Gtk.Window
		where TWidget : Window
		where TCallback : Window.ICallback
	{
		Gtk.Box vbox;
		readonly Gtk.Box actionvbox;
		readonly Gtk.Box topToolbarBox;
		Gtk.Box menuBox;
		GtkShrinkableVBox containerBox;
		readonly Gtk.Box bottomToolbarBox;
		MenuBar menuBar;
		Icon icon;
		Eto.Forms.ToolBar toolBar;
		Gtk.AccelGroup accelGroup;
		Rectangle? restoreBounds;
		Point? currentLocation;
		Point? initialLocation;
		Size minimumSize;
		WindowState state;
		// Wayland has no minimized state, so GDK never reports that the window was minimized
		bool waylandMinimized;
		WindowStyle style;
		bool topmost;
		bool resizable;
		Size? clientSize;

		protected GtkWindow()
		{
			vbox = new Gtk.Box(Gtk.Orientation.Vertical, 0);
			actionvbox = new Gtk.Box(Gtk.Orientation.Vertical, 0);

			menuBox = new Gtk.Box(Gtk.Orientation.Horizontal, 0);
			topToolbarBox = new Gtk.Box(Gtk.Orientation.Vertical, 0);

			containerBox = new GtkShrinkableVBox();
			containerBox.Resizable = true;
			containerBox.Visible = true;

			bottomToolbarBox = new Gtk.Box(Gtk.Orientation.Vertical, 0);

			actionvbox.PackStart(menuBox, false, false, 0);
			actionvbox.PackStart(topToolbarBox, false, false, 0);
			vbox.PackStart(containerBox, true, true, 0);
			vbox.PackStart(bottomToolbarBox, false, false, 0);
		}

		protected override Color DefaultBackgroundColor
		{
			get { return Control.GetBackground(); }
		}

		protected override bool UseMinimumSizeRequested
		{
			get { return false; }
		}

		public override Size MinimumSize
		{
			get { return minimumSize; }
			set
			{
				minimumSize = value;
				SetMinMax(null);
			}
		}

		public override bool HasFocus => Control.HasToplevelFocus;

		public Gtk.Widget WindowContentControl
		{
			get { return vbox; }
		}

		public Gtk.Widget WindowActionControl
		{
			get { return actionvbox; }
		}

		public override Gtk.Widget ContainerContentControl
		{
			get { return containerBox; }
		}

		public bool Resizable
		{
			get { return resizable; }
			set
			{
				containerBox.Resizable = value;
				resizable = value;
#if GTK3
				Control.Resizable = value;
#endif
				SetMinMax(null);
			}
		}

		private void SetMinMax(Size? size)
		{
			var geom = new Gdk.Geometry();
			geom.MinWidth = minimumSize.Width;
			geom.MinHeight = minimumSize.Height;

#if GTK2
			if (!resizable)
			{
				if (size != null)
				{
					geom.MinWidth = geom.MaxWidth = size.Value.Width;
					geom.MinHeight = geom.MaxHeight = size.Value.Height;
				}
				else if (Control.IsRealized)
				{
					geom.MinWidth = geom.MaxWidth = Control.Allocation.Width;
					geom.MinHeight = geom.MaxHeight = Control.Allocation.Height;
				}
				else
				{
					geom.MinWidth = geom.MaxWidth = Control.DefaultWidth;
					geom.MinHeight = geom.MaxHeight = Control.DefaultHeight;
				}
			}
#endif
			Control.SetGeometryHints(Control, geom, Gdk.WindowHints.MinSize);
		}


		public bool Minimizable
		{
			get => Widget.Properties.Get<bool>(GtkWindow.Minimizable_Key, true);
			set
			{
				if (Widget.Properties.TrySet(GtkWindow.Minimizable_Key, value, true))
					SetTypeHint();
			}
		}

		public bool Maximizable
		{
			get => Widget.Properties.Get<bool>(GtkWindow.Maximizable_Key, true);
			set
			{
				if (Widget.Properties.TrySet(GtkWindow.Maximizable_Key, value, true))
					SetTypeHint();
			}
		}

		public bool AllowFullScreenToggle
		{
			get => Widget.Properties.Get<bool>(GtkWindow.AllowFullScreenToggle_Key);
			set
			{
				if (Widget.Properties.TrySet(GtkWindow.AllowFullScreenToggle_Key, value))
				{
					if (value)
						Widget.KeyDown += Widget_KeyDownFullScreen;
					else
						Widget.KeyDown -= Widget_KeyDownFullScreen;
				}
			}
		}

		void Widget_KeyDownFullScreen(object sender, KeyEventArgs e)
		{
			if (e.Handled || e.KeyData != Keys.F11)
				return;
			e.Handled = true;
			if (WindowState == WindowState.FullScreen)
			{
				// GTK keeps the maximized flag while full screen, so this returns to the previous state
				var wasMaximized = Control.GetWindow()?.State.HasFlag(Gdk.WindowState.Maximized) == true;
				WindowState = wasMaximized ? WindowState.Maximized : WindowState.Normal;
			}
			else
				WindowState = WindowState.FullScreen;
		}

		public bool ShowInTaskbar
		{
			get { return !Control.SkipTaskbarHint; }
			set { Control.SkipTaskbarHint = !value; }
		}

		// the window manager or compositor decides on shadows, so this is only remembered
		public bool ShowShadow
		{
			get => Widget.Properties.Get<bool?>(GtkWindow.ShowShadow_Key) ?? WindowStyle != WindowStyle.None;
			set => Widget.Properties.Set<bool?>(GtkWindow.ShowShadow_Key, value);
		}

		public bool Closeable
		{
			get => Control.Deletable;
			set => Control.Deletable = value;
		}

		public bool Topmost
		{
			get { return topmost; }
			set
			{
				if (topmost != value)
				{
					topmost = value;
					Control.KeepAbove = topmost;
				}
			}
		}

		public WindowStyle WindowStyle
		{
			get { return style; }
			set
			{
				if (style != value)
				{
					style = value;

					switch (style)
					{
						case WindowStyle.Default:
							Control.Decorated = true;
							break;
						case WindowStyle.None:
							Control.Decorated = false;
							break;
						case WindowStyle.Utility:
							Control.Decorated = true;
							break;
						default:
							throw new NotSupportedException();
					}
					SetTypeHint();
				}
			}
		}

		protected virtual Gdk.WindowTypeHint DefaultTypeHint => Gdk.WindowTypeHint.Normal;

		// Type hint applied to undecorated / non-resizable windows. Overridable so
		// FloatingForm can request a menu-style popup hint instead of Utility: on
		// Wayland GTK maps popup hints as xdg_popup surfaces (which don't take
		// keyboard focus from their parent), whereas a Utility toplevel grabs focus
		// and makes focus-sensitive popups (autocomplete, tooltips) dismiss
		// themselves the moment they appear.
		protected virtual Gdk.WindowTypeHint UndecoratedTypeHint => Gdk.WindowTypeHint.Utility;

		void SetTypeHint()
		{
			if (WindowStyle == WindowStyle.Default && (Minimizable || Maximizable))
			{
				Control.TypeHint = DefaultTypeHint;
			}
			else
			{
				Control.TypeHint = UndecoratedTypeHint;
			}
		}

		/// <summary>
		/// Height of the client side decoration titlebar while it is not yet part of the window frame.
		/// </summary>
		/// <remarks>
		/// GTK only lays out the titlebar when the window is mapped, and the frame grows to include it
		/// some time after that. Until it does, the frame is short by the height of the titlebar and
		/// the window would report a different size before and after being shown.
		/// </remarks>
		int MissingTitlebarHeight(Size frame)
		{
#if GTKCORE
			if (!Control.Decorated)
				return 0;
			var titlebar = Control.Titlebar;
			if (titlebar == null || !titlebar.Visible)
				return 0;
			// the titlebar has its own allocation, so it is laid out and included in the frame.
			if (titlebar.Allocation.Height > 1)
				return 0;
			// ..otherwise the frame only includes it once it is taller than our own allocation.
			if (frame.Height > Control.Allocation.Height)
				return 0;
			titlebar.GetPreferredHeight(out _, out var natural);
			return natural;
#else
			return 0;
#endif
		}

		Size GetFrameSize()
		{
			var frame = Control.GetWindow()?.FrameExtents.Size.ToEto();
			if (frame == null)
				return UserPreferredSize;
			var size = frame.Value;
			size.Height += MissingTitlebarHeight(size);
			return size;
		}

		public override Size Size
		{
			get => Widget.Loaded ? GetFrameSize() : UserPreferredSize;
			set
			{
				DisableAutoSizeUpdate++;
				UserPreferredSize = value;

				if (Widget.Loaded)
				{
					var diff = ResizeDecorationSize;
					Control.Resize(value.Width - diff.Width, value.Height - diff.Height);
				}
				else
				{
					clientSize = null;
					// this doesn't take into account window decoration size
					// there doesn't seem to be an (easy) way to do that currently..
					Control.SetDefaultSize(value.Width, value.Height);
				}
				SetMinMax(value);
				DisableAutoSizeUpdate--;
			}
		}

		public override Size ClientSize
		{
			get
			{
				return containerBox.IsRealized ? containerBox.Allocation.Size.ToEto() : containerBox.GetPreferredSize().ToEto();
			}
			set
			{
				DisableAutoSizeUpdate++;
				if (Control.IsRealized)
				{
					var diff = vbox.Allocation.Size.ToEto() - containerBox.Allocation.Size.ToEto();
					Control.Resize(value.Width + diff.Width, value.Height + diff.Height);
					SetMinMax(value + diff);
				}
				else
				{
					clientSize = value;
					Control.SetDefaultSize(value.Width, value.Height);
					SetMinMax(value);
				}
				DisableAutoSizeUpdate--;
			}
		}
		public bool MovableByWindowBackground
		{
			get => Widget.Properties.Get<bool>(GtkWindow.MovableByWindowBackground_Key);
			set
			{
				if (Widget.Properties.TrySet(GtkWindow.MovableByWindowBackground_Key, value))
				{
					if (value)
					{
						containerBox.AddEvents((int)Gdk.EventMask.ButtonPressMask);
						containerBox.ButtonPressEvent += Connector.ButtonPressEvent_Movable;
					}
					else
						containerBox.ButtonPressEvent -= Connector.ButtonPressEvent_Movable;
				}
			}
		}

		private void Control_Realized(object sender, EventArgs e)
		{
			Control.Realized -= Control_Realized;
			if (initialLocation != null)
			{
				TryMovePopupToRect(initialLocation.Value);
				initialLocation = null;
			}
			
			Size size;
			if (clientSize.HasValue)
			{
				size = clientSize.Value;
			}
			else
			{
				size = UserPreferredSize - ResizeDecorationSize;
			}

			if (size.Width > 0 || size.Height > 0)
			{
				var allocated = Control.Allocation.Size;
				if (size.Width < 0)
					size.Width = allocated.Width;
				if (size.Height < 0)
					size.Height = allocated.Height;
				Control.Resize(size.Width, size.Height);
			}
		}

		protected override void Initialize()
		{
			base.Initialize();

			DisableAutoSizeUpdate++;
			HandleEvent(Window.WindowStateChangedEvent); // to set restore bounds properly
			HandleEvent(Eto.Forms.Control.SizeChangedEvent); // for RestoreBounds
			HandleEvent(Window.LocationChangedEvent); // for RestoreBounds
			Control.SetSizeRequest(-1, -1);
			Control.Realized += Connector.Control_Realized;
			// always hook this up - the window cascades Shown to all of its children, which may have
			// handlers even when the window itself does not.
			Control.Shown += Connector.HandleShownEvent;

			ApplicationHandler.Instance.RegisterIsActiveChanged(Control);
		}

		public override void OnLoadComplete(EventArgs e)
		{
			base.OnLoadComplete(e);
			DisableAutoSizeUpdate--;
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case Eto.Forms.Control.KeyDownEvent:
					EventControl.AddEvents((int)Gdk.EventMask.KeyPressMask);
					EventControl.KeyPressEvent += Connector.HandleWindowKeyPressEvent;
					break;
				case Window.ClosedEvent:
					HandleEvent(Window.ClosingEvent);
					break;
				case Window.ClosingEvent:
					Control.DeleteEvent += Connector.HandleDeleteEvent;
					break;
				case Eto.Forms.Control.ShownEvent:
					// always hooked up in Initialize
					break;
				case Window.WindowStateChangedEvent:
					Connector.OldState = WindowState;
					Control.WindowStateEvent += Connector.HandleWindowStateEvent;
					break;
				case Eto.Forms.Control.SizeChangedEvent:
					Control.SizeAllocated += Connector.HandleWindowSizeAllocated;
					break;
				case Window.LocationChangedEvent:
					Control.ConfigureEvent += Connector.HandleConfigureEvent;
					break;
				case Window.LogicalPixelSizeChangedEvent:
					// not supported on GTK, yet.
					break;
				// The toplevel gets key events before it propagates them to the focused widget, so
				// hooking it here is the capture phase. Note this won't see keys delivered straight to
				// an embedded foreign window such as a GtkSocket.
				case Window.PreviewKeyDownEvent:
					EventControl.AddEvents((int)Gdk.EventMask.KeyPressMask);
					EventControl.KeyPressEvent += Connector.HandleWindowPreviewKeyPressEvent;
					break;
				case Window.PreviewKeyUpEvent:
					EventControl.AddEvents((int)Gdk.EventMask.KeyReleaseMask);
					EventControl.KeyReleaseEvent += Connector.HandleWindowPreviewKeyReleaseEvent;
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		public override bool DetachEvent(string id)
		{
			switch (id)
			{
				case Window.PreviewKeyDownEvent:
					EventControl.KeyPressEvent -= Connector.HandleWindowPreviewKeyPressEvent;
					return true;
				case Window.PreviewKeyUpEvent:
					EventControl.KeyReleaseEvent -= Connector.HandleWindowPreviewKeyReleaseEvent;
					return true;
				default:
					return base.DetachEvent(id);
			}
		}

		protected new GtkWindowConnector Connector { get { return (GtkWindowConnector)base.Connector; } }

		protected override WeakConnector CreateConnector()
		{
			return new GtkWindowConnector();
		}

		protected class GtkWindowConnector : GtkPanelEventConnector
		{
			Size? oldSize;

			public WindowState OldState { get; set; }

			// the window manager can send in-between bounds before the state event when returning to normal, so wait for it
			void UpdateRestoreBounds(GtkWindow<TControl, TWidget, TCallback> handler)
			{
				if (OldState == WindowState.Normal && handler.WindowState == WindowState.Normal)
					handler.restoreBounds = handler.Widget.Bounds;
			}

			internal bool SkipMaximizedState { get; set; }

			public new GtkWindow<TControl, TWidget, TCallback> Handler { get { return (GtkWindow<TControl, TWidget, TCallback>)base.Handler; } }

			public void HandleDeleteEvent(object o, Gtk.DeleteEventArgs args)
			{
				var handler = Handler;
				if (handler == null)
					return;
				args.RetVal = !handler.CloseWindow();
			}

			public void HandleShownEvent(object sender, EventArgs e)
			{
				var h = Handler;
				if (h == null || h.WasClosed)
					return;
				// cascade to the child controls first, the window raises Shown last
				Application.Instance.AsyncInvoke(() =>
				{
					var handler = Handler;
					if (handler != null && !handler.WasClosed)
						handler.FireOnShown();
				});
			}

			public void HandleWindowStateEvent(object o, Gtk.WindowStateEventArgs args)
			{
				var handler = Handler;
				if (handler == null)
					return;
				// the window is focused again once the user restores it
				var focused = args.Event.ChangedMask.HasFlag(Gdk.WindowState.Focused) && args.Event.NewWindowState.HasFlag(Gdk.WindowState.Focused);
				if (handler.waylandMinimized && focused)
					handler.waylandMinimized = false;
				var windowState = handler.WindowState;
				if (SkipMaximizedState && windowState != WindowState.FullScreen)
				{
					SkipMaximizedState = false;
					if (windowState == WindowState.Maximized)
						return;
				}

				UpdateState(windowState);
			}

			internal void UpdateState(WindowState windowState)
			{
				var handler = Handler;
				if (handler != null && windowState != OldState)
				{
					OldState = windowState;
					handler.Callback.OnWindowStateChanged(handler.Widget, EventArgs.Empty);
				}
			}

			// do not connect before, otherwise it is sent before sending to child
			public void HandleWindowKeyPressEvent(object o, Gtk.KeyPressEventArgs args)
			{
				var handler = Handler;
				if (handler == null)
					return;
				var e = args.Event.ToEto();
				if (e != null)
				{
					handler.Callback.OnKeyDown(handler.Widget, e);
					args.RetVal = e.Handled;
				}
			}

			[GLib.ConnectBefore]
			public void HandleWindowPreviewKeyPressEvent(object o, Gtk.KeyPressEventArgs args)
			{
				var handler = Handler;
				if (handler == null)
					return;
				var e = args.Event.ToEto();
				if (e != null)
					handler.Callback.OnPreviewKeyDown(handler.Widget, new KeyMonitorEventArgs(e.KeyData, KeyEventType.KeyDown));
				// deliberately leaves args.RetVal alone, monitoring never consumes the key
			}

			[GLib.ConnectBefore]
			public void HandleWindowPreviewKeyReleaseEvent(object o, Gtk.KeyReleaseEventArgs args)
			{
				var handler = Handler;
				if (handler == null)
					return;
				var e = args.Event.ToEto();
				if (e != null)
					handler.Callback.OnPreviewKeyUp(handler.Widget, new KeyMonitorEventArgs(e.KeyData, KeyEventType.KeyUp));
				// deliberately leaves args.RetVal alone, monitoring never consumes the key
			}

			public void HandleWindowSizeAllocated(object o, Gtk.SizeAllocatedArgs args)
			{
				var handler = Handler;
				if (handler == null)
					return;
				var newSize = handler.Control.Allocation.Size.ToEto();
				if (handler.Control.IsRealized && oldSize != newSize)
				{
					UpdateRestoreBounds(handler);
					handler.Callback.OnSizeChanged(Handler.Widget, EventArgs.Empty);

					// annoyingly, there's no way to tell if the user is resizing things
					if (handler.AutoSizePerformed == 0 && handler.DisableAutoSizeUpdate == 0)
						handler.AutoSize = false;

					oldSize = newSize;
				}
				if (handler.AutoSizePerformed > 0)
					handler.AutoSizePerformed--;
			}

			Point? oldLocation;

			[GLib.ConnectBefore]
			public void HandleConfigureEvent(object o, Gtk.ConfigureEventArgs args)
			{
				var handler = Handler;
				if (handler == null)
					return;
				// the event can be for the client area below a server-side title bar, or include client-side shadows, so ask GTK
				handler.Control.GetPosition(out var x, out var y);
				handler.currentLocation = new Point(x, y);
				if (handler.Control.IsRealized && handler.Widget.Loaded)
				{
					// also refresh when only the decorations change, e.g. the title bar being added after the window is mapped
					UpdateRestoreBounds(handler);
					if (oldLocation != handler.currentLocation)
					{
						handler.Callback.OnLocationChanged(handler.Widget, EventArgs.Empty);
						oldLocation = handler.currentLocation;
					}
				}
				handler.currentLocation = null;
			}

			internal void Control_Realized(object sender, EventArgs e) => Handler?.Control_Realized(sender, e);

			internal void ButtonPressEvent_Movable(object o, Gtk.ButtonPressEventArgs args)
			{
				var handler = Handler;
				if (handler == null)
					return;
				var evt = args.Event;
				if (!Equals(args.RetVal, true) && evt.Type == Gdk.EventType.ButtonPress && evt.Button == 1)
				{					
					handler.Control.BeginMoveDrag((int)evt.Button, (int)evt.XRoot, (int)evt.YRoot, evt.Time);
					args.RetVal = true;
				}
			}
			
			[GLib.ConnectBefore]
			internal void HandleDrawnEvent(object o, Gtk.DrawnArgs args)
			{
				var handler = Handler;
				if (handler == null)
					return;
				// use cairo to draw the background color with alpha
				var cr = args.Cr;
				var color = handler.BackgroundColor;
				cr.Save();
				if (color.A > 0)
				{
					cr.SetSourceRGBA(color.R, color.G, color.B, color.A);
					cr.Operator = Cairo.Operator.Source;
				}
				else
				{
					cr.Operator = Cairo.Operator.Clear;
				}
				cr.Paint();
				cr.Restore();
			}
			
		}

		public MenuBar Menu
		{
			get { return menuBar; }
			set
			{
				if (menuBar != null)
					menuBox.Remove((Gtk.Widget)menuBar.ControlObject);
				if (accelGroup != null)
					Control.RemoveAccelGroup(accelGroup);
				accelGroup = new Gtk.AccelGroup();
				Control.AddAccelGroup(accelGroup);
				// set accelerators
				menuBar = value;
				var handler = menuBar != null ? menuBar.Handler as IMenuHandler : null;
				if (handler != null)
					handler.SetAccelGroup(accelGroup);

				if (value != null)
				{
					menuBox.PackStart((Gtk.Widget)value.ControlObject, true, true, 0);
					((Gtk.Widget)value.ControlObject).ShowAll();
				}
			}
		}

		protected override void SetContainerContent(Gtk.Widget content)
		{
			containerBox.PackStart(content, true, true, 0);
		}

		public string Title
		{
			get { return Control.Title; }
			set { Control.Title = value; }
		}

		public bool CloseWindow(Action<CancelEventArgs> closing = null)
		{
			var args = new CancelEventArgs();
			var owned = GetOwnedWindows();
			RaiseClosing(owned, args);
			if (!args.Cancel)
				closing?.Invoke(args);
			if (!args.Cancel)
				RaiseClosed(owned);
			return !args.Cancel;
		}

		// GTK leaves owned windows open when their owner closes, so they are closed with it like WinForms does:
		// owned windows are asked first and any of them can cancel, then they close before their owner.
		List<IGtkOwnedWindow> GetOwnedWindows()
		{
			return Application.Instance.Windows
				.Where(r => ReferenceEquals(r.Owner, Widget) && r.Loaded)
				.Select(r => r.Handler)
				.OfType<IGtkOwnedWindow>()
				.Reverse()
				.ToList();
		}

		void RaiseClosing(List<IGtkOwnedWindow> owned, CancelEventArgs args)
		{
			foreach (var window in owned)
			{
				if (!window.RaiseClosing())
				{
					args.Cancel = true;
					break;
				}
			}
			// still raised when an owned window cancelled, as WinForms does
			Callback.OnClosing(Widget, args);
		}

		void RaiseClosed(List<IGtkOwnedWindow> owned)
		{
			foreach (var window in owned)
				window.CloseFromOwner();
			Callback.OnClosed(Widget, EventArgs.Empty);
		}

		bool IGtkOwnedWindow.RaiseClosing()
		{
			var args = new CancelEventArgs();
			RaiseClosing(GetOwnedWindows(), args);
			return !args.Cancel;
		}

		void IGtkOwnedWindow.CloseFromOwner()
		{
			if (!Widget.Loaded)
				return;
			RaiseClosed(GetOwnedWindows());
			Control.Hide();
			Control.Unrealize();
			WasClosed = true;
		}

		static readonly object WasClosedKey = new object();

		protected bool WasClosed
		{
			get { return Widget.Properties.Get<bool>(WasClosedKey); }
			set { Widget.Properties.Set(WasClosedKey, value); }
		}


		public virtual void Close()
		{
			if (Widget.Loaded && CloseWindow())
			{
				Control.Hide();
				Control.Unrealize();
				WasClosed = true;
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				// disposing can't be cancelled so skip Closing, but still unload like other platforms
				if (Widget.Loaded)
					Callback.OnClosed(Widget, EventArgs.Empty);
#if !GTKCORE
				Control.Destroy();
#endif
				if (menuBox != null)
				{
					menuBox.Dispose();
					menuBox = null;
				}
				if (vbox != null)
				{
					vbox.Dispose();
					vbox = null;
				}
				if (containerBox != null)
				{
					containerBox.Dispose();
					containerBox = null;
				}
			}
			base.Dispose(disposing);
		}

		public Eto.Forms.ToolBar ToolBar
		{
			get
			{
				return toolBar;
			}
			set
			{
				if (toolBar != null)
					topToolbarBox.Remove((Gtk.Widget)toolBar.ControlObject);
				toolBar = value;
				if (toolBar != null)
					topToolbarBox.Add((Gtk.Widget)toolBar.ControlObject);
				topToolbarBox.ShowAll();
			}
		}

		public Icon Icon
		{
			get { return icon; }
			set
			{
				icon = value;
				Control.Icon = icon == null ? null : ((IconHandler)icon.Handler).Pixbuf;
			}
		}

		public new Point Location
		{
			get
			{
				if (currentLocation != null)
					return currentLocation.Value;
				if (initialLocation != null)
					return initialLocation.Value;
				int x, y;
				Control.GetPosition(out x, out y);
				return new Point(x, y);
			}
			set
			{
				// On Wayland an xdg_popup surface has no global coordinate space:
				// gtk_window_move is ignored and the popup lands at its parent's
				// origin. Position popups relative to their transient parent via
				// gdk_window_move_to_rect instead. On X11/XWayland absolute Move
				// works (and popups are override-redirect), so keep using it there.
				if (!TryMovePopupToRect(value))
					Control.Move(value.X, value.Y);
			}
		}

		public Rectangle Bounds
		{
			get => new Rectangle(Location, Size);
			set
			{
				if (Control.IsMapped)
				{
					var size = Size;
					UserPreferredSize = value.Size;
					// Wayland popups require separate resize and positioning operations.
					if (!IsWaylandDisplay)
					{
						var gdkWindow = Control.GetWindow();
						if (value.Size != size)
							gdkWindow.MoveResize(value.X, value.Y, value.Width, value.Height);
						else
							gdkWindow.Move(value.X, value.Y);
						return;
					}
					if (value.Size != size)
					{
						// if the size is different, resize the window and wait for the size to be applied
						Control.GetWindow().Resize(value.Width, value.Height);
						while (Gtk.Application.EventsPending())
							Gtk.Application.RunIteration();
					}
						
					if (!TryMovePopupToRect(value.Location))
						Control.GetWindow().Move(value.X, value.Y);
					return;
				}
				Size = value.Size;
				Location = value.Location;
			}
		}

		static bool IsWaylandDisplay =>
			(Gdk.Display.Default?.Name ?? string.Empty).StartsWith("wayland", StringComparison.OrdinalIgnoreCase);

		// Anchor a Wayland popup's top-left at `location`, which is in the transient
		// parent's coordinate space -- exactly what Eto's RectangleToScreen yields
		// on Wayland (a toplevel's surface origin is 0,0). Returns false when this
		// isn't a realized Wayland popup with a parent, so the caller falls back to
		// absolute Move.
		bool TryMovePopupToRect(Point location)
		{
			if (!IsWaylandDisplay)
				return false;

			var gdkWindow = Control.Window;
			if (gdkWindow == null || Control.TransientFor == null)
			{
				initialLocation = location;
				return false;
			}

			// GDK links the native transient parent only after realization.
			if (!Control.TransientFor.IsRealized)
				return false;

			var rect = new NativeMethods.GdkRect { X = location.X, Y = location.Y, Width = 1, Height = 1 };
			NativeMethods.gdk_window_move_to_rect(
				gdkWindow.Handle,
				ref rect,
				NativeMethods.Gravity.GDK_GRAVITY_NORTH_WEST,
				NativeMethods.Gravity.GDK_GRAVITY_NORTH_WEST,
				NativeMethods.AnchorHint.None,
				0, 0);

			return true;
		}

		public WindowState WindowState
		{
			get
			{
				var gdkWindow = Control.GetWindow();
				if (gdkWindow == null)
					return state;
				if (waylandMinimized)
					return WindowState.Minimized;

				// GTK keeps the full screen flag while minimized
				if (gdkWindow.State.HasFlag(Gdk.WindowState.Iconified))
					return WindowState.Minimized;
				if (gdkWindow.State.HasFlag(Gdk.WindowState.Fullscreen))
					return WindowState.FullScreen;
				if (gdkWindow.State.HasFlag(Gdk.WindowState.Maximized))
					return WindowState.Maximized;
				return WindowState.Normal;
			}
			set
			{
				if (waylandMinimized)
				{
					if (value == WindowState.Minimized)
						return;
					waylandMinimized = false;
					Control.Present();
				}
				if (WindowState != value)
				{
					state = value;
					var gdkWindow = Control.GetWindow();
					switch (value)
					{
						case WindowState.FullScreen:
							if (gdkWindow != null)
							{
								if (gdkWindow.State.HasFlag(Gdk.WindowState.Iconified))
								{
									Control.Deiconify();
									Control.Present();
								}
							}
							Control.Fullscreen();
							break;
						case WindowState.Maximized:
							if (gdkWindow != null)
							{
								if (gdkWindow.State.HasFlag(Gdk.WindowState.Fullscreen))
									Control.Unfullscreen();
								if (gdkWindow.State.HasFlag(Gdk.WindowState.Iconified))
									Control.Deiconify();
								if (gdkWindow.State.HasFlag(Gdk.WindowState.Iconified))
									Control.Present();
							}
							Control.Maximize();
							break;
						case WindowState.Minimized:
							Control.Iconify();
							waylandMinimized = IsWaylandDisplay && gdkWindow != null;
							break;
						case WindowState.Normal:
							if (gdkWindow != null)
							{
								if (gdkWindow.State.HasFlag(Gdk.WindowState.Fullscreen))
								{
									// GTK leaves full screen before unmaximizing, so don't report the brief Maximized state in between
									if (gdkWindow.State.HasFlag(Gdk.WindowState.Maximized))
										Connector.SkipMaximizedState = true;
									Control.Unfullscreen();
								}
								if (gdkWindow.State.HasFlag(Gdk.WindowState.Maximized))
									Control.Unmaximize();
								if (gdkWindow.State.HasFlag(Gdk.WindowState.Iconified))
									Control.Deiconify();
								if (gdkWindow.State.HasFlag(Gdk.WindowState.Iconified))
									Control.Present();
							}
							else
							{
								// Cancel state requests that GTK saves until the window is shown.
								Control.Unfullscreen();
								Control.Unmaximize();
								Control.Deiconify();
							}
							break;
					}
				}
				// GDK won't report a state change when minimizing on Wayland, or when restoring to the state
				// it still has, so raise it here
				if (Control.GetWindow() != null && WindowState == value)
					Connector.UpdateState(value);
			}
		}

		public Rectangle RestoreBounds
		{
			get
			{
				// the window manager reports the new state before the new bounds, so use the last bounds seen while normal
				return restoreBounds ?? Widget.Bounds;
			}
		}

		public double Opacity
		{
			get { return Control.Opacity; }
			set { Control.Opacity = value; }
		}

		Gtk.Window IGtkWindow.Control { get { return Control; } }

		public Screen Screen
		{
			get
			{
				var screen = Control.Screen;
				var gdkWindow = Control.GetWindow();
				if (screen != null && gdkWindow != null)
				{
#if GTKCORE
					var monitor = screen.Display.GetMonitorAtWindow(gdkWindow);
					return new Screen(new ScreenHandler(monitor));
#else
					var monitor = screen.GetMonitorAtWindow(gdkWindow);
					return new Screen(new ScreenHandler(screen, monitor));
#endif
				}
				return null;
			}
		}

		protected override void GrabFocus() => Control.GrabFocus();

		public void BringToFront()
		{
			if (WindowState == WindowState.Minimized)
			{
				Control.Deiconify();
				// if it didn't work, present it
				if (WindowState == WindowState.Minimized)
					Control.Present();
			}

			Control.GetWindow()?.Raise();
		}

		public void SendToBack() => Control.GetWindow()?.Lower();

		public virtual void SetOwner(Window owner)
		{
			Control.TransientFor = owner.ToGtk();
		}

		public override bool Visible
		{
			get { return base.Visible && Control.IsMapped; }
			set
			{
				base.Visible = value;
				Control.NoShowAll = false; // always show all.
			}
		}

		public float LogicalPixelSize
		{
			get
			{
#if GTKCORE
				var screen = Control.Screen;
				var gdkWindow = Control.GetWindow();
				if (screen != null && gdkWindow != null)
				{
					var monitor = screen.Display.GetMonitorAtWindow(gdkWindow);
					return monitor?.ScaleFactor ?? 1f;
				}
#endif
				return 1f;
			}
		}

		internal int DisableAutoSizeUpdate
		{
			get => Widget.Properties.Get<int>(GtkWindow.DisableAutoSizeUpdate_Key);
			set => Widget.Properties.Set(GtkWindow.DisableAutoSizeUpdate_Key, value);
		}
		internal int AutoSizePerformed
		{
			get => Widget.Properties.Get<int>(GtkWindow.AutoSizePerformed_Key);
			set => Widget.Properties.Set(GtkWindow.AutoSizePerformed_Key, value);
		}

		public bool AutoSize
		{
			get => Widget.Properties.Get<bool>(GtkWindow.AutoSize_Key) || !Resizable; // gtk always auto sizes when the window is not resizable
			set
			{
				if (Widget.Properties.TrySet(GtkWindow.AutoSize_Key, value))
				{
					InvalidateMeasure();
				}
			}
		}

		public override SizeF GetPreferredSize(SizeF availableSize)
		{
			PrepareForMeasure();
			var size = base.GetPreferredSize(availableSize);
			return size + WindowDecorationSize;
		}

		void PrepareForMeasure()
		{
			if (!Control.IsRealized)
			{
				Control.Child?.ShowAll();
				Control.Realize();
			}
#if GTKCORE
			// GTK doesn't show the client side decoration titlebar until the window itself is shown,
			// so until then it measures as zero and the window reports a preferred size that is too
			// small by the height of the titlebar. Showing it now has no visual effect as the window
			// isn't visible yet.
			if (Control.Decorated)
			{
				var titlebar = Control.Titlebar;
				if (titlebar != null && !titlebar.Visible)
					titlebar.ShowAll();
			}
#endif
		}

		Size WindowDecorationSize
		{
			get
			{
				PrepareForMeasure();

				var window = Control.GetWindow();
				if (window == null)
					return Size.Empty;
				var allocationSize = Control.Allocation.Size.ToEto();
				if (allocationSize.Width <= 1 || allocationSize.Height <= 1)
					return Size.Empty;
				return window.FrameExtents.Size.ToEto() - allocationSize;
			}
		}

		/// <summary>
		/// Size of the decorations around the size given to <see cref="Gtk.Window.Resize"/>, which unlike the window's
		/// allocation excludes client side decorations (the titlebar and shadow).
		/// </summary>
		Size ResizeDecorationSize
		{
			get
			{
				PrepareForMeasure();

				var window = Control.GetWindow();
				if (window == null)
					return Size.Empty;
				Control.GetSize(out var width, out var height);
				if (width <= 1 || height <= 1)
					return Size.Empty;
				return window.FrameExtents.Size.ToEto() - new Size(width, height);
			}
		}

		Window.ICallback IGtkWindow.Callback => Callback;

		bool isInvalidated;

		internal void PerformResize()
		{
			Control.GetSize(out var width, out var height);
			var availableSize = Screen?.WorkingArea.Size ?? SizeF.PositiveInfinity;
			var preferred = Size.Round(SizeF.Min(base.GetPreferredSizeForControl(availableSize, Control.Child), availableSize));
			if (preferred.Width != width || preferred.Height != height)
			{
				// signal that we are auto sizing ourselves so don't turn off AutoSize.
				AutoSizePerformed++;
				Control.Resize(preferred.Width, preferred.Height);
			}
			isInvalidated = false;
			DisableAutoSizeUpdate--;
		}

		public override void InvalidateMeasure()
		{
			base.InvalidateMeasure();
			if (!isInvalidated && Resizable && Widget.Loaded && !Widget.IsSuspended && AutoSize && DisableAutoSizeUpdate == 0 && AutoSizePerformed == 0)
			{
				isInvalidated = true;
				DisableAutoSizeUpdate++;
				Application.Instance.AsyncInvoke(PerformResize);
			}
		}

		public override Gtk.Widget BackgroundControl => Control;

		bool isDrawingBackground;
				
		protected override void SetBackgroundColor(Color? color)
		{
			if (color?.A < 1 || isDrawingBackground)
			{
				if (!isDrawingBackground)
				{
					Control.AppPaintable = true;
					var screen = Gdk.Screen.Default;
					var visual = screen.RgbaVisual;

					if (visual != null && screen.IsComposited)
						Control.Visual = visual;
						
					Control.Drawn -= Connector.HandleDrawnEvent;
					Control.Drawn += Connector.HandleDrawnEvent;
					isDrawingBackground = true;
					base.SetBackgroundColor(null);
				}

				Control.QueueDraw();
			}
			else
			{
				Control.AppPaintable = false;
				Control.Drawn -= Connector.HandleDrawnEvent;
				base.SetBackgroundColor(color);
			}
		}
	}
}
