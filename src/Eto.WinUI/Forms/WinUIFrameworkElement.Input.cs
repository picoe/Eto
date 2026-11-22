using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;

namespace Eto.WinUI.Forms;

// Shown, keyboard, cursor and drag/drop support for all controls
public abstract partial class WinUIFrameworkElement<TControl, TWidget, TCallback>
{
	// the args Eto last marked as handled, so outer controls listening to handled events too can skip them
	static object? s_etoHandledKeyArgs;
	static PointerPoint? s_lastPointerPoint;

	/// <summary>Element that key events are attached to.</summary>
	protected virtual mux.UIElement KeyEventElement => ContainerControl;

	/// <summary>Element that drag and drop events are attached to.</summary>
	protected virtual mux.UIElement DragEventElement => ContainerControl;

	Cursor? _cursor;
	public virtual Cursor Cursor
	{
		get => _cursor!;
		set
		{
			_cursor = value;
			CursorHandler.SetCursor(MouseEventElement, value);
		}
	}

	bool AttachInputEvent(string id)
	{
		switch (id)
		{
			case Eto.Forms.Control.ShownEvent:
				ContainerControl.Loaded += HandleShownLoaded;
				ContainerControl.RegisterPropertyChangedCallback(mux.UIElement.VisibilityProperty, HandleShownVisibilityChanged);
				return true;
			case Eto.Forms.Control.KeyDownEvent:
				// handled events too, as controls like TextBox mark most keys as handled
				KeyEventElement.AddHandler(mux.UIElement.KeyDownEvent, new KeyEventHandler(HandleKeyDown), true);
				KeyEventElement.CharacterReceived += HandleCharacterReceived;
				return true;
			case Eto.Forms.Control.TextInputEvent:
				HandleEvent(Eto.Forms.Control.KeyDownEvent);
				return true;
			case Eto.Forms.Control.KeyUpEvent:
				KeyEventElement.AddHandler(mux.UIElement.KeyUpEvent, new KeyEventHandler(HandleKeyUp), true);
				return true;
			case Eto.Forms.Control.DragEnterEvent:
				DragEventElement.DragEnter += HandleDragEnter;
				HandleEvent(Eto.Forms.Control.DragOverEvent);
				return true;
			case Eto.Forms.Control.DragOverEvent:
				DragEventElement.DragOver += HandleDragOver;
				return true;
			case Eto.Forms.Control.DragLeaveEvent:
				DragEventElement.DragLeave += HandleDragLeave;
				HandleEvent(Eto.Forms.Control.DragEnterEvent);
				return true;
			case Eto.Forms.Control.DragDropEvent:
				DragEventElement.Drop += HandleDrop;
				HandleEvent(Eto.Forms.Control.DragOverEvent);
				return true;
			case Eto.Forms.Control.DragEndEvent:
				// raised by DoDragDrop when the drag completes
				return true;
			default:
				return false;
		}
	}

	void HandleShownLoaded(object sender, mux.RoutedEventArgs e) => ShownQueue.Add(ContainerControl, RaiseShownIfVisible);

	void HandleShownVisibilityChanged(mux.DependencyObject sender, mux.DependencyProperty dp)
	{
		if (ContainerControl.IsLoaded)
			RaiseShownIfVisible();
	}

	void RaiseShownIfVisible()
	{
		if (Widget.IsDisposed || !ContainerControl.IsLoaded)
			return;
		// only when it is actually visible, not just loaded inside a collapsed parent
		for (var element = (mux.DependencyObject)ContainerControl; element != null; element = muxm.VisualTreeHelper.GetParent(element))
		{
			if (element is mux.UIElement uiElement && uiElement.Visibility != mux.Visibility.Visible)
				return;
		}
		Callback.OnShown(Widget, EventArgs.Empty);
	}

	void HandleKeyDown(object sender, KeyRoutedEventArgs e)
	{
		if (Widget.IsDisposed || ReferenceEquals(s_etoHandledKeyArgs, e))
			return;
		var args = e.ToEto(KeyEventType.KeyDown);
		if (args.KeyData == Keys.None)
			return;
		Callback.OnKeyDown(Widget, args);
		if (args.Handled)
		{
			e.Handled = true;
			s_etoHandledKeyArgs = e;
		}
	}

	void HandleKeyUp(object sender, KeyRoutedEventArgs e)
	{
		if (Widget.IsDisposed || ReferenceEquals(s_etoHandledKeyArgs, e))
			return;
		var args = e.ToEto(KeyEventType.KeyUp);
		if (args.KeyData == Keys.None)
			return;
		Callback.OnKeyUp(Widget, args);
		if (args.Handled)
		{
			e.Handled = true;
			s_etoHandledKeyArgs = e;
		}
	}

