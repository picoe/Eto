using Eto.GtkSharp.Drawing;
using Eto.GtkSharp.Forms.Cells;
using Eto.GtkSharp.Forms.Controls;
using Eto.GtkSharp.Forms.Printing;
using Eto.GtkSharp.Forms;
using Eto.Forms.ThemedControls;
using Eto.GtkSharp.Forms.Menu;
using Eto.GtkSharp.Forms.ToolBar;
using Eto.Shared.Forms;
namespace Eto.GtkSharp
{
	static class Helper
	{
		public static bool UseHeaderBar;

		/// <summary>
		/// Gets a label translated with GTK's own translations, e.g. "_Cancel", so it matches the buttons GTK creates.
		/// </summary>
		public static string GetGtkLabel(string label)
		{
			try
			{
				var ptr = NativeMethods.g_dgettext("gtk30", label);
				if (ptr != IntPtr.Zero)
					return GLib.Marshaller.Utf8PtrToString(ptr) ?? label;
			}
			catch (DllNotFoundException)
			{
			}
			catch (EntryPointNotFoundException)
			{
			}
			return label;
		}

		/// <summary>The LinuxAppId the app was built with, which names its .desktop file and installed icon.</summary>
		public static string AppId;

		// Whether GTK is running on its Wayland GDK backend (vs X11/XWayland). Honors GDK_BACKEND (a
		// comma-separated priority list) which can force X11 under a Wayland session; otherwise a set
		// WAYLAND_DISPLAY indicates Wayland. Fixed for the process. NOTE: this is deliberately distinct from
		// WaylandClipboard's probe, which asks whether a Wayland *compositor* is reachable for wl_data_control
		// (independent of the backend GTK chose); here we care specifically about GTK's active backend.
		public static readonly bool IsWaylandBackend = DetectWaylandBackend();

