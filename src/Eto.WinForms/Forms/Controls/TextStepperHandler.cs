namespace Eto.WinForms.Forms.Controls
{
	public class TextStepperHandler : TextBoxHandler<TextStepperHandler.EtoUpDown, TextStepper, TextStepper.ICallback>, TextStepper.IHandler
	{
		public class EtoUpDown : swf.UpDownBase
		{
			public event EventHandler DownButtonClicked;
			public event EventHandler UpButtonClicked;

#if NET
			static FieldInfo DefaultButtonsWidthField = typeof(swf.UpDownBase).GetField("_defaultButtonsWidth", BindingFlags.Static | BindingFlags.NonPublic);
			static FieldInfo TextBoxField = typeof(swf.UpDownBase).GetField("_upDownEdit", BindingFlags.Instance | BindingFlags.NonPublic);
			static FieldInfo UpDownButtonsField = typeof(swf.UpDownBase).GetField("_upDownButtons", BindingFlags.Instance | BindingFlags.NonPublic);
#else
			static FieldInfo DefaultButtonsWidthField = typeof(swf.UpDownBase).GetField("defaultButtonsWidth", BindingFlags.Static | BindingFlags.NonPublic);
			static FieldInfo TextBoxField = typeof(swf.UpDownBase).GetField("upDownEdit", BindingFlags.Instance | BindingFlags.NonPublic);
			static FieldInfo UpDownButtonsField = typeof(swf.UpDownBase).GetField("upDownButtons", BindingFlags.Instance | BindingFlags.NonPublic);
#endif


			public swf.TextBox TextBox => TextBoxField?.GetValue(this) as swf.TextBox;

			public swf.Control UpDownButtons => UpDownButtonsField?.GetValue(this) as swf.Control;

			static int DefaultButtonsWidth
			{
				get { return (int?)DefaultButtonsWidthField?.GetValue(null) ?? 0; }
				set { DefaultButtonsWidthField?.SetValue(null, value); }
			}

			public EtoUpDown()
			{
				TextBox.MaxLength = 0;
			}

			public override void DownButton()
			{
				DownButtonClicked?.Invoke(this, EventArgs.Empty);
			}

			public override void UpButton()
			{
				UpButtonClicked?.Invoke(this, EventArgs.Empty);
			}

			protected override void UpdateEditText()
			{
			}

#if NET11_0_OR_GREATER
			ModernFieldState modernState;
			bool modernButtons;

			protected override void SetBoundsCore(int x, int y, int width, int height, swf.BoundsSpecified specified)
			{
				// the modern renderer sizes up-downs by its own rule, so take the height a text box would have instead
				if (EffectiveVisualStylesMode >= swf.VisualStylesMode.Net11)
					height = ModernFieldFrame.GetTextBoxHeight(this, BorderStyle);
				base.SetBoundsCore(x, y, width, height, specified);
			}

			protected override void OnHandleCreated(EventArgs e)
			{
				base.OnHandleCreated(e);
				if (!modernButtons && EffectiveVisualStylesMode >= swf.VisualStylesMode.Net11)
				{
					modernButtons = true;
					ModernSpinButtons.Attach(this);
				}
			}

			protected override void OnPaint(swf.PaintEventArgs e)
			{
				// the modern renderer outlines up-downs more heavily than text boxes, so match the text box instead
				if (EffectiveVisualStylesMode >= swf.VisualStylesMode.Net11 && BorderStyle == swf.BorderStyle.Fixed3D && ModernFieldFrame.CanPaint(this))
				{
					modernState ??= new ModernFieldState(this);
					modernState.Paint(e.Graphics);
					return;
				}
				base.OnPaint(e);
			}
#endif

			public override sd.Size GetPreferredSize(sd.Size proposedSize)
			{
				// fix preferred size from being different from actual size, which causes the control
				// to grow/shrink each time it has a layout.. not sure why this fixes it, but oh well!
				return SizeFromClientSize(ClientSize) + Padding.Size;
			}

			protected override void OnLayout(swf.LayoutEventArgs e)
			{
				if (UpDownButtons != null && !UpDownButtons.Visible)
				{
					var oldVal = DefaultButtonsWidth;
					DefaultButtonsWidth = 0;
					base.OnLayout(e);
					DefaultButtonsWidth = oldVal;
					return;
				}
				base.OnLayout(e);
			}
		}

		public override EtoTextBox EtoTextBox => null;

		public override swf.TextBox SwfTextBox => Control.TextBox;

		public TextStepperHandler()
		{
			Control = new EtoUpDown();
		}

		public StepperValidDirections ValidDirection { get; set; } = StepperValidDirections.Both;

		public override bool ReadOnly
		{
			get { return Control.ReadOnly; }
			set { Control.ReadOnly = value; }
		}

		public override bool ShowBorder
		{
			get { return Control.BorderStyle != swf.BorderStyle.None; }
			set
			{
				Control.BorderStyle = value ? swf.BorderStyle.Fixed3D : swf.BorderStyle.None;
				Control.PerformLayout();
			}
		}

		public bool ShowStepper
		{
			get { return Control.UpDownButtons.Visible; }
			set
			{
				Control.UpDownButtons.Visible = value;
				Control.PerformLayout();
			}
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case TextStepper.StepEvent:
					Control.DownButtonClicked += (sender, e) =>
					{
						if (ValidDirection.HasFlag(StepperValidDirections.Down))
							Callback.OnStep(Widget, new StepperEventArgs(StepperDirection.Down));
					};
					Control.UpButtonClicked += (sender, e) =>
					{
						if (ValidDirection.HasFlag(StepperValidDirections.Up))
							Callback.OnStep(Widget, new StepperEventArgs(StepperDirection.Up));
					};
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}
	}
}
