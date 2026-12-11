namespace Eto.WinUI.Forms.Controls;

public class ToggleButtonHandler : WinUIControl<Microsoft.UI.Xaml.Controls.Primitives.ToggleButton, ToggleButton, ToggleButton.ICallback>, ToggleButton.IHandler
{
	static readonly object Image_Key = new object();
	static readonly object ImagePosition_Key = new object();
	static readonly object MinimumSize_Key = new object();
	static readonly object ImageNextToText_Key = new object();
	static readonly Size DefaultMinimumSize = new(23, 23);
	const int ImageLabelSpacing = 2;

	readonly muc.TextBlock _textBlock = new()
	{
		TextAlignment = mux.TextAlignment.Center,
		HorizontalAlignment = mux.HorizontalAlignment.Center,
		VerticalAlignment = mux.VerticalAlignment.Center
	};

	readonly muc.Grid _contentGrid = new();
	muc.Image? _imagePart;
	string _text = string.Empty;
	bool _useMnemonic = true;
	bool _alwaysShowMnemonic;

	public string Text
	{
		get => _text;
		set
		{
			var newValue = value ?? string.Empty;
			if (_text == newValue)
				return;

			_text = newValue;
			UpdateText();
			UpdateContent();
		}
	}

	public Image? Image
	{
		get => Widget.Properties.Get<Image>(Image_Key);
		set
		{
			if (!Widget.Properties.TrySet(Image_Key, value))
				return;

			if (value == null)
			{
				_imagePart = null;
			}
			else
			{
				_imagePart ??= new muc.Image
				{
					HorizontalAlignment = mux.HorizontalAlignment.Center,
					VerticalAlignment = mux.VerticalAlignment.Center,
					Stretch = muxm.Stretch.Uniform
				};
				// shown at the image's logical size, as an icon's frames can have more pixels than that
				var size = value.Size;
				_imagePart.Width = size.Width;
				_imagePart.Height = size.Height;
				_imagePart.Source = (value.Handler as Eto.WinUI.Drawing.IWinUIImage)?.GetImageClosestToSize(Screen.PrimaryScreen.LogicalPixelSize, size);
			}

			UpdateContent();
		}
	}

	public ButtonImagePosition ImagePosition
	{
		get => Widget.Properties.Get<ButtonImagePosition>(ImagePosition_Key);
		set
		{
			if (ImagePosition == value)
				return;

			Widget.Properties[ImagePosition_Key] = value;
			UpdateContent();
		}
	}

	public Size MinimumSize
	{
		get => Widget.Properties.Get<Size?>(MinimumSize_Key) ?? DefaultMinimumSize;
		set
		{
			if (MinimumSize == value)
				return;

			Widget.Properties[MinimumSize_Key] = value;
			Control.SetMinSize(value);
			Control.InvalidateMeasure();
		}
	}

	public bool UseMnemonic
	{
		get => _useMnemonic;
		set
		{
			if (_useMnemonic == value)
				return;
			_useMnemonic = value;
			UpdateText();
		}
	}

	public bool AlwaysShowMnemonic
	{
		get => _alwaysShowMnemonic;
		set
		{
			if (_alwaysShowMnemonic == value)
				return;
			_alwaysShowMnemonic = value;
			UpdateText();
		}
	}

	void UpdateText() => MnemonicHelper.SetText(_textBlock, Control, _text, UseMnemonic, AlwaysShowMnemonic);

	public bool ImageNextToText
	{
		get => Widget.Properties.Get<bool>(ImageNextToText_Key);
		set
		{
			if (ImageNextToText == value)
				return;

			Widget.Properties[ImageNextToText_Key] = value;
			UpdateContent();
		}
	}

	public bool Checked
	{
		get => Control.IsChecked == true;
		set => Control.IsChecked = value;
	}

	protected override Microsoft.UI.Xaml.Controls.Primitives.ToggleButton CreateControl() => new();

