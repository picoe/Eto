namespace Eto.GtkSharp.Drawing
{
	public interface IGtkPixbuf
	{
		Gdk.Pixbuf Pixbuf { get; }

		Gdk.Pixbuf GetPixbuf(Size maxSize, Gdk.InterpType interpolation = Gdk.InterpType.Bilinear, bool shrink = false);
	}

	public interface IImageHandler
	{
		void DrawImage(GraphicsHandler graphics, float x, float y);

		void DrawImage(GraphicsHandler graphics, float x, float y, float width, float height);

		void DrawImage(GraphicsHandler graphics, RectangleF source, RectangleF destination);

		void SetImage(Gtk.Image imageView, Gtk.IconSize? iconSize);
	}

	public abstract class ImageHandler<TControl, TWidget> : WidgetHandler<TControl, TWidget>, Image.IHandler, IImageHandler
		where TWidget: Image
	{

		public abstract Size Size { get; }

		public abstract void SetImage(Gtk.Image imageView, Gtk.IconSize? iconSize);

		/// <summary>
		/// Sets the image of the specified view to fit the pixel size of a Gtk icon size, rendered at the view's scale factor.
		/// </summary>
		/// <param name="imageView">View to set the image</param>
		/// <param name="iconSize">Icon size to fit the image to</param>
		/// <param name="getPixbuf">Gets the source pixbuf for the logical size and scale to fit.  It does not need to be the exact size.</param>
		protected static void SetImage(Gtk.Image imageView, Gtk.IconSize iconSize, Func<Size, int, Gdk.Pixbuf> getPixbuf)
		{
			if (!Gtk.Icon.SizeLookup(iconSize, out var width, out var height))
				width = height = 16;
			var scale = Math.Max(1, imageView.ScaleFactor);
			var source = getPixbuf(new Size(width, height), scale);
			if (source == null)
			{
				imageView.Clear();
				return;
			}
			var pixbuf = ScaleToFit(source, new Size(width * scale, height * scale));
			if (scale == 1)
				imageView.Pixbuf = pixbuf;
			else
				imageView.FromSurface = Gdk.CairoHelper.SurfaceCreateFromPixbuf(pixbuf, scale, null);
		}

		static Gdk.Pixbuf ScaleToFit(Gdk.Pixbuf pixbuf, Size size)
		{
			var ratio = Math.Min((double)size.Width / pixbuf.Width, (double)size.Height / pixbuf.Height);
			var width = Math.Max(1, (int)Math.Round(pixbuf.Width * ratio));
			var height = Math.Max(1, (int)Math.Round(pixbuf.Height * ratio));
			if (width == pixbuf.Width && height == pixbuf.Height)
				return pixbuf;
			return pixbuf.ScaleSimple(width, height, Gdk.InterpType.Bilinear);
		}

		public virtual void DrawImage(GraphicsHandler graphics, float x, float y)
		{
			DrawImage(graphics, x, y, Size.Width, Size.Height);
		}

		public virtual void DrawImage(GraphicsHandler graphics, float x, float y, float width, float height)
		{
			DrawImage(graphics, new RectangleF(new Point(0, 0), Size), new RectangleF(x, y, width, height));
		}

		public abstract void DrawImage(GraphicsHandler graphics, RectangleF source, RectangleF destination);
	}
}
