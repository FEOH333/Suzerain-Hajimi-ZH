using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ChoiceEffects.Core;

public static class InstructionParser
{
	private static readonly Regex AssignRe = new Regex("^\\s*([A-Za-z_]\\w*(?:\\.[A-Za-z_]\\w*)*)\\s*(\\+=|-=|\\*=|/=|=(?!=))\\s*(.+?)\\s*$", RegexOptions.Compiled);

	private static readonly Regex NumberRe = new Regex("^[+-]?\\d+(?:\\.\\d+)?$", RegexOptions.Compiled);

	public static List<string> Statements(string code)
	{
		List<string> list = new List<string>();
		if (string.IsNullOrEmpty(code))
		{
			return list;
		}
		int start = 0;
		bool flag = false;
		for (int i = 0; i < code.Length; i++)
		{
			char c = code[i];
			if (c == '"')
			{
				flag = !flag;
			}
			else if (!flag && (c == ';' || c == '\n' || c == '\r'))
			{
				Add(list, code, start, i);
				start = i + 1;
			}
		}
		Add(list, code, start, code.Length);
		return list;
	}

	private static void Add(List<string> list, string code, int start, int end)
	{
		if (end > start)
		{
			string text = code.Substring(start, end - start).Trim();
			if (text.Length > 0)
			{
				list.Add(text);
			}
		}
	}

	public static List<RawEffect> Parse(string code)
	{
		List<RawEffect> list = new List<RawEffect>();
		foreach (string item in Statements(code))
		{
			if (item.StartsWith("--"))
			{
				continue;
			}
			Match match = AssignRe.Match(item);
			if (!match.Success)
			{
				continue;
			}
			string text = match.Groups[3].Value;
			if (!text.StartsWith("--"))
			{
				int num = text.IndexOf("--", StringComparison.Ordinal);
				if (num >= 0)
				{
					text = text.Substring(0, num).Trim();
				}
				string text2 = text.ToLowerInvariant();
				if (text2 == "true" || text2 == "false" || NumberRe.IsMatch(text))
				{
					list.Add(new RawEffect(match.Groups[1].Value, match.Groups[2].Value, text));
				}
			}
		}
		return list;
	}
}
