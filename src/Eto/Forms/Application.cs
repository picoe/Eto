namespace Eto.Forms;

/// <summary>
/// UI Thread check mode when <see cref="Application.EnsureUIThread"/> is called.
/// </summary>
public enum UIThreadCheckMode
{
	/// <summary>
	/// Do no checking
	/// </summary>
	None,
	/// <summary>
	/// Emit a warning with Trace.WriteLine()
	/// </summary>
	Warning,
	/// <summary>
	/// Throw an exception
	/// </summary>
	Error
}

/// <summary>
/// Exception thrown when a control method is accessed in a non-UI thread using <see cref="Application.EnsureUIThread"/>.
/// </summary>
[System.Serializable]
public class UIThreadAccessException : System.Exception
{
	/// <summary>
	/// Initializes a new instance of the UIThreadAccessException class
	/// </summary>
	public UIThreadAccessException() { }
	/// <summary>
	/// Initializes a new instance of the UIThreadAccessException class with the specified message
	/// </summary>
	/// <param name="message">Message for the exception</param>
	public UIThreadAccessException(string message) : base(message) { }
	/// <summary>
	/// Initializes a new instance of the UIThreadAccessException class with the specified message and inner exception
	/// </summary>
	/// <param name="message">Message for the exception</param>
	/// <param name="inner">Inner exception</param>
	public UIThreadAccessException(string message, System.Exception inner) : base(message, inner) { }
	/// <summary>
	/// Initializes a new instance of the UIThreadAccessException class from serialization
	/// </summary>
	/// <param name="info">Serialization info</param>
	/// <param name="context">Streaming context</param>
	protected UIThreadAccessException(
		System.Runtime.Serialization.SerializationInfo info,
		System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
}

/// <summary>
/// Starting point for any UI application
/// </summary>
/// <remarks>
/// This class is used to start an application.
/// 
/// When you are using Eto.Forms within an existing application, you can use the <see cref="Attach"/> method.
/// </remarks>
[Handler(typeof(Application.IHandler))]
public class Application : Widget
{
	int mainThreadId;
	LocalizeEventArgs localizeArgs;
	readonly object localizeLock = new object();
	static readonly object ApplicationKey = new object();

	/// <summary>
	/// Gets the current application instance
	/// </summary>
	/// <value>The instance.</value>
	public static Application Instance
	{
		get
		{
			var platform = Platform.Instance;
			return platform != null ? platform.GetSharedProperty<Application>(ApplicationKey, () => null) : null;
		}
		private set { Platform.Instance.SetSharedProperty(ApplicationKey, value); }
	}

	/// <summary>
	/// Event to handle when a string needs to be localized
	/// </summary>
	/// <remarks>
	/// This can be used by some controls (e.g. <see cref="AboutDialog"/> and <see cref="MenuBar"/> on some platforms.
	/// You can use this event or override <see cref="OnLocalizeString(LocalizeEventArgs)"/> to provide your own implementation
	/// for localizing system-supplied strings to other languages.
	/// </remarks>
	public event EventHandler<LocalizeEventArgs> LocalizeString;

	/// <summary>
	/// Triggers the <see cref="LocalizeString"/> event.
	/// </summary>
	/// <param name="e">Event arguments for localization</param>
	protected internal virtual void OnLocalizeString(LocalizeEventArgs e) => LocalizeString?.Invoke(this, e);

	/// <summary>
	/// Occurs when the application is initialized
	/// </summary>
	/// <remarks>
	/// This is where any of your startup code should be placed, such as creating the main form and showing it.
	/// If subclassing Application, you can override <see cref="OnInitialized"/> instead.
	/// </remarks>
	public event EventHandler<EventArgs> Initialized
	{
		add { Properties.AddEvent(InitializedKey, value); }
		remove { Properties.RemoveEvent(InitializedKey, value); }
	}

	static readonly object InitializedKey = new object();

	/// <summary>
	/// Raises the <see cref="Initialized"/> event.
	/// </summary>
	/// <remarks>
	/// This is where any of your startup code should be placed, such as creating the main form and showing it.
	/// If you are not subclassing Application, you can handle the <see cref="Initialized"/> event instead.
	/// </remarks>
	/// <param name="e">Event arguments.</param>
	protected virtual void OnInitialized(EventArgs e)
	{
		Properties.TriggerEvent(InitializedKey, this, e);
	}

