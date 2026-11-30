using Eto.WinUI.Drawing;

namespace Eto.WinUI.Forms.Controls;

public class ImageViewHandler : WinUIBorderedControl<muc.Image, ImageView, ImageView.ICallback>, ImageView.IHandler
{
	Image? _image;

	// stretched so it is given all the space it's arranged in, which the uniform stretch then scales the image up to fill
	protected override muc.Image CreateControl() => new muc.Image
	{
		Stretch = muxm.Stretch.Uniform,
		HorizontalAlignment = mux.HorizontalAlignment.Stretch,
		VerticalAlignment = mux.VerticalAlignment.Stretch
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
			_iconFrame = null;
			Control.Source = GetSource();
			ContainerControl.InvalidateMeasure();
		}
	}

	IconFrame? _iconFrame;
	mux.XamlRoot? _xamlRoot;

	protected override void Initialize()
	{
		base.Initialize();
		Control.SizeChanged += (sender, e) => UpdateIconFrame();
		Control.Loaded += Control_Loaded;
		Control.Unloaded += Control_Unloaded;
	}

	void Control_Loaded(object sender, mux.RoutedEventArgs e)
	{
		SetXamlRoot(Control.XamlRoot);
		UpdateIconFrame();
	}

	void Control_Unloaded(object sender, mux.RoutedEventArgs e) => SetXamlRoot(null);

	// the scale changes when the window moves to another screen
	void SetXamlRoot(mux.XamlRoot? xamlRoot)
	{
		if (_xamlRoot != null)
			_xamlRoot.Changed -= XamlRoot_Changed;
		_xamlRoot = xamlRoot;
		if (_xamlRoot != null)
			_xamlRoot.Changed += XamlRoot_Changed;
	}

	void XamlRoot_Changed(mux.XamlRoot sender, mux.XamlRootChangedEventArgs args) => UpdateIconFrame();

	// an icon shows the frame that best fits the size it is drawn at, so it stays sharp when scaled up
	void UpdateIconFrame()
	{
		if (_image is not Icon || ReferenceEquals(GetIconFrame(), _iconFrame))
			return;
		Control.Source = GetSource();
	}

	IconFrame? GetIconFrame()
	{
		if (_image is not Icon icon)
			return null;
		var scale = (float)(Control.XamlRoot?.RasterizationScale ?? Screen.PrimaryScreen.LogicalPixelSize);
		Size? fittingSize = Control.ActualWidth > 0 && Control.ActualHeight > 0
			? new Size((int)Math.Ceiling(Control.ActualWidth), (int)Math.Ceiling(Control.ActualHeight))
			: null;
		return icon.GetFrame(scale, fittingSize);
	}

	muxm.ImageSource? GetSource()
	{
		switch (_image)
		{
			case Bitmap bitmap:
				return bitmap.ToBitmapSource();
			case Icon:
				_iconFrame = GetIconFrame();
				return _iconFrame?.Bitmap.ToBitmapSource();
			default:
				return (_image?.Handler as IWinUIImage)?.GetImageClosestToSize(1, null);
		}
	}
}