		static bool DetectWaylandBackend()
		{
			var backend = Environment.GetEnvironmentVariable("GDK_BACKEND");
			if (!string.IsNullOrWhiteSpace(backend))
				return backend.Split(',')[0].Trim().Equals("wayland", StringComparison.OrdinalIgnoreCase);
			return !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));
		}

		public static void Init()
		{
			var args = new string[0];
			Gtk.Application.InitCheck(string.Empty, ref args);

			// Wayland and X11 match windows to the installed .desktop file by these.
			// Set after init, which replaces the program name with the process name.
			var appId = AppId = Assembly.GetEntryAssembly()?.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(r => r.Key == "Eto.LinuxAppId")?.Value;
			if (!string.IsNullOrEmpty(appId))
			{
				GLib.Global.ProgramName = appId;
				Gdk.Global.ProgramClass = appId;
			}
		}
	}

	public class Platform : Eto.Platform
	{
		public override bool IsDesktop { get { return true; } }

		public override bool IsGtk { get { return true; } }

		public override bool IsValid
		{
			get
			{
				try
				{
					return typeof(Gtk.Application) != null;
				}
				catch
				{
					return false;
				}
			}
		}

#if GTK2
		public override string ID => "Gtk2";
#else
#if GTKCORE
		public override string ID => "Gtk";
#else
		public override string ID => "Gtk3";
#endif

		public override PlatformFeatures SupportedFeatures => PlatformFeatures.DrawableWithTransparentContent | PlatformFeatures.Mnemonics;

#endif
		public Platform()
		{
#if GTK2
			if (EtoEnvironment.Platform.IsWindows && Environment.Is64BitProcess)
				throw new NotSupportedException(string.Format(System.Globalization.CultureInfo.CurrentCulture, "Please compile/run GTK in x86 mode (32-bit) on windows"));
#endif

			AddTo(this);
		}

#if GTK3
		static Platform()
		{
			Style.Add<ThemedStepperHandler>(null, h =>
			{
				h.Orientation = Orientation.Horizontal;
				h.Widget.Size = new Size(-1, -1);
				h.Font = SystemFonts.Default();
				if (h.Control.Content.Handler is TableLayoutHandler table)
				{
					table.Control.StyleContext.AddClass("linked");
				}
			});

			Style.Add<ThemedSegmentedButtonHandler>(null, h =>
			{
				// show segmented buttons linked together
				h.Control.Styles.Add<TableLayout>("buttons", table =>
				{
					var tableHandler = table.Handler as TableLayoutHandler;
					tableHandler?.Control.StyleContext.AddClass("linked");
				});
			});
		}
#endif

		public static void AddTo(Eto.Platform p)
		{
			// Drawing
			p.Add<Bitmap.IHandler>(() => new BitmapHandler());
			p.Add<FontFamily.IHandler>(() => new FontFamilyHandler());
			p.Add<FontTypeface.IHandler>(() => new FontTypefaceHandler());
			p.Add<Font.IHandler>(() => new FontHandler());
			p.Add<Fonts.IHandler>(() => new FontsHandler());
			p.Add<Graphics.IHandler>(() => new GraphicsHandler());
			p.Add<GraphicsPath.IHandler>(() => new GraphicsPathHandler());
			p.Add<Icon.IHandler>(() => new IconHandler());
			p.Add<IconFrame.IHandler>(() => new IconFrameHandler());
			p.Add<IndexedBitmap.IHandler>(() => new IndexedBitmapHandler());
			p.Add<Matrix.IHandler>(() => new MatrixHandler());
			p.Add<Pen.IHandler>(() => new PenHandler());
			p.Add<SolidBrush.IHandler>(() => new SolidBrushHandler());
			p.Add<TextureBrush.IHandler>(() => new TextureBrushHandler());
			p.Add<LinearGradientBrush.IHandler>(() => new LinearGradientBrushHandler());
			p.Add<RadialGradientBrush.IHandler>(() => new RadialGradientBrushHandler());
			p.Add<SystemColors.IHandler>(() => new SystemColorsHandler());
			p.Add<FormattedText.IHandler>(() => new FormattedTextHandler());
#if GTKCORE
			p.Add<MagnificationGesture.IHandler>(() => new MagnificationGestureHandler());
			p.Add<RotationGesture.IHandler>(() => new RotationGestureHandler());
			p.Add<PanGesture.IHandler>(() => new PanGestureHandler());
			p.Add<ScrollGesture.IHandler>(() => new ScrollGestureHandler());
#endif

			// Forms.Cells
			p.Add<CheckBoxCell.IHandler>(() => new CheckBoxCellHandler());
			p.Add<ComboBoxCell.IHandler>(() => new ComboBoxCellHandler());
			p.Add<ImageTextCell.IHandler>(() => new ImageTextCellHandler());
			p.Add<ImageViewCell.IHandler>(() => new ImageViewCellHandler());
			p.Add<TextBoxCell.IHandler>(() => new TextBoxCellHandler());
			p.Add<DrawableCell.IHandler>(() => new DrawableCellHandler());
			p.Add<ProgressCell.IHandler>(() => new ProgressCellHandler());
			p.Add<CustomCell.IHandler>(() => new CustomCellHandler());

			// Forms.Controls
			p.Add<Button.IHandler>(() => new ButtonHandler());
			p.Add<Calendar.IHandler>(() => new CalendarHandler());
			p.Add<CheckBox.IHandler>(() => new CheckBoxHandler());
			p.Add<DropDown.IHandler>(() => new DropDownHandler());
			p.Add<ComboBox.IHandler>(() => new ComboBoxHandler());
			p.Add<ColorPicker.IHandler>(() => new ColorPickerHandler());
			p.Add<DateTimePicker.IHandler>(() => new DateTimePickerHandler());
			p.Add<DocumentControl.IHandler>(() => new DocumentControlHandler());
			p.Add<DocumentPage.IHandler>(() => new DocumentPageHandler());
			p.Add<Drawable.IHandler>(() => new DrawableHandler());
			p.Add<Expander.IHandler>(() => new ExpanderHandler());
			p.Add<FilePicker.IHandler>(() => new FilePickerHandler());
			p.Add<FontPicker.IHandler>(() => new FontPickerHandler());
			p.Add<GridColumn.IHandler>(() => new GridColumnHandler());
			p.Add<GridView.IHandler>(() => new GridViewHandler());
			p.Add<GroupBox.IHandler>(() => new GroupBoxHandler());
			p.Add<ImageView.IHandler>(() => new ImageViewHandler());
			p.Add<Label.IHandler>(() => new LabelHandler());
			p.Add<LinkButton.IHandler>(() => new LinkButtonHandler());
			p.Add<ListBox.IHandler>(() => new ListBoxHandler());
			p.Add<NumericStepper.IHandler>(() => new NumericStepperHandler());
			p.Add<Panel.IHandler>(() => new PanelHandler());
			p.Add<PasswordBox.IHandler>(() => new PasswordBoxHandler());
			p.Add<ProgressBar.IHandler>(() => new ProgressBarHandler());
			p.Add<RadioButton.IHandler>(() => new RadioButtonHandler());
			p.Add<Scrollable.IHandler>(() => new ScrollableHandler());
			p.Add<SearchBox.IHandler>(() => new SearchBoxHandler());
			p.Add<Slider.IHandler>(() => new SliderHandler());
			p.Add<Splitter.IHandler>(() => new SplitterHandler());
			p.Add<TabControl.IHandler>(() => new TabControlHandler());
			p.Add<TabPage.IHandler>(() => new TabPageHandler());
			p.Add<TextArea.IHandler>(() => new TextAreaHandler());
			p.Add<TextBox.IHandler>(() => new TextBoxHandler());
			p.Add<TreeGridView.IHandler>(() => new TreeGridViewHandler());
#pragma warning disable CS0618 // Type or member is obsolete
			p.Add<TreeView.IHandler>(() => new TreeViewHandler());
#pragma warning restore CS0618 // Type or member is obsolete
			p.Add<WebView.IHandler>(() => new WebViewHandler());
			p.Add<RichTextArea.IHandler>(() => new RichTextAreaHandler());
			p.Add<Stepper.IHandler>(() => new ThemedStepperHandler());
			p.Add<TextStepper.IHandler>(() => new TextStepperHandler());
			p.Add<ButtonSegmentedItem.IHandler>(() => new ThemedButtonSegmentedItemHandler());
			p.Add<MenuSegmentedItem.IHandler>(() => new ThemedMenuSegmentedItemHandler());
			p.Add<SegmentedButton.IHandler>(() => new ThemedSegmentedButtonHandler());
			p.Add<ToggleButton.IHandler>(() => new ToggleButtonHandler());
			p.Add<PropertyGrid.IHandler>(() => new ThemedPropertyGridHandler());
			p.Add<CollectionEditor.IHandler>(() => new ThemedCollectionEditorHandler());

			// Forms.Menu
			p.Add<CheckMenuItem.IHandler>(() => new CheckMenuItemHandler());
			p.Add<ContextMenu.IHandler>(() => new ContextMenuHandler());
			p.Add<ButtonMenuItem.IHandler>(() => new ButtonMenuItemHandler());
			p.Add<MenuBar.IHandler>(() => new MenuBarHandler());
			p.Add<RadioMenuItem.IHandler>(() => new RadioMenuItemHandler());
			p.Add<SeparatorMenuItem.IHandler>(() => new SeparatorMenuItemHandler());
			p.Add<SubMenuItem.IHandler>(() => new SubMenuItemHandler());
			
			// Forms.Printing
			p.Add<PrintDialog.IHandler>(() => new PrintDialogHandler());
			p.Add<PrintPreviewDialog.IHandler>(() => new PrintPreviewDialogHandler());
			p.Add<PrintDocument.IHandler>(() => new PrintDocumentHandler());
			p.Add<PrintSettings.IHandler>(() => new PrintSettingsHandler());
			
			// Forms.ToolBar
			p.Add<CheckToolItem.IHandler>(() => new CheckToolItemHandler());
			p.Add<RadioToolItem.IHandler>(() => new RadioToolItemHandler());
			p.Add<SeparatorToolItem.IHandler>(() => new SeparatorToolItemHandler());
			p.Add<ButtonToolItem.IHandler>(() => new ButtonToolItemHandler());
			p.Add<DropDownToolItem.IHandler>(() => new DropDownToolItemHandler());
			p.Add<ToolBar.IHandler>(() => new ToolBarHandler());

			// Forms
			p.Add<AboutDialog.IHandler>(() => new AboutDialogHandler());
			p.Add<Application.IHandler>(() => new ApplicationHandler());
#if NET6_0_OR_GREATER
			p.Add<Clipboard.IHandler>(() => WaylandClipboard.IsAvailable
				? (Clipboard.IHandler)new WaylandClipboardHandler()
				: new ClipboardHandler());
#else
			p.Add<Clipboard.IHandler>(() => new ClipboardHandler());
#endif
			p.Add<Cursor.IHandler>(() => new CursorHandler());
			p.Add<Dialog.IHandler>(() => new DialogHandler());
			p.Add<Form.IHandler>(() => new FormHandler());
			p.Add<FloatingForm.IHandler>(() => new FloatingFormHandler());
			p.Add<MessageBox.IHandler>(() => new MessageBoxHandler());
			p.Add<OpenFileDialog.IHandler>(() => new OpenFileDialogHandler());
			p.Add<ColorDialog.IHandler>(() => new ColorDialogHandler());
			p.Add<PixelLayout.IHandler>(() => new PixelLayoutHandler());
#if GTK3
			p.Add<Popover.IHandler>(() => new PopoverHandler());
#else
			p.Add<Popover.IHandler>(() => new ThemedPopoverHandler());
#endif
			p.Add<SaveFileDialog.IHandler>(() => new SaveFileDialogHandler());
			p.Add<SelectFolderDialog.IHandler>(() => new SelectFolderDialogHandler());
			p.Add<FontDialog.IHandler>(() => new FontDialogHandler());
			p.Add<TableLayout.IHandler>(() => new TableLayoutHandler());
			p.Add<UITimer.IHandler>(() => new UITimerHandler());
			p.Add<Mouse.IHandler>(() => new MouseHandler());
			p.Add<Screen.IScreensHandler>(() => new ScreensHandler());
			p.Add<Keyboard.IHandler>(() => new KeyboardHandler());
			p.Add<FixedMaskedTextProvider.IHandler>(() => new FixedMaskedTextProviderHandler());
			p.Add<DataObject.IHandler>(() => new DataObjectHandler());
			p.Add<DataFormats.IHandler>(() => new DataFormatsHandler());
			p.Add<Window.IWindowHandler>(() => new WindowHandler());
			p.Add<NativeControlHost.IHandler>(() => new NativeControlHandler());
			if (EtoEnvironment.Platform.IsLinux)
			{
				p.Add<TrayIndicator.IHandler>(() => new LinuxTrayIndicatorHandler());
				p.Add<Notification.IHandler>(() => new LinuxNotificationHandler());
				p.Add<Taskbar.IHandler>(() => new UnityTaskbarHandler());
			}
            else
                p.Add<TrayIndicator.IHandler>(() => new OtherTrayIndicatorHandler());

			// IO
			p.Add<SystemIcons.IHandler>(() => new SystemIconsHandler());

			// General
			p.Add<EtoEnvironment.IHandler>(() => new EtoEnvironmentHandler());

			#if GTK3
				
			p.Add<Spinner.IHandler>(() => new SpinnerHandler());
			p.Add<OpenWithDialog.IHandler>(() => new OpenWithDialogHandler());
			#else
			p.Add<Spinner.IHandler>(() => new ThemedSpinnerHandler());
			#endif

			p.Add<Themes.IHandler>(() => new ThemesHandler());
		}
	}
}
