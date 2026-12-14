using System.Runtime.InteropServices;
using wadt = Windows.ApplicationModel.DataTransfer;

namespace Eto.WinUI.Forms;

public class ClipboardHandler : WidgetHandler<object, Clipboard, Clipboard.ICallback>, Clipboard.IHandler
{
	// what this instance put on the clipboard, so setting more formats adds to them
	readonly DataStore _store = new();
	uint _sequence;

	const int CLIPBRD_E_CANT_OPEN = unchecked((int)0x800401D0);

	// another app can briefly hold the clipboard open, so try again for a bit like WPF does
	static T Retry<T>(Func<T> action)
	{
		for (int i = 0; ; i++)
		{
			try
			{
				return action();
			}
			catch (COMException ex) when (ex.HResult == CLIPBRD_E_CANT_OPEN && i < 10)
			{
				Thread.Sleep(50);
			}
		}
	}

	static void Retry(Action action) => Retry(() => { action(); return true; });

	DataStore Read()
	{
		for (int i = 0; ; i++)
		{
			var view = Retry(wadt.Clipboard.GetContent);
			// apps watching the clipboard open it as soon as it changes, and while they have it the content comes
			// back without any formats
			if (view.AvailableFormats.Count > 0 || CountClipboardFormats() == 0 || i >= 10)
				return new DataStore { View = view };
			Thread.Sleep(20);
		}
	}

	T Read<T>(Func<DataStore, T> read) => Retry(() => read(Read()));

	void Write(Action<DataStore> set)
	{
		// start again when something else changed the clipboard since we last set it
		if (_sequence != GetClipboardSequenceNumber())
			_store.Clear();
		set(_store);

		var package = new wadt.DataPackage();
		_store.CopyTo(package);
		Retry(() => wadt.Clipboard.SetContent(package));
		try
		{
			// keep the data on the clipboard once the app exits
			Retry(wadt.Clipboard.Flush);
		}
		catch (COMException)
		{
		}
		_sequence = GetClipboardSequenceNumber();
	}

	public string[] Types => Read().Types;
	public bool ContainsText => Read().ContainsText;
	public bool ContainsHtml => Read().ContainsHtml;
	public bool ContainsImage => Read().ContainsImage;
	public bool ContainsUris => Read().ContainsUris;

	public string Text
	{
		get => Read(s => s.Text)!;
		set => Write(s => s.Text = value);
	}

	public string Html
	{
		get => Read(s => s.Html)!;
		set => Write(s => s.Html = value);
	}

	public Image Image
	{
		get => Read(s => s.Image)!;
		set => Write(s => s.Image = value);
	}

	public Uri[] Uris
	{
		get => Read(s => s.Uris)!;
		set => Write(s => s.Uris = value);
	}

	public void Clear()
	{
		_store.Clear();
		Retry(wadt.Clipboard.Clear);
		_sequence = GetClipboardSequenceNumber();
	}

	public bool Contains(string type) => Read().Contains(type);

	public byte[] GetData(string type) => Read(s => s.GetData(type))!;

	public string GetString(string type) => Read(s => s.GetString(type))!;

	public void SetData(byte[] value, string type) => Write(s => s.SetData(value, type));

	public void SetString(string value, string type) => Write(s => s.SetString(value, type));

	public bool TrySetObject(object value, string type) => false;

	public void SetObject(object value, string type) => Widget.SetObject(value, type);
	public T GetObject<T>(string type) => Widget.GetObject<T>(type);
	public object GetObject(string type) => Widget.GetObject(type);
	public object GetObject(string type, Type objectType) => Widget.GetObject(type, objectType);

	public bool TryGetObject(string type, Type objectType, out object value)
	{
		value = null!;
		return false;
	}

	public override void AttachEvent(string id)
	{
		switch (id)
		{
			case Clipboard.ChangedEvent:
				wadt.Clipboard.ContentChanged += HandleContentChanged;
				break;
			default:
				base.AttachEvent(id);
				break;
		}
	}

	void HandleContentChanged(object? sender, object e)
	{
		Application.Instance.AsyncInvoke(() =>
		{
			if (!Widget.IsDisposed)
				Callback.OnChanged(Widget, EventArgs.Empty);
		});
	}

	protected override void Dispose(bool disposing)
	{
		// the clipboard event is static, so it would keep this alive
		wadt.Clipboard.ContentChanged -= HandleContentChanged;
		base.Dispose(disposing);
	}

	[DllImport("user32.dll")]
	static extern uint GetClipboardSequenceNumber();

	[DllImport("user32.dll")]
	static extern int CountClipboardFormats();
}
