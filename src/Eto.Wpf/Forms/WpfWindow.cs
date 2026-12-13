using Eto.Wpf.CustomControls;
using Eto.Wpf.Drawing;
using Eto.Wpf.Forms.Menu;
using System.Windows.Input;
using System.Windows.Threading;

namespace Eto.Wpf.Forms
{
	public interface IWpfWindow
	{
		sw.Window Control { get; }

		void SetOwnerFor(sw.Window child);

		/// <summary>
		/// Raises Closing on the window and the windows it owns because its owner is closing, which can't be cancelled.
		/// </summary>
#if NET
		void RaiseClosingFromOwner() { }
#else
		void RaiseClosingFromOwner();
#endif
	}

	public interface IWpfValidateBinding
	{
		void Validate();
	}

	static class WpfWindow
	{
		internal static readonly object MovableByWindowBackground_Key = new object();
		internal static EventInfo dpiChangedEvent = typeof(sw.Window).GetEvent("DpiChanged");
		internal static readonly object LastPixelSize_Key = new object();
		internal static readonly object IsClosing_Key = new object();
		internal static readonly object LocationSet_Key = new object();
		internal static readonly object Minimizable_Key = new object();
		internal static readonly object Maximizable_Key = new object();
		internal static readonly object Closeable_Key = new object();
		internal static readonly object Resizable_Key = new object();
		internal static readonly object Icon_Key = new object();
		internal static readonly object ShowSystemMenu_Key = new object();
		internal static readonly object DidBlurBehindWindow_Key = new object();
		internal static readonly object MonitorKeys_Key = new object();
		internal static readonly object KeyMonitor_Key = new object();
		internal static readonly object AllowFullScreenToggle_Key = new object();
		internal static readonly object ShowShadow_Key = new object();

		const int WM_DWMCOMPOSITIONCHANGED = 0x031E;

		[DllImport("dwmapi.dll")]
		static extern int DwmIsCompositionEnabled(out bool enabled);

		/// <summary>
		/// Add after setting a WindowChrome, as hooks added later run first.
		/// </summary>
		internal static readonly swin.HwndSourceHook CompositionChangedHook = CompositionChangedHookProc;

		static IntPtr CompositionChangedHookProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
		{
			// WindowChrome drops its glass frame when told composition is off, then extends it again on the next
			// change, which throws if DWM isn't ready yet (e.g. while it restarts after a display driver reset).
			// Hiding the "off" notification means it never has to re-extend.
			if (msg == WM_DWMCOMPOSITIONCHANGED && (DwmIsCompositionEnabled(out var enabled) != 0 || !enabled))
				handled = true;
			return IntPtr.Zero;
		}
	}
	
	public class EtoWindowContent : swc.DockPanel
	{
		
	}

