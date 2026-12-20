namespace Eto.Mac.Forms.Controls
{
	public class StepperHandler : MacControl<NSStepper, Stepper, Control.ICallback>
	{
		public class EtoStepper : NSStepper, IMacControl
		{
			public WeakReference WeakHandler { get; set; }

			public EtoStepper()
			{
				MinValue = 0;
				MaxValue = 2;
			}
		}

		protected override bool DefaultUseAlignmentFrame => true;

		protected override NSStepper CreateControl() => new EtoStepper();

		static StepperHandler trackingHandler;

		public override MouseEventArgs TriggerMouseDown(NSObject obj, IntPtr sel, NSEvent theEvent)
		{
			// AppKit can deliver a delayed mouse down from within a stepper's tracking loop, and it throws if
			// another stepper starts auto-repeating then, so ignore it while the native tracking is running.
			if (trackingHandler?.SuppressMouseEvents > 0)
				return null;

			var oldTrackingHandler = trackingHandler;
			trackingHandler = this;
			try
			{
				return base.TriggerMouseDown(obj, sel, theEvent);
			}
			finally
			{
				trackingHandler = oldTrackingHandler;
			}
		}

		void UpdateState()
		{
			switch (Widget.ValidDirection)
			{
				case StepperValidDirections.Both:
					Control.ValueWraps = true;
					Control.MaxValue = 2;
					Control.IntValue = 0;
					break;
				case StepperValidDirections.Up:
					Control.ValueWraps = false;
					Control.MaxValue = 1;
					Control.IntValue = 0;
					break;
				case StepperValidDirections.Down:
					Control.ValueWraps = false;
					Control.MaxValue = 1;
					Control.IntValue = 1;
					break;
				case StepperValidDirections.None:
					Control.ValueWraps = false;
					Control.MaxValue = 0;
					break;
			}
			SetEnabled();
		}

		protected override bool ControlEnabled
		{
			get => base.ControlEnabled;
			set => base.ControlEnabled = value && Widget.ValidDirection != StepperValidDirections.None;
		}

		StepperDirection? GetDirection()
		{
			switch (Widget.ValidDirection)
			{
				case StepperValidDirections.Both:
					var dir = Control.IntValue == 1 ? StepperDirection.Up : StepperDirection.Down;
					Control.IntValue = 0;
					return dir;
				case StepperValidDirections.Up:
					if (Control.IntValue == 1)
					{
						Control.IntValue = 0;
						return StepperDirection.Up;
					}
					break;
				case StepperValidDirections.Down:
					if (Control.IntValue == 0)
					{
						Control.IntValue = 1;
						return StepperDirection.Down;
					}
					break;
			}
			return null;
		}

		public override Action<Stepper, object> SetProperty(object property)
		{
			if (property == Stepper.ValidDirectionProperty)
				return SetValidDirection;

			return base.SetProperty(property);
		}

		static void SetValidDirection(Stepper c, object value)
		{
			(c.Handler as StepperHandler)?.UpdateState();
		}

		public override Action<Stepper> GetEvent(object evt)
		{
			if (evt == Stepper.StepEvent)
				return AttachStepEvent;

			return base.GetEvent(evt);
		}

		static void AttachStepEvent(Stepper c)
		{
			var h = c.Handler as StepperHandler;
			h.Control.Activated += Control_Activated;
		}

		static void Control_Activated(object sender, EventArgs e)
		{
			var h = GetHandler(sender) as StepperHandler;
			if (h == null)
				return;
			var dir = h.GetDirection();
			if (dir != null)
				Stepper.StepEvent.Raise(h.Widget, new StepperEventArgs(dir.Value));
		}
	}
}
