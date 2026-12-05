#if NET11_0_OR_GREATER
namespace Eto.WinForms.Forms.Controls;

/// <summary>
/// Paints the rounded frame .NET 11's modern renderer gives a TextBox, for fields WinForms draws differently.
/// </summary>
/// <remarks>
/// Mirrors TextBoxBase's frame (MIT licensed, dotnet/winforms ModernControlColorMath and ModernFieldStrokeResolver),
/// whose helpers are internal: subtle sides with a stronger bottom edge, and an accent bottom edge when focused.
/// </remarks>
static class ModernFieldFrame
{
	const int CornerSize = 10;
	const int BottomEdgeThickness = 2;

	// overlay alphas WinForms uses for field strokes, light then dark
	const int StrokeDefaultAlphaLight = 0x0F, StrokeDefaultAlphaDark = 0x03;
	const int StrokeStrongAlphaLight = 0xB6, StrokeStrongAlphaDark = 0x8B;
	const int StrokeHoverAlphaLight = 0x40, StrokeHoverAlphaDark = 0x28;

	/// <summary>
	/// Gets a value indicating the control is large enough for the rounded frame.
	/// </summary>
	public static bool CanPaint(swf.Control control)
	{
		var size = control.LogicalToDeviceUnits(CornerSize) + 1;
		return control.Width >= size && control.Height >= size;
	}

	/// <summary>
	/// Fills the parent's background into the corners and the field's background inside the frame.
	/// </summary>
	public static void PaintBackground(sd.Graphics g, swf.Control control)
	{
		using (var parentBrush = new sd.SolidBrush(GetParentBackColor(control)))
			g.FillRectangle(parentBrush, control.ClientRectangle);

		var oldSmoothing = g.SmoothingMode;
		g.SmoothingMode = sd2.SmoothingMode.AntiAlias;
		using (var path = CreateFramePath(control))
		using (var brush = new sd.SolidBrush(control.BackColor))
			g.FillPath(brush, path);
		g.SmoothingMode = oldSmoothing;
	}

	/// <summary>
	/// Draws the frame's outline and bottom edge over the field.
	/// </summary>
	public static void PaintBorder(sd.Graphics g, swf.Control control, bool hovered, bool focused)
	{
		var darkMode = swf.Application.IsDarkModeEnabled;
		var background = control.BackColor;
		sd.Color side, bottom;
		if (!control.Enabled)
		{
			var highContrast = swf.SystemInformation.HighContrast;
			side = highContrast ? sd.SystemColors.GrayText : darkMode ? sd.Color.FromArgb(0x55, 0x55, 0x55) : sd.Color.FromArgb(0xD0, 0xD0, 0xD0);
			bottom = highContrast ? sd.SystemColors.GrayText : darkMode ? sd.Color.FromArgb(0x6A, 0x6A, 0x6A) : sd.Color.FromArgb(0xB0, 0xB0, 0xB0);
		}
		else
		{
			side = Overlay(background, hovered && !focused ? (darkMode ? StrokeHoverAlphaDark : StrokeHoverAlphaLight) : (darkMode ? StrokeDefaultAlphaDark : StrokeDefaultAlphaLight), darkMode);
			bottom = focused
				? (swf.Application.SystemVisualSettings.HighContrastEnabled ? sd.SystemColors.Highlight : swf.Application.SystemVisualSettings.AccentColor)
				: Overlay(background, darkMode ? StrokeStrongAlphaDark : StrokeStrongAlphaLight, darkMode);
		}

		var oldSmoothing = g.SmoothingMode;
		g.SmoothingMode = sd2.SmoothingMode.AntiAlias;
		using (var path = CreateFramePath(control))
		using (var pen = new sd.Pen(side, control.LogicalToDeviceUnits(1)))
			g.DrawPath(pen, path);

		var bounds = FrameBounds(control);
		var thickness = control.LogicalToDeviceUnits(BottomEdgeThickness);
		var cornerRadius = control.LogicalToDeviceUnits(CornerSize) / 2f;
		var upper = thickness / 2f;
		var lower = thickness - upper;
		var upperInset = cornerRadius / 4f;
		using (var edge = new sd2.GraphicsPath())
		using (var brush = new sd.SolidBrush(bottom))
		{
			edge.AddPolygon(new[]
			{
				new sd.PointF(bounds.Left + upperInset, bounds.Bottom - upper),
				new sd.PointF(bounds.Right - upperInset, bounds.Bottom - upper),
				new sd.PointF(bounds.Right - cornerRadius, bounds.Bottom + lower),
				new sd.PointF(bounds.Left + cornerRadius, bounds.Bottom + lower)
			});
			var oldClip = g.Clip;
			g.SetClip(control.ClientRectangle, sd2.CombineMode.Intersect);
			g.FillPath(brush, edge);
			g.Clip = oldClip;
		}
		g.SmoothingMode = oldSmoothing;
	}

