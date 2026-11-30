using NUnit.Framework;
namespace Eto.Test.UnitTests.Forms.Controls
{
	[TestFixture]
	public class DropDownTests : ListControlTests<DropDown>
	{
		static void TestDropDownSelection(DropDown dropDown, object item1, object item2, object item3, bool useIndex = false)
		{
			int selectedIndexChanged = 0;
			int selectedValueChanged = 0;
			int selectedKeyChanged = 0;

			dropDown.SelectedIndexChanged += (sender, e) => selectedIndexChanged++;
			dropDown.SelectedValueChanged += (sender, e) => selectedValueChanged++;
			dropDown.SelectedKeyChanged += (sender, e) => selectedKeyChanged++;

			// set up data
			dropDown.DataStore = new[] { item1, item2, item3 };
			if (useIndex)
				dropDown.SelectedIndex = 1;
			else
				dropDown.SelectedValue = item2;

			Assert.That(dropDown.SelectedIndex, Is.EqualTo(1));
			Assert.That(dropDown.SelectedValue, Is.EqualTo(item2));
			Assert.That(selectedIndexChanged, Is.EqualTo(1));
			Assert.That(selectedValueChanged, Is.EqualTo(1));
			Assert.That(selectedKeyChanged, Is.EqualTo(1));

			// change the list
			dropDown.DataStore = new[] { item1, item3, item2 };
			Assert.That(dropDown.SelectedIndex, Is.EqualTo(2));
			Assert.That(dropDown.SelectedValue, Is.EqualTo(item2));
			Assert.That(selectedIndexChanged, Is.EqualTo(2));
			Assert.That(selectedValueChanged, Is.EqualTo(1));
			Assert.That(selectedKeyChanged, Is.EqualTo(1));

			// change again, but selected value does not exist
			dropDown.DataStore = new[] { item1, item3 };
			Assert.That(dropDown.SelectedIndex, Is.EqualTo(-1));
			Assert.That(dropDown.SelectedValue, Is.Null);
			Assert.That(selectedIndexChanged, Is.EqualTo(3));
			Assert.That(selectedValueChanged, Is.EqualTo(2));
			Assert.That(selectedKeyChanged, Is.EqualTo(2));

			// add it back, still should not be selected now that it was deselected!
			dropDown.DataStore = new[] { item2, item1, item3 };
			Assert.That(dropDown.SelectedIndex, Is.EqualTo(-1));
			Assert.That(dropDown.SelectedValue, Is.Null);
			Assert.That(selectedIndexChanged, Is.EqualTo(3));
			Assert.That(selectedValueChanged, Is.EqualTo(2));
			Assert.That(selectedKeyChanged, Is.EqualTo(2));
		}

		[Test]
		public void DropDownShouldKeepSelectedValueWhenSettingDataStoreWithStrings()
		{
			Invoke(() =>
			{
				var item1 = "Item 1";
				var item2 = "Item 2";
				var item3 = "Item 3";

				var dropDown = new DropDown();

				TestDropDownSelection(dropDown, item1, item2, item3);
			});
		}

		class CustomDropDownItem
		{
			public string Text { get; set; }
		}

		[Test]
		public void DropDownShouldKeepSelectedValueWhenSettingDataStoreWithObjects()
		{
			Invoke(() =>
			{
				// text is same to make sure matching is based on equality, not value of text
				var item1 = new CustomDropDownItem { Text = "Item" };
				var item2 = new CustomDropDownItem { Text = "Item" };
				var item3 = new CustomDropDownItem { Text = "Item" };

				var dropDown = new DropDown();
				dropDown.ItemTextBinding = Eto.Forms.Binding.Property((CustomDropDownItem i) => i.Text);

				TestDropDownSelection(dropDown, item1, item2, item3);
			});
		}

		[Test]
		public void DropDownShouldKeepSelectedValueWhenSettingDataStoreWithSelectedIndex()
		{
			Invoke(() =>
			{
				var item1 = "Item 1";
				var item2 = "Item 2";
				var item3 = "Item 3";

				var dropDown = new DropDown();

				TestDropDownSelection(dropDown, item1, item2, item3, true);
			});
		}

		[Test]
		public void SettingDataStoreToNullWithSelectedItemShouldNotCrash()
		{
			Invoke(() =>
			{
				var dropDown = new DropDown();

				var items = new[] { "Item 1", "Item 2", "Item 3" };

				dropDown.DataStore = items;
				dropDown.SelectedIndex = 1;
				// sanity check
				Assert.That(dropDown.SelectedValue, Is.EqualTo(items[1]), "#1");

				dropDown.DataStore = null;
				Assert.That(dropDown.SelectedIndex, Is.EqualTo(-1), "#2.1");
				Assert.That(dropDown.SelectedValue, Is.Null, "#2.2");
			});
		}

