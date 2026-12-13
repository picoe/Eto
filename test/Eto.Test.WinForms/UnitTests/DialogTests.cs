using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.WinForms.UnitTests
{
	[TestFixture]
	public class DialogTests : TestBase
	{
		[Test, InvokeOnUI]
		public void DialogButtonsShouldHonorMinimumSize()
		{
			var okButton = new Button { Text = "OK" };
			var cancelButton = new Button { Text = "Cancel" };
			var customButton = new Button { Text = "Help", MinimumSize = new Size(150, 30) };
			var buttons = new[] { okButton, cancelButton, customButton };
			var sizes = new sd.Size[buttons.Length];
			var minimumSizes = new sd.Size[buttons.Length];

			var dialog = new Dialog { Content = new Button { Text = "Content" } };
			dialog.PositiveButtons.Add(okButton);
			dialog.NegativeButtons.Add(cancelButton);
			dialog.NegativeButtons.Add(customButton);
			dialog.Shown += (sender, e) => Application.Instance.AsyncInvoke(() =>
			{
				// dialog buttons are hosted natively and never loaded, so read the native size
				for (int i = 0; i < buttons.Length; i++)
				{
					var native = buttons[i].ToNative();
					sizes[i] = native.Size;
					var minimumSize = buttons[i].MinimumSize;
					minimumSizes[i] = native.LogicalToDeviceUnits(new sd.Size(minimumSize.Width, minimumSize.Height));
				}
				dialog.Close();
			});
			dialog.ShowModal();

			for (int i = 0; i < buttons.Length; i++)
			{
				Assert.That(sizes[i].Width, Is.GreaterThanOrEqualTo(minimumSizes[i].Width), $"Width of '{buttons[i].Text}'");
				Assert.That(sizes[i].Height, Is.GreaterThanOrEqualTo(minimumSizes[i].Height), $"Height of '{buttons[i].Text}'");
			}
		}

		[Test, InvokeOnUI]
		public void DialogShouldBeWideEnoughForItsButtons()
		{
			var buttons = new[] { new Button { Text = "OK" }, new Button { Text = "Cancel" }, new Button { Text = "Help" } };
			var bounds = new sd.Rectangle[buttons.Length];
			var clientWidths = new int[buttons.Length];

			// content narrower than the buttons
			var dialog = new Dialog { Content = new Label { Text = "Hi" } };
			dialog.PositiveButtons.Add(buttons[0]);
			dialog.NegativeButtons.Add(buttons[1]);
			dialog.NegativeButtons.Add(buttons[2]);
			dialog.Shown += (sender, e) => Application.Instance.AsyncInvoke(() =>
			{
				for (int i = 0; i < buttons.Length; i++)
				{
					var native = buttons[i].ToNative();
					bounds[i] = native.Bounds;
					clientWidths[i] = native.Parent.ClientSize.Width;
				}
				dialog.Close();
			});
			dialog.ShowModal();

			for (int i = 0; i < buttons.Length; i++)
			{
				Assert.That(bounds[i].Left, Is.GreaterThanOrEqualTo(0), $"Left of '{buttons[i].Text}'");
				Assert.That(bounds[i].Right, Is.LessThanOrEqualTo(clientWidths[i]), $"Right of '{buttons[i].Text}'");
			}
		}
	}
}
