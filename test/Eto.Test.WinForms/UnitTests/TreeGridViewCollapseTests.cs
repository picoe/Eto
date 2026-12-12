using Eto.Test.UnitTests;
using NUnit.Framework;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Eto.Test.WinForms.UnitTests
{
	[TestFixture]
	public class TreeGridViewCollapseTests : TestBase
	{
		const int WM_LBUTTONDOWN = 0x0201;
		const int WM_LBUTTONUP = 0x0202;
		const int MK_LBUTTON = 0x0001;

		[DllImport("user32.dll")]
		static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

		static void Click(swf.Control control, int x, int y)
		{
			var lParam = (IntPtr)((y << 16) | (x & 0xFFFF));
			SendMessage(control.Handle, WM_LBUTTONDOWN, (IntPtr)MK_LBUTTON, lParam);
			SendMessage(control.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam);
		}

		// A UI Automation client makes the grid repaint while it removes rows, see picoe/Eto#3238
		[TestCase(true)]
		[TestCase(false)]
		public void CollapsingWhileGridRepaintsMidRemovalShouldNotThrow(bool nested)
		{
			TreeGridView tree = null;
			ShownAsync(form =>
			{
				tree = new TreeGridView { ShowHeader = false };
				tree.Columns.Add(new GridColumn { DataCell = new TextBoxCell(0), Expand = true });

				var parent = new TreeGridItem("Parent") { Expanded = true };
				parent.Children.Add(new TreeGridItem("Child 1"));
				parent.Children.Add(new TreeGridItem("Child 2"));
				if (nested)
				{
					var root = new TreeGridItem("Root") { Expanded = true };
					root.Children.Add(parent);
					tree.DataStore = new TreeGridItemCollection { root };
				}
				else
					tree.DataStore = new TreeGridItemCollection { parent };

				form.ClientSize = new Size(300, 200);
				form.Content = tree;
			}, async () =>
			{
				// let the grid lay out its rows before measuring them
				await Task.Delay(200);
				var grid = (swf.DataGridView)tree.ControlObject;
				var parentRow = nested ? 1 : 0;
				Assert.That(grid.RowCount, Is.EqualTo(parentRow + 3), "#1 parent should start expanded");

				var paintOnRemove = true;
				grid.RowsRemoved += (sender, e) =>
				{
					if (!paintOnRemove)
						return;
					paintOnRemove = false;
					grid.Invalidate();
					grid.Update();
				};

				// WinForms swallows some paint exceptions and only shows a red X, so catch them as they're thrown
				var errors = new List<Exception>();
				var uiThread = Environment.CurrentManagedThreadId;
				EventHandler<FirstChanceExceptionEventArgs> onFirstChance = (sender, e) =>
				{
					if (Environment.CurrentManagedThreadId == uiThread)
						errors.Add(e.Exception);
				};
				// also keeps WinForms from showing its exception dialog for the ones it doesn't swallow
				ThreadExceptionEventHandler onThreadException = (sender, e) => { };
				AppDomain.CurrentDomain.FirstChanceException += onFirstChance;
				swf.Application.ThreadException += onThreadException;
				try
				{
					// the parent's level matches its row, and its expander is the indent just before its content
					var indent = Eto.WinForms.Forms.Controls.TreeGridViewHandler.INDENT_WIDTH;
					var cell = grid.GetCellDisplayRectangle(0, parentRow, false);
					Click(grid, grid.LogicalToDeviceUnits(indent * parentRow + indent / 2), cell.Y + cell.Height / 2);
					grid.Update();
				}
				finally
				{
					AppDomain.CurrentDomain.FirstChanceException -= onFirstChance;
					swf.Application.ThreadException -= onThreadException;
				}

				Assert.That(paintOnRemove, Is.False, "#2 grid should have repainted while removing rows");
				Assert.That(grid.RowCount, Is.EqualTo(parentRow + 1), "#3 parent should be collapsed");
				Assert.That(errors, Is.Empty, "#4 painting should not throw");
			});
		}
	}
}
