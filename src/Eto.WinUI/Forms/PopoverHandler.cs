using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using System.Numerics;
using Windows.System;

namespace Eto.WinUI.Forms;

/// <summary>
/// Popover using a native <see cref="muc.Flyout"/>, drawing its own outline so it can have an arrow.
/// </summary>
public class PopoverHandler : WidgetHandler<muc.Flyout, Popover, Popover.ICallback>, Popover.IHandler
{
	const double ArrowWidth = 20;
	const double ArrowHeight = 10;

	static mux.Style? s_presenterStyle;

	readonly muc.Grid _frame = new();
	readonly muc.Border _host = new() { Margin = new mux.Thickness(ArrowHeight + 1) };
	readonly mux.Shapes.Path _outline;
	PopoverPosition _arrowSide;
	RectangleF? _rectangle;
	mux.FrameworkElement? _target;

	Control? _content;
	mux.FrameworkElement? _nativeContent;
	Window? _owner;
	mux.Window? _nativeOwner;
	Control? _relativeTo;
	bool _isOpen;
	bool _flyoutOpen;
	bool _shownPending;
	bool _allowClose;
	bool _flyoutOpening;
	bool _moving;
	(mux.FrameworkElement target, RectangleF? rectangle, PopoverPosition position)? _pendingShow;

	// sized to the content like the other platforms, and the outline is drawn by the frame instead
	static mux.Style PresenterStyle => s_presenterStyle ??= new mux.Style(typeof(muc.FlyoutPresenter))
	{
		BasedOn = mux.Application.Current.Resources.TryGetValue("DefaultFlyoutPresenterStyle", out var style) ? style as mux.Style : null,
		Setters =
		{
			new mux.Setter(muc.Control.PaddingProperty, new mux.Thickness(0)),
			new mux.Setter(muc.Control.BackgroundProperty, new muxm.SolidColorBrush(mu.Colors.Transparent)),
			new mux.Setter(muc.Control.BorderThicknessProperty, new mux.Thickness(0)),
			new mux.Setter(muc.Control.CornerRadiusProperty, new mux.CornerRadius(0)),
			new mux.Setter(muc.FlyoutPresenter.IsDefaultShadowEnabledProperty, false),
			new mux.Setter(mux.FrameworkElement.MinWidthProperty, 0d),
			new mux.Setter(mux.FrameworkElement.MinHeightProperty, 0d),
			new mux.Setter(mux.FrameworkElement.MaxWidthProperty, double.PositiveInfinity),
			new mux.Setter(mux.FrameworkElement.MaxHeightProperty, double.PositiveInfinity)
		}
	};

	public PopoverHandler()
	{
		// theme resources so the outline follows theme changes
		_outline = (mux.Shapes.Path)mux.Markup.XamlReader.Load(
			"<Path xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' StrokeThickness='1' " +
			"Fill='{ThemeResource FlyoutPresenterBackground}' Stroke='{ThemeResource FlyoutBorderThemeBrush}'/>");
		// a ThemeShadow is always rectangular, so cast one shaped like the outline, arrow included
		var shadowHost = new muc.Grid();
		var compositor = mux.Hosting.ElementCompositionPreview.GetElementVisual(shadowHost).Compositor;
		var shadow = compositor.CreateDropShadow();
		shadow.BlurRadius = 8;
		shadow.Offset = new Vector3(0, 2, 0);
		shadow.Color = wu.Color.FromArgb(70, 0, 0, 0);
		shadow.Mask = _outline.GetAlphaMask();
		var shadowVisual = compositor.CreateSpriteVisual();
		shadowVisual.RelativeSizeAdjustment = Vector2.One;
		shadowVisual.Shadow = shadow;
		mux.Hosting.ElementCompositionPreview.SetElementChildVisual(shadowHost, shadowVisual);
		_frame.Children.Add(shadowHost);
		_frame.Children.Add(_outline);
		_frame.Children.Add(_host);
		_frame.SizeChanged += (sender, e) => UpdateArrow();
		Control = new muc.Flyout
		{
			FlyoutPresenterStyle = PresenterStyle,
			Content = _frame,
			// like popovers on other platforms, it can extend past the window when there's room on screen
			ShouldConstrainToRootBounds = false
		};
	}

	protected override void Initialize()
	{
		base.Initialize();
		Control.Opened += Control_Opened;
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
		if (!_isOpen)
		{
			_isOpen = true;
			_shownPending = true;
			SetNativeContent(_content);
		}

		if (_flyoutOpen || _flyoutOpening)
		{
			// showing an open flyout again closes it, so close it quietly and reopen it once it has
			_pendingShow = (target, rectangle, position);
			if (_flyoutOpen && !_moving)
				BeginMove();
			return;
		}
		Open(target, rectangle, position);
	}

