
namespace Eto.WinForms.Forms.Controls
{
	[DesignerCategory("Code")]
	public class EtoTextBox : swf.TextBox
	{
		public EtoTextBox()
		{
			MaxLength = 0;
			BorderStyle = WinConversions.TextBoxBorderStyle;
		}

		public event EventHandler<CancelEventArgs> Copying;

		protected virtual void OnCopying(CancelEventArgs e)
		{
			if (Copying != null)
				Copying(this, e);
		}
		public event EventHandler<CancelEventArgs> Cutting;

		protected virtual void OnCutting(CancelEventArgs e)
		{
			if (Cutting != null)
				Cutting(this, e);
		}
		public event EventHandler<CancelEventArgs> Pasting;

		protected virtual void OnPasting(CancelEventArgs e)
		{
			if (Pasting != null)
				Pasting(this, e);
		}

		protected override void WndProc(ref swf.Message m)
		{
			var e = new CancelEventArgs();
			if (m.Msg == (int)Win32.WM.CUT)
				OnCutting(e);
			if (m.Msg == (int)Win32.WM.COPY)
				OnCopying(e);
			if (m.Msg == (int)Win32.WM.PASTE)
				OnPasting(e);
			if (e.Cancel)
				return;

			base.WndProc(ref m);
		}
	}

	public class TextBoxHandler : TextBoxHandler<EtoTextBox, TextBox, TextBox.ICallback>
	{
		public override swf.TextBox SwfTextBox => Control;

		public override EtoTextBox EtoTextBox => Control;

		public TextBoxHandler()
		{
			Control = new EtoTextBox();
		}
	}

