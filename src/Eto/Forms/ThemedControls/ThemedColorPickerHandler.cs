namespace Eto.Forms.ThemedControls;

/// <summary>
/// Themed handler for the <see cref="ColorPicker"/> using a Drawable and the ColorDialog.
/// </summary>
/// <remarks>
/// This is useful if for example you have changed out the ColorDialog to a non-standard dialog and want to use that on
/// all platforms using a consistent interface.
/// </remarks>
public class ThemedColorPickerHandler : ThemedControlHandler<Control, ColorPicker, ColorPicker.ICallback>, ColorPicker.IHandler
{
	static Color ActiveBackgroundColor = new Color(Colors.Gray, 0.8f);
	static Color InactiveBackgroundColor = new Color(Colors.Gray, 0.2f);
	static Color EnabledBorderColor = new Color(Colors.Gray, 0.6f);
	static Color DisabledBorderColor = new Color(Colors.Gray, 0.3f);
	static Color InnerColorBorder = new Color(Colors.Gray, 0.8f);

	Color _color = Colors.Black;
	bool _isActive;

	/// <summary>
	/// Initializes a new instance of ThemedColorPickerHandler
	/// </summary>
	public ThemedColorPickerHandler()
	{
		var drawable = new Drawable { Size = new Size(44, 23), CanFocus = true };
		drawable.Paint += Drawable_Paint;
		Control = drawable;
		Control.MouseDown += Control_MouseDown;
		Control.MouseUp += Control_MouseUp;
		Control.EnabledChanged += Control_EnabledChanged;
		Control.KeyDown += Control_KeyDown;
		Control.GotFocus += Control_FocusChanged;
		Control.LostFocus += Control_FocusChanged;
	}

	private void Control_FocusChanged(object sender, EventArgs e)
	{
		Invalidate(false);
	}

	private void Control_KeyDown(object sender, KeyEventArgs e)
	{
		if (Enabled && e.Modifiers == Keys.None && (e.Key == Keys.Space || e.Key == Keys.Enter))
		{
			e.Handled = true;
			ShowColorDialog();
		}
	}

	private void Control_EnabledChanged(object sender, EventArgs e)
	{
		Invalidate(false);
	}

	private void Drawable_Paint(object sender, PaintEventArgs e)
	{
		var g = e.Graphics;
		g.PixelOffsetMode = PixelOffsetMode.None;
		var rect = new Rectangle(Size);

		g.FillRectangle(_isActive ? ActiveBackgroundColor : InactiveBackgroundColor, rect);

		var outlineRect = rect;
		outlineRect.Size -= 1;
		if (HasFocus)
		{
			// two pixels wide so it stands out from the normal border
			g.DrawRectangle(SystemColors.Highlight, outlineRect);
			outlineRect.Inflate(-1, -1);
			g.DrawRectangle(SystemColors.Highlight, outlineRect);
		}
		else
			g.DrawRectangle(Enabled ? EnabledBorderColor : DisabledBorderColor, outlineRect);

		var rectInner = rect;
		var innerSpacing = Math.Max(0, Math.Min(6, (Math.Min(rect.Width, rect.Height) - 6) / 2));

		rectInner.Inflate(-innerSpacing, -innerSpacing);

		// draw checkerboard behind color to show transparency
		if (Color.A < 1f)
		{
			int checkSize = 4;
			for (int cy = rectInner.Top; cy < rectInner.Bottom; cy += checkSize)
			{
				for (int cx = rectInner.Left; cx < rectInner.Right; cx += checkSize)
				{
					bool dark = (((cx - rectInner.Left) / checkSize) + ((cy - rectInner.Top) / checkSize)) % 2 == 1;
					g.FillRectangle(dark ? Colors.LightGrey : Colors.White,
						cx, cy,
						Math.Min(checkSize, rectInner.Right - cx),
						Math.Min(checkSize, rectInner.Bottom - cy));
				}
			}
		}

		g.FillRectangle(Color, rectInner);

		if (innerSpacing > 2)
		{
			// draw border around color
			var rectInnerBorder = rectInner;
			rectInnerBorder.Location -= 1;
			rectInnerBorder.Size += 1;
			g.DrawRectangle(InnerColorBorder, rectInnerBorder);
		}

	}

	/// <inheritdoc/>
	public override void AttachEvent(string id)
	{
		switch (id)
		{
			case ColorPicker.ColorChangedEvent:
				// handled intrinsically
				break;
			default:
				base.AttachEvent(id);
				break;
		}
	}

	private void Control_MouseUp(object sender, MouseEventArgs e)
	{
		if (Enabled && e.Buttons == MouseButtons.Primary && new RectangleF(Size).Contains(e.Location))
		{
			e.Handled = true;
			ShowColorDialog();
		}
	}

	void ShowColorDialog()
	{
		var dlg = new ColorDialog
		{
			AllowAlpha = AllowAlpha,
			Color = Color
		};
		dlg.ColorChanged += (sender2, e2) =>
		{
			Color = dlg.Color;
		};

		_isActive = true;
		Invalidate(false);

		var lastColor = Color;

		var result = dlg.ShowDialog(Control);
		if (result == DialogResult.Cancel || result == DialogResult.Abort)
			Color = lastColor;

		_isActive = false;
		Invalidate(false);
	}

	private void Control_MouseDown(object sender, MouseEventArgs e)
	{
		if (Enabled && e.Buttons == MouseButtons.Primary)
		{
			e.Handled = true;
		}
	}

	/// <inheritdoc/>
	public Color Color
	{
		get => _color;
		set
		{
			if (_color != value)
			{
				_color = value;
				Invalidate(false);
				Callback.OnColorChanged(Widget, EventArgs.Empty);
			}
		}
	}

	/// <inheritdoc/>
	public bool AllowAlpha { get; set; }

	/// <inheritdoc/>
	public bool SupportsAllowAlpha => true;
}