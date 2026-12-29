using Eto.Drawing;
using Eto.Forms;
using Eto.Test.UnitTests;
using Eto.Wpf.Forms.Controls;
using NUnit.Framework;

namespace Eto.Test.Wpf.UnitTests;

[TestFixture]
public class DrawableTilingTests : TestBase
{
	static void AssertPainted(List<RectangleF> painted, Rectangle visible, string message)
	{
		for (int y = visible.Top + 1; y < visible.Bottom; y += 10)
		{
			for (int x = visible.Left + 1; x < visible.Right; x += 10)
			{
				var point = new PointF(x, y);
				Assert.That(painted.Any(r => r.Contains(point)), Is.True, $"{message}: {point} should be painted (visible: {visible}, painted: {string.Join(", ", painted)})");
			}
		}
	}

	[TestCase(LayoutDirection.LeftToRight)]
	[TestCase(LayoutDirection.RightToLeft)]
	public void TiledDrawableShouldPaintVisibleArea(LayoutDirection direction)
	{
		Scrollable scrollable = null;
		var painted = new List<RectangleF>();
		ShownAsync(form =>
		{
			var drawable = new Drawable { Size = new Size(1000, 100) };
			((DrawableHandler)drawable.Handler).AllowTiling = true;
			drawable.Paint += (sender, e) => painted.Add(e.ClipRectangle);
			scrollable = new Scrollable
			{
				LayoutDirection = direction,
				Size = new Size(250, 150),
				ExpandContentWidth = false,
				Border = BorderType.None,
				Content = drawable
			};
			form.Content = scrollable;
		}, async () =>
		{
			await Task.Delay(200);
			AssertPainted(painted, scrollable.VisibleRect, "Initial");

			painted.Clear();
			scrollable.ScrollPosition = new Point(400, 0);
			await Task.Delay(200);
			AssertPainted(painted, scrollable.VisibleRect, "Scrolled");
		});
	}
}
