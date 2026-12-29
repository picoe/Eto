using Eto.Mac.Forms.Cells;
#if MACOS_NET && !VSMAC
using NSDraggingInfo = AppKit.INSDraggingInfo;
#endif

namespace Eto.Mac.Forms.Controls
{
	public class TreeGridViewHandler : GridHandler<TreeGridViewHandler.EtoOutlineView, TreeGridView, TreeGridView.ICallback>, TreeGridView.IHandler, IDataViewHandler
	{
		ITreeGridStore<ITreeGridItem> store;
		readonly Dictionary<object, EtoTreeItem> cachedItems = new Dictionary<object, EtoTreeItem>();
		readonly Dictionary<int, EtoTreeItem> topitems = new Dictionary<int, EtoTreeItem>();
		int suppressExpandCollapseEvents;
		int skipSelectionChanged;

		static readonly IntPtr selSetDelegate = Selector.GetHandle("setDelegate:");

		static readonly object ShowGroupItems_Key = new object();
		static readonly object AllowGroupSelection_Key = new object();

		/// <summary>
		/// Gets or sets a value indicating that the top level will be shown as groups
		/// </summary>
		public bool ShowGroups
		{
			get => Widget.Properties.Get<bool>(ShowGroupItems_Key);
			set
			{
				if (Widget.Properties.TrySet(ShowGroupItems_Key, value))
				{
					// NSOutlineView caches which delegate methods exist when the delegate is set,
					// so re-assign it to pick up the change to EtoOutlineDelegate.RespondsToSelector.
					var del = Control.WeakDelegate;
					Messaging.void_objc_msgSend_IntPtr(Control.Handle, selSetDelegate, IntPtr.Zero);
					Control.WeakDelegate = del;
				}
			}
		}

		public bool AllowGroupSelection
		{
			get => Widget.Properties.Get<bool>(AllowGroupSelection_Key);
			set => Widget.Properties.Set(AllowGroupSelection_Key, value);
		}

		public class EtoTreeItem : NSObject
		{
			Dictionary<int, EtoTreeItem> items;

			public EtoTreeItem()
			{
			}

			public EtoTreeItem(IntPtr ptr)
				: base(ptr)
			{
			}

			public EtoTreeItem(EtoTreeItem value)
			{
				this.Item = value.Item;
				this.items = value.items;
			}

			public ITreeGridItem Item { get; set; }

			public Dictionary<int, EtoTreeItem> Items
			{
				get
				{
					if (items == null)
						items = new Dictionary<int, EtoTreeItem>();
					return items;
				}
			}
		}

		bool ChildIsSelected(ITreeGridItem item)
		{
			var node = SelectedItem;

			while (node != null)
			{
				if (node == item)
					return true;
				node = node.Parent;
			}
			return false;
		}

		public class EtoOutlineDelegate : NSOutlineViewDelegate
		{
			WeakReference handler;
			public TreeGridViewHandler Handler { get { return (TreeGridViewHandler)handler.Target; } set { handler = new WeakReference(value); } }

			bool? collapsedItemIsSelected;
			ITreeGridItem lastSelected;

			static readonly IntPtr selIsGroupItem = Selector.GetHandle("outlineView:isGroupItem:");

			public override bool RespondsToSelector(Selector sel)
			{
				// AppKit asks this for every row whenever it recalculates the table's height, and each
				// call is an expensive trip back into managed code - so only offer it when it can be true.
				if (sel?.Handle == selIsGroupItem)
					return Handler?.ShowGroups == true;
				return base.RespondsToSelector(sel);
			}

			public override bool IsGroupItem(NSOutlineView outlineView, NSObject item)
			{
				return Handler?.ShowGroups == true && item != null && outlineView.LevelForItem(item) == 0;
			}

			public override bool ShouldSelectItem(NSOutlineView outlineView, NSObject item)
			{
				return Handler?.AllowGroupSelection == true || !IsGroupItem(outlineView, item);
			}

			public override bool ShouldEditTableColumn(NSOutlineView outlineView, NSTableColumn tableColumn, NSObject item)
			{
				var h = Handler;
				if (h == null)
					return false;
				var colHandler = h.GetColumn(tableColumn);
				var etoItem = h.GetEtoItem(item);
				var row = h.Control.RowForItem(item);

				var args = new GridViewCellEventArgs(colHandler.Widget, (int)row, colHandler.Column, etoItem);
				h.Callback.OnCellEditing(h.Widget, args);
				h.SetIsEditing(true);
				return true;
			}

			NSIndexSet previouslySelected;
			public override void SelectionDidChange(NSNotification notification)
			{
				var h = Handler;
				if (h == null)
					return;

				if (h.skipSelectionChanged > 0 || collapsedItemIsSelected == true)
					return;

				// didn't start a drag (when this was set), so clear this out when the selection changes
				h.CustomSelectedItems = null;

				if (h.SuppressSelectionChanged == 0)
				{
					h.Callback.OnSelectionChanged(h.Widget, EventArgs.Empty);
					var columns = NSIndexSet.FromNSRange(new NSRange(0, h.Control.TableColumns().Length));
					if (previouslySelected?.Count > 0)
						h.Control.ReloadData(previouslySelected, columns);
					var selected = h.Control.SelectedRows;
					if (selected?.Count > 0)
						h.Control.ReloadData(selected, columns);
					previouslySelected = selected;
				}
				
				// trigger when the selected item changes
				var item = h.SelectedItem;
				if (!ReferenceEquals(item, lastSelected))
				{
					h.Callback.OnSelectedItemChanged(h.Widget, EventArgs.Empty);
					lastSelected = item;
				}				
			}
			
