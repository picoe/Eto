using System.Runtime.CompilerServices;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;

namespace Eto.WinUI.Forms.Controls;

interface IWinUIGestureHandler : Gesture.IHandler
{
	Gesture Gesture { get; }
	bool CanHandleDelta(ManipulationDeltaRoutedEventArgs e);
	bool CanHandleWheel(SizeF delta, bool isControlPressed);
	void AttachTo(mux.UIElement element);
	void Detach();
}

static class GestureHelper
{
	class ManipulationState
	{
		public int Count;
		public ManipulationModes OriginalMode;
	}

	static readonly ConditionalWeakTable<mux.UIElement, ManipulationState> s_manipulationStates = new();

	// no inertia, as gestures report what the fingers do
	const ManipulationModes GestureManipulationModes = ManipulationModes.TranslateX | ManipulationModes.TranslateY | ManipulationModes.Rotate | ManipulationModes.Scale;

	/// <summary>Turns on manipulations for the element while any gesture using them is attached.</summary>
	public static void AddManipulation(mux.UIElement element)
	{
		var state = s_manipulationStates.GetOrCreateValue(element);
		if (state.Count++ == 0)
		{
			state.OriginalMode = element.ManipulationMode;
			element.ManipulationMode = GestureManipulationModes;
		}
	}

	public static void RemoveManipulation(mux.UIElement element)
	{
		if (!s_manipulationStates.TryGetValue(element, out var state) || state.Count == 0)
			return;
		if (--state.Count == 0)
			element.ManipulationMode = state.OriginalMode;
	}

	/// <summary>Whether a gesture can activate, given the first other gesture on the control that wants the same input.</summary>
	public static bool CanRecognize(Gesture widget, Func<IWinUIGestureHandler, bool> canHandle)
	{
		var control = widget.Control;
		if (control == null)
			return true;

		foreach (var gesture in control.Gestures)
		{
			if (((IHandlerSource)gesture).Handler is IWinUIGestureHandler handler && canHandle(handler))
				return handler.Gesture == widget || handler.Gesture.CanRecognizeSimultaneouslyWith(widget);
		}
		return true;
	}

	/// <summary>Gets the wheel delta in notches, with the horizontal wheel's sign matching Wpf and WinForms.</summary>
	public static SizeF GetWheelDelta(PointerPointProperties properties)
	{
		var delta = properties.MouseWheelDelta / WinUIConversions.WheelDelta;
		return properties.IsHorizontalMouseWheel ? new SizeF(-delta, 0) : new SizeF(0, delta);
	}
}

public abstract class GestureHandler<TWidget> : WidgetHandler<object, TWidget>, IWinUIGestureHandler
	where TWidget : Gesture
{
	mux.UIElement? _element;

	protected new Gesture.ICallback Callback => (Gesture.ICallback)((ICallbackSource)Widget).Callback;

	public bool Enabled { get; set; } = true;

	Gesture IWinUIGestureHandler.Gesture => Widget;

	protected mux.UIElement? Element => _element;

	public void AttachTo(mux.UIElement element)
	{
		Detach();
		_element = element;
		GestureHelper.AddManipulation(element);
		element.ManipulationDelta += OnManipulationDelta;
		OnAttached(element);
	}

	public void Detach()
	{
		var element = _element;
		if (element == null)
			return;
		OnDetaching(element);
		element.ManipulationDelta -= OnManipulationDelta;
		GestureHelper.RemoveManipulation(element);
		_element = null;
	}

	protected virtual void OnAttached(mux.UIElement element)
	{
	}

	protected virtual void OnDetaching(mux.UIElement element)
	{
	}

	void OnManipulationDelta(object sender, ManipulationDeltaRoutedEventArgs e)
	{
		// the mouse goes through pointer events instead, so it honours PanGesture.Buttons
		if (e.PointerDeviceType == PointerDeviceType.Mouse)
			return;
		if (!Enabled || !GestureHelper.CanRecognize(Widget, h => h.CanHandleDelta(e)))
			return;
		HandleDelta(e);
	}

	bool IWinUIGestureHandler.CanHandleDelta(ManipulationDeltaRoutedEventArgs e) => Enabled && CanHandleDelta(e);

	bool IWinUIGestureHandler.CanHandleWheel(SizeF delta, bool isControlPressed) => Enabled && CanHandleWheel(delta, isControlPressed);

	protected abstract bool CanHandleDelta(ManipulationDeltaRoutedEventArgs e);

	protected abstract void HandleDelta(ManipulationDeltaRoutedEventArgs e);

	protected virtual bool CanHandleWheel(SizeF delta, bool isControlPressed) => false;
}

