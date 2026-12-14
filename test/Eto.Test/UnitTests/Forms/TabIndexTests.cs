using NUnit.Framework;

namespace Eto.Test.UnitTests.Forms;

/// <summary>
/// Tests that pressing Tab moves the focus in <see cref="Control.TabIndex"/> order, driven through each
/// platform's real input routing via <see cref="ITestInput"/>.
/// </summary>
[TestFixture]
public class TabIndexTests : TestBase
{
	[Test]
	public void TabShouldFollowTabIndexInTableLayout() => Async(async () =>
	{
		TestInput.EnsureSupported();

		var table = new TableLayout();
		AddBoxes("T", (c, i) => table.Rows.Add(c));

		await AssertTabOrderAsync(table, "T1", "T2", "T3", "T4", "T5");
	});

	[Test]
	public void TabShouldFollowTabIndexInPixelLayout() => Async(async () =>
	{
		TestInput.EnsureSupported();

		var pixel = new PixelLayout();
		AddBoxes("P", (c, i) => pixel.Add(c, i * 25, i * 25));

		await AssertTabOrderAsync(pixel, "P1", "P2", "P3", "P4", "P5");
	});

	/// <summary>
	/// Each container's controls are visited together, in the order of the containers' own TabIndex.
	/// </summary>
	[Test]
	public void TabShouldFollowTabIndexOfContainers() => Async(async () =>
	{
		TestInput.EnsureSupported();

		var first = new TableLayout { TabIndex = 2 };
		AddBoxes("A", (c, i) => first.Rows.Add(c));
		var second = new TableLayout { TabIndex = 1 };
		AddBoxes("B", (c, i) => second.Rows.Add(c));
		var third = new PixelLayout();
		AddBoxes("C", (c, i) => third.Add(c, i * 25, i * 25));

		var content = new TableLayout(first, second, third);

		await AssertTabOrderAsync(content,
			"B1", "B2", "B3", "B4", "B5",
			"A1", "A2", "A3", "A4", "A5",
			"C1", "C2", "C3", "C4", "C5");
	});

	/// <summary>
	/// StackLayout and DynamicLayout are made of other containers, which shouldn't affect the order.
	/// </summary>
	[Test]
	public void TabShouldFollowTabIndexInCustomContainers() => Async(async () =>
	{
		TestInput.EnsureSupported();
		if (!Platform.Instance.SupportedFeatures.HasFlag(PlatformFeatures.TabIndexWithCustomContainers))
			Assert.Ignore($"{Platform.Instance.ID} does not support TabIndex with custom containers");

		var stack = new StackLayout { TabIndex = 2 };
		AddBoxes("S", (c, i) => stack.Items.Add(c));

		var boxes = new List<TextBox>();
		AddBoxes("D", (c, i) => boxes.Add(c));
		var dynamic = new DynamicLayout { TabIndex = 1 };
		dynamic.BeginCentered();
		dynamic.Add(boxes[0]);
		dynamic.EndCentered();
		dynamic.BeginVertical();
		dynamic.Add(boxes[1]);
		dynamic.Add(boxes[2]);
		dynamic.EndVertical();
		dynamic.BeginVertical();
		dynamic.BeginHorizontal();
		dynamic.Add(boxes[3]);
		dynamic.Add(boxes[4]);
		dynamic.EndHorizontal();
		dynamic.EndVertical();

		var content = new TableLayout(stack, dynamic);

		await AssertTabOrderAsync(content,
			"D1", "D2", "D3", "D4", "D5",
			"S1", "S2", "S3", "S4", "S5");
	});

	// added out of order, so the visual order never matches the tab order
	static readonly int[] s_tabIndexes = { 3, 2, 4, 5, 1 };

	static void AddBoxes(string prefix, Action<TextBox, int> add)
	{
		for (int i = 0; i < s_tabIndexes.Length; i++)
			add(new TextBox { Text = prefix + s_tabIndexes[i], TabIndex = s_tabIndexes[i] }, i);
	}

	static async Task AssertTabOrderAsync(Container content, params string[] expected)
	{
		var form = new Form { Content = content };
		var boxes = content.Children.OfType<TextBox>().ToList();
		try
		{
			form.Show();
			await Task.Delay(100);

			boxes.First(r => r.Text == expected[0]).Focus();
			await Task.Delay(100);

			var actual = new List<string> { GetFocused(boxes) };
			for (int i = 1; i < expected.Length; i++)
			{
				await TestInput.SendKeyDownAsync(form, Keys.Tab);
				await TestInput.SendKeyUpAsync(form, Keys.Tab);
				actual.Add(GetFocused(boxes));
			}

			Assert.That(actual, Is.EqualTo(expected), "Tab should move the focus in TabIndex order");
		}
		finally
		{
			form.Close();
		}
	}

	static string GetFocused(List<TextBox> boxes) => boxes.FirstOrDefault(r => r.HasFocus)?.Text ?? "(none)";
}
