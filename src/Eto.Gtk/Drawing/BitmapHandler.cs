using Eto.Shared.Drawing;

namespace Eto.GtkSharp.Drawing
{
	/// <summary>
	/// Bitmap data handler.
	/// </summary>
	/// <copyright>(c) 2012-2013 by Curtis Wensley</copyright>
	/// <license type="BSD-3">See LICENSE for full terms</license>
	public class BitmapDataHandler : BaseBitmapData
	{
		public BitmapDataHandler(Image image, IntPtr data, int scanWidth, int bitsPerPixel, object controlObject, bool premultipliedAlpha)
			: base(image, data, scanWidth, bitsPerPixel, controlObject, premultipliedAlpha)
		{
		}

		public override int TranslateArgbToData(int argb)
		{
			return unchecked((int)(((uint)argb & 0xFF00FF00) | (((uint)argb & 0xFF) << 16) | (((uint)argb & 0xFF0000) >> 16)));
		}

		public override int TranslateDataToArgb(int bitmapData)
		{
			return unchecked((int)(((uint)bitmapData & 0xFF00FF00) | (((uint)bitmapData & 0xFF) << 16) | (((uint)bitmapData & 0xFF0000) >> 16)));
		}
	}

	/// <summary>
	/// Bitmap data handler for surface data, which is always premultiplied
	/// </summary>
	/// <copyright>(c) 2012-2013 by Curtis Wensley</copyright>
	/// <license type="BSD-3">See LICENSE for full terms</license>
	public class SurfaceBitmapDataHandler : BaseBitmapData
	{
		public SurfaceBitmapDataHandler(Image image, IntPtr data, int scanWidth, int bitsPerPixel, object controlObject, bool premultipliedAlpha)
			: base(image, data, scanWidth, bitsPerPixel, controlObject, premultipliedAlpha)
		{
		}

		public override int TranslateArgbToData(int argb)
		{
			var a = (uint)(byte)(argb >> 24);
			var r = (uint)(byte)(argb >> 16);
			var g = (uint)(byte)(argb >> 8);
			var b = (uint)(byte)(argb);
			r = r * a / 255;
			g = g * a / 255;
			b = b * a / 255;
			return unchecked((int)((a << 24) | (r << 16) | (g << 8) | (b)));
		}

		public override int TranslateDataToArgb(int bitmapData)
		{
			var a = (uint)(byte)(bitmapData >> 24);
			var r = (uint)(byte)(bitmapData >> 16);
			var g = (uint)(byte)(bitmapData >> 8);
			var b = (uint)(byte)(bitmapData);
			if (a > 0 && a < 255)
			{
				// Scaling an image can leave a channel above its alpha, and what exceeds 255 would run over into the next channel.
				b = Math.Min(255, b * 255 / a);
				g = Math.Min(255, g * 255 / a);
				r = Math.Min(255, r * 255 / a);
			}
			return unchecked((int)((a << 24) | (r << 16) | (g << 8) | (b)));
		}
	}

	/// <summary>
	/// Bitmap data handler for surface data of a bitmap without an alpha channel (Cairo.Format.Rgb24).
	/// </summary>
	/// <remarks>
	/// Cairo's Rgb24 format still uses 32 bits per pixel, but the upper byte is unused and its content
	/// is undefined after drawing.  Since the bitmap is always fully opaque, ignore that byte when
	/// reading and force it to 255 when writing instead of treating it as (premultiplied) alpha.
	/// </remarks>
	public class SurfaceRgbBitmapDataHandler : BaseBitmapData
	{
		public SurfaceRgbBitmapDataHandler(Image image, IntPtr data, int scanWidth, int bitsPerPixel, object controlObject)
			: base(image, data, scanWidth, bitsPerPixel, controlObject, false)
		{
		}

		public override int TranslateArgbToData(int argb) => unchecked(argb | (int)0xFF000000);

		public override int TranslateDataToArgb(int bitmapData) => unchecked(bitmapData | (int)0xFF000000);
	}

	/// <summary>
	/// Bitmap handler.
	/// </summary>
	/// <copyright>(c) 2012-2013 by Curtis Wensley</copyright>
	/// <license type="BSD-3">See LICENSE for full terms</license>
	public class BitmapHandler : ImageHandler<Gdk.Pixbuf, Bitmap>, Bitmap.IHandler, IGtkPixbuf
	{
		readonly Dictionary<Size, Gdk.Pixbuf> sizes = new Dictionary<Size, Gdk.Pixbuf>();

		public Cairo.ImageSurface Surface { get; set; }

