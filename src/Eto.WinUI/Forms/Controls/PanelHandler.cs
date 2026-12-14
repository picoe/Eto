
using CommunityToolkit.WinUI.Controls;
using Windows.Security.Authentication.OnlineId;

namespace Eto.WinUI.Forms.Controls;

public class EtoContentControl : muc.ContentControl
{
	public IWinUIFrameworkElement? Handler { get; set; }

	public EtoContentControl()
	{
		DefaultStyleKey = typeof(EtoContentControl);
		// it only hosts content, so it shouldn't take the focus itself
		IsTabStop = false;
		HorizontalContentAlignment = mux.HorizontalAlignment.Stretch;
		VerticalContentAlignment = mux.VerticalAlignment.Stretch;
	}

	protected override wf.Size MeasureOverride(wf.Size availableSize)
	{
		return Handler?.MeasureOverride(availableSize, MeasureContent) ?? MeasureContent(availableSize);
	}

	wf.Size MeasureContent(wf.Size availableSize)
	{
		// the template, and with it the padding, is only applied once it's loaded, so add it when measured before then
		var padding = Padding;
		if (padding == default || (muxm.VisualTreeHelper.GetChildrenCount(this) > 0 && muxm.VisualTreeHelper.GetChild(this, 0) is muc.Border root && root.Padding == padding))
			return base.MeasureOverride(availableSize);
		var horizontal = padding.Left + padding.Right;
		var vertical = padding.Top + padding.Bottom;
		var size = base.MeasureOverride(new wf.Size(Math.Max(0, availableSize.Width - horizontal), Math.Max(0, availableSize.Height - vertical)));
		return new wf.Size(size.Width + horizontal, size.Height + vertical);
	}
}

public class PanelHandler : WinUIContainer<EtoContentControl, Panel, Panel.ICallback>, Panel.IHandler
{

	Control? _content;
	public Control? Content
	{
		get => _content;
		set
		{
			if (_content != value)
			{
				_content = value;
				Control.Content = value.ToNative();
			}
		}
	}

	public Padding Padding
	{
		get => Control.Padding.ToEto();
		set => Control.Padding = value.ToWinUI();
	}
	public Size MinimumSize
	{
		get => Control.GetMinSize().ToEtoSize();
		set => Control.SetMinSize(value);
	}

	public override Size ClientSize
	{
		get
		{
			var size = Size;
			return size.Width < 0 || size.Height < 0 ? size : Size.Max(Size.Empty, size - Padding.Size);
		}
		set => Size = value.Width < 0 || value.Height < 0 ? value : value + Padding.Size;
	}

	public override mux.FrameworkElement ContainerControl => Control;

	public override Color BackgroundColor
	{
		get => Control.Background.ToEtoColor();
		set => Control.Background = value.ToWinUIBrush();
	}

	protected override EtoContentControl CreateControl() => new EtoContentControl { Handler = this };
}
