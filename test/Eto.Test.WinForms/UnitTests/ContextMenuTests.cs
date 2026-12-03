using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.WinForms.UnitTests
{
	[TestFixture]
	public class ContextMenuTests : TestBase
	{
		static swf.RightToLeft ShowAndGetDirection(ContextMenu menu, Action show)
		{
			var strip = (swf.ContextMenuStrip)menu.ControlObject;
			show();
			try
			{
				return strip.RightToLeft;
			}
			finally
			{
				strip.Close();
			}
		}

		[Test]
		public void ContextMenuShouldUseDirectionOfControl()
		{
			Panel rtlPanel = null, ltrPanel = null;
			ContextMenu menu = null;
			Shown(form =>
			{
				menu = new ContextMenu { Items = { new ButtonMenuItem { Text = "Item" } } };
				ltrPanel = new Panel { LayoutDirection = LayoutDirection.LeftToRight, Size = new Size(100, 50), ContextMenu = menu };
				rtlPanel = new Panel { LayoutDirection = LayoutDirection.RightToLeft, Size = new Size(200, 100), Content = ltrPanel };
				form.Content = new TableLayout(rtlPanel);
			}, () =>
			{
				Assert.That(ShowAndGetDirection(menu, () => menu.Show(rtlPanel)), Is.EqualTo(swf.RightToLeft.Yes), "Shown for a right-to-left control");
				Assert.That(ShowAndGetDirection(menu, () => menu.Show(ltrPanel)), Is.EqualTo(swf.RightToLeft.No), "Shown for a left-to-right control inside a right-to-left one");
				Assert.That(ShowAndGetDirection(menu, () => menu.Show(rtlPanel)), Is.EqualTo(swf.RightToLeft.Yes), "Shown for a right-to-left control again");

				// what WinForms does when the control's context menu is opened with the mouse or keyboard
				var strip = (swf.ContextMenuStrip)menu.ControlObject;
				Assert.That(ShowAndGetDirection(menu, () => strip.Show((swf.Control)rtlPanel.ControlObject, new sd.Point(10, 10))), Is.EqualTo(swf.RightToLeft.Yes), "Opened natively on a right-to-left control in a left-to-right parent");
				Assert.That(ShowAndGetDirection(menu, () => strip.Show((swf.Control)ltrPanel.ControlObject, new sd.Point(10, 10))), Is.EqualTo(swf.RightToLeft.No), "Opened natively on a left-to-right control in a right-to-left parent");
				ltrPanel.LayoutDirection = LayoutDirection.Inherit;
				Assert.That(ShowAndGetDirection(menu, () => strip.Show((swf.Control)ltrPanel.ControlObject, new sd.Point(10, 10))), Is.EqualTo(swf.RightToLeft.Yes), "Opened natively on a control inheriting right-to-left");

				var expected = Application.Instance.EffectiveLayoutDirection == LayoutDirection.RightToLeft ? swf.RightToLeft.Yes : swf.RightToLeft.No;
				Assert.That(ShowAndGetDirection(menu, () => menu.Show()), Is.EqualTo(expected), "Shown without a control uses the application's direction");
			});
		}
	}
}
