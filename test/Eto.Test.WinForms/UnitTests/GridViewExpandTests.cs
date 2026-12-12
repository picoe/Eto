using Eto.Test.UnitTests;
using NUnit.Framework;
using System.Threading.Tasks;

namespace Eto.Test.WinForms.UnitTests
{
	[TestFixture]
	public class GridViewExpandTests : TestBase
	{
		class Row
		{
			public string Text { get; set; }
		}

		// The grid used to keep the layout for its default size when first shown, see picoe/Eto#3237
		[Test]
		public void ExpandColumnShouldFillGridWhenFormIsFirstShown()
		{
			GridView grid = null;
			ShownAsync(form =>
			{
				grid = new GridView
				{
					Columns =
					{
						new GridColumn
						{
							HeaderText = "Column",
							Expand = true,
							DataCell = new TextBoxCell { Binding = Binding.Property((Row r) => r.Text) }
						}
					},
					DataStore = new[] { new Row { Text = "Item 1" }, new Row { Text = "Item 2" } }
				};
				form.ClientSize = new Size(500, 300);
				form.Content = new TableLayout(new TableRow(grid) { ScaleHeight = true });
			}, async () =>
			{
				// let the grid finish laying out
				await Task.Delay(200);
				var native = (swf.DataGridView)grid.ControlObject;
				Assert.That(native.Width, Is.EqualTo(500), "#1 grid should fill the form");
				// the column fills what's left after the grid's border
				Assert.That(native.Columns[0].Width, Is.GreaterThan(native.Width - 10), "#2 expand column should fill the grid");
			});
		}
	}
}
