namespace Eto.WinForms.Forms.Controls
{
	public class NumericStepperHandler : WindowsControl<NumericStepperHandler.EtoNumericUpDown, NumericStepper, NumericStepper.ICallback>, NumericStepper.IHandler
	{
		public class EtoNumericUpDown : swf.NumericUpDown
		{
			public NumericStepperHandler Handler { get; set; }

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

			public override void UpButton()
			{
				if (ReadOnly)
					return;
				if (Handler?.NeedsFormat == true)
				{
					UserEdit = false;
				}

				base.UpButton();
			}

			public override void DownButton()
			{
				if (ReadOnly)
					return;
				if (Handler?.NeedsFormat == true)
				{
					UserEdit = false;
				}
				base.DownButton();
			}

			public void UpdateValue() => UpdateValue(true);
			public void UpdateText() => UpdateValue(false);

			string TrimNumericString(string text) => Regex.Replace(text, $"[ ]|({Regex.Escape(Handler.CultureInfo.NumberFormat.NumberGroupSeparator)})", "");

			bool NumberStringsMatch(string num1, string num2) => string.Compare(TrimNumericString(num1), TrimNumericString(num2), Handler.CultureInfo, CompareOptions.IgnoreCase) == 0;

			void UpdateValue(bool userEdit)
			{
				var h = Handler;
				if (h?.NeedsFormat == true)
				{
					if (userEdit)
					{
						// string to number
						var text = Text;
						if (h.HasFormatString)
							text = Regex.Replace(text, $@"(?!\d|{Regex.Escape(h.CultureInfo.NumberFormat.NumberDecimalSeparator)}|{Regex.Escape(h.CultureInfo.NumberFormat.NegativeSign)}).", ""); // strip any non-numeric value
						double result;
						if (double.TryParse(text, NumberStyles.Any, h.CultureInfo, out result))
						{
							if (h.HasFormatString && result > 0 && NumberStringsMatch((-result).ToString(h.ComputedFormatString, h.CultureInfo), Text))
								result = -result;

							// the typed text is used up, so a Value set later isn't parsed from it again
							UserEdit = false;
							Value = Math.Min(Maximum, Math.Max(Minimum, DoubleToDecimal(result)));

							ChangingText = true;
							Text = result.ToString(h.ComputedFormatString, h.CultureInfo);
							return;
						}

						// test to see if it matches the zero format which could be blank or some other text
						if (h.HasFormatString && NumberStringsMatch(0.0.ToString(h.ComputedFormatString, h.CultureInfo), Text))
						{
							result = 0;
							UserEdit = false;
							Value = Math.Min(Maximum, Math.Max(Minimum, DoubleToDecimal(result)));
							ChangingText = true;
							Text = result.ToString(h.ComputedFormatString, h.CultureInfo);
							return;
						}
					}
					else
					{
						// number to string
						var val = (double)Value;
						var format = h.ComputedFormatString;
						ChangingText = true;
						Text = val.ToString(format, h.CultureInfo);
						return;
					}
				}
				if (!userEdit && string.IsNullOrEmpty(Text))
				{
					ChangingText = true;
					Text = Value.ToString();
					return;
				}
				base.UpdateEditText();
			}

			protected override void UpdateEditText()
			{
				UpdateValue(UserEdit);
			}

			protected override void ValidateEditText()
			{
				if (Handler?.NeedsFormat == true)
					return;
				base.ValidateEditText();
			}

			protected override void OnTextBoxKeyPress(object source, swf.KeyPressEventArgs e)
			{
				if (Handler?.NeedsFormat == true)
					return;
				base.OnTextBoxKeyPress(source, e);
			}

			public override sd.Size GetPreferredSize(sd.Size proposedSize)
			{
				var size = Handler?.UserPreferredSize ?? new Eto.Drawing.Size(-1, -1);
				var basePreferredSize = base.GetPreferredSize(proposedSize);
				if (size.Width < 0)
					size.Width = basePreferredSize.Width;

				if (size.Height < 0)
				{
					size.Height = basePreferredSize.Height;
#if NET11_0_OR_GREATER
					if (EffectiveVisualStylesMode >= swf.VisualStylesMode.Net11)
						size.Height = ModernFieldFrame.GetTextBoxHeight(this, BorderStyle);
#endif
				}
				return size.ToSD();
			}
		}

