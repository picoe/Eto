namespace Eto.WinForms.Forms.Controls
{
	public class ScrollableHandler : WindowsPanel<ScrollableHandler.CustomScrollable, Scrollable, Scrollable.ICallback>, Scrollable.IHandler
	{
		readonly swf.Panel content;
		bool expandWidth = true;
		bool expandHeight = true;

		public class CustomScrollable : swf.Panel
		{
			public ScrollableHandler Handler { get; set; }

			protected override bool ProcessDialogKey(swf.Keys keyData)
			{
				var e = new swf.KeyEventArgs(keyData);
				OnKeyDown(e);
                e.Handled |= base.ProcessDialogKey(keyData);
				if (!e.Handled)
				{
					// Prevent firing the keydown event twice for the same key
					Handler.LastKeyDown = e.KeyData.ToEto();
				}
				return e.Handled;
			}

			protected override void OnCreateControl()
			{
				base.OnCreateControl();
				AutoSize = false;
			}

			ScrollableLayoutEngine layoutEngine;

			public override swf.Layout.LayoutEngine LayoutEngine => layoutEngine ??= new ScrollableLayoutEngine(this, base.LayoutEngine);

			// keep native measuring (e.g. by a parent's layout) in sync with ours
			public override sd.Size GetPreferredSize(sd.Size proposedSize)
			{
				if (Handler?.Widget == null)
					return base.GetPreferredSize(proposedSize);
				return this.LogicalToDeviceUnits(Handler.GetPreferredSize(Eto.Drawing.Size.Empty, false));
			}

			protected override sd.Point ScrollToControl(swf.Control activeControl)
			{
				return AutoScrollPosition;
			}

			sd.Size lastClientSize;

			protected override void OnLayout(swf.LayoutEventArgs levent)
			{
				UpdateContentMinimumSize();
				base.OnLayout(levent);
				if (Handler.IsRightToLeft)
					PositionContentRightToLeft();
			}

			void PositionContentRightToLeft()
			{
				var content = Handler.content;
				// native right padding is the logical start when right-to-left
				var available = ClientSize.Width - Padding.Horizontal;
				if (content.Width < available)
				{
					var left = ClientSize.Width - Padding.Right - content.Width;
					if (content.Left != left)
						content.Left = left;
				}
				else if (!Handler.scrollPositionSet && content.Width > 0)
				{
					// start scrolled to the leading (right) edge
					Handler.scrollPositionSet = true;
					AutoScrollPosition = new sd.Point(content.Width + Padding.Horizontal - ClientSize.Width, -AutoScrollPosition.Y);
				}
			}

			// we don't auto size once created, so tell our parent when the content changes our preferred size
			class ScrollableLayoutEngine : swf.Layout.LayoutEngine
			{
				readonly CustomScrollable owner;
				readonly swf.Layout.LayoutEngine baseEngine;
				sd.Size? lastPreferredSize;

				public ScrollableLayoutEngine(CustomScrollable owner, swf.Layout.LayoutEngine baseEngine)
				{
					this.owner = owner;
					this.baseEngine = baseEngine;
				}

				public override void InitLayout(object child, swf.BoundsSpecified specified) => baseEngine.InitLayout(child, specified);

				public override bool Layout(object container, swf.LayoutEventArgs layoutEventArgs)
				{
					if (owner.Handler?.Widget == null || (ReferenceEquals(layoutEventArgs.AffectedControl, owner) && layoutEventArgs.AffectedProperty == "Bounds"))
						return baseEngine.Layout(container, layoutEventArgs);
					WindowsControl.ClearMeasureCache(owner.Handler.Widget);
					var preferredSize = owner.GetPreferredSize(sd.Size.Empty);
					var changed = lastPreferredSize != null && lastPreferredSize != preferredSize;
					lastPreferredSize = preferredSize;
					// let our parent resize us before we lay out, otherwise growing content briefly shows
					// scrollbars until the parent catches up
					if (changed && owner.Parent != null)
					{
						owner.Parent.PerformLayout(owner, "PreferredSize");
						changed = false;
					}
					return baseEngine.Layout(container, layoutEventArgs) || changed;
				}
			}

			// Expand the content to the viewport via the inner panel's minimum size, never the content's own,
			// so the viewport size can't feed back into the content's (and so this control's) preferred size.
			void UpdateContentMinimumSize()
			{
				var clientSize = lastClientSize = ClientSize;
				var content = Handler?.content;
				if (content == null)
					return;
				content.MinimumSize = new sd.Size(
					Handler.ExpandContentWidth ? Math.Max(0, clientSize.Width - Padding.Horizontal) : 0,
					Handler.ExpandContentHeight ? Math.Max(0, clientSize.Height - Padding.Vertical) : 0
				);
			}

			protected override void OnClientSizeChanged(EventArgs e)
			{
				base.OnClientSizeChanged(e);
				// when scrollbar is shown/hidden, need to perform layout
				if (ClientSize != lastClientSize)
					PerformLayout();
			}
		}

    
		public override Padding Padding
		{
			get { return Control.DeviceUnitsToLogical(Control.Padding, IsRightToLeft); }
			set { Control.Padding = Control.LogicalToDeviceUnits(value, IsRightToLeft); }
		}

		protected override void OnLayoutDirectionChanged()
		{
			base.OnLayoutDirectionChanged();
			Control.Padding = Control.Padding.SwapSides();
			// start again from the leading edge
			scrollPositionSet = false;
			Control.AutoScrollPosition = new sd.Point(0, -Control.AutoScrollPosition.Y);
			if (!IsRightToLeft)
				content.Left = Control.Padding.Left;
			Control.PerformLayout();
		}

		protected override void ResumeControl(bool performLayout = true)
		{
			base.ResumeControl(true); // always perform layout for Scrollable
		}

		public override swf.Control ContainerContentControl
		{
			get { return content; }
		}

		protected override void SetContentScale(bool xscale, bool yscale)
		{
            base.SetContentScale(false, false);
		}

		public override Size GetPreferredSize(Size availableSize, bool useCache)
		{
			// measure the content rather than the native control, whose size follows the viewport
			var size = UserPreferredSize;
			if (size.Width < 0 || size.Height < 0)
			{
				var contentSize = Content.GetWindowsHandler()?.GetPreferredSize(Size.Empty) ?? Size.Empty;
				contentSize += Padding.Size + BorderSize;
				if (size.Width < 0)
					size.Width = contentSize.Width;
				if (size.Height < 0)
					size.Height = contentSize.Height;
			}
			return Size.Max(MinimumSize, size);
		}

		Size BorderSize
		{
			get
			{
				var border = Control.BorderStyle switch
				{
					swf.BorderStyle.FixedSingle => swf.SystemInformation.BorderSize,
					swf.BorderStyle.Fixed3D => swf.SystemInformation.Border3DSize,
					_ => sd.Size.Empty
				};
				return DeviceUnitsToLogical(new sd.Size(border.Width * 2, border.Height * 2));
			}
		}

		public BorderType Border
		{
			get { return Control.BorderStyle.ToEto(); }
			set
			{
				Control.BorderStyle = value.ToSWF();
                UpdateScrollSizes();
            }
		}

		class EtoContentPanel : swf.Panel
		{
			public ScrollableHandler Handler { get; set; }

			public override sd.Size GetPreferredSize(sd.Size proposedSize)
			{
				var content = Handler?.Widget != null ? Handler.Content.GetWindowsHandler() : null;
				var size = content != null ? this.LogicalToDeviceUnits(content.GetPreferredSize(Eto.Drawing.Size.Empty)) : base.GetPreferredSize(proposedSize);
				// content expanded to the viewport is shown wider, so measure it there, otherwise wrapping
				// content (e.g. labels) reports the height it would have at its narrower width
				var expandedWidth = Handler?.ExpandContentWidth == true ? MinimumSize.Width : 0;
				if (content != null && expandedWidth > 0 && size.Width < expandedWidth)
					size.Height = this.LogicalToDeviceUnits(content.GetPreferredSize(new Eto.Drawing.Size(this.DeviceUnitsToLogical(expandedWidth), 0))).Height;
				return new sd.Size(Math.Max(size.Width, MinimumSize.Width), Math.Max(size.Height, MinimumSize.Height));
			}
		}

		bool scrollPositionSet;

		public ScrollableHandler()
		{
			Control = new CustomScrollable
			{
				Handler = this,
				Size = sd.Size.Empty,
				MinimumSize = sd.Size.Empty,
				BorderStyle = WinConversions.BezelBorderStyle,
				AutoScroll = true,
				AutoSize = true,
				AutoSizeMode = swf.AutoSizeMode.GrowAndShrink
			};
			Control.VerticalScroll.SmallChange = 5;
			Control.VerticalScroll.LargeChange = 10;
			Control.HorizontalScroll.SmallChange = 5;
			Control.HorizontalScroll.LargeChange = 10;

			content = new EtoContentPanel
			{
				Handler = this,
				// a margin would add to the scroll extent, showing scrollbars when the content fits exactly
				Margin = swf.Padding.Empty,
				Size = sd.Size.Empty,
				AutoSize = true,
				AutoSizeMode = swf.AutoSizeMode.GrowAndShrink
			};
			Control.Controls.Add(content);
		}

		public override void ResumeLayout()
		{
			base.ResumeLayout();
			// HACK: Update scroll sizes twice here in case scrollbars are shown/hidden when resumed.
			// e.g. BrushSection
			UpdateScrollSizes();
			UpdateScrollSizes();
		}

		protected override void SetContent(Control control, swf.Control contentControl)
		{
			content.Controls.Clear();
			contentControl.Dock = swf.DockStyle.Fill;
			content.Controls.Add(contentControl);
		}

        public override void AttachEvent(string id)
		{
			switch (id)
			{
				case Scrollable.ScrollEvent:
					Control.Scroll += delegate
					{
						Callback.OnScroll(Widget, new ScrollEventArgs(ScrollPosition));
					};
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		public void UpdateScrollSizes()
		{
			Control.PerformLayout();
		}

		public Point ScrollPosition
		{
			get { return new Point(-Control.AutoScrollPosition.X, -Control.AutoScrollPosition.Y); }
			set
			{
				scrollPositionSet = true;
				Control.AutoScrollPosition = value.ToSD();
			}
		}

		public Size ScrollSize
		{
			get
			{
				// the extent of the content, which unlike the display rectangle can be smaller than the viewport,
				// with a scroll size that was set acting as a minimum like on other platforms
				var size = content.Size + Control.Padding.Size;
				var minimum = Control.AutoScrollMinSize;
				return DeviceUnitsToLogical(new sd.Size(Math.Max(size.Width, minimum.Width), Math.Max(size.Height, minimum.Height)));
			}
			set { Control.AutoScrollMinSize = LogicalToDeviceUnits(value); }
		}

		public Rectangle VisibleRect
		{
			get { return new Rectangle(ScrollPosition, Size.Min(ScrollSize, ClientSize)); }
		}

		public override Size ClientSize
		{
			get { return Control.ClientSize.ToEto(); }
			set
			{
				Control.AutoSize = value.Width == -1 || value.Height == -1;
				Control.ClientSize = value.ToSD();
			}
		}

		public bool ExpandContentWidth
		{
			get { return expandWidth; }
			set
			{
				if (expandWidth != value)
				{
					expandWidth = value;
					SetScale();
					if (Widget.Loaded)
						Control.PerformLayout();
				}
			}
		}

		public bool ExpandContentHeight
		{
			get { return expandHeight; }
			set
			{
				if (expandHeight != value)
				{
					expandHeight = value;
					SetScale();
					if (Widget.Loaded)
						Control.PerformLayout();
				}
			}
		}

		public float MinimumZoom { get { return 1f; } set { } }

		public float MaximumZoom { get { return 1f; } set { } }

		public float Zoom { get { return 1f; } set { } }
	}
}