	void BeginMove()
	{
		_moving = true;
		Control.AreOpenCloseAnimationsEnabled = false;
		Control.Hide();
	}

	void Open(mux.FrameworkElement target, RectangleF? rectangle, PopoverPosition position)
	{
		_target = target;
		_rectangle = rectangle;
		// until it opens and we know where it went, assume it's on the side asked for
		_arrowSide = position switch
		{
			PopoverPosition.Top => PopoverPosition.Bottom,
			PopoverPosition.Bottom => PopoverPosition.Top,
			PopoverPosition.Left => PopoverPosition.Right,
			_ => PopoverPosition.Left
		};
		UpdateOutline(null);

		var options = new FlyoutShowOptions
		{
			Placement = position switch
			{
				PopoverPosition.Top => FlyoutPlacementMode.Top,
				PopoverPosition.Left => FlyoutPlacementMode.Left,
				PopoverPosition.Right => FlyoutPlacementMode.Right,
				_ => FlyoutPlacementMode.Bottom
			}
		};
		if (rectangle != null)
		{
			// point at the middle of the requested side and keep clear of the rest of the area
			var rect = rectangle.Value;
			options.Position = (position switch
			{
				PopoverPosition.Top => new PointF(rect.MiddleX, rect.Top),
				PopoverPosition.Left => new PointF(rect.Left, rect.MiddleY),
				PopoverPosition.Right => new PointF(rect.Right, rect.MiddleY),
				_ => new PointF(rect.MiddleX, rect.Bottom)
			}).ToWinUI();
			options.ExclusionRect = rect.ToWinUI();
		}
		// the flyout's overlay swallows clicks on the window so it can close, so let them through when it stays open
		Control.OverlayInputPassThroughElement = Behavior == PopoverBehavior.ApplicationDefined ? target.XamlRoot?.Content : null;
		_flyoutOpening = true;
		Control.ShowAt(target, options);
	}

