#if GTK3
using System.Threading.Tasks;
using Eto.Test.UnitTests;
using NUnit.Framework;
using g = Gtk;

namespace Eto.Test.Gtk.UnitTests
{
	[TestFixture]
	public class PopoverTests : TestBase
	{
		// A modal popover grabs input until it is unmapped. If its window goes away while it is open or still
		// animating closed, the stale grab would swallow all input to the application.
		[TestCase(false)]
		[TestCase(true)]
		public void ClosingTheWindowShouldReleaseTheGrab(bool closePopoverFirst) => Async(async () =>
		{
			var form = new Form();
			var anchor = new Button { Text = "Anchor" };
			form.Content = new TableLayout { Padding = 200, Rows = { anchor } };
			var formShown = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			form.Shown += (sender, e) => formShown.TrySetResult(true);
			var formClosed = form.ShowAsync();
			await formShown.Task;

			using var popover = new Popover { Content = new Label { Text = "Popover content" } };
			var shown = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			popover.Shown += (sender, e) => shown.TrySetResult(true);
			popover.Show(anchor);
			await shown.Task;
			Assert.That(g.Grab.Current, Is.SameAs(popover.ControlObject), "#1 The popover should grab input while shown");

			if (closePopoverFirst)
				popover.Close();
			form.Close();
			await formClosed;

			Assert.That(g.Grab.Current, Is.Null, "#2 The grab should be released once the window has closed");
		});
	}
}
#endif