	public abstract class WpfWindow<TControl, TWidget, TCallback> : WpfPanel<TControl, TWidget, TCallback>, Window.IHandler, IWpfWindow, IInputBindingHost, Win32.KeyMonitor.ITarget
		where TControl : sw.Window
		where TWidget : Window
		where TCallback : Window.ICallback
	{
		MenuBar menu;
		Eto.Forms.ToolBar toolBar;
		swc.DockPanel main;
		swc.ContentControl menuHolder;
		swc.ContentControl toolBarHolder;
		protected swc.DockPanel content;
		Size? initialClientSize;
		PerMonitorDpiHelper dpiHelper;
		Point? initialLocation;
		bool isSourceInitialized;

		public bool IsSourceInitialized => isSourceInitialized;

		protected virtual bool IsAttached => false;

		sw.Interop.WindowInteropHelper windowInterop;
		
		public override IntPtr NativeHandle
		{
			get
			{
				if (windowInterop == null)
				{
					windowInterop = new sw.Interop.WindowInteropHelper(Control);
					windowInterop.EnsureHandle();
				}
				return windowInterop.Handle;
			}
		}
		
		public static bool EnablePerMonitorDpiSupport { get; set; } = true;

		public swc.DockPanel ContentPanel { get { return content; } }

		public swc.DockPanel MainPanel { get { return main; } }

		protected override sw.FrameworkElement KeyEventControl => main;

		// main is only in the route when something inside the window has keyboard focus, so hook the
		// window itself as well to get the keys when focus is on the window.
		protected override sw.FrameworkElement FallbackKeyEventControl => Control;

		public bool MovableByWindowBackground
		{
			get => Widget.Properties.Get<bool>(WpfWindow.MovableByWindowBackground_Key);
			set
			{
				if (Widget.Properties.TrySet(WpfWindow.MovableByWindowBackground_Key, value))
				{
					HandleEvent(Eto.Forms.Control.MouseDownEvent);
				}
			}
		}

		protected override void HandleMouseDown(object sender, MouseButtonEventArgs e)
		{
			base.HandleMouseDown(sender, e);
			if (!e.Handled && MovableByWindowBackground && e.GetEtoButtons() == MouseButtons.Primary)
			{
				// mouse could be captured by something else, so we release it here to ensure the DragMove works.
				// we only get here if no control has handled the mouse down event.
				swi.Mouse.Captured?.ReleaseMouseCapture();

				Control.DragMove();
				e.Handled = true;
			}
		}

		protected override void Initialize()
		{
			if (IsAttached)
				return;
			content = new EtoWindowContent();
			UseShellDropManager = true;

			base.Initialize();
			Control.SizeToContent = sw.SizeToContent.WidthAndHeight;
			Control.SnapsToDevicePixels = true;
			Control.UseLayoutRounding = true;
			main = new swc.DockPanel();
			menuHolder = new swc.ContentControl { IsTabStop = false };
			toolBarHolder = new swc.ContentControl { IsTabStop = false };
			swc.DockPanel.SetDock(menuHolder, swc.Dock.Top);
			swc.DockPanel.SetDock(toolBarHolder, swc.Dock.Top);
			main.Children.Add(menuHolder);
			main.Children.Add(toolBarHolder);
			main.Children.Add(content);
			Control.Content = main;
			Control.SourceInitialized += (sender, e) => OnSourceInitialized();
			Control.Loaded += Control_Loaded;
			Control.IsEnabledChanged += Control_IsEnabledChanged;
			Control.PreviewKeyDown += (sender, e) =>
			{
				// need to call validate on the input bindings before trying to execute them
				foreach (var binding in Control.InputBindings.Cast<swi.InputBinding>().Select(r => r.Command).OfType<IWpfValidateBinding>())
				{
					binding.Validate();
				}
			};
			Control.SizeChanged += Control_SizeChanged;
			// must be before any WindowStateChanged handler so the state is correct when it is raised
			Control.StateChanged += Control_StateChanged;
		}

		protected virtual void OnSourceInitialized()
		{
			isSourceInitialized = true;

			SetWindowChrome();
			SetBlurBehind();

			if (!Minimizable || !Maximizable)
			{
				SetResizeMode();
			}
			
			SetSystemMenu();

			if (initialLocation != null)
			{
				SetLocation(initialLocation.Value);
				initialLocation = null;
			}

			UpdateMinimumTrackingSize();
		}

		/// <summary>
		/// Refreshes the minimum size WPF allows the window to be sized to.
		/// </summary>
		/// <remarks>
		/// WPF caches the minimum tracking size of the window (which it uses as a lower bound when sizing to
		/// content) from the system metrics before the window is created. Those metrics are for a window with a
		/// border at the system dpi, so a borderless window could never be smaller than that even though Windows
		/// allows it to be. Resizing the window to its current size makes Windows send a WM_GETMINMAXINFO with
		/// the actual values for this window, which WPF then uses instead.
		/// </remarks>
		void UpdateMinimumTrackingSize()
		{
			if (IsAttached)
				return;

			var handle = NativeHandle;
			if (handle == IntPtr.Zero)
				return;

			Win32.ExecuteInDpiAwarenessContext(() =>
			{
				if (Win32.GetWindowRect(handle, out var rect))
				{
					// note: must not use SWP.NOSIZE or SWP.NOSENDCHANGING, otherwise WM_GETMINMAXINFO is not sent
					Win32.SetWindowPos(handle, IntPtr.Zero, 0, 0, rect.width, rect.height, Win32.SWP.NOMOVE | Win32.SWP.NOZORDER | Win32.SWP.NOACTIVATE);
				}
				return true;
			});
		}

		private IntPtr HookProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
		{
			if (msg == 0x0084 /*WM_NCHITTEST*/ )
			{
				// This prevents a crash in WindowChromeWorker._HandleNCHitTest with some mouse drivers
				// See https://github.com/dotnet/wpf/issues/6777 for more information
				// This was fixed in .NET 8 but this is here to avoid the crash in .NET Framework 4.8 and .NET 7.
				try
				{
					lParam.ToInt32();
				}
				catch (OverflowException)
				{
					handled = true;
				}
			}
			return IntPtr.Zero;
		}

		swin.HwndSource HwndSource => sw.PresentationSource.FromVisual(Control) as swin.HwndSource;

		private void Control_Loaded(object sender, sw.RoutedEventArgs e)
		{
			SetMinimumSize();
			if (initialClientSize != null)
			{
				initialClientSize = null;
				SetContentSize();
			}

			// Set sizing mode - if it is set to manual before here it will be visible before it is loaded
			// which we do not want.
			SetSizeToContent();
			if (Control.ShowActivated)
				MoveFocusToContent();

			HwndSource?.AddHook(HookProc);

			if (FireOnLoadComplete)
				Callback.OnLoadComplete(Widget, EventArgs.Empty);
		}

		void MoveFocusToContent()
		{
			// When the last input was a key press, WPF shows the tooltip of the control that gets focus here as if
			// the user tabbed to it. It only checks whether tooltips are enabled as focus arrives.
			var suppressed = new List<(sw.DependencyObject element, object value)>();
			void SuppressToolTip(object sender, KeyboardFocusChangedEventArgs e)
			{
				if (e.NewFocus is sw.DependencyObject element)
				{
					var value = element.ReadLocalValue(swc.ToolTipService.IsEnabledProperty);
					if (value != sw.DependencyProperty.UnsetValue && value is not bool)
						return; // leave bindings alone
					suppressed.Add((element, value));
					swc.ToolTipService.SetIsEnabled(element, false);
				}
			}

			Control.PreviewGotKeyboardFocus += SuppressToolTip;
			try
			{
				Control.MoveFocus(new swi.TraversalRequest(swi.FocusNavigationDirection.Next));
			}
			finally
			{
				Control.PreviewGotKeyboardFocus -= SuppressToolTip;
				for (int i = suppressed.Count - 1; i >= 0; i--)
				{
					var (element, value) = suppressed[i];
					if (value == sw.DependencyProperty.UnsetValue)
						element.ClearValue(swc.ToolTipService.IsEnabledProperty);
					else
						element.SetValue(swc.ToolTipService.IsEnabledProperty, value);
				}
			}
		}

		private void Control_IsEnabledChanged(object sender, sw.DependencyPropertyChangedEventArgs e)
		{
			// WPF clears the keyboard focus when a window gets disabled, but does not restore it when
			// the window is enabled again. A window with nothing focused inside it gets no keyboard
			// input at all (not even at the window itself), so focus has to be moved back into it.
			// Which control ends up with it is not preserved, same as the other platforms.
			if (Control.IsEnabled && Control.IsActive && !Control.IsKeyboardFocusWithin)
			{
				// The window itself is focused rather than a control in it, as focusing a control would
				// look to the user as if they had tabbed to it, showing its tooltip and focus visual.
				// Clearing the focus scope's element is what keeps Focus() from delegating to whatever
				// was focused before.
				swi.FocusManager.SetFocusedElement(Control, null);
				Control.Focus();
			}
		}	

		protected bool FireOnLoadComplete { get; set; }

		private void Control_SizeChanged(object sender, sw.SizeChangedEventArgs e)
		{
			if (Widget.Loaded && Control.SizeToContent == sw.SizeToContent.Manual)
				Widget.Properties.Set(AutoSize_Key, false);
		}

		public bool UseShellDropManager
		{
			get => Widget.Properties.Get<WpfShellDropBehavior>(typeof(WpfShellDropBehavior)) != null;
			set
			{
				if (value != UseShellDropManager)
				{
					if (value)
						Widget.Properties.TrySet(typeof(WpfShellDropBehavior), new WpfShellDropBehavior(Control));
					else
					{
						var shellDrop = Widget.Properties.Get<WpfShellDropBehavior>(typeof(WpfShellDropBehavior));
						shellDrop.Detatch();
						Widget.Properties.Remove(typeof(WpfShellDropBehavior));
					}
				}
			}
		}

		void SetupPerMonitorDpi()
		{
			if (EnablePerMonitorDpiSupport && dpiHelper == null && Win32.PerMonitorDpiSupported)
			{
				dpiHelper = new PerMonitorDpiHelper(Control);

				if (!PerMonitorDpiHelper.BuiltInPerMonitorSupported)
					dpiHelper.ScaleChanged += (sender, e) => SetMinimumSize();
			}
		}

		protected override void SetContentScale(bool xscale, bool yscale)
		{
			base.SetContentScale(true, true);
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case Eto.Forms.Control.ShownEvent:
					Control.IsVisibleChanged += (sender, e) =>
					{
						if ((bool)e.NewValue)
						{
							// this is a trick to achieve similar behaviour as in WinForms
							// (IsVisibleChanged triggers too early, we want it after measure-lay-render)
							Control.Dispatcher.BeginInvoke(new Action(() =>
							{
								if (Widget.IsDisposed)
									return;
								Callback.OnShown(Widget, EventArgs.Empty);
								
							}),
							sw.Threading.DispatcherPriority.ContextIdle, null);
						}
					};
					break;
				case Window.ClosedEvent:
					Control.Closed += delegate
					{
						Callback.OnClosed(Widget, EventArgs.Empty);
					};
					break;
				case Window.ClosingEvent:
					Control.Closing += Control_Closing;
					break;
				case Window.WindowStateChangedEvent:
					Control.StateChanged += (sender, e) =>
					{
						if (!changingFullScreen)
							Callback.OnWindowStateChanged(Widget, EventArgs.Empty);
					};
					break;
				case Eto.Forms.Control.GotFocusEvent:
					Control.Activated += (sender, e) => Callback.OnGotFocus(Widget, EventArgs.Empty);
					break;
				case Eto.Forms.Control.LostFocusEvent:
					// Use AsyncInvoke here otherwise calling Close() during LostFocus does not work as expected
					// and can lead to the z-order of windows not being correct.
					// Closing and disposing a window in the same turn queues this after the dispose, so skip it then.
					Control.Deactivated += (sender, e) => Application.Instance.AsyncInvoke(() =>
					{
						if (!Widget.IsDisposed)
							Callback.OnLostFocus(Widget, EventArgs.Empty);
					});
					break;
				case Window.LocationChangedEvent:
					Control.LocationChanged += (sender, e) => Callback.OnLocationChanged(Widget, EventArgs.Empty);
					break;
				case Window.PreviewKeyDownEvent:
				case Window.PreviewKeyUpEvent:
					AttachKeyMonitor();
					break;
				case Window.LogicalPixelSizeChangedEvent:
					if (PerMonitorDpiHelper.BuiltInPerMonitorSupported && WpfWindow.dpiChangedEvent != null) // .NET 4.6.2 support!
					{
						var method = typeof(WpfWindow<TControl, TWidget, TCallback>).GetMethod(nameof(HandleLogicalPixelSizeChanged), BindingFlags.Instance | BindingFlags.NonPublic);
						WpfWindow.dpiChangedEvent.AddEventHandler(Control, Delegate.CreateDelegate(WpfWindow.dpiChangedEvent.EventHandlerType, this, method));
						break;
					}
					SetupPerMonitorDpi();
					if (dpiHelper != null)
						dpiHelper.ScaleChanged += HandleLogicalPixelSizeChanged;
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		bool IsClosing
		{
			get => Widget.Properties.Get<bool>(WpfWindow.IsClosing_Key);
			set => Widget.Properties.Set(WpfWindow.IsClosing_Key, value);
		}

		private void Control_Closing(object sender, CancelEventArgs e)
		{
			IsClosing = true;
			var args = new CancelEventArgs { Cancel = e.Cancel };
			Callback.OnClosing(Widget, args);
			e.Cancel = args.Cancel;
			IsClosing = !e.Cancel;
			if (!e.Cancel)
			{
				RaiseOwnedClosing();
				InternalClosing();
			}
		}

		// WPF closes owned windows with their owner without raising their Closing. They can't cancel it, as one that
		// hides itself instead of closing would then keep its owner open for good.
		void RaiseOwnedClosing()
		{
			var owned = Application.Instance.Windows
				.Where(r => ReferenceEquals(r.Owner, Widget) && r.Loaded)
				.Select(r => r.Handler)
				.OfType<IWpfWindow>()
				.Reverse()
				.ToList();
			foreach (var window in owned)
				window.RaiseClosingFromOwner();
		}

		void IWpfWindow.RaiseClosingFromOwner()
		{
			Callback.OnClosing(Widget, new CancelEventArgs());
			RaiseOwnedClosing();
		}

		float LastPixelSize
		{
			get => Widget.Properties.Get<float>(WpfWindow.LastPixelSize_Key);
			set => Widget.Properties.Set(WpfWindow.LastPixelSize_Key, value);
		}

		void HandleLogicalPixelSizeChanged(object sender, EventArgs e)
		{
			if (LastPixelSize != LogicalPixelSize)
			{
				Callback.OnLogicalPixelSizeChanged(Widget, EventArgs.Empty);
				LastPixelSize = LogicalPixelSize;
			}
		}

		public override void OnLoad(EventArgs e)
		{
			base.OnLoad(e);
			SetScale(false, false);
			SetupPerMonitorDpi();
			if (MonitorKeys)
				RegisterKeyMonitor();
		}

		protected virtual void UpdateClientSize(Size size)
		{
			if (IsAttached)
				return;

			Control.SizeToContent = sw.SizeToContent.Manual;
			var xdiff = Control.ActualWidth - content.ActualWidth;
			var ydiff = Control.ActualHeight - content.ActualHeight;
			Control.Width = size.Width + xdiff;
			Control.Height = size.Height + ydiff;
		}

		protected override void SetSize()
		{
			if (IsAttached)
				return;

			SetSizeToContent();

			var size = UserPreferredSize;

			// don't set the minimum size of a window, just the preferred size
			ContainerControl.Width = size.Width;
			ContainerControl.Height = size.Height;
			SetMinimumSize();
		}

		private void SetSizeToContent()
		{
			sw.SizeToContent sizing;
			if (Control.IsLoaded && !AutoSize)
			{
				sizing = sw.SizeToContent.Manual;
			}
			else if (Control.WindowState == sw.WindowState.Maximized)
			{
				sizing = sw.SizeToContent.Manual;
			}
			else
			{
				var size = UserPreferredSize;
				if (double.IsNaN(size.Width) && double.IsNaN(size.Height))
					sizing = sw.SizeToContent.WidthAndHeight;
				else if (double.IsNaN(size.Width))
					sizing = sw.SizeToContent.Width;
				else if (double.IsNaN(size.Height))
					sizing = sw.SizeToContent.Height;
				else
				{
					Widget.Properties.Set(AutoSize_Key, false);
					sizing = sw.SizeToContent.Manual;
				}
			}

			// If we set it to manual before loaded, it gets shown before Loaded event fires,
			// which we do not want.
			if (sizing == sw.SizeToContent.Manual && !Control.IsLoaded)
				return;

			Control.SizeToContent = sizing;
			Control.InvalidateMeasure();
			Control.UpdateLayout();
		}

		static readonly object AutoSize_Key = new object();

		public virtual bool AutoSize
		{
			get => Widget.Properties.Get<bool>(AutoSize_Key);
			set
			{
				if (Widget.Properties.TrySet(AutoSize_Key, value))
				{
					SetSizeToContent();
				}
			}
		}

		void SetMinimumSize()
		{
			if (IsAttached)
				return;

			// can't use WpfScale reliably until it is loaded
			if (!Control.IsLoaded)
				return;
			ContainerControl.MinWidth = MinimumSize.Width * WpfScale;
			ContainerControl.MinHeight = MinimumSize.Height * WpfScale;
		}

		public Eto.Forms.ToolBar ToolBar
		{
			get { return toolBar; }
			set
			{
				if (IsAttached)
					throw new NotSupportedException();

				toolBar = value;
				toolBarHolder.Content = toolBar != null ? toolBar.ControlObject : null;
			}
		}
		
		protected virtual void InternalClosing()
		{
		}

		public void Close()
		{
			// prevent crash if we call this more than once..
			if (!IsClosing)
				Control.Close();
		}

		public MenuBar Menu
		{
			get { return menu; }
			set
			{
				if (IsAttached)
					throw new NotSupportedException();
				menu = value;
				Control.InputBindings.Clear();
				if (menu != null)
				{
					var handler = (MenuBarHandler)menu.Handler;
					menuHolder.Content = handler.Control;
					Control.InputBindings.AddKeyBindings(handler.Control.Items);
				}
				else
				{
					menuHolder.Content = null;
				}
			}
		}

		public override SizeF GetPreferredSize(SizeF availableSize)
		{
			var preferred = UserPreferredSize;
			var available = preferred.IfNaN(availableSize.ToWpf());

			SizeF desired;
			if (!Control.IsLoaded)
			{
				var oldSizeToContent = Control.SizeToContent;
				var oldVisibility = Control.Visibility;
				var _ = NativeHandle; // Ensure SourceInitialized is triggered
				Control.SizeToContent = sw.SizeToContent.WidthAndHeight;
				Control.Visibility = sw.Visibility.Hidden; // Set to hidden (instead of Collapsed)
				Control.Measure(available);
				desired = Control.DesiredSize.ToEto();
				Control.Visibility = oldVisibility;
				Control.SizeToContent = oldSizeToContent;
			}
			else
			{
				Control.Measure(available);
				desired = Control.DesiredSize.ToEto();
			}
			desired = SizeF.Max(MinimumSize, desired);
			if (!double.IsNaN(preferred.Width))
				desired.Width = (float)preferred.Width;
			if (!double.IsNaN(preferred.Height))
				desired.Height = (float)preferred.Height;
			return desired;
		}
		
		public Icon Icon
		{
			get => Widget.Properties.Get<Icon>(WpfWindow.Icon_Key, () => {
				var icon = Control.Icon.ToEtoIcon();
				Widget.Properties.Set(WpfWindow.Icon_Key, icon);
				return icon;
			});
			set
			{
				if (Widget.Properties.TrySet<Icon>(WpfWindow.Icon_Key, value))
				{
					var style = SaveWindowStyle();
					Control.Icon = (swm.ImageSource)value?.ControlObject;
					RestoreWindowStyle(style);
				}
			}
		}

		public virtual bool Resizable
		{
			get => Widget.Properties.Get<bool>(WpfWindow.Resizable_Key, true);
			set
			{
				if (Widget.Properties.TrySet(WpfWindow.Resizable_Key, value, true))
				{
					SetResizeMode();
					SetWindowChrome();
				}
			}
		}

		public virtual bool Maximizable
		{
			get => Widget.Properties.Get<bool>(WpfWindow.Maximizable_Key, true);
			set
			{
				if (Widget.Properties.TrySet(WpfWindow.Maximizable_Key, value, true))
				{
					SetResizeMode();
					SetSystemMenu();
				}
			}
		}

		public virtual bool Minimizable
		{
			get => Widget.Properties.Get<bool>(WpfWindow.Minimizable_Key, true);
			set
			{
				if (Widget.Properties.TrySet(WpfWindow.Minimizable_Key, value, true))
				{
					SetResizeMode();
					SetSystemMenu();
				}
			}
		}
		
		public virtual bool Closeable
		{
			get => Widget.Properties.Get<bool>(WpfWindow.Closeable_Key, true);
			set
			{
				if (Widget.Properties.TrySet(WpfWindow.Closeable_Key, value, true))
					SetSystemMenu();
			}
		}
		
		public bool? ShowSystemMenu
		{
			get => Widget.Properties.Get<bool?>(WpfWindow.ShowSystemMenu_Key);
			set
			{
				if (Widget.Properties.TrySet(WpfWindow.ShowSystemMenu_Key, value))
					SetSystemMenu();
			}
		}
		
		
		void SetSystemMenu()
		{
			if (!isSourceInitialized)
				return;
				
			// hide system menu (and close button) if all commands are disabled
			var useSystemMenu = ShowSystemMenu ?? (Closeable || Minimizable || Maximizable);
			SetStyle(Win32.WS.SYSMENU, useSystemMenu);

			// enable/disable the close button if shown (does not disable Alt+F4)
			var sysMenu = Win32.GetSystemMenu(NativeHandle, false);
			if (sysMenu != IntPtr.Zero)
			{
				var closeFlags = Closeable ? Win32.MF.BYCOMMAND : Win32.MF.GRAYED;
				Win32.EnableMenuItem(sysMenu, Win32.SC.CLOSE, closeFlags);
			}
		}		

		internal void SetStyleEx(Win32.WS_EX style, bool value)
		{
			SetStyleEx(value ? style : 0, value ? 0 : style);
		}
		
		internal void SetStyleEx(Win32.WS_EX styleAdd, Win32.WS_EX styleRemove = 0)
		{
			var styleInt = Win32.GetWindowLong(NativeHandle, Win32.GWL.EXSTYLE);
			styleInt |= (uint)styleAdd;
			styleInt &= (uint)~styleRemove;
			Win32.SetWindowLong(NativeHandle, Win32.GWL.EXSTYLE, styleInt);
		}

		internal void SetStyle(Win32.WS style, bool value)
		{
			SetStyle(value ? style : 0, value ? 0 : style);
		}

		internal void SetStyle(Win32.WS styleAdd, Win32.WS styleRemove = 0)
		{
			var styleInt = Win32.GetWindowLong(NativeHandle, Win32.GWL.STYLE);
			styleInt |= (uint)styleAdd;
			styleInt &= (uint)~styleRemove;
			Win32.SetWindowLong(NativeHandle, Win32.GWL.STYLE, styleInt);
		}

		protected virtual void SetResizeMode()
		{
			// applied when leaving full screen
			if (fullScreenWindowStyle != null)
				return;
			if (Resizable)
				Control.ResizeMode = sw.ResizeMode.CanResize;
			else if (Minimizable)
				Control.ResizeMode = sw.ResizeMode.CanMinimize;
			else
				Control.ResizeMode = sw.ResizeMode.NoResize;

			if (isSourceInitialized)
			{
				SetStyle(Win32.WS.MAXIMIZEBOX, Maximizable);
				SetStyle(Win32.WS.MINIMIZEBOX, Minimizable);
			}
		}

		public virtual bool ShowInTaskbar
		{
			get { return Control.ShowInTaskbar; }
			set { Control.ShowInTaskbar = value; }
		}

		// windows can't drop the shadow from a bordered window, only add one to a borderless opaque window
		public bool ShowShadow
		{
			get => Widget.Properties.Get<bool?>(WpfWindow.ShowShadow_Key) ?? WindowStyle != WindowStyle.None;
			set
			{
				if (Widget.Properties.TrySet<bool?>(WpfWindow.ShowShadow_Key, value))
					SetWindowChrome();
			}
		}
		
		public virtual bool Topmost
		{
			get { return Control.Topmost; }
			set { Control.Topmost = value; }
		}

		public void Minimize()
		{
			Control.WindowState = sw.WindowState.Minimized;
		}

		public override Size ClientSize
		{
			get
			{
				if (Control.IsLoaded)
					return new Size((int)content.ActualWidth, (int)content.ActualHeight);
				return initialClientSize ?? Size.Empty;
			}
			set
			{
				if (IsAttached)
					throw new NotSupportedException();
				if (Control.IsLoaded)
					UpdateClientSize(value);
				else
				{
					initialClientSize = value;
					SetContentSize();
				}
			}
		}

		void SetContentSize()
		{
			if (IsAttached)
				return;

			if (initialClientSize != null)
			{
				var value = initialClientSize.Value;
				content.MinWidth = value.Width >= 0 ? value.Width : 0;
				content.MinHeight = value.Height >= 0 ? value.Height : 0;
				content.MaxWidth = value.Width >= 0 ? value.Width : double.PositiveInfinity;
				content.MaxHeight = value.Height >= 0 ? value.Height : double.PositiveInfinity;
			}
			else
			{
				content.MinWidth = content.MinHeight = 0;
				content.MaxWidth = content.MaxHeight = double.PositiveInfinity;
			}
		}

		public override Size Size
		{
			get
			{
				if (Control.IsLoaded && NativeHandle != IntPtr.Zero)
				{
					// WPF doesn't always report the correct size when maximized
					var rect = Win32.ExecuteInDpiAwarenessContext(() => Win32.GetWindowRect(NativeHandle, out var r) ? r : (Win32.RECT?)null);
					if (rect != null)
					{
						var scale = DpiScale;
						return new Size(
							(int)Math.Round(rect.Value.width * scale),
							(int)Math.Round(rect.Value.height * scale)
							);
					}
				}
				return base.Size;
			}
			set
			{
				if (IsAttached)
					throw new NotSupportedException();


				base.Size = value;
				if (!Control.IsLoaded)
				{
					initialClientSize = null;
					SetContentSize();
				}
			}
		}

		public string Title
		{
			get { return Control.Title; }
			set
			{
				var style = SaveWindowStyle();
				Control.Title = value ?? string.Empty;
				RestoreWindowStyle(style);
			}
		}

		protected bool LocationSet
		{
			get { return Widget.Properties.Get<bool>(WpfWindow.LocationSet_Key); }
			set { Widget.Properties.Set(WpfWindow.LocationSet_Key, value); }
		}

		System.Windows.Forms.Screen SwfScreen => Win32.GetScreenFromWindow(NativeHandle);

		double DpiScale
		{
			get
			{
				var source = sw.PresentationSource.FromVisual(Control);
				double scale;
				if (source != null)
				{
					scale = source.CompositionTarget.TransformFromDevice.M22;
					if (Win32.IsSystemDpiAware)
					{
						scale = scale * Win32.SystemDpi / SwfScreen.GetLogicalPixelSize();	
					}
				}
				else scale = 1f / (Widget.Screen ?? Screen.PrimaryScreen).LogicalPixelSize;
				return scale;
			}
		}

		public new Point Location
		{
			get
			{
				if (initialLocation != null)
					return initialLocation.Value;
				var handle = NativeHandle;
				if (handle != IntPtr.Zero)
				{
					// Left/Top doesn't always report correct location when maximized, so use Win32 when we can.
					var rect = Win32.ExecuteInDpiAwarenessContext(() => Win32.GetWindowRect(handle, out var r) ? r : (Win32.RECT?)null);

					if (rect != null)
					{
						var location = new Point(rect.Value.left, rect.Value.top);
						return Point.Round(location.ScreenToLogical(SwfScreen));
					}
				}
				// in WPF, left/top of a window is transformed by the (current) screen dpi, which makes absolutely no sense.
				var left = Control.Left;
				var top = Control.Top;
				if (double.IsNaN(left) || double.IsNaN(top))
					return Point.Empty;
				// convert to screen co-ordinates
				var scale = DpiScale;
				var position = new Point((int)(left / scale), (int)(top / scale));
				// now, convert to "proper" logical co-ordinates, taking all screens into account
				return Point.Round(position.ScreenToLogical(SwfScreen));
			}
			set
			{
				if (IsAttached)
					throw new NotSupportedException();

				if (!isSourceInitialized)
				{
					// set location when the source is initialized and we have a Win32 handle to move about
					// using Left/Top doesn't work (properly) in a per-monitor dpi environment.
					initialLocation = value;
					LocationSet = true;
				}
				else
				{
					LocationSet = true;
					SetLocation(value);
				}
			}
		}

		void SetLocation(PointF location)
		{
			var loc = location.LogicalToScreen();
			Win32.ExecuteInDpiAwarenessContext(() => Win32.SetWindowPos(NativeHandle, IntPtr.Zero, loc.X, loc.Y, 0, 0, Win32.SWP.NOSIZE | Win32.SWP.NOACTIVATE));
		}

		public Rectangle Bounds
		{
			// WPF sizes windows in logical (WPF) units but positions them in device pixels via Win32,
			// so there is no single API that sets both cleanly - set size then location.
			get => new Rectangle(Location, Size);
			set
			{
				Size = value.Size;
				Location = value.Location;
			}
		}

		public WindowState WindowState
		{
			get
			{
				switch (Control.WindowState)
				{
					case sw.WindowState.Maximized:
						return fullScreenWindowStyle != null ? WindowState.FullScreen : WindowState.Maximized;
					case sw.WindowState.Minimized:
						return WindowState.Minimized;
					case sw.WindowState.Normal:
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
						if (!ExitFullScreen(sw.WindowState.Maximized))
							Control.WindowState = sw.WindowState.Maximized;
						break;
					case WindowState.Minimized:
						// stays full screen so restoring the window returns to it
						Control.WindowState = sw.WindowState.Minimized;
						break;
					case WindowState.Normal:
						if (!ExitFullScreen(sw.WindowState.Normal))
							Control.WindowState = sw.WindowState.Normal;
						break;
					default:
						throw new NotSupportedException();
				}
				SetSizeToContent();
			}
		}

		// the style to restore when leaving full screen, or null when not full screen
		sw.WindowStyle? fullScreenWindowStyle;
		sw.WindowState fullScreenPreviousState;
		bool changingFullScreen;

		public bool AllowFullScreenToggle
		{
			get => Widget.Properties.Get<bool>(WpfWindow.AllowFullScreenToggle_Key);
			set
			{
				if (Widget.Properties.TrySet(WpfWindow.AllowFullScreenToggle_Key, value))
				{
					if (value)
						Widget.KeyDown += Widget_KeyDownFullScreen;
					else
						Widget.KeyDown -= Widget_KeyDownFullScreen;
				}
			}
		}

		void Widget_KeyDownFullScreen(object sender, Eto.Forms.KeyEventArgs e)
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
				if (Control.WindowState == sw.WindowState.Minimized)
					Control.WindowState = sw.WindowState.Maximized;
				return;
			}
			fullScreenPreviousState = Control.WindowState == sw.WindowState.Maximized ? sw.WindowState.Maximized : sw.WindowState.Normal;
			ChangeFullScreen(() =>
			{
				// a borderless window only covers the taskbar when it is maximized after removing the border
				Control.WindowState = sw.WindowState.Normal;
				fullScreenWindowStyle = Control.WindowStyle;
				var oldStyle = SaveWindowStyle();
				Control.ClearValue(sw.Shell.WindowChrome.WindowChromeProperty);
				RestoreWindowStyle(oldStyle);
				Control.WindowStyle = sw.WindowStyle.None;
				// otherwise the resize border hangs off the edges of the screen
				Control.ResizeMode = sw.ResizeMode.NoResize;
				Control.WindowState = sw.WindowState.Maximized;
			});
		}