		Cairo.Surface cairoSurface;

		/// <summary>
		/// Gets a Cairo surface with the bitmap's contents, to use as a source when drawing.
		/// </summary>
		public Cairo.Surface GetCairoSurface()
		{
			if (Surface != null)
				return Surface;
			// converting the pixbuf is slow, so keep it until the bitmap changes
			return cairoSurface ??= Gdk.CairoHelper.SurfaceCreateFromPixbuf(Pixbuf, 1, null);
		}

		void ClearCairoSurface()
		{
			if (cairoSurface == null)
				return;
			((IDisposable)cairoSurface).Dispose();
			cairoSurface = null;
		}

		public bool Alpha { get; set; }

		bool _isAlphaDirty;
		bool _needsAlphaFixup;

		public BitmapHandler()
		{
		}

#if GTK2
		public BitmapHandler(Gdk.Image image)
		{
			Create(image.Width, image.Height, image.BitsPerPixel == 32 ? PixelFormat.Format32bppRgb : PixelFormat.Format24bppRgb);
			Control.GetFromImage(image, image.Colormap ?? Gdk.Colormap.System, 0, 0, 0, 0, image.Width, image.Height);
		}
#endif

		public BitmapHandler(Gdk.Pixbuf pixbuf)
		{
			this.Control = pixbuf;
		}

		public void Create(string fileName)
		{
			Control = new Gdk.Pixbuf(fileName);
		}

		public void Create(Stream stream)
		{
			Control = new Gdk.Pixbuf(stream);
		}

		public void Create(int width, int height, PixelFormat pixelFormat)
		{
			switch (pixelFormat)
			{
				case PixelFormat.Format32bppRgba:
					Control = new Gdk.Pixbuf(Gdk.Colorspace.Rgb, true, 8, width, height);
					Control.Fill(0);
					Alpha = true;
					break;
				case PixelFormat.Format32bppRgb:
					Control = new Gdk.Pixbuf(Gdk.Colorspace.Rgb, true, 8, width, height);
					Control.Fill(0x000000FF);
					_needsAlphaFixup = true;
					break;
				case PixelFormat.Format24bppRgb:
					Control = new Gdk.Pixbuf(Gdk.Colorspace.Rgb, false, 8, width, height);
					Control.Fill(0);
					break;
				/*case PixelFormat.Format16bppRgb555:
							control = new Gdk.Pixbuf(Gdk.Colorspace.Rgb, false, 5, width, height);
							break;*/
				default:
					throw new NotSupportedException();
			}
		}

		public void Create(int width, int height, Graphics graphics)
		{
			Create(width, height, PixelFormat.Format32bppRgba);
		}

		public void Create(Image image, int width, int height, ImageInterpolation interpolation)
		{
			var pixbuf = image.ToGdk();
			Control = pixbuf.ScaleSimple(width, height, interpolation.ToGdk());
			Alpha = Control.HasAlpha;
		}

		/// <summary>
		/// Gets a value indicating that the surface (if any) has an alpha channel, and is therefore premultiplied.
		/// </summary>
		bool SurfaceHasAlpha => Surface?.Format == Cairo.Format.Argb32;

		public BitmapData Lock()
		{
			if (Surface != null)
			{
				if (SurfaceHasAlpha)
					return new SurfaceBitmapDataHandler(Widget, Surface.DataPtr, Surface.Stride, 32, null, true);
				return new SurfaceRgbBitmapDataHandler(Widget, Surface.DataPtr, Surface.Stride, 32, null);
			}
			return InnerLock();
		}

		BitmapData InnerLock()
		{
			return new BitmapDataHandler(Widget, Control.Pixels, Control.Rowstride, Control.HasAlpha ? 32 : 24, null, false);
		}

		public void Unlock(BitmapData bitmapData)
		{
			sizes.Clear();
			ClearCairoSurface();
			SetAlphaDirty();
		}

		public void Save(string fileName, ImageFormat format)
		{
			EnsureData();
			using (var stream = new FileStream(fileName, FileMode.Create, FileAccess.Write))
			{
				Save(stream, format);
			}
		}

		public void Save(Stream stream, ImageFormat format)
		{
			EnsureData();
			var buffer = Control.SaveToBuffer(format.ToGdk());
			stream.Write(buffer, 0, buffer.Length);
		}

		public override Size Size
		{
			get { return new Size(Control.Width, Control.Height); }
		}

