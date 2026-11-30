namespace Eto.WinUI.Forms.Controls;

public class TabControlHandler : WinUIContainer<muc.TabView, TabControl, TabControl.ICallback>, TabControl.IHandler
{
	readonly EtoContentControl _container;
	int _lastSelectedIndex = -1;
	int _suppressSelectedIndexChanged;
	DockPosition _tabPosition = DockPosition.Top;
	bool _isUnloaded;
	object? _unloadedSelection;

	public TabControlHandler()
	{
		_container = new EtoContentControl { Handler = this };
	}

	protected override muc.TabView CreateControl() => new muc.TabView
	{
		IsAddTabButtonVisible = false,
		CanReorderTabs = false,
		CanDragTabs = false,
		TabWidthMode = muc.TabViewWidthMode.SizeToContent,
		CloseButtonOverlayMode = muc.TabViewCloseButtonOverlayMode.Auto,
		HorizontalAlignment = mux.HorizontalAlignment.Stretch,
		VerticalAlignment = mux.VerticalAlignment.Stretch
	};

	protected override void Initialize()
	{
		base.Initialize();
		_container.Content = Control;
		// the native SelectionChanged only fires once templated, so watch the property instead
		Control.RegisterPropertyChangedCallback(muc.TabView.SelectedIndexProperty, (sender, dp) => HandleSelectedIndexChanged());
		Control.SelectionChanged += (sender, e) => HandleSelectedIndexChanged();
		Control.Loaded += (sender, e) => HandleSelectedIndexChanged();
	}

	// TabView can report a selection it doesn't have, e.g. the first tab once loaded without any tabs
	int NativeSelectedIndex
	{
		get
		{
			if (_isUnloaded)
				return _unloadedSelection != null ? Control.TabItems.IndexOf(_unloadedSelection) : -1;
			var index = Control.SelectedIndex;
			return index >= 0 && index < Control.TabItems.Count ? index : -1;
		}
	}

	void SetNativeSelectedItem(object? item)
	{
		if (_isUnloaded)
		{
			_unloadedSelection = item;
			HandleSelectedIndexChanged();
		}
		else if (item != null)
			Control.SelectedItem = item;
		else
			Control.SelectedIndex = -1;
	}

	void SetNativeSelectedIndex(int index) => SetNativeSelectedItem(index >= 0 && index < Control.TabItems.Count ? Control.TabItems[index] : null);

	public override void OnUnLoad(EventArgs e)
	{
		base.OnUnLoad(e);
		// WinUI keeps the selected tab, and so this control and everything around it, alive after it is removed
		var index = NativeSelectedIndex;
		_unloadedSelection = index >= 0 ? Control.TabItems[index] : null;
		_isUnloaded = true;
		Control.SelectedIndex = -1;
	}

	public override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);
		if (!_isUnloaded)
			return;
		var item = _unloadedSelection;
		_unloadedSelection = null;
		_isUnloaded = false;
		if (item != null && Control.TabItems.Contains(item))
			Control.SelectedItem = item;
	}

	void HandleSelectedIndexChanged()
	{
		var index = NativeSelectedIndex;
		if (index >= 0 && index < Widget.Pages.Count && !Widget.Pages[index].Visible)
		{
			// TabView selects the first tab when loaded, even when it is hidden
			var pages = Widget.Pages;
			var next = pages.Skip(index + 1).FirstOrDefault(r => r.Visible) ?? pages.Take(index).LastOrDefault(r => r.Visible);
			SetNativeSelectedIndex(next != null ? pages.IndexOf(next) : -1);
			return;
		}
		if (index == _lastSelectedIndex)
			return;
		_lastSelectedIndex = index;
		if (_suppressSelectedIndexChanged == 0)
			Callback.OnSelectedIndexChanged(Widget, EventArgs.Empty);
	}

	public override mux.FrameworkElement ContainerControl => _container;

	public override Color BackgroundColor
	{
		get => Control.Background.ToEtoColor();
		set => Control.Background = value.ToWinUIBrush();
	}

	public int SelectedIndex
	{
		get => NativeSelectedIndex;
		set
		{
			// a collapsed tab can still be selected, showing a page without a tab
			if (value >= 0 && value < Widget.Pages.Count && !Widget.Pages[value].Visible)
				return;
			SetNativeSelectedIndex(value);
		}
	}

	// TabView only supports tabs along the top
	public DockPosition TabPosition
	{
		get => _tabPosition;
		set => _tabPosition = value;
	}

	public void InsertTab(int index, TabPage page)
	{
		var item = page.GetContainerControl();
		_suppressSelectedIndexChanged++;
		if (index == -1 || index >= Control.TabItems.Count)
			Control.TabItems.Add(item);
		else
			Control.TabItems.Insert(index, item);
		_suppressSelectedIndexChanged--;

		if (NativeSelectedIndex == -1 && page.Visible)
			SetNativeSelectedItem(item);
		else
			_lastSelectedIndex = NativeSelectedIndex;
	}

	internal void SetPageVisible(TabPage page, bool visible)
	{
		var item = page.GetContainerControl();
		if (visible)
		{
			if (NativeSelectedIndex == -1)
				SetNativeSelectedItem(item);
			return;
		}
		if (!ReferenceEquals(_isUnloaded ? _unloadedSelection : Control.SelectedItem, item))
			return;
		// prefer the next visible page, like the other platforms
		var index = Widget.Pages.IndexOf(page);
		var next = Widget.Pages.Skip(index + 1).FirstOrDefault(r => r.Visible)
			?? Widget.Pages.Take(index).LastOrDefault(r => r.Visible);
		SetNativeSelectedItem(next?.GetContainerControl());
	}

	public void ClearTabs()
	{
		_suppressSelectedIndexChanged++;
		Control.TabItems.Clear();
		_unloadedSelection = null;
		_lastSelectedIndex = NativeSelectedIndex;
		_suppressSelectedIndexChanged--;
	}

	public void RemoveTab(int index, TabPage page)
	{
		var isSelected = NativeSelectedIndex == index;
		_suppressSelectedIndexChanged++;
		Control.TabItems.Remove(page.GetContainerControl());
		if (isSelected && NativeSelectedIndex == -1 && Control.TabItems.Count > 0)
		{
			var next = Widget.Pages.Skip(index).FirstOrDefault(r => r.Visible && !ReferenceEquals(r, page))
				?? Widget.Pages.Take(index).LastOrDefault(r => r.Visible);
			if (next != null)
				SetNativeSelectedItem(next.GetContainerControl());
		}
		_lastSelectedIndex = NativeSelectedIndex;
		_suppressSelectedIndexChanged--;
		if (Widget.Loaded && isSelected)
			Callback.OnSelectedIndexChanged(Widget, EventArgs.Empty);
	}
}
