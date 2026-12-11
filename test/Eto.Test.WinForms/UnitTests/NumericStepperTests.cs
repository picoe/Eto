using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.WinForms.UnitTests
{
	[TestFixture]
	public class NumericStepperTests : TestBase
	{
		[Test]
		public void TypedValueShouldBeKeptWithFormatString()
		{
			NumericStepper numeric = null;
			TextBox other = null;
			ShownAsync(form =>
			{
				numeric = new NumericStepper { FormatString = "0.00 mm" };
				other = new TextBox();
				form.Content = new StackLayout { Items = { numeric, other } };
				return form;
			},
			async form =>
			{
				numeric.Focus();
				await Eto.Test.UnitTests.TestInput.SendKeyDownAsync(form, Keys.Home);
				await Eto.Test.UnitTests.TestInput.SendKeyDownAsync(form, Keys.D1);
				await Eto.Test.UnitTests.TestInput.SendKeyUpAsync(form, Keys.D1);
				other.Focus();
				Assert.That(numeric.Value, Is.EqualTo(10), "Typed value should be kept once focus leaves");

				numeric.Value = 2.5;
				Assert.That(numeric.Value, Is.EqualTo(2.5), "Value set after typing should stick");
			});
		}
	}
}