public class MagnificationGestureHandler : GestureHandler<MagnificationGesture>, MagnificationGesture.IHandler
{
	float _magnification;

	public float Magnification => _magnification;

	/// <summary>
	/// Gets or sets a value indicating whether Ctrl+MouseWheel activates the gesture. Defaults to true.
	/// </summary>
	/// <remarks>
	/// Windows sends precision touchpad pinches to apps as Ctrl+MouseWheel.
	/// </remarks>
	public bool EnableWheelMagnification { get; set; } = true;

	/// <summary>
	/// Gets or sets the magnification per wheel notch when handling Ctrl+MouseWheel. Defaults to 0.1 (10% per notch).
	/// </summary>
	public float WheelMagnificationStep { get; set; } = 0.1f;

	protected override bool CanHandleDelta(ManipulationDeltaRoutedEventArgs e)
	{
		var scale = e.Delta.Scale;
		return scale > 0 && !float.IsNaN(scale) && scale != 1f;
	}

	protected override void HandleDelta(ManipulationDeltaRoutedEventArgs e)
	{
		var scale = e.Delta.Scale;
		if (scale <= 0 || float.IsNaN(scale))
			return;
		_magnification = scale - 1f;
		if (_magnification == 0f)
			return;
		Callback.OnActivated(Widget, EventArgs.Empty);
	}

	protected override bool CanHandleWheel(SizeF delta, bool isControlPressed) => EnableWheelMagnification && isControlPressed && !delta.IsZero;

	protected override void OnAttached(mux.UIElement element)
	{
		element.AddHandler(mux.UIElement.PointerWheelChangedEvent, new PointerEventHandler(OnPointerWheelChanged), true);
	}

	protected override void OnDetaching(mux.UIElement element)
	{
		element.RemoveHandler(mux.UIElement.PointerWheelChangedEvent, new PointerEventHandler(OnPointerWheelChanged));
	}

	void OnPointerWheelChanged(object sender, PointerRoutedEventArgs e)
	{
		if (!Enabled || !EnableWheelMagnification || !e.KeyModifiers.HasFlag(Windows.System.VirtualKeyModifiers.Control) || Element == null)
			return;

		var delta = GestureHelper.GetWheelDelta(e.GetCurrentPoint(Element).Properties);
		if (delta.Height == 0 || !GestureHelper.CanRecognize(Widget, h => h.CanHandleWheel(delta, true)))
			return;

		_magnification = delta.Height * WheelMagnificationStep;
		Callback.OnActivated(Widget, EventArgs.Empty);
		// so a parent scroll viewer doesn't zoom or scroll as well
		e.Handled = true;
	}
}

public class RotationGestureHandler : GestureHandler<RotationGesture>, RotationGesture.IHandler
{
	float _rotation;

	public float Rotation => _rotation;

	protected override bool CanHandleDelta(ManipulationDeltaRoutedEventArgs e)
	{
		var rotation = e.Delta.Rotation;
		return rotation != 0 && !float.IsNaN(rotation);
	}

	protected override void HandleDelta(ManipulationDeltaRoutedEventArgs e)
	{
		// the change since the last delta in degrees, clockwise positive
		var rotation = e.Delta.Rotation;
		if (rotation == 0 || float.IsNaN(rotation))
			return;
		_rotation = rotation;
		Callback.OnActivated(Widget, EventArgs.Empty);
	}
}

public class PanGestureHandler : GestureHandler<PanGesture>, PanGesture.IHandler
{
	PointF _translation;
	PointF _velocity;
	bool _enableMousePan = true;
	MouseButtons _mouseButtons = MouseButtons.Primary;
	bool _mousePanHooked;
	Microsoft.UI.Xaml.Input.Pointer? _mousePanPointer;
	wf.Point _lastMousePosition;
	DateTime _lastMouseTime;

	public PointF Translation => _translation;
	public PointF Velocity => _velocity;

	/// <summary>
	/// Gets or sets a value indicating whether dragging with the mouse activates the gesture. Defaults to true.
	/// </summary>
	/// <remarks>
	/// Pressing the <see cref="Buttons"/> captures the mouse and reports the translation on each move until one of them is released.
	/// Touch and pen always activate the gesture.
	/// </remarks>
	public bool EnableMousePan
	{
		get => _enableMousePan;
		set
		{
			if (_enableMousePan == value)
				return;
			_enableMousePan = value;
			UpdateMouseHooks();
		}
	}

