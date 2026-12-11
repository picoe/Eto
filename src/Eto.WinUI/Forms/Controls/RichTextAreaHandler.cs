using System.Runtime.InteropServices.WindowsRuntime;
using CommunityToolkit.WinUI;
using mut = Microsoft.UI.Text;
using Windows.Storage.Streams;
using Win32FontNames = Eto.WinUI.Drawing.Win32FontNames;

namespace Eto.WinUI.Forms.Controls;

public class EtoRichEditBox : muc.RichEditBox
{
	public IWinUIFrameworkElement? Handler { get; set; }

	protected override wf.Size MeasureOverride(wf.Size availableSize)
	{
		return Handler?.MeasureOverride(availableSize, base.MeasureOverride) ?? base.MeasureOverride(availableSize);
	}
}

public class RichTextAreaHandler : WinUIControl<muc.RichEditBox, RichTextArea, RichTextArea.ICallback>, RichTextArea.IHandler, ITextBuffer
{
	int _suppressTextChanged;
	int _lastCaretIndex;
	Range<int> _lastSelection;
	bool _acceptsTab = true;
	bool _acceptsReturn = true;
	TextAlignment _textAlignment;

	protected override sw.Size DefaultSize => new sw.Size(100, 60);

	protected override bool PreventUserResize => true;

	protected override muc.RichEditBox CreateControl() => new EtoRichEditBox { Handler = this };

	protected override void Initialize()
	{
		base.Initialize();
		Control.IsSpellCheckEnabled = false;
		Control.TextWrapping = mux.TextWrapping.Wrap;
		UserPreferredSize = DefaultSize;
		_lastSelection = Selection;
		_lastCaretIndex = CaretIndex;
		// TextChanging is raised synchronously, for programmatic and formatting changes too, unlike TextChanged
		Control.TextChanging += Control_TextChanging;
		// SelectionChanged is only raised asynchronously once loaded, so programmatic changes report themselves
		Control.SelectionChanged += (sender, e) => CheckSelectionChanged();
	}

	mut.RichEditTextDocument Document => Control.Document;

	mut.ITextRange FullRange => Document.GetRange(0, TextLength);

	mut.ITextRange GetRange(Range<int> range)
	{
		var start = Math.Max(0, range.Start);
		var end = Math.Max(start, start + range.Length());
		return Document.GetRange(start, end);
	}

	string GetDocumentText()
	{
		Document.GetText(mut.TextGetOptions.NoHidden, out var text);
		return NormalizeText(text);
	}

	// RichEdit separates paragraphs with \r
	static string NormalizeText(string? text) => string.IsNullOrEmpty(text) ? string.Empty : text.Replace("\r\n", "\n").Replace('\r', '\n');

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

	static mut.FormatEffect ToFormatEffect(bool value) => value ? mut.FormatEffect.On : mut.FormatEffect.Off;

	static bool IsOn(mut.FormatEffect effect) => effect == mut.FormatEffect.On;

	static mut.UnderlineType ToUnderline(bool value) => value ? mut.UnderlineType.Single : mut.UnderlineType.None;

	static bool IsUnderline(mut.UnderlineType underline) => underline != mut.UnderlineType.None;

	static mut.ParagraphAlignment ToParagraphAlignment(TextAlignment value) => value switch
	{
		TextAlignment.Center => mut.ParagraphAlignment.Center,
		TextAlignment.Right => mut.ParagraphAlignment.Right,
		_ => mut.ParagraphAlignment.Left
	};

	static TextAlignment ToEtoAlignment(mut.ParagraphAlignment value) => value switch
	{
		mut.ParagraphAlignment.Center => TextAlignment.Center,
		mut.ParagraphAlignment.Right => TextAlignment.Right,
		_ => TextAlignment.Left
	};

	void SetSelectionFormat(Action<mut.ITextCharacterFormat> apply) => ApplyFormat(Document.Selection.CharacterFormat, apply);

	void SetRangeFormat(Range<int> range, Action<mut.ITextCharacterFormat> apply) => ApplyFormat(GetRange(range).CharacterFormat, apply);

	void ApplyFormat(mut.ITextCharacterFormat format, Action<mut.ITextCharacterFormat> apply)
	{
		// raise once, as each attribute applied raises TextChanging
		_suppressTextChanged++;
		apply(format);
		_suppressTextChanged--;
		Callback.OnTextChanged(Widget, EventArgs.Empty);
	}

	public bool ReadOnly
	{
		get => Control.IsReadOnly;
		set => Control.IsReadOnly = value;
	}

