using System.Runtime;
using swd = System.Windows.Documents;
namespace Eto.Wpf.Forms.Controls
{
	public class EtoWatermarkTextBox : Eto.Wpf.CustomControls.WatermarkTextBox, IEtoWpfControl
	{
		public IWpfFrameworkElement Handler { get; set; }

		protected override sw.Size MeasureOverride(sw.Size constraint)
		{
			return Handler?.MeasureOverride(constraint, base.MeasureOverride) ?? base.MeasureOverride(constraint);
		}
	}

	public class TextBoxHandler : TextBoxHandler<Eto.Wpf.CustomControls.WatermarkTextBox, TextBox, TextBox.ICallback>, TextBox.IHandler
	{
		internal static object CurrentText_Key = new object();
		internal static object CurrentSelection_Key = new object();
		internal static object DisableTextChanged_Key = new object();
		internal static object EnableNoGCRegion_Key = new object();

		/// <summary>
		/// Gets or sets the default value indicating to use GC.TryStartNoGCRegion() when setting TextBox.Text
		/// to avoid performance issues with WPF.
		/// See https://github.com/dotnet/wpf/issues/5887
		/// </summary>
		public static bool EnableNoGCRegionDefault = true;

		protected override swc.TextBox TextBox => Control;

		public TextBoxHandler()
		{
			Control = new EtoWatermarkTextBox { Handler = this, KeepWatermarkOnGotFocus = true };
		}

		public override string PlaceholderText
		{
			get { return Control.Watermark as string; }
			set { Control.Watermark = value; }
		}
	}

