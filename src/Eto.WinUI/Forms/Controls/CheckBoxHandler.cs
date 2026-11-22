namespace Eto.WinUI.Forms.Controls;

public class CheckBoxHandler : WinUIControl<muc.CheckBox, CheckBox, CheckBox.ICallback>, CheckBox.IHandler
{
	readonly muc.TextBlock _textBlock = new();
	string _text = string.Empty;
	bool _useMnemonic = true;
	bool _alwaysShowMnemonic;

	public string? Text
	{
		get => _text;
		set
		{
			_text = value ?? string.Empty;
			UpdateText();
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

	void UpdateText()
	{
		MnemonicHelper.SetText(_textBlock, Control, _text, UseMnemonic, AlwaysShowMnemonic);
		// no content at all when empty, so it sizes as before
		Control.Content = _text.Length > 0 ? _textBlock : null;
	}
	public bool? Checked
	{
		get => Control.IsChecked;
		set => Control.IsChecked = value;
	}
	public bool ThreeState
	{
		get => Control.IsThreeState;
		set => Control.IsThreeState = value;
	}

	// WinUI's style gives it a minimum width of 120, so it would be wider than its content
	protected override muc.CheckBox CreateControl() => new() { MinWidth = 0 };

	protected override void Initialize()
	{
		base.Initialize();
		Control.Checked += Control_Checked;
		Control.Unchecked += Control_Checked;
	}

	private void Control_Checked(object sender, mux.RoutedEventArgs e)
	{
		Callback.OnCheckedChanged(Widget, EventArgs.Empty);
	}

}
