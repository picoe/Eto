using CommunityToolkit.WinUI;

namespace Eto.WinUI.Forms.Controls;

public class EtoTextBox : muc.TextBox
{
	public IWinUIFrameworkElement? Handler { get; set; }

	internal mux.DependencyObject? GetPart(string name) => GetTemplateChild(name);

	protected override wf.Size MeasureOverride(wf.Size availableSize)
	{
		return Handler?.MeasureOverride(availableSize, base.MeasureOverride) ?? base.MeasureOverride(availableSize);
	}
}

public class TextAreaHandler : WinUIControl<muc.TextBox, TextArea, TextArea.ICallback>, TextArea.IHandler
{
	protected override sw.Size DefaultSize => new sw.Size(100, 60);

	protected override bool PreventUserResize => true;

	public bool ReadOnly
	{
		get => Control.IsReadOnly;
		set => Control.IsReadOnly = value;
	}
	public string Text
	{
		get
		{
			FlushAppend();
			return NormalizeText(Control.Text);
		}
		set
		{
			// replaces anything still to be appended
			_pendingAppend?.Clear();
			_pendingScroll = false;
			Control.Text = value ?? string.Empty;
			Control.Select(Control.Text.Length, 0);
			CheckSelectionChanged();
		}
	}

	// TextBox separates lines with \r
	static string NormalizeText(string? text) => string.IsNullOrEmpty(text) ? string.Empty : text.Replace("\r\n", "\n").Replace('\r', '\n');

	int _lastCaretIndex;
	Range<int> _lastSelection;

	void CheckSelectionChanged()
	{
		var selection = Selection;
		if (_lastSelection != selection)
		{
			_lastSelection = selection;
			Callback.OnSelectionChanged(Widget, EventArgs.Empty);
		}
		var caretIndex = CaretIndex;
		if (_lastCaretIndex != caretIndex)
		{
			_lastCaretIndex = caretIndex;
			Callback.OnCaretIndexChanged(Widget, EventArgs.Empty);
		}
	}
	public bool Wrap
	{
		get => Control.TextWrapping != mux.TextWrapping.NoWrap;
		set => Control.TextWrapping = value ? mux.TextWrapping.Wrap : mux.TextWrapping.NoWrap;
	}
	public string SelectedText
	{
		get
		{
			FlushAppend();
			return NormalizeText(Control.SelectedText);
		}
		set
		{
			FlushAppend();
			Control.SelectedText = value ?? string.Empty;
			CheckSelectionChanged();
		}
	}

	public Range<int> Selection
	{
		get
		{
			FlushAppend();
			return Eto.Forms.Range.FromLength(Control.SelectionStart, Control.SelectionLength);
		}
		set
		{
			FlushAppend();
			Control.Select(value.Start, value.Length());
			CheckSelectionChanged();
		}
	}
	public int CaretIndex
	{
		get
		{
			FlushAppend();
			return Control.SelectionStart;
		}
		set
		{
			FlushAppend();
			Control.Select(value, 0);
			CheckSelectionChanged();
		}
	}
	public bool AcceptsTab { get; set; }
	public bool AcceptsReturn
	{
		get => Control.AcceptsReturn;
		set => Control.AcceptsReturn = value;
	}
	public TextReplacements TextReplacements { get; set; }
	public TextReplacements SupportedTextReplacements { get; }
	public TextAlignment TextAlignment
	{
		get => Control.TextAlignment.ToEto();
		set => Control.TextAlignment = value.ToWinUI();
	}
	public bool SpellCheck
	{
		get => Control.IsSpellCheckEnabled;
		set => Control.IsSpellCheckEnabled = value;
	}
	public bool SpellCheckIsSupported => true;
	public BorderType Border { get; set; }
	public int TextLength => Control.Text.Length + (_pendingAppend?.Length ?? 0);

	protected override muc.TextBox CreateControl() => new EtoTextBox { Handler = this };

	protected override void Initialize()
	{
		base.Initialize();
		Control.AcceptsReturn = true;
		UserPreferredSize = DefaultSize;
		// TextChanging is raised synchronously, including for programmatic changes, unlike TextChanged
		Control.TextChanging += (sender, e) =>
		{
			if (_suppressTextChanged == 0)
				Callback.OnTextChanged(Widget, EventArgs.Empty);
		};
		// SelectionChanged is only raised asynchronously once loaded, so programmatic changes report themselves
		Control.SelectionChanged += (sender, e) => CheckSelectionChanged();
	}

