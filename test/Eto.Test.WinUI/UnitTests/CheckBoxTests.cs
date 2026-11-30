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
	[TestFixture]
	public class CheckBoxTests : TestBase
	{
		static muxm.Brush GetRootBackground(CheckBox checkBox)
		{
			var native = (muc.CheckBox)checkBox.ControlObject;
			var root = (muc.Grid)muxm.VisualTreeHelper.GetChild(native, 0);
			return root.Background;
		}

		[TestCase(true, false)]
		[TestCase(true, true)]
		[TestCase(null, false)]
		[TestCase(null, true)]
		public void BackgroundColorShouldApplyWhenNotUnchecked(bool? state, bool setAfterShown)
		{
			CheckBox checkBox = null;
			ShownAsync(form =>
			{
				checkBox = new CheckBox { Text = "Check", ThreeState = true };
				if (!setAfterShown)
				{
					checkBox.BackgroundColor = Colors.Red;
					checkBox.Checked = state;
				}
				return checkBox;
			},
			async layout =>
			{
				if (setAfterShown)
				{
					checkBox.BackgroundColor = Colors.Red;
					checkBox.Checked = state;
				}
				await WaitUntil(() => (GetRootBackground(checkBox) as muxm.SolidColorBrush)?.Color == Microsoft.UI.Colors.Red, 1000);
				var brush = GetRootBackground(checkBox) as muxm.SolidColorBrush;
				Assert.That(brush?.Color, Is.EqualTo(Microsoft.UI.Colors.Red));
			});
		}
	}
}