	public string Text
	{
		get => GetDocumentText();
		set
		{
			Document.SetText(mut.TextSetOptions.None, value ?? string.Empty);
			var end = TextLength;
			Document.Selection.SetRange(end, end);
			CheckSelectionChanged();
		}
	}

	public bool Wrap
	{
		get => Control.TextWrapping != mux.TextWrapping.NoWrap;
		set => Control.TextWrapping = value ? mux.TextWrapping.Wrap : mux.TextWrapping.NoWrap;
	}

	public string SelectedText
	{
		get => NormalizeText(Document.Selection.Text);
		set
		{
			Document.Selection.Text = value ?? string.Empty;
			CheckSelectionChanged();
		}
	}

	public Range<int> Selection
	{
		get
		{
			var selection = Document.Selection;
			return Eto.Forms.Range.FromLength(selection.StartPosition, selection.EndPosition - selection.StartPosition);
		}
		set
		{
			var start = Math.Max(0, value.Start);
			var end = Math.Max(start, start + value.Length());
			Document.Selection.SetRange(start, end);
			CheckSelectionChanged();
		}
	}

	public int CaretIndex
	{
		get => Document.Selection.StartPosition;
		set
		{
			Document.Selection.SetRange(value, value);
			CheckSelectionChanged();
		}
	}

	public bool AcceptsTab
	{
		get => _acceptsTab;
		set => _acceptsTab = value;
	}

	public bool AcceptsReturn
	{
		get => _acceptsReturn;
		set => _acceptsReturn = value;
	}

	public TextReplacements TextReplacements { get; set; }

	public TextReplacements SupportedTextReplacements => TextReplacements.None;

	public TextAlignment TextAlignment
	{
		get => ToEtoAlignment(Document.Selection.ParagraphFormat.Alignment);
		set
		{
			_textAlignment = value;
			FullRange.ParagraphFormat.Alignment = ToParagraphAlignment(value);
		}
	}

	public bool SpellCheck
	{
		get => Control.IsSpellCheckEnabled;
		set => Control.IsSpellCheckEnabled = value;
	}

	public bool SpellCheckIsSupported => true;

	public BorderType Border
	{
		get => Control.BorderThickness.ToEto().IsZero ? BorderType.None : BorderType.Bezel;
		set => Control.BorderThickness = value == BorderType.None ? new mux.Thickness(0) : new mux.Thickness(1);
	}

	public int TextLength => GetDocumentText().Length;

	public bool SelectionBold
	{
		get => IsOn(Document.Selection.CharacterFormat.Bold);
		set => SetSelectionFormat(format => format.Bold = ToFormatEffect(value));
	}

	public bool SelectionItalic
	{
		get => IsOn(Document.Selection.CharacterFormat.Italic);
		set => SetSelectionFormat(format => format.Italic = ToFormatEffect(value));
	}

	public bool SelectionUnderline
	{
		get => IsUnderline(Document.Selection.CharacterFormat.Underline);
		set => SetSelectionFormat(format => format.Underline = ToUnderline(value));
	}

	public bool SelectionStrikethrough
	{
		get => IsOn(Document.Selection.CharacterFormat.Strikethrough);
		set => SetSelectionFormat(format => format.Strikethrough = ToFormatEffect(value));
	}

	public override Font Font
	{
		get => base.Font;
		set
		{
			base.Font = value;
			// used for text without its own format, such as when loading plain text
			var format = Document.GetDefaultCharacterFormat();
			ApplyFont(format, value ?? Eto.WinUI.Drawing.FontHandler.GetFont(Control));
			Document.SetDefaultCharacterFormat(format);
		}
	}

	// RichEditBox only knows DirectWrite families, so faces like "Arial Black" are set by their weight and stretch
	static void ApplyFace(mut.ITextCharacterFormat format, Microsoft.Graphics.Canvas.Text.CanvasFontFace face)
	{
		var (name, bold, italic) = Win32FontNames.GetName(face);
		format.Name = Eto.WinUI.Drawing.FontFamilyHandler.GetEnglish(face.FamilyNames) ?? name;
		format.Bold = ToFormatEffect(bold);
		format.Italic = ToFormatEffect(italic);
		// after bold, which resets the weight
		format.Weight = face.Weight.Weight;
		format.FontStretch = face.Stretch;
	}

