namespace Eto.WinForms.Forms
{
	public abstract class WindowsPanel<TControl, TWidget, TCallback> : WindowsContainer<TControl, TWidget, TCallback>, Panel.IHandler
		where TControl : swf.Control
		where TWidget : Panel
		where TCallback : Panel.ICallback
	{
		Control content;

		public virtual swf.Control ContainerContentControl
		{
			get { return Control; }
		}

		protected virtual Size ContentPadding { get { return Padding.Size; } }

		public override Size ParentMinimumSize
		{
			get
			{
				return base.ParentMinimumSize;
			}
			set
			{
				var control = content.GetWindowsHandler();
				if (control != null)
				{
					control.ParentMinimumSize = value - ContentPadding;
				}
				base.ParentMinimumSize = value;
			}
		}

		public override Size GetPreferredSize(Size availableSize, bool useCache)
		{
			var handler = content.GetWindowsHandler();
			if (handler == null)
				return base.GetPreferredSize(availableSize, useCache);

			var size = UserPreferredSize;
			if (size.Width < 0 || size.Height < 0)
			{
				var contentPadding = ContentPadding;
				var contentSize = handler.GetPreferredSize(Size.Max(Size.Empty, availableSize - contentPadding)) + contentPadding;
				if (size.Width < 0)
					size.Width = contentSize.Width;
				if (size.Height < 0)
					size.Height = contentSize.Height;
			}
			return Size.Max(MinimumSize, size);
		}

		public override void SetScale(bool xscale, bool yscale)
		{
			base.SetScale(xscale, yscale);
			SetContentScale(xscale || UserPreferredSize.Width >= 0, yscale || UserPreferredSize.Height >= 0);
		}

		protected virtual void SetContentScale(bool xscale, bool yscale)
		{
			if (content != null)
				content.SetScale(xscale, yscale);
		}

		public virtual Padding Padding
		{
			get { return ContainerContentControl.DeviceUnitsToLogical(ContainerContentControl.Padding, IsRightToLeft); }
			set { ContainerContentControl.Padding = ContainerContentControl.LogicalToDeviceUnits(value, IsRightToLeft); }
		}

		protected override void OnLayoutDirectionChanged()
		{
			base.OnLayoutDirectionChanged();
			ContainerContentControl.Padding = ContainerContentControl.Padding.SwapSides();
		}

		public Control Content
		{
			get { return content; }
			set
			{
				// Container.SetParent suspends us once while assigning, so any more is the caller's
				var suspendedByCaller = SuspendCount > 1;
				if (Widget.Loaded)
					SuspendLayout();

				if (content != null)
				{
					var contentHandler = content.GetWindowsHandler();
					contentHandler.SetScale(false, false);
					contentHandler.ContainerControl.Parent = null;
				}

				content = value;
				if (content != null)
				{
					SetContentScale(XScale, YScale);
					var childHandler = content.GetWindowsHandler();
					// size it before it's laid out and gets its windows, so they're never shown unarranged
					// (docking first, as that resets its bounds), unless layout is suspended by the caller
					if (Widget.Loaded && !suspendedByCaller)
					{
						var contentControl = childHandler.ContainerControl;
						contentControl.Dock = swf.DockStyle.Fill;
						WindowsControl.SetLayoutBounds(contentControl, ContainerContentControl.DisplayRectangle);
					}
					childHandler.BeforeAddControl(Widget.Loaded);
					SetContent(value, childHandler.ContainerControl);
				}

				if (Widget.Loaded)
					ResumeLayout();
				InvalidateMeasure();
			}
		}

		protected virtual void SetContent(Control control, swf.Control contentControl)
		{
			contentControl.Dock = swf.DockStyle.Fill;
			ContainerContentControl.Controls.Add(contentControl);
		}
	}
}
