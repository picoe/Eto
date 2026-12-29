namespace Eto.WinForms.Forms.Controls
{
	public class DropDownHandler : DropDownHandler<EtoComboBox, DropDown, DropDown.ICallback>, DropDown.IHandler
	{

	}
	class EtoComboBoxItem
	{
		DropDown DropDown { get; set; }
		public object Value { get; set; }
		public Image Image => DropDown.ItemImageBinding?.GetValue(Value);

		public override string ToString() => DropDown.ItemTextBinding?.GetValue(Value) ?? string.Empty;

		public EtoComboBoxItem(DropDown dropDown, object value)
		{
			DropDown = dropDown;
			Value = value;
		}
	}

	public class EtoComboBox : swf.ComboBox
	{
		sd.Size? cachedSize;
		public void ResetSize()
		{
			cachedSize = null;
		}

		public sd.Size MinSize { get; set; }

		/*
		protected override void OnMeasureItem(swf.MeasureItemEventArgs e)
		{
			base.OnMeasureItem(e);
			using (var g = CreateGraphics())
			{
				//foreach (object item in Items)
				{
					var font = Font;
					var text = GetItemText(e.Index);
					var itemSize = swf.TextRenderer.MeasureText(g, text, font);
					e.ItemWidth = (int)itemSize.Width;
					e.ItemHeight = (int)itemSize.Height;
				}
			}
		}*/

		public override sd.Size GetPreferredSize(sd.Size proposedSize)
		{
			if (cachedSize == null)
			{
				var size = new sd.Size(16, 20);
				var font = Font;
				foreach (object item in Items)
				{
					var text = GetItemText(item);
					var itemSize = this.DeviceUnitsToLogical(swf.TextRenderer.MeasureText(text, font));
					var image = (item as EtoComboBoxItem)?.Image;
					if (image != null)
						itemSize.Width += 18;
					size.Width = Math.Max(size.Width, (int) itemSize.Width);
					size.Height = Math.Max(size.Height, (int) itemSize.Height);
				}
				// for drop down glyph and border
				if (DrawMode == swf.DrawMode.OwnerDrawFixed)
					size.Width += 4;
				size.Width += 18;
				size.Height += 4;
				size = this.LogicalToDeviceUnits(size);
#if NET11_0_OR_GREATER
				if (UsesModernRenderer)
					size.Height = ModernFieldFrame.GetTextBoxHeight(this, swf.BorderStyle.Fixed3D);
#endif
				size.Width = Math.Max(size.Width, MinSize.Width);
				size.Height = Math.Max(size.Height, MinSize.Height);
				cachedSize = size;
			}
			return cachedSize.Value;
		}

		sd.Color? backColor;
		public new sd.Color BackColor
		{
			get { return backColor ?? base.BackColor; }
			set
			{
				backColor = value;
				DrawMode = swf.DrawMode.OwnerDrawFixed;
				Invalidate();
			}
		}

		public event EventHandler<DropDownFormatEventArgs> FormatItem;


		protected override void OnDrawItem(swf.DrawItemEventArgs e)
		{
			if (e.State.HasFlag(swf.DrawItemState.ComboBoxEdit))
			{
				var bounds = e.Bounds;
				// the modern frame is drawn right up to the item, so don't paint over it
				if (!UsesModernRenderer)
					bounds.Inflate(2, 2);
				// only show the background color for the drop down, not for each item
				var background = BackColor;
#if NET11_0_OR_GREATER
				// match the button-like frame drawn around it
				if (UsesButtonFrame)
					background = ButtonFrameBackColor;
#endif
				using (var brush = new sd.SolidBrush(background))
					e.Graphics.FillRectangle(brush, bounds);
			}
			else
			{
				e.DrawBackground();
			}

			if (e.Index >= 0)
			{
				var item = Items[e.Index];
				var bounds = e.Bounds;
				var etoitem = item as EtoComboBoxItem;
				var image = etoitem?.Image;

				// the image is at the leading edge
				var rightToLeft = RightToLeft == swf.RightToLeft.Yes;
				if (image != null)
				{
					e.Graphics.DrawImage(image.ToSD(new Size(16, 16)), rightToLeft ? bounds.Right - 16 : bounds.X, bounds.Y + Math.Max(0, (bounds.Height - 16) / 2), 16, 16);
					if (!rightToLeft)
						bounds.X += 18;
					bounds.Width -= 18;
				}

				string text = item?.ToString();

				var font = Font;
				if (FormatItem != null)
				{
					var args = new DropDownFormatEventArgs(etoitem.Value, e.Index, font.ToEto());
					FormatItem.Invoke(this, args);
					font = args.Font.ToSD();
				}

				// Determine the forecolor based on whether or not the item is selected    
				// centred, as the modern renderer's taller items leave room above and below
				var foreColor = ForeColor;
#if NET11_0_OR_GREATER
				// greyed out like a disabled button's text
				if (UsesButtonFrame && !Enabled && e.State.HasFlag(swf.DrawItemState.ComboBoxEdit))
					foreColor = sd.SystemColors.GrayText;
#endif
				var textFormat = rightToLeft ? swf.TextFormatFlags.Right | swf.TextFormatFlags.RightToLeft : swf.TextFormatFlags.Left;
				swf.TextRenderer.DrawText(e.Graphics, text, font, bounds, foreColor, textFormat | swf.TextFormatFlags.VerticalCenter);
			}

			// the modern frame shows focus itself
			if (!UsesModernRenderer)
				e.DrawFocusRectangle();
		}

		string oldText;
		int oldIndex;

		protected override void OnTextChanged(EventArgs e)
		{
			base.OnTextChanged(e);
			if (SelectedIndex == -1 && oldIndex != -1 && oldText != Text)
			{
				OnSelectedIndexChanged(e);
			}
		}

		protected override void OnSelectedIndexChanged(EventArgs e)
		{
			base.OnSelectedIndexChanged(e);
			oldText = Text;
			oldIndex = SelectedIndex;
		}

		bool showBorder = true;
		public bool ShowBorder
		{
			get { return showBorder; }
			set
			{
				SetStyle(swf.ControlStyles.UserPaint, !value);
				showBorder = value;
			}
		}

		protected override void OnPaint(swf.PaintEventArgs e)
		{
			base.OnPaint(e);
		}

#if NET11_0_OR_GREATER
		bool UsesModernRenderer => EffectiveVisualStylesMode >= swf.VisualStylesMode.Net11;

		bool modernHovered;
		bool modernButtonHovered;

		bool UsesButtonFrame => UsesModernRenderer && showBorder && DropDownStyle == swf.ComboBoxStyle.DropDownList;

		// a background set on the control still wins
		sd.Color ButtonFrameBackColor => backColor ?? ModernFieldFrame.GetButtonBackColor(this, Enabled && (modernHovered || DroppedDown));

		protected override void WndProc(ref swf.Message m)
		{
			base.WndProc(ref m);
			// the modern renderer outlines combo boxes all round, so redraw the frame and drop button like a text box's
			if (m.Msg == (int)Win32.WM.PAINT && UsesModernRenderer && showBorder && ModernFieldFrame.CanPaint(this))
				PaintModernFrame();
		}

		void PaintModernFrame()
		{
			var info = new Win32.COMBOBOXINFO { cbSize = Marshal.SizeOf<Win32.COMBOBOXINFO>() };
			if (!Win32.GetComboBoxInfo(Handle, ref info))
				return;
			var item = info.rcItem.ToSD();
			var button = info.rcButton.ToSD();
			using (var g = CreateGraphics())
			using (var region = new sd.Region(ClientRectangle))
			{
				// keep the text the combo box drew and redraw everything around it, including the edge it leaves around the item
				item.Inflate(-1, -1);
				region.Exclude(item);
				g.Clip = region;
				// keep the button clear of the frame on the right, and centre the chevron in its tint
				var inset = LogicalToDeviceUnits(3);
				var buttonArea = new sd.RectangleF(button.X, button.Y + inset, button.Width - inset, button.Height - inset * 2);
				if (UsesButtonFrame)
				{
					// a drop down list can't be typed into, so it looks like a button and shows focus with a ring, as in WinUI
					ModernFieldFrame.PaintButtonFrame(g, this, ButtonFrameBackColor);
					ModernFieldFrame.PaintChevron(g, this, buttonArea, false);
					if (Enabled && ContainsFocus && ShowFocusCues && !DroppedDown)
						ModernFieldFrame.PaintFocusRing(g, this);
				}
				else
				{
					ModernFieldFrame.PaintBackground(g, this);
					var pressed = DroppedDown;
					if (Enabled && (pressed || modernButtonHovered))
						ModernFieldFrame.PaintButtonTint(g, this, buttonArea, pressed);
					ModernFieldFrame.PaintChevron(g, this, buttonArea, false);
					ModernFieldFrame.PaintBorder(g, this, modernHovered, ContainsFocus);
				}
			}
		}

		protected override void OnChangeUICues(swf.UICuesEventArgs e)
		{
			base.OnChangeUICues(e);
			if (UsesModernRenderer && e.ChangeFocus)
				Invalidate();
		}

		void UpdateModernHover()
		{
			if (!UsesModernRenderer || !IsHandleCreated)
				return;
			var mouse = PointToClient(MousePosition);
			var hovered = ClientRectangle.Contains(mouse);
			var buttonHovered = hovered;
			if (hovered && DropDownStyle != swf.ComboBoxStyle.DropDownList)
			{
				// only the button opens an editable combo box, so only it reacts
				var info = new Win32.COMBOBOXINFO { cbSize = Marshal.SizeOf<Win32.COMBOBOXINFO>() };
				buttonHovered = Win32.GetComboBoxInfo(Handle, ref info) && info.rcButton.ToSD().Contains(mouse);
			}
			if (hovered != modernHovered || buttonHovered != modernButtonHovered)
			{
				modernHovered = hovered;
				modernButtonHovered = buttonHovered;
				Invalidate();
			}
		}

		protected override void OnMouseEnter(EventArgs e)
		{
			base.OnMouseEnter(e);
			UpdateModernHover();
		}

		protected override void OnMouseMove(swf.MouseEventArgs e)
		{
			base.OnMouseMove(e);
			UpdateModernHover();
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			base.OnMouseLeave(e);
			UpdateModernHover();
		}

		protected override void OnEnter(EventArgs e)
		{
			base.OnEnter(e);
			if (UsesModernRenderer)
				Invalidate();
		}

		protected override void OnLeave(EventArgs e)
		{
			base.OnLeave(e);
			if (UsesModernRenderer)
				Invalidate();
		}

		protected override void OnDropDown(EventArgs e)
		{
			base.OnDropDown(e);
			if (UsesModernRenderer)
				Invalidate();
		}

		protected override void OnDropDownClosed(EventArgs e)
		{
			base.OnDropDownClosed(e);
			if (UsesModernRenderer)
				Invalidate();
		}

		protected override void OnHandleCreated(EventArgs e)
		{
			base.OnHandleCreated(e);
			UpdateModernHeight();
		}

		protected override void OnFontChanged(EventArgs e)
		{
			base.OnFontChanged(e);
			UpdateModernHeight();
		}

		// the native height follows the item height, so size items to give the height of a text box
		void UpdateModernHeight()
		{
			if (!UsesModernRenderer || DrawMode != swf.DrawMode.OwnerDrawFixed || !IsHandleCreated)
				return;
			var itemHeight = ModernFieldFrame.GetTextBoxHeight(this, swf.BorderStyle.Fixed3D) - (Height - ItemHeight);
			if (itemHeight > 0 && itemHeight != ItemHeight)
				ItemHeight = itemHeight;
		}
#else
		bool UsesModernRenderer => false;
#endif
	}

	public class DropDownHandler<TControl, TWidget, TCallback> : WindowsControl<TControl, TWidget, TCallback>, DropDown.IHandler
		where TControl: EtoComboBox
		where TWidget: DropDown
		where TCallback: DropDown.ICallback
	{
		IIndirectBinding<string> _itemTextBinding;
		CollectionHandler _collection;

		public bool ShowBorder
		{
			get { return true; }
			set
			{
			}
		}

		public DropDownHandler()
		{
			Control = (TControl)new EtoComboBox
			{
				DropDownStyle = swf.ComboBoxStyle.DropDownList,
				DrawMode = swf.DrawMode.OwnerDrawFixed,
				AutoSize = true,
				Size = new sd.Size(20, 0)
			};
			int lastSelected = -1;
			Control.SelectedIndexChanged += (sender, e) =>
			{
				if (SelectedIndex != lastSelected)
				{
					Callback.OnSelectedIndexChanged(Widget, EventArgs.Empty);
					lastSelected = SelectedIndex;
				}
			};
		}

		public override Size GetPreferredSize(Size availableSize, bool useCache)
		{
			if (Control.AutoSize)
				return Control.DeviceUnitsToLogical(Control.GetPreferredSize(sd.Size.Empty));
			return base.GetPreferredSize(availableSize, useCache);
		}

		public int SelectedIndex
		{
			get { return Control.SelectedIndex; }
			// out of range (e.g. bound before its items are) means no selection, as on other platforms, instead of throwing
			set { Control.SelectedIndex = value >= 0 && value < Control.Items.Count ? value : -1; }
		}

		class CollectionHandler : EnumerableChangedHandler<object>
		{
			public DropDownHandler<TControl, TWidget, TCallback> Handler { get; set; }

			public override void AddRange(IEnumerable<object> items)
			{
				var widget = Handler.Widget;
				Handler.Control.Items.AddRange(items.Select(r => (object)new EtoComboBoxItem(widget, r)).ToArray());
				Handler.UpdateSizes();
			}

			public override void AddItem(object item)
			{
				Handler.Control.Items.Add(new EtoComboBoxItem(Handler.Widget, item));
				Handler.UpdateSizes();
			}

			public override void InsertItem(int index, object item)
			{
				Handler.Control.Items.Insert(index, new EtoComboBoxItem(Handler.Widget, item));
				Handler.UpdateSizes();
			}

			public override void RemoveItem(int index)
			{
				Handler.Control.Items.RemoveAt(index);
				Handler.UpdateSizes();
			}

			public override void RemoveAllItems()
			{
				Handler.Control.Items.Clear();
				Handler.UpdateSizes();
			}
		}

		protected virtual void UpdateSizes()
		{
			Control.ResetSize();
			SetMinimumSize(true);
		}

		public IEnumerable<object> DataStore
		{
			get { return _collection != null ? _collection.Collection : null; }
			set
			{
				var selected = Widget.SelectedValue;
				_collection?.Unregister();
				_collection = new CollectionHandler { Handler = this };
				_collection.Register(value);
				if (!ReferenceEquals(selected, null))
				{
					var newSelectedIndex = _collection.IndexOf(selected);
					SelectedIndex = newSelectedIndex;
					if (newSelectedIndex == -1)
						Callback.OnSelectedIndexChanged(Widget, EventArgs.Empty);
				}
			}
		}

		public IIndirectBinding<string> ItemTextBinding
		{
			get => _itemTextBinding;
			set
			{
				_itemTextBinding = value;
				if (Widget.Loaded)
				{
					Control.Refresh();
					UpdateSizes();
				}
			}

		}
		public IIndirectBinding<string> ItemKeyBinding { get; set; }

		static readonly Win32.WM[] intrinsicEvents = { Win32.WM.LBUTTONDOWN, Win32.WM.LBUTTONUP, Win32.WM.LBUTTONDBLCLK };
		public override bool ShouldBubbleEvent(swf.Message msg)
		{
			return !intrinsicEvents.Contains((Win32.WM)msg.Msg) && base.ShouldBubbleEvent(msg);
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case DropDown.DropDownClosedEvent:
					Control.DropDownClosed += (sender, e) => Callback.OnDropDownClosed(Widget, EventArgs.Empty);
					break;
				case DropDown.DropDownOpeningEvent:
					Control.DropDown += (sender, e) => Callback.OnDropDownOpening(Widget, EventArgs.Empty);
					break;
				case DropDown.FormatItemEvent:
					Control.FormatItem += (sender, e) => Callback.OnFormatItem(Widget, e);
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}
	}
}