	public abstract class TextBoxHandler<TControl, TWidget, TCallback> : WindowsControl<TControl, TWidget, TCallback>, TextBox.IHandler
		where TControl : swf.Control
		where TWidget : TextBox
		where TCallback : TextBox.ICallback
	{
		public abstract swf.TextBox SwfTextBox { get; }

		public abstract EtoTextBox EtoTextBox { get; }

		public virtual bool ShowBorder
		{
			get { return SwfTextBox.BorderStyle != swf.BorderStyle.None; }
			set
			{
				SwfTextBox.BorderStyle = value ? WinConversions.TextBoxBorderStyle : swf.BorderStyle.None;
				SetPlaceholderText(); // setting border clears this out for some reason
			}
		}

		// the native height follows the font, so it's only 23 at 100% scaling
		public override Size? GetDefaultSize(Size availableSize) => new Size(100, base.GetDefaultSize(availableSize)?.Height ?? 23);

		public TextAlignment TextAlignment
		{
			get { return SwfTextBox.TextAlign.ToEto(); }
			set
			{
				SwfTextBox.TextAlign = value.ToSWF();
				SetPlaceholderText(); // setting text alignment clears this out for some reason
			}
		}

		static Func<char, bool> testIsNonWord = ch => char.IsWhiteSpace(ch) || char.IsPunctuation(ch);

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case TextBox.TextChangingEvent:
					var clipboard = new Clipboard();
					Widget.KeyDown += (sender, e) =>
					{
						switch (e.KeyData)
						{
							case Keys.Delete:
							case Keys.Backspace:
							case Keys.Shift | Keys.Delete:
							case Keys.Shift | Keys.Backspace:
								var selection = Selection;
								if (selection.Length() == 0)
									selection = new Range<int>(e.KeyData == Keys.Delete ? CaretIndex : CaretIndex - 1);
								if (selection.Start >= 0 && selection.End < SwfTextBox.TextLength)
								{
									var tia = new TextChangingEventArgs(string.Empty, selection, TextChangeSource.Keyboard);
									Callback.OnTextChanging(Widget, tia);
									e.Handled = tia.Cancel;
								}
								break;
							case Keys.Control | Keys.Delete:
								{
									// delete next word
									string text = Text;
									int start = CaretIndex;
									int end = start;
									int length = text.Length;

									// find end of next word
									while (end < length && !testIsNonWord(text[end]))
										end++;
									while (end < length && testIsNonWord(text[end]))
										end++;

									if (end > start)
									{
										var tia = new TextChangingEventArgs(string.Empty, new Range<int>(start, end - 1), TextChangeSource.Keyboard);
										Callback.OnTextChanging(Widget, tia);
										e.Handled = tia.Cancel;
									}
								}
								break;
							case Keys.Control | Keys.Backspace:
								{
									// delete previous word
									string text = Text;
									int end = CaretIndex;
									int start = end;

									// find start of previous word
									while (start > 0 && testIsNonWord(text[start - 1]))
										start--;
									while (start > 0 && !testIsNonWord(text[start - 1]))
										start--;

									if (end > start)
									{
										var tia = new TextChangingEventArgs(string.Empty, new Range<int>(start, end - 1), TextChangeSource.Keyboard);
										Callback.OnTextChanging(Widget, tia);
										e.Handled = tia.Cancel;
									}
								}
								break;
						}
					};
					Widget.TextInput += (sender, e) =>
					{
						var tia = new TextChangingEventArgs(e.Text, Selection, TextChangeSource.Keyboard);
						Callback.OnTextChanging(Widget, tia);
						e.Cancel = tia.Cancel;
					};
					if (EtoTextBox != null)
					{
						EtoTextBox.Cutting += (sender, e) =>
						{
							clipboard.Clear();
							clipboard.Text = SwfTextBox.SelectedText;
							var tia = new TextChangingEventArgs(string.Empty, Selection, TextChangeSource.Cut);
							Callback.OnTextChanging(Widget, tia);
							e.Cancel = tia.Cancel;
						};
						EtoTextBox.Pasting += (sender, e) =>
						{
							var tia = new TextChangingEventArgs(clipboard.Text, Selection, TextChangeSource.Paste);
							Callback.OnTextChanging(Widget, tia);
							e.Cancel = tia.Cancel;
						};
					}
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		public virtual bool ReadOnly
		{
			get { return SwfTextBox.ReadOnly; }
			set
			{
				SwfTextBox.ReadOnly = value;
				SetPlaceholderText();
			}
		}

		public int MaxLength
		{
			get { return SwfTextBox.MaxLength; }
			set { SwfTextBox.MaxLength = value; }
		}

		static object PlaceholderText_Key = new object();

		public string PlaceholderText
		{
			get { return Widget.Properties.Get<string>(PlaceholderText_Key); }
			set
			{
				Widget.Properties.Set(PlaceholderText_Key, value, SetPlaceholderText);
			}
		}

		void SetPlaceholderText()
		{
			Win32.SendMessage(SwfTextBox.Handle, Win32.WM.EM_SETCUEBANNER, IntPtr.Zero, PlaceholderText);
		}

		public void SelectAll()
		{
			SwfTextBox.SelectAll();
		}

		static readonly Win32.WM[] intrinsicEvents = {
														 Win32.WM.LBUTTONDOWN, Win32.WM.LBUTTONUP, Win32.WM.LBUTTONDBLCLK,
														 Win32.WM.RBUTTONDOWN, Win32.WM.RBUTTONUP, Win32.WM.RBUTTONDBLCLK
													 };
		public override bool ShouldBubbleEvent(swf.Message msg)
		{
			return !intrinsicEvents.Contains((Win32.WM)msg.Msg) && base.ShouldBubbleEvent(msg);
		}

		public int CaretIndex
		{
			get { return SwfTextBox.SelectionStart; }
			set
			{
				SwfTextBox.SelectionStart = value;
				SwfTextBox.SelectionLength = 0;
				if (!Widget.Loaded)
					ShouldSelect = false;
			}
		}

		public Range<int> Selection
		{
			get { return new Range<int>(SwfTextBox.SelectionStart, SwfTextBox.SelectionStart + SwfTextBox.SelectionLength - 1); }
			set
			{
				SwfTextBox.SelectionStart = value.Start;
				SwfTextBox.SelectionLength = value.Length();
				if (!Widget.Loaded)
					ShouldSelect = false;
			}
		}

		public int GetCharacterIndex(PointF location)
		{
			// the edit control measures from its client area, which is inset by the border
			var offset = ClientOffset;
			return SwfTextBox.GetCharIndexFromPosition(new sd.Point((int)location.X - offset.Width, (int)location.Y - offset.Height));
		}

		// where the edit control's client area starts relative to the outer control, e.g. a stepper around it
		sd.Size ClientOffset
		{
			get
			{
				var controlOrigin = Control.Parent != null ? Control.Parent.PointToScreen(Control.Location) : Control.PointToScreen(sd.Point.Empty);
				var clientOrigin = SwfTextBox.PointToScreen(sd.Point.Empty);
				return new sd.Size(clientOrigin.X - controlOrigin.X, clientOrigin.Y - controlOrigin.Y);
			}
		}

		public PaddingF TextInset
		{
			get
			{
				var textBox = SwfTextBox;
				var border = textBox.BorderStyle == swf.BorderStyle.Fixed3D ? swf.SystemInformation.Border3DSize
					: textBox.BorderStyle == swf.BorderStyle.FixedSingle ? swf.SystemInformation.BorderSize
					: sd.Size.Empty;

				// creating the handle just to measure would have side effects, so estimate until it exists
				if (!textBox.IsHandleCreated)
					return new PaddingF(border.Width + 1, border.Height + 1, border.Width + 1, border.Height + 1);

				// the formatting rectangle is where the edit control lays out its text, in its client area
				var rect = new Win32.RECT();
				Win32.SendMessage(textBox.Handle, Win32.WM.EM_GETRECT, IntPtr.Zero, ref rect);

				var offset = ClientOffset;
				var left = offset.Width + rect.left;
				var top = offset.Height + rect.top;
				return new PaddingF(left, top, Control.Width - (left + rect.width), Control.Height - (top + rect.height));
			}
		}

		public override void SetScale(bool xscale, bool yscale)
		{
			base.SetScale(xscale, yscale);
			SetAutoSize();
		}

		protected override void SetAutoSize()
		{
			base.SetAutoSize();
			if (XScale && YScale)
				Control.AutoSize = true;
		}

		protected override void Initialize()
		{
			base.Initialize();
			Control.GotFocus += Control_GotFocus;
			Control.MouseUp += Control_MouseUp;
			Control.LostFocus += Control_LostFocus;
		}

		void Control_LostFocus(object sender, EventArgs e)
		{
			ShouldSelect = true;
		}

		void Control_MouseUp(object sender, swf.MouseEventArgs e)
		{
			if (ShouldSelect && AutoSelectMode == AutoSelectMode.Always && e.Button == swf.MouseButtons.Left && SwfTextBox.SelectionLength == 0)
			{
				ShouldSelect = false;
				SelectAll();
			}
		}

		void Control_GotFocus(object sender, EventArgs e)
		{
			if (ShouldSelect && Mouse.Buttons == MouseButtons.None
				&& (AutoSelectMode == AutoSelectMode.OnFocus || AutoSelectMode == AutoSelectMode.Always))
			{
				ShouldSelect = false;
				SelectAll();
			}
		}

		public override string Text
		{
			get { return base.Text; }
			set
			{
				var oldText = Text;
				var newText = value ?? string.Empty;
				if (newText != oldText)
				{
					var args = new TextChangingEventArgs(oldText, newText, TextChangeSource.Programmatic);
					Callback.OnTextChanging(Widget, args);
					if (args.Cancel)
						return;

					DisableTextChanged++;
					base.Text = value;
					DisableTextChanged--;
					if (AutoSelectMode == AutoSelectMode.Never)
						Selection = new Range<int>(newText.Length, newText.Length - 1);

					Callback.OnTextChanged(Widget, EventArgs.Empty);
				}
			}
		}

		static readonly object AutoSelectMode_Key = new object();
		public AutoSelectMode AutoSelectMode
		{
			get { return Widget.Properties.Get(AutoSelectMode_Key, AutoSelectMode.OnFocus); }
			set { Widget.Properties.Set(AutoSelectMode_Key, value, AutoSelectMode.OnFocus); }
		}

		static readonly object ShouldSelect_Key = new object();
		bool ShouldSelect
		{
			get { return Widget.Properties.Get(ShouldSelect_Key, true); }
			set { Widget.Properties.Set(ShouldSelect_Key, value, true); }
		}

		public bool AlwaysShowSelection
		{
			get => SwfTextBox.HideSelection == false;
			set => SwfTextBox.HideSelection = !value;
		}

	}
}
