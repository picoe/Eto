using swfl = System.Windows.Forms.Layout;

namespace Eto.WinForms.Forms
{
	public class TableLayoutHandler : WindowsContainer<TableLayoutHandler.EtoTableLayoutPanel, TableLayout, TableLayout.ICallback>, TableLayout.IHandler, IMeasureCache
	{
		Size spacing;
		Control[,] views;
		bool[] columnScale;
		int lastColumnScale;
		bool[] rowScale;
		int lastRowScale;
		int[] widths;
		int[] heights;
		readonly List<KeyValuePair<sd.Size, sd.Size>> measureCache = new List<KeyValuePair<sd.Size, sd.Size>>();

		public class EtoTableLayoutPanel : swf.Panel
		{
			readonly TableLayoutEngine engine;

			public TableLayoutHandler Handler { get; }

			public EtoTableLayoutPanel(TableLayoutHandler handler)
			{
				Handler = handler;
				engine = new TableLayoutEngine(handler);
			}

			public override swfl.LayoutEngine LayoutEngine => engine;

			public override sd.Size GetPreferredSize(sd.Size proposedSize)
			{
				if (Handler?.Widget == null)
					return base.GetPreferredSize(proposedSize);
				return this.LogicalToDeviceUnits(Handler.GetPreferredSize(Handler.ToLogical(proposedSize), false));
			}

			// optimization especially for content on drawable
			protected override void OnBackColorChanged(EventArgs e)
			{
				SetStyle
					(swf.ControlStyles.AllPaintingInWmPaint
					| swf.ControlStyles.DoubleBuffer
					, BackColor.A != 255);
				base.OnBackColorChanged(e);
			}
			protected override void OnParentBackColorChanged(EventArgs e)
			{
				SetStyle
					(swf.ControlStyles.AllPaintingInWmPaint
					| swf.ControlStyles.DoubleBuffer
					, BackColor.A != 255);
				base.OnParentBackColorChanged(e);
			}
		}

		class TableLayoutEngine : swfl.LayoutEngine
		{
			readonly TableLayoutHandler handler;
			sd.Size? lastPreferredSize;

			public TableLayoutEngine(TableLayoutHandler handler)
			{
				this.handler = handler;
			}

			public override bool Layout(object container, swf.LayoutEventArgs layoutEventArgs)
			{
				// resizing us can't change our preferred size, anything else (e.g. a child changing) can
				var resized = ReferenceEquals(layoutEventArgs.AffectedControl, container) && layoutEventArgs.AffectedProperty == "Bounds";
				if (!resized)
					WindowsControl.ClearMeasureCache(handler.Widget);

				handler.Arrange();

				// ask our parent to re-measure us if our size changed
				if (resized)
					return false;
				var preferredSize = handler.MeasureCached(new sd.Size(Unbounded, Unbounded));
				var changed = lastPreferredSize != null && lastPreferredSize != preferredSize;
				lastPreferredSize = preferredSize;
				return changed;
			}
		}

		public TableLayoutHandler()
		{
			Control = new EtoTableLayoutPanel(this)
			{
				Margin = swf.Padding.Empty,
				Size = sd.Size.Empty,
				MinimumSize = sd.Size.Empty,
				AutoSize = true,
				AutoSizeMode = swf.AutoSizeMode.GrowAndShrink
			};
		}

		const int Unbounded = int.MaxValue;

		static bool IsUnbounded(int value) => value <= 0 || value >= Unbounded / 4;

		internal Size ToLogical(sd.Size size) => new Size(
			IsUnbounded(size.Width) ? Unbounded : Control.DeviceUnitsToLogical(size.Width),
			IsUnbounded(size.Height) ? Unbounded : Control.DeviceUnitsToLogical(size.Height));

		sd.Size MeasureChild(Control child, sd.Size available)
		{
			var preferred = child.GetWindowsHandler().GetPreferredSize(ToLogical(available));
			return Control.LogicalToDeviceUnits(preferred);
		}

		public override Size? GetDefaultSize(Size availableSize)
		{
			var available = new sd.Size(
				IsUnbounded(availableSize.Width) ? Unbounded : Control.LogicalToDeviceUnits(availableSize.Width),
				IsUnbounded(availableSize.Height) ? Unbounded : Control.LogicalToDeviceUnits(availableSize.Height));
			return Control.DeviceUnitsToLogical(MeasureCached(available));
		}

		void IMeasureCache.ClearMeasureCache() => measureCache.Clear();

		void ClearMeasureCache() => WindowsControl.ClearMeasureCache(Widget);

		// sizes are measured for a few available sizes per layout, e.g. unconstrained and what's left for a scaled cell
		sd.Size MeasureCached(sd.Size available)
		{
			for (int i = 0; i < measureCache.Count; i++)
			{
				if (measureCache[i].Key == available)
					return measureCache[i].Value;
			}
			int[] measureWidths = null, measureHeights = null;
			var size = Measure(available, false, ref measureWidths, ref measureHeights);
			if (measureCache.Count >= 4)
				measureCache.RemoveAt(0);
			measureCache.Add(new KeyValuePair<sd.Size, sd.Size>(available, size));
			return size;
		}