		// the native width fits the largest decimal, which is far too wide
		public override Size? GetDefaultSize(Size availableSize) => new Size(100, base.GetDefaultSize(availableSize)?.Height ?? 23);

		public NumericStepperHandler()
		{
			Control = new EtoNumericUpDown
			{
				Handler = this,
				Maximum = DoubleToDecimal(double.MaxValue),
				Minimum = DoubleToDecimal(double.MinValue),
				Width = (int)(80 * Win32.SystemDpi)
			};
			Control.ValueChanged += Control_ValueChanged;
			Control.LostFocus += (sender, e) =>
			{
				// ensure value is always shown
				if (string.IsNullOrEmpty(Control.Text))
				{
					Control.Value = DoubleToDecimal(Math.Round(Math.Max(MinValue, Math.Min(MaxValue, 0)), DecimalPlaces));
					Control.UpdateText();
				}
			};
		}
		
		int valueChanging;
		double? lastValue;

		private void Control_ValueChanged(object sender, EventArgs e)
		{
			if (valueChanging > 0)
				return;
			valueChanging++;
			var val = Value;
			if (Wrap)
			{
				if (val < MinValue)
					Value = val = MaxValue;
				else if (val > MaxValue)
					Value = val = MinValue;
			}
			UpdateRequiredDigits();
			valueChanging--;
			if (val != lastValue)
			{
				lastValue = val;
				Callback.OnValueChanged(Widget, EventArgs.Empty);
			}
		}

		public override void OnUnLoad(EventArgs e)
		{
			base.OnUnLoad(e);
			LeakHelper.UnhookObject(Control);
		}

		public bool ReadOnly
		{
			get { return Control.ReadOnly; }
			set { Control.ReadOnly = value; }
		}

		public double Value
		{
			get { return HasFormatString ? (double)Control.Value : Math.Round((double)Control.Value, MaximumDecimalPlaces); }
			set
			{
				var val = Math.Max(MinValue, Math.Min(MaxValue, value));
				Control.Value = DoubleToDecimal(val);
			}
		}

		static readonly object MinValue_Key = new object();
		static readonly object MaxValue_Key = new object();

		public double MinValue
		{
			get => Widget.Properties.Get<double>(MinValue_Key, double.MinValue);
			set
			{
				if (Widget.Properties.TrySet(MinValue_Key, value, double.MinValue))
					SetMinMaxValues();
			}
		}

		public double MaxValue
		{
			get => Widget.Properties.Get<double>(MaxValue_Key, double.MaxValue);
			set
			{
				if (Widget.Properties.TrySet(MaxValue_Key, value, double.MaxValue))
					SetMinMaxValues();
			}
		}

		public double Increment
		{
			get { return (double)Control.Increment; }
			set
			{
				Control.Increment = DoubleToDecimal(value);
				SetMinMaxValues();
			}
		}

		static readonly object MaximumDecimalPlaces_Key = new object();

		public int MaximumDecimalPlaces
		{
			get { return Widget.Properties.Get<int>(MaximumDecimalPlaces_Key); }
			set
			{
				if (Widget.Properties.TrySet(MaximumDecimalPlaces_Key, value))
				{
					DecimalPlaces = Math.Min(DecimalPlaces, value);
					UpdateRequiredDigits();
				};
			}
		}

		static readonly object DecimalPlaces_Key = new object();

		public int DecimalPlaces
		{
			get { return Widget.Properties.Get<int>(DecimalPlaces_Key); }
			set
			{
				if (Widget.Properties.TrySet(DecimalPlaces_Key, value))
				{
					MaximumDecimalPlaces = Math.Max(value, MaximumDecimalPlaces);
					UpdateRequiredDigits();
				};
			}
		}

		static readonly object FormatString_Key = new object();

