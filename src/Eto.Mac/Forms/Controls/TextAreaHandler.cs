using Eto.Mac.Drawing;
using Eto.Mac.Forms.Menu;
using Range = Eto.Forms.Range;

namespace Eto.Mac.Forms.Controls
{
	public class TextAreaHandler : TextAreaHandler<TextArea, TextArea.ICallback>, TextArea.IHandler
	{
		internal static readonly IntPtr selString = Selector.GetHandle("string");
		internal static readonly IntPtr selLength = Selector.GetHandle("length");	}

	public interface ITextAreaHandler
	{
		int SuppressSelectionChanged { get; }

		TextArea.ICallback Callback { get; }

		TextArea Widget { get; }

		Range<int> Selection { get; }

		int CaretIndex { get; }

		Range<int> lastSelection { get; set; }
		int? lastCaretIndex { get; set; }
	}

	public class EtoTextAreaDelegate : NSTextViewDelegate
	{
		WeakReference handler;

		public ITextAreaHandler Handler { get { return (ITextAreaHandler)handler.Target; } set { handler = new WeakReference(value); } }

		public override void TextDidChange(NSNotification notification)
		{
			Handler.Callback.OnTextChanged(Handler.Widget, EventArgs.Empty);
		}

		public override void DidChangeSelection(NSNotification notification)
		{
			var handler = Handler;

			if (notification.Object is NSTextView textView && textView.HasMarkedText)
			{
				// While an IME composition is in progress the input method owns the keystroke (building, navigating, or committing the composition), so don't surface it as a KeyDown to the app. This matches WPF/Windows, where IME-processed keys aren't raised as key events.
				return;
			}
			
			var selection = handler.Selection;
			if (handler.SuppressSelectionChanged == 0 && selection != Handler.lastSelection)
			{
				handler.Callback.OnSelectionChanged(Handler.Widget, EventArgs.Empty);
				handler.lastSelection = selection;
			}
			var caretIndex = handler.CaretIndex;
			if (caretIndex != handler.lastCaretIndex)
			{
				handler.Callback.OnCaretIndexChanged(Handler.Widget, EventArgs.Empty);
				handler.lastCaretIndex = caretIndex;
			}
		}

		public override NSMenu MenuForEvent(NSTextView view, NSMenu menu, NSEvent theEvent, nuint charIndex)
		{
			var handler = Handler;
			if (handler == null)
				return menu;
			
			var contextMenu = handler.Widget.ContextMenu;
			if (contextMenu != null)
				return (contextMenu.Handler as ContextMenuHandler)?.Control;
			return menu;
		}
	}

	public class EtoTextView : NSTextView, IMacControl
	{
		public WeakReference WeakHandler { get; set; }

		public object Handler
		{
			get { return WeakHandler.Target; }
			set { WeakHandler = new WeakReference(value); }
		}

#if MACOS_NET && !VSMAC
		public override void ChangeColor(NSColorPanel sender)
		{
			// ignore color changes
		}
#else
		public override void ChangeColor(NSObject sender)
		{
			// ignore color changes
		}
#endif

		public EtoTextView(ITextAreaHandler handler)
		{
			Delegate = new EtoTextAreaDelegate { Handler = handler };
			AutoresizingMask = NSViewResizingMask.WidthSizable | NSViewResizingMask.HeightSizable;
			HorizontallyResizable = false;
			VerticallyResizable = true;
			Editable = true;
			RichText = false;
			AllowsDocumentBackgroundColorChange = false;
			Selectable = true;
			AllowsUndo = true;
			MinSize = CGSize.Empty;
			MaxSize = new CGSize(float.MaxValue, float.MaxValue);
			TextContainer.WidthTracksTextView = true;
		}
	}

