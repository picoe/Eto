using Eto.GtkSharp.Drawing;

namespace Eto.GtkSharp.Forms
{
	class NotificationWrapper : GLib.Object
	{
#if !GTK2
		public delegate void ClosedHandler(object o, EventArgs args);
        public event ClosedHandler Closed
        {
            add
            {
                this.AddSignalHandler("closed", value, typeof(EventArgs));
            }
            remove
            {
                this.RemoveSignalHandler("closed", value);
            }
        }
#endif

		public NotificationWrapper(IntPtr handle) : base(handle)
		{
			
		}


	}

    public class LinuxNotificationHandler : WidgetHandler<IntPtr, Notification, Notification.ICallback>, Notification.IHandler
    {
		private const string libnotify = "libnotify.so.4";

		[DllImport(libnotify, CallingConvention = CallingConvention.Cdecl)]
		protected extern static bool notify_init(string app_name);

		[DllImport(libnotify, CallingConvention = CallingConvention.Cdecl)]
		protected extern static void notify_uninit();

		[DllImport(libnotify, CallingConvention = CallingConvention.Cdecl)]
		protected extern static IntPtr notify_get_server_caps();

		[DllImport(libnotify, CallingConvention = CallingConvention.Cdecl)]
		protected extern static IntPtr notify_notification_new(string summary, string body, string icon);

		[DllImport(libnotify, CallingConvention = CallingConvention.Cdecl)]
		protected extern static IntPtr notify_notification_update(IntPtr notification, string summary, string body, string icon);

		[DllImport(libnotify, CallingConvention = CallingConvention.Cdecl)]
		protected extern static bool notify_notification_show(IntPtr notification, IntPtr error);

		[DllImport(libnotify, CallingConvention = CallingConvention.Cdecl)]
		protected extern static void notify_notification_add_action(IntPtr notification, string action, string label, Delegate callback, IntPtr user_data, IntPtr free_func);

		[DllImport(libnotify, CallingConvention = CallingConvention.Cdecl)]
		protected extern static void notify_notification_clear_actions(IntPtr notification);

		[DllImport(libnotify, CallingConvention = CallingConvention.Cdecl)]
		protected extern static void notify_notification_set_image_from_pixbuf(IntPtr notification, IntPtr pixbuf);

		private static bool init;
		private static bool allowactions;

		// libnotify keeps the callback until the notification is gone, which can be long after Show() returns,
		// so the delegate must stay reachable or the GC frees its native thunk while it is still in use.
		private static readonly ActivatedDelegate activatedDelegate = Activated;

		public static void Init()
		{
			if (init)
				return;

			try
			{
				if (!notify_init(GetAppName()))
					return;

				allowactions = false;
				var list = new GLib.List(notify_get_server_caps(), typeof(string));
				foreach (var item in list)
				{
					if (item.ToString() == "actions")
					{
						allowactions = true;
						break;
					}
				}

				init = true;
			}
			catch
			{
				Console.WriteLine("Error, libnotify.so.4 was not found, notifications won't be displayed.");
				init = false;
			}
		}

		/// <summary>
		/// The name notification servers show as the sender of the notifications.
		/// </summary>
		static string GetAppName()
		{
			var name = Application.Instance?.Name;
			if (!string.IsNullOrEmpty(name))
				return name;

			var entryAssembly = Assembly.GetEntryAssembly();
			name = entryAssembly?.GetCustomAttribute<AssemblyProductAttribute>()?.Product;
			if (!string.IsNullOrEmpty(name))
				return name;

			// GLib's name falls back to the program name, so it is never the toolkit's.
			return entryAssembly?.GetName().Name ?? GLib.Global.ApplicationName;
		}

		public static void DeInit()
		{
			if (init)
			{
				notify_uninit();
				init = false;
			}
		}

		public string Title { get; set; }

		public bool RequiresTrayIndicator
		{
			get { return false; }
		}

		public string Message { get; set; }

		public string UserData { get; set; }

		public Image ContentImage { get; set; }

		public void Show(TrayIndicator indicator = null)
		{
			// Capability queries can block while the notification service starts.
			Init();

			if (!init)
				return;

			var pixbuf = ContentImage.ToGdk();

			// Empty string will show the default icon, while an incorrect one will show no icon
			var notification = new NotificationWrapper(notify_notification_new(Title, Message, pixbuf != null ? null : "???"));
			if (pixbuf != null)
			{
				// Sends the pixels themselves, so there is no file to clean up afterwards
				notify_notification_set_image_from_pixbuf(notification.Handle, pixbuf.Handle);
			}

			var data = Marshal.StringToHGlobalUni(ID + (char)1 + UserData);
#if !GTK2
			notification.Closed += (sender, e) =>
			{
				Marshal.FreeHGlobal(data);
				notification.Dispose();
			};
#endif

			if (allowactions)
			{
				// Undocumented AFAIK: If action is "default" it will not create a button.
				notify_notification_add_action(
					notification.Handle,
					"default",
					"default",
					activatedDelegate,
					data,
					IntPtr.Zero
				);
			}

			notify_notification_show(notification.Handle, IntPtr.Zero);
		}
		
		private delegate void ActivatedDelegate(IntPtr notification, IntPtr action, IntPtr user_data);

		private static void Activated(IntPtr notification, IntPtr action, IntPtr user_data)
		{
			var data = Marshal.PtrToStringUni(user_data).Split((char)1);
			var app = ApplicationHandler.Instance;

			app?.Callback.OnNotificationActivated(app.Widget, new NotificationEventArgs(data[0], data[1]));
		}
	}
}
