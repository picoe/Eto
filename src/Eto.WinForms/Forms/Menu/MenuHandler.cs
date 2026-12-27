namespace Eto.WinForms.Forms.Menu
{
	interface IMenuItemHandler
	{
		Keys Shortcut { get; }
		bool Enabled { get; }
		MenuItem Widget { get; }
		swf.ToolStripMenuItem Control { get; }
		MenuItem.ICallback Callback { get; }
	}

	public abstract class MenuItemHandler<TControl, TWidget, TCallback> : MenuHandler<TControl, TWidget, TCallback>, Eto.Forms.MenuItem.IHandler, IMenuItemHandler
		where TControl: swf.ToolStripMenuItem
		where TCallback: MenuItem.ICallback
		where TWidget: MenuItem
	{
		static readonly object CustomShortcutKey = new object();

		public string Text
		{
			get { return Control.Text; }
			set { Control.Text = value; }
		}

		public string ToolTip
		{
			get { return Control.ToolTipText; }
			set { Control.ToolTipText = value; }
		}

		public bool Enabled
		{
			get { return Control.Enabled; }
			set { Control.Enabled = value; }
		}

		public bool Visible
		{
			get => Control.Visible;
			set => Control.Visible = value;
		}

		public Keys Shortcut
		{
			get { return Widget.Properties.Get<Keys>(CustomShortcutKey, Control.ShortcutKeys.ToEto()); }
			set
			{
				var key = value.ToSWF();
				if (!value.HasFlag(Keys.Application) && swf.ToolStripManager.IsValidShortcut(key))
				{
					Control.ShortcutKeys = key;
					Widget.Properties.Set(CustomShortcutKey, default(Keys));
					// WinForms displays OEM key names (e.g. Oemcomma) instead of punctuation.
					var code = key & swf.Keys.KeyCode;
					var isPunctuation = code is >= swf.Keys.Oem1 and <= swf.Keys.Oem3
						or >= swf.Keys.Oem4 and <= swf.Keys.Oem7;
					Control.ShortcutKeyDisplayString = isPunctuation ? value.ToShortcutString() : null;
				}
				else
				{
					Control.ShortcutKeys = swf.Keys.None;
					Widget.Properties.Set(CustomShortcutKey, value);
					Control.ShortcutKeyDisplayString = value == Keys.None ? null : value.ToShortcutString();
				}
			}
		}


		MenuItem IMenuItemHandler.Widget
		{
			get { return Widget; }
		}

		swf.ToolStripMenuItem IMenuItemHandler.Control
		{
			get { return Control; }
		}

		MenuItem.ICallback IMenuItemHandler.Callback
		{
			get { return Callback; }
		}
	}

	public abstract class MenuHandler<TControl, TWidget, TCallback> : WidgetHandler<TControl, TWidget, TCallback>, Eto.Forms.Menu.IHandler
		where TControl: swf.ToolStripItem
		where TWidget: Widget
	{

		public override void AttachEvent (string id)
		{
			switch (id) {
			case MenuItem.ValidateEvent:
				// handled by parents
				break;
			default:
				base.AttachEvent (id);
				break;
			}
		}

		public void CreateFromCommand(Command command)
		{
		}
	}
}
