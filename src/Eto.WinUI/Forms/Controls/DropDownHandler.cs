namespace Eto.WinUI.Forms.Controls;


public interface IEtoBindingSource<T>
{
	IIndirectBinding<T>? Binding { get; }
}

public class EtoComboBox : muc.ComboBox, IEtoBindingSource<string>
{
	// weak, as WinUI can hold on to a ComboBox that was never loaded
	WeakReference<IWinUIFrameworkElement>? _handler;

	public IWinUIFrameworkElement? Handler
	{
		get => _handler != null && _handler.TryGetTarget(out var handler) ? handler : null;
		set => _handler = value != null ? new WeakReference<IWinUIFrameworkElement>(value) : null;
	}
	public IIndirectBinding<string>? Binding { get; set; }

	protected override wf.Size MeasureOverride(wf.Size availableSize)
	{
		return Handler?.MeasureOverride(availableSize, base.MeasureOverride) ?? base.MeasureOverride(availableSize);
	}
}

public class DropDownHandler : DropDownHandler<EtoComboBox, DropDown, DropDown.ICallback>, DropDown.IHandler
{
}

public class DropDownHandler<TControl, TWidget, TCallback> : WinUIControl<TControl, TWidget, TCallback>, DropDown.IHandler
	where TControl : EtoComboBox, new()
	where TWidget : DropDown
	where TCallback : DropDown.ICallback
{
	public bool ShowBorder { get; set; }
	IEnumerable<object>? _store;
	public IEnumerable<object>? DataStore
	{
		get => _store;
		set
		{
			// keep the selected item when it's in the new list, and only report a change when its index moves
			var oldIndex = Control.SelectedIndex;
			var oldItem = Control.SelectedItem;
			_suppressSelectionChanged++;
			try
			{
				_store = value;
				var source = _store;
				if (_store is not INotifyCollectionChanged && _store != null)
					source = new ObservableCollection<object>(_store);
				Control.ItemsSource = source;
				Control.SelectedIndex = oldItem != null ? IndexOf(_store, oldItem) : -1;
			}
			finally
			{
				_suppressSelectionChanged--;
			}
			if (Control.SelectedIndex != oldIndex)
				Callback.OnSelectedIndexChanged(Widget, EventArgs.Empty);
		}
	}

	int _suppressSelectionChanged;

	static int IndexOf(IEnumerable<object>? items, object item)
	{
		if (items == null)
			return -1;
		var index = 0;
		foreach (var current in items)
		{
			if (Equals(current, item))
				return index;
			index++;
		}
		return -1;
	}
	public int SelectedIndex
	{
		get => Control.SelectedIndex;
		set => Control.SelectedIndex = value;
	}
	private IIndirectBinding<string>? _itemTextBinding;
	public IIndirectBinding<string>? ItemTextBinding
	{
		get => _itemTextBinding;
		set => _itemTextBinding = Control.Binding = value;
	}

	private IIndirectBinding<string>? _itemKeyBinding;
	public IIndirectBinding<string>? ItemKeyBinding
	{
		get => _itemKeyBinding;
		set => _itemKeyBinding = value;
	}

	protected override TControl CreateControl() => new TControl { Handler = this };
	protected override void Initialize()
	{
		base.Initialize();
		Control.ItemTemplate = mux.Application.Current.Resources["StringItemTemplate"] as mux.DataTemplate;
		// WinUI can hold on to a ComboBox that was never loaded, so this only references the handler weakly
		var weak = new WeakReference<DropDownHandler<TControl, TWidget, TCallback>>(this);
		Control.SelectionChanged += (sender, e) =>
		{
			if (weak.TryGetTarget(out var handler))
				handler.Control_SelectionChanged(sender, e);
		};
	}

	private void Control_SelectionChanged(object sender, muc.SelectionChangedEventArgs e)
	{
		if (_suppressSelectionChanged > 0)
			return;
		Callback.OnSelectedIndexChanged(Widget, EventArgs.Empty);
	}

	public override void AttachEvent(string id)
	{
		switch (id)
		{
			case DropDown.DropDownOpeningEvent:
				Control.DropDownOpened += (sender, e) => Callback.OnDropDownOpening(Widget, EventArgs.Empty);
				break;
			case DropDown.DropDownClosedEvent:
				Control.DropDownClosed += (sender, e) => Callback.OnDropDownClosed(Widget, EventArgs.Empty);
				break;
			default:
				base.AttachEvent(id);
				break;
		}
	}

}