	static void ApplyFont(mut.ITextCharacterFormat format, Font font)
	{
		var face = Win32FontNames.GetFace(font);
		if (face != null)
			ApplyFace(format, face);
		else
		{
			format.Name = font.FamilyName;
			format.Bold = ToFormatEffect(font.Bold);
			format.Italic = ToFormatEffect(font.Italic);
		}
		format.Size = font.Size;
		format.Underline = ToUnderline(font.Underline);
		format.Strikethrough = ToFormatEffect(font.Strikethrough);
	}

	// RTF can also name fonts by their Win32 family, e.g. "Arial Black", which RichEditBox keeps as is
	static Microsoft.Graphics.Canvas.Text.CanvasFontFace? FindFace(mut.ITextCharacterFormat format)
	{
		var italic = IsOn(format.Italic);
		return Win32FontNames.FindFamilyFace(format.Name, format.Weight, format.FontStretch, italic)
			?? Win32FontNames.FindFace(format.Name, IsOn(format.Bold), italic);
	}

	public Font SelectionFont
	{
		get
		{
			var format = Document.Selection.CharacterFormat;
			var decoration = FontDecoration.None;
			if (IsUnderline(format.Underline))
				decoration |= FontDecoration.Underline;
			if (IsOn(format.Strikethrough))
				decoration |= FontDecoration.Strikethrough;
			var face = FindFace(format);
			if (face != null)
				return new Font(Win32FontNames.GetTypeface(face), format.Size, decoration);

			var style = FontStyle.None;
			if (IsOn(format.Bold))
				style |= FontStyle.Bold;
			if (IsOn(format.Italic))
				style |= FontStyle.Italic;
			return new Font(new SelectionFontHandler(format.Name, format.Size, style, decoration));
		}
		set
		{
			if (value == null)
				return;

			SetSelectionFormat(format => ApplyFont(format, value));
		}
	}

	public Color SelectionForeground
	{
		get => Document.Selection.CharacterFormat.ForegroundColor.ToEto();
		set => SetSelectionFormat(format => format.ForegroundColor = value.ToWinUI());
	}

	public Color SelectionBackground
	{
		get => Document.Selection.CharacterFormat.BackgroundColor.ToEto();
		set => SetSelectionFormat(format => format.BackgroundColor = value.ToWinUI());
	}

	public FontFamily SelectionFamily
	{
		get
		{
			var format = Document.Selection.CharacterFormat;
			var face = FindFace(format);
			return face != null ? Win32FontNames.GetTypeface(face).Family : new FontFamily(new SelectionFontFamilyHandler(format.Name));
		}
		set
		{
			if (value == null)
				return;
			SetSelectionFormat(format => format.Name = value.Name);
		}
	}

	public FontTypeface SelectionTypeface
	{
		get
		{
			var format = Document.Selection.CharacterFormat;
			var face = FindFace(format);
			if (face != null)
				return Win32FontNames.GetTypeface(face);

			var family = new FontFamily(new SelectionFontFamilyHandler(format.Name));
			var style = FontStyle.None;
			if (IsOn(format.Bold))
				style |= FontStyle.Bold;
			if (IsOn(format.Italic))
				style |= FontStyle.Italic;
			return new FontTypeface(family, new SelectionFontTypefaceHandler(family, format.Name, style));
		}
		set
		{
			if (value == null)
				return;
			SetSelectionFormat(format =>
			{
				var face = Win32FontNames.GetFace(value);
				if (face != null)
				{
					ApplyFace(format, face);
					return;
				}
				format.Name = value.Family?.Name ?? value.Name;
				format.Bold = ToFormatEffect(value.Bold);
				format.Italic = ToFormatEffect(value.Italic);
			});
		}
	}

	public ITextBuffer Buffer => this;

	public IEnumerable<RichTextAreaFormat> SupportedFormats
	{
		get
		{
			yield return RichTextAreaFormat.Rtf;
			yield return RichTextAreaFormat.PlainText;
		}
	}

	muc.ScrollViewer? ScrollViewer => Control.FindDescendant<muc.ScrollViewer>();

	public void Append(string text, bool scrollToCursor)
	{
		if (string.IsNullOrEmpty(text))
			return;
		var end = TextLength;
		Document.Selection.SetRange(end, end);
		Document.Selection.Text = text;
		end = TextLength;
		Document.Selection.SetRange(end, end);
		CheckSelectionChanged();
		if (scrollToCursor)
			ScrollToEnd();
	}

	public void SelectAll()
	{
		Document.Selection.SetRange(0, TextLength);
		CheckSelectionChanged();
	}

	public void ScrollTo(Range<int> range)
	{
		GetRange(range).ScrollIntoView(mut.PointOptions.Start);
	}