	public MouseButtons Buttons
	{
		get => _mouseButtons;
		set
		{
			if (_mouseButtons == value)
				return;
			_mouseButtons = value;
			CancelMousePan();
		}
	}

	protected override bool CanHandleDelta(ManipulationDeltaRoutedEventArgs e)
	{
		var t = e.Delta.Translation;
		return t.X != 0 || t.Y != 0;
	}

	protected override void HandleDelta(ManipulationDeltaRoutedEventArgs e)
	{
		var t = e.Delta.Translation;
		if (t.X == 0 && t.Y == 0)
			return;
		_translation = new PointF((float)t.X, (float)t.Y);
		// velocity is in pixels per millisecond
		var v = e.Velocities.Linear;
		_velocity = new PointF((float)(v.X * 1000.0), (float)(v.Y * 1000.0));
		Callback.OnActivated(Widget, EventArgs.Empty);
	}

	protected override void OnAttached(mux.UIElement element) => UpdateMouseHooks();

	protected override void OnDetaching(mux.UIElement element) => DetachMouseEvents(element);

	void UpdateMouseHooks()
	{
		var element = Element;
		if (element == null)
			return;
		if (_enableMousePan)
			AttachMouseEvents(element);
		else
			DetachMouseEvents(element);
	}

	void AttachMouseEvents(mux.UIElement element)
	{
		if (_mousePanHooked)
			return;
		// handled events too, as controls like buttons handle presses themselves
		element.AddHandler(mux.UIElement.PointerPressedEvent, new PointerEventHandler(OnPointerPressed), true);
		element.AddHandler(mux.UIElement.PointerMovedEvent, new PointerEventHandler(OnPointerMoved), true);
		element.AddHandler(mux.UIElement.PointerReleasedEvent, new PointerEventHandler(OnPointerReleased), true);
		element.PointerCaptureLost += OnPointerCaptureLost;
		_mousePanHooked = true;
	}

	void DetachMouseEvents(mux.UIElement element)
	{
		if (!_mousePanHooked)
			return;
		element.RemoveHandler(mux.UIElement.PointerPressedEvent, new PointerEventHandler(OnPointerPressed));
		element.RemoveHandler(mux.UIElement.PointerMovedEvent, new PointerEventHandler(OnPointerMoved));
		element.RemoveHandler(mux.UIElement.PointerReleasedEvent, new PointerEventHandler(OnPointerReleased));
		element.PointerCaptureLost -= OnPointerCaptureLost;
		_mousePanHooked = false;
		CancelMousePan();
	}

	void CancelMousePan()
	{
		var pointer = _mousePanPointer;
		if (pointer == null)
			return;
		_mousePanPointer = null;
		Element?.ReleasePointerCapture(pointer);
	}

	void OnPointerPressed(object sender, PointerRoutedEventArgs e) => UpdateMousePan(e);

	void OnPointerReleased(object sender, PointerRoutedEventArgs e) => UpdateMousePan(e);

	void OnPointerMoved(object sender, PointerRoutedEventArgs e)
	{
		// pressing or releasing another button while one is down only comes through as a move
		if (UpdateMousePan(e) || _mousePanPointer == null || Element == null)
			return;

		var position = e.GetCurrentPoint(Element).Position;
		var dx = position.X - _lastMousePosition.X;
		var dy = position.Y - _lastMousePosition.Y;
		var now = DateTime.UtcNow;
		var dt = (now - _lastMouseTime).TotalSeconds;
		_lastMousePosition = position;
		_lastMouseTime = now;
		if (dx == 0 && dy == 0 || !Enabled)
			return;
		_translation = new PointF((float)dx, (float)dy);
		_velocity = dt > 0 ? new PointF((float)(dx / dt), (float)(dy / dt)) : PointF.Empty;
		Callback.OnActivated(Widget, EventArgs.Empty);
	}

