using NUnit.Framework;

namespace Eto.Test.UnitTests.Forms.Layout
{
	[TestFixture]
	public class PixelLayoutTests : TestBase
	{
		[Test, ManualTest]
		public void SettingChildSizeShouldNotChangePosition()
		{
			ManualForm("Panels should be at all four corners,\ngreen on top, blue on bottom.\nThe boxes should not move when the form is resized", form =>
			{

				var layout = new PixelLayout { Size = new Size(300, 300) };

				var tl = new Panel { BackgroundColor = Colors.Green, Size = new Size(200, 200) };
				layout.Add(tl, 0, 0);

				var tr = new Panel { BackgroundColor = Colors.Green, Size = new Size(200, 200) };
				layout.Add(tr, 200, 0);

				var bl = new Panel { BackgroundColor = Colors.Blue, Size = new Size(200, 200) };
				layout.Add(bl, 0, 200);

				var br = new Panel { BackgroundColor = Colors.Blue, Size = new Size(200, 200) };
				layout.Add(br, 200, 200);

				tl.Size = tr.Size = bl.Size = br.Size = new Size(100, 100);

				return layout;
			});
		}

		[Test, ManualTest]
		public void LabelsShouldGetCorrectSize()
		{
			ManualForm("Labels should end with a period", form =>
			{
				// note: this actually failed only when the form was the initial window, as it calculated its size before it was even shown.
				form.ClientSize = new Size(200, 200);

				var layout = new PixelLayout();
				layout.Add(new Label { Text = "Hello world.", BackgroundColor = Colors.Yellow, TextColor = Colors.Black }, 50, 50);
				layout.Add(new Label { Text = "Bonjour monde.", BackgroundColor = Colors.LightGreen, TextColor = Colors.Black }, 20, 20);
				form.Content = layout;
				return layout;
			});
		}
		
		[Test]
		public void ChildShouldExpandWhenParentAndChildSizeIsExplicitlySet()
		{
			ShownAsync(form =>
			{
				var childPanel = new Panel { ID = "childPanel", Size = new Size(50, 50), BackgroundColor = Colors.Blue };
				
				var panel = new Panel { ID = "panel1", Size = new Size(200, 200), BackgroundColor = Colors.Red };
				panel.Content = childPanel;

				var layout = new PixelLayout();
				layout.Add(panel, 0, 0);

				return layout;
			}, 
			async layout =>
			{
				await WaitUntil(() => layout.FindChild("childPanel")?.Width == layout.FindChild("panel1")?.Width, 1000);
				var panel = layout.FindChild("panel1");
				var childPanel = layout.FindChild("childPanel");
				Assert.That(childPanel, Is.Not.Null, "#1");
				Assert.That(childPanel.Width, Is.EqualTo(panel.Width), "#2");
				Assert.That(childPanel.Height, Is.EqualTo(panel.Width), "#3");
			});
		}

		[Test]
		public void LocationShouldBeRelativeToParent()
		{
			PixelLayout layout = null;
			Panel child = null;
			Shown(form =>
			{
				child = new Panel { Size = new Size(40, 20) };
				layout = new PixelLayout { Size = new Size(200, 50) };
				layout.Add(child, 10, 15);
				// offset the layout from the window's edge
				form.Content = new TableLayout(new TableRow(new Panel { Size = new Size(60, 20) }, layout, null), null);
			}, () =>
			{
				Assert.That(child.Location, Is.EqualTo(new Point(10, 15)));
			});
		}
		
		[TestCase(0, 0)]
		[TestCase(150, 0)]
		[TestCase(0, 100)]
		[TestCase(150, 100)]
		public void ChildTableShouldUseExplicitSizeAndLocation(int x, int y)
		{
			ShownAsync(form =>
			{
				form.ClientSize = new Size(400, 300);
				var table = new TableLayout(new TableRow(new Label { Text = "Text" }));
				table.Size = new Size(200, 150);
				var layout = new PixelLayout();
				layout.Add(table, x, y);
				return layout;
			},
			async layout =>
			{
				var table = layout.Children.First();
				var expected = new Rectangle(x, y, 200, 150);
				await WaitUntil(() => table.Bounds == expected, 1000);
				Assert.That(table.Bounds, Is.EqualTo(expected));
			});
		}
	}
}
