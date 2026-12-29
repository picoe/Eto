namespace Eto.Mac.Forms
{
	public class EtoWindow : NSWindow, IMacControl
	{
		CGRect oldFrame;
		bool zoom;

		public WeakReference WeakHandler { get; set; }

		public IMacWindow Handler { get { return (IMacWindow)WeakHandler.Target; } set { WeakHandler = new WeakReference(value); } }
		
		public EtoWindow(NativeHandle handle)
			: base(handle)
		{
		}

		public EtoWindow(CGRect rect, NSWindowStyle style, NSBackingStore store, bool flag)
			: base(rect, style, store, flag)
		{
		}

		public bool? CanFocus { get; set; } = true;

		public override bool CanBecomeKeyWindow => CanFocus ?? base.CanBecomeKeyWindow;

		public bool DisableCenterParent { get; set; }

		public NSWindow OwnerWindow { get; set; }

		public override void Center()
		{
			if (DisableCenterParent)
				return;
			// implement centering to parent if there is a parent window for this one..
			var window = OwnerWindow ?? ParentWindow;
			if (window != null)
			{
				var parentFrame = window.Frame;
				var frame = Frame;
				var location = new CGPoint((parentFrame.Width - frame.Width) / 2 + parentFrame.X, (parentFrame.Height - frame.Height) / 2 + parentFrame.Y);
				SetFrameOrigin(location);
			}
			else
				base.Center();
		}

		public override void Zoom(NSObject sender)
		{
			if (zoom)
			{
				SetFrame(oldFrame, true, true);
				zoom = false;
			}
			else
			{
				oldFrame = Frame;
				base.Zoom(sender ?? this); // null when double clicking the title bar, but monomac doesn't allow it
				zoom = true;
			}
			Handler?.Callback.OnWindowStateChanged(Handler.Widget, EventArgs.Empty);
		}

		public bool DisableSetOrigin { get; set; }

		public override void SetFrameOrigin(CGPoint aPoint)
		{
			if (!DisableSetOrigin)
				base.SetFrameOrigin(aPoint);
		}

		public override void RecalculateKeyViewLoop()
		{
			base.RecalculateKeyViewLoop();

			NSView last = null;
			Handler?.RecalculateKeyViewLoop(ref last);
		}
		
#if MONOMAC
		protected override void Dispose(bool disposing)
		{
			// See HandleWillClose for details of this
			// This is needed in addition when a window is created but not ever shown.
			Delegate = null;
			base.Dispose(disposing);
		}
#endif
	}

	public class EtoPanel : NSPanel, IMacControl
	{
		CGRect oldFrame;
		bool zoom;

		public WeakReference WeakHandler { get; set; }

		public IMacWindow Handler { get { return (IMacWindow)WeakHandler.Target; } set { WeakHandler = new WeakReference(value); } }

		public EtoPanel(CGRect rect, NSWindowStyle style, NSBackingStore store, bool flag)
			: base(rect, style, store, flag)
		{
		}

		public bool? CanFocus { get; set; }

		public override bool CanBecomeKeyWindow => CanFocus ?? base.CanBecomeKeyWindow;

		public bool DisableCenterParent { get; set; }

		public NSWindow OwnerWindow { get; set; }

		public override void Center()
		{
			if (DisableCenterParent)
				return;
			// implement centering to parent if there is a parent window for this one..
			var window = OwnerWindow ?? ParentWindow;
			if (window != null)
			{
				var parentFrame = window.Frame;
				var frame = Frame;
				var location = new CGPoint((parentFrame.Width - frame.Width) / 2 + parentFrame.X, (parentFrame.Height - frame.Height) / 2 + parentFrame.Y);
				SetFrameOrigin(location);
			}
			else
				base.Center();
		}

		public override void Zoom(NSObject sender)
		{
			if (zoom)
			{
				SetFrame(oldFrame, true, true);
				zoom = false;
			}
			else
			{
				oldFrame = Frame;
				base.Zoom(sender ?? this); // null when double clicking the title bar, but monomac doesn't allow it
				zoom = true;
			}
			Handler.Callback.OnWindowStateChanged(Handler.Widget, EventArgs.Empty);
		}

		public bool DisableSetOrigin { get; set; }

		public override void SetFrameOrigin(CGPoint aPoint)
		{
			if (!DisableSetOrigin)
				base.SetFrameOrigin(aPoint);
		}

		public override void RecalculateKeyViewLoop()
		{
			base.RecalculateKeyViewLoop();

			NSView last = null;
			Handler?.RecalculateKeyViewLoop(ref last);
		}

#if MONOMAC
		protected override void Dispose(bool disposing)
		{
			// See HandleWillClose for details of this
			// This is needed in addition when a window is created but not ever shown.
			Delegate = null;
			base.Dispose(disposing);
		}
#endif
	}

	class EtoContentView : MacPanelView
	{
		public EtoContentView()
		{
		}

		public EtoContentView(NativeHandle handle) : base(handle)
		{
		}
	}

	public interface IMacWindow : IMacControlHandler
	{
		Rectangle? RestoreBounds { get; set; }

		Window Widget { get; }

		NSMenu MenuBar { get; }

		NSObject FieldEditorClient { get; set; }

		MacFieldEditor FieldEditor { get; }

		bool CloseWindow(Action<CancelEventArgs> closing = null);

		NSWindow Control { get; }

		Window.ICallback Callback { get; }

		/// <summary>
		/// Closes the window and the windows it owns because its owner is closing, raising a Closing that can't be cancelled.
		/// </summary>
#if NET
		void CloseFromOwner() { }
#else
		void CloseFromOwner();
#endif
	}

	static class MacWindow
	{
		internal static readonly object InitialLocation_Key = new object();
		internal static readonly object PreferredClientSize_Key = new object();
		internal static readonly object MonitorKeys_Key = new object();
		internal static readonly object KeyMonitor_Key = new object();
		internal static readonly Selector selSetStyleMask = new Selector("setStyleMask:");
		internal static IntPtr selMainMenu = Selector.GetHandle("mainMenu");
		internal static IntPtr selSetMainMenu = Selector.GetHandle("setMainMenu:");
		internal static readonly object IsClosing_Key = new object();
		internal static readonly object SetAsChildWindow_Key = new object();
		internal static readonly IntPtr selWindows_Handle = Selector.GetHandle("windows");
		internal static readonly IntPtr selCount_Handle = Selector.GetHandle("count");
		internal static readonly IntPtr selObjectAtIndex_Handle = Selector.GetHandle("objectAtIndex:");
		internal static readonly IntPtr selMakeKeyWindow_Handle = Selector.GetHandle("makeKeyWindow");
		internal static readonly IntPtr selIsVisible_Handle = Selector.GetHandle("isVisible");
		internal static readonly object AnimateSizeChanges_Key = new object();
		internal static readonly object DisableAutoSize_Key = new object();
		internal static readonly object Topmost_Key = new object();

		// Setting the main menu while a menu is tracking makes macOS end tracking and bounce the key window
		// between windows, after which it can show one menu bar while reporting another and windows save the
		// wrong menu to restore. So menu changes requested while tracking are applied once tracking ends.
		static bool observingMenuTracking;
		static bool menuTracking;
		static readonly List<IMacWindowMenu> pendingMenuWindows = new List<IMacWindowMenu>();

		/// <summary>
		/// Returns true if a menu is tracking, in which case the window's menu is updated when tracking ends.
		/// </summary>
		internal static bool DeferMenuUpdate(IMacWindowMenu window)
		{
			ObserveMenuTracking();
			if (!menuTracking)
				return false;
			if (!pendingMenuWindows.Contains(window))
				pendingMenuWindows.Add(window);
			return true;
		}

		/// <summary>
		/// Starts watching menu tracking. Call before the window can become key, so a menu already open when it first does is seen.
		/// </summary>
		internal static void ObserveMenuTracking()
		{
			if (observingMenuTracking)
				return;
			observingMenuTracking = true;
			var center = NSNotificationCenter.DefaultCenter;
			center.AddObserver(new NSString("NSMenuDidBeginTrackingNotification"), n => menuTracking = true);
			center.AddObserver(new NSString("NSMenuDidEndTrackingNotification"), n =>
			{
				menuTracking = false;
				ApplyPendingMenuUpdates();
			});
		}

		static void ApplyPendingMenuUpdates()
		{
			if (pendingMenuWindows.Count == 0)
				return;
			var windows = pendingMenuWindows.ToArray();
			pendingMenuWindows.Clear();

			// Use the app's key window: after key changes during tracking, a window that lost key status
			// can still report IsKeyWindow.
			var keyWindow = NSApplication.SharedApplication.KeyWindow;

			// restore first, so the window that ended up key saves the menu that was there before any of them
			foreach (var window in windows)
			{
				if (window.Control == null || window.Control != keyWindow)
					window.RestoreMenu();
			}
			foreach (var window in windows)
			{
				if (window.Control != null && window.Control == keyWindow)
					window.SetMenu();
			}
		}
	}

	interface IMacWindowMenu : IMacWindow
	{
		void SetMenu();

		void RestoreMenu();
	}

	public abstract class MacWindow<TControl, TWidget, TCallback> : MacPanel<TControl, TWidget, TCallback>, Window.IHandler, IMacWindow, IMacWindowMenu
		where TControl : NSWindow
		where TWidget : Window
		where TCallback : Window.ICallback
	{
		MacFieldEditor fieldEditor;
		MenuBar menuBar;
		Icon icon;
		Eto.Forms.ToolBar toolBar;
		Rectangle? restoreBounds;
		bool setInitialSize = true;
		WindowState? initialState;
		bool maximizable = true;
		Point? oldLocation;


		Point? InitialLocation
		{
			get => Widget.Properties.Get<Point?>(MacWindow.InitialLocation_Key);
			set => Widget.Properties.Set(MacWindow.InitialLocation_Key, value);
		}

		Window.ICallback IMacWindow.Callback { get { return Callback; } }

		public override NSView ContainerControl { get { return Control.ContentView; } }

		public override object EventObject { get { return Control; } }

		public NSObject FieldEditorClient { get; set; }

		public MacFieldEditor FieldEditor => fieldEditor;

		/// <summary>
		/// Allow moving the window by dragging the background, null to only enable it in certain cases (e.g. when borderless)
		/// </summary>
		public bool MovableByWindowBackground
		{
			get => Control.MovableByWindowBackground;
			set => Control.MovableByWindowBackground = value;
		}

		protected override Color DefaultBackgroundColor => NSColor.WindowBackground.ToEtoWithAppearance();

		protected override void SetBackgroundColor(Color? color)
		{
			Control.BackgroundColor = (color ?? DefaultBackgroundColor).ToNSUI();
		}

		protected override SizeF GetNaturalSize(SizeF availableSize)
		{
			SizeF naturalSize = new SizeF(200, 200);
			var preferredClientSize = PreferredClientSize;
			if (Content != null && Content.Visible)
			{
				if (preferredClientSize?.Width > 0)
					availableSize.Width = preferredClientSize.Value.Width;
				if (preferredClientSize?.Height > 0)
					availableSize.Height = preferredClientSize.Value.Height;
				naturalSize = Content.GetPreferredSize(availableSize - Padding.Size) + Padding.Size;
			}
			if (preferredClientSize != null)
			{
				if (preferredClientSize.Value.Width >= 0)
					naturalSize.Width = preferredClientSize.Value.Width;
				if (preferredClientSize.Value.Height >= 0)
					naturalSize.Height = preferredClientSize.Value.Height;
			}

			var frame = Control.FrameRectFor(new RectangleF(naturalSize).ToNS());

			return frame.Size.ToEto();
		}

		public NSMenu MenuBar
		{
			get { return menuBar == null ? null : menuBar.ControlObject as NSMenu; }
		}

		IntPtr oldMenu;
		IntPtr shownMenu;

		static void HandleDidBecomeKey(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler != null && !MacWindow.DeferMenuUpdate(handler))
				handler.SetMenu();
		}

		static void HandleDidResignKey(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler != null && !MacWindow.DeferMenuUpdate(handler))
				handler.RestoreMenu();
		}

		static bool HandleShouldZoom(NSWindow window, CGRect newFrame)
		{
			var handler = GetHandler(window) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return true;
			if (!handler.Maximizable)
				return false;
			if (!window.IsZoomed && window.Screen != null)
			{
				handler.RestoreBounds = handler.Widget.Bounds;
			}
			return true;

		}

		static void HandleWillMiniaturize(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return;
			var fromFullScreen = handler.minimizingFromFullScreen;
			handler.minimizingFromFullScreen = false;
			// already saved when maximizing or entering full screen, and the frame can still be the full screen one when leaving it
			if (!fromFullScreen && !handler.Control.IsZoomed)
				handler.RestoreBounds = handler.Widget.Bounds;
		}

		static void HandleWillEnterFullScreen(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return;
			handler.enteringFullScreen = true;
			// already saved when maximizing or minimizing
			if (!handler.Control.IsZoomed && !handler.Control.IsMiniaturized)
				handler.RestoreBounds = handler.Widget.Bounds;
		}

		static void HandleDidEnterFullScreen(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return;
			handler.enteringFullScreen = false;
			handler.Callback.OnWindowStateChanged(handler.Widget, EventArgs.Empty);
		}

		static void HandleDidFailToEnterFullScreen(object sender, EventArgs e)
		{
			if (GetHandler(sender) is MacWindow<TControl, TWidget, TCallback> handler)
				handler.enteringFullScreen = false;
		}

		static void HandleWillClose(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null || !handler.Widget.Loaded) // could already be closed
				return;
			handler.IsClosing = true;
			if (ApplicationHandler.Instance.ShouldCloseForm(handler.Widget, true))
			{
				handler.RaiseClosed();
#if MONOMAC
				// AppKit still calls some delegate methods on the window after closing a form (e.g. WillReturnFieldEditor),
				// causing exceptions trying to recreate the delegate if it has been garbage collected.
				// This is because MonoMac doesn't use ref counting to determine when objects can be GC'd like MacOS.
				// We avoid this problem by clearing out the delegate after the window is disposed.
				// In Eto, we don't expect any events to be called after that point anyway.
				handler.Control.Delegate = null;
#endif
			}
			handler.IsClosing = false;
		}

		static bool HandleWindowShouldClose(NSObject sender)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return true;
			var args = new CancelEventArgs();
			if (ApplicationHandler.Instance.ShouldCloseForm(handler.Widget, false))
				handler.Callback.OnClosing(handler.Widget, args);
			return !args.Cancel;
		}

		static void HandleWindowStateChanged(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return;
			// entering full screen from minimized deminiaturizes first, and its own event follows
			if (handler.enteringFullScreen)
				return;
			handler.Callback.OnWindowStateChanged(handler.Widget, EventArgs.Empty);
		}

		static void HandleGotFocus(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return;
			handler.Callback.OnGotFocus(handler.Widget, EventArgs.Empty);
			if (GetHandler(handler.Control.FirstResponder) is IMacViewHandler ctlHandler && ctlHandler != handler)
			{
				ctlHandler.Callback.OnGotFocus(ctlHandler.Widget, EventArgs.Empty);
			}
		}

		static void HandleLostFocus(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return;

			if (GetHandler(handler.Control.FirstResponder) is IMacViewHandler ctlHandler && ctlHandler != handler)
			{
				ctlHandler.Callback.OnLostFocus(ctlHandler.Widget, EventArgs.Empty);
			}
			
			handler.Callback.OnLostFocus(handler.Widget, EventArgs.Empty);
		}


		public override void AttachEvent(string id)
		{
			// when attaching to a native control, we can't handle any events as it'll override its delegate.
			if (!(Control is IMacControl))
				return;
			switch (id)
			{
				case Window.ClosedEvent:
					Control.WillClose += HandleWillClose;
					break;
				case Window.ClosingEvent:
					Control.WindowShouldClose = HandleWindowShouldClose;
					break;
				case Window.WindowStateChangedEvent:
					Control.DidMiniaturize += HandleWindowStateChanged;
					Control.DidDeminiaturize += HandleWindowStateChanged;
					break;
				case Eto.Forms.Control.ShownEvent:
					// handled when shown
					break;
				case Eto.Forms.Control.GotFocusEvent:
					Control.DidBecomeKey += HandleGotFocus;
					break;
				case Eto.Forms.Control.LostFocusEvent:
					Control.DidResignKey += HandleLostFocus;
					break;
				case Window.PreviewKeyDownEvent:
				case Window.PreviewKeyUpEvent:
					AttachKeyMonitor();
					break;
				case Eto.Forms.Control.SizeChangedEvent:
					{
						Size? oldSize = null;
						AddObserver(NSWindow.DidResizeNotification, e =>
						{
							var handler = (MacWindow<TControl, TWidget, TCallback>)e.Handler;
							var newSize = handler.Size;
							if (oldSize != newSize)
							{
								handler.Callback.OnSizeChanged(handler.Widget, EventArgs.Empty);
								oldSize = newSize;
							}
							if (handler.Widget.Loaded)
							{
								var newLocation = handler.GetLocation();
								if (handler.oldLocation != newLocation)
								{
									handler.oldLocation = newLocation;
									handler.Callback.OnLocationChanged(handler.Widget, EventArgs.Empty);
								}
							}
						});
						HandleEvent(Window.LocationChangedEvent);
					}
					break;
				case Window.LocationChangedEvent:
					{
						AddObserver(NSWindow.DidMoveNotification, e =>
						{
							var handler = e.Handler as MacWindow<TControl, TWidget, TCallback>;
							if (handler != null)
							{
								var newLocation = handler.GetLocation();
								if (handler.oldLocation != newLocation)
								{
									handler.oldLocation = newLocation;
									handler.Callback.OnLocationChanged(handler.Widget, EventArgs.Empty);
								}
							}
						});
						// WillMove is only called when the user moves the window via the mouse
						Control.WillMove += HandleWillMove;
					}
					break;
				case Window.LogicalPixelSizeChangedEvent:
					AddObserver(NSWindow.DidChangeBackingPropertiesNotification, e =>
					{
						var handler = e.Handler as MacWindow<TControl, TWidget, TCallback>;
						if (handler != null)
						{
							var args = new NSWindowBackingPropertiesEventArgs(e.Notification);
							if ((nfloat)args.OldScaleFactor != handler.Control.BackingScaleFactor)
								handler.Callback.OnLogicalPixelSizeChanged(handler.Widget, EventArgs.Empty);
						}
					});
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		void CreateCursorRect()
		{
			if (Cursor != null)
			{
				Control.ContentView.DiscardCursorRects();
				Control.ContentView.AddCursorRect(new CGRect(CGPoint.Empty, Control.Frame.Size), Cursor.ControlObject as NSCursor);
			}
			else
				Control.ContentView.DiscardCursorRects();
		}

		/// <summary>
		/// Tracks movement of the window until the mouse up button is found
		/// </summary>
		static void HandleWillMove(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return;
			handler.oldLocation = null;
			// find offset of mouse cursor to location of window
			var moveOffset = Size.Round((SizeF)(Mouse.Position - handler.Location));

			ThreadPool.QueueUserWorkItem(a =>
			{
				bool tracking = true;
				while (tracking)
				{
					NSApplication.SharedApplication.InvokeOnMainThread(() =>
					{
						var newLocation = Point.Round(Mouse.Position - moveOffset);
						if (handler.oldLocation != newLocation)
						{
							handler.oldLocation = newLocation;
							handler.Callback.OnLocationChanged(handler.Widget, EventArgs.Empty);
						}
						// check for mouse up event

						tracking = NSApplication.SharedApplication.NextEvent(NSEventMask.LeftMouseUp, null, NSRunLoopMode.EventTracking, false) == null;
					});
				}
				handler.oldLocation = null;
				NSApplication.SharedApplication.InvokeOnMainThread(() => handler.Callback.OnLocationChanged(handler.Widget, EventArgs.Empty));
			});
		}
		EtoContentView contentView;

		protected virtual void ConfigureWindow()
		{
			var myWindow = Control as EtoWindow;
			if (myWindow != null)
				myWindow.Handler = this;
			Control.ContentView = contentView = new EtoContentView { WeakHandler = new WeakReference(this) };
			//Control.ContentMinSize = new System.Drawing.SizeF(0, 0);
			Control.ContentView.AutoresizingMask = NSViewResizingMask.HeightSizable | NSViewResizingMask.WidthSizable;

			if (!MacVersion.IsAtLeast(10, 12))
			{
				// need at least one constraint to enable auto-layout, which calls NSView.Layout automatically.
				Control.ContentView.AddConstraint(NSLayoutConstraint.Create(Control.ContentView, NSLayoutAttribute.Leading, NSLayoutRelation.Equal, Control.ContentView, NSLayoutAttribute.Leading, 1, 0));
			}

#if Mac64
			Control.ReleasedWhenClosed = false;
#endif
			Control.HasShadow = true;
			Control.ShowsResizeIndicator = true;
			Control.AutorecalculatesKeyViewLoop = true;
			Control.WillReturnFieldEditor = HandleWillReturnFieldEditor;
			MacWindow.ObserveMenuTracking();
			Control.DidBecomeKey += HandleDidBecomeKey;
			Control.DidResignKey += HandleDidResignKey;
			Control.ShouldZoom = HandleShouldZoom;
			Control.WillMiniaturize += HandleWillMiniaturize;
			Control.WillResize = HandleWillResize;
			Control.DidChangeScreen += HandleDidChangeScreen;
			Control.WillEnterFullScreen += HandleWillEnterFullScreen;
			Control.DidEnterFullScreen += HandleDidEnterFullScreen;
			Control.DidFailToEnterFullScreen += HandleDidFailToEnterFullScreen;
			Control.DidExitFullScreen += HandleDidExitFullScreen;
		}

		private static CGSize HandleWillResize(NSWindow sender, CGSize toFrameSize)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return toFrameSize;
			var minimumSize = handler.MinimumSize;
			if (handler.Widget.Loaded && handler.Control.IsVisible)
			{
				handler.AutoSize = false;
			}
			return new CGSize((float)Math.Max(toFrameSize.Width, minimumSize.Width), (float)Math.Max(toFrameSize.Height, minimumSize.Height));
		}

		static NSObject HandleWillReturnFieldEditor(NSWindow sender, NSObject client)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return null;
			handler.FieldEditorClient = client;
			return handler.fieldEditor ?? (handler.fieldEditor = new MacFieldEditor());
		}

		public override NSView ContentControl => Control.ContentView;

		public virtual string Title { get => Control.Title; set => Control.Title = value ?? ""; }

		void SetButtonStates()
		{
			NSButton button;
			bool hideButtons = !Maximizable && !Minimizable;
			button = Control.StandardWindowButton(NSWindowButton.ZoomButton);
			if (button != null)
			{
				button.Hidden = hideButtons;
				button.Enabled = Maximizable && Resizable;
			}
			button = Control.StandardWindowButton(NSWindowButton.MiniaturizeButton);
			if (button != null)
			{
				button.Hidden = hideButtons;
				button.Enabled = Minimizable;
			}

			button = Control.StandardWindowButton(NSWindowButton.CloseButton);
			if (button != null)
			{
				button.Hidden = hideButtons && !Closeable;
				button.Enabled = Closeable;
			}
		}

		public bool Resizable
		{
			get { return Control.StyleMask.HasFlag(NSWindowStyle.Resizable); }
			set
			{
				if (Control.RespondsToSelector(MacWindow.selSetStyleMask))
				{
					if (value)
						Control.StyleMask |= NSWindowStyle.Resizable;
					else
						Control.StyleMask &= ~NSWindowStyle.Resizable;
					SetButtonStates();
				}
			}
		}

		public bool Minimizable
		{
			get { return Control.StyleMask.HasFlag(NSWindowStyle.Miniaturizable); }
			set
			{
				if (Control.RespondsToSelector(MacWindow.selSetStyleMask))
				{
					if (value)
						Control.StyleMask |= NSWindowStyle.Miniaturizable;
					else
						Control.StyleMask &= ~NSWindowStyle.Miniaturizable;
					SetButtonStates();
				}
			}
		}

		public bool Maximizable
		{
			get { return maximizable; }
			set
			{
				if (maximizable != value)
				{
					maximizable = value;
					SetButtonStates();
				}
			}
		}

		// null leaves the system default, which allows full screen for resizable windows
		bool? allowFullScreenToggle;
		bool enteringFullScreen;
		bool minimizingFromFullScreen;

		// state to switch to once the window has finished leaving full screen
		WindowState? exitFullScreenState;

		public bool AllowFullScreenToggle
		{
			get => allowFullScreenToggle ?? true;
			set
			{
				allowFullScreenToggle = value;
				SetFullScreenBehavior(value);
			}
		}

		void SetFullScreenBehavior(bool allow)
		{
			var behavior = Control.CollectionBehavior & ~(NSWindowCollectionBehavior.FullScreenPrimary | NSWindowCollectionBehavior.FullScreenNone);
			Control.CollectionBehavior = behavior | (allow ? NSWindowCollectionBehavior.FullScreenPrimary : NSWindowCollectionBehavior.FullScreenNone);
		}

		void EnterFullScreen()
		{
			if (Control.StyleMask.HasFlag(NSWindowStyle.FullScreenWindow))
				return;
			if (allowFullScreenToggle == false)
			{
				// the window can't go full screen otherwise, so allow it until it exits
				SetFullScreenBehavior(true);
			}
			Control.ToggleFullScreen(Control);
		}

		static void HandleDidExitFullScreen(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler == null)
				return;
			if (handler.allowFullScreenToggle == false)
				handler.SetFullScreenBehavior(false);

			if (handler.exitFullScreenState == null)
			{
				handler.Callback.OnWindowStateChanged(handler.Widget, EventArgs.Empty);
				return;
			}
			// AppKit sometimes ignores miniaturizing from within this notification
			Application.Instance.AsyncInvoke(handler.ApplyExitFullScreenState);
		}

		void ApplyExitFullScreenState()
		{
			var state = exitFullScreenState;
			if (state == null)
				return; // went back to full screen
			exitFullScreenState = null;
			// zooming or minimizing raises its own state change, so only raise one here when there's nothing left to do
			if (state != WindowState)
			{
				minimizingFromFullScreen = state == WindowState.Minimized;
				// the frame can still be the full screen one on a slower machine, so it'd deminiaturize as zoomed
				if (minimizingFromFullScreen && restoreBounds is Rectangle bounds && Widget.Bounds != bounds)
				{
					var mainFrame = NSScreen.Screens[0].Frame;
					Control.SetFrame(new CGRect(bounds.X, mainFrame.Height - bounds.Y - bounds.Height, bounds.Width, bounds.Height), true, false);
				}
				WindowState = state.Value;
			}
			else
				Callback.OnWindowStateChanged(Widget, EventArgs.Empty);
		}

		// Defaults to true to match the documented behavior (and the Windows platform handler):
		// windows show in the taskbar/Dock unless explicitly told not to.
		public bool ShowInTaskbar { get; set; } = true;

		public bool ShowShadow
		{
			get => Control.HasShadow;
			set => Control.HasShadow = value;
		}

		public bool Closeable
		{
			get { return Control.StyleMask.HasFlag(NSWindowStyle.Closable); }
			set
			{
				if (Control.RespondsToSelector(MacWindow.selSetStyleMask))
				{
					if (value)
						Control.StyleMask |= NSWindowStyle.Closable;
					else
						Control.StyleMask &= ~NSWindowStyle.Closable;
					SetButtonStates();
				}
			}
		}

		protected virtual NSWindowLevel TopmostWindowLevel => NSWindowLevel.PopUpMenu;

		public virtual bool Topmost
		{
			get => Control.Level >= NSWindowLevel.Floating;
			set
			{
				// need to remember the preferred state as it can be changed on us when setting the owner
				if (WantsTopmost != value)
				{
					WantsTopmost = value;
					Control.Level = value ? TopmostWindowLevel : NSWindowLevel.Normal;
				}
			}
		}

		internal virtual bool DefaultTopmost => false;

		internal bool WantsTopmost
		{
			get => Widget.Properties.Get(MacWindow.Topmost_Key, DefaultTopmost);
			set => Widget.Properties.Set(MacWindow.Topmost_Key, value, DefaultTopmost);
		}

		public override Size Size
		{
			get
			{
				if (!Widget.Loaded)
					return UserPreferredSize;
				return Control.Frame.Size.ToEtoSize();
			}
			set
			{
				UserPreferredSize = value;
				if (PreferredClientSize != null)
				{
					if (value.Width != -1 && value.Height != -1)
						PreferredClientSize = new Size(-1, -1);
					else if (value.Width != -1)
						PreferredClientSize = new Size(-1, PreferredClientSize.Value.Height);
					else if (value.Height != -1)
						PreferredClientSize = new Size(PreferredClientSize.Value.Width, -1);
				}
				if (!SetAutoSize())
				{
					var oldFrame = Control.Frame;
					var newFrame = oldFrame;
					if (value.Width >= 0)
						newFrame.Width = value.Width;
					if (value.Height > 0)
					{
						newFrame.Height = value.Height;
						newFrame.Y = (nfloat)Math.Max(0, oldFrame.Y - (value.Height - oldFrame.Height));
					}
					Control.SetFrame(newFrame, true, AnimateSizeChanges);

				}
			}
		}

		public virtual bool AutoSize
		{
			get { return Widget.Properties.Get<bool>(MacView.AutoSize_Key); }
			set
			{
				if (Widget.Properties.TrySet(MacView.AutoSize_Key, value))
				{
					if (Widget.Loaded && value)
					{
						PerformAutoSize();
					}
				}
			}
		}

		protected bool SetAutoSize()
		{
			var userPreferredSize = UserPreferredSize;
			if (PreferredClientSize != null)
			{
				var preferredClientSize = PreferredClientSize.Value;
				setInitialSize = userPreferredSize.Width == -1 && preferredClientSize.Width == -1;
				setInitialSize |= userPreferredSize.Height == -1 && preferredClientSize.Height == -1;
			}
			else
			{
				setInitialSize = userPreferredSize.Width == -1 || userPreferredSize.Height == -1;
			}

			var ret = AutoSize || setInitialSize;

			if (Widget.Loaded)
			{
				PerformAutoSize();
			}
			return ret;
		}

		private void PerformAutoSize()
		{
			if (AutoSize || setInitialSize)
			{
				setInitialSize = false;
				var availableSize = SizeF.PositiveInfinity;
				var borderSize = GetBorderSize();
				if (UserPreferredSize.Width != -1)
					availableSize.Width = UserPreferredSize.Width - borderSize.Width;
				if (UserPreferredSize.Height != -1)
					availableSize.Height = UserPreferredSize.Height - borderSize.Height;
				var size = GetPreferredSize(availableSize);
				SetSize(size.ToNS());
			}
		}

		public MenuBar Menu
		{
			get
			{
				return menuBar;
			}
			set
			{
				menuBar = value;
				if (Control.IsKeyWindow && !MacWindow.DeferMenuUpdate(this))
					SetMenu();
			}
		}

		void IMacWindowMenu.SetMenu() => SetMenu();

		void IMacWindowMenu.RestoreMenu() => RestoreMenu();

		void SetMenu()
		{
			if (MenuBar != null)
			{
				// if not zero, it's already saved
				if (oldMenu == IntPtr.Zero)
				{
					oldMenu = Messaging.IntPtr_objc_msgSend(NSApplication.SharedApplication.Handle, MacWindow.selMainMenu);
					// don't save the initial menu which macOS creates on startup, or our own menu if macOS still
					// reports it, as restoring it would leave it in place for other windows.
					if (oldMenu == ApplicationHandler.Instance.InitialMenu || oldMenu == (IntPtr)MenuBar.Handle || oldMenu == shownMenu)
						oldMenu = IntPtr.Zero;
					if (oldMenu != IntPtr.Zero)
					{
						// remember old native menu so we can restore it later
						MacExtensions.Retain(oldMenu);
					}
				}

				NSApplication.SharedApplication.MainMenu = MenuBar;
				shownMenu = (IntPtr)MenuBar.Handle;
				RemoveSuperfluousCloseAll();
				ApplyMainMenuLayoutDirection();
			}
			else
			{
				// restore the menu since we no longer have a menu specific to this window.
				RestoreMenu();
			}

		}

		void RestoreMenu()
		{
			if (oldMenu != IntPtr.Zero)
			{
				// Only restore if our menu is still showing. Another window may have set its own since (e.g. when
				// our update was deferred), and restoring ours over it would leave the wrong menu for that window.
				var currentMenu = Messaging.IntPtr_objc_msgSend(NSApplication.SharedApplication.Handle, MacWindow.selMainMenu);
				if (currentMenu == shownMenu)
				{
					Messaging.void_objc_msgSend_IntPtr(NSApplication.SharedApplication.Handle, MacWindow.selSetMainMenu, oldMenu);
					RemoveSuperfluousCloseAll();
					ApplyMainMenuLayoutDirection();
				}
				MacExtensions.Release(oldMenu);
				oldMenu = IntPtr.Zero;
			}
			shownMenu = IntPtr.Zero;
		}

		// the menu bar belongs to the application, and only gets its direction when it changes
		static void ApplyMainMenuLayoutDirection()
		{
			var direction = Application.Instance?.EffectiveLayoutDirection ?? LayoutDirection.LeftToRight;
			NSApplication.SharedApplication.MainMenu?.SetLayoutDirection(direction == LayoutDirection.RightToLeft);
		}

		/// <summary>
		/// Removes the Close All menu item for document-based apps
		/// </summary>
		/// <remarks>
		/// macOS automatically re-adds this back for document based apps, but not for SaveAs/Duplicate
		/// Appears to be a bug (feature) of macOS.
		/// </remarks>
		void RemoveSuperfluousCloseAll()
		{
			var menu = NSApplication.SharedApplication.MainMenu;
			if (menu == null)
				return;
			for (int j = 0; j < menu.Count; j++)
			{
				var item = menu.ItemAt(j);
				if (!item.HasSubmenu)
					continue;
				var submenu = item.Submenu;
				for (int i = 0; i < submenu.Count; i++)
				{
					var submenuItem = submenu.ItemAt(i);
					if (submenuItem.Title == "<<Close All - unlocalized>>" && submenuItem.Action?.Name == "closeAll:")
					{
						submenu.RemoveItemAt(i);
						return;
					}
				}
			}
		}

		public bool CloseWindow(Action<CancelEventArgs> closing = null)
		{
			if (!Widget.Loaded)
				return true;

			IsClosing = true;
			var args = new CancelEventArgs();
			Callback.OnClosing(Widget, args);
			if (!args.Cancel && closing != null)
				closing(args);
			if (!args.Cancel)
			{
				RaiseClosed();
			}
			IsClosing = false;
			return !args.Cancel;
		}

		// AppKit only hides child windows with their parent, so they close with it. They can't cancel it, as one that
		// hides itself instead of closing would then keep its owner open for good.
		internal void RaiseClosed()
		{
			var owned = Application.Instance.Windows
				.Where(r => ReferenceEquals(r.Owner, Widget) && r.Loaded)
				.Select(r => r.Handler)
				.OfType<IMacWindow>()
				.Reverse()
				.ToList();
			foreach (var window in owned)
				window.CloseFromOwner();
			Callback.OnClosed(Widget, EventArgs.Empty);
		}

		void IMacWindow.CloseFromOwner()
		{
			if (!Widget.Loaded || IsClosing)
				return;
			Callback.OnClosing(Widget, new CancelEventArgs());
			CloseControl();
		}

		// closes the native window without raising Closing, its WillClose raises Closed
		protected virtual void CloseControl() => Control.Close();

		bool IsClosing
		{
			get => Widget.Properties.Get<bool>(MacWindow.IsClosing_Key);
			set => Widget.Properties.Set(MacWindow.IsClosing_Key, value);
		}

		public virtual void Close()
		{
			// already closing, let's not cause problems by trying to close twice.
			if (IsClosing)
				return;
			var args = new CancelEventArgs();
			Callback.OnClosing(Widget, args);
			if (!args.Cancel)
				CloseControl();
		}

		public Eto.Forms.ToolBar ToolBar
		{
			get
			{
				return toolBar;
			}
			set
			{
				toolBar = value;
				Control.Toolbar = (NSToolbar)toolBar.ControlObject;
			}
		}

		public Icon Icon
		{
			get { return icon; }
			set
			{
				icon = value;
				// don't really do anything here..  no where to put it
			}
		}

		public override void Focus() => Control.MakeKeyAndOrderFront(Control);

		public string Id { get; set; }

		public Size? PreferredClientSize
		{
			get { return Widget.Properties.Get<Size?>(MacWindow.PreferredClientSize_Key); }
			set { Widget.Properties[MacWindow.PreferredClientSize_Key] = value; }
		}

		public override Size ClientSize
		{
			get { return Control.ContentView.Frame.Size.ToEtoSize(); }
			set
			{
				PreferredClientSize = value;
				if (value.Width != -1 && value.Height != -1)
					UserPreferredSize = new Size(-1, -1);
				else if (value.Width != -1)
					UserPreferredSize = new Size(-1, UserPreferredSize.Height);
				else if (value.Height != -1)
					UserPreferredSize = new Size(UserPreferredSize.Width, -1);
				if (!SetAutoSize())
				{
					Control.SetContentSize(value.ToNS());
				}
			}
		}

		public override bool HasFocus
		{
			get { return Control.IsKeyWindow; }
		}

		public override bool Visible
		{
			get { return Control.IsVisible; }
			set
			{
				if (Visible != value)
				{
					if (!value)
						InternalSetOwner(null, true);
						
					Control.IsVisible = value;
					if (Widget.Loaded && value)
					{
						EnsureOwner();
						FireOnShown();
					}
				}
			}
		}

		public override Cursor Cursor
		{
			get { return base.Cursor; }
			set
			{
				base.Cursor = value;
				CreateCursorRect();
			}
		}

		public virtual Point Location
		{
			get
			{
				if (oldLocation != null)
					return oldLocation.Value;
				if (!Widget.Loaded && InitialLocation != null)
					return InitialLocation.Value;
				return GetLocation();
			}
			set
			{
				if (Widget.Loaded)
					SetLocation(value);
				else
					InitialLocation = value;
				var etoWindow = Control as EtoWindow;
				if (etoWindow != null)
					etoWindow.DisableCenterParent = true;
			}
		}

		public Rectangle Bounds
		{
			get => new Rectangle(Location, Size);
			set
			{
				if (!Widget.Loaded)
				{
					// Window is not shown yet; store the desired size/location to apply on load.
					Size = value.Size;
					Location = value.Location;
					return;
				}
				// Apply the size and location in a single SetFrame call rather than resizing and
				// then moving the window, which would move it twice.
				UserPreferredSize = value.Size;
				if (Control is EtoWindow etoWindow)
					etoWindow.DisableCenterParent = true;
				// location is relative to the top left of the main screen; translate to a bottom-left origin frame
				var mainFrame = NSScreen.Screens[0].Frame;
				var frame = new CGRect((nfloat)value.X, mainFrame.Height - value.Y - value.Height, (nfloat)value.Width, (nfloat)value.Height);
				Control.SetFrame(frame, true, AnimateSizeChanges);
			}
		}

		private Point GetLocation()
		{
			// translate location relative to the top left corner of main screen
			var mainFrame = NSScreen.Screens[0].Frame;
			var frame = Control.Frame;
			return new Point((int)frame.X, (int)(mainFrame.Height - frame.Y - frame.Height));
		}

		void SetLocation(Point value)
		{
			// location is relative to the main screen, translate to bottom left, inversed
			var mainFrame = NSScreen.Screens[0].Frame;
			var frame = Control.Frame;
			var point = new CGPoint((nfloat)value.X, (nfloat)(mainFrame.Height - value.Y));
			if (Control.Screen == null)
			{
				// ensure that the control lands on a screen
				point.X = (nfloat)Math.Min(Math.Max(mainFrame.X, point.X), mainFrame.Right - frame.Width);
				point.Y = (nfloat)Math.Min(Math.Max(mainFrame.Y, point.Y), mainFrame.Bottom - frame.Height);
			}
			Control.SetFrameTopLeftPoint(point);
		}

		public WindowState WindowState
		{
			get
			{
				if (initialState != null)
					return initialState.Value;
				if (exitFullScreenState != null)
					return exitFullScreenState.Value;
				if (Control.StyleMask.HasFlag(NSWindowStyle.FullScreenWindow))
					return WindowState.FullScreen;
				if (Control.IsMiniaturized)
					return WindowState.Minimized;
				if (Control.IsZoomed)
					return WindowState.Maximized;
				return WindowState.Normal;
			}
			set
			{
				if (!Widget.Loaded)
				{
					initialState = value;
					Callback.OnWindowStateChanged(Widget, EventArgs.Empty);
					return;
				}
				if (value == WindowState.FullScreen)
				{
					exitFullScreenState = null;
					EnterFullScreen();
					return;
				}
				if (exitFullScreenState != null)
				{
					// still leaving full screen, so apply the latest state once it's done
					exitFullScreenState = value;
					return;
				}
				if (Control.StyleMask.HasFlag(NSWindowStyle.FullScreenWindow))
				{
					// zooming during the exit animation raises a second state change, and minimizing gets undone by it
					exitFullScreenState = value;
					Control.ToggleFullScreen(Control);
					if (value != WindowState.Minimized)
						Application.Instance.AsyncInvoke(() => Control.OrderFront(Control));
					return;
				}
				switch (value)
				{
					case WindowState.Maximized:
						if (Control.IsMiniaturized)
							Control.Deminiaturize(Control);
						if (!Control.IsZoomed)
							Control.PerformZoom(Control);
						break;
					case WindowState.Minimized:
						if (!Control.IsMiniaturized)
							Control.Miniaturize(Control);
						break;
					case WindowState.Normal:
						if (Control.IsZoomed)
							Control.Zoom(Control);
						if (Control.IsMiniaturized)
							Control.Deminiaturize(Control);
						break;
				}
			}
		}

		public Rectangle RestoreBounds
		{
			get { return WindowState == WindowState.Normal ? Widget.Bounds : restoreBounds ?? Widget.Bounds; }
			set { restoreBounds = value; }
		}

		public double Opacity
		{
			get { return Control.IsOpaque ? 1.0 : Control.AlphaValue; }
			set
			{
				Control.IsOpaque = Math.Abs(value - 1.0) < 0.01f;
				Control.AlphaValue = (float)value;
			}
		}

		public bool AnimateSizeChanges
		{
			get => Widget.Properties.Get<bool>(MacWindow.AnimateSizeChanges_Key);
			set => Widget.Properties.Set(MacWindow.AnimateSizeChanges_Key, value);
		}

		protected override void Initialize()
		{
			base.Initialize();

			if (!Widget.IsAttached)
			{
				// need to send Got/LostFocus to child when window Got/LostFocus is called
				HandleEvent(Window.LostFocusEvent);
				HandleEvent(Window.GotFocusEvent);
			}
		}

		public override void OnLoad(EventArgs e)
		{
			if (!Widget.IsAttached)
			{
				PerformAutoSize();
				PositionWindow();
			}
			base.OnLoad(e);
			if (MonitorKeys)
				RegisterKeyMonitor();
		}

		Size GetBorderSize()
		{
			return Control.FrameRectFor(CGRect.Empty).Size.ToEtoSize();
		}

		protected override void FireOnShown()
		{
			Control.ContentView.LayoutSubtreeIfNeeded();
			base.FireOnShown();
		}

		public override void OnLoadComplete(EventArgs e)
		{
			base.OnLoadComplete(e);
			if (!Widget.IsAttached)
			{
				if (initialState != null)
				{
					WindowState = initialState.Value;
					initialState = null;
					Callback.OnSizeChanged(Widget, EventArgs.Empty);
				}
				else if (!setInitialSize)
					Callback.OnSizeChanged(Widget, EventArgs.Empty);
			}
		}

		protected virtual void PositionWindow()
		{
			if (InitialLocation != null)
			{
				SetLocation(InitialLocation.Value);
				InitialLocation = null;
			}
			else
				Control.Center();
		}

		#region IMacContainer implementation

		void SetSize(CGSize newSize)
		{
			if (MinimumSize != Size.Empty)
			{
				newSize.Width = (nfloat)Math.Max(newSize.Width, MinimumSize.Width);
				newSize.Height = (nfloat)Math.Max(newSize.Height, MinimumSize.Height);
			}

			var frame = Control.Frame;
			frame.Y += frame.Height - newSize.Height;
			frame.Size = newSize;
			Control.SetFrame(frame, Widget.Loaded, AnimateSizeChanges);
		}

		#endregion

		int DisableAutoSize
		{
			get => Widget.Properties.Get<int>(MacWindow.DisableAutoSize_Key);
			set => Widget.Properties.Set(MacWindow.DisableAutoSize_Key, value);
		}

		public override void InvalidateMeasure()
		{
			base.InvalidateMeasure();
			if (Widget.Loaded && AutoSize && !Widget.IsSuspended && DisableAutoSize == 0)
			{
				DisableAutoSize++; // prevent recursion
				PerformAutoSize();
				DisableAutoSize--;
			}
		}

		#region IMacWindow implementation

		Rectangle? IMacWindow.RestoreBounds
		{
			get
			{
				return restoreBounds;
			}
			set
			{
				restoreBounds = value;
			}
		}

		Window IMacWindow.Widget => Widget;

		NSWindow IMacWindow.Control => Control;

		#endregion

		public Screen Screen
		{
			get
			{
				var screen = Control.Screen;
				return screen != null ? new Screen(new ScreenHandler(screen)) : null;
			}
		}

		public virtual WindowStyle WindowStyle
		{
			get { return Control.StyleMask.ToEtoWindowStyle(); }
			set
			{
				if (Control.RespondsToSelector(MacWindow.selSetStyleMask))
				{
					var newStyleMask = value.ToNS(Control.StyleMask);
					var title = Title;
					//Control.StyleMask = 0; // only way to reset titled??
					Control.StyleMask = newStyleMask;
					Title = title; // gets cleared here.. ugh.

					// don't use animation when there's no border.
					if (value == WindowStyle.None && Control.AnimationBehavior == NSWindowAnimationBehavior.Default)
						Control.AnimationBehavior = NSWindowAnimationBehavior.None;
				}
			}
		}

		public void BringToFront()
		{
			Control.OrderFront(Control);
		}

		public void SendToBack()
		{
			// resign key window.  This does not set another window as key, so we do it below to match other platforms.
			Control.ResignKeyWindow();

			// using NSApplication.SharedApplication.Windows is not recommended apparently as it can prevent windows from properly closing/disposing.

			// find the visible window ordered before this one, and make it key
			var arrPtr = Messaging.IntPtr_objc_msgSend(NSApplication.SharedApplication.Handle, MacWindow.selWindows_Handle);
			if (arrPtr != IntPtr.Zero)
			{
				var thisWindowHandle = Control.Handle;
				var lastWindowHandle = IntPtr.Zero;
				var count = Messaging.nuint_objc_msgSend(arrPtr, MacWindow.selCount_Handle);
				for (nuint i = 0; i < count; i++)
				{
					var windowHandle = Messaging.IntPtr_objc_msgSend_nuint(arrPtr, MacWindow.selObjectAtIndex_Handle, i);
					if (windowHandle == thisWindowHandle)
					{
						// found this window, set the last visible as key
						if (lastWindowHandle != IntPtr.Zero)
							Messaging.void_objc_msgSend(lastWindowHandle, MacWindow.selMakeKeyWindow_Handle);
						break;
					}
					// only set as last if it is visible
					if (Messaging.bool_objc_msgSend(windowHandle, MacWindow.selIsVisible_Handle))
						lastWindowHandle = windowHandle;
				}
			}

			/* the above does this but in a less dangerous/leaky way.
			var window = NSApplication.SharedApplication.Windows.FirstOrDefault(r => r.IsVisible && r != Control);
			if (window != null)
				window.MakeKeyWindow();
			/**/

			// order back after finding the window to set as key
			Control.OrderBack(Control);
		}

		protected virtual bool DefaultSetAsChildWindow => false;

		/// <summary>
		/// Gets or sets a value indicating that this window should be set as a child of its owner.
		/// When it is a child, it will move with the owner.
		/// This is useful when you want a modal dialog to move with the window, or to disable this
		/// feature for forms with the owner set.
		/// </summary>
		public bool SetAsChildWindow
		{
			get => Widget.Properties.Get<bool>(MacWindow.SetAsChildWindow_Key, DefaultSetAsChildWindow);
			set => Widget.Properties.Set(MacWindow.SetAsChildWindow_Key, value, DefaultSetAsChildWindow);
		}

		protected bool EnsureOwner() => InternalSetOwner(Widget.Owner, true);

		public virtual void SetOwner(Window owner) => InternalSetOwner(owner, false);

		internal bool InternalSetOwner(Window owner, bool force)
		{
			bool result = false;
			if (SetAsChildWindow && Widget.Loaded)
			{
				// ensure we don't double subscribe to this event
				// since this can get called multiple times
				Widget.GotFocus -= HandleGotFocusAsChild;
				
				if (owner != null && (Visible || force))
				{
					var macWindow = owner.Handler as IMacWindow;
					if (macWindow != null && !IsOnSameSpace(macWindow.Control))
					{
						// child windows are hidden when on a different screen than their parent, so detach until it comes back
						Control.ParentWindow?.RemoveChildWindow(Control);
					}
					else if (macWindow != null && macWindow.Control.TabbedWindows?.Contains(Control) != true)
					{
						macWindow.Control.AddChildWindow(Control, NSWindowOrderingMode.Above);
						OnSetAsChildWindow();
						result = true;
					}
					Widget.GotFocus += HandleGotFocusAsChild;
				}
				else
				{
					var parentWindow = Control.ParentWindow;
					if (parentWindow != null)
						parentWindow.RemoveChildWindow(Control);
				}
			}
			return result;
		}

		bool IsOnSameSpace(NSWindow ownerWindow)
		{
			if (!NSScreen.ScreensHaveSeparateSpaces())
				return true;
			var screen = Control.Screen;
			var ownerScreen = ownerWindow.Screen;
			return screen == null || ownerScreen == null || Equals(screen, ownerScreen);
		}

		static void HandleDidChangeScreen(object sender, EventArgs e)
		{
			var handler = GetHandler(sender) as MacWindow<TControl, TWidget, TCallback>;
			if (handler != null && handler.Control.IsVisible)
				handler.EnsureOwner();
		}

		void HandleGotFocusAsChild(object sender, EventArgs e)
		{
			// The owner may have moved to our screen since we were detached
			if (Control.ParentWindow == null)
			{
				EnsureOwner();
				return;
			}

			// When there are multiple modeless child windows, clicking on one doesn't bring it to front
			// so, we remove then re-add the child window to get it to come above again.
			var parentWindow = Control.ParentWindow;
			var childWindows = parentWindow?.ChildWindows;

			// .. only if it isn't already the last child window
			if (parentWindow != null && childWindows?.Length > 1 && !Equals(Control.Handle, childWindows[childWindows.Length - 1].Handle))
			{
				parentWindow.RemoveChildWindow(Control);
				parentWindow.AddChildWindow(Control, NSWindowOrderingMode.Above);
			}
		}

		internal virtual void OnSetAsChildWindow()
		{
			if (WantsTopmost && Control.Level != TopmostWindowLevel)
				Control.Level = TopmostWindowLevel;
		}

		public float LogicalPixelSize => Screen?.LogicalPixelSize ?? 1f;

		public bool FullSizeContentView
		{
			get => Control.StyleMask.HasFlag(NSWindowStyle.FullSizeContentView);
			set
			{
				if (value)
				{
					Control.TitleVisibility = NSWindowTitleVisibility.Hidden;
					Control.TitlebarAppearsTransparent = true;
					Control.StyleMask |= NSWindowStyle.FullSizeContentView;
				}
				else
				{
					Control.TitleVisibility = NSWindowTitleVisibility.Visible;
					Control.TitlebarAppearsTransparent = false;
					Control.StyleMask &= ~NSWindowStyle.FullSizeContentView;
				}
			}
		}

		bool MonitorKeys
		{
			get => Widget.Properties.Get<bool>(MacWindow.MonitorKeys_Key);
			set => Widget.Properties.Set(MacWindow.MonitorKeys_Key, value);
		}

		NSObject KeyMonitor
		{
			get => Widget.Properties.Get<NSObject>(MacWindow.KeyMonitor_Key);
			set => Widget.Properties.Set(MacWindow.KeyMonitor_Key, value);
		}

		/// <summary>
		/// Key events go to the first responder and never bubble anywhere Eto can see them, so a local
		/// event monitor is the only way to notice keys going to content hosted in the window. Both
		/// preview key events share one monitor; raising a callback nobody subscribed to is harmless.
		/// </summary>
		/// <remarks>
		/// AppKit holds the monitor block, and with it this handler, so it is deferred until the window
		/// is loaded and removed again when it unloads. A window that is never shown never installs a
		/// monitor, and one that is closed lets go without waiting for a Dispose that may never come.
		/// </remarks>
		void AttachKeyMonitor()
		{
			MonitorKeys = true;
			if (Widget.Loaded)
				RegisterKeyMonitor();
		}

		void RegisterKeyMonitor()
		{
			if (KeyMonitor != null)
				return;
			KeyMonitor = NSEvent.AddLocalMonitorForEventsMatchingMask(NSEventMask.KeyDown | NSEventMask.KeyUp, theEvent =>
			{
				// only keys headed for this window, and always hand the event back untouched so the
				// responder chain still gets it
				if (theEvent != null && theEvent.Window == Control)
				{
					var key = KeyMap.MapKey(theEvent.KeyCode, theEvent.ModifierFlags);
					if (theEvent.Type == NSEventType.KeyDown)
						Callback.OnPreviewKeyDown(Widget, new KeyMonitorEventArgs(key, KeyEventType.KeyDown));
					else
						Callback.OnPreviewKeyUp(Widget, new KeyMonitorEventArgs(key, KeyEventType.KeyUp));
				}
				return theEvent;
			});
		}

		void DetachKeyMonitor()
		{
			var monitor = KeyMonitor;
			if (monitor == null)
				return;
			NSEvent.RemoveMonitor(monitor);
			KeyMonitor = null;
		}

		public override bool DetachEvent(string id)
		{
			switch (id)
			{
				case Window.PreviewKeyDownEvent:
				case Window.PreviewKeyUpEvent:
					// one monitor serves both, so only give it up when neither is still wanted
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

		public override void OnUnLoad(EventArgs e)
		{
			base.OnUnLoad(e);
			DetachKeyMonitor();
		}

		protected override void Dispose(bool disposing)
		{
			DetachKeyMonitor();

			if (disposing && Widget.Loaded)
			{
				// we can't cancel closing in this case, so don't bother firing the closing event
				Control.Close();
			}
			base.Dispose(disposing);
		}
	}
}
