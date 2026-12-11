using System.Globalization;
using System.Text;

namespace Eto.WinUI.Forms.Controls;

/// <summary>A range of text whose font should be written to RTF with a specific Win32 font name and bold.</summary>
readonly record struct RtfFontRun(int Start, int End, string Name, bool Bold);

/// <summary>
/// Rewrites the fonts in RTF written by RichEdit, which only writes the DirectWrite family of each font so faces such
/// as "Arial Black" or "Segoe UI Light" would be lost.
/// </summary>
static class RtfFontNames
{
	// groups that don't contain document text
	static readonly HashSet<string> s_destinations = new(StringComparer.Ordinal)
	{
		"fonttbl", "colortbl", "stylesheet", "info", "pict", "object", "listtable", "listoverridetable", "rsidtbl",
		"generator", "themedata", "colorschememapping", "latentstyles", "datastore", "xmlnstbl", "mmathPr"
	};

	// control words that each stand for one character of text
	static readonly HashSet<string> s_textWords = new(StringComparer.Ordinal)
	{
		"par", "line", "tab", "emdash", "endash", "bullet", "lquote", "rquote", "ldblquote", "rdblquote",
		"emspace", "enspace", "qmspace", "zwj", "zwnj", "ltrmark", "rtlmark", "cell", "row", "sect", "page"
	};

	sealed class FontEntry
	{
		public string Attributes = string.Empty;
		public string Name = string.Empty;
	}

	struct State
	{
		public int Font, EmittedFont, Uc;
		public bool Bold, EmittedBold, Skip;
	}

	/// <summary>Gives each run its font name and bold, returning the RTF unchanged when it can't be understood.</summary>
	public static string Rewrite(string rtf, IReadOnlyList<RtfFontRun> runs)
	{
		if (runs.Count == 0)
			return rtf;
		try
		{
			return new Rewriter(rtf, runs).Rewrite() ?? rtf;
		}
		catch (FormatException)
		{
			return rtf;
		}
	}

	sealed class Rewriter(string rtf, IReadOnlyList<RtfFontRun> runs)
	{
		readonly Dictionary<int, FontEntry> _fonts = new();
		readonly Dictionary<(int, string), int> _mapped = new();
		readonly StringBuilder _newFonts = new();
		readonly StringBuilder _body = new();
		int _nextFont;
		int _defaultFont;
		int _run;
		int _position;

		public string? Rewrite()
		{
			var tableStart = rtf.IndexOf(@"{\fonttbl", StringComparison.Ordinal);
			if (tableStart < 0)
				return null;
			var tableEnd = ParseFontTable(tableStart);
			if (tableEnd < 0 || _fonts.Count == 0)
				return null;
			_nextFont = _fonts.Keys.Max() + 1;

			var deff = rtf.IndexOf(@"\deff", 0, tableStart, StringComparison.Ordinal);
			if (deff >= 0)
				int.TryParse(ReadNumber(deff + 5, out _), NumberStyles.Integer, CultureInfo.InvariantCulture, out _defaultFont);

			ProcessBody(tableEnd + 1);
			if (_newFonts.Length == 0)
				return null;
			return rtf.Substring(0, tableEnd) + _newFonts + "}" + _body;
		}

		// reads entries like {\f1\fswiss\fcharset0 Arial;}, returning the index of the table's closing brace
		int ParseFontTable(int start)
		{
			var i = start + @"{\fonttbl".Length;
			while (i < rtf.Length)
			{
				var c = rtf[i];
				if (c == '}')
					return i;
				if (c != '{')
				{
					i++;
					continue;
				}
				var end = rtf.IndexOf('}', i);
				if (end < 0)
					return -1;
				var entry = rtf.Substring(i + 1, end - i - 1);
				if (entry.StartsWith(@"\f", StringComparison.Ordinal) && entry.Length > 2 && char.IsDigit(entry[2]))
				{
					var digits = 2;
					while (digits < entry.Length && char.IsDigit(entry[digits]))
						digits++;
					var index = int.Parse(entry.Substring(2, digits - 2), CultureInfo.InvariantCulture);
					var rest = entry.Substring(digits).TrimEnd(';');
					// the name follows the last control word and its delimiter
					var nameStart = 0;
					for (int j = 0; j < rest.Length; j++)
					{
						if (rest[j] == '\\')
						{
							j++;
							while (j < rest.Length && (char.IsLetterOrDigit(rest[j]) || rest[j] == '-'))
								j++;
							if (j < rest.Length && rest[j] == ' ')
								j++;
							nameStart = j;
							j--;
						}
						else if (rest[j] == '{')
							return -1;
					}
					_fonts[index] = new FontEntry { Attributes = rest.Substring(0, nameStart), Name = rest.Substring(nameStart).Trim() };
				}
				i = end + 1;
			}
			return -1;
		}

		string ReadNumber(int i, out int end)
		{
			end = i;
			if (end < rtf.Length && rtf[end] == '-')
				end++;
			while (end < rtf.Length && char.IsDigit(rtf[end]))
				end++;
			return rtf.Substring(i, end - i);
		}

