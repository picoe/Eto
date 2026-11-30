using System.Linq;
using System.Threading.Tasks;
using Eto.Drawing;
using Eto.Forms;
using Eto.Test.UnitTests;
using NUnit.Framework;
using muc = Microsoft.UI.Xaml.Controls;
using mux = Microsoft.UI.Xaml;
using muxm = Microsoft.UI.Xaml.Media;

namespace Eto.Test.WinUI.UnitTests
{
	/// <summary>The check box or radio glyph should be centered on the first line of its label.</summary>
	[TestFixture]
	public class CheckLabelAlignmentTests : TestBase
	{
		static mux.FrameworkElement FindByName(mux.DependencyObject parent, string name)
		{
			for (int i = 0; i < muxm.VisualTreeHelper.GetChildrenCount(parent); i++)
			{
				var child = muxm.VisualTreeHelper.GetChild(parent, i);
				if (child is mux.FrameworkElement fe && fe.Name == name)
					return fe;
				var found = FindByName(child, name);
				if (found != null)
					return found;
			}
			return null;
		}

		static double CenterY(mux.FrameworkElement element, mux.UIElement relativeTo, double height)
			=> element.TransformToVisual(relativeTo).TransformPoint(new Windows.Foundation.Point(0, 0)).Y + height / 2;

		static readonly float[] FontSizes = { 7, 9, 12, 16, 24, 36 };

		static void TestAlignment(Func<string, TextControl> create, string glyphName, int lines, bool stretched)
		{
			var controls = new List<TextControl>();
			ShownAsync(form =>
			{
				form.ClientSize = new Size(800, 400);
				var text = string.Join("\n", Enumerable.Range(1, lines).Select(i => $"Line {i}"));
				var row = new TableRow();
				foreach (var size in FontSizes)
				{
					var control = create(text);
					control.Font = SystemFonts.Default(size);
					controls.Add(control);
					row.Cells.Add(control);
				}
				// the last row fills the rest of the table, so only stretch when it is the last
				return stretched ? new TableLayout(row) : new TableLayout(row, null);
			},
			async layout =>
			{
				await Task.Delay(200);
				foreach (var control in controls)
				{
					var native = (muc.Control)control.ControlObject;
					var glyph = FindByName(native, glyphName);
					var presenter = FindByName(native, "ContentPresenter");
					var label = (muc.TextBlock)((muc.ContentPresenter)presenter).Content;
					var glyphCenter = CenterY(glyph, native, glyph.ActualHeight);
					var lineCenter = CenterY(label, native, label.ActualHeight / lines);
					Assert.That(glyphCenter, Is.EqualTo(lineCenter).Within(1), $"Font size {control.Font.Size}, control height {native.ActualHeight}");
					Assert.That(glyph.TransformToVisual(native).TransformPoint(new Windows.Foundation.Point(0, 0)).Y, Is.GreaterThanOrEqualTo(0), "glyph is clipped");
					Assert.That(label.TransformToVisual(native).TransformPoint(new Windows.Foundation.Point(0, 0)).Y, Is.GreaterThanOrEqualTo(0), "label is clipped");
				}
			});
		}

		[TestCase(1, false)]
		[TestCase(2, false)]
		[TestCase(1, true)]
		[TestCase(2, true)]
		public void CheckBoxGlyphShouldAlignWithLabel(int lines, bool stretched)
			=> TestAlignment(text => new CheckBox { Text = text, Checked = true }, "NormalRectangle", lines, stretched);

		[TestCase(1, false)]
		[TestCase(2, false)]
		[TestCase(1, true)]
		[TestCase(2, true)]
		public void RadioButtonGlyphShouldAlignWithLabel(int lines, bool stretched)
			=> TestAlignment(text => new RadioButton { Text = text, Checked = true }, "OuterEllipse", lines, stretched);
	}
}
