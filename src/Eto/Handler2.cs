using System.Collections.Concurrent;
namespace Eto;

public class DependencyProperty<TControl, TValue>
{
	internal object EventKey = new object();

	public TValue DefaultValue { get; set; }

	public DependencyProperty()
	{
	}

	public DependencyProperty(TValue defaultValue)
	{
		DefaultValue = defaultValue;
	}

	public bool IsSupported
	{
		get
		{
			var h = Platform.Instance.CreateShared(typeof(TControl)) as IHandler2;
			return h?.SupportsProperty(this) ?? false;
		}
	}
}

public class DependencyEvent<TControl, TArgs>
	where TArgs : EventArgs
{
	Action<TControl, TArgs> _callback;
	Expression<Action<TControl, TArgs>> _callbackExpression;
	Action<TControl, TArgs> Callback => _callback ?? (_callback = _callbackExpression.Compile());

	string _id;
	public string ID => _id ?? (_id = Guid.NewGuid().ToString());

	public DependencyEvent(Expression<Action<TControl, TArgs>> callback)
	{
		_callbackExpression = callback;
		EventLookup.Register(callback, this);
	}

	public void Raise(TControl widget, TArgs e)
	{
		var callback = Callback;
		if (callback != null)
		{
			using ((widget as Widget)?.Platform.Context)
				callback(widget, e);
		}
	}

	internal void Attach(TControl widget)
	{
		((widget as Widget)?.Handler as IHandler2)?.AttachEvent(widget, this);
	}

	public bool IsSupported
	{
		get
		{
			var h = Platform.Instance.CreateShared(typeof(TControl)) as IHandler2;
			return h?.SupportsEvent(this) ?? false;
		}
	}
}

public interface IHandler2
{
	void Initialize(object widget);
	void AttachEvent(object widget, object evt);
	bool TryGetValue(object widget, object prop, out object value);
	bool TrySetValue(object widget, object prop, object value);
	bool SupportsEvent(object evt);
	bool SupportsProperty(object prop);
}

public class WidgetHandler2<TWidget, TControl> : WidgetHandler2<TWidget>
	where TWidget : Widget
	where TControl : new()
{
	static object CtlProp = new object();

	public override void Initialize(TWidget widget)
	{
		base.Initialize(widget);
		SetControl(widget, new TControl());
	}

	public static TControl GetControl(TWidget widget)
	{
		return widget.Properties.Get<TControl>(CtlProp);
	}
	public static void SetControl(TWidget widget, TControl value)
	{
		widget.Properties.Set(CtlProp, value);
	}
}

public class WidgetHandler2<TWidget> : IHandler2
{
	public virtual void Initialize(TWidget widget)
	{
	}

	public virtual Action<TWidget> GetEvent(object evt)
	{
		return null;
	}

	public virtual Func<TWidget, object> GetProperty(object property)
	{
		return null;
	}

	public virtual Action<TWidget, object> SetProperty(object property)
	{
		return null;
	}

	// keyed by handler type too, as handlers for the same widget type share these statics
	static readonly ConcurrentDictionary<(Type, object), Action<TWidget>> events = new ConcurrentDictionary<(Type, object), Action<TWidget>>();
	static readonly ConcurrentDictionary<(Type, object), Func<TWidget, object>> getprops = new ConcurrentDictionary<(Type, object), Func<TWidget, object>>();
	static readonly ConcurrentDictionary<(Type, object), Action<TWidget, object>> setprops = new ConcurrentDictionary<(Type, object), Action<TWidget, object>>();

	void IHandler2.AttachEvent(object widget, object evt) => GetAttachEvent(evt)?.Invoke((TWidget)widget);

	Action<TWidget> GetAttachEvent(object evt) => events.GetOrAdd((GetType(), evt), k => GetEvent(k.Item2));

	bool IHandler2.SupportsEvent(object evt) => GetAttachEvent(evt) != null;

	bool IHandler2.SupportsProperty(object prop) => GetSetProperty(prop) != null || GetGetProperty(prop) != null;

	bool IHandler2.TryGetValue(object widget, object prop, out object value)
	{
		var getDelegate = GetGetProperty(prop);
		if (getDelegate != null)
		{
			value = getDelegate((TWidget)widget);
			return true;
		}
		value = null;
		return false;
	}

	bool IHandler2.TrySetValue(object widget, object prop, object value)
	{
		var setDelegate = GetSetProperty(prop);
		if (setDelegate != null)
		{
			setDelegate((TWidget)widget, value);
			return true;
		}
		return false;
	}

	Action<TWidget, object> GetSetProperty(object prop) => setprops.GetOrAdd((GetType(), prop), k => SetProperty(k.Item2));

	Func<TWidget, object> GetGetProperty(object prop) => getprops.GetOrAdd((GetType(), prop), k => GetProperty(k.Item2));

	void IHandler2.Initialize(object widget) => Initialize((TWidget)widget);
}
