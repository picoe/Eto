using Eto.Mac.Drawing;
namespace Eto.Mac.Forms
{
	public class MemoryDataObjectHandler : WidgetHandler<Dictionary<string, MemoryDataObjectHandler.BaseItem>, DataObject, DataObject.ICallback>, DataObject.IHandler, IDataObject, IDataObjectHandler
	{
		const string UrlKey = "ba330802-0ac2-4ee0-a22f-0e67316ac339";

		public abstract class BaseItem
		{
			public abstract void Apply(NSPasteboard pasteboard, string type);
			public abstract void Apply(NSPasteboardItem item, string type);
			public virtual IEnumerable<NSObject> GetItems() => null;
		}

		public class StringItem : BaseItem
		{
			public string Value { get; set; }
			public override void Apply(NSPasteboard pasteboard, string type) => pasteboard.SetStringForType(Value, type);
			public override void Apply(NSPasteboardItem item, string type) => item.SetStringForType(Value, type);
		}

		public class DataItem : BaseItem
		{
			public NSData Value { get; set; }
			public override void Apply(NSPasteboard pasteboard, string type) => pasteboard.SetDataForType(Value, type);
			public override void Apply(NSPasteboardItem item, string type) => item.SetDataForType(Value, type);
		}

		public class PropertyListItem : BaseItem
		{
			public NSObject Value { get; set; }
			public override void Apply(NSPasteboard pasteboard, string type) => pasteboard.SetPropertyListForType(Value, type);
			public override void Apply(NSPasteboardItem item, string type) => item.SetPropertyListForType(Value, type);
		}

		public class UrlItem : BaseItem
		{
			Uri[] _values;
			NSUrl[] _nsvalues;
			public Uri[] Values
			{
				get => _values;
				set
				{
					_values = value;
					_nsvalues = null;
				}
			}
			NSUrl[] GetNSValues()
			{
				if (_nsvalues != null)
					return _nsvalues;
				_nsvalues = _values.Where(r => r.IsAbsoluteUri).Select(r => (NSUrl)r).ToArray();
				return _nsvalues;
			}

			public override void Apply(NSPasteboard pasteboard, string type) => pasteboard.WriteObjects(GetNSValues());
			public override void Apply(NSPasteboardItem item, string type)
			{
				var url = GetNSValues().FirstOrDefault();
				if (url != null)
					item.SetStringForType(url.AbsoluteString, url.IsFileUrl ? NSPasteboard.NSPasteboardTypeFileUrl : NSPasteboard.NSPasteboardTypeUrl);
			}
			// the first url goes on the shared item in Apply
			public override IEnumerable<NSObject> GetItems() => GetNSValues().Skip(1);
		}

		public class ColorItem : BaseItem
		{
			public NSColor Value { get; set; }
			public override void Apply(NSPasteboard pasteboard, string type) => pasteboard.WriteObjects(new[] { Value });
			public override void Apply(NSPasteboardItem item, string type)
			{
				var value = Value.GetPasteboardPropertyListForType(type);
				if (value is NSData data)
					item.SetDataForType(data, type);
				else if (value != null)
					item.SetPropertyListForType(value, type);
			}
		}


		public MemoryDataObjectHandler()
		{
			Control = new Dictionary<string, BaseItem>();
		}

		public void SetData(byte[] value, string type)
		{
			Control[type] = value == null ? null : new DataItem { Value = NSData.FromArray(value) };
		}

		public string Html
		{
			get => GetDataItem<StringItem>(NSPasteboard.NSPasteboardTypeHTML)?.Value;
			set => Control[NSPasteboard.NSPasteboardTypeHTML] = string.IsNullOrEmpty(value) ? null : new StringItem { Value = value };
		}

		public void SetString(string value, string type) => Control[type] = string.IsNullOrEmpty(value) ? null : new StringItem { Value = value };

		public string Text
		{
			get => GetDataItem<StringItem>(NSPasteboard.NSPasteboardTypeString)?.Value;
			set => Control[NSPasteboard.NSPasteboardTypeString] = value == null ? null : new StringItem { Value = value };
		}

		public Image Image
		{
			set
			{
				var handler = value.Handler as IImageHandler;
				if (handler != null)
				{
					var data = handler.GetImage().AsTiff();
					Control[NSPasteboard.NSPasteboardTypeTIFF] = new DataItem { Value = data };
				}
				else Control[NSPasteboard.NSPasteboardTypeTIFF] = null;
			}
			get
			{
				var item = GetDataItem<DataItem>(NSPasteboard.NSPasteboardTypeTIFF);
				var data = item?.Value?.AsStream();
				return data != null ? new Bitmap(data) : null;
			}
		}