			public override void ItemDidCollapse(NSNotification notification)
			{
				var reselect = collapsedItemIsSelected == true;
				collapsedItemIsSelected = null;
				var h = Handler;
				if (h == null || h.suppressExpandCollapseEvents > 0)
					return;
				var myitem = h.GetEtoItem(notification.UserInfo[(NSString)"NSObject"]);
				if (myitem != null)
				{
					if (reselect)
						h.skipSelectionChanged++;
					try
					{
						myitem.Expanded = false;
						h.Callback.OnCollapsed(h.Widget, new TreeGridViewItemEventArgs(myitem));
						if (reselect)
							h.SelectedItem = myitem;
					}
					finally
					{
						if (reselect)
							h.skipSelectionChanged--;
					}
				}
			}

			public override bool ShouldExpandItem(NSOutlineView outlineView, NSObject item)
			{
				var h = Handler;
				if (h == null || h.suppressExpandCollapseEvents > 0)
					return true;
				var myitem = h.GetEtoItem(item);
				if (myitem != null)
				{
					var args = new TreeGridViewItemCancelEventArgs(myitem);
					h.Callback.OnExpanding(h.Widget, args);
					return !args.Cancel;
				}
				return true;
			}

			public override bool ShouldCollapseItem(NSOutlineView outlineView, NSObject item)
			{
				var h = Handler;
				if (h == null || h.suppressExpandCollapseEvents > 0)
					return true;
				var myitem = h.GetEtoItem(item);
				if (myitem != null)
				{
					var args = new TreeGridViewItemCancelEventArgs(myitem);
					h.Callback.OnCollapsing(h.Widget, args);
					if (!args.Cancel && !h.AllowMultipleSelection)
						collapsedItemIsSelected = h.ChildIsSelected(myitem);
					else
						collapsedItemIsSelected = null;
					return !args.Cancel;
				}
				collapsedItemIsSelected = null;
				return true;
			}

			public override void ItemDidExpand(NSNotification notification)
			{
				var h = Handler;
				if (h == null || h.suppressExpandCollapseEvents > 0)
					return;
				var item = notification.UserInfo[(NSString)"NSObject"];
				var myitem = h.GetEtoItem(item);
				if (myitem != null)
				{
					myitem.Expanded = true;
					h.suppressExpandCollapseEvents++;
					h.ExpandItems(item);
					h.suppressExpandCollapseEvents--;
					h.Callback.OnExpanded(h.Widget, new TreeGridViewItemEventArgs(myitem));
					Application.Instance.AsyncInvoke(() => h.AutoSizeColumns(true));
				}
			}

			public override nfloat GetSizeToFitColumnWidth(NSOutlineView outlineView, nint column)
			{
				var h = Handler;
				if (h == null)
					return 20;
				var columns = outlineView.TableColumns();
				if (column >= (int)columns.Length)
					return 20;
				var colHandler = h.GetColumn(columns[column]);
				if (colHandler != null)
				{
					// turn on autosizing for this column again
					colHandler.AutoSize = true;
					Handler.DidSetAutoSizeColumn = true;
					Application.Instance.AsyncInvoke(() => h.DidSetAutoSizeColumn = false);
					return colHandler.GetPreferredWidth();
				}
				return 20;
			}

			public override void DidClickTableColumn(NSOutlineView outlineView, NSTableColumn tableColumn)
			{
				var h = Handler;
				if (h == null)
					return;
				var column = h.GetColumn(tableColumn);
				if (column.Sortable)
				{
					var args = new GridColumnEventArgs(column.Widget);
					h.Callback.OnColumnHeaderClick(h.Widget, args);
				}
			}

			public override void ColumnDidResize(NSNotification notification)
			{
				Handler?.ColumnDidResize(notification);
			}

			public override NSView GetView(NSOutlineView outlineView, NSTableColumn tableColumn, NSObject item)
			{
				var h = Handler;
				if (h != null)
				{
					if (tableColumn == null && h.ShowGroups)
						tableColumn = outlineView.TableColumns()[0];

					var colHandler = h.GetColumn(tableColumn);
					if (colHandler?.DataCell?.Handler is ICellHandler cellHandler)
					{
						var row = (int)outlineView.RowForItem(item);
						return cellHandler.GetViewForItem(outlineView, tableColumn, row, item, (obj, row) => obj != null ? ((EtoTreeItem)obj).Item : null).WithTableDirection(outlineView);
					}
				}
				return outlineView.MakeView(tableColumn?.Identifier ?? string.Empty, this);
			}