	protected override void Initialize()
	{
		base.Initialize();

		_contentGrid.ColumnDefinitions.Add(new muc.ColumnDefinition { Width = new mux.GridLength(1, mux.GridUnitType.Auto) });
		_contentGrid.ColumnDefinitions.Add(new muc.ColumnDefinition { Width = new mux.GridLength(1, mux.GridUnitType.Star) });
		_contentGrid.ColumnDefinitions.Add(new muc.ColumnDefinition { Width = new mux.GridLength(1, mux.GridUnitType.Auto) });
		_contentGrid.RowDefinitions.Add(new muc.RowDefinition { Height = new mux.GridLength(1, mux.GridUnitType.Auto) });
		_contentGrid.RowDefinitions.Add(new muc.RowDefinition { Height = new mux.GridLength(1, mux.GridUnitType.Star) });
		_contentGrid.RowDefinitions.Add(new muc.RowDefinition { Height = new mux.GridLength(1, mux.GridUnitType.Auto) });

		Control.HorizontalContentAlignment = mux.HorizontalAlignment.Stretch;
		Control.VerticalContentAlignment = mux.VerticalAlignment.Stretch;
		Control.Content = _contentGrid;
		Control.SetMinSize(MinimumSize);
		Control.Click += Control_Click;
		Control.Checked += Control_CheckedChanged;
		Control.Unchecked += Control_CheckedChanged;
		UpdateContent();
	}

	void Control_Click(object sender, mux.RoutedEventArgs e)
	{
		Callback.OnClick(Widget, EventArgs.Empty);
	}

	void Control_CheckedChanged(object sender, mux.RoutedEventArgs e)
	{
		Callback.OnCheckedChanged(Widget, EventArgs.Empty);
	}

	void UpdateContent()
	{
		_contentGrid.Children.Clear();
		_textBlock.Margin = new mux.Thickness(0);

		var hasText = !string.IsNullOrEmpty(_text);
		var hasImage = _imagePart?.Source != null;

		Control.HorizontalContentAlignment = mux.HorizontalAlignment.Center;
		Control.VerticalContentAlignment = mux.VerticalAlignment.Center;

		if (hasImage && _imagePart != null)
		{
			muc.Grid.SetColumn(_imagePart, 1);
			muc.Grid.SetRow(_imagePart, 1);
			_contentGrid.Children.Add(_imagePart);
		}

		if (hasText)
		{
			muc.Grid.SetColumn(_textBlock, 1);
			muc.Grid.SetRow(_textBlock, 1);
			_contentGrid.Children.Add(_textBlock);
		}

		if (hasImage && hasText && _imagePart != null)
			SetImagePosition();
	}

	void SetImagePosition()
	{
		if (_imagePart == null)
			return;

		// when hugging the text, only give the grid its desired size so the image ends up beside the label
		var fill = ImageNextToText ? mux.HorizontalAlignment.Center : mux.HorizontalAlignment.Stretch;
		var fillVertical = ImageNextToText ? mux.VerticalAlignment.Center : mux.VerticalAlignment.Stretch;
		mux.Thickness textMargin;
		int imageColumn;
		int imageRow;

		switch (ImagePosition)
		{
			case ButtonImagePosition.Left:
				imageColumn = 0;
				imageRow = 1;
				Control.HorizontalContentAlignment = fill;
				Control.VerticalContentAlignment = mux.VerticalAlignment.Center;
				textMargin = new mux.Thickness(ImageLabelSpacing, 0, 0, 0);
				break;
			case ButtonImagePosition.Right:
				imageColumn = 2;
				imageRow = 1;
				Control.HorizontalContentAlignment = fill;
				Control.VerticalContentAlignment = mux.VerticalAlignment.Center;
				textMargin = new mux.Thickness(0, 0, ImageLabelSpacing, 0);
				break;
			case ButtonImagePosition.Above:
				imageColumn = 1;
				imageRow = 0;
				Control.HorizontalContentAlignment = mux.HorizontalAlignment.Center;
				Control.VerticalContentAlignment = fillVertical;
				textMargin = new mux.Thickness(0, ImageLabelSpacing, 0, 0);
				break;
			case ButtonImagePosition.Below:
				imageColumn = 1;
				imageRow = 2;
				Control.HorizontalContentAlignment = mux.HorizontalAlignment.Center;
				Control.VerticalContentAlignment = fillVertical;
				textMargin = new mux.Thickness(0, 0, 0, ImageLabelSpacing);
				break;
			case ButtonImagePosition.Overlay:
				imageColumn = 1;
				imageRow = 1;
				Control.HorizontalContentAlignment = mux.HorizontalAlignment.Center;
				Control.VerticalContentAlignment = mux.VerticalAlignment.Center;
				textMargin = new mux.Thickness(0);
				break;
			default:
				throw new NotSupportedException();
		}

		muc.Grid.SetColumn(_imagePart, imageColumn);
		muc.Grid.SetRow(_imagePart, imageRow);
		_textBlock.Margin = textMargin;
	}
}