		T GetDataItem<T>(string type)
			where T : BaseItem
		{
			if (Control.TryGetValue(type, out var val))
			{
				return val as T;
			}
			return null;
		}

		public byte[] GetData(string type) => GetDataItem<DataItem>(type)?.Value?.ToArray();

		public string GetString(string type) => GetDataItem<StringItem>(type)?.Value;


		public string[] Types => Control.Keys.ToArray();

		public Uri[] Uris
		{
			get => GetDataItem<UrlItem>(UrlKey)?.Values;
			set => Control[UrlKey] = value?.Length > 0 ? new UrlItem { Values = value } : null;
		}

		public bool ContainsText => GetDataItem<StringItem>(NSPasteboard.NSPasteboardTypeString) != null;

		public bool ContainsHtml => GetDataItem<StringItem>(NSPasteboard.NSPasteboardTypeHTML) != null;

		public bool ContainsImage => GetDataItem<DataItem>(NSPasteboard.NSPasteboardTypeTIFF) != null;

		public bool ContainsUris => GetDataItem<UrlItem>(UrlKey) != null;

		public void Clear()
		{
			Control.Clear();
		}

		public void Apply(NSPasteboard pasteboard)
		{
			foreach (var item in Control)
			{
				item.Value?.Apply(pasteboard, item.Key);
			}
		}

		// NSPasteboardItem only accepts UTIs, so convert other names the same way NSPasteboard does, which lets them still be read by name.
		static string ToPasteboardItemType(string type)
		{
			if (type.IndexOf('.') > 0 && type.All(c => char.IsLetterOrDigit(c) || c == '.' || c == '-'))
				return type;
			return UTType.CreatePreferredIdentifier(UTType.TagClassNSPboardType, type, UTType.Data);
		}

		public IEnumerable<NSObject> GetPasteboardItems()
		{
			// Put everything on one item, with only extra urls as items of their own: Finder ignores a drop
			// where one of the items is not a file, even if the others are.
			var pasteboardItem = new NSPasteboardItem();
			var otherItems = new List<NSObject>();
			foreach (var item in Control)
			{
				if (item.Value == null)
					continue;
				item.Value.Apply(pasteboardItem, ToPasteboardItemType(item.Key));
				var items = item.Value.GetItems();
				if (items != null)
					otherItems.AddRange(items);
			}
			if (pasteboardItem.Types?.Length > 0)
				yield return pasteboardItem;
			foreach (var item in otherItems)
				yield return item;
		}

		public bool ContainsString(string type) => GetDataItem<StringItem>(type) != null;

		public bool Contains(string type) => GetDataItem<DataItem>(type) != null;

		public bool TrySetObject(object value, string type)
		{
			if (type == NSPasteboard.NSPasteboardTypeColor && value is Color color)
			{
				Control[type] = new ColorItem { Value = color.ToNSUI() };
				return true;
			}
			return false;
		}

		public bool TryGetObject(string type, Type objectType, out object value)
		{
			if (objectType == null || objectType == typeof(Color))
			{
				var colorItem = GetDataItem<ColorItem>(type);
				if (colorItem != null)
				{
					value = colorItem.Value.ToEto();
					return true;
				}
			}
			if (objectType == null || objectType == typeof(string))
			{
				if (type == NSPasteboard.NSPasteboardTypeString
					|| type == NSPasteboard.NSPasteboardTypeTabularText
					|| type == NSPasteboard.NSPasteboardTypeUrl
					|| type == NSPasteboard.NSPasteboardTypeFileUrl
					|| type == NSPasteboard.NSPasteboardTypeRTF
					|| type == NSPasteboard.NSPasteboardTypeHTML)
				{
					value = GetString(type);
					return true;
				}
			}
			if (objectType == null || objectType == typeof(Bitmap))
			{
				if (type == NSPasteboard.NSPasteboardTypeTIFF
					|| type == NSPasteboard.NSPasteboardTypePNG)
				{
					value = new Bitmap(new MemoryStream(GetData(type)));
					return true;
				}
			}
			
			value = null;
			return false;
		}

		public void SetObject(object value, string type) => Widget.SetObject(value, type);

		public T GetObject<T>(string type) => Widget.GetObject<T>(type);
		public object GetObject(string type, Type objectType) => Widget.GetObject(type, objectType);
		public object GetObject(string type) => Widget.GetObject(type);
	}
}
