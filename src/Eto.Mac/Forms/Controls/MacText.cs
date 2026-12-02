using Eto.Mac.Drawing;
namespace Eto.Mac.Forms.Controls
{

	public interface IMacText
	{
		void SetLastSelection(Range<int>? range);
		Range<int>? LastSelection { get; }
		AutoSelectMode AutoSelectMode { get; }
	}

	static class MacText
	{
		public static object AutoSelectMode_Key = new object();
		public static object HasInitialFocus_Key = new object();
		public static object NeedsSelectAll_Key = new object();
	}

	public abstract class MacText<TControl, TWidget, TCallback> : MacControl<TControl, TWidget, TCallback>, TextControl.IHandler, IMacText
		where TControl : NSTextField
		where TWidget : TextControl
		where TCallback : TextControl.ICallback
	{

		public Range<int>? LastSelection { get; set; }

		public Range<int>? InitialSelection { get; set; }

		protected override Color DefaultBackgroundColor => Control.BackgroundColor.ToEto();

		protected override bool UseColorizeCellWithAlphaOnly => true;

		protected override void SetBackgroundColor(Color? color)
		{
			base.SetBackgroundColor(color);
			var c = color ?? Colors.Transparent;
			Control.BackgroundColor = c.ToNSUI();
			Control.DrawsBackground = c.A > 0;
			Control.WantsLayer = c.A < 1;
			if (Widget.Loaded && HasFocus)
			{
				var editor = Control.CurrentEditor;
				if (editor != null)
				{
					var nscolor = c.ToNSUI();
					editor.BackgroundColor = nscolor;
					editor.DrawsBackground = c.A > 0;
				}
			}
		}

		public bool ShowBorder
		{
			get { return Control.Bezeled; }
			set { Control.Bezeled = value; }
		}

		public virtual string Text
		{
			get { return Control.AttributedStringValue.Value; }
			set
			{
				var oldValue = Control.AttributedStringValue;
				var newText = value ?? string.Empty;
				var oldText = oldValue.Value;
				if (newText != oldText)
				{
					if (TextChanging(oldText, newText))
						return;
					if (HasFont)
						Control.AttributedStringValue = Font.AttributedString(newText, oldValue);
					else
						Control.AttributedStringValue = oldValue.ToMutable(newText);

					if (AutoSelectMode == AutoSelectMode.Never)
					{
						Selection = Eto.Forms.Range.FromLength(newText.Length, 0);
					}
					
					Callback.OnTextChanged(Widget, EventArgs.Empty);
				}
			}
		}

		int TextLength => Control.AttributedStringValue.Value?.Length ?? 0;

		// The cached or editor selection can be ahead of the text, e.g. when an input method commits
		// marked text into the field editor after the field already took the editor's string on losing focus.
		Range<int> ClampToText(Range<int> range)
		{
			var length = TextLength;
			var start = Math.Max(0, Math.Min(range.Start, length));
			var end = Math.Max(start - 1, Math.Min(range.End, length - 1));
			return new Range<int>(start, end);
		}

		protected virtual bool TextChanging(string oldText, string newText)
		{
			return false;
		}

		public virtual Color TextColor
		{
			get { return Control.TextColor.ToEto(); }
			set { Control.TextColor = value.ToNSUI(); }
		}
		
		public int CaretIndex
		{
			get
			{
				var index = InitialSelection?.Start ?? (int?)Control.CurrentEditor?.SelectedRange.Location ?? LastSelection?.Start ?? 0;
				return Math.Max(0, Math.Min(index, TextLength));
			}
			set
			{
				var editor = Control.CurrentEditor;
				if (editor == null)
				{
					InitialSelection = new Range<int>(value, value - 1);
					return;
				}
				var range = new NSRange(value, 0);
				editor.SelectedRange = range;
				editor.ScrollRangeToVisible(range);
			}
		}

		public Range<int> Selection
		{
			get
			{
				var editor = Control.CurrentEditor;
				var selection = editor == null
					? InitialSelection ?? LastSelection ?? new Range<int>(0, -1)
					: editor.SelectedRange.ToEto();
				return ClampToText(selection);
			}
			set
			{

				var editor = Control.CurrentEditor;
				if (editor == null)
					InitialSelection = value;
				else
				{
					InitialSelection = null;
					editor.SelectedRange = value.ToNS();
				}
			}
		}

		public TextAlignment TextAlignment
		{
			get { return Control.Alignment.ToEto(IsRightToLeft); }
			set
			{
				// need to set current editor first when the control has focus, otherwise it won't be reflected for some reason after it loses focus.
				var editor = Control.CurrentEditor;
				if (editor != null)
					editor.Alignment = value.ToNS(IsRightToLeft);
				Control.Alignment = value.ToNS(IsRightToLeft);
			}
		}

		protected override void OnLayoutDirectionChanged()
		{
			base.OnLayoutDirectionChanged();
			// base re-applies the control's alignment
			var editor = Control.CurrentEditor;
			if (editor != null)
				editor.Alignment = editor.Alignment.ToDirection(IsRightToLeft);
		}

		public AutoSelectMode AutoSelectMode
		{
			get { return Widget.Properties.Get(MacText.AutoSelectMode_Key, AutoSelectMode.OnFocus); }
			set { Widget.Properties.Set(MacText.AutoSelectMode_Key, value, AutoSelectMode.OnFocus); }
		}

		protected override void Initialize()
		{
			base.Initialize();
			Widget.GotFocus += Widget_GotFocus;
			Widget.LostFocus += Widget_LostFocus;
			Widget.MouseDown += Widget_MouseDown;
		}

		void Widget_MouseDown(object sender, MouseEventArgs e)
		{
			e.Handled = SelectAllOnMouseDown(e);
		}
		
		protected virtual bool SelectAllOnMouseDown(MouseEventArgs e)
		{
			if (NeedsSelectAll)
			{
				SelectAll();
				NeedsSelectAll = false;
				return true;
			}
			return false;
		}


		bool HasInitialFocus
		{
			get { return Widget.Properties.Get(MacText.HasInitialFocus_Key, false); }
			set { Widget.Properties.Set(MacText.HasInitialFocus_Key, value, false); }
		}

		protected bool NeedsSelectAll
		{
			get { return Widget.Properties.Get(MacText.NeedsSelectAll_Key, false); }
			set { Widget.Properties.Set(MacText.NeedsSelectAll_Key, value, false); }
		}
		
		void Widget_LostFocus(object sender, EventArgs e)
		{
			if (AutoSelectMode == AutoSelectMode.Always)
				NeedsSelectAll = false;
		}

		void Widget_GotFocus(object sender, EventArgs e)
		{
			var editor = Control.CurrentEditor;
			if (editor == null)
				return;

			if (InitialSelection != null)
			{
				editor.SelectedRange = InitialSelection.Value.ToNS();
				InitialSelection = null;
			}
			else if (AutoSelectMode == AutoSelectMode.Never)
			{
				if (LastSelection != null)
				{
					editor.SelectedRange = LastSelection.Value.ToNS();
				}
				else
				{
					var len = Text?.Length ?? 0;
					editor.SelectedRange = new NSRange(len, 0);
				}
			}
			else if (AutoSelectMode == AutoSelectMode.Always)
			{
				NeedsSelectAll = true;
			}
			HasInitialFocus = true;
		}

		public void SelectAll()
		{
			Selection = new Range<int>(0, (Text?.Length ?? 0) - 1);
		}


		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case Eto.Forms.Control.TextInputEvent:
				case Eto.Forms.Control.LostFocusEvent:
					// Handled by MacFieldEditor
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		public override bool HasFocus
		{
			get
			{
				if (base.HasFocus)
					return true;
				if (ShouldHaveFocus != null)
					return ShouldHaveFocus.Value;
				// not always ours: a secure text field uses AppKit's own field editor
				if (Control.Window?.FirstResponder is NSText fieldEditor && fieldEditor.FieldEditor)
				{
					return ReferenceEquals(fieldEditor.WeakDelegate, Control)
						|| ReferenceEquals((fieldEditor as MacFieldEditor)?.Handler, this);
				}
				return false;
			}
		}
		
		public bool AlwaysShowSelection
		{
			get => Control.Cell is EtoTextFieldCell cell ? cell.AlwaysShowSelection : false;
			set
			{
				if (Control.Cell is EtoTextFieldCell cell)
				{
					cell.AlwaysShowSelection = value;
					Control.NeedsDisplay = true; // force redraw
				}
				else
				{
					Debug.WriteLine("Warning: AlwaysShowSelection is not supported for this text field cell type.");
				}
			}
		}

		protected override void InnerMapPlatformCommand(string systemAction, Command command, object control)
		{

			base.InnerMapPlatformCommand(systemAction, command, typeof(MacFieldEditor));
		}

		public virtual void SetLastSelection(Range<int>? range)
		{
			if (ShouldHaveFocus != true)
				LastSelection = range;
		}
	}
}

