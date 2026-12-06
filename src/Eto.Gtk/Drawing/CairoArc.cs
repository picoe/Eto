namespace Eto.GtkSharp.Drawing
{
	/// <summary>
	/// Shared helper for the arc and ellipse primitives, which all draw a unit arc
	/// through a non-uniform scale.
	/// </summary>
	static class CairoArc
	{
		/// <summary>
		/// Translates <paramref name="context"/> to the centre of the given bounds and scales it so
		/// that an arc of <paramref name="radius"/> drawn at the origin covers them.
		/// </summary>
		/// <returns>
		/// <c>false</c> when the bounds are degenerate and nothing should be drawn, leaving the
		/// context untouched.
		/// </returns>
		/// <remarks>
		/// A zero width or height makes one of the scale factors zero or NaN, which leaves cairo's
		/// matrix singular. Cairo then puts the context into CAIRO_STATUS_INVALID_MATRIX for good --
		/// Restore() does not clear it, and every later operation on it silently becomes a no-op.
		/// GTK checks cairo_status after each widget's draw handler returns, so one degenerate arc
		/// discards the rest of the frame: every widget drawn after it, all the way up through the
		/// toplevel, with a "drawing failure ... invalid matrix (not invertible)" warning per
		/// ancestor. The other Eto back ends draw nothing for degenerate bounds, so do the same.
		/// </remarks>
		public static bool BeginArc(this Cairo.Context context, float x, float y, float width, float height, out double radius)
		{
			radius = Math.Max(width / 2.0, height / 2.0);

			double scaleX = 1.0, scaleY = 1.0;
			if (width > height)
				scaleY = height / (double)width;
			else
				scaleX = width / (double)height;

			if (!IsUsableScale(scaleX) || !IsUsableScale(scaleY))
				return false;

			context.Translate(x + width / 2, y + height / 2);
			context.Scale(scaleX, scaleY);
			return true;
		}

		static bool IsUsableScale(double value) => value != 0 && !double.IsNaN(value) && !double.IsInfinity(value);
	}
}
