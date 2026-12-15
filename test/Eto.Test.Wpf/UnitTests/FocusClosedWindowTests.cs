using System.Windows.Interop;
using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.Wpf.UnitTests;

[TestFixture]
public class FocusClosedWindowTests : TestBase
{
	const int WM_SETFOCUS = 0x0007;

	// Win32 SetFocus delivers WM_SETFOCUS before returning, so the window can be closed while WPF is still focusing it.
	[Test]
	public void FocusShouldNotCrashWhenWindowClosesWhileGettingFocus() => Async(async () =>
	{
		var form = new Form
		{
			ShowActivated = false,
			CanFocus = true,
			WindowStyle = WindowStyle.None,
			Content = new Panel { Size = new Size(100, 100) }
		};
		form.Show();
		await Task.Delay(100);

		var source = (HwndSource)sw.PresentationSource.FromVisual(form.ToNative());
		var closedInHook = false;
		source.AddHook((IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
		{
			if (msg == WM_SETFOCUS && !closedInHook)
			{
				closedInHook = true;
				form.Close();
			}
			return IntPtr.Zero;
		});

		Assert.DoesNotThrow(() => form.Focus(), "#1");
		Assert.That(closedInHook, Is.True, "#2 the window should have been closed while getting focus");
	});
}