			public override void DidAddRowView(NSOutlineView outlineView, NSTableRowView rowView, nint row)
			{
				Handler?.OnDidAddRowView(rowView, row);
			}

			public override void DidRemoveRowView(NSOutlineView outlineView, NSTableRowView rowView, nint row)
			{
				var h = Handler;
				if (h == null)
					return;
				foreach (var col in h.ColumnHandlers)
				{
					if (col.DisplayIndex != -1)
					{
						var view = rowView.ViewAtColumn(col.DisplayIndex);
						col.DataCellHandler?.ViewRemoved(view);
					}
				}
			}

			public override void DidDragTableColumn(NSOutlineView outlineView, NSTableColumn tableColumn)
			{
				var h = Handler;
				if (h == null)
					return;
				var column = h.GetColumn(tableColumn);
				h.Callback.OnColumnOrderChanged(h.Widget, new GridColumnEventArgs(column.Widget));
			}
		}

		public class EtoDataSource : NSOutlineViewDataSource
		{
			WeakReference handler;
			public TreeGridViewHandler Handler { get { return (TreeGridViewHandler)handler.Target; } set { handler = new WeakReference(value); } }

			public override NSObject GetObjectValue(NSOutlineView outlineView, NSTableColumn tableColumn, NSObject item)
			{
				var h = Handler;
				if (h == null)
					return null;
				if (tableColumn == null && h.ShowGroups)
					tableColumn = outlineView.TableColumns()[0];

				var colHandler = h.GetColumn(tableColumn);
				var myitem = (EtoTreeItem)item;
				if (colHandler != null && myitem.Item != null)
					return colHandler.GetObjectValue(myitem.Item);
				return null;
			}

			public override void SetObjectValue(NSOutlineView outlineView, NSObject theObject, NSTableColumn tableColumn, NSObject item)
			{
				var h = Handler;
				if (h == null)
					return;
				var colHandler = h.GetColumn(tableColumn);
				var myitem = (EtoTreeItem)item;
				if (colHandler != null && myitem.Item != null)
				{
					colHandler.SetObjectValue(myitem.Item, theObject);

					h.SetIsEditing(false);
					var row = outlineView.RowForItem(item);
					h.Callback.OnCellEdited(h.Widget, new GridViewCellEventArgs(colHandler.Widget, (int)row, colHandler.Column, myitem.Item));
				}
			}

			public override bool ItemExpandable(NSOutlineView outlineView, NSObject item)
			{
				var h = Handler;
				if (item == null || h == null)
					return true;

				var myitem = Handler.GetEtoItem(item);
				return myitem != null && myitem.Expandable;
			}

			public override NSObject GetChild(NSOutlineView outlineView, nint childIndex, NSObject item)
			{
				var h = Handler;
				if (h == null)
					return null;
				Dictionary<int, EtoTreeItem> items;
				var myitem = item as EtoTreeItem;
				items = myitem == null ? h.topitems : myitem.Items;

				EtoTreeItem etoItem;
				if (!items.TryGetValue((int)childIndex, out etoItem))
				{
					var parentItem = myitem != null ? myitem.Item as ITreeGridStore<ITreeGridItem> : h.store;
					if (parentItem == null || childIndex < 0 || childIndex >= parentItem.Count)
					{
						// Rows are fetched lazily, so a store that changed without a reload can have fewer
						// children than the outline view still thinks it has. Show a blank row until it's reloaded.
						return new EtoTreeItem();
					}
					etoItem = new EtoTreeItem { Item = parentItem[(int)childIndex] };
					h.cachedItems[etoItem.Item] = etoItem;
					items.Add((int)childIndex, etoItem);
				}
				return etoItem;
			}

			public override nint GetChildrenCount(NSOutlineView outlineView, NSObject item)
			{
				var h = Handler;
				if (h?.store == null)
					return 0;

				if (item == null)
					return h.store.Count;

				var myitem = h.GetEtoItem(item) as ITreeGridStore<ITreeGridItem>;
				return myitem?.Count ?? 0;
			}

			public override NSDragOperation ValidateDrop(NSOutlineView outlineView, NSDraggingInfo info, NSObject item, nint index)
			{
				var h = Handler;
				if (h == null)
					return NSDragOperation.None;
				var etoInfo = GetDragInfo(info, item, index);
				var e = h.GetDragEventArgs(info, etoInfo);
				h.Callback.OnDragOver(h.Widget, e);
				if (e.AllowedEffects.HasFlag(e.Effects))
				{
					if (etoInfo.Position == GridDragPosition.Over)
						outlineView.SetDropItem(h.GetCachedItem(etoInfo.Item), -1);
					else
						outlineView.SetDropItem(h.GetCachedItem(etoInfo.Parent), etoInfo.InsertIndex);

					return e.Effects.ToNS();
				}
				else
					return NSDragOperation.None;
			}

			static Selector selGetChildIndex = new Selector("childIndexForItem:");

