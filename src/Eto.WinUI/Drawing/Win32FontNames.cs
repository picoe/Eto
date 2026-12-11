using Microsoft.Graphics.Canvas.Text;

namespace Eto.WinUI.Drawing;

// RichEdit and RTF use Win32 (GDI) font names, which give weights and widths their own family (e.g. "Arial Black")
// with only bold and italic on top, whereas Eto uses the DirectWrite families (e.g. "Arial" with a "Black" face).
static class Win32FontNames
{
	/// <summary>Finds the face for a Win32 family with bold and italic applied, simulated if the family has no such face.</summary>
	public static CanvasFontFace? FindFace(string? win32Family, bool bold, bool italic)
	{
		if (string.IsNullOrEmpty(win32Family))
			return null;
		var set = FontFamilyHandler.SystemFontSet;
		using var matches = set.GetMatchingFonts([new CanvasFontProperty(CanvasFontPropertyIdentifier.Win32FamilyName, win32Family, string.Empty)]);
		CanvasFontFace? regular = null;
		foreach (var face in matches.Fonts)
		{
			if (face.Simulations != CanvasFontSimulations.None)
				continue;
			var (faceBold, faceItalic) = GetStyle(face);
			if (faceBold == bold && faceItalic == italic)
				return face;
			if (regular == null || (!faceBold && !faceItalic))
				regular = face;
		}
		if (regular == null)
			return null;

		var family = FontFamilyHandler.GetEnglish(regular.FamilyNames);
		var weight = bold && regular.Weight.Weight < Microsoft.UI.Text.FontWeights.Bold.Weight ? Microsoft.UI.Text.FontWeights.Bold : regular.Weight;
		var style = italic ? Windows.UI.Text.FontStyle.Italic : regular.Style;
		using var simulated = set.GetMatchingFonts(family, weight, regular.Stretch, style);
		return simulated.Fonts.Count > 0 ? simulated.Fonts[0] : regular;
	}

	/// <summary>Finds the face in a DirectWrite family, or null if there is no such family.</summary>
	public static CanvasFontFace? FindFamilyFace(string? family, int weight, Windows.UI.Text.FontStretch stretch, bool italic)
	{
		if (string.IsNullOrEmpty(family) || weight <= 0)
			return null;
		var style = italic ? Windows.UI.Text.FontStyle.Italic : Windows.UI.Text.FontStyle.Normal;
		if (stretch == Windows.UI.Text.FontStretch.Undefined)
			stretch = Windows.UI.Text.FontStretch.Normal;
		using var matches = FontFamilyHandler.SystemFontSet.GetMatchingFonts(family, new Windows.UI.Text.FontWeight { Weight = (ushort)weight }, stretch, style);
		var face = matches.Fonts.Count > 0 ? matches.Fonts[0] : null;
		return face != null && face.FamilyNames.Values.Any(r => string.Equals(r, family, StringComparison.OrdinalIgnoreCase)) ? face : null;
	}

	/// <summary>Gets the Win32 family name of the face, and whether it is bold or italic within that family.</summary>
	public static (string name, bool bold, bool italic) GetName(CanvasFontFace face)
	{
		var name = FontFamilyHandler.GetEnglish(face.GetInformationalStrings(CanvasFontInformation.Win32FamilyNames))
			?? FontFamilyHandler.GetEnglish(face.FamilyNames)
			?? string.Empty;
		var (bold, italic) = GetStyle(face);
		return (name, bold || face.Simulations.HasFlag(CanvasFontSimulations.Bold), italic || face.Simulations.HasFlag(CanvasFontSimulations.Oblique));
	}

	// the Win32 subfamily is only ever Regular, Bold, Italic or Bold Italic
	static (bool bold, bool italic) GetStyle(CanvasFontFace face)
	{
		var subfamily = FontFamilyHandler.GetEnglish(face.GetInformationalStrings(CanvasFontInformation.Win32SubfamilyNames)) ?? string.Empty;
		return (subfamily.Contains("Bold", StringComparison.OrdinalIgnoreCase), subfamily.Contains("Italic", StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>Gets the typeface for the face, in its DirectWrite family.</summary>
	public static FontTypeface GetTypeface(CanvasFontFace face)
	{
		var familyName = FontFamilyHandler.GetEnglish(face.FamilyNames) ?? string.Empty;
		var family = new FontFamily(new FontFamilyHandler(familyName, familyName));
		return new FontTypeface(family, new FontTypefaceHandler(face));
	}

	/// <summary>Gets the face of the font, or null if it can't be found.</summary>
	public static CanvasFontFace? GetFace(Font? font)
	{
		if (font?.Handler is not FontHandler handler)
			return null;
		try
		{
			return (handler.Typeface.Handler as FontTypefaceHandler)?.Face;
		}
		catch (InvalidOperationException)
		{
			return null;
		}
	}

	/// <summary>Gets the face of the typeface, or null if it doesn't have one.</summary>
	public static CanvasFontFace? GetFace(FontTypeface? typeface)
	{
		if (typeface?.Handler is not FontTypefaceHandler handler)
			return null;
		try
		{
			return handler.Face;
		}
		catch (InvalidOperationException)
		{
			return null;
		}
	}
}
