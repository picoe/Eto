namespace Eto.Wpf.Forms.Controls
{
	public class StepperHandler : WpfControl<EtoButtonSpinner, Stepper, Control.ICallback>
	{
		public StepperHandler()
		{
			Control = new EtoButtonSpinner
			{
				ShowContentArea = false
			};
		}

		public override Func<Stepper, object> GetProperty(object property)
		{
			if (property == Stepper.ValidDirectionProperty)
				return c => ((StepperHandler)c.Handler).Control.ValidSpinDirection.ToEto();
			return base.GetProperty(property);
		}

		public override Action<Stepper, object> SetProperty(object property)
		{
			if (property == Stepper.ValidDirectionProperty)
				return (c, value) => ((StepperHandler)c.Handler).Control.ValidSpinDirection = ((StepperValidDirections)value).ToWpf();
			return base.SetProperty(property);
		}

		public override Action<Stepper> GetEvent(object evt)
		{
			if (evt == Stepper.StepEvent)
				return c => ((StepperHandler)c.Handler).Control.Spin += (sender, e) => Stepper.StepEvent.Raise(c, new StepperEventArgs(e.Direction == SpinDirection.Increase ? StepperDirection.Up : StepperDirection.Down));
			return base.GetEvent(evt);
		}
	}
}
