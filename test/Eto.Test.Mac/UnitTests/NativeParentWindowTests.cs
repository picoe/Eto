using Eto.Test.UnitTests;
using NUnit.Framework;
namespace Eto.Test.Mac.UnitTests
{
	[TestFixture]
	public class NativeParentWindowTests : TestBase
	{
		[Test]
		public void ControlInNativeWindowShouldReturnParentWindow()
		{
			Invoke(() =>
			{
				var nswindow = new NSWindow();
				var panel = new Panel();

				nswindow.ContentView = panel.ToNative(true);

				var parentWindow = panel.ParentWindow;
				Assert.That(parentWindow, Is.Not.Null, "#1");
				Assert.That(nswindow, Is.SameAs(parentWindow.ControlObject), "#2");
			});
		}

		// a native window's delegate isn't Eto's, so owned forms can't cancel it closing, but they should still close with it
		[Test]
		public void ClosingNativeOwnerShouldCloseOwnedForms() => Async(async () =>
		{
			var nswindow = new NSWindow(new CGRect(100, 100, 300, 300), NSWindowStyle.Titled, NSBackingStore.Buffered, false);
#if Mac64
			nswindow.ReleasedWhenClosed = false;
#endif
			var owner = nswindow.ToEtoWindow();
			var owned = new Form { ClientSize = new Size(100, 100), Owner = owner };
			try
			{
				var events = new List<string>();
				owner.Closed += (sender, e) => events.Add("owner.Closed");
				owned.Closing += (sender, e) => events.Add("owned.Closing");
				owned.Closed += (sender, e) => events.Add("owned.Closed");

				nswindow.MakeKeyAndOrderFront(nswindow);

				var ownedShown = WaitEventAsync<EventArgs>(h => owned.Shown += h);
				var ownedClosed = owned.ShowAsync();
				await ownedShown;

				nswindow.Close();
				await Task.WhenAny(ownedClosed, Task.Delay(1000));

				Assert.That(ownedClosed.IsCompleted, Is.True, "#1 The owned form should close along with its native owner");
				Assert.That(owned.Visible, Is.False, "#2 The owned form should be hidden");
				Assert.That(events, Is.EqualTo(new[] { "owned.Closing", "owned.Closed", "owner.Closed" }), "#3 The owned form should be told, and close before its owner");
			}
			finally
			{
				if (owned.Loaded)
					await CloseAsync(owned);
				nswindow.Close();
			}
		});

		[Test, ManualTest]
		public void DialogShouldAllowAttachingToNativeWindow()
		{
			bool passed = false;
			var ev = new ManualResetEvent(false);
			Invoke(() =>
			{
				var nswindow = new NSWindow(new CGRect(100, 100, 300, 300), NSWindowStyle.Titled, NSBackingStore.Buffered, false);
#if Mac64
				nswindow.ReleasedWhenClosed = false;
#endif

				var showDialog = new Button { Text = "Show Attached Dialog" };
				showDialog.Click += (sender, e) =>
				{
					var dlg = new Dialog();
					dlg.DisplayMode = DialogDisplayMode.Attached;

					var closeButton = new Button { Text = "Close" };
					closeButton.Click += (sender2, e2) => dlg.Close();

					dlg.Content = new StackLayout
					{
						Padding = 10,
						Spacing = 10,
						Items = {
							"This should show as attached",
							closeButton
						}
					};

					dlg.ShowModal(showDialog);
				};

				var passButton = new Button { Text = "Pass" };
				passButton.Click += (sender, e) =>
				{
					passed = true;
					nswindow.Close();
					ev.Set();
				};
				var failButton = new Button { Text = "Fail" };
				failButton.Click += (sender, e) =>
				{
					passed = false;
					nswindow.Close();
					ev.Set();
				};

				var panel = new StackLayout
				{
					Items = {
						new Panel { Padding = 20, Content = showDialog },
						TableLayout.Horizontal(failButton, passButton)
					}
				};

				nswindow.ContentView = panel.ToNative(true);

				var parentWindow = panel.ParentWindow;

				nswindow.MakeKeyAndOrderFront(nswindow);
			});
			ev.WaitOne();
			Assert.That(passed, Is.True);
		}
	}
}