			TreeGridViewDragInfo GetDragInfo(NSDraggingInfo info, NSObject item, nint index)
			{
				var h = Handler;
				if (h == null)
					return null;
				var outlineView = h.Control;
				var position = GridDragPosition.Over;
				int? childIndex;
				object etoitem;
				object parent;

				if (index != -1)
				{
					childIndex = (int)index;
					var row = outlineView.GetRow(outlineView.ConvertPointFromView(info.DraggingLocation, null));

					var nchildren = outlineView.DataSource.GetChildrenCount(outlineView, item);
					if (nchildren > 0)
					{
						if (index == nchildren)
						{
							position = GridDragPosition.After;
							var childItem = outlineView.DataSource.GetChild(outlineView, nchildren - 1, item);
							etoitem = h.GetEtoItem(childItem);
							childIndex = (int)nchildren - 1;
						}
						else
						{
							var childItem = outlineView.DataSource.GetChild(outlineView, index, item);
							var itemRow = outlineView.RowForItem(childItem);
							if (itemRow > row)
							{
								if (index > 0)
								{
									childItem = outlineView.DataSource.GetChild(outlineView, index - 1, item);
									if (outlineView.RespondsToSelector(selGetChildIndex)) // 10.11+
										childIndex = (int?)outlineView.GetChildIndex(childItem);
									else
										childIndex = null;
								}
								else
								{
									childItem = null;
									childIndex = -1;
								}
								position = GridDragPosition.After;
							}
							else
							{
								position = GridDragPosition.Before;
							}

							etoitem = h.GetEtoItem(childItem);
						}
					}
					else
						etoitem = null;
					parent = h.GetEtoItem(item);
				}
				else
				{
					if (item == null)
						childIndex = -1;
					else if (outlineView.RespondsToSelector(selGetChildIndex)) // 10.11+
						childIndex = (int?)outlineView.GetChildIndex(item);
					else
						childIndex = null;

					etoitem = h.GetEtoItem(item);
					parent = (etoitem as ITreeGridItem)?.Parent;
				}
				return new TreeGridViewDragInfo(h.Widget, parent, etoitem, childIndex, position);
			}

			public override bool AcceptDrop(NSOutlineView outlineView, NSDraggingInfo info, NSObject item, nint index)
			{
				var h = Handler;
				if (h == null)
					return false;
				var e = h.GetDragEventArgs(info, GetDragInfo(info, item, index));
				h.Callback.OnDragLeave(h.Widget, e);
				h.Callback.OnDragDrop(h.Widget, e);
				return true;
			}

			public override void DraggingSessionEnded(NSOutlineView outlineView, NSDraggingSession session, CGPoint screenPoint, NSDragOperation operation)
			{
				var h = Handler;
				if (h == null)
					return;

				if (h.CustomSelectedItems != null)
				{
					h.CustomSelectedItems = null;
					h.Callback.OnSelectionChanged(h.Widget, EventArgs.Empty);
				}
				
				var allowedOperation = h.DragInfo?.AllowedOperation ?? NSDragOperation.None;
				var data = h.DragInfo?.Data;
				var args = new DragEventArgs(h.Widget, data, allowedOperation.ToEto(), screenPoint.ToEto(h.ContainerControl), Keyboard.Modifiers, Mouse.Buttons);
				args.Effects = operation.ToEto();
				h.Callback.OnDragEnd(h.Widget, args);
			}

			public override bool OutlineViewwriteItemstoPasteboard(NSOutlineView outlineView, NSArray items, NSPasteboard pboard)
			{
				var h = Handler;
				if (h == null)
					return false;

				if (h.Widget?.IsDisposed != false) return false;

				if (h.IsMouseDragging)
				{
					h.DragInfo = null;
					// give MouseMove event a chance to start the drag
					h.DragPasteboard = pboard;

					// check if the items are different than the selection so we can fire a changed event
					bool isDifferentSelection = (nint)items.Count != h.Control.SelectedRowCount;
					if (!isDifferentSelection)
					{
						// same count, ensure they're not different rows
						// typically only tests one entry here, as there's no way to drag more than a single non-selected item.
						var selectedRows = h.Control.SelectedRows.ToArray();
						for (var i = 0; i < selectedRows.Length; i++)
						{
							if (items.ValueAt((nuint)i) != h.Control.ItemAtRow((nint)selectedRows[i]).Handle)
							{
								isDifferentSelection = true;
								break;
							}
						}
					}

					if (isDifferentSelection)
					{
						h.CustomSelectedItems = GetItems(items).ToList();
						h.Callback.OnSelectionChanged(h.Widget, EventArgs.Empty);
					}
					var args = MacConversions.GetMouseEvent(h, NSApplication.SharedApplication.CurrentEvent, false);
					h.Callback.OnMouseMove(h.Widget, args);
					h.DragPasteboard = null;
					return h.DragInfo != null;
				}

				return false;
			}
		}

		public class EtoOutlineView : NSOutlineView, IMacControl
		{
			public WeakReference WeakHandler { get; set; }

			public TreeGridViewHandler Handler
			{
				get { return WeakHandler?.Target as TreeGridViewHandler; }
				set { WeakHandler = new WeakReference(value); }
			}

			public EtoOutlineView()
			{
			}

			public EtoOutlineView(IntPtr handle) : base(handle)
			{
			}

