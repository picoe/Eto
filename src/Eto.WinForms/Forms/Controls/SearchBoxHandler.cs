using Eto.WinForms.CustomControls;
namespace Eto.WinForms.Forms.Controls
{
	public class EtoSearchTextBox : EtoTextBox
	{
		private readonly swf.PictureBox searchImage;

		// a picture box, as a flat button still gets a border in dark mode
		private readonly swf.PictureBox clearSearchButton;

		public EtoSearchTextBox()
		{
			var scaledSize = this.LogicalToDeviceUnits(new sd.Size(16, 16));

			clearSearchButton = new swf.PictureBox
			{
				Dock = swf.DockStyle.Right,
				Size = scaledSize,
				Cursor = swf.Cursors.Arrow,
				SizeMode = swf.PictureBoxSizeMode.CenterImage,
				Image = CreateClearImage(scaledSize.Width)
			};
			clearSearchButton.Click += Clear_Click;
			clearSearchButton.MouseEnter += (s, e) => SetClearHover(true);
			clearSearchButton.MouseLeave += (s, e) => SetClearHover(false);
			clearSearchButton.Paint += ClearSearchButton_Paint;

			searchImage = new swf.PictureBox
			{
				Dock = swf.DockStyle.Left,
				Size = scaledSize,
				TabIndex = 0,
				SizeMode = swf.PictureBoxSizeMode.CenterImage,
				Image = CreateSearchImage(scaledSize.Width)
			};


			Controls.Add(clearSearchButton);
			Controls.Add(searchImage);

			UpdateClearButton();
		}


		protected override void OnResize(EventArgs e)
		{
			base.OnResize(e);
			SetRounded();
		}

		protected override void OnCreateControl()
		{
			base.OnCreateControl();
			SetRounded();
		}

		private void SetRounded()
		{
			Region = sd.Region.FromHrgn(Win32.CreateRoundRectRgn(1, 1, Width, Height, Height * 2 / 3, Height * 2 / 3));
			Win32.SendMessage(Handle, Win32.WM.EM_SETMARGINS, (IntPtr)3, (IntPtr)((this.LogicalToDeviceUnits(16) << 16) + this.LogicalToDeviceUnits(16)));
		}

		private bool clearHover;

		private void SetClearHover(bool hover)
		{
			clearHover = hover;
			clearSearchButton.Invalidate();
		}

		private void ClearSearchButton_Paint(object sender, swf.PaintEventArgs e)
		{
			if (!clearHover)
				return;

			// tint from the text colours so it suits light, dark and custom colours
			var back = BackColor;
			var fore = ForeColor;
			const float amount = 0.15f;
			var tint = sd.Color.FromArgb(
				(int)(back.R + (fore.R - back.R) * amount),
				(int)(back.G + (fore.G - back.G) * amount),
				(int)(back.B + (fore.B - back.B) * amount));

			var size = clearSearchButton.ClientSize;
			// inset so the text box's rounded corner doesn't clip it
			var diameter = Math.Min(size.Width, size.Height) - clearSearchButton.LogicalToDeviceUnits(2);
			var circle = new sd.Rectangle((size.Width - diameter) / 2, (size.Height - diameter) / 2, diameter, diameter);

			// the image is already painted, so draw the circle then the image over it again
			e.Graphics.SmoothingMode = sd2.SmoothingMode.AntiAlias;
			using (var brush = new sd.SolidBrush(tint))
				e.Graphics.FillEllipse(brush, circle);

			var image = clearSearchButton.Image;
			if (image != null)
				e.Graphics.DrawImage(image, (size.Width - image.Width) / 2, (size.Height - image.Height) / 2, image.Width, image.Height);
		}

		private void Clear_Click(object sender, EventArgs e)
		{
			Text = string.Empty;
			Focus();
		}

		protected override void OnTextChanged(EventArgs e)
		{
			base.OnTextChanged(e);
			UpdateClearButton();
		}

		protected override void OnRightToLeftChanged(EventArgs e)
		{
			base.OnRightToLeftChanged(e);
			// the search image is at the leading edge
			var rightToLeft = RightToLeft == swf.RightToLeft.Yes;
			clearSearchButton.Dock = rightToLeft ? swf.DockStyle.Left : swf.DockStyle.Right;
			searchImage.Dock = rightToLeft ? swf.DockStyle.Right : swf.DockStyle.Left;
		}

		private void UpdateClearButton()
		{
			var showClearButton = !string.IsNullOrEmpty(Text);
			if (clearSearchButton.Visible != showClearButton)
			{
				clearSearchButton.Visible = showClearButton;
				// it hides under the mouse when clicked, so it never gets MouseLeave
				clearHover = false;
			}
		}

		public sd.Image SearchImage
		{
			set => searchImage.Image = value;
			get => searchImage.Image;
		}

		public sd.Image CancelSearchImage
		{
			set => clearSearchButton.Image = value;
			get => clearSearchButton.Image;
		}

		private static sd.Bitmap CreateSearchImage(int size)
		{
			var bmp = new sd.Bitmap(size, size, sdi.PixelFormat.Format32bppArgb);
			using (var g = sd.Graphics.FromImage(bmp))
			{
				g.SmoothingMode = sd2.SmoothingMode.AntiAlias;

				var scale = size / 16f;
				var penWidth = Math.Max(1f, 1.5f * scale);
				using (var pen = new sd.Pen(sd.Color.FromArgb(136, 136, 136), penWidth))
				{
					// magnifying glass lens
					var circleSize = 7.5f * scale;
					var circleOffset = 2.5f * scale;
					g.DrawEllipse(pen, circleOffset, circleOffset, circleSize, circleSize);

					// handle
					pen.StartCap = sd2.LineCap.Round;
					pen.EndCap = sd2.LineCap.Round;
					g.DrawLine(pen, 9.5f * scale, 9.5f * scale, 13f * scale, 13f * scale);
				}
			}
			return bmp;
		}

		private static sd.Bitmap CreateClearImage(int size)
		{
			var bmp = new sd.Bitmap(size, size, sdi.PixelFormat.Format32bppArgb);
			using (var g = sd.Graphics.FromImage(bmp))
			{
				g.SmoothingMode = sd2.SmoothingMode.AntiAlias;

				var scale = size / 16f;
				var penWidth = Math.Max(1f, 1.5f * scale);
				using (var pen = new sd.Pen(sd.Color.FromArgb(136, 136, 136), penWidth))
				{
					pen.StartCap = sd2.LineCap.Round;
					pen.EndCap = sd2.LineCap.Round;

					// X shape
					var margin = 4f * scale;
					var end = size - margin;
					g.DrawLine(pen, margin, margin, end, end);
					g.DrawLine(pen, end, margin, margin, end);
				}
			}
			return bmp;
		}
	}

	public class SearchBoxHandler : TextBoxHandler<EtoSearchTextBox, TextBox, TextBox.ICallback>, SearchBox.IHandler
	{
		public override swf.TextBox SwfTextBox => Control;

		public override EtoTextBox EtoTextBox => Control;

		public SearchBoxHandler()
		{
			Control = new EtoSearchTextBox();
		}
	}
}
