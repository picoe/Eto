using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Eto.WinUI.Forms;

/// <summary>
/// Popover using a native <see cref="muc.TeachingTip"/>, which has an arrow but always points at the whole control.
/// </summary>
public class TeachingTipPopoverHandler : WidgetHandler<muc.TeachingTip, Popover, Popover.ICallback>, Popover.IHandler
{
	Control? _content;
	mux.FrameworkElement? _nativeContent;
	Window? _owner;
	mux.Window? _nativeOwner;
	Control? _relativeTo;
	bool _isOpen;
	bool _shownPending;
	bool _allowClose;
	muc.Panel? _host;

	public TeachingTipPopoverHandler()
	{
		Control = new muc.TeachingTip();
	}

	protected override void Initialize()
	{
		base.Initialize();
		Control.Closing += Control_Closing;
		Control.Closed += Control_Closed;
	}

	public Control? Content
	{
		get => _content;
		set
		{
			if (ReferenceEquals(_content, value))
				return;
			var old = _content;
			_content = value;
			if (_isOpen)
			{
				SetNativeContent(null);
				old?.DetachNative();
				SetNativeContent(_content);
			}
		}
	}

	public PopoverBehavior Behavior { get; set; }

	public bool IsOpen => _isOpen;

	public void Show(Control relativeTo, RectangleF? rectangle, PopoverPosition position)
	{
		var target = relativeTo.GetContainerControl();
		if (target == null)
			throw new ArgumentException("The control has no native element to show the popover from", nameof(relativeTo));

		SetRelativeTo(relativeTo);
		SetOwner(relativeTo.ParentWindow);

		SetHost(FindHost(target));
		Control.Target = target;
		Control.PreferredPlacement = position switch
		{
			PopoverPosition.Top => muc.TeachingTipPlacementMode.Top,
			PopoverPosition.Left => muc.TeachingTipPlacementMode.Left,
			PopoverPosition.Right => muc.TeachingTipPlacementMode.Right,
			_ => muc.TeachingTipPlacementMode.Bottom
		};
		// without light dismiss the tip shows its own close button, which isn't part of a popover
		Control.IsLightDismissEnabled = Behavior != PopoverBehavior.ApplicationDefined;

		if (!_isOpen)
		{
			_isOpen = true;
			_shownPending = true;
			SetNativeContent(_content);
			Control.IsOpen = true;
		}
	}

	public void Close()
	{
		if (!_isOpen)
			return;
		_allowClose = true;
		Control.IsOpen = false;
		SetClosed();
	}

	public override void AttachEvent(string id)
	{
		switch (id)
		{
			case Popover.ShownEvent:
			case Popover.ClosedEvent:
				// always raised
				break;
			default:
				base.AttachEvent(id);
				break;
		}
	}

	// the tip crashes unless it is in the window's visual tree, so put it in the outermost panel
	static muc.Panel? FindHost(mux.FrameworkElement target)
	{
		muc.Panel? host = null;
		for (mux.DependencyObject? element = target; element != null; element = muxm.VisualTreeHelper.GetParent(element))
		{
			if (element is muc.Panel panel)
				host = panel;
		}
		return host;
	}

	void SetHost(muc.Panel? host)
	{
		if (ReferenceEquals(_host, host))
			return;
		_host?.Children.Remove(Control);
		_host = host;
		_host?.Children.Add(Control);
	}

	void SetNativeContent(Control? content)
	{
		if (_nativeContent != null)
		{
			_nativeContent.PreviewKeyDown -= Content_PreviewKeyDown;
			_nativeContent.LayoutUpdated -= Content_LayoutUpdated;
		}
		_nativeContent = content?.ToNative(true);
		if (_nativeContent != null)
		{
			_nativeContent.PreviewKeyDown += Content_PreviewKeyDown;
			_nativeContent.LayoutUpdated += Content_LayoutUpdated;
		}
		Control.Content = _nativeContent;
	}

	void Content_LayoutUpdated(object? sender, object e)
	{
		// the tip has no opened event, so wait for the content to be laid out
		if (!_shownPending || _nativeContent == null || _nativeContent.ActualWidth <= 0)
			return;
		_shownPending = false;
		Application.Instance.AsyncInvoke(() =>
		{
			if (_isOpen)
				Callback.OnShown(Widget, EventArgs.Empty);
		});
	}

	void Content_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
	{
		// Escape closes a popover with any behavior
		if (e.Key == VirtualKey.Escape)
		{
			Close();
			e.Handled = true;
		}
	}

	void Control_Closing(muc.TeachingTip sender, muc.TeachingTipClosingEventArgs args)
	{
		// Escape reports as the close button
		if (_allowClose || Behavior == PopoverBehavior.Transient || args.Reason == muc.TeachingTipCloseReason.CloseButton)
			return;
		if (Behavior == PopoverBehavior.ApplicationDefined || !IsOwnerActive)
			args.Cancel = true;
	}

	void Control_Closed(muc.TeachingTip sender, muc.TeachingTipClosedEventArgs args)
	{
		// Close() already finished closing, and this can arrive after the tip was shown again
		if (args.Reason != muc.TeachingTipCloseReason.Programmatic)
			SetClosed();
	}

	bool IsOwnerActive => _nativeOwner != null && WindowNativeMethods.GetForegroundWindow() == WinRT.Interop.WindowNative.GetWindowHandle(_nativeOwner);

	void SetClosed()
	{
		_allowClose = false;
		if (!_isOpen)
			return;
		_isOpen = false;
		_shownPending = false;
		SetOwner(null);
		SetRelativeTo(null);
		SetNativeContent(null);
		SetHost(null);
		// unload the content so it can be attached again the next time it's shown
		_content?.DetachNative();
		Callback.OnClosed(Widget, EventArgs.Empty);
	}

	void SetRelativeTo(Control? relativeTo)
	{
		if (ReferenceEquals(_relativeTo, relativeTo))
			return;
		if (_relativeTo != null)
			_relativeTo.UnLoad -= RelativeTo_UnLoad;
		_relativeTo = relativeTo;
		if (_relativeTo != null)
			_relativeTo.UnLoad += RelativeTo_UnLoad;
	}

	void RelativeTo_UnLoad(object? sender, EventArgs e) => Close();

	void SetOwner(Window? owner)
	{
		if (ReferenceEquals(_owner, owner))
			return;
		if (_owner != null)
			_owner.Closed -= Owner_Closed;
		if (_nativeOwner != null)
			_nativeOwner.Activated -= Owner_Activated;
		_owner = owner;
		_nativeOwner = owner.ToNative();
		if (_owner != null)
			_owner.Closed += Owner_Closed;
		if (_nativeOwner != null)
			_nativeOwner.Activated += Owner_Activated;
	}

	void Owner_Closed(object? sender, EventArgs e) => Close();

	void Owner_Activated(object sender, mux.WindowActivatedEventArgs args)
	{
		// a transient popover also closes when another window or application is used
		if (args.WindowActivationState == mux.WindowActivationState.Deactivated && Behavior == PopoverBehavior.Transient)
			Close();
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			SetOwner(null);
			SetRelativeTo(null);
			SetHost(null);
		}
		base.Dispose(disposing);
	}
}
