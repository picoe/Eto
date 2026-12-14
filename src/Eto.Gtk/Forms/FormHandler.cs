using Eto.GtkSharp.CustomControls;

namespace Eto.GtkSharp.Forms
{
	public class FormHandler : GtkWindow<Gtk.Window, Form, Form.ICallback>, Form.IHandler
	{
#if GTK3
		/// <summary>
		/// Window that sizes to its content, not to the title of the titlebar GTK adds for client side decorations.
		/// </summary>
		/// <remarks>
		/// When it has no title of its own, that titlebar shows the application name, which would make the window
		/// wider than its content.  Like other platforms, the title is ellipsized instead.
		/// </remarks>
		public class EtoWindow : Gtk.Window
		{
			public EtoWindow()
				: base(Gtk.WindowType.Toplevel)
			{
			}

			protected override void OnGetPreferredWidth(out int minimum_width, out int natural_width)
			{
				base.OnGetPreferredWidth(out minimum_width, out natural_width);
				natural_width = WithoutTitleWidth(minimum_width, natural_width);
			}

			protected override void OnGetPreferredWidthForHeight(int height, out int minimum_width, out int natural_width)
			{
				base.OnGetPreferredWidthForHeight(height, out minimum_width, out natural_width);
				natural_width = WithoutTitleWidth(minimum_width, natural_width);
			}

			int WithoutTitleWidth(int minimum, int natural)
			{
				// a titlebar set by the app is part of its content
				if (Titlebar != null || Child == null)
					return natural;
				var titlebar = AllChildren.OfType<Gtk.HeaderBar>().FirstOrDefault();
				if (titlebar == null || !titlebar.Visible)
					return natural;

				titlebar.GetPreferredWidth(out var titleMinimum, out var titleNatural);
				Child.GetPreferredWidth(out _, out var childNatural);
				// only remove what the titlebar asks for beyond its minimum and the content
				var extra = Math.Max(childNatural, titleNatural) - Math.Max(childNatural, titleMinimum);
				return Math.Max(minimum, natural - extra);
			}
		}
#endif

		public FormHandler(Gtk.Window window)
		{
			Control = window;
		}

		public FormHandler()
		{
#if GTK3
			Control = new EtoWindow();
#else
			Control = new Gtk.Window(Gtk.WindowType.Toplevel);
#endif
#if GTK2
			Control.AllowGrow = true;
#endif
			Resizable = true;
			Control.SetPosition(Gtk.WindowPosition.Center);

			var vbox = new EtoBox(Gtk.Orientation.Vertical, 0) { Handler = this };
			vbox.PackStart(WindowActionControl, false, true, 0);
			vbox.PackStart(WindowContentControl, true, true, 0);
			Control.Child = vbox;
		}

		public async void Show()
		{
			DisableAutoSizeUpdate++;
			Control.Child.ShowAll();
			Control.Realize();
			Callback.OnLoadComplete(Widget, EventArgs.Empty);
			if (ShowActivated || !Control.AcceptFocus)
			{
				Control.Show();
				// window managers don't focus some windows when they're mapped, e.g. utility windows like undecorated forms
				if (ShowActivated && Control.AcceptFocus)
					Control.Present();
			}
			else
			{
				Control.AcceptFocus = false;
				Control.Show();
				await Task.Delay(1); // why???  Only way I can get it to work properly on ubuntu 16.04
				Control.AcceptFocus = CanFocus; // in case user changes it right after this call, but should be true
			}
			DisableAutoSizeUpdate--;
		}

		static object ShowActivated_Key = new object();

		public bool ShowActivated
		{
			get { return Widget.Properties.Get<bool>(ShowActivated_Key, true); }
			set { Widget.Properties.Set(ShowActivated_Key, value, true); }
		}

		static object CanFocus_Key = new object();

		public bool CanFocus
		{
			get { return Widget.Properties.Get<bool>(CanFocus_Key, true); }
			set { Widget.Properties.Set(CanFocus_Key, value, () => Control.AcceptFocus = value, true); }
		}

		public override bool Visible
		{
			get => base.Visible;
			set
			{
				base.Visible = value;
				if (ShowActivated && value)
				{
					Focus();
				}
			}
		}
	}
}
