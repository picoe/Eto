namespace Eto.WinForms.Forms.Controls
{
	public class ToggleButtonHandler : ButtonHandler<ToggleButtonHandler.EtoButton, ToggleButton, ToggleButton.ICallback>, ToggleButton.IHandler
	{
		protected override Size GetDefaultMinimumSize() => new Size(23, 23);

		public class EtoButton : swf.CheckBox
		{
			public EtoButton()
			{
				Appearance = swf.Appearance.Button;
				TextImageRelation = swf.TextImageRelation.ImageBeforeText;
				// centred like a Button's, as a CheckBox's text defaults to the left
				TextAlign = sd.ContentAlignment.MiddleCenter;
				AutoSize = true;
			}

			swf.ImageList nativeImages;
			sd.Image nativeImagesSource;

			internal bool ImageNextToText { get; set; }

			// dark mode leaves a push-like CheckBox for Windows to draw, which ignores Image, so give Windows the image itself
			internal bool UsesNativeImage =>
#if NET9_0_OR_GREATER
				swf.Application.IsDarkModeEnabled && FlatStyle == swf.FlatStyle.Standard && Appearance == swf.Appearance.Button;
#else
				false;
#endif

			internal void UpdateNativeImage()
			{
				if (!IsHandleCreated)
					return;
				var image = UsesNativeImage ? Image : null;
				// image lists can't hold anything larger
				if (image != null && (image.Width > 256 || image.Height > 256))
					image = null;
				if (image == null && nativeImages == null)
					return;

				var oldImages = nativeImages;
				if (ReferenceEquals(image, nativeImagesSource))
					oldImages = null;
				else
				{
					nativeImages = null;
					nativeImagesSource = image;
				}
				var info = new Win32.BUTTON_IMAGELIST();
				if (image != null)
				{
					if (nativeImages == null)
					{
						// one image per button state: normal, hot, pressed, disabled, default and stylus hot
						nativeImages = new swf.ImageList { ColorDepth = swf.ColorDepth.Depth32Bit, ImageSize = image.Size };
						var disabledImage = swf.ToolStripRenderer.CreateDisabledImage(image);
						nativeImages.Images.AddRange(new[] { image, image, image, disabledImage, image, image });
					}
					info.himl = nativeImages.Handle;
					// placed as the owner drawn button places it in light mode
					info.uAlign = TextImageRelation switch
					{
						_ when string.IsNullOrEmpty(Text) => Win32.BUTTON_IMAGELIST_ALIGN.CENTER,
						swf.TextImageRelation.ImageBeforeText => Win32.BUTTON_IMAGELIST_ALIGN.LEFT,
						swf.TextImageRelation.TextBeforeImage => Win32.BUTTON_IMAGELIST_ALIGN.RIGHT,
						swf.TextImageRelation.ImageAboveText => Win32.BUTTON_IMAGELIST_ALIGN.TOP,
						swf.TextImageRelation.TextAboveImage => Win32.BUTTON_IMAGELIST_ALIGN.BOTTOM,
						_ => Win32.BUTTON_IMAGELIST_ALIGN.CENTER
					};
					info.margin = GetImageMargin(image.Size, info.uAlign);
				}
				Win32.SendMessage(Handle, Win32.WM.BCM_SETIMAGELIST, IntPtr.Zero, ref info);
				oldImages?.Dispose();
			}

			Win32.RECT GetImageMargin(sd.Size image, Win32.BUTTON_IMAGELIST_ALIGN align)
			{
				var gap = this.LogicalToDeviceUnits(3);
				var margin = new Win32.RECT { left = gap, top = gap, right = gap, bottom = gap };
				if (!ImageNextToText || align == Win32.BUTTON_IMAGELIST_ALIGN.CENTER)
					return margin;

				// Windows puts the image at the edge (plus its margins) and centres the text in the rest, so use the
				// margins (which can be negative) to move the image next to the text and give the text a space centred
				// on where it should go
				var text = swf.TextRenderer.MeasureText(Text, Font);
				var border = gap;
				var client = ClientSize;
				switch (align)
				{
					case Win32.BUTTON_IMAGELIST_ALIGN.LEFT:
						{
							var x = Math.Max(border + gap, (client.Width - image.Width - gap - text.Width) / 2);
							margin.left = x - border;
							margin.right = x + image.Width + 2 * gap + text.Width - client.Width + border;
							break;
						}
					case Win32.BUTTON_IMAGELIST_ALIGN.RIGHT:
						{
							var start = Math.Max(border, (client.Width - text.Width - gap - image.Width) / 2);
							var x = start + text.Width + gap;
							margin.right = client.Width - border - image.Width - x;
							margin.left = border + x - 2 * start - text.Width;
							break;
						}
					case Win32.BUTTON_IMAGELIST_ALIGN.TOP:
						{
							var y = Math.Max(border + gap, (client.Height - image.Height - gap - text.Height) / 2);
							margin.top = y - border;
							margin.bottom = y + image.Height + 2 * gap + text.Height - client.Height + border;
							break;
						}
					case Win32.BUTTON_IMAGELIST_ALIGN.BOTTOM:
						{
							var start = Math.Max(border, (client.Height - text.Height - gap - image.Height) / 2);
							var y = start + text.Height + gap;
							margin.bottom = client.Height - border - image.Height - y;
							margin.top = border + y - 2 * start - text.Height;
							break;
						}
				}
				return margin;
			}

			protected override void OnHandleCreated(EventArgs e)
			{
				base.OnHandleCreated(e);
				UpdateNativeImage();
			}

			// the margins that keep the image next to the text depend on these
			protected override void OnSizeChanged(EventArgs e)
			{
				base.OnSizeChanged(e);
				if (ImageNextToText)
					UpdateNativeImage();
			}

			protected override void OnFontChanged(EventArgs e)
			{
				base.OnFontChanged(e);
				if (ImageNextToText)
					UpdateNativeImage();
			}

			protected override void Dispose(bool disposing)
			{
				if (disposing)
				{
					nativeImages?.Dispose();
					nativeImages = null;
				}
				base.Dispose(disposing);
			}

			public override sd.Size GetPreferredSize(sd.Size proposedSize)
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

		protected override EtoButton CreateControl() => new EtoButton();

		protected override bool CanPaintImage => !Control.UsesNativeImage;

		protected override void OnImageLayoutChanged()
		{
			base.OnImageLayoutChanged();
			Control.ImageNextToText = ImageNextToText;
			Control.UpdateNativeImage();
		}

		public bool Checked
		{
			get => Control.Checked;
			set => Control.Checked = value;
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case ToggleButton.CheckedChangedEvent:
					Control.CheckedChanged += Control_CheckedChanged;
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		void Control_CheckedChanged(object sender, EventArgs e)
		{
			Callback.OnCheckedChanged(Widget, EventArgs.Empty);
		}
	}
}