	void HandleCharacterReceived(mux.UIElement sender, CharacterReceivedRoutedEventArgs e)
	{
		if (Widget.IsDisposed || e.Handled || char.IsControl(e.Character))
			return;

		var text = e.Character.ToString();
		var textArgs = new TextInputEventArgs(text);
		Callback.OnTextInput(Widget, textArgs);
		if (textArgs.Cancel)
		{
			e.Handled = true;
			return;
		}

		// like other platforms, typed characters also come through KeyDown with KeyChar set
		var args = new Eto.Forms.KeyEventArgs(Keys.None, KeyEventType.KeyDown, e.Character);
		Callback.OnKeyDown(Widget, args);
		e.Handled = args.Handled;
	}

	/// <summary>Remembers the last pointer seen, as WinUI needs one to start a drag.</summary>
	internal static void SetLastPointerPoint(PointerPoint point) => s_lastPointerPoint = point;

	/// <summary>The control a drag was started from with DoDragDrop, if it's still going.</summary>
	internal static Control? DragSourceControl { get; private set; }

	/// <summary>The data of the drag started with DoDragDrop, if it's still going.</summary>
	internal static DataObject? DragSourceData { get; private set; }

	public virtual void DoDragDrop(DataObject data, DragEffects allowedEffects, Image image, PointF cursorOffset)
	{
		var point = s_lastPointerPoint;
		var element = DragEventElement;
		if (point == null)
			throw new InvalidOperationException("DoDragDrop must be called while handling a mouse event");

		void Starting(mux.UIElement sender, mux.DragStartingEventArgs e)
		{
			e.AllowedOperations = allowedEffects.ToWinUI();
			DataObjectHandler.CopyTo(data, e.Data);
			// without content WinUI shows a snapshot of the whole control
			// the image is shown in physical pixels
			var scale = (float)(element.XamlRoot?.RasterizationScale ?? 1);
			if (CreateDragImage(image, scale) is Windows.Graphics.Imaging.SoftwareBitmap dragImage)
				e.DragUI.SetContentFromSoftwareBitmap(dragImage, new wf.Point(cursorOffset.X * scale, cursorOffset.Y * scale));
			else if (image == null)
				SetDefaultDragImage(e);
		}

		async void SetDefaultDragImage(mux.DragStartingEventArgs e)
		{
			var deferral = e.GetDeferral();
			try
			{
				var defaultImage = await CreateDefaultDragImageAsync();
				if (defaultImage != null)
					e.DragUI.SetContentFromSoftwareBitmap(defaultImage.Value.Image, defaultImage.Value.Anchor);
			}
			finally
			{
				deferral.Complete();
			}
		}

		DragSourceControl = Widget;
		DragSourceData = data;
		element.DragStarting += Starting;
		var operation = element.StartDragAsync(point);
		operation.Completed = (info, status) =>
		{
			var result = status == Windows.Foundation.AsyncStatus.Completed ? info.GetResults() : Windows.ApplicationModel.DataTransfer.DataPackageOperation.None;
			Application.Instance.AsyncInvoke(() =>
			{
				element.DragStarting -= Starting;
				DragSourceControl = null;
				DragSourceData = null;
				if (Widget.IsDisposed)
					return;
				var args = new DragEventArgs(Widget, data, allowedEffects, PointFromScreen(Mouse.Position), KeyMap.GetModifiers(), Mouse.Buttons);
				args.Effects = result.ToEto();
				Callback.OnDragEnd(Widget, args);
			});
		};
	}

	/// <summary>Creates the image to drag when DoDragDrop isn't given one, or null to show a snapshot of the control.</summary>
	/// <returns>The image and where the pointer sits on it</returns>
	protected virtual Task<(Windows.Graphics.Imaging.SoftwareBitmap Image, wf.Point Anchor)?> CreateDefaultDragImageAsync()
		=> Task.FromResult<(Windows.Graphics.Imaging.SoftwareBitmap, wf.Point)?>(null);

