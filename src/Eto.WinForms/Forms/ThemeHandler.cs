using System;

namespace Eto.WinForms.Forms;

#if NET9_0_OR_GREATER

public class ThemeHandler : WidgetHandler<swf.SystemColorMode, Theme, Theme.ICallback>, Theme.IHandler
{
	/// <summary>
	/// Gets a value indicating this theme uses the modern renderer introduced in .NET 11, which changes control metrics.
	/// </summary>
	public bool IsModern { get; }

	public string Name => !IsModern ? Control.ToString() : Control switch
	{
		swf.SystemColorMode.Classic => "Modern Light",
		_ => $"Modern {Control}"
	};

	public ThemeStyle ThemeStyle => Control switch
	{
		swf.SystemColorMode.System => swf.Application.SystemColorMode switch
		{
			swf.SystemColorMode.Classic => ThemeStyle.Light,
			swf.SystemColorMode.Dark => ThemeStyle.Dark,
			_ => ThemeStyle.Light
		},
		swf.SystemColorMode.Classic => ThemeStyle.Light,
		swf.SystemColorMode.Dark => ThemeStyle.Dark,
		_ => ThemeStyle.Light,
	};

	public ThemeHandler(swf.SystemColorMode mode = swf.SystemColorMode.System, bool modern = false)
	{
		Control = mode;
		IsModern = modern;
	}

	public void SetTheme()
	{
		swf.Application.SetColorMode(Control);
#if NET11_0_OR_GREATER
		if (IsModern != WinConversions.IsModernRenderer)
		{
			try
			{
				swf.Application.SetDefaultVisualStylesMode(IsModern ? swf.VisualStylesMode.Net11 : swf.VisualStylesMode.Classic);
			}
			catch (InvalidOperationException)
			{
				// WinForms only allows setting this once per process, so switching back takes effect on the next launch
			}
		}
#endif
	}
}

public class ThemesHandler : Themes.IHandler
{
	Theme _light;
	Theme _dark;
	Theme _system;
	public Theme Light => _light ??= new Theme(new ThemeHandler(swf.SystemColorMode.Classic));
	public Theme Dark => _dark ??= new Theme(new ThemeHandler(swf.SystemColorMode.Dark));
	public Theme System => _system ??= new Theme(new ThemeHandler(swf.SystemColorMode.System));

#if NET11_0_OR_GREATER
	Theme _modernLight;
	Theme _modernDark;
	Theme _modernSystem;

	/// <summary>
	/// Gets the light theme using the modern .NET 11 renderer.
	/// </summary>
	public Theme ModernLight => _modernLight ??= new Theme(new ThemeHandler(swf.SystemColorMode.Classic, true));

	/// <summary>
	/// Gets the dark theme using the modern .NET 11 renderer.
	/// </summary>
	public Theme ModernDark => _modernDark ??= new Theme(new ThemeHandler(swf.SystemColorMode.Dark, true));

	/// <summary>
	/// Gets the theme following the OS light/dark setting using the modern .NET 11 renderer.
	/// </summary>
	public Theme ModernSystem => _modernSystem ??= new Theme(new ThemeHandler(swf.SystemColorMode.System, true));
#endif

	public IEnumerable<Theme> GetThemes()
	{
		yield return System;
		yield return Light;
		yield return Dark;
#if NET11_0_OR_GREATER
		yield return ModernSystem;
		yield return ModernLight;
		yield return ModernDark;
#endif
	}
}


#endif