	public override void AttachEvent(string id)
	{
		switch (id)
		{
			case TextControl.TextChangedEvent:
			case TextArea.SelectionChangedEvent:
			case TextArea.CaretIndexChangedEvent:
				// always hooked up
				break;
			default:
				base.AttachEvent(id);
				break;
		}
	}

	// Inserting takes longer the more text there is, so appends made in a row are inserted together. Anything that
	// reads or changes the text or selection inserts them first.
	System.Text.StringBuilder? _pendingAppend;
	bool _pendingScroll;
	bool _appendQueued;
	int _suppressTextChanged;

	public void Append(string text, bool scrollToCursor)
	{
		if (string.IsNullOrEmpty(text))
			return;
		var end = Control.Text.Length + (_pendingAppend?.Length ?? 0) + text.Length;
		(_pendingAppend ??= new System.Text.StringBuilder()).Append(text);
		_pendingScroll |= scrollToCursor;
		if (!_appendQueued)
		{
			_appendQueued = true;
			Control.DispatcherQueue.TryEnqueue(mud.DispatcherQueuePriority.Low, FlushAppend);
		}

		// raised now, as if it was inserted already
		Callback.OnTextChanged(Widget, EventArgs.Empty);
		var selection = Eto.Forms.Range.FromLength(end, 0);
		if (_lastSelection != selection)
		{
			_lastSelection = selection;
			Callback.OnSelectionChanged(Widget, EventArgs.Empty);
		}
		if (_lastCaretIndex != end)
		{
			_lastCaretIndex = end;
			Callback.OnCaretIndexChanged(Widget, EventArgs.Empty);
		}
	}

	void FlushAppend()
	{
		_appendQueued = false;
		if (_pendingAppend == null || _pendingAppend.Length == 0)
			return;
		var text = _pendingAppend.ToString();
		_pendingAppend.Clear();
		var scroll = _pendingScroll;
		_pendingScroll = false;

		// insert at the end, as setting Text re-lays out all of it and scrolls back to the top
		// SelectedText is ignored while read only
		_suppressTextChanged++;
		var readOnly = Control.IsReadOnly;
		Control.IsReadOnly = false;
		Control.Select(Control.Text.Length, 0);
		Control.SelectedText = text;
		Control.IsReadOnly = readOnly;
		Control.Select(Control.Text.Length, 0);
		_suppressTextChanged--;
		CheckSelectionChanged();
		if (scroll)
			ScrollToEnd();
	}

	public void SelectAll()
	{
		FlushAppend();
		Control.SelectAll();
		CheckSelectionChanged();
	}

	public void ScrollTo(Range<int> range)
	{
		FlushAppend();
		var scrollViewer = ScrollViewer;
		var length = Control.Text.Length;
		if (scrollViewer == null || length == 0)
			return;

		// TextBox has no API to scroll to a position, so bring the character's bounds into the viewport
		var index = Math.Max(0, Math.Min(range.Start, length - 1));
		var rect = Control.GetRectFromCharacterIndex(index, range.Start >= length);
		var location = Control.TransformToVisual(scrollViewer).TransformPoint(new wf.Point(rect.X, rect.Y));

		double? horizontalOffset = null;
		if (location.X < 0)
			horizontalOffset = scrollViewer.HorizontalOffset + location.X;
		else if (location.X + rect.Width > scrollViewer.ViewportWidth)
			horizontalOffset = scrollViewer.HorizontalOffset + location.X + rect.Width - scrollViewer.ViewportWidth;

		double? verticalOffset = null;
		if (location.Y < 0)
			verticalOffset = scrollViewer.VerticalOffset + location.Y;
		else if (location.Y + rect.Height > scrollViewer.ViewportHeight)
			verticalOffset = scrollViewer.VerticalOffset + location.Y + rect.Height - scrollViewer.ViewportHeight;

		if (horizontalOffset != null || verticalOffset != null)
			scrollViewer.ChangeView(horizontalOffset, verticalOffset, null, true);
	}

	muc.ScrollViewer? ScrollViewer => Control.FindDescendant<muc.ScrollViewer>();

	public void ScrollToStart()
	{
		FlushAppend();
		ScrollViewer?.ChangeView(null, 0, null, true);
	}

	public void ScrollToEnd()
	{
		FlushAppend();
		var scrollViewer = ScrollViewer;
		scrollViewer?.ChangeView(null, scrollViewer.ExtentHeight, null, true);
	}
}
