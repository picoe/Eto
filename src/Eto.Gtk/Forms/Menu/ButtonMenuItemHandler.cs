using Eto.GtkSharp.Forms.Controls;

namespace Eto.GtkSharp.Forms.Menu
{
	public class ButtonMenuItemHandler : ButtonMenuItemHandler<ButtonMenuItem, ButtonMenuItem.ICallback>
	{
	}

	public class ButtonMenuItemHandler<TWidget, TCallback> : MenuActionItemHandler<Gtk.ImageMenuItem, TWidget, TCallback>, ButtonMenuItem.IHandler
		where TWidget: ButtonMenuItem
		where TCallback: ButtonMenuItem.ICallback
	{
		string text;
		string tooltip;
		Keys shortcut;
		Image image;
		readonly Gtk.AccelLabel label;

		protected Gtk.Menu Submenu => Control.Submenu as Gtk.Menu;

		public ButtonMenuItemHandler()
		{
			// GtkImageMenuItem is deprecated, but a GtkMenuItem with its own box can't line up its label with
			// the items without an image, and wouldn't respect the user's gtk-menu-images setting.
#pragma warning disable 612
			Control = new Gtk.ImageMenuItem();
#pragma warning restore 612
			label = new Gtk.AccelLabel(string.Empty);
			label.Xalign = 0;
			label.UseUnderline = true;
			label.AccelWidget = Control;
			Control.Add(label);
			Control.ShowAll();
		}

		protected override void Initialize()
		{
			base.Initialize();
			Control.Activated += Connector.HandleActivated;
		}

		protected new ButtonMenuItemConnector Connector => (ButtonMenuItemConnector)base.Connector;

		protected override WeakConnector CreateConnector() => new ButtonMenuItemConnector();

		protected class ButtonMenuItemConnector : WeakConnector
		{
			public new ButtonMenuItemHandler<TWidget, TCallback> Handler => (ButtonMenuItemHandler<TWidget, TCallback>)base.Handler;

			public void HandleActivated(object sender, EventArgs e)
			{
				var handler = Handler;
				if (handler == null)
					return;
				if (handler.Control.Submenu != null)
					handler.ValidateItems();
				
				handler.Callback.OnClick (handler.Widget, e);
			}
		}

		public bool Enabled
		{
			get { return Control.Sensitive; }
			set { Control.Sensitive = value; }
		}

		public string Text
		{
			get { return text ?? string.Empty; }
			set
			{
				if (text == value)
					return;
				text = value;
				// One call: gtk_label_set_text clears use-underline, so a mirror of the label would read the marker as text.
				label.TextWithMnemonic = value.ToPlatformMnemonic();
			}
		}

		public string ToolTip
		{
			get { return tooltip; }
			set
			{
				tooltip = value;
				//label.TooltipText = value;
			}
		}


		public Keys Shortcut
		{
			get { return shortcut; }
			set
			{
				shortcut = value;
				SetAccelerator();
			}
		}

		protected override Keys GetShortcut()
		{
			return Shortcut;
		}

		public Image Image
		{
			get { return image; }
			set
			{
				image = value;
#pragma warning disable 612
				Control.Image = image.ToGtk(Gtk.IconSize.Menu);
#pragma warning restore 612
			}
		}

		public virtual void AddMenu(int index, MenuItem item)
		{
			var menu = Submenu;
			if (menu == null) Control.Submenu = menu = new Gtk.Menu();
			menu.Insert((Gtk.Widget)item.ControlObject, index);
			SetChildAccelGroup(item);
		}

		public virtual void RemoveMenu(MenuItem item)
		{
			var menu = Submenu;
			if (menu == null) return;
			menu.Remove((Gtk.Widget)item.ControlObject);
			if (menu.Children.Length == 0)
			{
				Control.Submenu = null;
			}
		}

		public virtual void Clear()
		{
			Control.Submenu = null;
		}
	}
}