		bool ExitFullScreen(sw.WindowState state)
		{
			if (fullScreenWindowStyle == null)
				return false;
			ChangeFullScreen(() =>
			{
				Control.WindowState = sw.WindowState.Normal;
				RestoreFromFullScreen();
				Control.WindowState = state;
			});
			return true;
		}

		void RestoreFromFullScreen()
		{
			Control.WindowStyle = fullScreenWindowStyle.Value;
			fullScreenWindowStyle = null;
			SetResizeMode();
			SetWindowChrome();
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

		void Control_StateChanged(object sender, EventArgs e)
		{
			// e.g. Win+Down un-maximizes the window, so it is no longer full screen
			if (!changingFullScreen && fullScreenWindowStyle != null && Control.WindowState == sw.WindowState.Normal)
				RestoreFromFullScreen();
		}

		public Rectangle RestoreBounds
		{
			get
			{
				if (Control.WindowState == sw.WindowState.Normal || Control.RestoreBounds.IsEmpty)
					return Widget.Bounds;

				var restoreBounds = Control.RestoreBounds.ToEto();
				var scale = DpiScale;
				var position = new Point((int)(restoreBounds.X / scale), (int)(restoreBounds.Y / scale));
				restoreBounds.Location = Point.Truncate(position.ScreenToLogical(SwfScreen));
				return restoreBounds;
			}
		}

		sw.Window IWpfWindow.Control
		{
			get { return Control; }
		}

		public double Opacity
		{
			get { return Control.Opacity; }
			set
			{
				Control.Opacity = value;
				SetBlurBehind();
				SetWindowTransparency();
			}
		}


		private void SetBlurBehind()
		{
			if (!isSourceInitialized)
				return;
				
			if (HasTransparency)
			{
				if (Widget.Properties.TrySet(WpfWindow.DidBlurBehindWindow_Key, true))
				{
					GlassHelper.BlurBehindWindow(Control);
					// GlassHelper.ExtendGlassFrame(Control); // this is nice, but the title bar becomes transparent
				}
			}
		}

		public override bool HasFocus
		{
			get { return Control.IsActive && ((ApplicationHandler)Application.Instance.Handler).IsActive; }
		}

		public WindowStyle WindowStyle
		{
			get { return (fullScreenWindowStyle ?? Control.WindowStyle).ToEto(); }
			set
			{
				if (WindowStyle != value)
				{
					if (isSourceInitialized && Control.AllowsTransparency)
					{
						Trace.WriteLine("WARNING: Changing window style after window is shown is not supported on this platform");
						return;
					}
					if (fullScreenWindowStyle != null)
					{
						// applied when leaving full screen
						fullScreenWindowStyle = value.ToWpf();
						return;
					}

					Control.WindowStyle = value.ToWpf();
					SetWindowChrome();
					SetWindowTransparency();
				}
			}
		}
		
		uint? SaveWindowStyle()
		{
			if (!isSourceInitialized)
				return null;
				
			// Annoyingly, WPF gets an AritheticOverflow if the window style has WS_POPUP in it as it treats it as an int
			// So, we remove that style then re-apply it after.
			uint? oldStyle = null;
			var style = Win32.GetWindowLong(NativeHandle, Win32.GWL.STYLE);
			if (style > (uint)Int32.MaxValue)
			{
				// style will overflow, so remove the last bit
				oldStyle = style & (uint)(0x80000000);
				Win32.SetWindowLong(NativeHandle, Win32.GWL.STYLE, style & 0x7FFFFFFF);
			}
			return oldStyle;
		}

		void RestoreWindowStyle(uint? oldStyle)
		{
			if (oldStyle == null)
				return;

			// reapply the old style bit
			var style = Win32.GetWindowLong(NativeHandle, Win32.GWL.STYLE);
			style |= oldStyle.Value;
			Win32.SetWindowLong(NativeHandle, Win32.GWL.STYLE, style);
		}

		void SetWindowChrome()
		{
			// applied when leaving full screen
			if (!isSourceInitialized || fullScreenWindowStyle != null)
				return;
			
			// non-zero enables DWM NC rendering/shadow for borderless opaque windows
			var wantsShadow = ShowShadow && !Control.AllowsTransparency;
			var glassFrameThickness = Control.AllowsTransparency ? sw.Shell.WindowChrome.GlassFrameCompleteThickness : wantsShadow ? new sw.Thickness(1) : default;
			var needsCustomWindowChrome = (Resizable || HasTransparency || wantsShadow) && WindowStyle == WindowStyle.None;

			var currentWindowChrome = sw.Shell.WindowChrome.GetWindowChrome(Control);
			if (currentWindowChrome != null && WindowStyle == WindowStyle.None && currentWindowChrome.GlassFrameThickness == glassFrameThickness)
			{
				// keep window chrome if it is already set, unless WindowStyle or the shadow is different
				// E.g. turning off Resizable makes the background opaque if we remove the WindowChrome
				return;
			}

			if (currentWindowChrome == null && !needsCustomWindowChrome)
				return;

			var oldStyle = SaveWindowStyle();
			if (needsCustomWindowChrome)
			{
				var windowChrome = new sw.Shell.WindowChrome
				{
					CaptionHeight = 0,
					// CornerRadius = new sw.CornerRadius(0),
					// ResizeBorderThickness = Resizable ? new sw.Thickness(4) : new sw.Thickness(0),
					GlassFrameThickness = glassFrameThickness,
					ResizeBorderThickness = Resizable ? new sw.Thickness(4) : new sw.Thickness(0)
				};
				sw.Shell.WindowChrome.SetWindowChrome(Control, windowChrome);
				var source = HwndSource;
				source?.RemoveHook(WpfWindow.CompositionChangedHook);
				source?.AddHook(WpfWindow.CompositionChangedHook);
			}
			else
			{
				Control.ClearValue(sw.Shell.WindowChrome.WindowChromeProperty);
				HwndSource?.RemoveHook(WpfWindow.CompositionChangedHook);
			}
			RestoreWindowStyle(oldStyle);
		}

		public override void Focus()
		{
			if (Control.WindowState == sw.WindowState.Minimized)
				Control.WindowState = sw.WindowState.Normal;
			base.Focus();
		}

		public void BringToFront()
		{
			if (Control.WindowState == sw.WindowState.Minimized)
				Control.WindowState = sw.WindowState.Normal;

			var hWnd = NativeHandle;
			if (hWnd != IntPtr.Zero)
				Win32.SetWindowPos(hWnd, Win32.HWND_TOP, 0, 0, 0, 0, Win32.SWP.NOSIZE | Win32.SWP.NOMOVE | Win32.SWP.NOACTIVATE);
		}

		public void SendToBack()
		{
			if (Topmost)
				return;
			var hWnd = NativeHandle;
			if (hWnd != IntPtr.Zero)
				Win32.SetWindowPos(hWnd, Win32.HWND_BOTTOM, 0, 0, 0, 0, Win32.SWP.NOSIZE | Win32.SWP.NOMOVE | Win32.SWP.NOACTIVATE);
			var window = sw.Application.Current.Windows.OfType<sw.Window>().FirstOrDefault(r => r != Control);
			window?.Focus();
		}

		public override Color BackgroundColor
		{
			get => (Control.Background ?? sw.SystemColors.ControlBrush).ToEtoColor();
			set
			{
				Control.Background = value.ToWpfBrush();
				SetWindowTransparency();
				SetBlurBehind();
			}
		}
		
		bool HasTransparency => Control.Background is swm.SolidColorBrush scb && scb.Color.A < 255 || Control.Opacity < 1.0;

		void SetWindowTransparency()
		{
			// Windows doesn't support transparency otherwise..
			if (WindowStyle != WindowStyle.None)
				return;
			var isTransparent = HasTransparency;

			if (isSourceInitialized)
			{
				if (isTransparent != Control.AllowsTransparency)
					Trace.WriteLine("WARNING: Changing transparency after window is shown is not supported on this platform");
				return;
			}
			Control.AllowsTransparency = isTransparent;
		}

		public Screen Screen
		{
			get { return new Screen(new ScreenHandler(Control, SwfScreen)); }
		}

		public swi.InputBindingCollection InputBindings
		{
			get { return Control.InputBindings; }
		}

		public override void SetContainerContent(sw.FrameworkElement content)
		{
			this.content.Children.Add(content);
		}


		public void SetOwnerFor(sw.Window child)
		{
			// WPF refuses an owner without a native window, e.g. when it has not been shown yet
			var _ = NativeHandle;
			child.Owner = Control;
		}

		public virtual void SetOwner(Window owner)
		{
			if (owner == null)
			{
				// Clear out WPF owner
				Control.Owner = null;

				// If the owner was set to an HWND clear that out too.
				var interop = windowInterop ?? new sw.Interop.WindowInteropHelper(Control);
				interop.Owner = IntPtr.Zero;
			}
			else if (owner.Handler is IWpfWindow wpfWindow)
			{
				// Owner could be an HwndWindowHandler (or other) which sets owner differently
				wpfWindow.SetOwnerFor(Control);
			}
		}

		public double WpfScale => dpiHelper?.WpfScale ?? 1f;

		public float LogicalPixelSize
		{
			get
			{
				var scale = (float)(dpiHelper?.Scale ?? sw.PresentationSource.FromVisual(Control)?.CompositionTarget.TransformToDevice.M11 ?? 1.0);
				// will be zero after the window is closed, but should always be a positive number
				if (scale <= 0)
					return 1f;
				return scale;
			}
		}

		bool MonitorKeys
		{
			get => Widget.Properties.Get<bool>(WpfWindow.MonitorKeys_Key);
			set => Widget.Properties.Set(WpfWindow.MonitorKeys_Key, value);
		}

		IDisposable KeyMonitor
		{
			get => Widget.Properties.Get<IDisposable>(WpfWindow.KeyMonitor_Key);
			set => Widget.Properties.Set(WpfWindow.KeyMonitor_Key, value);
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

		IntPtr Win32.KeyMonitor.ITarget.KeyMonitorHandle => new swin.WindowInteropHelper(Control).Handle;

		void Win32.KeyMonitor.ITarget.OnKeyMonitorKey(int virtualKey, bool isKeyDown)
		{
			var key = swi.KeyInterop.KeyFromVirtualKey(virtualKey).ToEto();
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

		public override void OnUnLoad(EventArgs e)
		{
			base.OnUnLoad(e);
			DetachKeyMonitor();
		}

		protected override void Dispose(bool disposing)
		{
			DetachKeyMonitor();

			// close the window when disposing from Eto explicitly
			if (disposing)
				Close();

			base.Dispose(disposing);
		}

		public override bool Visible
		{
			get => Control.IsVisible;
			set
			{
				if (value)
				{
					Control.Show();
				}
				else
				{
					// hiding when it has focus can hide entire owner chain, so set focus to owner first
					if (HasFocus)
						Widget.Owner?.Focus();

					Control.Hide();	
				}
			}
	}
}
}
