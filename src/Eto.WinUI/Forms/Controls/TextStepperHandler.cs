using Eto.WinUI.CustomControls;
using Windows.System;

namespace Eto.WinUI.Forms.Controls;

public class TextStepperHandler : WinUIControl<EtoButtonSpinner, TextStepper, TextStepper.ICallback>, TextStepper.IHandler
{
	readonly EtoTextBox _textBox;
	bool _suppressNativeTextChanging;
	// WinUI raises TextChanged asynchronously, so this keeps a programmatic change from being reported twice
	string _lastText = string.Empty;

	public TextStepperHandler()
	{
		_textBox = new EtoTextBox
		{
			Handler = this,
			HorizontalAlignment = mux.HorizontalAlignment.Stretch
		};
		// NumberBox's text box style has a column to leave room for the spin buttons
		if (mux.Application.Current.Resources.TryGetValue("NumberBoxTextBoxStyle", out var style) && style is mux.Style textBoxStyle)
			_textBox.Style = textBoxStyle;
	}

	public override mux.FrameworkElement FocusControl => _textBox;

	// the spin buttons sit inside the text box, so add their width to leave as much room to edit as a TextBox
	protected override wf.Size DefaultSize => new wf.Size(100 + Control.SpinButtonWidth, _textBox.MinHeight);

	protected override bool PreventUserResize => true;

	public override Color BackgroundColor
	{
		get => _textBox.Background.ToEtoColor();
		set => _textBox.Background = value.ToWinUIBrush();
	}

	public override Color TextColor
	{
		get => _textBox.Foreground.ToEtoColor();
		set => _textBox.Foreground = value.ToWinUIBrush();
	}

	public bool ReadOnly
	{
		get => _textBox.IsReadOnly;
		set => _textBox.IsReadOnly = value;
	}

	public int MaxLength
	{
		get => _textBox.MaxLength;
		set => _textBox.MaxLength = value;
	}

	public string PlaceholderText
	{
		get => _textBox.PlaceholderText;
		set => _textBox.PlaceholderText = value;
	}

	public int CaretIndex
	{
		get => _textBox.SelectionStart;
		set
		{
			_textBox.SelectionStart = value;
			_textBox.SelectionLength = 0;
		}
	}

	public Range<int> Selection
	{
		get => Eto.Forms.Range.FromLength(_textBox.SelectionStart, _textBox.SelectionLength);
		set
		{
			_textBox.SelectionStart = value.Start;
			_textBox.SelectionLength = value.Length();
		}
	}

	public bool ShowBorder
	{
		get => !_textBox.BorderThickness.ToEto().IsZero;
		set => _textBox.BorderThickness = new mux.Thickness(value ? 1 : 0);
	}

	public TextAlignment TextAlignment
	{
		get => _textBox.TextAlignment.ToEto();
		set => _textBox.TextAlignment = value.ToWinUI();
	}

	public AutoSelectMode AutoSelectMode { get; set; }

	public string Text
	{
		get => _textBox.Text;
		set
		{
			value ??= string.Empty;
			if (value == _textBox.Text)
				return;

			if (!HandleProgrammaticTextChanging(value))
				return;

			try
			{
				_suppressNativeTextChanging = true;
				_textBox.Text = value;
			}
			finally
			{
				_suppressNativeTextChanging = false;
			}
			// WinUI moves the caret to the start
			if (AutoSelectMode == AutoSelectMode.Never)
				_textBox.Select(value.Length, 0);

			_lastText = value;
			Callback.OnTextChanged(Widget, EventArgs.Empty);
		}
	}

	public bool AlwaysShowSelection
	{
		get => _textBox.SelectionHighlightColorWhenNotFocused != null;
		set => _textBox.SelectionHighlightColorWhenNotFocused = value ? _textBox.SelectionHighlightColor : null;
	}

	public StepperValidDirections ValidDirection
	{
		get
		{
			var direction = StepperValidDirections.None;
			if (Control.ValidSpinDirection.HasFlag(ValidSpinDirections.Increase))
				direction |= StepperValidDirections.Up;
			if (Control.ValidSpinDirection.HasFlag(ValidSpinDirections.Decrease))
				direction |= StepperValidDirections.Down;
			return direction;
		}
		set
		{
			var direction = ValidSpinDirections.None;
			if (value.HasFlag(StepperValidDirections.Up))
				direction |= ValidSpinDirections.Increase;
			if (value.HasFlag(StepperValidDirections.Down))
				direction |= ValidSpinDirections.Decrease;
			Control.ValidSpinDirection = direction;
		}
	}

