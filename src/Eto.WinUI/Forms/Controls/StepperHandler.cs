using Eto.WinUI.CustomControls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Eto.WinUI.Forms.Controls;

public class StepperHandler : WinUIControl<SpinButton, Stepper, Control.ICallback>
{
	public override Action<Stepper, object> SetProperty(object property)
	{
		if (property == Stepper.ValidDirectionProperty)
			return (c, value) =>
			{
				var h = (StepperHandler)c.Handler;
				var dir = (StepperValidDirections)value;
				h.Control.UpEnabled = dir.HasFlag(StepperValidDirections.Up);
				h.Control.DownEnabled = dir.HasFlag(StepperValidDirections.Down);
			};
		return base.SetProperty(property);
	}

	protected override SpinButton CreateControl() => new();
}