		public override void SetImage(Gtk.Image imageView, Gtk.IconSize? iconSize)
		{
			EnsureData();
			if (iconSize != null)
				SetImage(imageView, iconSize.Value, (size, scale) => Control);
			else
				imageView.Pixbuf = Control;
		}

		public void SetAlphaDirty() => _isAlphaDirty = _needsAlphaFixup;

		public override void DrawImage(GraphicsHandler graphics, RectangleF source, RectangleF destination)
		{
			FixupAlpha();
			var context = graphics.Control;
			context.Save();
			context.Rectangle(destination.ToCairo());
			double scalex = 1;
			double scaley = 1;
			if (Math.Abs(source.Width - destination.Width) > 0.5f || Math.Abs(source.Height - destination.Height) > 0.5f)
			{
				scalex = (double)destination.Width / (double)source.Width;
				scaley = (double)destination.Height / (double)source.Height;
				context.Scale(scalex, scaley);
			}
			Cairo.SurfacePattern pattern;
			if (Surface != null)
			{
				// we got a surface (by drawing on the bitmap using Graphics), so use that directly.
				pattern = new Cairo.SurfacePattern(Surface);
				var m = new Cairo.Matrix();
				m.InitTranslate(source.Left - (destination.Left / scalex), source.Top - (destination.Top / scaley));
				pattern.Matrix = m;
				context.SetSource(pattern);
			}
			else
			{
				Gdk.CairoHelper.SetSourcePixbuf(context, Control, (destination.Left / scalex) - source.Left, (destination.Top / scaley) - source.Top);
				pattern = (Cairo.SurfacePattern)context.GetSource();
			}

			pattern.Filter = graphics.ImageInterpolation.ToCairo();
			context.Fill();
			context.Restore();
			pattern.Dispose();

			/*
			Gdk.Pixbuf pb = Control;
			

			if (source.Width != destination.Width || source.Height != destination.Height) {
				Gdk.Pixbuf pbDest = new Gdk.Pixbuf (Gdk.Colorspace.Rgb, true, 8, destination.Width, destination.Height);
				double scalex = (double)(destination.Width) / (double)(source.Width);
				double scaley = (double)(destination.Height) / (double)(source.Height);
				pb.Scale (pbDest, 0, 0, destination.Width, destination.Height, -(source.X * scalex), -(source.Y * scaley),
					scalex, scaley, Gdk.InterpType.Bilinear);
				source.Location = new Point (0, 0);
				pb = pbDest;
			}
			/*
			 *
			pb.RenderToDrawable (graphics.Control, graphics.GC, source.X, source.Y, destination.X, destination.Y, destination.Width, destination.Height, Gdk.RgbDither.None, 0, 0);
			/*
			 *
			Gdk.Pixmap pm, mask;
			pb.RenderPixmapAndMask(out pm, out mask, 0);
			graphics.Drawable.DrawDrawable(graphics.GC, pm, source.X, source.Y, destination.X, destination.Y, destination.Width, destination.Height);
			pm.Dispose();
			mask.Dispose();
			/*
			 *
			graphics.Drawable.DrawPixbuf(null, pb, source.X, source.Y, destination.X, destination.Y, destination.Width, destination.Height, Gdk.RgbDither.None, 0, 0);
			/*
			 */
			/*if (pb != Control)
				pb.Dispose ();*/
		}

		public Gdk.Pixbuf Pixbuf
		{
			get
			{
				EnsureData();
				FixupAlpha();
				return Control;
			}
		}

		public Gdk.Pixbuf GetPixbuf(Size maxSize, Gdk.InterpType interpolation = Gdk.InterpType.Bilinear, bool shrink = false)
		{
			EnsureData();
			FixupAlpha();
			Gdk.Pixbuf pixbuf = Control;
			if (pixbuf.Width > maxSize.Width && pixbuf.Height > maxSize.Height
				|| (shrink && (maxSize.Width < pixbuf.Width || maxSize.Height < pixbuf.Height)))
			{
				if (!sizes.TryGetValue(maxSize, out pixbuf))
				{
					pixbuf = Control.ScaleSimple(maxSize.Width, maxSize.Height, interpolation);
					sizes[maxSize] = pixbuf;
				}
			}

			return pixbuf;
		}

		public Bitmap Clone(Rectangle? rectangle = null)
		{
			EnsureData();
			FixupAlpha();
			if (rectangle == null)
				return new Bitmap(new BitmapHandler(Control.Copy()));
			else
			{
				var rect = rectangle.Value;
				PixelFormat format;
				if (Control.BitsPerSample == 24)
					format = PixelFormat.Format24bppRgb;
				else if (Control.HasAlpha)
					format = PixelFormat.Format32bppRgba;
				else
					format = PixelFormat.Format32bppRgb;
				var bmp = new Bitmap(rect.Width, rect.Height, format);
				Control.CopyArea(rect.X, rect.Y, rect.Width, rect.Height, bmp.ToGdk(), 0, 0);
				return bmp;
			}
		}