	public void ScrollToStart()
	{
		ScrollViewer?.ChangeView(null, 0, null);
	}

	public void ScrollToEnd()
	{
		ScrollViewer?.ChangeView(null, ScrollViewer.ExtentHeight, null);
	}

	public void SetBold(Range<int> range, bool bold)
	{
		SetRangeFormat(range, format => format.Bold = ToFormatEffect(bold));
	}

	public void SetItalic(Range<int> range, bool italic)
	{
		SetRangeFormat(range, format => format.Italic = ToFormatEffect(italic));
	}

	public void SetUnderline(Range<int> range, bool underline)
	{
		SetRangeFormat(range, format => format.Underline = ToUnderline(underline));
	}

	public void SetStrikethrough(Range<int> range, bool strikethrough)
	{
		SetRangeFormat(range, format => format.Strikethrough = ToFormatEffect(strikethrough));
	}

	public void SetFont(Range<int> range, Font font)
	{
		if (font == null)
			return;
		SetRangeFormat(range, format => ApplyFont(format, font));
	}

	public void SetForeground(Range<int> range, Color color)
	{
		SetRangeFormat(range, format => format.ForegroundColor = color.ToWinUI());
	}

	public void SetBackground(Range<int> range, Color color)
	{
		SetRangeFormat(range, format => format.BackgroundColor = color.ToWinUI());
	}

	public void SetFamily(Range<int> range, FontFamily family)
	{
		if (family == null)
			return;
		SetRangeFormat(range, format => format.Name = family.Name);
	}

	public void Load(Stream stream, RichTextAreaFormat format)
	{
		using var randomAccessStream = stream.AsRandomAccessStream();
		// loading can raise TextChanging more than once
		_suppressTextChanged++;
		Document.LoadFromStream(format == RichTextAreaFormat.Rtf ? mut.TextSetOptions.FormatRtf : mut.TextSetOptions.None, randomAccessStream);
		_suppressTextChanged--;
		Callback.OnTextChanged(Widget, EventArgs.Empty);
		var end = TextLength;
		Document.Selection.SetRange(end, end);
		CheckSelectionChanged();
	}

	public void Save(Stream stream, RichTextAreaFormat format)
	{
		using var randomAccessStream = new InMemoryRandomAccessStream();
		Document.SaveToStream(format == RichTextAreaFormat.Rtf ? mut.TextGetOptions.FormatRtf : mut.TextGetOptions.None, randomAccessStream);
		randomAccessStream.Seek(0);
		using var input = randomAccessStream.GetInputStreamAt(0);
		using var source = input.AsStreamForRead();
		if (format != RichTextAreaFormat.Rtf)
		{
			source.CopyTo(stream);
			return;
		}

		// RTF is 8-bit, so Latin1 keeps every byte as it is
		using var reader = new StreamReader(source, System.Text.Encoding.Latin1);
		var rtf = RtfFontNames.Rewrite(reader.ReadToEnd(), GetRtfFontRuns());
		var bytes = System.Text.Encoding.Latin1.GetBytes(rtf);
		stream.Write(bytes, 0, bytes.Length);
	}

	// RichEdit only writes the DirectWrite family to RTF, so this finds the text using faces with a Win32 name of
	// their own, like "Arial Black", to write them with that name instead
	List<RtfFontRun> GetRtfFontRuns()
	{
		var runs = new List<RtfFontRun>();
		var range = Document.GetRange(0, 0);
		var length = range.StoryLength;
		var position = 0;
		while (position < length)
		{
			range.SetRange(position, position);
			range.Expand(mut.TextRangeUnit.CharacterFormat);
			if (range.EndPosition <= position)
				break;
			var face = FindFace(range.CharacterFormat);
			if (face != null)
			{
				var (name, bold, _) = Win32FontNames.GetName(face);
				if (!string.Equals(name, Eto.WinUI.Drawing.FontFamilyHandler.GetEnglish(face.FamilyNames), StringComparison.OrdinalIgnoreCase))
					runs.Add(new RtfFontRun(range.StartPosition, range.EndPosition, name, bold));
			}
			position = range.EndPosition;
		}
		return runs;
	}

	public void Clear()
	{
		Text = string.Empty;
	}

	public void Delete(Range<int> range)
	{
		GetRange(range).Text = string.Empty;
		CheckSelectionChanged();
	}

