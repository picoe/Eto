using Eto.CustomControls;
namespace Eto.WinForms.Forms.Controls
{
	public class TreeGridViewHandler : GridHandler<TreeGridView, TreeGridView.ICallback>, TreeGridView.IHandler, ITreeHandler
	{
		public static int INDENT_WIDTH = 16;
		ITreeGridItem lastSelected;
		bool handlesSelectedItemChanged;
		int suppressSelectedItemChanged;

		swf.VisualStyles.VisualStyleRenderer openRenderer;
		swf.VisualStyles.VisualStyleRenderer closedRenderer;

		public bool ClassicStyle { get; set; }

		public bool ClassicGridLines { get; set; }

		TreeController controller;

		public override object GetItemAtRow(int row)
		{
			if (row >= controller.Count || row < 0)
				return null;
			return controller[row];
		}

		public TreeGridViewHandler()
		{
			controller = new TreeController { Handler = this };
			controller.CollectionChanged += UpdateCollection;
		}

		public override void OnLoad(EventArgs e)
		{
			base.OnLoad(e);
			var col = Widget.Columns.Select(r => r.Handler as GridColumnHandler).FirstOrDefault();
			if (col != null && col.AutoSize)
			{
				col.Control.AutoSizeMode = swf.DataGridViewAutoSizeColumnMode.AllCells;
			}
		}

		protected override void Initialize()
		{
			base.Initialize();

			//Control.AutoSizeColumnsMode = swf.DataGridViewAutoSizeColumnsMode.AllCells;
			Control.BackgroundColor = sd.SystemColors.Window;
			Control.SelectionMode = swf.DataGridViewSelectionMode.FullRowSelect;
			Control.CellBorderStyle = swf.DataGridViewCellBorderStyle.None;
		}

		public override void AttachEvent(string handler)
		{
			switch (handler)
			{
				case TreeGridView.ActivatedEvent:
					Control.KeyDown += (sender, e) =>
					{
						if (!e.Handled && SelectedItem != null && e.KeyData == swf.Keys.Enter)
						{
							Callback.OnActivated(Widget, new TreeGridViewItemEventArgs(SelectedItem));
							e.Handled = true;
						}
					};
					Control.CellDoubleClick += (sender, e) =>
					{
						if (SelectedItem != null)
							Callback.OnActivated(Widget, new TreeGridViewItemEventArgs(SelectedItem));
					};
					break;
				case TreeGridView.ExpandingEvent:
					controller.Expanding += (sender, e) => Callback.OnExpanding(Widget, e);
					break;
				case TreeGridView.ExpandedEvent:
					controller.Expanded += (sender, e) => Callback.OnExpanded(Widget, e);
					break;
				case TreeGridView.CollapsingEvent:
					controller.Collapsing += (sender, e) => Callback.OnCollapsing(Widget, e);
					break;
				case TreeGridView.CollapsedEvent:
					controller.Collapsed += (sender, e) => Callback.OnCollapsed(Widget, e);
					break;
				case TreeGridView.SelectedItemChangedEvent:
					handlesSelectedItemChanged = true;
					lastSelected = SelectedItem;
					Control.SelectionChanged += (sender, e) =>
					{
						if (suppressSelectedItemChanged == 0)
							CheckSelectedItemChanged();
					};
					break;
				default:
					base.AttachEvent(handler);
					break;
			}
		}

		public ITreeGridStore<ITreeGridItem> DataStore
		{
			get { return controller.Store; }
			set
			{
				UnselectAll();
				controller.InitializeItems(value);
				EnsureSelection();
			}
		}

		public override void Invalidate(bool invalidateChildren)
		{
			base.Invalidate(invalidateChildren);
			if (this.Widget.Loaded)
			{
				Control.Invalidate();
				AutoSizeColumns(false);
			}
		}

		void UpdateCollection(object sender, NotifyCollectionChangedEventArgs e)
		{
			Control.RowCount = controller.Count;
			if (Widget.Loaded)
			{
				Control.Invalidate();
				if (e.Action == NotifyCollectionChangedAction.Add
					|| e.Action == NotifyCollectionChangedAction.Reset
					|| e.Action == NotifyCollectionChangedAction.Replace)
					AutoSizeColumns(true);
			}
		}