	static Windows.Graphics.Imaging.SoftwareBitmap? CreateDragImage(Image? image, float scale)
	{
		if (image?.Handler is not Eto.WinUI.Drawing.IWinUIImage winUIImage)
			return null;
		var device = Microsoft.Graphics.Canvas.CanvasDevice.GetSharedDevice();
		var size = image.Size;
		var bitmap = winUIImage.GetCanvasBitmap(device, scale, size);
		if (bitmap == null)
			return null;
		// draw at the image's size in physical pixels, as a bitmap's own pixels ignore the scale
		var width = Math.Max(1, (int)Math.Ceiling(size.Width * scale));
		var height = Math.Max(1, (int)Math.Ceiling(size.Height * scale));
		using var target = new Microsoft.Graphics.Canvas.CanvasRenderTarget(device, width, height, 96);
		using (var ds = target.CreateDrawingSession())
		{
			ds.Clear(Microsoft.UI.Colors.Transparent);
			ds.DrawImage(bitmap, new wf.Rect(0, 0, width, height));
		}
		return Windows.Graphics.Imaging.SoftwareBitmap.CreateCopyFromBuffer(
			System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.AsBuffer(target.GetPixelBytes()),
			Windows.Graphics.Imaging.BitmapPixelFormat.Bgra8,
			width,
			height,
			Windows.Graphics.Imaging.BitmapAlphaMode.Premultiplied);
	}

	DragEventArgs CreateDragEventArgs(mux.DragEventArgs e)
	{
		var data = DragSourceData ?? new DataObject(new DataObjectHandler(e.DataView));
		var modifiers = Keys.None;
		var buttons = MouseButtons.None;
		var dragModifiers = e.Modifiers;
		if (dragModifiers.HasFlag(Windows.ApplicationModel.DataTransfer.DragDrop.DragDropModifiers.Shift))
			modifiers |= Keys.Shift;
		if (dragModifiers.HasFlag(Windows.ApplicationModel.DataTransfer.DragDrop.DragDropModifiers.Control))
			modifiers |= Keys.Control;
		if (dragModifiers.HasFlag(Windows.ApplicationModel.DataTransfer.DragDrop.DragDropModifiers.Alt))
			modifiers |= Keys.Alt;
		if (dragModifiers.HasFlag(Windows.ApplicationModel.DataTransfer.DragDrop.DragDropModifiers.LeftButton))
			buttons |= MouseButtons.Primary;
		if (dragModifiers.HasFlag(Windows.ApplicationModel.DataTransfer.DragDrop.DragDropModifiers.RightButton))
			buttons |= MouseButtons.Alternate;
		if (dragModifiers.HasFlag(Windows.ApplicationModel.DataTransfer.DragDrop.DragDropModifiers.MiddleButton))
			buttons |= MouseButtons.Middle;
		var location = e.GetPosition(ContainerControl).ToEto();
		return new WinUIDragEventArgs(DragSourceControl, data, e.AllowedOperations.ToEto(), location, modifiers, buttons, GetDragControlObject(e));
	}

	/// <summary>Gets the object for <see cref="DragEventArgs.ControlObject"/>, such as a grid's drag info.</summary>
	protected virtual object? GetDragControlObject(mux.DragEventArgs e) => e;

	/// <summary>Called after the DragOver event, with the effects it accepted.</summary>
	protected virtual void OnDragOverHandled(DragEventArgs args)
	{
	}

	/// <summary>Called before the DragDrop event is raised.</summary>
	protected virtual void OnBeforeDragDrop(DragEventArgs args)
	{
	}

	/// <summary>Called when a drag enters, leaves or drops, to clear any state from a previous drag over this control.</summary>
	protected virtual void ResetDragState()
	{
	}

	// DragEnter's effects carry over to each DragOver unless it changes them, and the last accepted ones go to DragDrop
	DragEffects? _dragEnterEffects;
	DragEffects? _dragOverEffects;
	// the drop description stays until it's changed, as on Windows its kept with the data
	(string? Format, string? Inner)? _dropDescription;

	void ApplyDropDescription(mux.DragEventArgs e, DragEventArgs args)
	{
		if (args is WinUIDragEventArgs winUIArgs && winUIArgs.DropDescription != null)
			_dropDescription = winUIArgs.DropDescription;
		var description = _dropDescription;
		if (description?.Format is not string format || e.DragUIOverride is not mux.DragUIOverride dragUI)
			return;
		dragUI.Caption = string.Format(format.Replace("{", "{{").Replace("}", "}}").Replace("{{0}}", "{0}"), description.Value.Inner);
		dragUI.IsCaptionVisible = true;
	}

	void HandleDragEnter(object sender, mux.DragEventArgs e)
	{
		if (Widget.IsDisposed)
			return;
		ResetDragState();
		var args = CreateDragEventArgs(e);
		_dropDescription = null;
		Callback.OnDragEnter(Widget, args);
		_dragEnterEffects = _dragOverEffects = args.Effects;
		ApplyDropDescription(e, args);
		e.AcceptedOperation = args.Effects.ToWinUI();
		e.Handled = true;
	}