	/// <summary>Starts or ends a mouse pan when one of the buttons changes, returning true if it did.</summary>
	bool UpdateMousePan(PointerRoutedEventArgs e)
	{
		var element = Element;
		if (element == null || e.Pointer.PointerDeviceType != PointerDeviceType.Mouse)
			return false;
		var point = e.GetCurrentPoint(element);
		var (changed, isPressed) = GetChangedButton(point.Properties.PointerUpdateKind);
		if ((changed & _mouseButtons) == 0)
			return false;

		if (!isPressed)
		{
			// releasing any one of the buttons ends the pan
			if (_mousePanPointer == null)
				return false;
			CancelMousePan();
			return true;
		}

		if (!Enabled || _mousePanPointer != null || (GetPressedButtons(point.Properties) & _mouseButtons) != _mouseButtons)
			return false;
		if (!element.CapturePointer(e.Pointer))
			return false;
		_mousePanPointer = e.Pointer;
		_lastMousePosition = point.Position;
		_lastMouseTime = DateTime.UtcNow;
		return true;
	}

	void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
	{
		if (_mousePanPointer?.PointerId == e.Pointer.PointerId)
			_mousePanPointer = null;
	}

	static (MouseButtons Button, bool IsPressed) GetChangedButton(PointerUpdateKind kind) => kind switch
	{
		PointerUpdateKind.LeftButtonPressed => (MouseButtons.Primary, true),
		PointerUpdateKind.LeftButtonReleased => (MouseButtons.Primary, false),
		PointerUpdateKind.RightButtonPressed => (MouseButtons.Alternate, true),
		PointerUpdateKind.RightButtonReleased => (MouseButtons.Alternate, false),
		PointerUpdateKind.MiddleButtonPressed => (MouseButtons.Middle, true),
		PointerUpdateKind.MiddleButtonReleased => (MouseButtons.Middle, false),
		_ => (MouseButtons.None, false)
	};

	static MouseButtons GetPressedButtons(PointerPointProperties properties)
	{
		var buttons = MouseButtons.None;
		if (properties.IsLeftButtonPressed)
			buttons |= MouseButtons.Primary;
		if (properties.IsRightButtonPressed)
			buttons |= MouseButtons.Alternate;
		if (properties.IsMiddleButtonPressed)
			buttons |= MouseButtons.Middle;
		return buttons;
	}
}

public class ScrollGestureHandler : WidgetHandler<object, ScrollGesture>, ScrollGesture.IHandler, IWinUIGestureHandler
{
	mux.UIElement? _element;
	DateTime _previousTime;
	SizeF _delta;
	PointF _velocity;

	protected new Gesture.ICallback Callback => (Gesture.ICallback)((ICallbackSource)Widget).Callback;

	public bool Enabled { get; set; } = true;

	Gesture IWinUIGestureHandler.Gesture => Widget;

	public SizeF Delta => _delta;
	public PointF Velocity => _velocity;

	// Windows applies a reversed scrolling direction to the deltas without saying that it did, so there is no way to tell
	public bool IsDirectionInverted => false;

	public void AttachTo(mux.UIElement element)
	{
		Detach();
		_element = element;
		// handled events too, so it still sees the wheel when a child scrolls
		element.AddHandler(mux.UIElement.PointerWheelChangedEvent, new PointerEventHandler(OnPointerWheelChanged), true);
	}

	public void Detach()
	{
		_element?.RemoveHandler(mux.UIElement.PointerWheelChangedEvent, new PointerEventHandler(OnPointerWheelChanged));
		_element = null;
	}

	void OnPointerWheelChanged(object sender, PointerRoutedEventArgs e)
	{
		if (!Enabled || _element == null)
			return;
		var notches = GestureHelper.GetWheelDelta(e.GetCurrentPoint(_element).Properties);
		var delta = new SizeF(notches.Width * Widget.WheelScrollAmount, notches.Height * Widget.WheelScrollAmount);
		var isControlPressed = e.KeyModifiers.HasFlag(Windows.System.VirtualKeyModifiers.Control);
		if (delta.IsZero || !GestureHelper.CanRecognize(Widget, h => h.CanHandleWheel(delta, isControlPressed)))
			return;

		var now = DateTime.UtcNow;
		var dt = _previousTime == default ? 0 : (now - _previousTime).TotalSeconds;
		_previousTime = now;

		_delta = delta;
		_velocity = dt > 0 ? new PointF((float)(delta.Width / dt), (float)(delta.Height / dt)) : PointF.Empty;
		Callback.OnActivated(Widget, EventArgs.Empty);
	}

	bool IWinUIGestureHandler.CanHandleDelta(ManipulationDeltaRoutedEventArgs e) => false;

	// Ctrl+Wheel is left to gestures that claim it, like MagnificationGesture for touchpad pinches
	bool IWinUIGestureHandler.CanHandleWheel(SizeF delta, bool isControlPressed) => Enabled && !isControlPressed && !delta.IsZero;
}
