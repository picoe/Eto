namespace Eto.WinUI.Forms.Controls;

public class GridViewHandler : GridHandler<GridView, GridView.ICallback>, GridView.IHandler
{
	IEnumerable<object>? _store;
	IList? _list;

	protected override object? GetItemAtRow(int row)
	{
		if (_list == null || row < 0 || row >= _list.Count)
			return null;
		return _list[row];
	}

	protected override int GetRowOfItem(object? item) => _list?.IndexOf(item) ?? -1;

	protected override int RowCount => _list?.Count ?? 0;

	public IEnumerable<object>? DataStore
	{
		get => _store;
		set
		{
			if (Control.ItemsSource is EtoGridCollection old)
				old.Unregister();
			if (_list is INotifyCollectionChanged oldList)
				oldList.CollectionChanged -= List_CollectionChanged;

			_store = value;
			if (_store == null)
			{
				_list = null;
				SetItemsSource(null);
				CheckSelectionChanged();
				return;
			}
			// must use an observable list so the grid updates when the collection changes
			if (_store is IList list && _store is INotifyCollectionChanged)
				_list = new EtoGridCollection(list);
			else
				_list = new EtoGridCollection(new ObservableCollection<object>(_store));
			SetItemsSource(_list);
			// subscribe after the grid so we see the selection after it has processed the change
			if (_list is INotifyCollectionChanged newList)
				newList.CollectionChanged += List_CollectionChanged;
			CheckSelectionChanged();
			EnsureSelection();
		}
	}

	void List_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		if (e.Action == NotifyCollectionChangedAction.Reset && sender is INotifyCollectionChanged source)
			OnItemsReset(source, List_CollectionChanged);
		RestoreSelectionAfterChange();
	}

	public IEnumerable<object> SelectedItems => Control.SelectedItems.Cast<object>().ToList();

	public void ReloadData(IEnumerable<int> rows)
	{
		SkipSelectionChanged = true;
		try
		{
			RefreshCells();
		}
		finally
		{
			SkipSelectionChanged = false;
		}
	}

	public GridCell GetCellAt(PointF location)
	{
		var info = GetCellInfo(location);
		return new GridCell(info.Column, info.ColumnIndex, info.RowIndex, info.CellType, info.Item);
	}

	public GridViewDragInfo? GetDragInfo(DragEventArgs args) => args.ControlObject as GridViewDragInfo;

	// DragOver can change where it drops, which the drop then needs to use
	GridViewDragInfo? _lastDragInfo;

	protected override object? GetDragControlObject(mux.DragEventArgs e)
	{
		var (row, position) = GetDragRow(e);
		if (row == null)
			return new GridViewDragInfo(Widget, null, -1, GridDragPosition.Over);
		return new GridViewDragInfo(Widget, row.DataContext, row.GetIndex(), position);
	}

	protected override void OnDragOverHandled(DragEventArgs args)
	{
		base.OnDragOverHandled(args);
		var info = _lastDragInfo = GetDragInfo(args);
		var row = info != null && args.Effects != DragEffects.None ? GetLoadedRow(info.Index) : null;
		if (info == null || row == null)
		{
			HideDragIndicator();
			return;
		}
		var insertIndex = info.InsertIndex;
		ShowDragIndicator(row, insertIndex != -1, insertIndex == info.Index);
	}

	protected override void OnBeforeDragDrop(DragEventArgs args)
	{
		base.OnBeforeDragDrop(args);
		var lastInfo = _lastDragInfo;
		if (lastInfo?.IsChanged == true && GetDragInfo(args) is GridViewDragInfo info)
		{
			info.Index = lastInfo.Index;
			info.Position = lastInfo.Position;
		}
	}

	protected override void ResetDragState()
	{
		base.ResetDragState();
		_lastDragInfo = null;
		HideDragIndicator();
	}
}