		public ITreeGridItem SelectedItem
		{
			get
			{
				if (Control.SelectedRows.Count == 0)
					return null;
				var index = Control.SelectedRows.OfType<swf.DataGridViewRow>().Select(r => r.Index).FirstOrDefault();
				return controller[index];
			}
			set
			{
				if (controller != null && value != null)
				{
					controller.ExpandToItem(value);
					var index = controller.IndexOf(value);
					if (index >= 0)
						SelectRow(index);
				}
				else
					Control.ClearSelection();
			}
		}

		public IEnumerable<object> SelectedItems
		{
			get
			{
				foreach (swf.DataGridViewRow row in Control.SelectedRows)
				{
					yield return GetItemAtRow(row.Index);
				}
			}
		}

		void EnsureGlyphRenderers()
		{
			if (openRenderer == null || closedRenderer == null)
			{
				if (ClassicStyle)
				{
					openRenderer = new swf.VisualStyles.VisualStyleRenderer(swf.VisualStyles.VisualStyleElement.TreeView.Glyph.Opened);
					closedRenderer = new swf.VisualStyles.VisualStyleRenderer(swf.VisualStyles.VisualStyleElement.TreeView.Glyph.Closed);
				}
				else
				{
					openRenderer = new swf.VisualStyles.VisualStyleRenderer("Explorer::TreeView", 2, 2);
					closedRenderer = new swf.VisualStyles.VisualStyleRenderer("Explorer::TreeView", 2, 1);
				}
			}
		}

