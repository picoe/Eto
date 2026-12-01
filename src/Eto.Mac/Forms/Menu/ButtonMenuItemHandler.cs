using Eto.Mac.Forms.Actions;

namespace Eto.Mac.Forms.Menu
{
	public class ButtonMenuItemHandler : ButtonMenuItemHandler<ButtonMenuItem, ButtonMenuItem.ICallback>
	{
		public ButtonMenuItemHandler()
		{
		}

		public ButtonMenuItemHandler(NSMenuItem item)
			: base(item)
		{
		}
	}

	public class ButtonMenuItemHandler<TWidget, TCallback> : MenuHandler<NSMenuItem, TWidget, TCallback>, ButtonMenuItem.IHandler, IMenuActionHandler
		where TWidget: MenuItem
		where TCallback: MenuItem.ICallback
	{
		static readonly Selector selSetPreferredImageVisibility = new Selector("setPreferredImageVisibility:");
		static readonly bool supportsPreferredImageVisibility = ObjCExtensions.InstancesRespondToSelector<NSMenuItem>(selSetPreferredImageVisibility.Handle);

		Image image;
		string text;
		bool showImage = ShowImageDefault;
		public static bool ShowImageDefault;

		public bool ShowImage
		{
			get { return showImage; }
			set
			{
				showImage = value;
				SetImage();
			}
		}
		
		public ButtonMenuItemHandler()
		{
		}
		
		public ButtonMenuItemHandler(NSMenuItem item)
		{
			Control = item;
		}

		protected override NSMenuItem CreateControl()
		{
			return new NSMenuItem
			{
				Target = new MenuActionHandler { Handler = this },
				Action = MenuActionHandler.selActivate,
				Enabled = true
			};
		}

		public override void Activate()
		{
			Callback.OnClick(Widget, EventArgs.Empty);
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case MenuItem.ValidateEvent:
				// handled in MenuActionHandler
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		public string Text
		{
			get	{ return text; }
			set
			{ 
				text = value;

				Control.Title = MacConversions.StripAmpersands(value ?? string.Empty);
				if (Control.HasSubmenu)
					Control.Submenu.Title = Control.Title;
			}
		}

		public string ToolTip
		{
			get { return Control.ToolTip; }
			set { Control.ToolTip = value ?? string.Empty; }
		}

		public Keys Shortcut
		{
			get { return KeyMap.Convert(Control.KeyEquivalent, Control.KeyEquivalentModifierMask); }
			set
			{ 
				Control.KeyEquivalent = KeyMap.KeyEquivalent(value);
				Control.KeyEquivalentModifierMask = KeyMap.KeyEquivalentModifierMask(value);
			}
		}

		public Image Image
		{
			get { return image; }
			set
			{
				image = value;
				SetImage();
			}
		}

		void SetImage()
		{
			Control.Image = ShowImage ? image.ToNS(16) : null;

			// macOS 27+ hides menu item images by default for apps linked against its SDK.
			if (supportsPreferredImageVisibility)
			{
				// NSMenuItemImageVisibilityVisible = 1, Automatic = 0
				Messaging.void_objc_msgSend_IntPtr(Control.Handle, selSetPreferredImageVisibility.Handle, (IntPtr)(ShowImage ? 1 : 0));
			}
		}

		MenuItem IMenuActionHandler.Widget => Widget;

		MenuItem.ICallback IMenuActionHandler.Callback => Callback;
	}
}
