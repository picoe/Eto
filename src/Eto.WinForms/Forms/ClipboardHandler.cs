using Eto.WinForms.Drawing;
namespace Eto.WinForms.Forms
{
	public class ClipboardHandler : DataObjectHandler<Clipboard, Clipboard.ICallback>, Clipboard.IHandler
	{
		ClipboardListener changeListener;

		public ClipboardHandler()
		{
			Control = new swf.DataObject();
		}

		public override void AttachEvent(string id)
		{
			switch (id)
			{
				case Clipboard.ChangedEvent:
					changeListener ??= new ClipboardListener(this);
					break;
				default:
					base.AttachEvent(id);
					break;
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing && changeListener != null)
			{
				changeListener.Dispose();
				changeListener = null;
			}
			base.Dispose(disposing);
		}

		class ClipboardListener : swf.NativeWindow, IDisposable
		{
			readonly ClipboardHandler handler;
			bool registered;

			public ClipboardListener(ClipboardHandler handler)
			{
				this.handler = handler;
				CreateHandle(new swf.CreateParams());
				registered = Win32.AddClipboardFormatListener(Handle);
			}

			protected override void WndProc(ref swf.Message m)
			{
				if ((uint)m.Msg == (uint)Win32.WM.CLIPBOARDUPDATE)
					handler.Callback.OnChanged(handler.Widget, EventArgs.Empty);

				base.WndProc(ref m);
			}

			public void Dispose()
			{
				if (Handle != IntPtr.Zero)
				{
					if (registered)
					{
						Win32.RemoveClipboardFormatListener(Handle);
						registered = false;
					}
					DestroyHandle();
				}
			}
		}

		const int CLIPBRD_E_CANT_OPEN = unchecked((int)0x800401D0);

		// Apps that read the clipboard as it changes (clipboard managers, VM clipboard sync) can hold it open while they wait
		// for this thread to render the data we put on it, so let them in before each access, and retry if it's still locked.
		static T Access<T>(Func<T> action)
		{
			for (int attempt = 0; ; attempt++)
			{
				Win32.ProcessSentMessages();
				try
				{
					return action();
				}
				catch (ExternalException ex) when (ex.ErrorCode == CLIPBRD_E_CANT_OPEN && attempt < 3)
				{
				}
			}
		}

		static void Access(Action action) => Access(() => { action(); return true; });

		protected override bool InnerContainsFileDropList => Access(swf.Clipboard.ContainsFileDropList);

		protected override StringCollection InnerGetFileDropList() => Access(swf.Clipboard.GetFileDropList);

		public override bool ContainsText => Access(() => swf.Clipboard.ContainsText());

		public override bool ContainsHtml => Access(() => swf.Clipboard.ContainsText(swf.TextDataFormat.Html));

		protected override bool InnerContainsImage => Access(swf.Clipboard.ContainsImage);

		public override string[] Types => Access(() => swf.Clipboard.GetDataObject()?.GetFormats());

		public override string Html
		{
			set => base.Html = value;
			get => Access(() => swf.Clipboard.ContainsText(swf.TextDataFormat.Html) ? swf.Clipboard.GetText(swf.TextDataFormat.Html)?.TrimEnd('\0') : null);
		}

		public override string Text
		{
			set => base.Text = value;
			get => Access(() => swf.Clipboard.ContainsText() ? swf.Clipboard.GetText() : null);
		}

		public DataObject DataObject
		{
			get => Access(swf.Clipboard.GetDataObject).ToEto();
			set
			{
				Control = value.ToSwf();
				Update();
			}
		}

		protected override sd.Image InnerGetImage() => Access(swf.Clipboard.GetImage);

		protected override object InnerGetData(string type)
		{
#pragma warning disable WFDEV005
			return Access(() => swf.Clipboard.GetData(type));
#pragma warning restore WFDEV005
		}


		protected override void Update() => Access(() => swf.Clipboard.SetDataObject(Control));

		public override void Clear()
		{
			Access(swf.Clipboard.Clear);
			Control = new swf.DataObject();
		}

		public override bool Contains(string type) => Access(() => swf.Clipboard.ContainsData(type));
	}
}
