using NUnit.Framework;

namespace Eto.Test.UnitTests.Drawing
{
	[TestFixture]
	public class ClipTests
	{
		[Test]
		public void ClipBoundsShouldMatchClientSize()
		{
			var size = new Size(300, 300);
			TestBase.Paint((drawable, e) =>
			{
				var graphics = e.Graphics;
				Assert.That(drawable.ClientSize, Is.EqualTo(size), "Drawable client size should be 300x300");
				Assert.That(Size.Round(graphics.ClipBounds.Size), Is.EqualTo(Size.Round(drawable.ClientSize)), "Clip bounds should match drawable client size");
			}, size);
		}

		[Test]
		public void ClipRectangleShouldTranslate()
		{
			TestBase.Paint((drawable, e) =>
			{
				var graphics = e.Graphics;
				// Clip to the upper-left quadrant
				var clipTo = drawable.ClientSize / 2;
				graphics.SetClip(new RectangleF(PointF.Empty, clipTo));

				// Translate to the bottom-right quadrant
				graphics.TranslateTransform(new Point(clipTo));

				// Check that the clip region was correctly translated
				var clip = graphics.ClipBounds;
				var expectedClip = new RectangleF(-new Point(clipTo), clipTo);
				Assert.That(Rectangle.Round(clip), Is.EqualTo(Rectangle.Round(expectedClip)), "Clip rectangle wasn't translated properly");
			});
		}

		[TestCase(false)]
		[TestCase(true)]
		public void ClearShouldOnlyAffectClipPath(bool withColor)
		{
			using var bitmap = new Bitmap(100, 100, PixelFormat.Format32bppRgba);
			var clearColor = withColor ? Colors.Red : Colors.Transparent;
			using (var g = new Graphics(bitmap))
			{
				g.FillRectangle(Colors.Lime, 0, 0, 100, 100);
				using var path = GraphicsPath.GetRoundRect(new RectangleF(0, 0, 100, 100), 40);
				g.SetClip(path);
				g.Clear(clearColor);
			}
			var inside = bitmap.GetPixel(50, 50);
			// a transparent pixel's color channels are meaningless
			if (withColor)
				Assert.That(inside, Is.EqualTo(clearColor), "Inside the path should be cleared to the color");
			else
				Assert.That(inside.Ab, Is.EqualTo(0), "Inside the path should be cleared to transparent");
			Assert.That(bitmap.GetPixel(2, 2), Is.EqualTo(Colors.Lime), "Outside the path but inside its bounds should be untouched");
		}

		[Test]
		public void ClipPathShouldRemainAfterClear()
		{
			using var bitmap = new Bitmap(100, 100, PixelFormat.Format32bppRgba);
			using (var g = new Graphics(bitmap))
			{
				g.FillRectangle(Colors.Lime, 0, 0, 100, 100);
				using var path = GraphicsPath.GetRoundRect(new RectangleF(0, 0, 100, 100), 40);
				g.SetClip(path);
				g.Clear();
				g.FillRectangle(Colors.Blue, 0, 0, 100, 100);
			}
			Assert.That(bitmap.GetPixel(50, 50), Is.EqualTo(Colors.Blue), "Inside the path should be drawn");
			Assert.That(bitmap.GetPixel(2, 2), Is.EqualTo(Colors.Lime), "Outside the path should still be clipped");
		}
	}
}
