namespace Eto.GtkSharp.Forms.Menu
{
	public class ContextMenuHandler : MenuHandler<Gtk.Menu, ContextMenu, ContextMenu.ICallback>, ContextMenu.IHandler
	{
		public ContextMenuHandler()
		{
			Control = new Gtk.Menu();
			Control.ShowAll();
		}

		internal event EventHandler Changed;

		protected override void Initialize()
		{
			Control.KeyPressEvent += Connector.HandleKeyPressEvent;
			Control.AccelGroup = new Gtk.AccelGroup();
			SetAccelGroup(Control.AccelGroup);
			base.Initialize();
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case ContextMenu.OpeningEvent:
					Control.Shown += Connector.HandleMenuOpening;
					break;
				case ContextMenu.ClosedEvent:
					HandleEvent(ContextMenu.ClosingEvent);
					break;
				case ContextMenu.ClosingEvent:
					Control.Hidden += Connector.HandleMenuClosed;
					break;

				default:
					base.AttachEvent(id);
					break;
			}
		}

		protected new ContextMenuConnector Connector
		{
			get { return (ContextMenuConnector)base.Connector; }
		}

		protected override WeakConnector CreateConnector()
		{
			return new ContextMenuConnector();
		}

		protected class ContextMenuConnector : WeakConnector
		{
			public new ContextMenuHandler Handler
			{
				get { return (ContextMenuHandler)base.Handler; }
			}

			public void HandleMenuOpening(object sender, EventArgs e)
			{
				Handler?.Callback.OnOpening(Handler.Widget, EventArgs.Empty);
			}

			public void HandleMenuClosed(object sender, EventArgs e)
			{
				var handler = Handler;
				if (handler == null)
					return;
				// before menuitem click is processed
				handler.Callback.OnClosing(handler.Widget, EventArgs.Empty);
				// call OnClosed after menuitem click is processed
				Application.Instance.AsyncInvoke(() => handler.Callback.OnClosed(handler.Widget, EventArgs.Empty));
			}

			[GLib.ConnectBefore]
			public void HandleKeyPressEvent(object o, Gtk.KeyPressEventArgs args)
			{
				var handler = Handler;
				if (handler == null)
					return;
				// Handle pressing shortcut keys when the context menu is open
				var shortcut = args.Event.Key.ToEto() | args.Event.State.ToEtoKey();
				if (shortcut == Keys.None)
					return;
				var item = handler.Widget.GetChildren().FirstOrDefault(r => r.Shortcut == shortcut);
				if (item != null)
				{
					handler.Control.Hide();
					item.PerformClick();
				}
			}
		}

		public void AddMenu(int index, MenuItem item)
		{
			Control.Insert((Gtk.Widget)item.ControlObject, index);
			SetChildAccelGroup(item);
			Changed?.Invoke(this, EventArgs.Empty);
		}

		public void RemoveMenu(MenuItem item)
		{
			Control.Remove((Gtk.Widget)item.ControlObject);
			Changed?.Invoke(this, EventArgs.Empty);
		}

		public void Clear()
		{
			foreach (Gtk.Widget w in Control.Children)
			{
				Control.Remove(w);
			}
			Changed?.Invoke(this, EventArgs.Empty);
		}

		// Gtk does not add any system items to a context menu, so this is only stored to round-trip the value.
		public ContextMenuSystemItems IncludeSystemItems { get; set; } = ContextMenuSystemItems.All;

		protected override Keys GetShortcut()
		{
			return Keys.None;
		}

		List<Gtk.Menu> attachedSubmenus;

		void Prepare()
		{
			// trap key events to handle shortcut keys
			attachedSubmenus = Widget.GetChildren()
				.Select(r => r.Handler)
				.OfType<ButtonMenuItemHandler>()
				.Select(r => r.Control.Submenu)
				.OfType<Gtk.Menu>()
				.ToList();
			attachedSubmenus.ForEach(r => r.KeyPressEvent += Connector.HandleKeyPressEvent);
			Widget.Closed += HandleMenuClosed;

			ValidateItems();

			Control.ShowAll();
		}

		public void Show(Control relativeTo, PointF? location)
		{
			Prepare();
			if (location == null)
			{
				Control.PopupAtPointer(null);
				return;
			}

			var rect = GetPopupRect(relativeTo, location.Value, out var window);
			if (window != null)
				Control.PopupAtRect(window, rect, Gdk.Gravity.NorthWest, Gdk.Gravity.NorthWest, null);
			else
				Control.PopupAtPointer(null);
		}

		static Gdk.Rectangle GetPopupRect(Control relativeTo, PointF location, out Gdk.Window window)
		{
			var widget = relativeTo?.GetContainerWidget();
			// location is relative to the control, the rect must be relative to a gdk window
			if (widget?.Toplevel is Gtk.Window toplevel && toplevel.Window != null
				&& widget.TranslateCoordinates(toplevel, (int)location.X, (int)location.Y, out var x, out var y))
			{
				window = toplevel.Window;
				return new Gdk.Rectangle(x, y, 1, 1);
			}

			// location is in screen coordinates, so position relative to the active window
			var screenLocation = relativeTo?.PointToScreen(location) ?? location;
			var parent = Gtk.Window.ListToplevels().FirstOrDefault(r => r.IsActive && r.Window != null);
			window = parent?.Window;
			if (window == null)
				return new Gdk.Rectangle();
			window.GetOrigin(out var originX, out var originY);
			return new Gdk.Rectangle((int)screenLocation.X - originX, (int)screenLocation.Y - originY, 1, 1);
		}

		void HandleMenuClosed (object sender, EventArgs e)
		{
			// clean up attached key events
			if (attachedSubmenus != null)
			{
				attachedSubmenus.ForEach(r => r.KeyPressEvent -= Connector.HandleKeyPressEvent);
				attachedSubmenus = null;
			}
			Widget.Closed -= HandleMenuClosed;
		}
	}
}