	static sd.Rectangle FrameBounds(swf.Control control) => new sd.Rectangle(0, 0, control.Width - 1, control.Height - 1);

	static sd2.GraphicsPath CreateFramePath(swf.Control control)
	{
		var path = new sd2.GraphicsPath();
		var corner = control.LogicalToDeviceUnits(CornerSize);
		path.AddRoundedRectangle(FrameBounds(control), new sd.Size(corner, corner));
		return path;
	}

	static sd.Color GetParentBackColor(swf.Control control)
	{
		for (var parent = control.Parent; parent != null; parent = parent.Parent)
		{
			if (parent.BackColor.A == 255)
				return parent.BackColor;
		}
		return sd.SystemColors.Control;
	}

	// blends towards white (dark mode) or black (light mode) in linear light, as WinForms does
	static sd.Color Overlay(sd.Color background, int overlayAlpha, bool darkMode)
	{
		if (background.A < 255)
			background = Blend(background, sd.SystemColors.Control);
		var alpha = overlayAlpha / 255f;
		var pole = darkMode ? 1f : 0f;
		int Channel(int c) => LinearToSrgb(pole * alpha + SrgbToLinear(c) * (1f - alpha));
		return sd.Color.FromArgb(Channel(background.R), Channel(background.G), Channel(background.B));
	}

	static sd.Color Blend(sd.Color color, sd.Color under)
	{
		var a = color.A / 255f;
		int Mix(int c, int u) => (int)Math.Round(c * a + u * (1 - a));
		return sd.Color.FromArgb(Mix(color.R, under.R), Mix(color.G, under.G), Mix(color.B, under.B));
	}

	static float SrgbToLinear(int channel)
	{
		var c = channel / 255f;
		return c <= 0.04045f ? c / 12.92f : MathF.Pow((c + 0.055f) / 1.055f, 2.4f);
	}

	static int LinearToSrgb(float linear)
	{
		var c = linear <= 0.0031308f ? linear * 12.92f : 1.055f * MathF.Pow(linear, 1f / 2.4f) - 0.055f;
		return Math.Clamp((int)Math.Round(c * 255f), 0, 255);
	}
}

/// <summary>
/// Tracks hover and focus for a field made of child controls, repainting its frame when they change.
/// </summary>
sealed class ModernFieldState
{
	readonly swf.Control control;

	public bool Hovered { get; private set; }

	public bool Focused => control.ContainsFocus;

	public ModernFieldState(swf.Control control)
	{
		this.control = control;
		Track(control);
		foreach (swf.Control child in control.Controls)
			Track(child);
		control.Enter += (s, e) => control.Invalidate();
		control.Leave += (s, e) => control.Invalidate();
	}

	void Track(swf.Control c)
	{
		// moving between the field and its children raises leave then enter, so check where the mouse really is
		c.MouseEnter += UpdateHover;
		c.MouseLeave += UpdateHover;
	}

	void UpdateHover(object sender, EventArgs e)
	{
		var hovered = control.ClientRectangle.Contains(control.PointToClient(swf.Control.MousePosition));
		if (hovered != Hovered)
		{
			Hovered = hovered;
			control.Invalidate();
		}
	}

	public void Paint(sd.Graphics g)
	{
		ModernFieldFrame.PaintBackground(g, control);
		ModernFieldFrame.PaintBorder(g, control, Hovered, Focused);
	}
}
#endif
