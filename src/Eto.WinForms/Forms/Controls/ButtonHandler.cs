namespace Eto.WinForms.Forms.Controls
{
	public class ButtonHandler : ButtonHandler<ButtonHandler.EtoButton, Button, Button.ICallback>, Button.IHandler
	{

		// windows guidelines specify default height of 23
		public static Size DefaultMinimumSize = new Size(80, 25);

		protected override Size GetDefaultMinimumSize() => DefaultMinimumSize;

		public class EtoButton : swf.Button, INativePreferredSize
		{
			public ButtonHandler Handler { get; set; }

			public EtoButton()
			{
				AutoSizeMode = swf.AutoSizeMode.GrowAndShrink;
				TextImageRelation = swf.TextImageRelation.ImageBeforeText;
				AutoSize = true;
			}

			// report the handler's size, including the minimum size, to native containers such as the dialog's button bar
			public override sd.Size GetPreferredSize(sd.Size proposedSize)
			{
				if (Handler?.Widget == null)
					return GetNativePreferredSize(proposedSize);
				return this.LogicalToDeviceUnits(Handler.GetPreferredSize(this.DeviceUnitsToLogical(proposedSize), false));
			}

			sd.Size INativePreferredSize.GetNativePreferredSize(sd.Size proposedSize) => GetNativePreferredSize(proposedSize);

			sd.Size GetNativePreferredSize(sd.Size proposedSize)
			{
				var size = base.GetPreferredSize(sd.Size.Empty);

				if (AutoSize && Image != null)
				{
					if (!string.IsNullOrEmpty(Text))
						// fix bug where text will wrap if it has both an image and text
						size.Width += this.LogicalToDeviceUnits(3);
					else
						// fix bug with image and no text
						size.Height += this.LogicalToDeviceUnits(1);
				}
				if (Image != null)
				{
					// the image is already in device pixels
					var imgSize = Image.Size.ToEto() + this.LogicalToDeviceUnits(8);
					size.Width = Math.Max(size.Width, imgSize.Width);
					size.Height = Math.Max(size.Height, imgSize.Height);
				}

				return size;
			}
		}

		protected override EtoButton CreateControl() => new EtoButton { Handler = this };

	}

	public abstract class ButtonHandler<TControl, TWidget, TCallback> : WindowsControl<TControl, TWidget, TCallback>, Button.IHandler
		where TControl: swf.ButtonBase
		where TWidget: Button
		where TCallback: Button.ICallback
	{
		protected abstract Size GetDefaultMinimumSize();

		public override Size? GetDefaultSize(Size availableSize)
		{
			var size = Size.Max(MinimumSize, base.GetDefaultSize(availableSize) ?? Size.Empty);
			// WinForms doesn't know about an image we draw
			if (paintsImage)
				size = Size.Max(size, DeviceUnitsToLogical(nativeImage.Size + new sd.Size(ImageInset * 2, ImageInset * 2)));
			return size;
		}

		protected override void Initialize()
		{
			base.Initialize();
			Control.Click += Control_Click;
			Control.Paint += Control_Paint;
#if NET9_0_OR_GREATER
			Control.DpiChangedAfterParent += Control_DpiChangedAfterParent;
#endif
		}

#if NET9_0_OR_GREATER
		void Control_DpiChangedAfterParent(object sender, EventArgs e)
		{
			if (Image != null)
			{
				SetNativeImage();
				SetAlign();
			}
		}
#endif

		void Control_Click(object sender, EventArgs e)
		{
			Callback.OnClick(Widget, EventArgs.Empty);
		}

		public override string Text
		{
			get { return base.Text; }
			set
			{
				base.Text = value;
				SetAlign();
			}
		}

		static readonly object Image_Key = new object();

		public Image Image
		{
			get { return Widget.Properties.Get<Image>(Image_Key); }
			set
			{
				Widget.Properties.Set(Image_Key, value, () =>
				{
					SetNativeImage();
					SetAlign();
				});
			}
		}

		sd.Image nativeImage;
		sd.Image disabledImage;
		bool paintsImage;

		/// <summary>
		/// Gets the image as shown, in device pixels.
		/// </summary>
		protected sd.Image NativeImage => nativeImage;

		/// <summary>
		/// Gets whether WinForms draws the button, so the handler can draw the image itself when needed.
		/// </summary>
		protected virtual bool CanPaintImage => true;

		void SetNativeImage()
		{
			var image = Image;
			// an icon's size is logical and its frames can be any size, e.g. from WithSize(), so ask for the pixels to show
			nativeImage = image is Icon ? image.ToSD(LogicalToDeviceUnits(image.Size).ToEto()) : image.ToSD();
			disabledImage = null;
		}

		int ImageInset => LogicalToDeviceUnits(4);

		void SetAlign()
		{
			var relation = Control.TextImageRelation;
			// WinForms keeps the text against an image on the left or top, and doesn't centre the two together, so draw
			// the image ourselves and pad the text away from its side, which centres the text in the space that's left
			// an image on its own is centred, as on WPF, which WinForms does itself
			paintsImage = nativeImage != null && CanPaintImage && relation != swf.TextImageRelation.Overlay && !string.IsNullOrEmpty(Control.Text);
			Control.Image = paintsImage ? null : nativeImage;
			Control.ImageAlign = sd.ContentAlignment.MiddleCenter;
			Control.TextAlign = sd.ContentAlignment.MiddleCenter;
			if (paintsImage)
			{
				// next to the text this offsets the text by half the image, as the two are centred together
				var space = ImageNextToText ? ImageInset : ImageInset * 2;
				var width = nativeImage.Width + space;
				var height = nativeImage.Height + space;
				Control.Padding = relation switch
				{
					swf.TextImageRelation.ImageBeforeText => new swf.Padding(width, 0, 0, 0),
					swf.TextImageRelation.TextBeforeImage => new swf.Padding(0, 0, width, 0),
					swf.TextImageRelation.ImageAboveText => new swf.Padding(0, height, 0, 0),
					_ => new swf.Padding(0, 0, 0, height)
				};
			}
			else
				Control.Padding = swf.Padding.Empty;
			Control.Invalidate();
			InvalidateMeasure();
			OnImageLayoutChanged();
		}

		void Control_Paint(object sender, swf.PaintEventArgs e)
		{
			if (!paintsImage)
				return;
			var image = nativeImage;
			if (!Control.Enabled)
				image = disabledImage ??= swf.ToolStripRenderer.CreateDisabledImage(nativeImage);
			e.Graphics.DrawImage(image, new sd.Rectangle(GetImageLocation(image.Size), image.Size));
		}

		sd.Point GetImageLocation(sd.Size image)
		{
			var size = Control.ClientSize;
			var inset = ImageInset;
			var relation = Control.TextImageRelation;
			var centre = new sd.Point((size.Width - image.Width) / 2, (size.Height - image.Height) / 2);
			if (ImageNextToText)
			{
				// beside the text, which is centred in the button minus the padding
				var padding = Control.Padding;
				var text = swf.TextRenderer.MeasureText(Control.Text, Control.Font);
				var textCentre = new sd.Point((padding.Left + size.Width - padding.Right) / 2, (padding.Top + size.Height - padding.Bottom) / 2);
				return relation switch
				{
					swf.TextImageRelation.ImageBeforeText => new sd.Point(textCentre.X - text.Width / 2 - inset - image.Width, centre.Y),
					swf.TextImageRelation.TextBeforeImage => new sd.Point(textCentre.X + (text.Width + 1) / 2 + inset, centre.Y),
					swf.TextImageRelation.ImageAboveText => new sd.Point(centre.X, textCentre.Y - text.Height / 2 - inset - image.Height),
					_ => new sd.Point(centre.X, textCentre.Y + (text.Height + 1) / 2 + inset)
				};
			}
			return relation switch
			{
				swf.TextImageRelation.ImageBeforeText => new sd.Point(inset, centre.Y),
				swf.TextImageRelation.TextBeforeImage => new sd.Point(size.Width - inset - image.Width, centre.Y),
				swf.TextImageRelation.ImageAboveText => new sd.Point(centre.X, inset),
				_ => new sd.Point(centre.X, size.Height - inset - image.Height)
			};
		}

		/// <summary>
		/// Called when the image, its position or the text changes.
		/// </summary>
		protected virtual void OnImageLayoutChanged()
		{
		}

		public ButtonImagePosition ImagePosition
		{
			get { return Control.TextImageRelation.ToEto(); }
			set
			{
				Control.TextImageRelation = value.ToSD();
				SetAlign();
			}
		}

		static readonly object ImageNextToText_Key = new object();

		public bool ImageNextToText
		{
			get { return Widget.Properties.Get<bool>(ImageNextToText_Key); }
			set { Widget.Properties.Set(ImageNextToText_Key, value, SetAlign); }
		}

		static readonly object MinimumSize_Key = new object();

		public Size MinimumSize
		{
			get { return Widget.Properties.Get(MinimumSize_Key, GetDefaultMinimumSize); }
			set
			{
				if (MinimumSize != value)
				{
					Widget.Properties[MinimumSize_Key] = value;
					ClearCachedDefaultSize();
					SetMinimumSize(true);
				}
			}
		}

		static readonly Win32.WM[] intrinsicEvents = { Win32.WM.LBUTTONDOWN, Win32.WM.LBUTTONUP, Win32.WM.LBUTTONDBLCLK };
		public override bool ShouldBubbleEvent(swf.Message msg)
		{
			return !intrinsicEvents.Contains((Win32.WM)msg.Msg) && base.ShouldBubbleEvent(msg);
		}

		public bool UseMnemonic
		{
			get => Control.UseMnemonic;
			set => Control.UseMnemonic = value;
		}

		public bool AlwaysShowMnemonic
		{
			get => false;
			set { /* not supported */ }
		}
	}
}