			public override CGRect FrameOfOutlineCellAtRow(nint row)
			{
				// this does "nothing" but it does make the outline cell center the disclosure triangle.
				return base.FrameOfOutlineCellAtRow(row);
			}

#if MACOS_NET
			public override NSImage DragImageForRows(NSIndexSet dragRows, NSTableColumn[] tableColumns, NSEvent dragEvent, ref CGPoint dragImageOffset)
			{
				var dragInfo = Handler?.DragInfo;
				var img = dragInfo?.DragImage;
				if (img != null)
				{
					dragImageOffset = dragInfo.GetDragImageOffset();
					return img;
				}
				return base.DragImageForRows(dragRows, tableColumns, dragEvent, ref dragImageOffset);
			}
#else
			static readonly IntPtr selDragImageForRowsWithIndexes_TableColumns_Event_Offset_Handle = Selector.GetHandle("dragImageForRowsWithIndexes:tableColumns:event:offset:");

			[Export("dragImageForRowsWithIndexes:tableColumns:event:offset:")]
			public NSImage DragImageForRows(NSIndexSet dragRows, NSTableColumn[] tableColumns, NSEvent dragEvent, ref CGPoint dragImageOffset)
			{
				var dragInfo = Handler?.DragInfo;
				var img = dragInfo?.DragImage;
				if (img != null)
				{
					dragImageOffset = dragInfo.GetDragImageOffset();
					return img;
				}

				NSArray nSArray = NSArray.FromNSObjects(tableColumns);
				NSImage result = Runtime.GetNSObject<NSImage>(Messaging.IntPtr_objc_msgSendSuper_IntPtr_IntPtr_IntPtr_ref_CGPoint(SuperHandle, selDragImageForRowsWithIndexes_TableColumns_Event_Offset_Handle, dragRows.Handle, nSArray.Handle, dragEvent.Handle, ref dragImageOffset));
				nSArray.Dispose();
				return result;
			}
#endif

			[Export("draggingSession:sourceOperationMaskForDraggingContext:")]
			public NSDragOperation DraggingSessionSourceOperationMask(NSDraggingSession session, IntPtr context)
			{
				return Handler?.DragInfo?.AllowedOperation ?? NSDragOperation.None;
			}

			[Export("ignoreModifierKeysForDraggingSession:")]
			public bool IgnoreModifierKeysForDraggingSession(NSDraggingSession session) => true;

			public override void RightMouseDown(NSEvent theEvent)
			{
				if (Handler?.HandleMouseEvent(theEvent) == true)
					return;
				base.RightMouseDown(theEvent);
				Handler?.TriggerMouseCallback();
			}

			public override void OtherMouseDown(NSEvent theEvent)
			{
				if (Handler?.HandleMouseEvent(theEvent) == true)
					return;
				base.OtherMouseDown(theEvent);
				Handler?.TriggerMouseCallback();
			}

			public override void MouseDown(NSEvent theEvent)
			{
				var h = Handler;
				if (h == null)
				{
					base.MouseDown(theEvent);
					return;
				}
				if (h.HandleMouseEvent(theEvent) == true)
					return;

				h.IsMouseDragging = true;
				base.MouseDown(theEvent);
				h.IsMouseDragging = false;
				h.TriggerMouseCallback();
			}

			public EtoOutlineView(TreeGridViewHandler handler)
			{
				WeakDelegate = new EtoOutlineDelegate { Handler = handler };
				WeakDataSource = new EtoDataSource { Handler = handler };
				//HeaderView = null,
				AutoresizesOutlineColumn = false;
				//AllowsColumnResizing = false,
				AllowsColumnReordering = false;
				FocusRingType = NSFocusRingType.None;
				ColumnAutoresizingStyle = NSTableViewColumnAutoresizingStyle.Uniform;
				SetDraggingSourceOperationMask(NSDragOperation.All, true);
				SetDraggingSourceOperationMask(NSDragOperation.All, false);
			}

			public override void DrawGrid(CGRect clipRect)
			{
				// Only draw gridlines for rows/columns with data, not for the empty space
			}
			
			public override void Layout()
			{
				// layout must occur after autosizing columns otherwise expanders don't show for some reason..
				Handler?.PerformLayout();
				base.Layout();
			}
			
			public override bool ValidateProposedFirstResponder(NSResponder responder, NSEvent forEvent)
			{
				var valid = base.ValidateProposedFirstResponder(responder, forEvent);
				return Handler?.ValidateProposedFirstResponder(responder, forEvent, valid) ?? valid;
			}
		}

