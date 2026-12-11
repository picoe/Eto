using System.Text.RegularExpressions;
using Windows.Globalization.NumberFormatting;
using muxi = Microsoft.UI.Xaml.Input;

namespace Eto.WinUI.Forms.Controls;

public class NumericStepperHandler : WinUIBorderedControl<muc.NumberBox, NumericStepper, NumericStepper.ICallback>, NumericStepper.IHandler
{
	// parts of the native template, which only exist once the control is loaded
	muc.TextBox? _inputBox;
	muc.Control? _upSpinButton;
	muc.Control? _downSpinButton;

	// the value and its limits are kept here so rounding and change notifications match the other platforms
	double _value;
	double _minValue = double.MinValue;
	double _maxValue = double.MaxValue;
	int _decimalPlaces;
	int _maximumDecimalPlaces;
	string? _formatString;
	CultureInfo? _cultureInfo;
	bool _readOnly;
	TextAlignment _textAlignment = TextAlignment.Left;
	Color? _textColor;
	Font? _font;
	int _suppressNative;

	// the spin buttons sit inside the text box, so add their width to leave as much room to edit as a TextBox
	protected override wf.Size DefaultSize => new wf.Size(100 + GetSpinButtonsWidth(), double.NaN);

	double GetSpinButtonsWidth()
	{
		// measured before Loaded, so the parts may not have been looked up yet
		_upSpinButton ??= FindTemplatePart<muc.Control>(Control, "UpSpinButton");
		_downSpinButton ??= FindTemplatePart<muc.Control>(Control, "DownSpinButton");
		double width = 0;
		if (_upSpinButton?.Visibility == mux.Visibility.Visible)
			width += _upSpinButton.DesiredSize.Width;
		if (_downSpinButton?.Visibility == mux.Visibility.Visible)
			width += _downSpinButton.DesiredSize.Width;
		return width;
	}

	protected override bool PreventUserResize => true;

	public bool ReadOnly
	{
		get => _readOnly;
		set
		{
			_readOnly = value;
			if (_inputBox != null)
				_inputBox.IsReadOnly = value;
			UpdateSpinButtons();
		}
	}

	public double Value
	{
		get => GetValue(_value);
		set => SetValue(value);
	}

	double GetValue(double value)
	{
		value = Math.Max(_minValue, Math.Min(_maxValue, value));
		if (HasFormatString)
			return value;
		return Math.Round(value, Math.Min(15, _maximumDecimalPlaces));
	}

	void SetValue(double value)
	{
		var oldValue = Value;
		_value = Math.Max(_minValue, Math.Min(_maxValue, value));
		UpdateNativeValue();
		if (oldValue != Value)
			Callback.OnValueChanged(Widget, EventArgs.Empty);
	}

	void UpdateNativeValue()
	{
		_suppressNative++;
		try
		{
			Control.Value = Value;
		}
		finally
		{
			_suppressNative--;
		}
		UpdateSpinButtons();
	}

	void UpdateNativeRange()
	{
		_suppressNative++;
		try
		{
			// widen first so the native control never sees a minimum above its maximum
			Control.Minimum = Math.Min(Control.Minimum, _minValue);
			Control.Maximum = _maxValue;
			Control.Minimum = _minValue;
		}
		finally
		{
			_suppressNative--;
		}
	}

	public double MinValue
	{
		get => _minValue;
		set
		{
			var oldValue = Value;
			_minValue = value;
			if (_maxValue < value)
				_maxValue = value;
			_value = Math.Max(_minValue, Math.Min(_maxValue, _value));
			UpdateNativeRange();
			UpdateNativeValue();
			if (oldValue != Value)
				Callback.OnValueChanged(Widget, EventArgs.Empty);
		}
	}

	public double MaxValue
	{
		get => _maxValue;
		set
		{
			var oldValue = Value;
			_maxValue = value;
			if (_minValue > value)
				_minValue = value;
			_value = Math.Max(_minValue, Math.Min(_maxValue, _value));
			UpdateNativeRange();
			UpdateNativeValue();
			if (oldValue != Value)
				Callback.OnValueChanged(Widget, EventArgs.Empty);
		}
	}

	public int DecimalPlaces
	{
		get => _decimalPlaces;
		set
		{
			_decimalPlaces = value;
			_maximumDecimalPlaces = Math.Max(_maximumDecimalPlaces, value);
			UpdateText();
		}
	}

