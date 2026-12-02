using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.Mac.UnitTests
{
	[TestFixture]
	public class LayoutDirectionTests : TestBase
	{
		static readonly IntPtr selUserInterfaceLayoutDirection = Selector.GetHandle("userInterfaceLayoutDirection");

		// read natively, as monomac doesn't bind it for NSMenu
		static bool IsRightToLeft(NSMenu menu) => (long)Eto.Mac.Messaging.IntPtr_objc_msgSend(menu.Handle, selUserInterfaceLayoutDirection) == (long)NSUserInterfaceLayoutDirection.RightToLeft;

		/// <summary>
		/// The usual startup order: the direction is set before the window that installs the menu bar is shown.
		/// </summary>
		[Test]
		public void MenuBarInstalledAfterSettingApplicationDirectionShouldUseIt()
		{
			var app = Application.Instance;
			var other = LayoutDirection.RightToLeft;
			NSMenu menu = null;
			NSWindow window = null;
			ShownAsync(form =>
			{
				other = app.EffectiveLayoutDirection == LayoutDirection.RightToLeft ? LayoutDirection.LeftToRight : LayoutDirection.RightToLeft;
				app.LayoutDirection = other;
				var menuBar = new MenuBar { Items = { new SubMenuItem { Text = "Test", Items = { new ButtonMenuItem { Text = "Item" } } } } };
				form.Menu = menuBar;
				menu = (NSMenu)menuBar.ControlObject;
				window = (NSWindow)form.ControlObject;
			}, async () =>
			{
				try
				{
					// the menu is only installed for the key window, which needs the app to be active
					NSApplication.SharedApplication.ActivateIgnoringOtherApps(true);
					window.MakeKeyAndOrderFront(window);
					for (int i = 0; i < 20 && NSApplication.SharedApplication.MainMenu != menu; i++)
						await Task.Delay(100);
					Assert.That(NSApplication.SharedApplication.MainMenu, Is.SameAs(menu), "The form's menu should be installed");
					var expected = other == LayoutDirection.RightToLeft;
					Assert.That(IsRightToLeft(menu), Is.EqualTo(expected), "Menu bar");
					for (nint i = 0; i < menu.Count; i++)
					{
						var item = menu.ItemAt(i);
						if (item.Submenu != null)
							Assert.That(IsRightToLeft(item.Submenu), Is.EqualTo(expected), $"Submenu {item.Title}");
					}
				}
				finally
				{
					app.LayoutDirection = LayoutDirection.Inherit;
				}
			});
		}
	}
}