		public override object EventObject
		{
			get { return Control; }
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case Grid.CellEditingEvent:
				case Grid.CellEditedEvent:
					// handled by delegate
					break;
				case TreeGridView.ActivatedEvent:
					Widget.KeyDown += (sender, e) =>
					{
						if (!e.Handled && e.KeyData == Keys.Enter)
						{
							Callback.OnActivated(Widget, new TreeGridViewItemEventArgs(SelectedItem));
							e.Handled = true;
						}
					};
					Widget.MouseDoubleClick += (sender, e) =>
					{
						var cell = GetCellAt(e.Location);
						if (cell.Item != null)
						{
							Callback.OnActivated(Widget, new TreeGridViewItemEventArgs(SelectedItem));
							e.Handled = true;
						}
					};
					break;
				case TreeGridView.ExpandedEvent:
				case TreeGridView.ExpandingEvent:
				case TreeGridView.CollapsedEvent:
				case TreeGridView.CollapsingEvent:
				case TreeGridView.SelectedItemChangedEvent:
				case Grid.SelectionChangedEvent:
				case Grid.ColumnHeaderClickEvent:
				case Grid.ColumnOrderChangedEvent:
					// handled in delegate
					break;
				case Grid.CellDoubleClickEvent:
				case Grid.CellClickEvent:
					// Handled in EtoOutlineView
					break;
				case Grid.CellFormattingEvent:
					break;
				case Grid.RowFormattingEvent:
					break;
				case Eto.Forms.Control.DragOverEvent:
				case Eto.Forms.Control.DragDropEvent:
					// handled in EtoDataSource
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		protected override EtoOutlineView CreateControl()
		{
			return new EtoOutlineView(this);
		}

		public ITreeGridStore<ITreeGridItem> DataStore
		{
			get { return store; }
			set
			{
				Control.BeginUpdates();
				store = value;
				topitems.Clear();
				cachedItems.Clear();
				Control.ReloadData();
				suppressExpandCollapseEvents++;
				ExpandItems(null);
				suppressExpandCollapseEvents--;
				Control.EndUpdates();

				AutoSizeColumns(true);
				ResetAutoSizedColumns();
				InvalidateMeasure();
			}
		}

		static IEnumerable<ITreeGridItem> GetParents(ITreeGridItem item)
		{
			var parent = item.Parent;
			while (parent != null)
			{
				yield return parent;
				parent = parent.Parent;
			}
		}

		EtoTreeItem GetCachedItem(object item)
		{
			if (ReferenceEquals(item, null))
				return null;
			EtoTreeItem myitem;
			return cachedItems.TryGetValue(item, out myitem) ? myitem : null;
		}

		// Native items are only created for rows NSOutlineView has asked for, so a visible row may not be cached yet.
		EtoTreeItem GetVisibleItem(ITreeGridItem item)
		{
			if (item == null)
				return null;
			var cachedItem = GetCachedItem(item);
			if (cachedItem != null && Control.RowForItem(cachedItem) >= 0)
				return cachedItem;

			EtoTreeItem nativeParent = null;
			IDataStore<ITreeGridItem> container = store;
			var parent = item.Parent;
			if (parent != null && !ReferenceEquals(parent, store))
			{
				// a parent that isn't shown is a hidden root, so its children are the top level rows
				nativeParent = GetVisibleItem(parent);
				if (nativeParent != null)
				{
					if (!Control.IsItemExpanded(nativeParent))
						return null;
					container = parent as IDataStore<ITreeGridItem>;
				}
			}

			var count = container?.Count ?? 0;
			for (int i = 0; i < count; i++)
			{
				if (ReferenceEquals(container[i], item))
					return Control.GetChild(i, nativeParent) as EtoTreeItem;
			}
			return null;
		}

		int CountRows(ITreeGridItem item)
		{
			if (!item.Expanded)
				return 0;

			var rows = 0;
			var container = item as IDataStore<ITreeGridItem>;
			if (container != null)
			{
				rows += container.Count;
				for (int i = 0; i < container.Count; i++)
				{
					rows += CountRows(container[i]);
				}
			}
			return rows;
		}

		int FindRow(IDataStore<ITreeGridItem> container, ITreeGridItem item)
		{
			int row = 0;
			for (int i = 0; i < container.Count; i++)
			{
				var current = container[i];
				if (object.ReferenceEquals(current, item))
				{
					return row;
				}
				row++;
				row += CountRows(current);
			}
			return -1;
		}

		int? ExpandToItem(ITreeGridItem item)
		{
			// top level items have no parent when the store isn't an item itself, e.g. a TreeGridItemCollection
			var parents = GetParents(item).TakeWhile(p => !ReferenceEquals(p, store)).Reverse();
			IDataStore<ITreeGridItem> lastParent = store;
			var row = 0;
			foreach (var parent in parents)
			{
				if (lastParent == null)
					return null;
				var foundRow = FindRow(lastParent, parent);
				if (foundRow == -1)
					return null;
				row += foundRow;
				var foundItem = Control.ItemAtRow(row) as EtoTreeItem;
				if (foundItem == null)
					return null;
				Control.ExpandItem(foundItem);
				foundItem.Item.Expanded = true;
				row++;
				lastParent = parent as IDataStore<ITreeGridItem>;
			}
			if (lastParent != null)
			{
				var foundRow = FindRow(lastParent, item);
				if (foundRow == -1)
					return null;

				return foundRow + row;
			}
			return null;
		}

		public ITreeGridItem SelectedItem
		{
			get
			{
				var row = Control.SelectedRow;
				if (row == -1)
					return null;
				var myitem = (EtoTreeItem)Control.ItemAtRow(row);
				return myitem.Item;
			}
			set
			{
				if (value == null)
					Control.DeselectAll(Control);
				else
				{
					EtoTreeItem myitem;
					if (cachedItems.TryGetValue(value, out myitem))
					{
						var cachedRow = Control.RowForItem(myitem);
						if (cachedRow >= 0)
						{
							Control.SelectRow((nint)cachedRow, false);
							ScrollToRow((int)cachedRow);
							return;
						}
					}

					Control.BeginUpdates();
					var row = ExpandToItem(value);
					Control.EndUpdates();
					if (row != null)
					{
						Control.SelectRow((nint)row.Value, false);
						ScrollToRow((int)row.Value);
					}
				}
			}
		}

		void ExpandItems(NSObject parent)
		{
			var parentStore = parent == null ? store : (parent as EtoTreeItem)?.Item as ITreeGridStore<ITreeGridItem>;
			var count = parentStore?.Count ?? 0;

			for (int i = 0; i < count; i++)
			{
				// check the model first - materializing the native item for every row is expensive
				if (parentStore[i]?.Expanded != true)
					continue;
				var item = Control.GetChild(i, parent) as EtoTreeItem;
				if (item != null && !Control.IsItemExpanded(item))
				{
					Control.ExpandItem(item);
					ExpandItems(item);
				}
			}
		}

		// Kept alive here since NSOutlineView doesn't retain its outline column.
		NSTableColumn placeholderOutlineColumn;

		protected override void RemoveTableColumn(NSTableColumn tableColumn)
		{
			// NSOutlineView won't remove its outline column, and ignores null,
			// so hand it a detached column until UpdateColumns picks the real one.
			if (Control.OutlineTableColumn == tableColumn)
				Control.OutlineTableColumn = placeholderOutlineColumn ??= new NSTableColumn();
			base.RemoveTableColumn(tableColumn);
		}

		protected override void UpdateColumns()
		{
			base.UpdateColumns();
			if (Widget.Columns.Count > 0)
				Control.OutlineTableColumn = ((GridColumnHandler)Widget.Columns[0].Handler).Control;
			else if (Widget.Columns.Count == 0)
				Control.OutlineTableColumn = null;
		}

		public override object GetItem(int row)
		{
			var item = Control.ItemAtRow(row) as EtoTreeItem;
			return item != null ? item.Item : null;
		}

		public void ReloadData()
		{
			skipSelectionChanged++;
			suppressExpandCollapseEvents++;
			var selection = SelectedItems.ToList();

			var contentView = ScrollView.ContentView;
			var loc = contentView.Bounds.Location;
			if (!Control.IsFlipped)
				loc.Y = Control.Frame.Height - contentView.Frame.Height - loc.Y;

			Control.BeginUpdates();
			topitems.Clear();
			cachedItems.Clear();
			Control.ReloadData();
			ExpandItems(null);

			if (Control.IsFlipped)
				contentView.ScrollToPoint(loc);
			else
				contentView.ScrollToPoint(new CGPoint(loc.X, Control.Frame.Height - contentView.Frame.Height - loc.Y));

			Control.EndUpdates();

			// EndUpdates() applies the pending reload, which clears the selection - so restore it after.
			bool isSelectionChanged = false;
			foreach (var sel in selection)
			{
				var nativeItem = GetVisibleItem(sel as ITreeGridItem);
				if (nativeItem == null)
				{
					isSelectionChanged = true;
					continue;
				}
				var row = Control.RowForItem(nativeItem);
				if (row >= 0)
					Control.SelectRow((nint)row, true);
				else
					isSelectionChanged = true;
			}

			ScrollView.ReflectScrolledClipView(contentView);
			suppressExpandCollapseEvents--;
			skipSelectionChanged--;

			if (isSelectionChanged)
			{
				Callback.OnSelectionChanged(Widget, EventArgs.Empty);
			}
		}

		public IEnumerable<object> SelectedItems => CustomSelectedItems ?? SelectedItemsFromRows();

		public override IEnumerable<int> SelectedRows
		{
			get
			{
				var items = CustomSelectedItems;
				if (items != null)
					return GetRowsForItems(items);
					
				return base.SelectedRows;
			}
			set
			{
				base.SelectedRows = value;
			}
		}

		private IEnumerable<int> GetRowsForItems(IEnumerable<object> items)
		{
			foreach (var item in items)
			{
				var cachedItem = GetCachedItem(item);
				if (cachedItem != null)
					yield return (int)Control.RowForItem(cachedItem);
			}
		}

		IEnumerable<object> SelectedItemsFromRows()
		{
			foreach (var row in Control.SelectedRows)
			{
				var item = Control.ItemAtRow((nint)row) as EtoTreeItem;
				if (item != null)
					yield return item.Item;
			}
		}

		public void ReloadItem(ITreeGridItem item, bool reloadChildren)
		{
			EtoTreeItem myitem;
			if (cachedItems.TryGetValue(item, out myitem))
			{
				if (reloadChildren)
				{
					skipSelectionChanged++;
					suppressExpandCollapseEvents++;
					var selectedItem = SelectedItem;
					var selection = SelectedItems.ToList();
					var row = Control.RowForItem(myitem);
					if (row >= 0)
						topitems.Remove((int)row);
					myitem.Items.Clear();

					Control.ReloadItem(myitem, true);
					SetItemExpansion(myitem);
					ExpandItems(myitem);
					AutoSizeColumns(true);
					var isSelectionChanged = false;
					foreach (var sel in selection)
					{
						var nativeItem = GetVisibleItem(sel as ITreeGridItem);
						row = nativeItem != null ? Control.RowForItem(nativeItem) : -1;
						if (row >= 0)
							Control.SelectRow((nint)row, true);
						else
							isSelectionChanged = true;
					}
					skipSelectionChanged--;
					suppressExpandCollapseEvents--;
					if (isSelectionChanged)
					{
						Callback.OnSelectionChanged(Widget, EventArgs.Empty);
						if (!ReferenceEquals(selectedItem, SelectedItem))
							Callback.OnSelectedItemChanged(Widget, EventArgs.Empty);
					}
				}
				else
				{
					Control.ReloadItem(myitem, false);
				}
			}
			else if (reloadChildren)
				ReloadData();
		}

		void SetItemExpansion(NSObject parent)
		{
			suppressExpandCollapseEvents++;
			var item = parent as EtoTreeItem;
			if (item != null && item.Item.Expandable && item.Item.Expanded != Control.IsItemExpanded(item))
			{
				if (item.Item.Expanded)
					Control.ExpandItem(item);
				else
					Control.CollapseItem(item, false);
			}
			suppressExpandCollapseEvents--;
		}
		
		public TreeGridCell GetCellAt(PointF location)
		{
			int columnIndex;
			int rowIndex;
			object item;
			bool isHeader;

			if (ShowHeader)
			{
				// check if we're over header first, as data can be under the header
				var headerBounds = Control.HeaderView.Bounds.ToEto();
				var nslocation = (location + headerBounds.Location).ToNS();
				columnIndex = (int)Control.HeaderView.GetColumn(nslocation);
				isHeader = columnIndex != -1 || headerBounds.Contains(nslocation.ToEto());
			}
			else
			{
				columnIndex = -1;
				isHeader = false;
			}
			
			// not over header, check where we are in the data cells
			if (!isHeader)
			{
				var nslocation = (location + ScrollView.ContentView.Bounds.Location.ToEto()).ToNS();
				columnIndex = (int)Control.GetColumn(nslocation);
				rowIndex = (int)Control.GetRow(nslocation);
				item = GetItem(rowIndex);
			}
			else
			{
				rowIndex = -1;
				item = null;
			}
			
			GridCellType cellType;
			if (isHeader)
				cellType = GridCellType.ColumnHeader;
			else if (columnIndex != -1 && rowIndex != -1)
				cellType = GridCellType.Data;
			else
				cellType = GridCellType.None;

			columnIndex = DisplayIndexToColumnIndex(columnIndex);
			var column = columnIndex != -1 ? Widget.Columns[columnIndex] : null;
			return new TreeGridCell(column, columnIndex, cellType, item);
		}

		public TreeGridViewDragInfo GetDragInfo(DragEventArgs args) => args.ControlObject as TreeGridViewDragInfo;


		static readonly object CustomSelectedItems_Key = new object();

		IList<object> CustomSelectedItems
		{
			get { return Widget.Properties.Get<IList<object>>(CustomSelectedItems_Key); }
			set { Widget.Properties.Set(CustomSelectedItems_Key, value); }
		}

		static IEnumerable<object> GetItems(NSArray items)
		{
			for (nuint i = 0; i < items.Count; i++)
			{
				var item = items.GetItem<EtoTreeItem>(i);
				if (item != null)
					yield return item.Item;
			}
		}

		ITreeGridItem GetEtoItem(NSObject item) => (item as EtoTreeItem)?.Item;

		public override ContextMenu ContextMenu
		{
			get => base.ContextMenu;
			set
			{
				var old = ContextMenu;
				if (old != null)
				{
					old.Opening -= ContextMenu_Opening;
				}
				base.ContextMenu = value;
				if (value != null)
				{
					value.Opening += ContextMenu_Opening;
				}
			}
		}

		void ContextMenu_Closed(object sender, EventArgs e)
		{
			var menu = (ContextMenu)sender;
			menu.Closed -= ContextMenu_Closed;

			// action is called after this, so we can't clear selected items immediately
			if (CustomSelectedItems != null)
			{
				Application.Instance.AsyncInvoke(() =>
				{
					CustomSelectedItems = null;
					Callback.OnSelectionChanged(Widget, EventArgs.Empty);
				});
			}
		}

		void ContextMenu_Opening(object sender, EventArgs e)
		{
			var row = (int)Control.ClickedRow;
			if (!SelectedRows.Contains(row))
			{
				var menu = (ContextMenu)sender;
				menu.Closed += ContextMenu_Closed;
				CustomSelectedItems = new[] { GetItem(row) };
				Callback.OnSelectionChanged(Widget, EventArgs.Empty);
			}
		}
	}
}