	/// <summary>
	/// Identifier for handlers when attaching the <see cref="Terminating"/> event
	/// </summary>
	public const string TerminatingEvent = "Application.Terminating";

	/// <summary>
	/// Occurs when the application is terminating.
	/// </summary>
	public event EventHandler<CancelEventArgs> Terminating
	{
		add { Properties.AddHandlerEvent(TerminatingEvent, value); }
		remove { Properties.RemoveEvent(TerminatingEvent, value); }
	}

	/// <summary>
	/// Raises the <see cref="Terminating"/> event.
	/// </summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void OnTerminating(CancelEventArgs e)
	{
		Properties.TriggerEvent(TerminatingEvent, this, e);
	}

	/// <summary>
	/// Identifier for handlers when attaching the <see cref="UnhandledException"/> event
	/// </summary>
	public const string UnhandledExceptionEvent = "Application.UnhandledException";

	/// <summary>
	/// Occurs when an unhandled exception occcurs.
	/// </summary>
	public event EventHandler<UnhandledExceptionEventArgs> UnhandledException
	{
		add { Properties.AddHandlerEvent(UnhandledExceptionEvent, value); }
		remove { Properties.RemoveEvent(UnhandledExceptionEvent, value); }
	}

	/// <summary>
	/// Raises the unhandled exception event.
	/// </summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void OnUnhandledException(UnhandledExceptionEventArgs e)
	{
		Properties.TriggerEvent(UnhandledExceptionEvent, this, e);
	}

	/// <summary>
	/// Identifier for handlers when attaching the <see cref="NotificationActivated"/> event
	/// </summary>
	public const string NotificationActivatedEvent = "Application.NotificationActivated";

	/// <summary>
	/// Occurs when a notification is clicked by the user that was previously displayed.
	/// </summary>
	/// <remarks>
	/// To send a notification, use <see cref="Notification"/>.
	/// 
	/// The <see cref="NotificationEventArgs.ID"/> and <see cref="NotificationEventArgs.UserData"/>
	/// should be used to determine what action to perform when the user clicks on the notification.
	/// These parameters are set when creating the <see cref="Notification"/>
	/// </remarks>
	public event EventHandler<NotificationEventArgs> NotificationActivated
	{
		add { Properties.AddHandlerEvent(NotificationActivatedEvent, value); }
		remove { Properties.RemoveEvent(NotificationActivatedEvent, value); }
	}

	/// <summary>
	/// Raises the <see cref="NotificationActivated"/> event
	/// </summary>
	/// <param name="e">Event arguments</param>
	protected virtual void OnNotificationActivated(NotificationEventArgs e)
	{
		Properties.TriggerEvent(NotificationActivatedEvent, this, e);
	}

	/// <summary>
	/// Identifier for handlers when attaching the <see cref="IsActiveChanged"/> event
	/// </summary>
	public const string IsActiveChangedEvent = "Application.IsActiveChanged";

	/// <summary>
	/// Occurs when the <see cref="IsActive"/> property is changed, which tracks whether the application is currently active or not.
	/// </summary>
	public event EventHandler<EventArgs> IsActiveChanged
	{
		add { Properties.AddHandlerEvent(IsActiveChangedEvent, value); }
		remove { Properties.RemoveEvent(IsActiveChangedEvent, value); }
	}

	/// <summary>
	/// Raises the <see cref="IsActiveChanged"/> event
	/// </summary>
	/// <param name="e">Event arguments</param>
	protected virtual void OnIsActiveChanged(EventArgs e) => Properties.TriggerEvent(IsActiveChangedEvent, this, e);

	new IHandler Handler => (IHandler)base.Handler;

	Form mainForm;
	/// <summary>
	/// Gets or sets the main form for your application.
	/// </summary>
	/// <remarks>
	/// When you set this to your main application form, it will get standard platform behaviour applied, such as
	/// quitting the application when it is closed (on windows, linux), or showing the main form on OS X when clicking
	/// the application icon if it has been hidden/closed.  Use <see cref="QuitMode"/> to change this.
	///
	/// Setting this is optional, however you must then manually call <see cref="Quit"/> when you want your application
	/// to quit in that case, unless <see cref="QuitMode"/> is <see cref="Eto.Forms.QuitMode.LastWindowClosed"/>.
	/// </remarks>
	/// <value>The main form for your application.</value>
	public Form MainForm
	{
		get { return mainForm; }
		set
		{
			mainForm = value;
			Handler.OnMainFormChanged();
		}
	}

