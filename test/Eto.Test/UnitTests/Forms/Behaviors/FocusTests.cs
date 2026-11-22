using NUnit.Framework;

namespace Eto.Test.UnitTests.Forms.Behaviors
{
	[TestFixture]
	public class FocusTests : TestBase
	{
		static IEnumerable<Func<Control>> Controls()
		{
			yield return () => new TextBox();
			yield return () => new TextArea();
			yield return () => new CheckBox { Text = "A Check Box" };
			yield return () => new RadioButton { Text = "A Radio Button" };
			yield return () => new DropDown { Items = { "Item 1", "Item 2", "Item 3" } };
			yield return () => new DateTimePicker();
			yield return () => new ColorPicker();
			yield return () => new PasswordBox();
			yield return () => new ListBox { Items = { "Item 1", "Item 2", "Item 3" } };
			yield return () => new NumericStepper();
		}

		[TestCaseSource(nameof(Controls))]
		public void FocusBeforeAddingToShownFormShouldFocusControl(Func<Control> create)
		{
			Control control = null;
			bool? hasFocus = null;
			Form(form =>
			{
				form.Content = new Button { Text = "Other" };
				form.Shown += async (sender, e) =>
				{
					// focus a control that isn't loaded yet, as the Dynamic Focus section does
					control = create();
					control.Focus();
					form.Content = new TableLayout(new TableRow(control), null);
					await Task.Delay(200);
					hasFocus = control.HasFocus;
					form.Close();
				};
			});
			Assert.That(hasFocus, Is.True, $"{control?.GetType().Name} should have focus");
		}
	}
}
