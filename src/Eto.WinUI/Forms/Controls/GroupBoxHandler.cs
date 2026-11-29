namespace Eto.WinUI.Forms.Controls;

/// <summary>
/// WinUI has no group box, so this draws a caption above a bordered content area.
/// </summary>
public class GroupBoxHandler : WinUIPanel<muc.Grid, GroupBox, GroupBox.ICallback>, GroupBox.IHandler
{
	readonly EtoContentControl _container;
	readonly muc.TextBlock _header;
	readonly muc.Border _border;
	Font? _font;

	public GroupBoxHandler()
	{
		_container = new EtoContentControl { Handler = this };
		_header = new muc.TextBlock
		{
			Margin = new mux.Thickness(0, 0, 0, 4),
			Visibility = mux.Visibility.Collapsed
		};
		_border = new muc.Border
		{
			BorderThickness = new mux.Thickness(1),
			CornerRadius = new mux.CornerRadius(4),
			Padding = new mux.Thickness(4),
			BorderBrush = Eto.WinUI.Drawing.SystemColorsHandler.GetBrush("CardStrokeColorDefaultBrush")
		};
	}

	protected override muc.Grid CreateControl() => new muc.Grid();

	protected override void Initialize()
	{
		Control.RowDefinitions.Add(new muc.RowDefinition { Height = mux.GridLength.Auto });
		Control.RowDefinitions.Add(new muc.RowDefinition { Height = new mux.GridLength(1, mux.GridUnitType.Star) });
		muc.Grid.SetRow(_border, 1);
		Control.Children.Add(_header);
		Control.Children.Add(_border);
		_container.Content = Control;
		// like a label, the caption's access key moves focus into the group
		MnemonicHelper.FocusNextOnAccessKey(_container);
		base.Initialize();
	}

	public override mux.FrameworkElement ContainerControl => _container;

	public override void SetContainerContent(mux.FrameworkElement content)
	{
		// sizing is applied by the outer container, not the content
		if (content is EtoContentControl contentControl)
			contentControl.Handler = null;
		_border.Child = content;
	}

	public override Color BackgroundColor
	{
		get => _container.Background.ToEtoColor();
		set => _container.Background = value.ToWinUIBrush();
	}

	public Font Font
	{
		get => _font ?? Eto.WinUI.Drawing.FontHandler.GetFont(_header);
		set
		{
			_font = value;
			Eto.WinUI.Drawing.FontHandler.Apply(_header, value);
			ContainerControl.InvalidateMeasure();
		}
	}

	string _text = string.Empty;

	public string Text
	{
		get => _text;
		set
		{
			_text = value ?? string.Empty;
			MnemonicHelper.SetText(_header, _container, _text);
			// collapse the caption row when there's no text so the padding stays even
			_header.Visibility = string.IsNullOrEmpty(value) ? mux.Visibility.Collapsed : mux.Visibility.Visible;
		}
	}

	public Color TextColor
	{
		get => _header.Foreground.ToEtoColor();
		set => _header.Foreground = value.ToWinUIBrush();
	}
}
