namespace Eto.WinForms.Forms
{
    public class DialogHandler : WindowHandler<swf.Form, Dialog, Dialog.ICallback>, Dialog.IHandler
    {
        Button button;
        swf.Panel panelContent;
        swf.TableLayoutPanel panelButtons;

        public DialogHandler()
        {
            Control = new EtoFormBase
			{
				StartPosition = swf.FormStartPosition.CenterParent,
				AutoSize = true,
				Size = sd.Size.Empty,
				MinimumSize = sd.Size.Empty,
				ShowInTaskbar = false,
				ShowIcon = false,
				MaximizeBox = false,
				MinimizeBox = false
			};

			panelContent = new DialogContentPanel(this)
			{
				Dock = swf.DockStyle.Fill,
				AutoSize = true,
				AutoSizeMode = swf.AutoSizeMode.GrowAndShrink
			};

			panelButtons = new swf.TableLayoutPanel
			{
				Dock = swf.DockStyle.Bottom,
				// match the gap the buttons leave on the right, for when they set the dialog's width
				Padding = new swf.Padding(6, 0, 0, 0),
				Height = 0
			};
			panelButtons.RowStyles.Add(new swf.RowStyle(swf.SizeType.AutoSize));
			panelButtons.ColumnStyles.Add(new swf.ColumnStyle(swf.SizeType.Percent, 100));

			Control.Controls.Add(panelContent);
			Control.Controls.Add(panelButtons);
		}

		public override swf.Control ContainerContentControl => panelContent;

		// WinForms doesn't widen a window for its docked controls, so make the content at least as wide as the buttons
		class DialogContentPanel : ContentPanel
		{
			readonly DialogHandler handler;

			public DialogContentPanel(DialogHandler handler) : base(handler) => this.handler = handler;

			public override sd.Size GetPreferredSize(sd.Size proposedSize)
			{
				var size = base.GetPreferredSize(proposedSize);
				var buttons = handler.panelButtons;
				if (buttons != null && buttons.Controls.Count > 0)
					size.Width = Math.Max(size.Width, buttons.GetPreferredSize(sd.Size.Empty).Width);
				return size;
			}
		}

		protected override swf.FormBorderStyle DefaultWindowStyle
		{
			get { return swf.FormBorderStyle.FixedDialog; }
		}

		public Button AbortButton { get; set; }

		public Button DefaultButton
		{
			get
			{
				return button;
			}
			set
			{
				button = value;
				if (button != null)
				{
					var b = button.ControlObject as swf.IButtonControl;
					Control.AcceptButton = b;
				}
				else
					Control.AcceptButton = null;
			}
		}

		public DialogDisplayMode DisplayMode { get; set; }

		public void ShowModal()
        {
            ReloadButtons();
			var owner = Widget.Owner;
			if (owner != null)
			{
				if (!owner.HasFocus)
					owner.Focus();
				Control.ShowDialog();
			}
			else
			{
				// given no owner, WinForms uses the active window, which would close the dialog along with it,
				// so show it unowned but still centered on that window, once it has been sized
				EventHandler center = null;
				var centerParent = Control.StartPosition == swf.FormStartPosition.CenterParent;
				if (centerParent)
				{
					var area = swf.Form.ActiveForm?.Bounds ?? swf.Screen.FromPoint(swf.Cursor.Position).WorkingArea;
					center = (sender, e) => CenterOn(area);
					Control.StartPosition = swf.FormStartPosition.Manual;
					Control.Load += center;
				}
				Control.ShowDialog(NoOwner.Instance);
				if (centerParent)
				{
					Control.Load -= center;
					Control.StartPosition = swf.FormStartPosition.CenterParent;
				}
			}
			Control.Owner = null; // without this, the dialog is still active as part of the owner form

            ClearButtons();
        }

		protected override void Initialize()
		{
			base.Initialize();

			Widget.KeyDown += Widget_KeyDown;
		}

		void Widget_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.KeyData == Keys.Escape && AbortButton != null)
			{
				AbortButton.PerformClick();
				e.Handled = true;
			}
		}

		void CenterOn(sd.Rectangle area)
		{
			var size = Control.Size;
			var screen = swf.Screen.FromRectangle(area).WorkingArea;
			var x = area.X + (area.Width - size.Width) / 2;
			var y = area.Y + (area.Height - size.Height) / 2;
			Control.Location = new sd.Point(
				Math.Max(screen.X, Math.Min(x, screen.Right - size.Width)),
				Math.Max(screen.Y, Math.Min(y, screen.Bottom - size.Height)));
		}

		sealed class NoOwner : swf.IWin32Window
		{
			public static readonly NoOwner Instance = new NoOwner();

			public IntPtr Handle => IntPtr.Zero;
		}

		public Task ShowModalAsync()
		{
			var tcs = new TaskCompletionSource<bool>();
			Application.Instance.AsyncInvoke(() =>
			{
				if (Widget.IsDisposed)
				{
					tcs.SetResult(false);
					return;
				}
				ShowModal();
				tcs.SetResult(true);
			});
			return tcs.Task;
		}

        private void ClearButtons()
        {
            while (panelButtons.ColumnStyles.Count > 1)
                panelButtons.ColumnStyles.RemoveAt(1);
            panelButtons.Controls.Clear();
        }

        private void ReloadButtons()
        {
            var negativeButtons = Widget.NegativeButtons;
            var positiveButtons = Widget.PositiveButtons;
            var height = 0;

            for (int i = positiveButtons.Count - 1; i >= 0; i--)
            {
                height = Math.Max(height, positiveButtons[i].Height);
                AddButton(positiveButtons.Count - i, positiveButtons[i]);
            }

            for (int i = 0; i < negativeButtons.Count; i++)
            {
                height = Math.Max(height, negativeButtons[i].Height);
                AddButton(positiveButtons.Count + 1 + i, negativeButtons[i]);
            }

            if (negativeButtons.Count + positiveButtons.Count > 0 && height <= 0)
                height = Controls.ButtonHandler.DefaultMinimumSize.Height + 12;

            panelButtons.Height = height;
        }

        private void AddButton(int pos, Button button)
        {
            var native = button.ToNative();
            native.Margin = new swf.Padding(0, 6, 6, 3);

            panelButtons.ColumnStyles.Add(new swf.ColumnStyle(swf.SizeType.AutoSize));
            panelButtons.Controls.Add(native, pos, 0);
        }

        public void InsertDialogButton(bool positive, int index, Button item)
        {
            if (Widget.Visible)
            {
                ClearButtons();
                ReloadButtons();
            }
        }

        public void RemoveDialogButton(bool positive, int index, Button item)
        {
            if (Widget.Visible)
            {
                ClearButtons();
                ReloadButtons();
            }
        }
    }
}