	public void Insert(int position, string text)
	{
		if (string.IsNullOrEmpty(text))
			return;
		Document.GetRange(position, position).Text = text;
		CheckSelectionChanged();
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

	void Control_TextChanging(muc.RichEditBox sender, muc.RichEditBoxTextChangingEventArgs e)
	{
		if (_suppressTextChanged > 0)
			return;
		// the control reformats its document when loaded, so only formatting by the user counts as a change
		if (!e.IsContentChanging && Control.FocusState == mux.FocusState.Unfocused)
			return;
		Callback.OnTextChanged(Widget, EventArgs.Empty);
	}

	sealed class SelectionFontHandler(string familyName, float size, FontStyle style, FontDecoration decoration) : Font.IHandler
	{
		public string ID { get; set; } = string.Empty;
		public Widget Widget { get; set; }
		public IntPtr NativeHandle => IntPtr.Zero;
		public string FamilyName => familyName;
		public FontStyle FontStyle => style;
		public FontDecoration FontDecoration => decoration;
		public float XHeight => size * 0.5f;
		public float Ascent => size * 0.8f;
		public float Descent => size * 0.2f;
		public float LineHeight => size;
		public float Leading => 0;
		public float Baseline => size;
		public float Size => size;
		// typical values for when the font can't be found
		public float UnderlinePosition => size * -(FontFace?.UnderlinePosition ?? -0.1f);
		public float UnderlineThickness => size * (FontFace?.UnderlineThickness ?? 0.05f);
		public FontFamily Family => new(new SelectionFontFamilyHandler(familyName));

		Microsoft.Graphics.Canvas.Text.CanvasFontFace? _fontFace;
		bool _fontFaceLoaded;

		Microsoft.Graphics.Canvas.Text.CanvasFontFace? FontFace
		{
			get
			{
				if (!_fontFaceLoaded)
				{
					_fontFaceLoaded = true;
					var weight = style.HasFlag(FontStyle.Bold) ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.Normal;
					var fontStyle = style.HasFlag(FontStyle.Italic) ? Windows.UI.Text.FontStyle.Italic : Windows.UI.Text.FontStyle.Normal;
					using var matches = Microsoft.Graphics.Canvas.Text.CanvasFontSet.GetSystemFontSet().GetMatchingFonts(familyName, weight, Windows.UI.Text.FontStretch.Normal, fontStyle);
					_fontFace = matches.Fonts.Count > 0 ? matches.Fonts[0] : null;
				}
				return _fontFace;
			}
		}
		public FontTypeface Typeface => new(Family, new SelectionFontTypefaceHandler(Family, familyName, style));
		public void Initialize() { }
		public void HandleEvent(string id, bool defaultEvent = false) { }
		public SizeF MeasureString(string text) => SizeF.Empty;
		public void Create(SystemFont systemFont, float? size, FontDecoration decoration) => throw new NotSupportedException();
		public void Create(FontFamily family, float size, FontStyle style, FontDecoration decoration) => throw new NotSupportedException();
		public void Create(FontTypeface typeface, float size, FontDecoration decoration) => throw new NotSupportedException();
	}

	sealed class SelectionFontFamilyHandler(string name) : FontFamily.IHandler
	{
		public string ID { get; set; } = string.Empty;
		public Widget Widget { get; set; }
		public IntPtr NativeHandle => IntPtr.Zero;
		public string Name => name;
		public string LocalizedName => name;
		public IEnumerable<FontTypeface> Typefaces => [];
		public void Initialize() { }
		public void HandleEvent(string id, bool defaultEvent = false) { }
		public void Create(string familyName) => throw new NotSupportedException();
		public void CreateFromFiles(IEnumerable<string> fileNames) => throw new NotSupportedException();
		public void CreateFromStreams(IEnumerable<Stream> streams) => throw new NotSupportedException();
	}

	sealed class SelectionFontTypefaceHandler(FontFamily family, string name, FontStyle style) : FontTypeface.IHandler
	{
		public string ID { get; set; } = string.Empty;
		public Widget Widget { get; set; }
		public IntPtr NativeHandle => IntPtr.Zero;
		public string Name => name;
		public string PostScriptName => name;
		public string LocalizedName => name;
		public FontStyle FontStyle => style;
		public bool IsSymbol => false;
		public FontFamily Family => family;
		public void Initialize() { }
		public void HandleEvent(string id, bool defaultEvent = false) { }
		// called by the FontTypeface constructor
		public void Create(FontFamily family) { }
		public void Create(Stream stream) => throw new NotSupportedException();
		public void Create(string fileName) => throw new NotSupportedException();
		public bool HasCharacterRanges(IEnumerable<Range<int>> ranges) => true;
	}
}
