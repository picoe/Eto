namespace Eto.WinUI.Forms;

// WinUI only keeps TabIndex within Control-based elements, not the Grid or Canvas a layout uses, so it would
// mix up the controls of different layouts. Instead give each element its position in Eto's tab order.
static class TabOrder
{
	/// <summary>Updates the native TabIndex of everything in the control so Tab follows Eto's TabIndex.</summary>
	public static void Update(Control root)
	{
		var order = new Dictionary<Control, int>();
		Number(root, order);
		Apply(root, order);
	}

	// each container's logical children sorted by TabIndex, as on other platforms
	static void Number(Control control, Dictionary<Control, int> order)
	{
		order[control] = order.Count;
		var children = control is Container container ? container.Controls : control.VisualControls;
		foreach (var child in children.OrderBy(r => r.TabIndex))
			Number(child, order);
	}

	// controls only in the visual tree, e.g. a DynamicLayout's tables, go where their first child does
	static int Apply(Control control, Dictionary<Control, int> order)
	{
		var index = order.TryGetValue(control, out var number) ? number : int.MaxValue;
		foreach (var child in control.VisualControls)
			index = Math.Min(index, Apply(child, order));

		var element = control.GetContainerControl();
		if (element != null)
			element.TabIndex = index;
		return index;
	}
}
