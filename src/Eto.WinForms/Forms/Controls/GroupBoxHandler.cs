namespace Eto.WinForms.Forms.Controls
{
	public class GroupBoxHandler : WindowsPanel<GroupBoxHandler.EtoGroupBox, GroupBox, GroupBox.ICallback>, GroupBox.IHandler
	{
		readonly swf.Panel content;

		public class EtoGroupBox : swf.GroupBox
		{
			public sd.Size GetBorderSize()
			{
				return SizeFromClientSize(sd.Size.Empty);
			}
		}

		public GroupBoxHandler()
		{
			Control = new EtoGroupBox
			{
				AutoSize = true,
				AutoSizeMode = swf.AutoSizeMode.GrowAndShrink
			};
			content = new swf.Panel
			{
				Font = sd.SystemFonts.DefaultFont,
				Dock = swf.DockStyle.Fill,
				ForeColor = sd.SystemColors.ControlText,
				AutoSize = true,
				AutoSizeMode = swf.AutoSizeMode.GrowAndShrink
			};
			Control.Controls.Add(content);
		}

		protected override Size ContentPadding
		{
			get
			{
				// the same space swf.GroupBox.DisplayRectangle leaves for the frame and caption
				var padding = Control.Padding;
				var frame = new sd.Size(padding.Horizontal, Control.Font.Height + padding.Vertical) + Control.GetBorderSize();
				return DeviceUnitsToLogical(frame) + base.ContentPadding;
			}
		}

		public override swf.Control ContainerContentControl
		{
			get { return content; }
		}

		public override string Text
		{
			get { return Control.Text; }
			set { Control.Text = value; }
		}
	}
}