	void HandleDragOver(object sender, mux.DragEventArgs e)
	{
		if (Widget.IsDisposed)
			return;
		var args = CreateDragEventArgs(e);
		if (_dragEnterEffects != null)
			args.Effects = _dragEnterEffects.Value;
		Callback.OnDragOver(Widget, args);
		_dragOverEffects = args.Effects;
		ApplyDropDescription(e, args);
		OnDragOverHandled(args);
		e.AcceptedOperation = args.Effects.ToWinUI();
		e.Handled = true;
	}

	void HandleDragLeave(object sender, mux.DragEventArgs e)
	{
		_dragEnterEffects = _dragOverEffects = null;
		_dropDescription = null;
		if (Widget.IsDisposed)
			return;
		ResetDragState();
		Callback.OnDragLeave(Widget, CreateDragEventArgs(e));
	}

	void HandleDrop(object sender, mux.DragEventArgs e)
	{
		var accepted = _dragOverEffects ?? e.AcceptedOperation.ToEto();
		_dragEnterEffects = _dragOverEffects = null;
		_dropDescription = null;
		if (Widget.IsDisposed)
			return;
		var args = CreateDragEventArgs(e);
		args.Effects = accepted;
		OnBeforeDragDrop(args);
		Callback.OnDragDrop(Widget, args);
		ResetDragState();
		e.AcceptedOperation = args.Effects.ToWinUI();
		e.Handled = true;
	}
}

class WinUIDragEventArgs : DragEventArgs
{
	public WinUIDragEventArgs(Control? source, DataObject data, DragEffects allowedEffects, PointF location, Keys modifiers, MouseButtons buttons, object? controlObject)
		: base(source, data, allowedEffects, location, modifiers, buttons, controlObject)
	{
	}

	/// <summary>The description set during this event, if any.</summary>
	public (string? Format, string? Inner)? DropDescription { get; private set; }

	public override bool SupportsDropDescription => true;

	public override void SetDropDescription(string format, string? inner = null) => DropDescription = (format, inner);
}

static class DragConversions
{
	public static Windows.ApplicationModel.DataTransfer.DataPackageOperation ToWinUI(this DragEffects effects)
	{
		var result = Windows.ApplicationModel.DataTransfer.DataPackageOperation.None;
		if (effects.HasFlag(DragEffects.Copy))
			result |= Windows.ApplicationModel.DataTransfer.DataPackageOperation.Copy;
		if (effects.HasFlag(DragEffects.Move))
			result |= Windows.ApplicationModel.DataTransfer.DataPackageOperation.Move;
		if (effects.HasFlag(DragEffects.Link))
			result |= Windows.ApplicationModel.DataTransfer.DataPackageOperation.Link;
		return result;
	}

	public static DragEffects ToEto(this Windows.ApplicationModel.DataTransfer.DataPackageOperation operation)
	{
		var result = DragEffects.None;
		if (operation.HasFlag(Windows.ApplicationModel.DataTransfer.DataPackageOperation.Copy))
			result |= DragEffects.Copy;
		if (operation.HasFlag(Windows.ApplicationModel.DataTransfer.DataPackageOperation.Move))
			result |= DragEffects.Move;
		if (operation.HasFlag(Windows.ApplicationModel.DataTransfer.DataPackageOperation.Link))
			result |= DragEffects.Link;
		return result;
	}
}

/// <summary>
/// Raises Shown for controls loaded together from parent to child, as WinUI raises Loaded from the children up.
/// </summary>
static class ShownQueue
{
	static List<(mux.DependencyObject Element, Action Raise)>? s_pending;

	public static void Add(mux.DependencyObject element, Action raise)
	{
		if (s_pending == null)
		{
			s_pending = new();
			mud.DispatcherQueue.GetForCurrentThread().TryEnqueue(mud.DispatcherQueuePriority.High, Flush);
		}
		s_pending.Add((element, raise));
	}

	static void Flush()
	{
		var pending = s_pending;
		s_pending = null;
		if (pending == null)
			return;
		foreach (var item in pending.OrderBy(r => GetDepth(r.Element)))
			item.Raise();
	}

	static int GetDepth(mux.DependencyObject element)
	{
		var depth = 0;
		for (var parent = muxm.VisualTreeHelper.GetParent(element); parent != null; parent = muxm.VisualTreeHelper.GetParent(parent))
			depth++;
		return depth;
	}
}
