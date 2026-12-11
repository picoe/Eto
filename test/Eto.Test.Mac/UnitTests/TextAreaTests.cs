using Eto.Test.UnitTests;
using NUnit.Framework;

namespace Eto.Test.Mac.UnitTests
{
	[TestFixture]
	public class TextAreaTests : TestBase
	{
		static readonly IntPtr s_undoManager = Selector.GetHandle("undoManager");

		/// <summary>
		/// Text set in code isn't recorded for undo, so undo steps from earlier edits refer to ranges of the old
		/// text, and undoing one after the text got shorter threw NSRangeException.
		/// </summary>
		[TestCase(typeof(TextArea))]
		[TestCase(typeof(RichTextArea))]
		public void UndoAfterTextShortenedInCodeShouldNotThrow(Type type)
		{
			TextArea textArea = null;
			Shown(form =>
			{
				textArea = (TextArea)Activator.CreateInstance(type);
				form.Content = textArea;
			},
			() =>
			{
				textArea.Focus();
				var textView = (NSTextView)textArea.ControlObject;
				var undoManager = Eto.Mac.Messaging.GetNSObject<NSUndoManager>(Eto.Mac.Messaging.IntPtr_objc_msgSend(textView.Handle, s_undoManager));
				Assert.That(undoManager, Is.Not.Null, "#1 - Text view should have an undo manager");

				// group explicitly so the edit's undo step is complete without waiting for the event loop
				var groupsByEvent = undoManager.GroupsByEvent;
				undoManager.GroupsByEvent = false;
				try
				{
					undoManager.BeginUndoGrouping();
					textView.InsertText(new NSString("one\ntwo\nthree"));
					undoManager.EndUndoGrouping();
					Assert.That(undoManager.CanUndo, Is.True, "#2 - Inserting text should be undoable");

					textArea.Text = "one";

					Assert.DoesNotThrow(() => undoManager.Undo(), "#3 - Undo should not throw");
					Assert.That(textArea.Text, Is.EqualTo("one"), "#4 - Undo should not change text set in code");
				}
				finally
				{
					undoManager.GroupsByEvent = groupsByEvent;
				}
			});
		}
	}
}