	public void Close()
	{
		if (!_isOpen)
			return;
		_pendingShow = null;
		_moving = false;
		_allowClose = true;
		Control.Hide();
		// the flyout hasn't opened yet, so it won't report closing
		if (!_flyoutOpen)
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

	void SetNativeContent(Control? content)
	{
		if (_nativeContent != null)
			_nativeContent.PreviewKeyDown -= Content_PreviewKeyDown;
		_nativeContent = content?.ToNative(true);
		if (_nativeContent != null)
			_nativeContent.PreviewKeyDown += Content_PreviewKeyDown;
		_host.Child = _nativeContent;
	}

	// finds the side facing the anchor, since the flyout moves to another side when there isn't room
	void UpdateArrow()
	{
		if (!_flyoutOpen || _target == null)
		{
			UpdateOutline(null);
			return;
		}
		RectangleF anchor;
		try
		{
			var bounds = _rectangle?.ToWinUI() ?? new wf.Rect(0, 0, _target.ActualWidth, _target.ActualHeight);
			anchor = _target.TransformToVisual(_frame).TransformBounds(bounds).ToEto();
		}
		catch (ArgumentException)
		{
			return;
		}
		var body = BodyRect;
		const float slop = 1;
		if (body.Top >= anchor.Bottom - slop)
			_arrowSide = PopoverPosition.Top;
		else if (body.Bottom <= anchor.Top + slop)
			_arrowSide = PopoverPosition.Bottom;
		else if (body.Left >= anchor.Right - slop)
			_arrowSide = PopoverPosition.Left;
		else if (body.Right <= anchor.Left + slop)
			_arrowSide = PopoverPosition.Right;
		else
		{
			// overlapping the anchor, so there's nothing to point at
			UpdateOutline(null);
			return;
		}
		UpdateOutline(_arrowSide is PopoverPosition.Top or PopoverPosition.Bottom ? anchor.MiddleX : anchor.MiddleY);
	}

	RectangleF BodyRect
	{
		get
		{
			// the frame leaves room for the arrow on every side, so it's centred whichever side it ends up on
			var inset = (float)ArrowHeight + 0.5f;
			return new RectangleF(inset, inset, (float)_frame.ActualWidth - inset * 2, (float)_frame.ActualHeight - inset * 2);
		}
	}

	static double CornerRadius => mux.Application.Current.Resources.TryGetValue("OverlayCornerRadius", out var value) && value is mux.CornerRadius radius ? radius.TopLeft : 8;

	void UpdateOutline(float? arrowAt)
	{
		var body = BodyRect;
		if (body.Width <= 0 || body.Height <= 0)
		{
			_outline.Data = null;
			return;
		}
		var r = Math.Min(CornerRadius, Math.Min(body.Width, body.Height) / 2);
		double l = body.Left, t = body.Top, rt = body.Right, b = body.Bottom;
		var half = ArrowWidth / 2;
		var vertical = _arrowSide is PopoverPosition.Top or PopoverPosition.Bottom;
		double? at = null;
		if (arrowAt != null)
		{
			var min = (vertical ? l : t) + r + half;
			var max = (vertical ? rt : b) - r - half;
			at = min > max ? (vertical ? body.MiddleX : body.MiddleY) : Math.Clamp(arrowAt.Value, min, max);
		}
		else if (!_flyoutOpen)
			at = vertical ? body.MiddleX : body.MiddleY;

		var figure = new muxm.PathFigure { StartPoint = new wf.Point(l + r, t), IsClosed = true, IsFilled = true };
		void Line(double x, double y) => figure.Segments.Add(new muxm.LineSegment { Point = new wf.Point(x, y) });
		void Arc(double x, double y) => figure.Segments.Add(new muxm.ArcSegment { Point = new wf.Point(x, y), Size = new wf.Size(r, r), SweepDirection = muxm.SweepDirection.Clockwise });

		if (at != null && _arrowSide == PopoverPosition.Top)
		{
			Line(at.Value - half, t);
			Line(at.Value, t - ArrowHeight);
			Line(at.Value + half, t);
		}
		Line(rt - r, t);
		Arc(rt, t + r);
		if (at != null && _arrowSide == PopoverPosition.Right)
		{
			Line(rt, at.Value - half);
			Line(rt + ArrowHeight, at.Value);
			Line(rt, at.Value + half);
		}
		Line(rt, b - r);
		Arc(rt - r, b);
		if (at != null && _arrowSide == PopoverPosition.Bottom)
		{
			Line(at.Value + half, b);
			Line(at.Value, b + ArrowHeight);
			Line(at.Value - half, b);
		}
		Line(l + r, b);
		Arc(l, b - r);
		if (at != null && _arrowSide == PopoverPosition.Left)
		{
			Line(l, at.Value + half);
			Line(l - ArrowHeight, at.Value);
			Line(l, at.Value - half);
		}
		Line(l, t + r);
		Arc(l + r, t);

		var geometry = new muxm.PathGeometry();
		geometry.Figures.Add(figure);
		_outline.Data = geometry;
	}

	void Content_PreviewKeyDown(object sender, KeyRoutedEventArgs e)
	{
		// Escape closes a popover with any behavior
		if (e.Key == VirtualKey.Escape)
			_allowClose = true;
	}

	void Control_Opened(object? sender, object e)
	{
		_flyoutOpen = true;
		_flyoutOpening = false;
		Control.AreOpenCloseAnimationsEnabled = true;
		UpdateArrow();
		// shown somewhere else while it was opening
		if (_pendingShow != null && !_moving)
			BeginMove();
		if (!_shownPending)
			return;
		_shownPending = false;
		// the content is laid out after the flyout opens
		Application.Instance.AsyncInvoke(() =>
		{
			if (_isOpen)
				Callback.OnShown(Widget, EventArgs.Empty);
		});
	}

	void Control_Closing(FlyoutBase sender, FlyoutBaseClosingEventArgs args)
	{
		if (_allowClose || _moving || Behavior == PopoverBehavior.Transient)
			return;
		if (Behavior == PopoverBehavior.ApplicationDefined || !IsOwnerActive)
			args.Cancel = true;
	}

	void Control_Closed(object? sender, object e)
	{
		_flyoutOpen = false;
		_flyoutOpening = false;
		if (_moving && _pendingShow != null)
		{
			// showing it again from here ignores the position, so wait until the flyout has finished closing
			_moving = false;
			_flyoutOpening = true;
			Application.Instance.AsyncInvoke(OpenPending);
			return;
		}
		_moving = false;
		SetClosed();
	}

	void OpenPending()
	{
		_flyoutOpening = false;
		if (!_isOpen || _pendingShow is not { } pending)
			return;
		_pendingShow = null;
		Open(pending.target, pending.rectangle, pending.position);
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

	void Owner_Closed(object? sender, EventArgs e)
	{
		// the flyout goes with its window without reporting it
		Close();
		_flyoutOpen = false;
		SetClosed();
	}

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
		}
		base.Dispose(disposing);
	}
}
