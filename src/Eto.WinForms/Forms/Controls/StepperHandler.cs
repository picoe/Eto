namespace Eto.WinForms.Forms.Controls
{
	public class StepperHandler : WindowsControl<StepperHandler.EtoUpDown, Stepper, Control.ICallback>
	{
		public class EtoUpDown : swf.UpDownBase
		{
			public event EventHandler DownButtonClicked;
			public event EventHandler UpButtonClicked;

			public override void DownButton()
			{
				DownButtonClicked?.Invoke(this, EventArgs.Empty);
			}

			public override void UpButton()
			{
				UpButtonClicked?.Invoke(this, EventArgs.Empty);
			}

			protected override sd.Size DefaultSize => new sd.Size(18, base.DefaultSize.Height);

			protected override void UpdateEditText()
			{
				
			}
		}

		public StepperHandler()
		{
			Control = new EtoUpDown();
			Control.InterceptArrowKeys = true;
			Control.Padding = new swf.Padding(0);
			Control.ReadOnly = true;
			var upDownEdit = Control.GetType().GetField("upDownEdit", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(Control) as swf.Control;
			//var upDownButtons = Control.GetType().GetField("upDownButtons", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(Control) as swf.Control;
			upDownEdit.Visible = false;
		}

		public override Action<Stepper> GetEvent(object evt)
		{
			if (evt == Stepper.StepEvent)
				return c =>
				{
					var h = (StepperHandler)c.Handler;
					h.Control.DownButtonClicked += (sender, e) => Stepper.StepEvent.Raise(c, new StepperEventArgs(StepperDirection.Down));
					h.Control.UpButtonClicked += (sender, e) => Stepper.StepEvent.Raise(c, new StepperEventArgs(StepperDirection.Up));
				};
			return base.GetEvent(evt);
		}


	}
}