		void ProcessBody(int i)
		{
			var stack = new Stack<State>();
			var state = new State { Font = _defaultFont, EmittedFont = _defaultFont, Uc = 1 };
			while (i < rtf.Length)
			{
				var c = rtf[i];
				if (c == '{')
				{
					stack.Push(state);
					if (!state.Skip)
						state.Skip = IsDestination(i + 1);
					_body.Append(c);
					i++;
				}
				else if (c == '}')
				{
					if (stack.Count > 0)
						state = stack.Pop();
					_body.Append(c);
					i++;
				}
				else if (c == '\\')
					i = ProcessControl(i, ref state);
				else
				{
					if (c != '\r' && c != '\n' && !state.Skip)
						Text(ref state);
					_body.Append(c);
					i++;
				}
			}
		}

		bool IsDestination(int i)
		{
			if (i + 1 >= rtf.Length || rtf[i] != '\\')
				return false;
			if (rtf[i + 1] == '*')
				return true;
			var end = i + 1;
			while (end < rtf.Length && char.IsLetter(rtf[end]))
				end++;
			return s_destinations.Contains(rtf.Substring(i + 1, end - i - 1));
		}

		int ProcessControl(int i, ref State state)
		{
			if (i + 1 >= rtf.Length)
				throw new FormatException();
			var next = rtf[i + 1];
			if (!char.IsLetter(next))
			{
				// control symbols
				var length = next == '\'' ? 4 : 2;
				if (i + length > rtf.Length)
					throw new FormatException();
				if (!state.Skip && (next is '\'' or '\\' or '{' or '}' or '~' or '_' or '-' or '\r' or '\n'))
					Text(ref state);
				_body.Append(rtf, i, length);
				return i + length;
			}

			var end = i + 1;
			while (end < rtf.Length && char.IsLetter(rtf[end]))
				end++;
			var word = rtf.Substring(i + 1, end - i - 1);
			var parameter = ReadNumber(end, out end);
			if (end < rtf.Length && rtf[end] == ' ')
				end++;

			if (state.Skip)
			{
				_body.Append(rtf, i, end - i);
				return end;
			}

			switch (word)
			{
				case "f" when parameter.Length > 0:
					// written again before the text it applies to, once it's known which font that text needs
					state.Font = int.Parse(parameter, CultureInfo.InvariantCulture);
					return end;
				case "b":
					state.Bold = parameter != "0";
					return end;
				case "plain":
					state.Font = state.EmittedFont = _defaultFont;
					state.Bold = state.EmittedBold = false;
					break;
				case "uc" when parameter.Length > 0:
					state.Uc = int.Parse(parameter, CultureInfo.InvariantCulture);
					break;
				case "u":
					Text(ref state);
					_body.Append(rtf, i, end - i);
					return SkipFallback(end, state.Uc);
				default:
					if (s_textWords.Contains(word))
						Text(ref state);
					break;
			}
			_body.Append(rtf, i, end - i);
			return end;
		}

		// copies the characters written after \u for readers that don't understand it
		int SkipFallback(int i, int count)
		{
			for (int n = 0; n < count && i < rtf.Length; n++)
			{
				var length = rtf[i] == '\\' && i + 1 < rtf.Length && rtf[i + 1] == '\'' ? 4 : rtf[i] is '\\' or '{' or '}' ? 0 : 1;
				if (length == 0)
					break;
				_body.Append(rtf, i, Math.Min(length, rtf.Length - i));
				i += length;
			}
			return i;
		}

		// called before each character of text, to switch to the font and bold it needs
		void Text(ref State state)
		{
			while (_run < runs.Count && runs[_run].End <= _position)
				_run++;
			var font = state.Font;
			var bold = state.Bold;
			if (_run < runs.Count && runs[_run].Start <= _position && _fonts.TryGetValue(font, out var entry)
				&& !string.Equals(entry.Name, runs[_run].Name, StringComparison.OrdinalIgnoreCase))
			{
				font = MapFont(font, entry, runs[_run].Name);
				bold = runs[_run].Bold;
			}
			if (font != state.EmittedFont)
			{
				_body.Append(@"\f").Append(font.ToString(CultureInfo.InvariantCulture)).Append(' ');
				state.EmittedFont = font;
			}
			if (bold != state.EmittedBold)
			{
				_body.Append(bold ? @"\b " : @"\b0 ");
				state.EmittedBold = bold;
			}
			_position++;
		}

		int MapFont(int font, FontEntry entry, string name)
		{
			if (_mapped.TryGetValue((font, name), out var mapped))
				return mapped;
			mapped = _nextFont++;
			_mapped[(font, name)] = mapped;
			_newFonts.Append(@"{\f").Append(mapped.ToString(CultureInfo.InvariantCulture)).Append(entry.Attributes.Length > 0 ? entry.Attributes : " ").Append(name).Append(";}");
			return mapped;
		}
	}
}