	List<Window> windows = new List<Window>();

	internal void AddWindow(Window window)
	{
		window.Closed += HandleClosed;
		windows.Add(window);
	}

	void HandleClosed(object sender, EventArgs e) => RemoveWindow((Window)sender);

	internal void RemoveWindow(Window window)
	{
		window.Closed -= HandleClosed;
		windows.Remove(window);
	}

	/// <summary>
	/// Gets an enumeration of windows currently open in the application.
	/// </summary>
	/// <value>The enumeration of open windows.</value>
	public IEnumerable<Window> Windows => windows;

	/// <summary>
	/// Gets or sets when the application quits on its own as windows are closed.
	/// </summary>
	/// <remarks>
	/// This has no effect when the application is attached to a native application via <see cref="Attach"/>.
	/// </remarks>
	public QuitMode QuitMode { get; set; }

	bool isAttached;
	// inside Quit(), or a quit the platform asked for itself (e.g. Cmd+Q)
	bool isQuitting;
	// Terminating was approved for the quit in progress, so don't ask again
	bool quitApproved;
	// the main form's Closing was raised while asking whether to quit
	bool mainFormAsked;
	// closing this window was approved to quit, so quit once it has closed
	Window quitWhenClosed;

	QuitMode EffectiveQuitMode => QuitMode != QuitMode.Default ? QuitMode
		: Platform.IsMac ? QuitMode.Explicit
		: QuitMode.MainFormClosed;

	static bool KeepsAppOpen(Window window) =>
		(window.Visible || window.WindowState == WindowState.Minimized) && window is not FloatingForm;

	static bool IsOwnedBy(Window window, Window owner)
	{
		for (var current = window.Owner; current != null; current = current.Owner)
		{
			if (ReferenceEquals(current, owner))
				return true;
		}
		return false;
	}

	bool QuitsWhenClosing(Window window)
	{
		switch (EffectiveQuitMode)
		{
			case QuitMode.MainFormClosed:
				return ReferenceEquals(window, MainForm);
			case QuitMode.LastWindowClosed:
				// windows it owns close along with it, so they don't keep the app open
				return KeepsAppOpen(window)
					&& !windows.Any(r => !ReferenceEquals(r, window) && KeepsAppOpen(r) && !IsOwnedBy(r, window));
			default:
				return false;
		}
	}

	internal void OnWindowClosing(Window window, CancelEventArgs e)
	{
		if (isAttached)
			return;
		// it's closing again, so the close that was approved to quit didn't go through
		if (ReferenceEquals(window, quitWhenClosed))
			quitWhenClosed = null;

		if (isQuitting)
		{
			// ApproveQuit closes the main form first, so its Closing can cancel along with Terminating
			if (ReferenceEquals(window, MainForm) && !quitApproved)
			{
				mainFormAsked = true;
				if (!e.Cancel)
					RaiseTerminating(e);
				quitApproved = !e.Cancel;
			}
			return;
		}

		if (e.Cancel || quitApproved || quitWhenClosed != null || !QuitsWhenClosing(window))
			return;
		RaiseTerminating(e);
		if (!e.Cancel)
			quitWhenClosed = window;
	}

	internal void OnWindowClosed(Window window)
	{
		if (!ReferenceEquals(window, quitWhenClosed))
			return;
		quitWhenClosed = null;
		// let the platform finish closing the window before tearing down the run loop
		AsyncInvoke(() => QuitInternal(approved: true));
	}

	// Called by the platform before it quits, from Quit() or on its own (e.g. Cmd+Q).
	void ApproveQuit(CancelEventArgs e)
	{
		if (quitApproved || quitWhenClosed != null)
			return;
		var wasQuitting = isQuitting;
		isQuitting = true;
		try
		{
			var mainForm = MainForm;
			mainFormAsked = false;
			if (mainForm != null && windows.Contains(mainForm))
				mainForm.Close();
			// a main form that is already closing doesn't raise Closing again
			if (mainFormAsked)
				e.Cancel = !quitApproved;
			else
			{
				RaiseTerminating(e);
				quitApproved = !e.Cancel;
			}
		}
		finally
		{
			isQuitting = wasQuitting;
		}

		// the platform keeps quitting after this returns (e.g. closing each window as the session ends), so stay approved until it's done
		if (!wasQuitting && quitApproved)
			AsyncInvoke(() => quitApproved = false);
	}

	void RaiseTerminating(CancelEventArgs e)
	{
		using (Platform.Context)
			OnTerminating(e);
	}

