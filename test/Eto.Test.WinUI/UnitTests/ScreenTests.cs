using Eto.Drawing;
using Eto.Forms;
using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.WinUI.UnitTests
{
	[TestFixture]
	public class ScreenTests : TestBase
	{
		[Test]
		public void GetImageShouldCaptureScreenContents()
		{
			ShownAsync(form =>
			{
				form.Topmost = true;
				return new Panel { Size = new Size(100, 100), BackgroundColor = Colors.Red };
			},
			async panel =>
			{
				var location = panel.PointToScreen(PointF.Empty);
				var screen = Screen.FromPoint(location);
				var rect = new RectangleF(location - screen.Bounds.Location, new SizeF(100, 100));
				var pixelSize = Size.Ceiling(rect.Size * screen.LogicalPixelSize);

				// Shown doesn't mean the window's first frame is on the screen yet
				Bitmap image = null;
				await WaitUntil(() =>
				{
					image = screen.GetImage(rect) as Bitmap;
					return image?.GetPixel(pixelSize.Width / 2, pixelSize.Height / 2) == Colors.Red;
				}, 2000);

				Assert.That(image, Is.Not.Null);
				Assert.That(image.Size, Is.EqualTo(pixelSize), "image should have the screen's actual pixels");
				Assert.That(image.GetPixel(pixelSize.Width / 2, pixelSize.Height / 2), Is.EqualTo(Colors.Red));
			});
		}
	}
}
