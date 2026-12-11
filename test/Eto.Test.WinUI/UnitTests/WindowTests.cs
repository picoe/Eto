using System;
using System.Threading.Tasks;
using Eto.Drawing;
using Eto.Forms;
using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.WinUI.UnitTests
{
	[TestFixture]
	public class WindowTests : TestBase
	{
		static async Task<WeakReference> ShowAndCloseAsync(bool show)
		{
			var form = new Form { ClientSize = new Size(200, 200), Content = new TextBox() };
			if (show)
			{
				var shown = new TaskCompletionSource<bool>();
				form.Shown += (sender, e) => shown.TrySetResult(true);
				form.Show();
				await shown.Task;
			}
			form.Close();
			return new WeakReference(form);
		}

		[TestCase(true)]
		[TestCase(false)]
		public void ClosedFormShouldBeCollected(bool show) => Async(async () =>
		{
			var reference = await ShowAndCloseAsync(show);
			for (int i = 0; i < 10 && reference.IsAlive; i++)
			{
				// WinUI lets go of a closed window's references asynchronously
				await Task.Delay(100);
				GC.Collect();
				GC.WaitForPendingFinalizers();
				GC.Collect();
			}
			Assert.That(reference.IsAlive, Is.False, "Closed form should not be kept alive");
		});
	}
}
