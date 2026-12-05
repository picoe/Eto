using System.Runtime.InteropServices;
using Eto.Forms;
using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.WinUI.UnitTests
{
	[TestFixture]
	public class WindowIconTests : TestBase
	{
		const int WM_GETICON = 0x007F;
		const int ICON_SMALL = 0;
		const int ICON_BIG = 1;

		[DllImport("user32.dll")]
		static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

		[Test]
		public void IconShouldBeSetOnNativeWindow()
		{
			Shown(form =>
			{
				form.Icon = TestIcons.EtoIcon;
				return new Panel();
			},
			panel =>
			{
				var hwnd = panel.ParentWindow.NativeHandle;
				Assert.That(SendMessage(hwnd, WM_GETICON, (IntPtr)ICON_SMALL, IntPtr.Zero), Is.Not.EqualTo(IntPtr.Zero), "small icon");
				Assert.That(SendMessage(hwnd, WM_GETICON, (IntPtr)ICON_BIG, IntPtr.Zero), Is.Not.EqualTo(IntPtr.Zero), "big icon");
			});
		}

		[Test]
		public void IconShouldBeApplicationIconWhenNotSet()
		{
			Invoke(() =>
			{
				var applicationIcon = Application.Instance.Icon;
				if (applicationIcon == null)
					Assert.Ignore("The executable has no icon");
				var form = new Form();
				try
				{
					Assert.That(form.Icon, Is.Not.Null);
					Assert.That(form.Icon.Frames.Select(r => r.PixelSize), Is.EqualTo(applicationIcon.Frames.Select(r => r.PixelSize)));
				}
				finally
				{
					form.Close();
				}
			});
		}
	}
}