	public bool ShowStepper
	{
		get => Control.ShowButtonSpinner;
		set => Control.ShowButtonSpinner = value;
	}

	protected override EtoButtonSpinner CreateControl() => new() { Handler = this, Content = _textBox };

	protected override void Initialize()
	{
		base.Initialize();
		_textBox.TextChanged += TextBox_TextChanged;
		_textBox.BeforeTextChanging += TextBox_BeforeTextChanging;
		_textBox.KeyDown += TextBox_KeyDown;
		Control.Spin += Control_Spin;
		ValidDirection = StepperValidDirections.Both;
		ShowStepper = true;
	}

	bool HandleProgrammaticTextChanging(string newText)
	{
		var args = new TextChangingEventArgs(_textBox.Text, newText, TextChangeSource.Programmatic);
		Callback.OnTextChanging(Widget, args);
		return !args.Cancel;
	}

	void TextBox_BeforeTextChanging(muc.TextBox sender, muc.TextBoxBeforeTextChangingEventArgs args)
	{
		if (_suppressNativeTextChanging)
			return;

		var etoArgs = new TextChangingEventArgs(_textBox.Text, args.NewText, TextChangeSource.Unknown);
		Callback.OnTextChanging(Widget, etoArgs);
		args.Cancel = etoArgs.Cancel;
	}

	void TextBox_TextChanged(object sender, muc.TextChangedEventArgs e)
	{
		var text = _textBox.Text;
		if (text == _lastText)
			return;
		_lastText = text;
		Callback.OnTextChanged(Widget, EventArgs.Empty);
	}

	void TextBox_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
	{
		if (e.Key == VirtualKey.Up && ValidDirection.HasFlag(StepperValidDirections.Up))
		{
			Callback.OnStep(Widget, new StepperEventArgs(StepperDirection.Up));
			e.Handled = true;
		}
		else if (e.Key == VirtualKey.Down && ValidDirection.HasFlag(StepperValidDirections.Down))
		{
			Callback.OnStep(Widget, new StepperEventArgs(StepperDirection.Down));
			e.Handled = true;
		}
	}

	void Control_Spin(object? sender, SpinEventArgs e)
	{
		Callback.OnStep(Widget, new StepperEventArgs(
			e.Direction == SpinDirection.Increase ? StepperDirection.Up : StepperDirection.Down));
	}

	public void SelectAll() => _textBox.SelectAll();

	public int GetCharacterIndex(PointF location)
	{
		var offset = GetTextBoxOffset();
		return TextBoxHandler.GetCharacterIndex(_textBox, new PointF(location.X - offset.X, location.Y - offset.Y));
	}

	public PaddingF TextInset
	{
		get
		{
			var inset = TextBoxHandler.GetTextInset(_textBox);
			if (!_textBox.IsLoaded)
				return inset;

			// include the space around the text box, and the spin buttons that sit inside it
			var offset = GetTextBoxOffset();
			return new PaddingF(
				offset.X + inset.Left,
				offset.Y + inset.Top,
				(float)(Control.ActualWidth - offset.X - _textBox.ActualWidth + Control.SpinButtonWidth) + inset.Right,
				(float)(Control.ActualHeight - offset.Y - _textBox.ActualHeight) + inset.Bottom
			);
		}
	}

	PointF GetTextBoxOffset()
	{
		if (!_textBox.IsLoaded)
			return PointF.Empty;
		var point = _textBox.TransformToVisual(Control).TransformPoint(new wf.Point(0, 0));
		return new PointF((float)point.X, (float)point.Y);
	}

	public override void AttachEvent(string id)
	{
		switch (id)
		{
			case TextBox.TextChangedEvent:
			case TextBox.TextChangingEvent:
			case TextStepper.StepEvent:
				break;
			default:
				base.AttachEvent(id);
				break;
		}
	}
}
