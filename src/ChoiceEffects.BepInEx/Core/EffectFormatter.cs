using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ChoiceEffects.Core;

public static class EffectFormatter
{
	public const string Minus = "-";

	private static readonly Regex TurnRe = new Regex("Turn\\s*_?0*(\\d+)", RegexOptions.IgnoreCase);

	public static string SceneLabel(string scene)
	{
		if (string.IsNullOrEmpty(scene))
		{
			return null;
		}
		Match match = TurnRe.Match(scene);
		if (!match.Success)
		{
			return null;
		}
		return "第" + int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) + "回合";
	}

	public static string Number(double n)
	{
		return n.ToString("0.##", CultureInfo.InvariantCulture);
	}

	public static string Clean(string s, int max)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder(s.Length);
		bool flag = false;
		string text = s.Trim();
		foreach (char c in text)
		{
			if (char.IsWhiteSpace(c))
			{
				flag = stringBuilder.Length > 0;
				continue;
			}
			if (flag)
			{
				stringBuilder.Append(' ');
			}
			flag = false;
			stringBuilder.Append(c);
		}
		if (stringBuilder.Length > max)
		{
			return stringBuilder.ToString(0, max - 1) + "…";
		}
		return stringBuilder.ToString();
	}

	public static EffectSign SignForDelta(double delta, int polarity)
	{
		if (polarity == 0)
		{
			return EffectSign.Neutral;
		}
		double effective = delta * polarity;
		if (effective > 0.0) return EffectSign.Positive;
		if (effective < 0.0) return EffectSign.Negative;
		return EffectSign.None;
	}

	public static EffectSign SignForSet(double targetVal, string var, EffectDataset data)
	{
		int pol = data.PolarityOf(var);
		if (pol == 0)
		{
			return EffectSign.Neutral;
		}
		if (pol < 0)
		{
			if (targetVal <= 0.0) return EffectSign.Positive;
			return EffectSign.Negative;
		}
		// pol > 0
		if (targetVal > 0.0) return EffectSign.Positive;
		if (targetVal < 0.0) return EffectSign.Negative;
		// targetVal == 0: check default sign (e.g. clearing a -2 pipeline cost = good, zeroing a +2 trade surplus = bad)
		if (var != null && data.Defaults.TryGetValue(var, out string defStr) && double.TryParse(defStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double defVal))
		{
			if (defVal < 0.0) return EffectSign.Positive;
			if (defVal > 0.0) return EffectSign.Negative;
		}
		return EffectSign.None;
	}

	public static EffectLine Effect(string op, string val, string var, EffectDataset data, bool withVar = true)
	{
		string text = data.NameOf(var);
		int pol = data.PolarityOf(var);
		if (!double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			string prettyVal = FormatSymbolicValue(val, data);
			return new EffectLine(text + " = " + prettyVal, pol == 0 ? EffectSign.Neutral : EffectSign.None);
		}
		if (op == "=")
		{
			EffectSign setSign = SignForSet(result, var, data);
			if (result == 0.0 && pol < 0)
			{
				return new EffectLine(text + " 清零", setSign);
			}
			return new EffectLine(text + " 设为 " + Number(result), setSign);
		}
		if (op == "-=")
		{
			result = 0.0 - result;
		}
		EffectSign sign = SignForDelta(result, pol);
		string prefix = (result > 0.0) ? "+" : ((result < 0.0) ? "-" : "");
		return new EffectLine(prefix + Number(Math.Abs(result)) + " " + text, sign);
	}

	private static string FormatSymbolicValue(string val, EffectDataset data)
	{
		if (string.IsNullOrEmpty(val)) return "?";
		string trimmed = val.Trim();
		if (string.Equals(trimmed, "true", StringComparison.OrdinalIgnoreCase)) return "是";
		if (string.Equals(trimmed, "false", StringComparison.OrdinalIgnoreCase)) return "否";
		if (trimmed.Contains("Army_Unit_") && trimmed.EndsWith("_Total", StringComparison.Ordinal))
		{
			return "全部兵力";
		}
		if (data != null && data.VarNames.TryGetValue(trimmed, out string mapped) && !string.IsNullOrEmpty(mapped))
		{
			return mapped;
		}
		return trimmed;
	}

	public static string Amount(string op, string val)
	{
		if (!double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			if (string.Equals(val, "true", StringComparison.OrdinalIgnoreCase)) return "=是";
			if (string.Equals(val, "false", StringComparison.OrdinalIgnoreCase)) return "=否";
			if (val != null && val.Contains("Army_Unit_") && val.EndsWith("_Total", StringComparison.Ordinal)) return "=全部兵力";
			return op + " " + val;
		}
		if (op == "-=")
		{
			result = 0.0 - result;
		}
		if (op == "=")
		{
			return "=" + Number(result);
		}
		return ((result > 0.0) ? "+" : ((result < 0.0) ? "-" : "")) + Number(Math.Abs(result));
	}

	public static EffectSign SignOfAmount(string op, string val, string var, EffectDataset data)
	{
		if (!double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return data.PolarityOf(var) == 0 ? EffectSign.Neutral : EffectSign.None;
		}
		if (op == "=")
		{
			return SignForSet(result, var, data);
		}
		if (op == "-=")
		{
			result = 0.0 - result;
		}
		return SignForDelta(result, data.PolarityOf(var));
	}

	public static EffectLine Item(GatedItem item, EffectDataset data)
	{
		string kind = item.Kind;
		if (!(kind == "opt"))
		{
			if (kind == "eff")
			{
				EffectLine effectLine = Effect(item.Op, item.Val, item.Var, data);
				string text = SceneLabel(item.Scene);
				return new EffectLine(effectLine.Text + ((text != null) ? ("（" + text + "）") : ""), effectLine.Sign);
			}
			string text2 = (string.IsNullOrEmpty(item.Type) ? "" : item.Type) + "「" + Clean(item.Text, 50) + "」";
			if (!string.IsNullOrEmpty(item.Where))
			{
				text2 = text2 + "（" + item.Where + "）";
			}
			return new EffectLine(text2, EffectSign.None);
		}
		string text3 = Clean(item.Text, 60);
		string text4 = ((text3.StartsWith("“") || text3.StartsWith("\"") || text3.StartsWith("「")) ? text3 : ("“" + text3 + "”"));
		string text5 = SceneLabel(item.Scene);
		if (text5 != null)
		{
			text4 = text4 + "（" + text5 + "）";
		}
		return new EffectLine(text4, EffectSign.None);
	}
}