		[Test, ManualTest]
		public void DropDownShouldAlignWithTextBox()
		{
			ManualForm("DropDown should align to the left and right of the text box,\nwithout being clipped.", form =>
			{
				return new TableLayout
				{
					Rows =
					{
						new TableRow(new TableCell(new TextBox { Text = "TextBox"}, true), new TableCell(new DropDown { }, true)),
						new TableRow(new DropDown { }),
						null
					}
				};
			});
		}

		[Test]
		public void DropDownShouldKeepItsWidthWhenOpen()
		{
			Form form = null;
			var opened = false;
			ShownAsync(f =>
			{
				form = f;
				var dropDown = new DropDown { Items = { "First Item", "Second Item" }, SelectedIndex = 0 };
				dropDown.DropDownOpening += (sender, e) => opened = true;
				f.Content = new StackLayout { Orientation = Orientation.Horizontal, Items = { dropDown, "After" } };
				return dropDown;
			}, async dropDown =>
			{
				var closedWidth = dropDown.Width;
				dropDown.Focus();
				await TestInput.SendKeyDownAsync(form, Keys.F4);
				await TestInput.SendKeyUpAsync(form, Keys.F4);
				if (!await WaitUntil(() => opened, 1000))
					Assert.Ignore("F4 doesn't open a DropDown on this platform");
				try
				{
					// give the layout a chance to update after the popup appears
					await Task.Delay(200);
					Assert.That(dropDown.Width, Is.EqualTo(closedWidth), "DropDown should not change width when it is open");
				}
				finally
				{
					await TestInput.SendKeyDownAsync(form, Keys.Escape);
					await TestInput.SendKeyUpAsync(form, Keys.Escape);
				}
			});
		}

		[Test]
		public void DropDownShouldSizeToWidestItem()
		{
			Shown(form =>
			{
				var dropDown = new DropDown { Items = { "A", "A much longer item" }, SelectedIndex = 0 };
				form.Content = new StackLayout { Orientation = Orientation.Horizontal, Items = { dropDown, "After" } };
				return dropDown;
			}, dropDown =>
			{
				var shortWidth = dropDown.Width;
				dropDown.SelectedIndex = 1;
				var longWidth = dropDown.GetPreferredSize().Width;
				Assert.That(shortWidth, Is.EqualTo(longWidth).Within(1), "DropDown should be as wide as its widest item, whichever is selected");
			});
		}

		[Test]
		public void SelectedIndexShouldOnlyFireIfIndexChanges()
		{
			var list = new List<string> { "aaa", "bbb", "ccc" };
			var selectedIndexChangedCount = 0;
			Shown(form =>
			{
				var dropDown = new DropDown();
				dropDown.SelectedIndexChanged += (sender, e) => selectedIndexChangedCount++;
				dropDown.DataStore = list;
				dropDown.SelectedIndex = 1;
				Assert.That(selectedIndexChangedCount, Is.EqualTo(1), "#1");
				
				form.Content = dropDown;
				return dropDown;
			}, dropDown =>
			{
				Assert.That(dropDown.SelectedIndex, Is.EqualTo(1), "#2.1");
				Assert.That(dropDown.SelectedValue, Is.EqualTo("bbb"), "#2.2");
				Assert.That(selectedIndexChangedCount, Is.EqualTo(1), "#2.3");
				
				// set to same list instance, should not fire a changed event
				dropDown.DataStore = list;
				Assert.That(dropDown.SelectedIndex, Is.EqualTo(1), "#3.1");
				Assert.That(dropDown.SelectedValue, Is.EqualTo("bbb"), "#3.2");
				Assert.That(selectedIndexChangedCount, Is.EqualTo(1), "#3.3");
				
				// set to new list instance with same index for selected item, should not fire a changed event
				list = new List<string>(list);
				list.Add("ddd");
				Assert.That(dropDown.SelectedIndex, Is.EqualTo(1), "#4.1");
				Assert.That(dropDown.SelectedValue, Is.EqualTo("bbb"), "#4.2");
				Assert.That(selectedIndexChangedCount, Is.EqualTo(1), "#4.3");
				
				// create a copy and insert to make the index differnet, should now fire a changed event
				list = new List<string>(list);
				list.Insert(0, "ddd");
				dropDown.DataStore = list;
				
				// now we should get a change event, since the index of the previously selected item is now different.
				Assert.That(dropDown.SelectedIndex, Is.EqualTo(2), "#5.1");
				Assert.That(dropDown.SelectedValue, Is.EqualTo("bbb"), "#5.2");
				Assert.That(selectedIndexChangedCount, Is.EqualTo(2), "#5.3");
			});
		}

	}
}
