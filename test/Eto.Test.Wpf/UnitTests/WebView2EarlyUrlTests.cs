using Eto.Forms;
using Eto.Test.UnitTests;
using Eto.Wpf.Forms.Controls;
using Microsoft.Web.WebView2.Core;
using NUnit.Framework;

namespace Eto.Test.Wpf.UnitTests;

[TestFixture, NonParallelizable]
public class WebView2EarlyUrlTests : TestBase
{
	[Test]
	public void UrlShouldWaitForTheApplicationsEnvironment()
	{
		ShownAsync(form => form, async form =>
		{
			var previous = WebView2Handler.CoreWebView2Environment;
			var provider = WebView2Handler.GetCoreWebView2Environment;
			var gate = new TaskCompletionSource<CoreWebView2Environment>();
			var window = new Form();
			try
			{
				WebView2Handler.CoreWebView2Environment = null;
				WebView2Handler.GetCoreWebView2Environment = () => gate.Task;
				var view = new WebView();
				var handler = view.Handler as WebView2Handler;
				if (handler == null)
					Assert.Ignore("WebView2 is not the active handler");

				var target = new Uri("about:blank#last");
				var loaded = new TaskCompletionSource<bool>();
				view.DocumentLoaded += (sender, e) =>
				{
					if (e.Uri?.AbsoluteUri == target.AbsoluteUri)
						loaded.TrySetResult(true);
				};
				window.Content = view;
				view.Url = new Uri("about:blank#first");
				view.Url = target;
				Assert.That(view.Url?.AbsoluteUri, Is.EqualTo(target.AbsoluteUri));
				Assert.That(handler.Control.Source, Is.Null, "Source starts implicit WPF initialization");
				window.Show();

				var environment = previous ?? await CoreWebView2Environment.CreateAsync(null, WebView2Handler.UserDataFolder);
				gate.SetResult(environment);
				await Task.WhenAny(loaded.Task, Task.Delay(15000));
				Assert.That(loaded.Task.IsCompleted, Is.True, "Pending URL did not load");
				Assert.That(handler.Control.Source?.AbsoluteUri, Is.EqualTo(target.AbsoluteUri));
			}
			finally
			{
				window.Close();
				WebView2Handler.GetCoreWebView2Environment = provider;
				WebView2Handler.CoreWebView2Environment = previous;
			}
		}, timeout: 45000);
	}
}