		public string FormatString
		{
			get { return Widget.Properties.Get<string>(FormatString_Key); }
			set
			{
				if (!string.IsNullOrEmpty(value))
					0.0.ToString(value, CultureInfo);
				Widget.Properties.Set(FormatString_Key, value, UpdateFormat);
			}
		}

		static readonly object ComputedFormatString_Key = new object();

		public string ComputedFormatString
		{
			get
			{
				var format = FormatString;
				if (!string.IsNullOrEmpty(format))
					return format;
				format = Widget.Properties.Get<string>(ComputedFormatString_Key);
				if (format == null)
				{
					format = "0.";
					if (DecimalPlaces > 0)
						format += new string('0', DecimalPlaces);
					if (MaximumDecimalPlaces > DecimalPlaces)
						format += new string('#', MaximumDecimalPlaces - DecimalPlaces);
					Widget.Properties.Set(ComputedFormatString_Key, format);
				}
				return format;
			}
		}

		bool NeedsFormat => HasFormatString || CultureInfo != CultureInfo.CurrentCulture;

		bool HasFormatString => !string.IsNullOrEmpty(FormatString);

		static readonly object CultureInfo_Key = new object();

		public CultureInfo CultureInfo
		{
			get { return Widget.Properties.Get<CultureInfo>(CultureInfo_Key, CultureInfo.CurrentCulture); }
			set
			{
				Widget.Properties.Set(CultureInfo_Key, value, UpdateFormat, CultureInfo.CurrentCulture);
			}
		}

		static readonly object Wrap_Key = new object();

		public bool Wrap
		{
			get => Widget.Properties.Get<bool>(Wrap_Key);
			set
			{
				if (Widget.Properties.TrySet(Wrap_Key, value))
					SetMinMaxValues();
			}
		}

		void EnsureWithinRange()
		{
			var val = Value;
			var newval = Math.Max(MinValue, Math.Min(MaxValue, val));
			if (val != newval)
				Control.Value = DoubleToDecimal(newval);
		}

		void SetMinMaxValues()
		{
			valueChanging++;
			var val = Value;
			var min = MinValue;
			var max = MaxValue;
			if (Wrap)
			{
				if (!double.IsNaN(min))
					min -= Increment;
				if (!double.IsNaN(max))
					max += Increment;
			}

			Control.Minimum = DoubleToDecimal(min);
			Control.Maximum = DoubleToDecimal(max);
			UpdateRequiredDigits();
			EnsureWithinRange();
			if (val != Value)
			{
				Callback.OnValueChanged(Widget, EventArgs.Empty);
			}
			valueChanging--;
		}
		
		static decimal DoubleToDecimal(double value)
		{
			if (double.IsNegativeInfinity(value) || value < (double)decimal.MinValue)
				return decimal.MinValue;
			if (double.IsPositiveInfinity(value) || value > (double)decimal.MaxValue)
				return decimal.MaxValue;
			// .NET 11 converts the exact binary value (0.1 becomes 0.1000000000000000055...), so go through the
			// shortest round-trip digits like earlier runtimes did, otherwise stepping and limits drift
			return decimal.Parse(value.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
		}

		void UpdateFormat()
		{
			Widget.Properties.Remove(ComputedFormatString_Key);
			Control.UpdateText();
		}

		int GetNumberOfDigits()
		{
			var str = ((double)Control.Value).ToString(CultureInfo.InvariantCulture);
			var idx = str.IndexOf(CultureInfo.InvariantCulture.NumberFormat.NumberDecimalSeparator);
			return idx > 0 ? str.Length - idx - 1 : 0;
		}

		void UpdateRequiredDigits()
		{
			Widget.Properties.Remove(ComputedFormatString_Key);
			Control.DecimalPlaces = Math.Max(Math.Min(GetNumberOfDigits(), MaximumDecimalPlaces), DecimalPlaces);
			Control.UpdateText();
		}

		public TextAlignment TextAlignment
		{
			get => Control.TextAlign.ToEto();
			set => Control.TextAlign = value.ToSWF();
		}
	}
}