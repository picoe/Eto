using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Eto.WinUI.Drawing;
using Microsoft.Graphics.Canvas.UI.Xaml;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Eto.WinUI.Forms.Controls;



public class DrawableHandler : WinUIBorderedContainer<CanvasControl, Drawable, Drawable.ICallback>, Drawable.IHandler
{
	private Eto.Forms.Control? _content;
	// the canvas paints the whole area and the content sits on top, as the canvas can't host children itself
	readonly Microsoft.UI.Xaml.Controls.Grid _surface = new();
	readonly Border _contentHost = new();

	public bool SupportsCreateGraphics => false;

	public bool CanFocus
	{
		get => Control.IsTabStop;
		set => Control.IsTabStop = value;
	}

	public Eto.Forms.Control? Content
	{
		get => _content;
		set
		{
			if (_content != value)
			{
				_content = value;
				_contentHost.Child = value.ToNative();
			}
		}
	}
	public override Padding Padding
	{
		get => _contentHost.Padding.ToEto();
		set => _contentHost.Padding = value.ToWinUI();
	}

	public override Size ClientSize
	{
		get => Control.IsLoaded ? new Size((int)Math.Round(Control.ActualWidth), (int)Math.Round(Control.ActualHeight)) : base.ClientSize;
		set => base.ClientSize = value;
	}

	public void Create()
	{
	}

	public void Create(bool largeCanvas)
	{
	}

	protected override CanvasControl CreateControl()
	{
		var canvas = new CanvasControl();
		canvas.Name = "canvas";
		return canvas;
	}

	protected override void Initialize()
	{
		base.Initialize();

		// WinUI raises an extra Unloaded for a canvas that was in the tree when a ContentControl above it was measured
		// before its window was shown, after which Win2D never redraws (microsoft/Win2D#700). So the canvas is only
		// ever added to a live tree.
		var border = (ContentControl)ContainerControl;
		_surface.Children.Add(_contentHost);
		border.Content = _surface;

		// WinUI holds on to an element with handlers like these until it's loaded, which may never happen, so they
		// only reference this weakly
		var weak = new WeakReference<DrawableHandler>(this);
		_surface.Loaded += (s, e) =>
		{
			if (!weak.TryGetTarget(out var handler))
				return;
			if (!handler._surface.Children.Contains(handler.Control))
				handler._surface.Children.Insert(0, handler.Control);
			if (!handler._surface.Children.Contains(handler._contentHost))
				handler._surface.Children.Add(handler._contentHost);
		};
		_surface.Unloaded += (s, e) =>
		{
			if (!weak.TryGetTarget(out var handler) || handler._surface.IsLoaded)
				return;
			handler._surface.Children.Remove(handler.Control);
			// otherwise the surface keeps the content, and so this control and its parents, alive after it is removed
			handler._surface.Children.Remove(handler._contentHost);
		};
		Control.Draw += (s, e) =>
		{
			if (weak.TryGetTarget(out var handler))
				handler.HandleDraw(e);
		};
	}

	void HandleDraw(CanvasDrawEventArgs e)
	{
		// disposing closes any clip layer, which must happen before the session ends
		var bounds = new RectangleF(0, 0, (float)Control.ActualWidth, (float)Control.ActualHeight);
		using var g = new Graphics(new GraphicsHandler(e.DrawingSession, bounds));
		var args = new PaintEventArgs(g, bounds);
		Callback.OnPaint(Widget, args);
	}


	public Graphics CreateGraphics()
	{
		// Win2D's CanvasControl only hands out a drawing session during its Draw event
		throw new NotSupportedException("Drawable.CreateGraphics is not supported on WinUI, draw in the Paint event instead");
	}

	public void Update(Rectangle region)
	{
		Control.Invalidate();
	}

	// no IME text input on WinUI drawables yet, so there is never a composition in progress
	public void CancelTextComposition()
	{
	}

	public void CommitTextComposition()
	{
	}

	public override void Invalidate(bool invalidateChildren)
	{
		Control.Invalidate();
		base.Invalidate(invalidateChildren);
	}

	public override void Invalidate(Rectangle rect, bool invalidateChildren)
	{
		Control.Invalidate();
		base.Invalidate(rect, invalidateChildren);
	}
}
