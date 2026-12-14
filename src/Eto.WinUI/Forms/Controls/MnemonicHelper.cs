using Eto.WinUI.Forms.Menu;
using muxd = Microsoft.UI.Xaml.Documents;
using muxi = Microsoft.UI.Xaml.Input;

namespace Eto.WinUI.Forms.Controls;

/// <summary>Shows Eto mnemonic text (e.g. "&amp;File") in a text block and sets the matching access key.</summary>
static class MnemonicHelper
{
	/// <summary>Sets the text block's text, and the access key on the element that should respond to it.</summary>
	public static void SetText(muc.TextBlock textBlock, mux.UIElement accessKeyElement, string? text, bool useMnemonic = true, bool alwaysShowMnemonic = false)
	{
		text ??= string.Empty;
		textBlock.Inlines.Clear();
		if (!useMnemonic)
		{
			textBlock.Text = text;
			accessKeyElement.AccessKey = string.Empty;
			return;
		}

		WinUIMenuHelper.GetMnemonicParts(text, out var before, out var accessKey, out var after);
		accessKeyElement.AccessKey = accessKey;
		if (alwaysShowMnemonic && accessKey.Length > 0)
		{
			// WinUI shows key tips rather than underlines, so underline the key ourselves when asked to
			textBlock.Inlines.Add(new muxd.Run { Text = before });
			var underline = new muxd.Underline();
			underline.Inlines.Add(new muxd.Run { Text = accessKey });
			textBlock.Inlines.Add(underline);
			textBlock.Inlines.Add(new muxd.Run { Text = after });
		}
		else
			textBlock.Text = before + accessKey + after;
	}

	/// <summary>Moves focus to the control after the element when its access key is pressed, as labels do.</summary>
	public static void FocusNextOnAccessKey(muc.Control element)
	{
		element.AccessKeyInvoked += (sender, e) =>
		{
			e.Handled = true;
			if (element.XamlRoot?.Content is not mux.DependencyObject root)
				return;
			// focus only moves relative to the focused element, so the element briefly takes focus itself
			var isTabStop = element.IsTabStop;
			element.IsTabStop = true;
			if (element.Focus(mux.FocusState.Keyboard))
				muxi.FocusManager.TryMoveFocus(muxi.FocusNavigationDirection.Next, new muxi.FindNextElementOptions { SearchRoot = root });
			element.IsTabStop = isTabStop;
		};
	}
}
