namespace Eto.WinForms.Forms.Controls
{
	public class LinkButtonHandler : WindowsControl<swf.LinkLabel, LinkButton, LinkButton.ICallback>, LinkButton.IHandler
	{
		public class EtoLink : swf.LinkLabel
		{
			public override sd.Font Font
			{
				get
				{
					return base.Font;
				}
				set
				{
					base.Font = value;
					ClearSize();
				}
			}

			public override string Text
			{
				get
				{
					return base.Text;
				}
				set
				{
					base.Text = value;
					ClearSize();
				}
			}
			void ClearSize()
			{
				measuredSize = measuredSizeMax = null;
			}

			swf.TextFormatFlags textFormat = swf.TextFormatFlags.WordBreak;

			// a LinkLabel always wraps its text, so this only changes how it is measured
			public WrapMode Wrap
			{
				get => textFormat.HasFlag(swf.TextFormatFlags.WordBreak) ? WrapMode.Word : WrapMode.None;
				set
				{
					textFormat = value == WrapMode.None ? swf.TextFormatFlags.SingleLine : swf.TextFormatFlags.WordBreak;
					ClearSize();
				}
			}
			sd.SizeF? measuredSize;
			sd.Size proposedSizeCache;
			sd.SizeF? measuredSizeMax;

			public override sd.Size GetPreferredSize(sd.Size proposedSize)
			{
				var bordersAndPadding = Margin.Size; // this.SizeFromClientSize (sd.Size.Empty);
				if( proposedSize.Width <= 1 )
					proposedSize.Width = int.MaxValue;

				if( proposedSize.Width == int.MaxValue )
				{
					if( measuredSizeMax == null && string.IsNullOrEmpty(Text) )
					{
						var emptySize = swf.TextRenderer.MeasureText(" ", Font, new sd.Size(proposedSize.Width, int.MaxValue), textFormat);
						measuredSizeMax = new sd.SizeF(0, emptySize.Height);
					}
					else if( measuredSizeMax == null )
					{
						proposedSize -= bordersAndPadding;
						proposedSize.Height = Math.Max(0, proposedSize.Height);
						measuredSizeMax = swf.TextRenderer.MeasureText(Text, Font, new sd.Size(proposedSize.Width, int.MaxValue), textFormat);
					}
					measuredSize = measuredSizeMax;
				}
				else if( measuredSize == null || proposedSizeCache != proposedSize )
				{
					proposedSizeCache = proposedSize;
					proposedSize -= bordersAndPadding;
					proposedSize.Height = Math.Max(0, proposedSize.Height);
					measuredSize = swf.TextRenderer.MeasureText(Text, Font, new sd.Size(proposedSize.Width, int.MaxValue), textFormat);
				}
				var size = measuredSize.Value;
				size += bordersAndPadding;
				if( size.Width < MinimumSize.Width )
					size.Width = MinimumSize.Width;
				if( size.Height < MinimumSize.Height )
					size.Height = MinimumSize.Height;
				return sd.Size.Ceiling(size);
			}
		}
		
		public LinkButtonHandler()
		{
			Control = new EtoLink
			{
				AutoSize = true
			};
		}

		public override Color TextColor
		{
			get { return Control.LinkColor.ToEto(); }
			set { Control.LinkColor = value.ToSD(); }
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case LinkButton.ClickEvent:
					// LinkClicked, unlike Click, is also raised for Enter and the accessibility default action
					Control.LinkClicked += (sender, e) => Callback.OnClick(Widget, EventArgs.Empty);
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		public Color DisabledTextColor
		{
			get { return Control.DisabledLinkColor.ToEto(); }
			set { Control.DisabledLinkColor = value.ToSD(); }
		}

		// TODO: a native LinkLabel lays its own text out, so this only affects its measured size -
		// see Eto.Forms.TextTrimming.
		public WrapMode Wrap
		{
			get => wrap;
			set
			{
				if (wrap == value)
					return;
				wrap = value;
				if (Control is EtoLink link)
					link.Wrap = value;
				InvalidateMeasure();
			}
		}
		WrapMode wrap = WrapMode.Word;

		TextTrimming trimming;

		public TextTrimming Trimming
		{
			get { return trimming; }
			set
			{
				if (trimming == value)
					return;
				trimming = value;
				// AutoEllipsis is all a LinkLabel offers, so a word ellipsis gets the character one.
				Control.AutoEllipsis = value != TextTrimming.None;
				Control.Invalidate();
			}
		}

		static readonly Win32.WM[] intrinsicEvents = { Win32.WM.LBUTTONDOWN, Win32.WM.LBUTTONUP, Win32.WM.LBUTTONDBLCLK };
		public override bool ShouldBubbleEvent(swf.Message msg)
		{
			return !intrinsicEvents.Contains((Win32.WM)msg.Msg) && base.ShouldBubbleEvent(msg);
		}
	}
}