	public int MaximumDecimalPlaces
	{
		get => _maximumDecimalPlaces;
		set
		{
			_maximumDecimalPlaces = value;
			_decimalPlaces = Math.Min(_decimalPlaces, value);
			UpdateText();
		}
	}

	public double Increment
	{
		get => Control.SmallChange;
		set
		{
			Control.SmallChange = value;
			Control.LargeChange = value * 10;
		}
	}

	bool HasFormatString => !string.IsNullOrEmpty(_formatString);

	public string? FormatString
	{
		get => _formatString;
		set
		{
			// throw here for an invalid format rather than when the native control asks for the text
			if (!string.IsNullOrEmpty(value))
				_ = 0.0.ToString(value, CultureInfo);
			_formatString = value;
			UpdateText();
		}
	}

	public CultureInfo CultureInfo
	{
		get => _cultureInfo ?? CultureInfo.CurrentCulture;
		set
		{
			_cultureInfo = value;
			UpdateText();
		}
	}

	public bool Wrap
	{
		get => Control.IsWrapEnabled;
		set
		{
			Control.IsWrapEnabled = value;
			UpdateSpinButtons();
		}
	}

	public TextAlignment TextAlignment
	{
		get => _textAlignment;
		set
		{
			_textAlignment = value;
			if (_inputBox != null)
				_inputBox.TextAlignment = value.ToWinUI();
		}
	}

	public Color TextColor
	{
		get => _textColor ?? (_inputBox?.Foreground ?? Control.Foreground).ToEtoColor();
		set
		{
			_textColor = value;
			if (_inputBox != null)
				_inputBox.Foreground = value.ToWinUIBrush();
		}
	}

	public Font Font
	{
		get => _font ?? Eto.WinUI.Drawing.FontHandler.GetFont(_inputBox ?? (muc.Control)Control);
		set
		{
			_font = value;
			Eto.WinUI.Drawing.FontHandler.Apply(Control, value);
			if (_inputBox != null)
				Eto.WinUI.Drawing.FontHandler.Apply(_inputBox, value);
		}
	}

	public override mux.FrameworkElement FocusControl => (mux.FrameworkElement?)_inputBox ?? Control;

	protected override muc.NumberBox CreateControl() => new muc.NumberBox();

	protected override void Initialize()
	{
		base.Initialize();
		Control.SpinButtonPlacementMode = muc.NumberBoxSpinButtonPlacementMode.Inline;
		Control.ValidationMode = muc.NumberBoxValidationMode.InvalidInputOverwritten;
		Increment = 1;
		UpdateNativeRange();
		UpdateText();
		Control.ValueChanged += Control_ValueChanged;
		Control.Loaded += Control_Loaded;
	}

	void Control_Loaded(object sender, mux.RoutedEventArgs e)
	{
		var inputBox = FindTemplatePart<muc.TextBox>(Control, "InputBox");
		if (ReferenceEquals(inputBox, _inputBox))
			return;
		_inputBox = inputBox;
		_upSpinButton = FindTemplatePart<muc.Control>(Control, "UpSpinButton");
		_downSpinButton = FindTemplatePart<muc.Control>(Control, "DownSpinButton");
		if (inputBox != null)
		{
			inputBox.IsReadOnly = _readOnly;
			inputBox.TextAlignment = _textAlignment.ToWinUI();
			if (_textColor != null)
				inputBox.Foreground = _textColor.Value.ToWinUIBrush();
			if (_font != null)
				Eto.WinUI.Drawing.FontHandler.Apply(inputBox, _font);
		}
		HookSpinButton(_upSpinButton);
		HookSpinButton(_downSpinButton);
		UpdateSpinButtons();
	}

	static T? FindTemplatePart<T>(mux.DependencyObject element, string name) where T : mux.FrameworkElement
	{
		var count = muxm.VisualTreeHelper.GetChildrenCount(element);
		for (int i = 0; i < count; i++)
		{
			var child = muxm.VisualTreeHelper.GetChild(element, i);
			if (child is T found && found.Name == name)
				return found;
			found = FindTemplatePart<T>(child, name)!;
			if (found != null)
				return found;
		}
		return null;
	}

	void HookSpinButton(muc.Control? button)
	{
		if (button == null)
			return;
		button.IsEnabledChanged -= SpinButton_IsEnabledChanged;
		button.IsEnabledChanged += SpinButton_IsEnabledChanged;
	}

