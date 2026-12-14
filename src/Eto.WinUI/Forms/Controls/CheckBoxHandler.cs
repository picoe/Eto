namespace Eto.WinUI.Forms.Controls;

public class EtoCheckBox : muc.CheckBox
{
	readonly CheckLabelAlignment _alignment;

	public EtoCheckBox(Func<string?> getText)
	{
		_alignment = new CheckLabelAlignment(this, getText);
	}

	protected override void OnApplyTemplate()
	{
		base.OnApplyTemplate();
		_alignment.OnApplyTemplate(GetTemplateChild("RootGrid"));
	}

	protected override wf.Size MeasureOverride(wf.Size availableSize) => _alignment.Measure(availableSize, base.MeasureOverride);
}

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

	// WinUI's template swaps the background for these theme brushes when checked, hovered or pressed
	static readonly string[] s_backgroundKeys =
	{
		"CheckBoxBackgroundUnchecked", "CheckBoxBackgroundUncheckedPointerOver", "CheckBoxBackgroundUncheckedPressed", "CheckBoxBackgroundUncheckedDisabled",
		"CheckBoxBackgroundChecked", "CheckBoxBackgroundCheckedPointerOver", "CheckBoxBackgroundCheckedPressed", "CheckBoxBackgroundCheckedDisabled",
		"CheckBoxBackgroundIndeterminate", "CheckBoxBackgroundIndeterminatePointerOver", "CheckBoxBackgroundIndeterminatePressed", "CheckBoxBackgroundIndeterminateDisabled",
	};

	public override Color BackgroundColor
	{
		get => base.BackgroundColor;
		set
		{
			base.BackgroundColor = value;
			var brush = Control.Background;
			foreach (var key in s_backgroundKeys)
			{
				if (value.A > 0)
					Control.Resources[key] = brush;
				else
					Control.Resources.Remove(key);
			}
		}
	}

	// WinUI's style gives it a minimum width of 120, so it would be wider than its content
	protected override muc.CheckBox CreateControl() => new EtoCheckBox(() => _text) { MinWidth = 0 };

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