		bool IsColumnScaled(int x) => x == lastColumnScale || columnScale[x];

		bool IsRowScaled(int y) => y == lastRowScale || rowScale[y];

		/// <summary>
		/// Measures the table in device units, or with <paramref name="final"/> sets the column and row sizes for the given size.
		/// </summary>
		sd.Size Measure(sd.Size availableSize, bool final, ref int[] colWidths, ref int[] rowHeights)
		{
			if (views == null)
				return sd.Size.Empty;
			var cols = columnScale.Length;
			var rows = rowScale.Length;
			if (colWidths == null || colWidths.Length != cols)
				colWidths = new int[cols];
			else
				Array.Clear(colWidths, 0, cols);
			if (rowHeights == null || rowHeights.Length != rows)
				rowHeights = new int[rows];
			else
				Array.Clear(rowHeights, 0, rows);

			var padding = Control.Padding;
			var spacingWidth = Control.LogicalToDeviceUnits(spacing.Width);
			var spacingHeight = Control.LogicalToDeviceUnits(spacing.Height);
			long requiredWidth = padding.Horizontal + spacingWidth * Math.Max(0, cols - 1);
			long requiredHeight = padding.Vertical + spacingHeight * Math.Max(0, rows - 1);
			int numScaledCols = 0, numScaledRows = 0;

			// non-scaled columns and rows take their controls' preferred size
			for (int y = 0; y < rows; y++)
			{
				var yscaled = IsRowScaled(y);
				if (yscaled)
					numScaledRows++;
				for (int x = 0; x < cols; x++)
				{
					var xscaled = IsColumnScaled(x);
					if (y == 0 && xscaled)
						numScaledCols++;
					if (xscaled && yscaled)
						continue;
					var view = views[x, y];
					if (view == null || !view.Visible)
						continue;
					var size = MeasureChild(view, availableSize);
					if (!xscaled && size.Width > colWidths[x])
					{
						requiredWidth += size.Width - colWidths[x];
						colWidths[x] = size.Width;
					}
					if (!yscaled && size.Height > rowHeights[y])
					{
						requiredHeight += size.Height - rowHeights[y];
						rowHeights[y] = size.Height;
					}
				}
			}

			int Remaining(int available, long required, int numScaled)
			{
				if (IsUnbounded(available))
					return Unbounded;
				return numScaled > 0 ? (int)Math.Max(0, (available - required) / numScaled) : 0;
			}
			var remainingWidth = Remaining(availableSize.Width, requiredWidth, numScaledCols);
			var remainingHeight = Remaining(availableSize.Height, requiredHeight, numScaledRows);

			// scaled columns and rows are measured with the space that is left
			int maxScaledWidth = 0, maxScaledHeight = 0;
			for (int y = 0; y < rows; y++)
			{
				var yscaled = IsRowScaled(y);
				for (int x = 0; x < cols; x++)
				{
					var xscaled = IsColumnScaled(x);
					if (!xscaled && !yscaled)
						continue;
					if (final && xscaled && yscaled)
						continue;
					var view = views[x, y];
					if (view == null || !view.Visible)
						continue;
					var available = new sd.Size(xscaled ? remainingWidth : Unbounded, yscaled ? remainingHeight : Unbounded);
					var size = MeasureChild(view, available);
					if (xscaled)
						maxScaledWidth = Math.Max(maxScaledWidth, size.Width);
					if (size.Width > colWidths[x])
					{
						if (!xscaled)
							requiredWidth += size.Width - colWidths[x];
						colWidths[x] = size.Width;
					}
					if (yscaled)
						maxScaledHeight = Math.Max(maxScaledHeight, size.Height);
					if (size.Height > rowHeights[y])
					{
						if (!yscaled)
							requiredHeight += size.Height - rowHeights[y];
						rowHeights[y] = size.Height;
					}
				}
			}

			if (!final)
			{
				// scaled columns and rows share the space equally, so each needs the largest
				requiredWidth += (long)maxScaledWidth * numScaledCols;
				requiredHeight += (long)maxScaledHeight * numScaledRows;
				return new sd.Size((int)Math.Min(requiredWidth, Unbounded), (int)Math.Min(requiredHeight, Unbounded));
			}

			// scaled columns and rows split the remaining space, with any rounding going to the first ones
			void Distribute(int[] sizes, Func<int, bool> isScaled, int available, long required, int numScaled)
			{
				if (numScaled == 0)
					return;
				var space = Math.Max(0, available - required);
				var each = space / numScaled;
				var extra = space - each * numScaled;
				for (int i = 0; i < sizes.Length; i++)
				{
					if (!isScaled(i))
						continue;
					sizes[i] = (int)each;
					if (extra > 0)
					{
						sizes[i]++;
						extra--;
					}
				}
			}
			Distribute(colWidths, IsColumnScaled, availableSize.Width, requiredWidth, numScaledCols);
			Distribute(rowHeights, IsRowScaled, availableSize.Height, requiredHeight, numScaledRows);
			return availableSize;
		}

