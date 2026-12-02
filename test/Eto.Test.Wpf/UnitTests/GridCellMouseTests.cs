using Eto.Drawing;
using Eto.Forms;
using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.Wpf.UnitTests;

[TestFixture]
public class GridCellMouseTests : TestBase
{
	static IEnumerable<T> FindChildren<T>(sw.DependencyObject parent)
		where T : sw.DependencyObject
	{
		var count = sw.Media.VisualTreeHelper.GetChildrenCount(parent);
		for (int i = 0; i < count; i++)
		{
			var child = sw.Media.VisualTreeHelper.GetChild(parent, i);
			if (child is T found)
				yield return found;
			foreach (var descendant in FindChildren<T>(child))
				yield return descendant;
		}
	}

	// A synthesized mouse event takes its position from wherever WPF last saw the mouse, so the expected
	// location is found from that same position through a left-to-right parent.
	[TestCase(LayoutDirection.LeftToRight)]
	[TestCase(LayoutDirection.RightToLeft)]
	public void CellClickLocationShouldBeFromTheLeft(LayoutDirection direction)
	{
		TableLayout layout = null;
		GridView grid = null;
		Shown(form =>
		{
			grid = new GridView
			{
				Size = new Size(200, 150),
				DataStore = Enumerable.Range(0, 5).Select(i => new object[] { "A" }).ToList(),
				Columns = { new GridColumn { HeaderText = "Text", DataCell = new TextBoxCell(0) } }
			};
			layout = new TableLayout(new Panel { LayoutDirection = direction, Content = grid });
			form.Content = layout;
		}, () =>
		{
			var layoutElement = ((Eto.Wpf.Forms.IWpfFrameworkElement)layout.Handler).ContainerControl;
			var position = sw.Input.Mouse.PrimaryDevice.GetPosition(layoutElement);
			var expected = grid.PointFromScreen(layout.PointToScreen(new PointF((float)position.X, (float)position.Y)));
			Assume.That(Math.Abs(expected.X - grid.Width / 2f), Is.GreaterThan(2), "cursor is too close to the middle of the grid to tell the directions apart");

			PointF? location = null;
			grid.CellClick += (sender, e) => location = e.Location;

			var dataGrid = (swc.DataGrid)grid.ControlObject;
			var cell = FindChildren<swc.DataGridCell>(dataGrid).First();
			cell.RaiseEvent(new sw.Input.MouseButtonEventArgs(sw.Input.Mouse.PrimaryDevice, 0, sw.Input.MouseButton.Left)
			{
				RoutedEvent = sw.UIElement.PreviewMouseDownEvent,
				Source = cell
			});

			Assert.That(location, Is.Not.Null, "CellClick should fire");
			Assert.That(location.Value.X, Is.EqualTo(expected.X).Within(1));
			Assert.That(location.Value.Y, Is.EqualTo(expected.Y).Within(1));
		});
	}
}
