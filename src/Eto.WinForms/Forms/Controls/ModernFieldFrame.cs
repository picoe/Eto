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

	/// <summary>
	/// Draws a keyboard focus ring like WinUI's, for fields that can't be typed into.
	/// </summary>
	/// <remarks>
	/// WinUI draws its two-tone ring just outside the control, which WinForms can't, so this draws it just inside.
	/// </remarks>
	public static void PaintFocusRing(sd.Graphics g, swf.Control control)
	{
		var darkMode = swf.Application.IsDarkModeEnabled;
		sd.Color outerColor, innerColor;
		if (swf.SystemInformation.HighContrast)
		{
			outerColor = sd.SystemColors.WindowText;
			innerColor = sd.SystemColors.Window;
		}
		else
		{
			// WinUI's FocusStrokeColorOuter and FocusStrokeColorInner
			outerColor = darkMode ? sd.Color.White : sd.Color.FromArgb(0xE4, 0, 0, 0);
			innerColor = darkMode ? sd.Color.FromArgb(0xB3, 0, 0, 0) : sd.Color.FromArgb(0xB3, 0xFF, 0xFF, 0xFF);
		}

		float outer = control.LogicalToDeviceUnits(2);
		float inner = control.LogicalToDeviceUnits(1);
		float corner = control.LogicalToDeviceUnits(CornerSize);
		var width = control.Width;
		var height = control.Height;
		var oldSmoothing = g.SmoothingMode;
		g.SmoothingMode = sd2.SmoothingMode.AntiAlias;
		// each pen is centred on its path, so inset the paths to keep both rings inside the control
		using (var path = new sd2.GraphicsPath())
		using (var pen = new sd.Pen(outerColor, outer))
		{
			path.AddRoundedRectangle(new sd.RectangleF(outer / 2, outer / 2, width - outer, height - outer), new sd.SizeF(corner, corner));
			g.DrawPath(pen, path);
		}
		using (var path = new sd2.GraphicsPath())
		using (var pen = new sd.Pen(innerColor, inner))
		{
			var inset = outer + inner / 2;
			var innerCorner = Math.Max(0, corner - outer * 2);
			path.AddRoundedRectangle(new sd.RectangleF(inset, inset, width - inset * 2, height - inset * 2), new sd.SizeF(innerCorner, innerCorner));
			g.DrawPath(pen, path);
		}
		g.SmoothingMode = oldSmoothing;
	}

	/// <summary>
	/// Gets the fill the modern renderer gives a button, for fields that should look like one.
	/// </summary>
	public static sd.Color GetButtonBackColor(swf.Control control, bool hovered)
	{
		if (swf.SystemInformation.HighContrast)
			return sd.SystemColors.ButtonFace;
		// measured from the modern renderer's Button, which tints towards the accent color when hovered
		var darkMode = swf.Application.IsDarkModeEnabled;
		if (!control.Enabled)
			return darkMode ? sd.Color.FromArgb(0x25, 0x25, 0x25) : sd.Color.FromArgb(0xFA, 0xFA, 0xFA);
		var fill = darkMode ? sd.Color.FromArgb(0x2D, 0x2D, 0x2D) : sd.Color.FromArgb(0xFB, 0xFB, 0xFB);
		return hovered ? Mix(fill, swf.Application.SystemVisualSettings.AccentColor, 0.2f) : fill;
	}

	/// <summary>
	/// Paints a rounded frame like the modern renderer's Button, filled with the given color.
	/// </summary>
	public static void PaintButtonFrame(sd.Graphics g, swf.Control control, sd.Color fill)
	{
		using (var parentBrush = new sd.SolidBrush(GetParentBackColor(control)))
			g.FillRectangle(parentBrush, control.ClientRectangle);

		var oldSmoothing = g.SmoothingMode;
		g.SmoothingMode = sd2.SmoothingMode.AntiAlias;
		using (var path = CreateFramePath(control))
		{
			using (var brush = new sd.SolidBrush(fill))
				g.FillPath(brush, path);
			// the Button only outlines itself in light mode, and not when disabled
			sd.Color? border = swf.SystemInformation.HighContrast ? sd.SystemColors.ButtonShadow
				: control.Enabled && !swf.Application.IsDarkModeEnabled ? sd.Color.FromArgb(0xE0, 0xE0, 0xE0) : null;
			if (border != null)
			{
				using var pen = new sd.Pen(border.Value, control.LogicalToDeviceUnits(1));
				g.DrawPath(pen, path);
			}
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

	static swf.TextBox measureTextBox;

	/// <summary>
	/// Gets the height the modern renderer gives a single-line text box with the control's font and the given border.
	/// </summary>
	public static int GetTextBoxHeight(swf.Control control, swf.BorderStyle borderStyle)
	{
		var measure = measureTextBox ??= new swf.TextBox();
		measure.BorderStyle = borderStyle;
		measure.Font = control.Font;
		var height = measure.PreferredHeight;
		var dpi = control.DeviceDpi;
		var measureDpi = measure.DeviceDpi;
		if (dpi != measureDpi)
		{
			// the font is already at the control's DPI, so only rescale the text box's padding around it
			var fontHeight = control.Font.Height;
			height = fontHeight + (int)Math.Round((height - fontHeight) * dpi / (double)measureDpi);
		}
		return height;
	}

	/// <summary>
	/// Size of the check box glyph the modern renderer gives a CheckBox, in logical units.
	/// </summary>
	public const int CheckBoxSize = 15;

	/// <summary>
	/// Draws a check box glyph like the modern renderer's CheckBox, for fields that paint their own.
	/// </summary>
	public static void PaintCheckBox(sd.Graphics g, swf.Control control, sd.Rectangle bounds, bool isChecked)
	{
		// colors sampled from WinForms' modern CheckBox, which draws these internally
		var darkMode = swf.Application.IsDarkModeEnabled;
		var highContrast = swf.Application.SystemVisualSettings.HighContrastEnabled;
		var enabled = control.Enabled;
		var accent = !enabled ? (darkMode ? sd.Color.FromArgb(0x6A, 0x6A, 0x6A) : sd.Color.FromArgb(0xB0, 0xB0, 0xB0))
			: highContrast ? sd.SystemColors.Highlight
			: swf.Application.SystemVisualSettings.AccentColor;
		var fill = isChecked ? accent : darkMode ? sd.Color.FromArgb(0x2D, 0x2D, 0x2D) : sd.Color.White;
		var border = isChecked ? accent
			: !enabled ? (darkMode ? sd.Color.FromArgb(0x55, 0x55, 0x55) : sd.Color.FromArgb(0xD0, 0xD0, 0xD0))
			: darkMode ? sd.Color.FromArgb(0x9B, 0x9B, 0x9B) : sd.Color.FromArgb(0xA0, 0xA0, 0xA0);

		var scale = bounds.Width / (float)CheckBoxSize;
		var stroke = control.LogicalToDeviceUnits(1);
		var outline = new sd.RectangleF(bounds.X + stroke / 2f, bounds.Y + stroke / 2f, bounds.Width - stroke, bounds.Height - stroke);
		var d = 4 * scale;
		var oldSmoothing = g.SmoothingMode;
		g.SmoothingMode = sd2.SmoothingMode.AntiAlias;
		using (var path = new sd2.GraphicsPath())
		using (var fillBrush = new sd.SolidBrush(fill))
		using (var borderPen = new sd.Pen(border, stroke))
		{
			path.AddArc(outline.X, outline.Y, d, d, 180, 90);
			path.AddArc(outline.Right - d, outline.Y, d, d, 270, 90);
			path.AddArc(outline.Right - d, outline.Bottom - d, d, d, 0, 90);
			path.AddArc(outline.X, outline.Bottom - d, d, d, 90, 90);
			path.CloseFigure();
			g.FillPath(fillBrush, path);
			g.DrawPath(borderPen, path);
		}
		if (isChecked)
		{
			var checkColor = highContrast ? sd.SystemColors.HighlightText : sd.Color.Black;
			using (var pen = new sd.Pen(checkColor, 1.5f * scale) { StartCap = sd2.LineCap.Round, EndCap = sd2.LineCap.Round, LineJoin = sd2.LineJoin.Round })
			{
				g.DrawLines(pen, new[]
				{
					new sd.PointF(bounds.X + 3.5f * scale, bounds.Y + 8f * scale),
					new sd.PointF(bounds.X + 6.5f * scale, bounds.Y + 11f * scale),
					new sd.PointF(bounds.X + 12f * scale, bounds.Y + 4.5f * scale)
				});
			}
		}
		g.SmoothingMode = oldSmoothing;
	}

	/// <summary>
	/// Gets a color the given fraction of the way from one color to another.
	/// </summary>
	public static sd.Color Mix(sd.Color from, sd.Color to, float amount) => sd.Color.FromArgb(
		(int)Math.Round(from.R + (to.R - from.R) * amount),
		(int)Math.Round(from.G + (to.G - from.G) * amount),
		(int)Math.Round(from.B + (to.B - from.B) * amount));

	/// <summary>
	/// Fills the soft rounded tint a field's inline button shows when hovered or pressed.
	/// </summary>
	public static void PaintButtonTint(sd.Graphics g, swf.Control control, sd.RectangleF bounds, bool pressed)
	{
		var tint = Mix(control.BackColor, control.ForeColor, pressed ? 0.2f : 0.1f);
		var d = Math.Min(control.LogicalToDeviceUnits(6), Math.Min(bounds.Width, bounds.Height));
		var oldSmoothing = g.SmoothingMode;
		g.SmoothingMode = sd2.SmoothingMode.AntiAlias;
		using (var path = new sd2.GraphicsPath())
		using (var brush = new sd.SolidBrush(tint))
		{
			path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
			path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
			path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
			path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
			path.CloseFigure();
			g.FillPath(brush, path);
		}
		g.SmoothingMode = oldSmoothing;
	}

	/// <summary>
	/// Draws a thin chevron centred in the bounds, for a field's inline drop or step button.
	/// </summary>
	public static void PaintChevron(sd.Graphics g, swf.Control control, sd.RectangleF bounds, bool isUp)
	{
		var color = control.Enabled ? Mix(control.BackColor, control.ForeColor, 0.8f) : sd.SystemColors.GrayText;
		var halfWidth = control.LogicalToDeviceUnits(4);
		var halfHeight = control.LogicalToDeviceUnits(2);
		var center = new sd.PointF(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);
		var tip = isUp ? -halfHeight : halfHeight;
		var oldSmoothing = g.SmoothingMode;
		g.SmoothingMode = sd2.SmoothingMode.AntiAlias;
		using (var pen = new sd.Pen(color, control.LogicalToDeviceUnits(1)) { StartCap = sd2.LineCap.Round, EndCap = sd2.LineCap.Round, LineJoin = sd2.LineJoin.Round })
		{
			g.DrawLines(pen, new[]
			{
				new sd.PointF(center.X - halfWidth, center.Y - tip),
				new sd.PointF(center.X, center.Y + tip),
				new sd.PointF(center.X + halfWidth, center.Y - tip)
			});
		}
		g.SmoothingMode = oldSmoothing;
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

/// <summary>
/// Draws an up-down control's buttons as flat chevrons that tint when hovered or pressed.
/// </summary>
/// <remarks>
/// The modern renderer gives them a filled, outlined button look unlike the rest of the field. The buttons
/// are internal to WinForms, so this paints over them and reads their state via reflection, leaving
/// WinForms' look if those internals change.
/// </remarks>
static class ModernSpinButtons
{
	const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
	static readonly FieldInfo ButtonsField = typeof(swf.UpDownBase).GetField("_upDownButtons", Flags);
	static readonly MethodInfo SetStyleMethod = typeof(swf.Control).GetMethod("SetStyle", Flags);

	/// <summary>
	/// Starts drawing the control's buttons flat; call once.
	/// </summary>
	public static void Attach(swf.UpDownBase control)
	{
		if (ButtonsField?.GetValue(control) is not swf.Control buttons)
			return;
		var type = buttons.GetType();
		var pushedField = type.GetField("_pushed", Flags);
		var mouseOverField = type.GetField("_mouseOver", Flags);
		var getRectangle = type.GetMethod("GetButtonRectangle", Flags);
		var buttonType = getRectangle?.GetParameters().FirstOrDefault()?.ParameterType;
		if (pushedField == null || mouseOverField == null || buttonType?.IsEnum != true || SetStyleMethod == null)
			return;
		var up = Enum.Parse(buttonType, "Up");
		var down = Enum.Parse(buttonType, "Down");

		// draw over WinForms' buttons in the same buffer so they never flash
		SetStyleMethod.Invoke(buttons, new object[] { swf.ControlStyles.OptimizedDoubleBuffer | swf.ControlStyles.AllPaintingInWmPaint, true });
		buttons.Paint += (sender, e) =>
		{
			using (var brush = new sd.SolidBrush(control.BackColor))
				e.Graphics.FillRectangle(brush, buttons.ClientRectangle);
			var pushed = pushedField.GetValue(buttons);
			var mouseOver = mouseOverField.GetValue(buttons);
			foreach (var button in new[] { up, down })
			{
				var bounds = (sd.Rectangle)getRectangle.Invoke(buttons, new[] { button });
				PaintButton(e.Graphics, control, bounds, Equals(button, up), Equals(pushed, button), Equals(mouseOver, button));
			}
		};
		buttons.Invalidate();
	}

	static void PaintButton(sd.Graphics g, swf.Control control, sd.Rectangle bounds, bool isUp, bool pressed, bool hovered)
	{
		if (bounds.Width <= 0 || bounds.Height <= 0)
			return;
		var enabled = control.Enabled;
		if (enabled && (pressed || hovered))
		{
			var inset = control.LogicalToDeviceUnits(1);
			ModernFieldFrame.PaintButtonTint(g, control, new sd.RectangleF(bounds.X + inset, bounds.Y + inset, bounds.Width - inset * 2, bounds.Height - inset * 2), pressed);
		}
		ModernFieldFrame.PaintChevron(g, control, bounds, isUp);
	}
}
#endif