	public class TextAreaHandler<TControl, TCallback> : MacView<NSTextView, TControl, TCallback>, TextArea.IHandler, ITextAreaHandler
		where TControl : TextArea
		where TCallback : TextArea.ICallback
	{
		int suppressSelectionChanged;
		int? ITextAreaHandler.lastCaretIndex { get; set; }
		Range<int> ITextAreaHandler.lastSelection { get; set; }
		int ITextAreaHandler.SuppressSelectionChanged => suppressSelectionChanged;

		public override NSView MenuControl => Control;

		public override void OnKeyDown(KeyEventArgs e)
		{
			if (Control.HasMarkedText)
			{
				// While an IME composition is in progress the input method owns the keystroke (building, navigating, or committing the composition), so don't surface it as a KeyDown to the app. This matches WPF/Windows, where IME-processed keys aren't raised as key events.
				// The KeyDown event is sent for the first key, but not for subsequent keys. Only the last KeyUp for Enter key is sent, but not the KeyDown.
				return;
			}

			if (!AcceptsTab)
			{
				if (e.KeyData == Keys.Tab)
				{
					if (Control.Window != null)
						Control.Window.SelectNextKeyView(Control);
					return;
				}
				if (e.KeyData == (Keys.Tab | Keys.Shift))
				{
					if (Control.Window != null)
						Control.Window.SelectPreviousKeyView(Control);
					return;
				}
			}
			if (!AcceptsReturn && e.KeyData == Keys.Enter)
			{
				e.Handled = true;
				return;
			}
			base.OnKeyDown(e);
		}
		
		public override void OnKeyUp(KeyEventArgs e)
		{
			if (Control.HasMarkedText)
			{
				// While an IME composition is in progress the input method owns the keystroke (building, navigating, or committing the composition), so don't surface it as a KeyDown to the app. This matches WPF/Windows, where IME-processed keys aren't raised as key events.
				// Only the last KeyUp for Enter key is sent, but not the KeyDown.
				return;
			}

			base.OnKeyUp(e);
		}

		public NSScrollView Scroll { get; private set; }

		public override NSView ContainerControl => Scroll;

		public override NSView TextInputControl => Control;

		protected override NSTextView CreateControl() => new EtoTextView(this);

		protected override void Initialize()
		{
			// Control.BackgroundColor = Colors.Transparent.ToNSUI();
			Scroll = new EtoScrollView
			{
				Handler = this,
				DrawsBackground = false,
				AutoresizesSubviews = true,
				HasVerticalScroller = true,
				HasHorizontalScroller = true,
				AutohidesScrollers = true,
				BorderType = NSBorderType.BezelBorder,
				DocumentView = Control
			};
			base.Initialize();
		}

		protected override SizeF GetNaturalSize(SizeF availableSize)
		{
			return new SizeF(100, 60);
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case TextControl.TextChangedEvent:
					/*Control.TextDidChange += (sender, e) => {
						Widget.OnTextChanged (EventArgs.Empty);
					};*/
					break;
				case TextArea.SelectionChangedEvent:
					/*Control.DidChangeSelection += (sender, e) => {
						var selection = this.Selection;
						if (selection != lastSelection) {
							Widget.OnSelectionChanged (EventArgs.Empty);
							lastSelection = selection;
						}
					};*/
					break;
				case TextArea.CaretIndexChangedEvent:
					/*Control.DidChangeSelection += (sender, e) => {
						var caretIndex = Handler.CaretIndex;
						if (caretIndex != lastCaretIndex) {
							Handler.Widget.OnCaretIndexChanged (EventArgs.Empty);
							lastCaretIndex = caretIndex;
						}
					};*/
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		static readonly object ReadOnly_Key = new object();

		public bool ReadOnly
		{
			get { return Widget.Properties.Get<bool>(ReadOnly_Key); }
			set
			{
				if (Widget.Properties.TrySet(ReadOnly_Key, value))
				{
					Control.Editable = !value;
				}
			}
		}

		protected override bool ControlEnabled
		{
			get => Control.Selectable;
			set
			{
				Control.Selectable = value;
				if (!value)
				{
					Control.TextColor = NSColor.DisabledControlText;
				}
				else
				{
					Control.TextColor = TextColor.ToNSUI();
					Control.Editable = !ReadOnly; // this gets set to false when Selectable is set to false, so we need to re-enable it.
				}
				SetBackgroundColor();
			}
		}

		public virtual string Text
		{
			get
			{
				return Control.Value;
			}
			set
			{
				Control.Value = value ?? string.Empty;
				RemoveUndoActions();
				Control.NeedsDisplay = true;
				Callback.OnTextChanged(Widget, EventArgs.Empty);
			}
		}

		static readonly IntPtr selUndoManager = Selector.GetHandle("undoManager");

		/// <summary>
		/// Removes this control's undo steps. Call after changing the text without registering undo.
		/// </summary>
		protected void RemoveUndoActions()
		{
			// Earlier steps refer to ranges of the old text, so undoing one after the text got shorter throws NSRangeException.
			// They're registered against the text storage, so this leaves other controls' steps in the same undo manager alone.
			var undoManager = Messaging.GetNSObject<NSUndoManager>(Messaging.IntPtr_objc_msgSend(Control.Handle, selUndoManager));
			if (undoManager == null)
				return;
			Control.BreakUndoCoalescing();
			undoManager.RemoveAllActions(Control.TextStorage);
		}

		static readonly object TextColor_Key = new object();

		public Color TextColor
		{
			get { return Widget.Properties.Get(TextColor_Key, () => NSColor.ControlText.ToEto()); }
			set
			{
				if (Widget.Properties.TrySet(TextColor_Key, value))
				{
					Control.TextColor = Control.InsertionPointColor = value.ToNSUI();
				}
			}
		}

		static readonly object DisabledBackgroundColor_Key = new object();

		public virtual Color DisabledBackgroundColor
		{
			get => Widget.Properties.Get<Color?>(DisabledBackgroundColor_Key) ?? NSColor.WindowBackground.ToEto();
			set => Widget.Properties.Set(DisabledBackgroundColor_Key, value);
		}

		protected override Color DefaultBackgroundColor => NSColor.ControlBackground.ToEto();

		protected override void SetBackgroundColor(Color? color)
		{
			var c = color ?? (ControlEnabled ? DefaultBackgroundColor : DisabledBackgroundColor);
			Control.BackgroundColor = c.ToNSUI();
		}

		static readonly object Font_Key = new object();

		public Font Font
		{
			get { return Widget.Properties.Create(Font_Key, () => new Font(new FontHandler(Control.Font))); }
			set
			{
				if (Widget.Properties.TrySet(Font_Key, value))
				{
					Control.Font = value.ToNS() ?? NSFont.SystemFontOfSize(NSFont.SystemFontSize);
					InvalidateMeasure();
				}
			}
		}

		public bool Wrap
		{
			get => Control.TextContainer.WidthTracksTextView;
			set
			{
				if (value == Wrap)
					return;
					
				if (value)
				{
					Control.HorizontallyResizable = false;
					Control.TextContainer.WidthTracksTextView = true;
					if (Widget.Loaded)
					{
						// shrink the control and text container to the current width of the visible rectangle
						var width = Scroll.DocumentVisibleRect.Size.Width;
						Control.SetFrameSize(new CGSize(width, Control.Frame.Height));
						Control.TextContainer.Size = new CGSize(width, float.MaxValue);
						Control.NeedsLayout = true;
					}
				}
				else
				{
					Control.HorizontallyResizable = true;
					Control.TextContainer.WidthTracksTextView = false;
					
					// anything greater then selection isn't shown when alignment isn't Left
					// even though the default size is 10000000, setting it to that doesn't work.
					// must be some weird magic going on behind the scenes..
					Control.TextContainer.Size = new CGSize(9999999, float.MaxValue); 
				}
			}
		}

		public string SelectedText
		{
			get
			{
				var range = Control.SelectedRange;
				if (range.Location >= 0 && range.Length > 0)
					return Control.Value.Substring((int)range.Location, (int)range.Length);
				return string.Empty;
			}
			set
			{
				suppressSelectionChanged++;
				var newText = value ?? string.Empty;
				var range = Control.SelectedRange;
				Control.Replace(range, newText);
				RemoveUndoActions();
				range.Length = newText.Length;
				suppressSelectionChanged--;
				Control.SetSelectedRange(range);
				Callback.OnTextChanged(Widget, EventArgs.Empty);
			}
		}

		public Range<int> Selection
		{
			get { return Control.SelectedRange.ToEto(); }
			set { Control.SetSelectedRange(value.ToNS()); }
		}

		public void SelectAll()
		{
			Control.SelectAll(Control);
		}

		public int CaretIndex
		{
			get { return (int)Control.SelectedRange.Location; }
			set { Control.SetSelectedRange(new NSRange(value, 0)); }
		}

		static readonly object AcceptsTab_Key = new object();

		public bool AcceptsTab
		{
			get { return Widget.Properties.Get<bool?>(AcceptsTab_Key) ?? true; }
			set
			{
				Widget.Properties[AcceptsTab_Key] = value;
				if (!value)
					HandleEvent(Eto.Forms.Control.KeyDownEvent);
			}
		}

		static readonly object AcceptsReturn_Key = new object();

		public bool AcceptsReturn
		{
			get { return Widget.Properties.Get<bool?>(AcceptsReturn_Key) ?? true; }
			set
			{
				Widget.Properties[AcceptsReturn_Key] = value;
				if (!value)
					HandleEvent(Eto.Forms.Control.KeyDownEvent);
			}
		}

		static readonly IntPtr selGetString = Selector.GetHandle("string");

		public void Append(string text, bool scrollToCursor)
		{
			var range = new NSRange(TextLength, 0);
			Control.Replace(range, text);
			range.Location += text.Length;
			Control.SetSelectedRange(range);
			if (scrollToCursor)
				Control.ScrollRangeToVisible(range);
		}

		public TextAlignment TextAlignment
		{
			get { return Control.Alignment.ToEto(IsRightToLeft); }
			set { Control.Alignment = value.ToNS(IsRightToLeft); }
		}

		protected override void OnLayoutDirectionChanged()
		{
			base.OnLayoutDirectionChanged();
			Control.Alignment = Control.Alignment.ToDirection(IsRightToLeft);
		}

		public bool SpellCheck
		{
			get { return Control.ContinuousSpellCheckingEnabled; }
			set { Control.ContinuousSpellCheckingEnabled = value; }
		}

		public bool SpellCheckIsSupported { get { return true; } }

		TextArea.ICallback ITextAreaHandler.Callback
		{
			get { return Callback; }
		}

		TextArea ITextAreaHandler.Widget
		{
			get { return Widget; }
		}

		public TextReplacements TextReplacements
		{
			get
			{
				var replacements = TextReplacements.None;
				if (Control.AutomaticTextReplacementEnabled)
					replacements |= TextReplacements.Text;
				if (Control.AutomaticQuoteSubstitutionEnabled)
					replacements |= TextReplacements.Quote;
				if (Control.AutomaticDashSubstitutionEnabled)
					replacements |= TextReplacements.Dash;
				if (Control.AutomaticSpellingCorrectionEnabled)
					replacements |= TextReplacements.Spelling;
				return replacements;
			}
			set
			{
				Control.AutomaticTextReplacementEnabled = value.HasFlag(TextReplacements.Text);
				Control.AutomaticQuoteSubstitutionEnabled = value.HasFlag(TextReplacements.Quote);
				Control.AutomaticDashSubstitutionEnabled = value.HasFlag(TextReplacements.Dash);
				Control.AutomaticSpellingCorrectionEnabled = value.HasFlag(TextReplacements.Spelling);
			}
		}

		public TextReplacements SupportedTextReplacements
		{
			get { return TextReplacements.Quote | TextReplacements.Text | TextReplacements.Dash | TextReplacements.Spelling; }
		}

		public BorderType Border
		{
			get => Scroll.BorderType.ToEto();
			set => Scroll.BorderType = value.ToNS();
		}

		public int TextLength => (int)Control.TextStorage.Length;

		public void ScrollTo(Range<int> range)
		{
			var nsRange = range.ToNS();
			Control.LayoutManager.EnsureLayoutForCharacterRange(nsRange);
			Control.ScrollRangeToVisible(nsRange);
		}

		public void ScrollToStart()
		{ 
			Control.LayoutManager.EnsureLayoutForCharacterRange(new NSRange(0, Control.TextStorage.Length));
			Control.ScrollRectToVisible(new CGRect(GetScrollX(), 0, 1, 1));
		}

		nfloat GetScrollX() => Control.UserInterfaceLayoutDirection switch
		{
			NSUserInterfaceLayoutDirection.RightToLeft => Control.Alignment switch
			{
				NSTextAlignment.Right => Control.Bounds.Left,
				NSTextAlignment.Center => Control.Bounds.GetMidX() - Scroll.DocumentVisibleRect.Width / 2,
				_ => Control.Bounds.Right,
			},
			_ => Control.Alignment switch
			{
				NSTextAlignment.Right => Control.Bounds.Right,
				NSTextAlignment.Center => Control.Bounds.GetMidX() - Scroll.DocumentVisibleRect.Width / 2,
				_ => Control.Bounds.Left,
			},
		};

		public void ScrollToEnd()
		{
			Control.LayoutManager.EnsureLayoutForCharacterRange(new NSRange(0, Control.TextStorage.Length));
			Control.ScrollPoint(new CGPoint(GetScrollX(), Control.Bounds.Bottom));
		}
	}
}