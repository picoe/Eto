using System.Numerics;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Brushes;

namespace Eto.WinUI.Drawing;

/// <summary>
/// Thread-agnostic brush description that provides a Win2D brush for a drawing session's device.
/// </summary>
abstract class BrushData : IDisposable
{
	readonly object _sync = new();
	ICanvasBrush? _brush;
	CanvasDevice? _device;

	/// <summary>Gets the Win2D brush for the creator's device, which this object owns.</summary>
	public ICanvasBrush Get(ICanvasResourceCreator creator)
	{
		var device = creator.Device;
		lock (_sync)
		{
			// creating a brush per draw call churns WinRT objects, whose memory pressure forces full GCs every frame
			if (_brush == null || !ReferenceEquals(_device, device))
			{
				(_brush as IDisposable)?.Dispose();
				_brush = Create(creator);
				_device = device;
			}
			else
				Update(_brush, creator);
			return _brush;
		}
	}

	protected abstract ICanvasBrush Create(ICanvasResourceCreator creator);

	/// <summary>Applies state that can change without the brush being recreated.</summary>
	protected virtual void Update(ICanvasBrush brush, ICanvasResourceCreator creator)
	{
	}

	/// <summary>Recreates the Win2D brush the next time it is used.</summary>
	protected void Invalidate()
	{
		lock (_sync)
		{
			// D2D keeps its own reference while a pending draw still uses the old brush
			(_brush as IDisposable)?.Dispose();
			_brush = null;
			_device = null;
		}
	}

	public void Dispose() => Invalidate();
}

sealed class SolidBrushData : BrushData
{
	Color _color;

	public Color Color
	{
		get => _color;
		set
		{
			_color = value;
			Invalidate();
		}
	}

	protected override ICanvasBrush Create(ICanvasResourceCreator creator) => new CanvasSolidColorBrush(creator, Color.ToWinUI());
}

abstract class TransformBrushData : BrushData
{
	Matrix3x2 _appliedTransform;

	// read on each use, as the matrix can be changed after it is assigned
	public IMatrix? Transform { get; set; }

	protected Matrix3x2 NativeTransform => Transform?.ControlObject is Matrix3x2 matrix ? matrix : Matrix3x2.Identity;

	/// <summary>Sets the brush's transform, skipping the native call when it hasn't changed.</summary>
	protected void ApplyTransform(ICanvasBrush brush, bool force = false)
	{
		var transform = NativeTransform;
		if (!force && transform == _appliedTransform)
			return;
		_appliedTransform = transform;
		brush.Transform = GetBrushTransform(brush, transform);
	}

	protected virtual Matrix3x2 GetBrushTransform(ICanvasBrush brush, Matrix3x2 transform) => transform;

	protected override void Update(ICanvasBrush brush, ICanvasResourceCreator creator) => ApplyTransform(brush);
}

abstract class GradientBrushData : TransformBrushData
{
	Color _startColor;
	Color _endColor;
	GradientWrapMode _wrapMode;

	public Color StartColor
	{
		get => _startColor;
		set
		{
			_startColor = value;
			Invalidate();
		}
	}

	public Color EndColor
	{
		get => _endColor;
		set
		{
			_endColor = value;
			Invalidate();
		}
	}

	public GradientWrapMode WrapMode
	{
		get => _wrapMode;
		set
		{
			_wrapMode = value;
			Invalidate();
		}
	}

	protected CanvasGradientStop[] Stops =>
	[
		new CanvasGradientStop { Position = 0f, Color = StartColor.ToWinUI() },
		new CanvasGradientStop { Position = 1f, Color = EndColor.ToWinUI() }
	];

	protected CanvasEdgeBehavior EdgeBehavior => WrapMode switch
	{
		GradientWrapMode.Repeat => CanvasEdgeBehavior.Wrap,
		GradientWrapMode.Reflect => CanvasEdgeBehavior.Mirror,
		_ => CanvasEdgeBehavior.Clamp
	};
}

sealed class LinearGradientBrushData : GradientBrushData
{
	public PointF StartPoint { get; set; }

	public PointF EndPoint { get; set; }

	protected override ICanvasBrush Create(ICanvasResourceCreator creator)
	{
		var brush = new CanvasLinearGradientBrush(creator, Stops, EdgeBehavior, CanvasAlphaMode.Premultiplied)
		{
			StartPoint = new Vector2(StartPoint.X, StartPoint.Y),
			EndPoint = new Vector2(EndPoint.X, EndPoint.Y)
		};
		ApplyTransform(brush, true);
		return brush;
	}
}

sealed class RadialGradientBrushData : GradientBrushData
{
	public PointF Center { get; set; }

	public PointF GradientOrigin { get; set; }

	public SizeF Radius { get; set; }

	protected override ICanvasBrush Create(ICanvasResourceCreator creator)
	{
		var brush = new CanvasRadialGradientBrush(creator, Stops, EdgeBehavior, CanvasAlphaMode.Premultiplied)
		{
			Center = new Vector2(Center.X, Center.Y),
			OriginOffset = new Vector2(GradientOrigin.X - Center.X, GradientOrigin.Y - Center.Y),
			RadiusX = Radius.Width,
			RadiusY = Radius.Height
		};
		ApplyTransform(brush, true);
		return brush;
	}
}

sealed class TextureBrushData : TransformBrushData
{
	float _opacity = 1f;
	CanvasBitmap? _bitmap;

	public required Image Image { get; init; }

	public float Opacity
	{
		get => _opacity;
		set
		{
			_opacity = value;
			Invalidate();
		}
	}

	CanvasBitmap GetBitmap(ICanvasResourceCreator creator) =>
		(Image.Handler as IWinUIImage)?.GetCanvasBitmap(creator, 1f, Image.Size)
			?? throw new NotSupportedException("Image type is not supported for a TextureBrush");

	protected override ICanvasBrush Create(ICanvasResourceCreator creator)
	{
		_bitmap = GetBitmap(creator);
		var brush = new CanvasImageBrush(creator, _bitmap)
		{
			ExtendX = CanvasEdgeBehavior.Wrap,
			ExtendY = CanvasEdgeBehavior.Wrap,
			Opacity = Opacity
		};
		ApplyTransform(brush, true);
		return brush;
	}

	protected override void Update(ICanvasBrush brush, ICanvasResourceCreator creator)
	{
		// the image's bitmap is replaced when its pixels change
		var bitmap = GetBitmap(creator);
		var changed = !ReferenceEquals(_bitmap, bitmap);
		if (changed)
		{
			_bitmap = bitmap;
			((CanvasImageBrush)brush).Image = bitmap;
		}
		ApplyTransform(brush, changed);
	}

	protected override Matrix3x2 GetBrushTransform(ICanvasBrush brush, Matrix3x2 transform)
	{
		// icons may pick a frame whose pixel size differs from the image's logical size
		var size = Image.Size;
		if (_bitmap is CanvasBitmap bitmap && size.Width > 0 && size.Height > 0
			&& (bitmap.SizeInPixels.Width != size.Width || bitmap.SizeInPixels.Height != size.Height))
			return Matrix3x2.CreateScale((float)size.Width / bitmap.SizeInPixels.Width, (float)size.Height / bitmap.SizeInPixels.Height) * transform;
		return transform;
	}
}