	// the native control re-enables its spin buttons whenever its value or range changes
	void SpinButton_IsEnabledChanged(object sender, mux.DependencyPropertyChangedEventArgs e)
	{
		if (_readOnly && sender is muc.Control button && button.IsEnabled)
			button.IsEnabled = false;
	}

	void UpdateSpinButtons()
	{
		if (_upSpinButton != null)
			_upSpinButton.IsEnabled = !_readOnly && (Control.IsWrapEnabled || Control.Value < Control.Maximum);
		if (_downSpinButton != null)
			_downSpinButton.IsEnabled = !_readOnly && (Control.IsWrapEnabled || Control.Value > Control.Minimum);
	}

	// a new formatter makes the native control show the text again even when the value hasn't changed
	void UpdateText()
	{
		_suppressNative++;
		try
		{
			Control.NumberFormatter = new NumericStepperFormatter(this);
		}
		finally
		{
			_suppressNative--;
		}
		UpdateNativeValue();
	}

	string ComputedFormatString
	{
		get
		{
			if (HasFormatString)
				return _formatString!;
			var format = "0.";
			if (_decimalPlaces > 0)
				format += new string('0', _decimalPlaces);
			if (_maximumDecimalPlaces > _decimalPlaces)
				format += new string('#', _maximumDecimalPlaces - _decimalPlaces);
			return format;
		}
	}

	internal string FormatValue(double value)
	{
		if (double.IsNaN(value))
			return string.Empty;
		try
		{
			return value.ToString(ComputedFormatString, CultureInfo);
		}
		catch (FormatException)
		{
			// an exception thrown back into the native control would take down the app
			return value.ToString(CultureInfo);
		}
	}

	internal double? ParseText(string text)
	{
		// text left as it was shown keeps the full precision of the value
		var current = Control.Value;
		if (!double.IsNaN(current) && text == FormatValue(current))
			return current;

		var culture = CultureInfo;
		var numberFormat = culture.NumberFormat;
		var numberText = text;
		if (HasFormatString)
		{
			// strip anything the format string added around the number
			numberText = Regex.Replace(text, $@"(?!\d|{Regex.Escape(numberFormat.NumberDecimalSeparator)}|{Regex.Escape(numberFormat.NegativeSign)}).", "");
		}

		if (double.TryParse(numberText, NumberStyles.Any, culture, out var result))
		{
			if (HasFormatString)
			{
				if (text.Contains(numberFormat.PercentSymbol))
					result /= 100;
				else if (text.Contains(numberFormat.PerMilleSymbol))
					result /= 1000;

				// formats such as "0;(0)" show negative numbers without a sign
				if (result > 0 && NumberStringsMatch(FormatValue(-result), text))
					result = -result;
			}
			return result;
		}

		// the zero section of a format can be blank or any other text
		if (HasFormatString && NumberStringsMatch(FormatValue(0), text))
			return 0;

		return null;
	}

	bool NumberStringsMatch(string num1, string num2)
	{
		var culture = CultureInfo;
		string Trim(string text) => Regex.Replace(text, $"[ ]|({Regex.Escape(culture.NumberFormat.NumberGroupSeparator)})", "");
		return string.Compare(Trim(num1), Trim(num2), culture, CompareOptions.IgnoreCase) == 0;
	}

	void Control_ValueChanged(muc.NumberBox sender, muc.NumberBoxValueChangedEventArgs args)
	{
		if (_suppressNative > 0)
			return;
		if (double.IsNaN(args.NewValue) || _readOnly)
		{
			// cleared by the user, or stepped while read only, so show the current value again
			UpdateNativeValue();
			return;
		}
		SetValue(args.NewValue);
		if (Control.Value != Value)
			UpdateNativeValue();
	}
}

/// <summary>Formats and parses the text of a <see cref="NumericStepperHandler"/> using its format string and culture.</summary>
sealed partial class NumericStepperFormatter : INumberFormatter2, INumberParser
{
	readonly NumericStepperHandler _handler;

	public NumericStepperFormatter(NumericStepperHandler handler) => _handler = handler;

	public string FormatDouble(double value) => _handler.FormatValue(value);

	public string FormatInt(long value) => _handler.FormatValue(value);

	public string FormatUInt(ulong value) => _handler.FormatValue(value);

	public double? ParseDouble(string text) => _handler.ParseText(text);

	public long? ParseInt(string text) => _handler.ParseText(text) is double value ? (long)Math.Round(value) : null;

	public ulong? ParseUInt(string text) => _handler.ParseText(text) is double value && value >= 0 ? (ulong)Math.Round(value) : null;
}