	/// <summary>
	/// Gets or sets the name of your application
	/// </summary>
	/// <value>The name.</value>
	public string Name { get; set; }

	/// <summary>
	/// Gets or sets the current visual theme of the application.
	/// </summary>
	/// <remarks>
	/// Changing this value will update the application's visual appearance and raise the <see cref="ThemeChanged"/> event.
	/// Use <see cref="Themes.AllThemes"/> to get available themes.
	/// 
	/// Note that not all platforms fully support changing themes at runtime, in particular WinForms.
	/// In this case, you need to set the theme before creating any controls.
	/// </remarks>
	/// <since>2.12</since>
	public Theme Theme
	{
		get => Handler.Theme;
		set => Handler.Theme = value;
	}

	/// <summary>
	/// Identifier for the <see cref="ThemeChanged"/> event.
	/// </summary>
	/// <since>2.12</since>
	public const string ThemeChangedEvent = "Application.ThemeChanged";

	/// <summary>
	/// Occurs when the <see cref="Theme"/> has changed.
	/// </summary>
	/// <since>2.12</since>
	public event EventHandler<EventArgs> ThemeChanged
	{
		add { Properties.AddHandlerEvent(ThemeChangedEvent, value); }
		remove { Properties.RemoveEvent(ThemeChangedEvent, value); }
	}

	/// <summary>
	/// Raises the <see cref="ThemeChanged"/> event.
	/// </summary>
	/// <param name="e">Event arguments.</param>
	/// <since>2.12</since>
	protected virtual void OnThemeChanged(EventArgs e) => Properties.TriggerEvent(ThemeChangedEvent, this, e);

