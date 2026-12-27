using NUnit.Framework;
namespace Eto.Test.UnitTests.Forms.Controls
{
	[TestFixture]
	public class DocumentControlTests : TestBase
	{
		[Test]
		public void LogicalParentShouldChangeWhenAddedOrRemoved()
		{
			Invoke(() =>
			{
				var ctl = new DocumentControl();
				var child = new Panel { Size = new Size(100, 100) };
				var page = new DocumentPage(child);
				Assert.That(child.Parent, Is.EqualTo(page), "#1");
				ctl.Pages.Add(page);
				Assert.That(ctl, Is.EqualTo(page.Parent), "#2");
				ctl.Pages.RemoveAt(0);
				Assert.That(page.Parent, Is.Null, "#3");
				page.Content = null;
				Assert.That(child.Parent, Is.Null, "#4");
			});
		}

		[Test]
		public void LoadedEventsShouldPropegate()
		{
			Panel child1 = null;
			Panel child2 = null;
			DocumentPage page1 = null;
			DocumentPage page2 = null;

			Shown(form =>
			{
				var ctl = new DocumentControl();

				child1 = new Panel { Size = new Size(100, 100) };
				ctl.Pages.Add(page1 = new DocumentPage(child1) { Text = "Page 1" });

				Assert.That(child1.Loaded, Is.False, "#1");

				child2 = new Panel { Size = new Size(100, 100) };
				ctl.Pages.Add(page2 = new DocumentPage(child2));

				Assert.That(child2.Loaded, Is.False, "#2");
				return ctl;
			}, ctl =>
			{
				Assert.That(child1.Loaded, Is.True, "#3");
				page1.Content = new Panel();
				Assert.That(child1.Loaded, Is.False, "#4");

				ctl.SelectedIndex = 1;

				Assert.That(child2.Loaded, Is.True, "#5");
				ctl.Pages.RemoveAt(1);
				Assert.That(child2.Loaded, Is.False, "#6");
				Assert.That(page2.Loaded, Is.False, "#7");
			});
		}

		[Test]
		public void ChangingSelectedPagePropertiesShouldNotReloadContent()
		{
			TextBox textBox = null;
			DocumentPage page = null;
			var unloadCount = 0;

			Shown(form =>
			{
				textBox = new TextBox();
				textBox.UnLoad += (sender, e) => unloadCount++;
				page = new DocumentPage(new StackLayout { Items = { new TextBox(), textBox } }) { Text = "Page 1" };

				var ctl = new DocumentControl();
				ctl.Pages.Add(page);
				ctl.Pages.Add(new DocumentPage(new Panel()) { Text = "Page 2" });
				return ctl;
			}, ctl =>
			{
				textBox.Focus();
				var hadFocus = textBox.HasFocus;

				page.Text = "Page 1*";
				Assert.That(unloadCount, Is.EqualTo(0), "#1 Text");
				page.HasUnsavedChanges = true;
				Assert.That(unloadCount, Is.EqualTo(0), "#2 HasUnsavedChanges");
				page.Closable = false;
				Assert.That(unloadCount, Is.EqualTo(0), "#3 Closable");
				page.Image = TestIcons.TestImage;
				Assert.That(unloadCount, Is.EqualTo(0), "#4 Image");

				Assert.That(textBox.Loaded, Is.True, "#5");
				Assert.That(textBox.HasFocus, Is.EqualTo(hadFocus), "#6");

				// replacing the content still loads and unloads
				var newContent = new Panel();
				page.Content = newContent;
				Assert.That(unloadCount, Is.EqualTo(1), "#7");
				Assert.That(newContent.Loaded, Is.True, "#8");
			});
		}
	}
}
