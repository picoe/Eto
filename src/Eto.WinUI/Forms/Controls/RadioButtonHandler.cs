namespace Eto.WinUI.Forms.Controls;

public class EtoRadioButton : muc.RadioButton
{
	readonly CheckLabelAlignment _alignment;

	public EtoRadioButton(Func<string?> getText)
	{
		_alignment = new CheckLabelAlignment(this, getText);
		// keeps the height its glyph area used to give it, the same as a check box
		MinHeight = 32;
	}

	protected override void OnApplyTemplate()
	{
		base.OnApplyTemplate();
		_alignment.OnApplyTemplate(GetTemplateChild("RootGrid"));
	}

	protected override wf.Size MeasureOverride(wf.Size availableSize) => _alignment.Measure(availableSize, base.MeasureOverride);
}

public class RadioButtonHandler : WinUIControl<muc.RadioButton, RadioButton, RadioButton.ICallback>, RadioButton.IHandler
{
	readonly muc.TextBlock _textBlock = new();
	string _text = string.Empty;
	bool _useMnemonic = true;
	bool _alwaysShowMnemonic;

	public string Text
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

	public bool Checked
	{
		get => Control.IsChecked == true;
		set => Control.IsChecked = value;
	}

	RadioButton? _controller;
	bool _settingGroup;
	// WinUI only unchecks the rest of a group in a live tree, so the group is also tracked here
	List<RadioButtonHandler> _group;

	public RadioButtonHandler()
	{
		_group = [this];
	}

	// WinUI's style gives it a minimum width of 120, so it would be wider than its content
	protected override muc.RadioButton CreateControl() => new EtoRadioButton(() => _text) { GroupName = Guid.NewGuid().ToString(), MinWidth = 0 };

	public RadioButton? Controller
	{
		get => _controller;
		set
		{
			_controller = value;
			var groupName = (value?.ControlObject as muc.RadioButton)?.GroupName ?? Guid.NewGuid().ToString();
			if (Control.GroupName == groupName)
				return;

			_group.Remove(this);
			_group = (value?.Handler as RadioButtonHandler)?._group ?? [];
			_group.Add(this);
			Control.GroupName = groupName;
			if (Control.IsChecked == true)
			{
				// WinUI only unchecks the rest of the group when a button becomes checked
				_settingGroup = true;
				try
				{
					Control.IsChecked = false;
					Control.IsChecked = true;
				}
				finally
				{
					_settingGroup = false;
				}
			}
		}
	}

	protected override void Initialize()
	{
		base.Initialize();
		Control.Checked += Control_CheckedChanged;
		Control.Unchecked += Control_CheckedChanged;
		Control.Click += Control_Click;
	}

	void Control_CheckedChanged(object sender, mux.RoutedEventArgs e)
	{
		if (Control.IsChecked == true)
		{
			foreach (var other in _group.ToArray())
			{
				if (!ReferenceEquals(other, this) && other.Control.IsChecked == true)
					other.Control.IsChecked = false;
			}
		}
		if (!_settingGroup)
			Callback.OnCheckedChanged(Widget, EventArgs.Empty);
	}

	void Control_Click(object sender, mux.RoutedEventArgs e)
	{
		Callback.OnClick(Widget, EventArgs.Empty);
	}
}