	static Application()
	{
		EventLookup.Register<Application>(c => c.OnTerminating(null), Application.TerminatingEvent);
		EventLookup.Register<Application>(c => c.OnUnhandledException(null), Application.UnhandledExceptionEvent);
		EventLookup.Register<Application>(c => c.OnNotificationActivated(null), Application.NotificationActivatedEvent);
		EventLookup.Register<Application>(c => c.OnIsActiveChanged(null), Application.IsActiveChangedEvent);
		EventLookup.Register<Application>(c => c.OnThemeChanged(null), Application.ThemeChangedEvent);
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="Eto.Forms.Application"/> class.
	/// </summary>
	public Application()
		: this(Platform.Detect)
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="Eto.Forms.Application"/> class with the specified platform type
	/// </summary>
	/// <seealso cref="Platforms"/>
	/// <param name="platformType">Platform type to initialize this application with</param>
	public Application(string platformType)
		: this(Platform.Get(platformType, false, null))
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="Eto.Forms.Application"/> class with the specified platform
	/// </summary>
	/// <param name="platform">Platform to run the application</param>
	public Application(Platform platform)
		: this(InitializePlatform(platform))
	{
		Instance = this;
		mainThreadId = System.Threading.Thread.CurrentThread.ManagedThreadId;
		Initialize();
	}

	Application(InitHelper init)
	{
	}

	class InitHelper { }

	/// <summary>
	/// Helper to call proper constructor for initializing the platform before base class constructor is called
	/// </summary>
	static InitHelper InitializePlatform(Platform platform)
	{
		Platform.Initialize(platform);

		if (!Platform.AllowReinitialize && Instance != null)
			throw new InvalidOperationException("The Eto.Forms Application is already created.");

		return null;
	}


	/// <summary>
	/// Gets or sets the UI thread check mode which can be used to troubleshoot or ensure that all UI code is executed in the UI thread.
	/// </summary>
	/// <value>The current thread check mode</value>
	[DefaultValue(UIThreadCheckMode.Warning)]
	public UIThreadCheckMode UIThreadCheckMode { get; set; } = System.Diagnostics.Debugger.IsAttached ? UIThreadCheckMode.Error : UIThreadCheckMode.Warning;

	/// <summary>
	/// Ensures the current thread is the main/UI thread
	/// </summary>
	public void EnsureUIThread()
	{
		if (UIThreadCheckMode == UIThreadCheckMode.None)
			return;
		if (mainThreadId == Thread.CurrentThread.ManagedThreadId)
			return;
		if (UIThreadCheckMode == UIThreadCheckMode.Warning)
			System.Diagnostics.Trace.WriteLine("Warning: Accessing UI object from a non-UI thread. UI objects can only be used from the main thread.");
		else if (UIThreadCheckMode == UIThreadCheckMode.Error)
			throw new UIThreadAccessException();
	}

	/// <summary>
	/// Gets a value indicating that the current thread is on the UI thread for this Application instance.
	/// </summary>
	/// <since>2.10</since>
	public bool IsUIThread => mainThreadId == Thread.CurrentThread.ManagedThreadId;

	/// <summary>
	/// Runs the application and begins the main loop.
	/// </summary>
	public virtual void Run() => Handler.Run();

	/// <summary>
	/// Runs the application with the specified <paramref name="mainForm"/> and begins the main loop.
	/// </summary>
	/// <seealso cref="MainForm"/>
	/// <param name="mainForm">Main form for the application.</param>
	public virtual void Run(Form mainForm)
	{
		Initialized += (sender, e) =>
		{
			MainForm = mainForm;
			MainForm.Show();
		};
		Handler.Run();
	}

	/// <summary>
	/// Runs the application with the specified <paramref name="dialog"/> and begins the main loop.
	/// </summary>
	/// <remarks>
	/// When the dialog is closed, the application will exit.
	/// </remarks>
	/// <param name="dialog">Dialog to show for the application.</param>
	public virtual void Run(Dialog dialog)
	{
		Initialized += (sender, e) =>
		{
			dialog.ShowModal();
			Quit();
		};
		Handler.Run();
	}

	/// <summary>
	/// Attach the application to an already-running native application with the same platform.
	/// </summary>
	/// <param name="context">Context of the application</param>
	public virtual Application Attach(object context = null)
	{
		isAttached = true;
		Handler.Attach(context);
		return this;
	}

	/// <summary>
	/// Invoke the specified action on the UI thread, blocking the current execution until it is complete.
	/// </summary>
	/// <remarks>
	/// Use this method when you want to perform changes to the UI from a worker thread, and return when
	/// the changes are complete.
	/// </remarks>
	/// <param name="action">Action to invoke</param>
	public virtual void Invoke(Action action) => Handler.Invoke(action);

	/// <summary>
	/// Invoke the specified function on the UI thread returning its value after the execution is complete.
	/// </summary>
	/// <remarks>
	/// Use this method when you want to return values from the UI in a worker thread.
	/// </remarks>
	/// <param name="func">Function to execute and return the value on the UI thread.</param>
	/// <typeparam name="T">The type of the return value.</typeparam>
	public T Invoke<T>(Func<T> func)
	{
		T value = default(T);
		Invoke(new Action(() => value = func()));
		return value;
	}


	/// <summary>
	/// Invoke the action asynchronously on the UI thread
	/// </summary>
	/// <remarks>
	/// This will return immediately and queue the action to be executed on the UI thread, regardless on whether
	/// the current thread is the UI thread.
	/// </remarks>
	/// <param name="action">Action to queue on the UI thread.</param>
	public virtual void AsyncInvoke(Action action) => Handler.AsyncInvoke(action);

	/// <summary>
	/// Invokes the specified function on the UI thread asynchronously and return the result in a Task.
	/// </summary>
	/// <returns>The task that returns the result of the function.</returns>
	/// <param name="func">Function to execute and return the value.</param>
	/// <typeparam name="T">The type of the result.</typeparam>
	public Task<T> InvokeAsync<T>(Func<T> func)
	{
		var tcs = new TaskCompletionSource<T>();
		InvokeAsync(() =>
		{
			try
			{
				var result = func();
				tcs.SetResult(result);
			}
			catch (Exception ex)
			{
				tcs.SetException(ex);
			}
		});
		return tcs.Task;
	}

	/// <summary>
	/// Invokes the specified action on the UI thread asynchronously with a Task.
	/// </summary>
	/// <returns>The task that is used to await when the action is completed.</returns>
	/// <param name="action">Action to execute.</param>
	public Task InvokeAsync(Action action)
	{
		var tcs = new TaskCompletionSource<bool>();
		AsyncInvoke(() =>
		{
			try
			{
				action();
				tcs.SetResult(true);
			}
			catch (Exception ex)
			{
				tcs.SetException(ex);
			}
		});
		return tcs.Task;
	}

	/// <summary>
	/// Quits the application
	/// </summary>
	/// <remarks>
	/// This will call the <see cref="Terminating"/> event before terminating the application.
	/// </remarks>
	public void Quit() => QuitInternal(approved: false);

	void QuitInternal(bool approved)
	{
		if (isQuitting)
			return;
		isQuitting = true;
		quitApproved = approved;
		try
		{
			// the platform asks whether to quit via Callback.OnTerminating, then tears down
			Handler.Quit();
		}
		finally
		{
			isQuitting = false;
			quitApproved = false;
		}
	}

	/// <summary>
	/// Gets a value indicating whether this <see cref="Eto.Forms.Application"/> supports the <see cref="Quit"/> operation.
	/// </summary>
	/// <value><c>true</c> if quit is supported; otherwise, <c>false</c>.</value>
	public bool QuitIsSupported => Handler.QuitIsSupported;

	/// <summary>
	/// Open the specified file or url with its associated application.
	/// </summary>
	/// <param name="url">url or file path to open</param>
	public void Open(string url) => Handler.Open(url);

	/// <summary>
	/// Gets the common modifier for shortcuts.
	/// </summary>
	/// <remarks>
	/// On Windows/Linux, this will typically return <see cref="Keys.Control"/>, and on OS X this will be <see cref="Keys.Application"/> (the command key).
	/// </remarks>
	/// <value>The common modifier.</value>
	public Keys CommonModifier => Handler.CommonModifier;

	/// <summary>
	/// Gets the alternate modifier for shortcuts.
	/// </summary>
	/// <remarks>
	/// This is usually the <see cref="Keys.Alt"/> key.
	/// </remarks>
	/// <value>The alternate modifier.</value>
	public Keys AlternateModifier => Handler.AlternateModifier;

	/// <summary>
	/// Gets or sets the badge label on the application icon in the dock, taskbar, etc.
	/// </summary>
	/// <remarks>
	/// This allows you to specify the text to show as a label to notify the state of your application to the user.
	/// Note that some platforms (iOS) only support numeric badge labels.
	/// </remarks>
	/// <value>The badge label.</value>
	public string BadgeLabel
	{
		get { return Handler.BadgeLabel; }
		set { Handler.BadgeLabel = value; }
	}
		
	/// <summary>
	/// Gets a value indicating that the application is currently the active application.
	/// </summary>
	/// <seealso cref="IsActiveChanged"/>
	public bool IsActive => Handler.IsActive;

	static readonly object LayoutDirection_Key = new object();

	/// <summary>
	/// Gets or sets the layout direction for all windows that don't set their own <see cref="Control.LayoutDirection"/>.
	/// </summary>
	/// <remarks>
	/// When <see cref="Eto.Forms.LayoutDirection.Inherit"/> (the default), the direction of the system is used,
	/// which can be right-to-left on macOS and Linux depending on the user's language.
	/// Use <see cref="EffectiveLayoutDirection"/> to get the direction currently in effect.
	/// Changing this updates all open windows.
	/// </remarks>
	/// <since>2.14</since>
	public LayoutDirection LayoutDirection
	{
		get => Properties.Get<LayoutDirection>(LayoutDirection_Key);
		set
		{
			if (!Properties.TrySet(LayoutDirection_Key, value))
				return;
			Handler.SetLayoutDirection(EffectiveLayoutDirection);
			foreach (var window in windows.ToArray())
			{
				if (window.LayoutDirection == LayoutDirection.Inherit)
					window.UpdateLayoutDirection();
			}
		}
	}

	/// <summary>
	/// Gets the layout direction currently in effect for the application, from <see cref="LayoutDirection"/> or the system.
	/// </summary>
	/// <value>Either <see cref="Eto.Forms.LayoutDirection.LeftToRight"/> or <see cref="Eto.Forms.LayoutDirection.RightToLeft"/>.</value>
	/// <since>2.14</since>
	public LayoutDirection EffectiveLayoutDirection
	{
		get
		{
			var direction = LayoutDirection;
			if (direction == LayoutDirection.Inherit)
				direction = Handler.SystemLayoutDirection;
			return direction == LayoutDirection.RightToLeft ? LayoutDirection.RightToLeft : LayoutDirection.LeftToRight;
		}
	}

	/// <summary>
	/// Gets the application's own icon, as the system shows it, or null if it has none.
	/// </summary>
	/// <remarks>
	/// On Windows this is the icon embedded in the executable (its ApplicationIcon), on macOS the dock icon,
	/// and on Gtk the default window icon or the icon installed for the app's LinuxAppId.
	/// </remarks>
	/// <since>2.14</since>
	public Icon Icon => Handler.Icon;

	/// <summary>
	/// Advanced. Runs an iteration of the main UI loop when you are blocking the UI thread with logic.
	/// </summary>
	/// <remarks>
	/// This is not recommended to use and you should use asynchronous calls instead via Task.Run or threads.
	/// </remarks>
	public void RunIteration() => Handler.RunIteration();

	/// <summary>
	/// Restarts the application
	/// </summary>
	public void Restart() => Handler.Restart();

	/// <summary>
	/// Localizes the specified text for the current locale, or provide alternative text for system supplied strings.
	/// </summary>
	/// <remarks>
	/// This depends on your custom implementation for the <see cref="LocalizeString"/> event.
	/// You can provide your own localization for system-supplied strings or change the strings to your own liking.
	/// </remarks>
	/// <returns>The localized text.</returns>
	/// <param name="source">Source widget to localize for.</param>
	/// <param name="text">English text to localize.</param>
	public string Localize(object source, string text)
	{
		lock (localizeLock)
		{
			localizeArgs = localizeArgs ?? new LocalizeEventArgs();
			localizeArgs.Initialize(source, text);
			OnLocalizeString(localizeArgs);
			return localizeArgs.GetResultAndReset();
		}
	}

	static readonly object callback = new Callback();
	/// <summary>
	/// Gets an instance of an object used to perform callbacks to the widget from handler implementations
	/// </summary>
	/// <returns>The callback instance to use for this widget</returns>
	protected override object GetCallback() { return callback; }

	/// <summary>
	/// Interface for callbacks to the <see cref="Application"/> class
	/// </summary>
	public new interface ICallback : Widget.ICallback
	{
		/// <summary>
		/// Raises the initialized event.
		/// </summary>
		void OnInitialized(Application widget, EventArgs e);
		/// <summary>
		/// Asks whether to quit before the platform does, closing the main form first and then raising the terminating event.
		/// </summary>
		/// <remarks>Sets <c>e.Cancel</c> when the quit should not go ahead.</remarks>
		void OnTerminating(Application widget, CancelEventArgs e);

		/// <summary>
		/// Raises the unhandled exception event.
		/// </summary>
		void OnUnhandledException(Application widget, UnhandledExceptionEventArgs e);

		/// <summary>
		/// Raises the notification activated event.
		/// </summary>
		void OnNotificationActivated(Application wiget, NotificationEventArgs e);
			
		/// <summary>
		/// Raises the IsActiveChanged event.
		/// </summary>
		void OnIsActiveChanged(Application wiget, EventArgs e);
		/// <summary>
		/// Raises the <see cref="Application.ThemeChanged"/> event.
		/// </summary>
		/// <since>2.12</since>
		void OnThemeChanged(Application widget, EventArgs e);

	}

	/// <summary>
	/// Callback implementation for the <see cref="Application"/> class
	/// </summary>
	protected class Callback : ICallback
	{
		/// <summary>
		/// Raises the initialized event.
		/// </summary>
		public void OnInitialized(Application widget, EventArgs e)
		{
			using (widget.Platform.Context)
				widget.OnInitialized(e);
		}
		/// <summary>
		/// Asks whether to quit before the platform does, closing the main form first and then raising the terminating event.
		/// </summary>
		/// <remarks>Sets <c>e.Cancel</c> when the quit should not go ahead.</remarks>
		public void OnTerminating(Application widget, CancelEventArgs e) => widget.ApproveQuit(e);

		/// <summary>
		/// Raises the unhandled exception event.
		/// </summary>
		public void OnUnhandledException(Application widget, UnhandledExceptionEventArgs e)
		{
			using (widget.Platform.Context)
				widget.OnUnhandledException(e);
		}

		/// <summary>
		/// Raises the notification activated event.
		/// </summary>
		public void OnNotificationActivated(Application widget, NotificationEventArgs e)
		{
			using (widget.Platform.Context)
				widget.OnNotificationActivated(e);
		}

		/// <summary>
		/// Raises the IsActiveChanged event.
		/// </summary>
		public void OnIsActiveChanged(Application widget, EventArgs e)
		{
			using (widget.Platform.Context)
				widget.OnIsActiveChanged(e);
		}

		/// <summary>
		/// Raises the <see cref="Application.ThemeChanged"/> event.
		/// </summary>
		/// <since>2.12</since>
		public void OnThemeChanged(Application widget, EventArgs e)
		{
			using (widget.Platform.Context)
				widget.OnThemeChanged(e);
		}
	}

	/// <summary>
	/// Handler interface for the <see cref="Application"/> class
	/// </summary>
	[AutoInitialize(false)]
	public new interface IHandler : Widget.IHandler
	{
		/// <summary>
		/// Attach the application to an already-running native application with the same platform.
		/// </summary>
		/// <param name="context">Context of the application</param>
		void Attach(object context);

		/// <summary>
		/// Runs the application and starts a main loop.
		/// </summary>
		void Run();

		/// <summary>
		/// Quits the application
		/// </summary>
		/// <remarks>
		/// This should call the <see cref="ICallback.OnTerminating"/> callback to allow user-defined code to cancel
		/// the operation.
		/// </remarks>
		void Quit();

		/// <summary>
		/// Gets a value indicating whether the application supports the <see cref="Quit"/> operation.
		/// </summary>
		/// <value><c>true</c> if quit is supported; otherwise, <c>false</c>.</value>
		bool QuitIsSupported { get; }

		/// <summary>
		/// Gets the common modifier for shortcuts.
		/// </summary>
		/// <remarks>
		/// On Windows/Linux, this will typically return <see cref="Keys.Control"/>, and on OS X this will be <see cref="Keys.Application"/> (the command key).
		/// </remarks>
		/// <value>The common modifier.</value>
		Keys CommonModifier { get; }

		/// <summary>
		/// Gets the alternate modifier for shortcuts.
		/// </summary>
		/// <remarks>
		/// This is usually the <see cref="Keys.Alt"/> key.
		/// </remarks>
		/// <value>The alternate modifier.</value>
		Keys AlternateModifier { get; }

		/// <summary>
		/// Open the specified file or url with its associated application.
		/// </summary>
		/// <param name="url">url or file path to open</param>
		void Open(string url);

		/// <summary>
		/// Invoke the specified action on the UI thread, blocking the current execution until it is complete.
		/// </summary>
		/// <remarks>
		/// Implementors should be careful to execute the action directly if the current thread is the UI thread.
		/// </remarks>
		/// <param name="action">Action to invoke</param>
		void Invoke(Action action);

		/// <summary>
		/// Invoke the action asynchronously on the UI thread
		/// </summary>
		/// <remarks>
		/// This will return immediately and queue the action to be executed on the UI thread, regardless on whether
		/// the current thread is the UI thread.
		/// </remarks>
		/// <param name="action">Action to queue on the UI thread.</param>
		void AsyncInvoke(Action action);

		/// <summary>
		/// Gets or sets the badge label on the application icon in the dock, taskbar, etc.
		/// </summary>
		/// <remarks>
		/// This allows you to specify the text to show as a label to notify the state of your application to the user.
		/// Note that some platforms (iOS) only support numeric badge labels.
		/// </remarks>
		/// <value>The badge label.</value>
		string BadgeLabel { get; set; }

		/// <summary>
		/// Called by the widget when the <see cref="Application.MainForm"/> is changed
		/// </summary>
		void OnMainFormChanged();

		/// <summary>
		/// Restarts the application
		/// </summary>
		void Restart();

		/// <summary>
		/// Advanced. Runs an iteration of the main UI loop when you are blocking the UI thread with logic.
		/// </summary>
		/// <remarks>
		/// This is not recommended to use and you should use asynchronous calls instead via Task.Run or threads.
		/// </remarks>
		void RunIteration();
			
		/// <summary>
		/// Gets a value indicating that the application is currently the active application
		/// </summary>
		bool IsActive { get; }

		/// <summary>
		/// Gets the application's own icon, as the system shows it, or null if it has none.
		/// </summary>
		/// <since>2.14</since>
		Icon Icon { get; }

		/// <summary>
		/// Gets or sets the current visual theme of the application.
		/// </summary>
		/// <since>2.12</since>
		Theme Theme { get; set; }

		/// <summary>
		/// Gets the layout direction of the system, such as from the user's language.
		/// </summary>
		/// <since>2.14</since>
		LayoutDirection SystemLayoutDirection { get; }

		/// <summary>
		/// Applies the layout direction in effect for the application to anything not owned by a window, such as the main menu.
		/// </summary>
		/// <remarks>
		/// Called when <see cref="Application.LayoutDirection"/> changes. Windows are updated separately.
		/// </remarks>
		/// <param name="direction">Either LeftToRight or RightToLeft.</param>
		/// <since>2.14</since>
		void SetLayoutDirection(LayoutDirection direction);
	}
}