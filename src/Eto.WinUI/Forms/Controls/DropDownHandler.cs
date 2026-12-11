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

	internal event EventHandler? ItemsChanged;

	protected override void OnItemsChanged(object e)
	{
		base.OnItemsChanged(e);
		ItemsChanged?.Invoke(this, EventArgs.Empty);
		InvalidateMeasure();
	}

	internal mux.DependencyObject? GetPart(string name) => GetTemplateChild(name);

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
				_itemsWidthKey = null;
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
		set
		{
			_itemTextBinding = Control.Binding = value;
			_itemsWidthKey = null;
			Control.InvalidateMeasure();
		}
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
		Control.ItemsChanged += (sender, e) =>
		{
			if (weak.TryGetTarget(out var handler))
				handler._itemsWidthKey = null;
		};
	}

	object? _itemsWidthKey;
	double _itemsWidth;
	muc.TextBlock? _measureTextBlock;

	public override wf.Size MeasureOverride(wf.Size constraint, Func<wf.Size, wf.Size> measure)
	{
		// a specified width never needs the items measured, which matters for long lists such as fonts
		if (!double.IsNaN(UserPreferredSize.Width))
			return base.MeasureOverride(constraint, measure);

		// size to the widest item like other platforms, so the layout doesn't shift when the selection changes
		return base.MeasureOverride(constraint, c =>
		{
			var desired = measure(c);
			var width = GetWidestItemWidth();
			if (width > desired.Width)
				desired.Width = Math.Min(width, c.Width);
			return desired;
		});
	}

	double GetWidestItemWidth()
	{
		var chrome = GetChromeWidth();
		if (chrome == null)
			return 0;

		// recalculated when the font changes, as nothing tells the handler
		var key = (Control.FontFamily, Control.FontSize, Control.FontWeight.Weight, Control.FontStyle, Control.FontStretch);
		if (!Equals(key, _itemsWidthKey))
		{
			_itemsWidth = MeasureItemsWidth();
			_itemsWidthKey = key;
		}
		return _itemsWidth > 0 ? _itemsWidth + chrome.Value : 0;
	}

	double MeasureItemsWidth()
	{
		if (_store == null)
			return 0;
		var textBlock = _measureTextBlock ??= new muc.TextBlock();
		textBlock.FontFamily = Control.FontFamily;
		textBlock.FontSize = Control.FontSize;
		textBlock.FontWeight = Control.FontWeight;
		textBlock.FontStyle = Control.FontStyle;
		textBlock.FontStretch = Control.FontStretch;
		var infinite = new wf.Size(double.PositiveInfinity, double.PositiveInfinity);
		double width = 0;
		foreach (var item in _store)
		{
			textBlock.Text = _itemTextBinding?.GetValue(item) ?? string.Empty;
			textBlock.Measure(infinite);
			width = Math.Max(width, textBlock.DesiredSize.Width);
		}
		textBlock.Text = string.Empty;
		return Math.Ceiling(width);
	}

	// the space around the text in the closed box, or null until the template is applied
	double? GetChromeWidth()
	{
		if (Control.IsEditable)
		{
			if (Control.GetPart("EditableText") is not muc.TextBox textBox)
				return null;
			return textBox.Padding.Left + textBox.Padding.Right + textBox.BorderThickness.Left + textBox.BorderThickness.Right;
		}

		if (Control.GetPart("ContentPresenter") is not mux.FrameworkElement presenter)
			return null;
		var width = presenter.Margin.Left + presenter.Margin.Right;
		// the drop down arrow has its own fixed column
		if (presenter.Parent is muc.Grid grid)
			width += grid.ColumnDefinitions.Where(r => r.Width.IsAbsolute).Sum(r => r.Width.Value);
		return width;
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
