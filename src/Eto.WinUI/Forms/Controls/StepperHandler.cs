using Eto.WinUI.CustomControls;

namespace Eto.WinUI.Forms.Controls;

public class StepperHandler : WinUIControl<EtoButtonSpinner, Stepper, Stepper.ICallback>, Stepper.IHandler
{
	public StepperValidDirections ValidDirection
	{
		get
		{
			var direction = StepperValidDirections.None;
			if (Control.ValidSpinDirection.HasFlag(ValidSpinDirections.Increase))
				direction |= StepperValidDirections.Up;
			if (Control.ValidSpinDirection.HasFlag(ValidSpinDirections.Decrease))
				direction |= StepperValidDirections.Down;
			return direction;
		}
		set
		{
			var direction = ValidSpinDirections.None;
			if (value.HasFlag(StepperValidDirections.Up))
				direction |= ValidSpinDirections.Increase;
			if (value.HasFlag(StepperValidDirections.Down))
				direction |= ValidSpinDirections.Decrease;
			Control.ValidSpinDirection = direction;
		}
	}

	protected override EtoButtonSpinner CreateControl() => new() { Handler = this, ShowContentArea = false };

	public override void AttachEvent(string id)
	{
		switch (id)
		{
			case Stepper.StepEvent:
				Control.Spin += (sender, e) => Callback.OnStep(Widget, new StepperEventArgs(
					e.Direction == SpinDirection.Increase ? StepperDirection.Up : StepperDirection.Down));
				break;
			default:
				base.AttachEvent(id);
				break;
		}
	}
}
