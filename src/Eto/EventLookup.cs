namespace Eto;

static class EventLookup
{
	static readonly Dictionary<Type, List<EventDeclaration>> registeredEvents = new Dictionary<Type, List<EventDeclaration>>();
	static readonly Assembly etoAssembly = typeof(EventLookup).Assembly;
	static readonly Dictionary<Type, object[]> externalEvents = new Dictionary<Type, object[]>();

	/// <summary>
	/// Controls are not always built on a single thread. 
	/// WPF and Windows Forms can have UI running on multiple threads so add a lock when accessing them.
	/// </summary>
	static readonly object cacheLock = new object();

	struct EventDeclaration
	{
		public readonly object Identifier;
		public readonly MethodInfo Method;

		public EventDeclaration(MethodInfo method, object identifier)
		{
			Method = method;
			Identifier = identifier;
		}
	}

	public static void Register<T, TArgs>(Expression<Action<T, TArgs>> expression, object identifier)
	{
		var method = ((MethodCallExpression)expression.Body).Method;
		lock (cacheLock)
		{
			var declarations = GetDeclarations(typeof(T));
			declarations.Add(new EventDeclaration(method, identifier));
		}
	}

	public static void Register<T>(Expression<Action<T>> expression, string identifier)
	{
		var method = ((MethodCallExpression)expression.Body).Method;
		lock (cacheLock)
		{
			var declarations = GetDeclarations(typeof(T));
			declarations.Add(new EventDeclaration(method, identifier));
		}
	}

	public static void HookupEvents(Widget widget)
	{
		var type = widget.GetType();

		if (type.Assembly == etoAssembly)
			return;

		var handler2 = widget.Handler as IHandler2;
		var handler = widget.Handler as Widget.IHandler;

		var events = GetEvents(type);
		for (int i = 0; i < events.Length; i++)
		{
			var evt = events[i];
			if (evt is string id)
				handler?.HandleEvent(id, true);
			else
				handler2?.AttachEvent(widget, evt);
		}
	}

	public static bool IsDefault(Widget widget, string identifier)
	{
		var type = widget.GetType();

		if (type.Assembly == etoAssembly)
			return false;
		var events = GetEvents(type);
		return Array.IndexOf(events, identifier) >= 0;
	}

	static object[] GetEvents(Type type)
	{
		lock (cacheLock)
		{
			if (externalEvents.TryGetValue(type, out var events))
				return events;

			events = FindTypeEvents(type).Distinct().ToArray();
			externalEvents.Add(type, events);
			return events;
		}
	}

	static IEnumerable<object> FindTypeEvents(Type type)
	{
		var externalTypes = new List<Type>();
		var current = type;
		while (current != null)
		{
			if (current.Assembly == etoAssembly)
			{
				if (registeredEvents.TryGetValue(current, out var declarations))
				{
					for (int i = 0; i < externalTypes.Count; i++)
					{
						var externalType = externalTypes[i];
						foreach (var method in externalType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
						{
							for (int j = 0; j < declarations.Count; j++)
							{
								var declaration = declarations[j];
								if (method.GetRuntimeBaseDefinition() == declaration.Method)
									yield return declaration.Identifier;
							}
						}
					}
				}
			}
			else
			{
				externalTypes.Add(current);
			}
			current = current.BaseType;
		}
	}

	static List<EventDeclaration> GetDeclarations(Type type)
	{
		if (!registeredEvents.TryGetValue(type, out var declarations))
		{
			declarations = new List<EventDeclaration>();
			registeredEvents.Add(type, declarations);
		}
		return declarations;
	}
}
