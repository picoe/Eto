using Eto.Forms.ThemedControls;
using NUnit.Framework;

namespace Eto.Test.UnitTests.Forms.Controls
{
	[TestFixture]
	public class StepperTests : TestBase
	{
		[Test]
		public void ValidDirectionShouldRoundTrip()
		{
			Invoke(() =>
			{
				var stepper = new Stepper();
				Assert.That(stepper.ValidDirection, Is.EqualTo(StepperValidDirections.Both));
				stepper.ValidDirection = StepperValidDirections.Up;
				Assert.That(stepper.ValidDirection, Is.EqualTo(StepperValidDirections.Up));
				stepper.ValidDirection = StepperValidDirections.None;
				Assert.That(stepper.Enabled, Is.True, "Enabled should still report what the user set");
			});
		}

		[Test]
		public void StepEventShouldFire()
		{
			Invoke(() =>
			{
				var stepper = new Stepper();
				StepperDirection? dir = null;
				stepper.Step += (sender, e) => dir = e.Direction;
				Stepper.StepEvent.Raise(stepper, new StepperEventArgs(StepperDirection.Down));
				Assert.That(dir, Is.EqualTo(StepperDirection.Down));
			});
		}

		[Test]
		public void ThemedStepperShouldFireStepWhenButtonClicked()
		{
			Invoke(() =>
			{
				var stepper = new Stepper(); // attach the platform handler's event first
				stepper.Step += (sender, e) => { };

				var old = Platform.Instance.Find(typeof(Stepper));
				Platform.Instance.AddHandler<Stepper>(() => new ThemedStepperHandler());
				try
				{
					var themed = new Stepper();
					Assert.That(themed.Handler, Is.InstanceOf<ThemedStepperHandler>());
					StepperDirection? dir = null;
					themed.Step += (sender, e) => dir = e.Direction;
					var panel = (Panel)((ThemedStepperHandler)themed.Handler).Control;
					var up = panel.Children.OfType<Button>().First(r => r.Text == ((ThemedStepperHandler)themed.Handler).UpText);
					up.PerformClick();
					Assert.That(dir, Is.EqualTo(StepperDirection.Up));
				}
				finally
				{
					Platform.Instance.Add(typeof(Stepper), old);
				}
			});
		}
	}
}
