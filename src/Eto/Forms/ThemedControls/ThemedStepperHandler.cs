namespace Eto.Forms.ThemedControls;

/// <summary>
/// Themed version of the <see cref="Stepper"/> control for platforms that have no support for such a control.
/// </summary>
/// <remarks>
/// Currently used for Gtk and WinForms.  Mac and Wpf Toolkit have controls that have this functionality.
/// 
/// To use this implementation for all platforms, add this before you start your app:
/// <code>
/// Platform.Detect.AddHandler&lt;Stepper&gt;(() => new Eto.Forms.ThemedControls.ThemedStepperHandler());
/// </code>
/// </remarks>
public class ThemedStepperHandler : ThemedControlHandler<Panel, Stepper, Control.ICallback>
{
	StepperValidDirections validDirection = StepperValidDirections.Both;
	Font font = SystemFonts.Default(4);
	Button upButton;
	Button downButton;
	Orientation orientation = Orientation.Vertical;

	/// <summary>
	/// Gets or sets the text for the up/increase button
	/// </summary>
	public string UpText
	{
		get { return upButton.Text; }
		set { upButton.Text = value; }
	}

	/// <summary>
	/// Gets or sets the text for the down/decrease button
	/// </summary>
	public string DownText
	{
		get { return downButton.Text; }
		set { downButton.Text = value; }
	}

	/// <summary>
	/// Gets or sets the font for the text in the buttons
	/// </summary>
	public Font Font
	{
		get { return font; }
		set
		{
			font = value;
			upButton.Font = font;
			downButton.Font = font;
		}
	}

	/// <summary>
	/// Initializes a new instance of the ThemedStepperHandler
	/// </summary>
	public ThemedStepperHandler()
	{
		upButton = new Button { Text = "\u25B2", MinimumSize = Size.Empty, Font = font };
		downButton = new Button { Text = "\u25BC", MinimumSize = Size.Empty, Font = font };

		Control = new Panel { Height = 28, Width = 17 };
		Setup();
	}

	/// <summary>
	/// Gets or sets a value indicating whether the user can get to the stepper buttons using the tab key.
	/// </summary>
	/// <value><c>true</c> to include the buttons in the tab order (the default); <c>false</c> to skip them.</value>
	public override bool TabStop
	{
		get { return upButton.TabStop; }
		set { upButton.TabStop = downButton.TabStop = value; }
	}

	/// <summary>
	/// Gets or sets the orientation of the stepper
	/// </summary>
	[DefaultValue(Orientation.Vertical)]
	public Orientation Orientation
	{
		get { return orientation; }
		set
		{
			if (orientation != value)
			{
				orientation = value;
				Setup();
			}
		}
	}

	void Setup()
	{
		if (Orientation == Orientation.Vertical)
			Control.Content = new TableLayout(true, upButton, downButton);
		else
			Control.Content = TableLayout.HorizontalScaled(downButton, upButton);
	}

	/// <summary>
	/// Gets or sets the valid directions for the stepper
	/// </summary>
	public StepperValidDirections ValidDirection
	{
		get { return validDirection; }
		set
		{
			if (validDirection != value)
			{
				validDirection = value;
				UpdateButtonState();
			}
		}
	}

	/// <summary>
	/// Gets or sets a value indicating that the control is enabled
	/// </summary>
	public override bool Enabled
	{
		get { return base.Enabled; }
		set
		{
			base.Enabled = value;
			UpdateButtonState();
		}
	}

	void UpdateButtonState()
	{
		upButton.Enabled = Enabled && validDirection.HasFlag(StepperValidDirections.Up);
		downButton.Enabled = Enabled && validDirection.HasFlag(StepperValidDirections.Down);
	}

	/// <summary>
	/// Gets the delegate that sets the specified property on the native control
	/// </summary>
	public override Action<Stepper, object> SetProperty(object property)
	{
		if (property == Stepper.ValidDirectionProperty)
			return SetValidDirection;
		return base.SetProperty(property);
	}

	static void SetValidDirection(Stepper c, object value)
	{
		if (c.Handler is ThemedStepperHandler h)
			h.ValidDirection = (StepperValidDirections)value;
	}

	/// <summary>
	/// Gets the delegate that attaches the specified event to the native control
	/// </summary>
	public override Action<Stepper> GetEvent(object evt)
	{
		if (evt == Stepper.StepEvent)
			return AttachStepEvent;
		return base.GetEvent(evt);
	}

	static void AttachStepEvent(Stepper c)
	{
		var h = c.Handler as ThemedStepperHandler;
		h.upButton.Click += (sender, e) => Stepper.StepEvent.Raise(c, new StepperEventArgs(StepperDirection.Up));
		h.downButton.Click += (sender, e) => Stepper.StepEvent.Raise(c, new StepperEventArgs(StepperDirection.Down));
	}
}