namespace Eto.WinUI.Forms.Controls;


public class LabelHandler : WinUIBorderedControl<muc.TextBlock, Label, Label.ICallback>, Label.IHandler
{
	string _text = string.Empty;
	bool _useMnemonic = true;
	bool _alwaysShowMnemonic;

	protected override muc.TextBlock CreateControl() => new muc.TextBlock();

	protected override void Initialize()
	{
		base.Initialize();
		Control.TextWrapping = mux.TextWrapping.WrapWholeWords;
		// Eto's default, where TextBlock stretches
		Control.VerticalAlignment = mux.VerticalAlignment.Top;
		MnemonicHelper.FocusNextOnAccessKey((muc.Control)ContainerControl);
	}

	public TextAlignment TextAlignment
	{
		get => Control.TextAlignment.ToEto();
		set => Control.TextAlignment = value.ToWinUI();
	}

	public VerticalAlignment VerticalAlignment
	{
		get => Control.VerticalAlignment.ToEto();
		set => Control.VerticalAlignment = value.ToWinUI();
	}

	public WrapMode Wrap
	{
		get => Control.TextWrapping.ToEto();
		set => Control.TextWrapping = value.ToWinUI();
	}
	public TextTrimming Trimming
	{
		get => Control.TextTrimming.ToEto();
		set => Control.TextTrimming = value.ToWinUI();
	}
	public string Text
	{
		get => _text;
		set
		{
			_text = value ?? string.Empty;
			UpdateText();
		}
	}
	public Color TextColor
	{
		get => Control.Foreground.ToEtoColor();
		set => Control.Foreground = value.ToWinUIBrush();
	}

	static readonly object Font_Key = new object();

	public Font Font
	{
		get => Widget.Properties.Get<Font>(Font_Key) ?? Eto.WinUI.Drawing.FontHandler.GetFont(Control);
		set
		{
			Widget.Properties.Set(Font_Key, value);
			Eto.WinUI.Drawing.FontHandler.Apply(Control, value);
		}
	}

	public bool UseMnemonic
	{
		get => _useMnemonic;
		set
		{
			_useMnemonic = value;
			UpdateText();
		}
	}

	public bool AlwaysShowMnemonic
	{
		get => _alwaysShowMnemonic;
		set
		{
			_alwaysShowMnemonic = value;
			UpdateText();
		}
	}

	void UpdateText() => MnemonicHelper.SetText(Control, ContainerControl, _text, UseMnemonic, AlwaysShowMnemonic);

	public override void AttachEvent(string id)
	{
		switch (id)
		{
			case TextControl.TextChangedEvent:
				// do nothing, label doesn't get updated by the user
				break;

			default:
				base.AttachEvent(id);
				break;
		}
	}
}
