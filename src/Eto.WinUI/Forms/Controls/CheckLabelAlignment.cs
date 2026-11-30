namespace Eto.WinUI.Forms.Controls;

/// <summary>Centers a check box or radio button's glyph on the first line of its label, for any font size or control height.</summary>
/// <remarks>Call <see cref="OnApplyTemplate"/> and <see cref="Measure"/> from the control's overrides.</remarks>
class CheckLabelAlignment
{
	readonly Func<string?> _getText;
	mux.FrameworkElement? _glyph;
	mux.FrameworkElement? _presenter;

	public CheckLabelAlignment(muc.Control control, Func<string?> getText)
	{
		_getText = getText;
		// WinUI's style offsets the label from the top by an amount that only lines up with the default font
		control.VerticalContentAlignment = mux.VerticalAlignment.Center;
		control.Padding = new mux.Thickness(8, 0, 0, 0);
	}

	public void OnApplyTemplate(mux.DependencyObject? root)
	{
		var grid = root as muc.Grid;
		_glyph = grid?.Children.OfType<muc.Grid>().FirstOrDefault();
		_presenter = grid?.Children.OfType<muc.ContentPresenter>().FirstOrDefault();
		if (_glyph != null)
		{
			// the radio button's glyph area is a fixed height at the top, so it'd only line up with one font size
			_glyph.Height = double.NaN;
			_glyph.VerticalAlignment = mux.VerticalAlignment.Center;
		}
	}

	public wf.Size Measure(wf.Size availableSize, Func<wf.Size, wf.Size> measure)
	{
		var size = measure(availableSize);
		if (_glyph == null || _presenter == null)
			return size;

		// lines are all the same height, so moving the glyph up by all but the first centers it on the first
		var lines = LineCount(_getText());
		var height = _presenter.DesiredSize.Height - _presenter.Margin.Top - _presenter.Margin.Bottom;
		var offset = lines > 1 ? Math.Max(0, height - height / lines) : 0;
		if (_glyph.Margin.Bottom != offset)
		{
			_glyph.Margin = new mux.Thickness(0, 0, 0, offset);
			size = measure(availableSize);
		}
		return size;
	}

	static int LineCount(string? text)
	{
		if (string.IsNullOrEmpty(text))
			return 1;
		return text!.Split(["\r\n", "\n", "\r"], StringSplitOptions.None).Length;
	}
}
