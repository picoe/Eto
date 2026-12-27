using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.WinForms.UnitTests
{
	[TestFixture]
	public class MenuItemTests : TestBase
	{
		[TestCase(Keys.Comma, swf.Keys.Oemcomma)]
		[TestCase(Keys.Period, swf.Keys.OemPeriod)]
		[TestCase(Keys.LeftBracket, swf.Keys.OemOpenBrackets)]
		[InvokeOnUI]
		public void PunctuationShortcutShouldDisplayItsSymbolAndKeepTheNativeBinding(Keys key, swf.Keys nativeKey)
		{
			using var item = new ButtonMenuItem { Shortcut = Keys.Control | key };
			var native = (swf.ToolStripMenuItem)item.ControlObject;

			Assert.That(native.ShortcutKeys, Is.EqualTo(swf.Keys.Control | nativeKey));
			Assert.That(native.ShortcutKeyDisplayString, Is.EqualTo(item.Shortcut.ToShortcutString()));

			item.Shortcut = Keys.Control | Keys.A;
			Assert.That(native.ShortcutKeyDisplayString, Is.Null.Or.Empty);
		}

		[Test, InvokeOnUI]
		public void ClearingACustomShortcutShouldClearItsDisplayString()
		{
			using var item = new ButtonMenuItem { Shortcut = Keys.Application | Keys.E };
			var native = (swf.ToolStripMenuItem)item.ControlObject;
			Assert.That(native.ShortcutKeyDisplayString, Is.EqualTo(item.Shortcut.ToShortcutString()));

			item.Shortcut = Keys.None;
			Assert.That(native.ShortcutKeyDisplayString, Is.Null.Or.Empty);
		}
	}
}