		public override void Paint(GridColumnHandler column, sd.Graphics graphics, sd.Rectangle clipBounds, sd.Rectangle cellBounds, int rowIndex, swf.DataGridViewElementStates cellState, object value, object formattedValue, string errorText, swf.DataGridViewCellStyle cellStyle, swf.DataGridViewAdvancedBorderStyle advancedBorderStyle, ref swf.DataGridViewPaintParts paintParts)
		{
			if (object.ReferenceEquals(column.Widget, this.Widget.Columns[0]))
			{
				// paint the background
				if (paintParts.HasFlag(swf.DataGridViewPaintParts.Background))
				{
					sd.Brush brush;
					if (cellState.HasFlag(swf.DataGridViewElementStates.Selected))
						brush = new sd.SolidBrush(cellStyle.SelectionBackColor);
					else
						brush = new sd.SolidBrush(cellStyle.BackColor);
					graphics.FillRectangle(brush, cellBounds);
					paintParts &= ~swf.DataGridViewPaintParts.Background;
				}

				// The grid can paint rows the controller no longer has while reducing RowCount, e.g. when
				// disconnecting a UI Automation provider pumps messages. UpdateCollection invalidates afterwards.
				if (rowIndex < 0 || rowIndex >= controller.Count)
					return;

				var node = controller.GetNodeAtRow(rowIndex);
				var treeRect = cellBounds;
				treeRect.X += node.Level * LogicalToDeviceUnits(INDENT_WIDTH);
				treeRect.Width = LogicalToDeviceUnits(16);

				// the tree is drawn left to right, then mirrored around the cell when right-to-left
				var rightToLeft = IsRightToLeft;
				var state = rightToLeft ? graphics.Save() : null;
				if (rightToLeft)
				{
					graphics.TranslateTransform(2 * cellBounds.X + cellBounds.Width, 0);
					graphics.ScaleTransform(-1, 1);
				}

				if (ClassicStyle && ClassicGridLines)
				{
					// Draw grid lines - for classic style
					using (var linePen = new sd.Pen(sd.SystemBrushes.ControlDark, 1.0f))
					{
						var lineRect = treeRect;
						lineRect.X += 7;
						lineRect.Width = 10;
						linePen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dot;
						var isFirstSibling = node.IsFirstNode;
						var isLastSibling = node.IsLastNode;
						if (node.Level == 0)
						{
							// the Root nodes display their lines differently
							if (isFirstSibling && isLastSibling)
							{
								// only node, both first and last. Just draw horizontal line
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top + cellBounds.Height / 2, lineRect.Right, cellBounds.Top + cellBounds.Height / 2);
							}
							else if (isLastSibling)
							{
								// last sibling doesn't draw the line extended below. Paint horizontal then vertical
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top + cellBounds.Height / 2, lineRect.Right, cellBounds.Top + cellBounds.Height / 2);
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top, lineRect.X, cellBounds.Top + cellBounds.Height / 2);
							}
							else if (isFirstSibling)
							{
								// first sibling doesn't draw the line extended above. Paint horizontal then vertical
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top + cellBounds.Height / 2, lineRect.Right, cellBounds.Top + cellBounds.Height / 2);
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top + cellBounds.Height / 2, lineRect.X, cellBounds.Bottom);
							}
							else
							{
								// normal drawing draws extended from top to bottom. Paint horizontal then vertical
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top + cellBounds.Height / 2, lineRect.Right, cellBounds.Top + cellBounds.Height / 2);
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top, lineRect.X, cellBounds.Bottom);
							}
						}
						else
						{
							if (isLastSibling)
							{
								// last sibling doesn't draw the line extended below. Paint horizontal then vertical
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top + cellBounds.Height / 2, lineRect.Right, cellBounds.Top + cellBounds.Height / 2);
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top, lineRect.X, cellBounds.Top + cellBounds.Height / 2);
							}
							else
							{
								// normal drawing draws extended from top to bottom. Paint horizontal then vertical
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top + cellBounds.Height / 2, lineRect.Right, cellBounds.Top + cellBounds.Height / 2);
								graphics.DrawLine(linePen, lineRect.X, cellBounds.Top, lineRect.X, cellBounds.Bottom);
							}

							// paint lines of previous levels to the root
							int horizontalStop = lineRect.X - INDENT_WIDTH;
							var previousNode = node.Parent;

							while (previousNode != null)
							{
								if (!previousNode.IsLastNode)
								{
									// paint vertical line
									graphics.DrawLine(linePen, horizontalStop, lineRect.Top, horizontalStop, lineRect.Bottom);
								}
								previousNode = previousNode.Parent;
								horizontalStop = horizontalStop - INDENT_WIDTH;
							}
						}

					}
				}

				if (node.Item.Expandable)
				{
					// draw open/close glyphs
					if (swf.Application.RenderWithVisualStyles)
					{
						EnsureGlyphRenderers();
						var size = LogicalToDeviceUnits(16);
						var renderer = controller.IsExpanded(rowIndex) ? openRenderer : closedRenderer;
						var glyphRect = new sd.Rectangle(treeRect.X, treeRect.Y + (treeRect.Height / 2) - size / 2, size, size);
						if (rightToLeft)
						{
							// theme renderers ignore the transform, so draw to a bitmap that the transform mirrors
							using (var bitmap = new sd.Bitmap(size, size))
							{
								using (var bitmapGraphics = sd.Graphics.FromImage(bitmap))
									renderer.DrawBackground(bitmapGraphics, new sd.Rectangle(0, 0, size, size));
								graphics.DrawImage(bitmap, glyphRect);
							}
						}
						else
							renderer.DrawBackground(graphics, glyphRect);
					}
					else
					{
						// todo: draw +/- manually
						var glyphRect = treeRect;
						glyphRect.Width = glyphRect.Height = 8;
						glyphRect.X += 3;
						glyphRect.Y += (treeRect.Height - glyphRect.Height) / 2;
						graphics.FillRectangle(sd.SystemBrushes.Window, glyphRect);
						graphics.DrawRectangle(sd.SystemPens.ControlDark, glyphRect);
						glyphRect.Inflate(-2, -2);
						if (!controller.IsExpanded(rowIndex))
						{
							var midx = glyphRect.X + glyphRect.Width / 2;
							graphics.DrawLine(sd.SystemPens.ControlDarkDark, midx, glyphRect.Top, midx, glyphRect.Bottom);
						}

						var midy = glyphRect.Y + glyphRect.Height / 2;
						graphics.DrawLine(sd.SystemPens.ControlDarkDark, glyphRect.Left, midy, glyphRect.Right, midy);
					}
				}
				if (state != null)
					graphics.Restore(state);
			}
		}

		public override int GetRowOffset(GridColumnHandler column, int rowIndex)
		{
			if (rowIndex >= 0 && rowIndex < controller.Count && object.ReferenceEquals(column.Widget, this.Widget.Columns[0]))
				return LogicalToDeviceUnits(INDENT_WIDTH + controller.LevelAtRow(rowIndex) * INDENT_WIDTH);
			else
				return 0;
		}

		public override bool CellMouseClick(GridColumnHandler column, swf.MouseEventArgs e, int rowIndex)
		{
			if (rowIndex >= 0 && object.ReferenceEquals(column.Widget, this.Widget.Columns[0]))
			{
				var offset = LogicalToDeviceUnits(INDENT_WIDTH + controller.LevelAtRow(rowIndex) * INDENT_WIDTH);
				// the glyph is measured from the right edge of the cell when right-to-left
				var x = IsRightToLeft ? column.Control.Width - e.X : e.X;
				if (x < offset && x >= offset - LogicalToDeviceUnits(INDENT_WIDTH))
				{
					if (controller.IsExpanded(rowIndex))
						controller.CollapseRow(rowIndex);
					else
						controller.ExpandRow(rowIndex);

					return true;
				}
			}
			return false;
		}

		void AutoSizeColumns(bool displayedOnly)
		{
			foreach (var colHandler in Widget.Columns.Where(r => r.AutoSize).Select(r => r.Handler).OfType<GridColumnHandler>())
			{
				if (colHandler.AutoSize)
				{
					// expand this column to fit content width
					var mode = displayedOnly ? swf.DataGridViewAutoSizeColumnMode.DisplayedCells : swf.DataGridViewAutoSizeColumnMode.AllCells;
					var width = colHandler.Control.GetPreferredWidth(mode, false);
					if (width > colHandler.Control.Width)
						colHandler.Control.Width = Math.Min(ushort.MaxValue, width);
				}
			}
		}

		bool ITreeHandler.PreResetTree(object item, int row)
		{
			return false;
		}

		void ITreeHandler.PostResetTree(object item, int row)
		{
		}

		public void ReloadData()
		{
			var selectedItems = SelectedItems.OfType<ITreeGridItem>().ToList();
			SupressSelectionChanged++;
			// rows are cleared and reselected, so only report the item if it ends up different
			suppressSelectedItemChanged++;
			controller.ReloadData();
			UnselectAll();
			bool selectionChanged = false;
			foreach (var selectedItem in selectedItems)
			{
				var row = controller.IndexOf(selectedItem);
				if (row >= 0)
					SelectRow(row);
				else
					selectionChanged = true;
			}
			if (selectionChanged)
				Callback.OnSelectionChanged(Widget, EventArgs.Empty);
			SupressSelectionChanged--;
			suppressSelectedItemChanged--;
			if (suppressSelectedItemChanged == 0 && handlesSelectedItemChanged)
				CheckSelectedItemChanged();
		}

		void CheckSelectedItemChanged()
		{
			var item = SelectedItem;
			if (!ReferenceEquals(lastSelected, item))
			{
				lastSelected = item;
				Callback.OnSelectedItemChanged(Widget, EventArgs.Empty);
			}
		}

		public void ReloadItem(ITreeGridItem item, bool reloadChildren)
		{
			if (reloadChildren)
				ReloadData();
			else
				controller.ReloadItem(item);
		}

		public TreeGridCell GetCellAt(PointF location)
		{
			var result = Control.HitTest((int)location.X, (int)location.Y);
			// the native grid can have a filler column after the last Eto column
			var columnIndex = result.ColumnIndex < Widget.Columns.Count ? result.ColumnIndex : -1;
			var column = columnIndex != -1 ? Widget.Columns[columnIndex] : null;
			var type = columnIndex == result.ColumnIndex ? result.Type.ToEto() : GridCellType.None;
			var item = GetItemAtRow(result.RowIndex);
			return new TreeGridCell(column, columnIndex, type, item);
		}

		public TreeGridViewDragInfo GetDragInfo(DragEventArgs args) => args.ControlObject as TreeGridViewDragInfo;
	}
}

