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
			Shown(form =>
			{
				form.Topmost = true;
				return new Panel { Size = new Size(100, 100), BackgroundColor = Colors.Red };
			},
			panel =>
			{
				var location = panel.PointToScreen(PointF.Empty);
				var screen = Screen.FromPoint(location);
				var rect = new RectangleF(location - screen.Bounds.Location, new SizeF(100, 100));

				var image = screen.GetImage(rect) as Bitmap;

				Assert.That(image, Is.Not.Null);
				var pixelSize = Size.Ceiling(rect.Size * screen.LogicalPixelSize);
				Assert.That(image.Size, Is.EqualTo(pixelSize), "image should have the screen's actual pixels");
				Assert.That(image.GetPixel(pixelSize.Width / 2, pixelSize.Height / 2), Is.EqualTo(Colors.Red));
			});
		}
	}
}