		void Arrange()
		{
			if (views == null)
				return;
			// until our parent sizes us, lay out at our preferred size: children get their windows
			// (and are shown) before that, and a ComboBox given a zero width then ignores its next resize
			var clientSize = Control.ClientSize;
			if (clientSize.Width <= 0 || clientSize.Height <= 0)
				clientSize = MeasureCached(new sd.Size(Unbounded, Unbounded));
			Measure(clientSize, true, ref widths, ref heights);

			var padding = Control.Padding;
			var spacingWidth = Control.LogicalToDeviceUnits(spacing.Width);
			var spacingHeight = Control.LogicalToDeviceUnits(spacing.Height);
			var top = padding.Top;
			for (int y = 0; y < heights.Length; y++)
			{
				// from the leading edge, which is the right edge in right-to-left
				var leading = IsRightToLeft ? padding.Right : padding.Left;
				for (int x = 0; x < widths.Length; x++)
				{
					var view = views[x, y];
					if (view != null && view.Visible)
					{
						var left = IsRightToLeft ? clientSize.Width - leading - widths[x] : leading;
						WindowsControl.SetLayoutBounds(view.GetContainerControl(), new sd.Rectangle(left, top, widths[x], heights[y]));
					}
					leading += widths[x] + spacingWidth;
				}
				top += heights[y] + spacingHeight;
			}
		}

		public void Update()
		{
			Control.PerformLayout();
		}

		public Size Spacing
		{
			get { return spacing; }
			set
			{
				spacing = value;
				ClearMeasureCache();
				Control.PerformLayout();
			}
		}

		public Padding Padding
		{
			get { return Control.DeviceUnitsToLogical(Control.Padding, IsRightToLeft); }
			set
			{
				ClearMeasureCache();
				Control.Padding = Control.LogicalToDeviceUnits(value, IsRightToLeft);
			}
		}

		protected override void OnLayoutDirectionChanged()
		{
			base.OnLayoutDirectionChanged();
			ClearMeasureCache();
			Control.Padding = Control.Padding.SwapSides();
			Control.PerformLayout();
		}

		public void Add(Control child, int x, int y)
		{
			ClearMeasureCache();
			if (Widget.Loaded)
				SuspendLayout();

			var old = views[x, y];
			if (old != null)
				old.GetContainerControl().Parent = null;
			views[x, y] = child;
			if (child != null)
			{
				var childHandler = child.GetWindowsHandler();
				var childControl = childHandler.ContainerControl;
				childControl.Parent = null;
				childControl.Dock = swf.DockStyle.None;
				childControl.Margin = swf.Padding.Empty;
				childHandler.BeforeAddControl(Widget.Loaded);
				Control.Controls.Add(childControl);
			}
			else
				Control.PerformLayout();
			if (Widget.Loaded)
				ResumeLayout();
		}

		public void Move(Control child, int x, int y)
		{
			ClearMeasureCache();
			if (Widget.Loaded)
				SuspendLayout();
			var old = views[x, y];
			if (old != null && !ReferenceEquals(old, child))
				old.GetContainerControl().Parent = null;
			for (int yy = 0; yy < rowScale.Length; yy++)
				for (int xx = 0; xx < columnScale.Length; xx++)
				{
					if (ReferenceEquals(views[xx, yy], child))
						views[xx, yy] = null;
				}
			views[x, y] = child;
			Control.PerformLayout();
			if (Widget.Loaded)
				ResumeLayout();
		}

		public void Remove(Control child)
		{
			if (views == null)
				return;
			ClearMeasureCache();
			for (int y = 0; y < rowScale.Length; y++)
				for (int x = 0; x < columnScale.Length; x++)
				{
					if (ReferenceEquals(views[x, y], child))
						views[x, y] = null;
				}
			var childControl = child.GetContainerControl();
			if (childControl.Parent == Control)
				childControl.Parent = null;
		}

		public void CreateControl(int cols, int rows)
		{
			views = new Control[cols, rows];
			columnScale = new bool[cols];
			lastColumnScale = cols - 1;
			rowScale = new bool[rows];
			lastRowScale = rows - 1;
		}

		public void SetColumnScale(int column, bool scale)
		{
			columnScale[column] = scale;
			lastColumnScale = columnScale.Any(r => r) ? -1 : columnScale.Length - 1;
			ClearMeasureCache();
			Control.PerformLayout();
		}

		public bool GetColumnScale(int column)
		{
			return columnScale[column];
		}

		public void SetRowScale(int row, bool scale)
		{
			rowScale[row] = scale;
			lastRowScale = rowScale.Any(r => r) ? -1 : rowScale.Length - 1;
			ClearMeasureCache();
			Control.PerformLayout();
		}

		public bool GetRowScale(int row)
		{
			return rowScale[row];
		}
	}
}
