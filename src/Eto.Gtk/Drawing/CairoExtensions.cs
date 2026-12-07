namespace Eto.GtkSharp.Drawing
{
	static class CairoExtensions
	{
		/// <summary>
		/// Adds an arc of the ellipse that fills the given bounds to the current path, with angles in degrees.
		/// Adds nothing and returns false when the bounds have no width or height.
		/// </summary>
		public static bool EllipticalArc(this Cairo.Context context, float x, float y, float width, float height, float startAngle, float sweepAngle)
		{
			double scaleX = 1.0, scaleY = 1.0;
			if (width > height)
				scaleY = height / (double)width;
			else
				scaleX = width / (double)height;

			// Scaling by zero (or NaN) breaks the cairo context for good, even after Restore(),
			// and GTK then skips drawing the rest of the window.
			if (!IsUsableScale(scaleX) || !IsUsableScale(scaleY))
				return false;

			var radius = Math.Max(width / 2.0, height / 2.0);
			var start = Conversions.DegreesToRadians(startAngle);
			var end = Conversions.DegreesToRadians(startAngle + sweepAngle);

			context.Save();
			context.Translate(x + width / 2, y + height / 2);
			context.Scale(scaleX, scaleY);
			if (sweepAngle < 0)
				context.ArcNegative(0, 0, radius, start, end);
			else
				context.Arc(0, 0, radius, start, end);
			context.Restore();
			return true;
		}

		/// <summary>
		/// Adds the ellipse that fills the given bounds to the current path.
		/// Adds nothing and returns false when the bounds have no width or height.
		/// </summary>
		public static bool Ellipse(this Cairo.Context context, float x, float y, float width, float height)
			=> context.EllipticalArc(x, y, width, height, 0, 360);

		static bool IsUsableScale(double value) => value != 0 && !double.IsNaN(value) && !double.IsInfinity(value);
	}
}