		public Color GetPixel(int x, int y)
		{
			using (var data = Lock())
			{
				return data.GetPixel(x, y);
			}
		}
		
		public unsafe void FixupAlpha()
		{
			if (_isAlphaDirty)
			{
				if (Surface != null)
				{
					var size = Size;
					var ptr = (byte*)Surface.DataPtr;
					ptr += 3; // alpha is the last byte of four
					for (int y = 0; y < size.Height; y++)
					{
						var rowptr = (byte*)ptr;
						for (int x = 0; x < size.Width; x++)
						{
							*rowptr = 255;
							rowptr += 4;
						}
						ptr += Surface.Stride;
					}
				}
				else
				{
					using (var bd = Lock())
					{
						var size = Size;
						var ptr = (byte*)bd.Data;
						ptr += 3; // alpha is the last byte of four
						for (int y = 0; y < size.Height; y++)
						{
							var rowptr = (byte*)ptr;
							for (int x = 0; x < size.Width; x++)
							{
								*rowptr = 255;
								rowptr += 4;
							}
							ptr += bd.ScanWidth;
						}
					}
				}
				_isAlphaDirty = false;
			}
		}

		static int UnmultiplyAlpha(int argb)
		{
			var a = (uint)(byte)(argb >> 24);
			var b = (uint)(byte)(argb >> 16);
			var g = (uint)(byte)(argb >> 8);
			var r = (uint)(byte)(argb);
			if (a > 0 && a < 255)
			{
				// Round to preserve Cairo's premultiplied channels across conversions. Scaling an image can leave a
				// channel above its alpha, and what exceeds 255 would run over into the next channel.
				b = Math.Min(255, (b * 255 + a / 2) / a);
				g = Math.Min(255, (g * 255 + a / 2) / a);
				r = Math.Min(255, (r * 255 + a / 2) / a);
			}
			return unchecked((int)((a << 24) | (b << 16) | (g << 8) | (r)));
		}

		unsafe void EnsureData()
		{
			if (Surface == null)
				return;
			using (var bd = InnerLock())
			{
				var size = Size;
				var srcrow = (byte*)Surface.DataPtr;
				if (bd.BytesPerPixel == 4)
				{
					var surfaceHasAlpha = SurfaceHasAlpha;
					var destrow = (byte*)bd.Data;
					for (int y = 0; y < size.Height; y++)
					{
						var src = (int*)srcrow;
						var dest = (int*)destrow;
						for (int x = 0; x < size.Width; x++)
						{
							var data = bd.TranslateArgbToData(*src);
							// an Rgb24 surface leaves the alpha byte undefined, and the bitmap is fully opaque
							*dest = surfaceHasAlpha ? UnmultiplyAlpha(data) : unchecked(data | (int)0xFF000000);
							src++;
							dest++;
						}
						srcrow += Surface.Stride;
						destrow += bd.ScanWidth;
					}
					if (!surfaceHasAlpha)
						_isAlphaDirty = false;
				}
				else if (bd.BytesPerPixel == 3)
				{
					var destrow = (byte*)bd.Data;
					for (int y = 0; y < size.Height; y++)
					{
						var src = (int*)srcrow;
						var dest = (byte*)destrow;
						for (int x = 0; x < size.Width; x++)
						{
							var data = bd.TranslateArgbToData(*src);
							*(dest++) = (byte)data;
							data >>= 8;
							*(dest++) = (byte)data;
							data >>= 8;
							*(dest++) = (byte)data;
							src++;
						}
						srcrow += Surface.Stride;
						destrow += bd.ScanWidth;
					}
				}
				else
				{
					for (int y = 0; y < size.Height; y++)
					{
						var src = (int*)srcrow;
						for (int x = 0; x < size.Width; x++)
						{
							bd.SetPixel(x, y, Color.FromArgb(*src));
							src++;
						}
						srcrow += Surface.Stride;
					}
				}
			}
			((IDisposable)Surface).Dispose();
			Surface = null;
			ClearCairoSurface();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				ClearCairoSurface();
				if (Surface != null)
				{
					((IDisposable)Surface).Dispose();
					Surface = null;
				}
			}
			base.Dispose(disposing);
		}
	}
}
