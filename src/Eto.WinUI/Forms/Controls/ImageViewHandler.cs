using Eto.WinUI.Drawing;

namespace Eto.WinUI.Forms.Controls;

public class ImageViewHandler : WinUIBorderedControl<muc.Image, ImageView, ImageView.ICallback>, ImageView.IHandler
{
	Image? _image;

	protected override muc.Image CreateControl() => new muc.Image
	{
		Stretch = muxm.Stretch.Uniform,
		HorizontalAlignment = mux.HorizontalAlignment.Center,
		VerticalAlignment = mux.VerticalAlignment.Center
	};

	// the native image only knows its pixel size once decoded, so measure from the Eto image instead,
	// shrinking it to fit but never growing it
	public override sw.Size MeasureOverride(sw.Size constraint, Func<sw.Size, sw.Size> measure)
	{
		return base.MeasureOverride(constraint, available =>
		{
			var size = _image?.Size.ToWinUI() ?? new sw.Size(0, 0);
			// not decoded yet
			if (_image != null && (size.Width <= 0 || size.Height <= 0))
				return measure(available);
			var scale = Math.Min(1, Math.Min(available.Width / Math.Max(1, size.Width), available.Height / Math.Max(1, size.Height)));
			var desired = new sw.Size(size.Width * scale, size.Height * scale);
			// a uniformly stretched image grows to fill any direction it isn't limited in, so limit it to its own size there
			measure(new sw.Size(
				double.IsInfinity(available.Width) ? desired.Width : available.Width,
				double.IsInfinity(available.Height) ? desired.Height : available.Height));
			return desired;
		});
	}

	public Image? Image
	{
		get => _image;
		set
		{
			_image = value;
			Control.Source = GetSource(value);
			ContainerControl.InvalidateMeasure();
		}
	}

	static muxm.ImageSource? GetSource(Image? image) => image switch
	{
		Bitmap bitmap => bitmap.ToBitmapSource(),
		Icon icon => icon.GetFrame(1).Bitmap.ToBitmapSource(),
		_ => (image?.Handler as IWinUIImage)?.GetImageClosestToSize(1, null)
	};
}