	public abstract class TextBoxHandler<TControl, TWidget, TCallback> : WpfControl<TControl, TWidget, TCallback>, TextBox.IHandler
		where TControl : swc.Control
		where TWidget : TextBox
		where TCallback : TextBox.ICallback
	{
		bool initialSelection;

		protected override sw.Size DefaultSize => new sw.Size(100, double.NaN);

		protected override bool PreventUserResize { get { return true; } }

		protected abstract swc.TextBox TextBox { get; }

		protected virtual swc.Control BorderControl => TextBox;

		public override bool ShowBorder
		{
			get { return BorderControl.ReadLocalValue(swc.Control.BorderThicknessProperty) == sw.DependencyProperty.UnsetValue; }
			set
			{
				if (value)
					BorderControl.ClearValue(swc.Control.BorderThicknessProperty);
				else
					BorderControl.BorderThickness = new sw.Thickness(0);
			}
		}

		/// <summary>
		/// Gets or sets a value indicating to use GC.TryStartNoGCRegion() when setting TextBox.Text
		/// to avoid performance issues with WPF.
		/// See https://github.com/dotnet/wpf/issues/5887
		/// </summary>
		/// <seealso cref="TextBoxHandler.EnableNoGCRegionDefault" />
		public bool EnableNoGCRegion
		{
			get => Widget.Properties.Get<bool?>(TextBoxHandler.EnableNoGCRegion_Key) ?? TextBoxHandler.EnableNoGCRegionDefault;
			set => Widget.Properties.Set(TextBoxHandler.EnableNoGCRegion_Key, value);
		}

		public TextAlignment TextAlignment
		{
			get { return TextBox.TextAlignment.ToEto(); }
			set
			{
				TextBox.TextAlignment = value.ToWpfTextAlignment();
				TextBox.HorizontalContentAlignment = value.ToWpf();
			}
		}

		public int GetCharacterIndex(PointF location) => TextBox.GetCharacterIndexFromPoint(location.ToWpf(), true);

		// WPF's text view keeps this much space either side of the text, inside the content host
		const double DefaultTextViewPadding = 2;

		public PaddingF TextInset
		{
			get
			{
				var textBox = TextBox;
				var host = textBox.Template?.FindName("PART_ContentHost", textBox) as sw.FrameworkElement;
				if (textBox.IsLoaded && host != null && host.IsArrangeValid && Control.IsArrangeValid)
				{
					// where the caret sits before the first character, ignoring any scrolling
					var caret = textBox.GetRectFromCharacterIndex(0);
					if (!caret.IsEmpty)
					{
						var start = textBox.TranslatePoint(new sw.Point(caret.X + textBox.HorizontalOffset, caret.Y + textBox.VerticalOffset), Control);
						var hostLeft = host.TranslatePoint(new sw.Point(0, 0), Control).X;
						var hostRight = hostLeft + host.ActualWidth;
						var inner = start.X - hostLeft;
						return new PaddingF(
							(float)start.X,
							(float)start.Y,
							(float)(Control.ActualWidth - hostRight + inner),
							(float)(Control.ActualHeight - start.Y - caret.Height)
						);
					}
				}

				// not laid out yet, so estimate from the border and padding
				var border = textBox.BorderThickness;
				var padding = textBox.Padding;
				return new PaddingF(
					(float)(border.Left + padding.Left + DefaultTextViewPadding),
					(float)(border.Top + padding.Top),
					(float)(border.Right + padding.Right + DefaultTextViewPadding),
					(float)(border.Bottom + padding.Bottom)
				);
			}
		}

		public TextBoxHandler()
		{
		}

		protected override void Initialize()
		{
			base.Initialize();
			TextBox.GotKeyboardFocus += Control_GotKeyboardFocus;
			TextBox.PreviewMouseLeftButtonDown += TextBox_PreviewMouseLeftButtonDown;
		}

		void TextBox_PreviewMouseLeftButtonDown(object sender, swi.MouseButtonEventArgs e)
		{
			if (AutoSelectMode == AutoSelectMode.Always && !TextBox.IsKeyboardFocusWithin)
			{
				TextBox.SelectAll();
				TextBox.Focus();
				e.Handled = true;
			}
		}

		void Control_GotKeyboardFocus(object sender, sw.Input.KeyboardFocusChangedEventArgs e)
		{
			if (initialSelection)
			{
				initialSelection = false;
				return;
			}
			if (AutoSelectMode == AutoSelectMode.OnFocus || AutoSelectMode == AutoSelectMode.Always)
				TextBox.SelectAll();
		}

		public override bool UseMousePreview { get { return true; } }

		public override bool UseKeyPreview { get { return true; } }

		static Func<char, bool> testIsNonWord = ch => char.IsWhiteSpace(ch) || char.IsPunctuation(ch);

		protected override bool SuppressKeyEvents => base.SuppressKeyEvents || DisableTextChanged > 0;

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case Eto.Forms.Control.KeyDownEvent:
				case Eto.Forms.Control.KeyUpEvent:
					base.AttachEvent(id);
					HandleEvent(Eto.Forms.TextBox.TextChangingEvent);
					break;
				case TextControl.TextChangedEvent:
					TextBox.TextChanged += TextBox_TextChanged;
					break;
				case Eto.Forms.TextBox.TextChangingEvent:
					bool didUpdate = false;

					swi.TextCompositionManager.AddPreviewTextInputStartHandler(TextBox, (sender, e) =>
					{
						// ensure we only fire TextChanging after any IME composition is completed
						DisableTextChanged++;
						didUpdate = false;
						// keep selection/text as they change during composition
						CurrentSelection = Selection;
						CurrentText = Text;
					});
					swi.TextCompositionManager.AddPreviewTextInputUpdateHandler(TextBox, (sender, e) =>
					{
						didUpdate = true;
					});
					swi.TextCompositionManager.AddPreviewTextInputHandler(TextBox, (sender, e) =>
					{
						// composition is finished, fire textchanging event unless it was cancelled
						DisableTextChanged--;
						if (!string.IsNullOrEmpty(e.Text) || Selection.Length() > 0)
						{
							var tia = new TextChangingEventArgs(e.Text, Selection, Text, didUpdate ? TextChangeSource.Composition : TextChangeSource.Keyboard);
							Callback.OnTextChanging(Widget, tia);
							e.Handled = tia.Cancel;
							if (didUpdate && tia.Cancel && CurrentText != null)
							{
								// restore last text value if the event was cancelled and the text wasn't changed manually.
								DisableTextChanged++;
								Text = CurrentText;
								DisableTextChanged--;
							}
						}

						CurrentText = null;
						CurrentSelection = null;
						didUpdate = false;
					});
					TextBox.AddHandler(swi.CommandManager.PreviewExecutedEvent, new swi.ExecutedRoutedEventHandler((sender, e) =>
					{
						var command = e.Command as swi.RoutedUICommand;
						if (command == null)
							return;
						if (command == swi.ApplicationCommands.Cut || command == swi.ApplicationCommands.Delete)
						{
							var text = TextBox.SelectedText;
							// ApplicationCommands.Delete is the app-level command (e.g. from a menu); origin can't be determined.
							// Keyboard Delete/Backspace routes through EditingCommands below and is reported as Keyboard.
							var source = command == swi.ApplicationCommands.Cut ? TextChangeSource.Cut : TextChangeSource.Unknown;
							var tia = new TextChangingEventArgs(string.Empty, Selection, source);
							Callback.OnTextChanging(Widget, tia);
							if (tia.Cancel)
							{
								if (command == swi.ApplicationCommands.Cut)
									Clipboard.Instance.Text = text;
								e.Handled = true;
							}
						}
						else if (command == swi.ApplicationCommands.Paste)
						{
							var text = Clipboard.Instance.Text;
							var tia = new TextChangingEventArgs(text, Selection, TextChangeSource.Paste);
							Callback.OnTextChanging(Widget, tia);
							e.Handled = tia.Cancel;
						}
						else if (command == swd.EditingCommands.Delete || command == swd.EditingCommands.Backspace)
						{
							var range = Selection;
							if (range.Length() == 0)
								range = new Range<int>(command == swd.EditingCommands.Delete ? range.Start : range.Start - 1);
							if (range.Start >= 0)
							{
								var tia = new TextChangingEventArgs(string.Empty, range, TextChangeSource.Keyboard);
								Callback.OnTextChanging(Widget, tia);
								e.Handled = tia.Cancel;
							}
						}
						else if (command == swd.EditingCommands.DeletePreviousWord)
						{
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
						else if (command == swd.EditingCommands.DeleteNextWord)
						{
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
						else if (command.OwnerType == typeof(swd.EditingCommands) && command.Name == "Space")
						{
							// space doesn't trigger TextInput (which you'd expect) as it can be interpreted through IME
							var text = " ";
							var tia = new TextChangingEventArgs(text, Selection, TextChangeSource.Keyboard);
							Callback.OnTextChanging(Widget, tia);
							e.Handled = tia.Cancel;
						}
					}));
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		private void TextBox_TextChanged(object sender, swc.TextChangedEventArgs e)
		{
			if (DisableTextChanged == 0)
				Callback.OnTextChanged(Widget, EventArgs.Empty);
		}

		public bool ReadOnly
		{
			get { return TextBox.IsReadOnly; }
			set { TextBox.IsReadOnly = value; }
		}

		public int MaxLength
		{
			get { return TextBox.MaxLength; }
			set { TextBox.MaxLength = value; }
		}

		string CurrentText
		{
			get => Widget.Properties.Get<string>(TextBoxHandler.CurrentText_Key);
			set => Widget.Properties.Set(TextBoxHandler.CurrentText_Key, value);
		}

		public string Text
		{
			get => CurrentText ?? TextBox.Text;
			set
			{
				// compare with what's shown, as Text returns the pre-composition text while an IME is composing
				var oldText = TextBox.Text;
				CurrentText = null;
				var newText = value ?? string.Empty;
				if (newText == oldText)
					return;

				var args = new TextChangingEventArgs(oldText, newText, TextChangeSource.Programmatic);
				Callback.OnTextChanging(Widget, args);
				if (args.Cancel)
					return;

				// Improve performance when setting text often
				// See https://github.com/dotnet/wpf/issues/5887#issuecomment-1604577981
				var endNoGCRegion = EnableNoGCRegion
					&& GCSettings.LatencyMode != GCLatencyMode.NoGCRegion;

				try
				{
					if (endNoGCRegion)
						endNoGCRegion &= GC.TryStartNoGCRegion(1000000); // is this magic number reasonable??
				}
				catch
				{
					// Ignore any exceptions, they can apparently still happen even though we check the LatencyMode above
					endNoGCRegion = false;
				}

				try
				{
					DisableTextChanged++;
					TextBox.Text = newText;
					DisableTextChanged--;
				}
				finally
				{
					if (endNoGCRegion && GCSettings.LatencyMode == GCLatencyMode.NoGCRegion)
						GC.EndNoGCRegion();
				}

				if (value != null && AutoSelectMode == AutoSelectMode.Never)
				{
					TextBox.BeginChange();
					TextBox.SelectionStart = value.Length;
					TextBox.SelectionLength = 0;
					TextBox.EndChange();
				}

				Callback.OnTextChanged(Widget, EventArgs.Empty);
			}
		}

		public abstract string PlaceholderText { get; set; }

		public int CaretIndex
		{
			get => CurrentSelection?.Start ?? TextBox.CaretIndex;
			set
			{
				CurrentSelection = null;
				TextBox.CaretIndex = value;
				if (!HasFocus)
					initialSelection = true;
			}
		}

		public void SelectAll()
		{
			TextBox.SelectAll();
			if (!HasFocus)
			{
				initialSelection = true;
				if (AlwaysShowSelection)
					RefreshSelectionHighlight();
			}
		}

		int DisableTextChanged
		{
			get => Widget.Properties.Get<int>(TextBoxHandler.DisableTextChanged_Key);
			set => Widget.Properties.Set(TextBoxHandler.DisableTextChanged_Key, value);
		}

		Range<int>? CurrentSelection
		{
			get => Widget.Properties.Get<Range<int>?>(TextBoxHandler.CurrentSelection_Key);
			set => Widget.Properties.Set(TextBoxHandler.CurrentSelection_Key, value);
		}

		public Range<int> Selection
		{
			get => CurrentSelection ?? new Range<int>(TextBox.SelectionStart, TextBox.SelectionStart + TextBox.SelectionLength - 1);
			set
			{
				CurrentSelection = null;
				TextBox.BeginChange();
				TextBox.SelectionStart = value.Start;
				TextBox.SelectionLength = value.Length();
				TextBox.EndChange();
				if (!HasFocus)
				{
					initialSelection = true;
					if (AlwaysShowSelection)
						RefreshSelectionHighlight();
				}
			}
		}

		public AutoSelectMode AutoSelectMode { get; set; }
		public bool AlwaysShowSelection
		{
			get => TextBox.IsInactiveSelectionHighlightEnabled;
			set
			{
				TextBox.IsInactiveSelectionHighlightEnabled = value;
				RefreshSelectionHighlight();
			}
		}

		private void RefreshSelectionHighlight()
		{
			// Super hack: Refresh the highlight, WPF only does this when has focus or loses focus.
			// it does not reflect changes to the selection when it is not focused.
			if (!TextBox.IsLoaded || HasFocus || string.IsNullOrEmpty(Text))
				return;

			// got this by poking at various methods
			var textEditor = TextBox.GetType().GetProperty("TextEditor", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(TextBox);
			if (textEditor == null)
				return;

			var selection = textEditor.GetType().GetProperty("Selection", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(textEditor);
			if (selection == null)
				return;

			// update the caret and selection highlight state
			var updateMethod = selection.GetType().GetMethod("System.Windows.Documents.ITextSelection.UpdateCaretAndHighlight", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
			updateMethod?.Invoke(selection, null);


			// ensure TextView is valid and renders its own selection
			var textView = selection.GetType().GetProperty("System.Windows.Documents.ITextSelection.TextView", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy)?.GetValue(selection);
			if (textView == null)
				return;

			var isValid = textView.GetType().GetProperty("System.Windows.Documents.ITextView.IsValid", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy)?.GetValue(textView);
			if (!Equals(isValid, true))
				return;

			var rendersOwnSelection = textView.GetType().GetProperty("System.Windows.Documents.ITextView.RendersOwnSelection", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy)?.GetValue(textView);
			if (!Equals(rendersOwnSelection, false))
				return;

			var caretElement = selection.GetType().GetProperty("CaretElement", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(selection);
			if (caretElement == null)
				return;

			// update the caret element adorner so that it shows the new selection
			var updateSelectionMethod = caretElement.GetType().GetMethod("UpdateSelection", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
			updateSelectionMethod?.Invoke(caretElement, null);
		}

		protected override swc.ContextMenu GetDefaultContextMenu() => TextAreaHandler.CreateDefaultContextMenu();

		public override Color TextColor
		{
			get => base.TextColor;
			set
			{
				base.TextColor = value;
				TextBox.CaretBrush = value.ToWpfBrush(TextBox.CaretBrush);
			}
		}
	}
}
