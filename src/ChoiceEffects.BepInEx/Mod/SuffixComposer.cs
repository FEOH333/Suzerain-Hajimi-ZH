using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ChoiceEffects.Core;

namespace ChoiceEffects.Mod;

internal static class SuffixComposer
{
	private const string PosColor = "#6fcf6f";

	private const string NegColor = "#ef7a7a";

	private const string NeutralColor = "#d8bd7c";

	private const string InfoColor = "#9fb7c9";

	private const string EndColor = "#d9a0e6";

	private const string NoteColor = "#c9b38a";

	private const string MutedColor = "#9aa5ad";

	private static readonly Regex RichTagRe = new Regex("<[^>]+>", RegexOptions.Compiled);

	internal static string PlainSnippet(string s, int max)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		string stripped = (s.IndexOf('<') >= 0) ? RichTagRe.Replace(s, "") : s;
		return Escape(EffectFormatter.Clean(stripped, max));
	}

	internal static string FromRuleItems(IEnumerable<RuleItem> items, EffectDataset data, SuffixOptions o, int max)
	{
		List<string> list = new List<string>();
		int num = 0;
		int total = 0;
		foreach (RuleItem item in items)
		{
			total++;
			if (num >= max)
			{
				continue;
			}
			EffectLine effectLine = EffectFormatter.Effect(item.Op, item.Val, item.Var, data);
			list.Add(Color("[" + Escape(effectLine.Text) + "]", SignColorOf(effectLine.Sign), o));
			num++;
		}
		if (list.Count == 0)
		{
			return null;
		}
		if (total > max)
		{
			list.Add(Color("…(+" + (total - max) + ")", MutedColor, o));
		}
		return string.Join(" ", list);
	}

	public static string Compose(ResolvedChoice r, EffectDataset data, SuffixOptions o, out int shown)
	{
		shown = 0;
		if (r == null || o == null)
		{
			return null;
		}
		StringBuilder sb = new StringBuilder();
		if (o.ShowImmediate)
		{
			List<string> immList = new List<string>();
			foreach (ImmediateEffect item in r.Immediate)
			{
				EffectLine effectLine = EffectFormatter.Effect(item.Op, item.Val, item.Var, data);
				immList.Add(Color("[" + Escape(effectLine.Text) + "]", SignColorOf(effectLine.Sign), o));
				shown++;
			}
			if (immList.Count > 0)
			{
				sb.Append(' ').Append(string.Join(" ", immList));
			}
		}

		List<string> summaryLines = BuildSummaryLines(r, data, o, ref shown);
		foreach (string line in summaryLines)
		{
			sb.Append('\n').Append(line);
		}

		if (o.ShowNotes)
		{
			string notes = Notes(r, data, o);
			if (notes != null)
			{
				sb.Append('\n').Append(Color(notes, NoteColor, o));
			}
		}

		if (sb.Length == 0)
		{
			return null;
		}
		string body = sb.ToString();
		if (!o.UseColor)
		{
			return body;
		}
		return $"<size={ChoiceEffectsPlugin.FontSizePercent()}%>" + body + "</size>";
	}

	private static List<string> BuildSummaryLines(ResolvedChoice r, EffectDataset data, SuffixOptions o, ref int shown)
	{
		List<string> lines = new List<string>();
		bool detail = o.DetailMode;
		int maxGated = detail ? Math.Max(o.MaxGated, 5) : Math.Min(o.MaxGated, 2);

		List<GatedItem> activeGated = new List<GatedItem>();
		if (o.ShowUnlock) activeGated.AddRange(r.Unlock);
		if (o.ShowLock) activeGated.AddRange(r.Lock);

		List<string> statClauses = new List<string>();
		List<string> storyClauses = new List<string>();

		// 1. Subsequent stat changes (eff, non-ending), with polarity-aware coloring!
		Dictionary<string, Dictionary<string, GatedItem[]>> eff = new Dictionary<string, Dictionary<string, GatedItem[]>>(StringComparer.Ordinal);
		void CollectEff(List<GatedItem> list, int side)
		{
			foreach (GatedItem g in list)
			{
				if (g.Kind != "eff" || g.End) continue;
				string sceneKey = data.SceneRef(g.Scene);
				if (!eff.TryGetValue(sceneKey, out var byVar))
				{
					byVar = (eff[sceneKey] = new Dictionary<string, GatedItem[]>(StringComparer.Ordinal));
				}
				if (!byVar.TryGetValue(g.Var, out var pair))
				{
					pair = (byVar[g.Var] = new GatedItem[2]);
				}
				pair[side] = g;
			}
		}
		if (o.ShowUnlock) CollectEff(r.Unlock, 0);
		if (o.ShowLock) CollectEff(r.Lock, 1);

		foreach (var sceneKv in eff)
		{
			List<string> varParts = new List<string>();
			foreach (var varKv in sceneKv.Value)
			{
				string vname = Escape(data.NameOf(varKv.Key));
				GatedItem uItem = varKv.Value[0];
				GatedItem lItem = varKv.Value[1];
				if (uItem != null && lItem != null)
				{
					string uAmt = EffectFormatter.Amount(uItem.Op, uItem.Val);
					string lAmt = EffectFormatter.Amount(lItem.Op, lItem.Val);
					if (uAmt == lAmt)
					{
						EffectSign sg = EffectFormatter.SignOfAmount(uItem.Op, uItem.Val, varKv.Key, data);
						varParts.Add(Color(vname + " " + Escape(uAmt), SignColorOf(sg), o));
					}
					else
					{
						double nU = Parse(uItem.Op, uItem.Val);
						double nL = Parse(lItem.Op, lItem.Val);
						EffectSign diffSign = EffectFormatter.SignForDelta(nU - nL, data.PolarityOf(varKv.Key));
						varParts.Add(Color(vname + " " + Escape(lAmt) + " → " + Escape(uAmt), SignColorOf(diffSign), o));
					}
				}
				else if (uItem != null)
				{
					string uAmt = EffectFormatter.Amount(uItem.Op, uItem.Val);
					EffectSign sg = EffectFormatter.SignOfAmount(uItem.Op, uItem.Val, varKv.Key, data);
					varParts.Add(Color("选后" + vname + " " + Escape(uAmt), SignColorOf(sg), o));
				}
				else if (lItem != null)
				{
					string lAmt = EffectFormatter.Amount(lItem.Op, lItem.Val);
					EffectSign sg = EffectFormatter.SignOfAmount(lItem.Op, lItem.Val, varKv.Key, data);
					varParts.Add(Color("不选" + vname + " " + Escape(lAmt), SignColorOf(sg), o));
				}
			}
			if (varParts.Count > 0)
			{
				statClauses.Add(Color(Escape(sceneKv.Key) + "：", InfoColor, o) + string.Join("、", varParts));
				shown += varParts.Count;
			}
		}

		// 2. Hidden + Chain variables — individually polarity-colored!
		List<string> hiddenParts = new List<string>();
		HashSet<string> seenHidden = new HashSet<string>(StringComparer.Ordinal);
		foreach (ImmediateEffect item in r.HiddenItems.Concat(r.Chain))
		{
			string dedupKey = item.Var + "|" + item.Op + "|" + item.Val;
			if (!seenHidden.Add(dedupKey)) continue;
			EffectLine el = EffectFormatter.Effect(item.Op, item.Val, item.Var, data);
			hiddenParts.Add(Color(Escape(el.Text), SignColorOf(el.Sign), o));
		}
		if (hiddenParts.Count > 0)
		{
			int hidCap = detail ? 12 : 4;
			statClauses.Add(Color("隐藏数值：", InfoColor, o) + Join(hiddenParts, hidCap, "、", o));
			shown += Math.Min(hiddenParts.Count, hidCap);
		}

		// 3. Constitutional / Assembly Vote Effects — individually colored!
		if (r.VoteFx.Count > 0)
		{
			List<string> voteParts = new List<string>();
			foreach (KeyValuePair<string, int> v in r.VoteFx)
			{
				string amt = (v.Value > 0) ? ("+" + v.Value) : ("-" + Math.Abs(v.Value));
				string col = (v.Value > 0) ? PosColor : NegColor;
				voteParts.Add(Color(Escape(v.Key) + " " + amt, col, o));
			}
			statClauses.Add(Color("表决影响：", InfoColor, o) + string.Join("、", voteParts));
			shown += voteParts.Count;
		}

		// 4. Unlocked / Locked entities (decisions, decrees, events, bills, etc.)
		int entMaxChars = detail ? 40 : 24;
		HashSet<string> seenEnt = new HashSet<string>(StringComparer.Ordinal);
		foreach (GatedItem g in activeGated)
		{
			if (g.Kind != "ent") continue;
			bool isUnlock = r.Unlock.Contains(g);
			string key = (isUnlock ? "U|" : "L|") + g.Type + "|" + g.Text;
			if (!seenEnt.Add(key)) continue;
			string prefix = isUnlock ? Color("解锁：", PosColor, o) : Color("关闭：", NegColor, o);
			string label = (string.IsNullOrEmpty(g.Type) ? "" : Escape(g.Type)) + "「" + PlainSnippet(g.Text, entMaxChars) + "」";
			storyClauses.Add(prefix + Color(label, InfoColor, o));
			shown++;
		}

		// 5. Ending / Epilogue impacts (end == true — previously silently dropped!)
		if (o.ShowEndings)
		{
			List<string> endParts = new List<string>();
			HashSet<string> seenEnd = new HashSet<string>(StringComparer.Ordinal);
			void CollectEnd(List<GatedItem> list, bool isUnlock)
			{
				foreach (GatedItem g in list)
				{
					if (!g.End) continue;
					string side = isUnlock ? "选后" : "不选";
					if (g.Kind == "eff")
					{
						EffectLine el = EffectFormatter.Effect(g.Op, g.Val, g.Var, data);
						string k = side + "|eff|" + el.Text;
						if (seenEnd.Add(k))
						{
							endParts.Add(Color(side + Escape(el.Text), SignColorOf(el.Sign), o));
						}
					}
					else
					{
						string sc = Escape(data.SceneRef(g.Scene));
						string snip = PlainSnippet(g.Text, detail ? 22 : 14);
						string label = string.IsNullOrEmpty(snip) ? (side + sc) : (side + sc + "「" + snip + "」");
						string k = side + "|opt|" + sc + "|" + snip;
						if (seenEnd.Add(k))
						{
							endParts.Add(Color(label, EndColor, o));
						}
					}
				}
			}
			if (o.ShowUnlock) CollectEnd(r.Unlock, true);
			if (o.ShowLock) CollectEnd(r.Lock, false);

			if (endParts.Count > 0)
			{
				int endCap = detail ? 5 : 2;
				storyClauses.Add(Color("结局影响：", EndColor, o) + Join(endParts, endCap, "、", o));
				shown += Math.Min(endParts.Count, endCap);
			}
		}

		// 6. Dialogue branch differences (opt, non-ending) — clearly separated into 选后触发 vs 不选触发!
		List<string> CollectOptSide(List<GatedItem> list)
		{
			List<string> res = new List<string>();
			Dictionary<string, string> firstSnippetByScene = new Dictionary<string, string>(StringComparer.Ordinal);
			List<string> sceneOrder = new List<string>();
			foreach (GatedItem g in list)
			{
				if (g.Kind != "opt" || g.End) continue;
				string sc = data.SceneRef(g.Scene);
				if (!firstSnippetByScene.ContainsKey(sc))
				{
					sceneOrder.Add(sc);
					firstSnippetByScene[sc] = PlainSnippet(g.Text, 18);
				}
			}
			bool showSnip = detail && sceneOrder.Count <= 2;
			foreach (string sc in sceneOrder)
			{
				string snip = firstSnippetByScene[sc];
				if (showSnip && !string.IsNullOrEmpty(snip))
				{
					string unq = snip.Trim('"', '“', '”', '「', '」');
					res.Add(Escape(sc) + (string.IsNullOrEmpty(unq) ? "" : ("（“" + unq + "”）")));
				}
				else
				{
					res.Add(Escape(sc));
				}
			}
			return res;
		}

		List<string> unlockOpts = o.ShowUnlock ? CollectOptSide(r.Unlock) : new List<string>();
		List<string> lockOpts = o.ShowLock ? CollectOptSide(r.Lock) : new List<string>();
		if (unlockOpts.Count > 0)
		{
			storyClauses.Add(Color("选后触发对话：" + Join(unlockOpts, maxGated, "、", o), InfoColor, o));
			shown += Math.Min(unlockOpts.Count, maxGated);
		}
		if (lockOpts.Count > 0)
		{
			storyClauses.Add(Color("不选触发对话：" + Join(lockOpts, maxGated, "、", o), InfoColor, o));
			shown += Math.Min(lockOpts.Count, maxGated);
		}

		// 7. Conditional hidden branch count hint (DetailMode only, so player knows prior choices gate extra branches)
		if (detail && o.ShowHiddenCount && r.Hidden > 0 && (statClauses.Count > 0 || storyClauses.Count > 0 || r.Immediate.Count > 0))
		{
			storyClauses.Add(Color($"（另有 {r.Hidden} 项条件分支当前未满足）", MutedColor, o));
		}

		// Format cleanly: in DetailMode show all stat clauses on one line and story/ending clauses on next line (zero truncation!);
		// in CompactMode merge into 1 concise line.
		if (detail)
		{
			if (statClauses.Count > 0)
			{
				lines.Add(string.Join("；", statClauses));
			}
			if (storyClauses.Count > 0)
			{
				lines.Add(string.Join("；", storyClauses));
			}
		}
		else
		{
			List<string> all = new List<string>(statClauses.Count + storyClauses.Count);
			all.AddRange(statClauses);
			all.AddRange(storyClauses);
			if (all.Count > 0)
			{
				lines.Add(Join(all, Math.Max(2, maxGated + 1), "；", o));
			}
		}

		return lines;
	}

	private static string Join(List<string> items, int max, string sep, SuffixOptions o = null)
	{
		if (items.Count <= max)
		{
			return string.Join(sep, items);
		}
		string tail = "…(+" + (items.Count - max) + ")";
		return string.Join(sep, items.GetRange(0, max)) + sep + (o != null ? Color(tail, MutedColor, o) : tail);
	}

	private static string Notes(ResolvedChoice r, EffectDataset data, SuffixOptions o)
	{
		List<string> list = new List<string>();
		if (r.UnlockedByLive.Count > 0)
		{
			List<string> srcs = Sources(r.UnlockedByLive, data);
			if (srcs.Count > 0)
			{
				int cap = o.DetailMode ? 3 : 2;
				list.Add("因" + Join(srcs, cap, "、") + ((srcs.Count > cap) ? "等原因" : "") + "可选择此选项");
			}
		}
		foreach (VariantNote vn in r.VariantNotes)
		{
			List<string> srcs = Sources(vn.Src, data);
			string why = (srcs.Count > 0) ? ("因" + Join(srcs, 1, "、") + ((srcs.Count > 1) ? "等，" : "，")) : "";
			double nBase = Parse(vn.BaseOp, vn.BaseVal);
			double nNow = Parse(vn.NowOp, vn.NowVal);
			int pol = data.PolarityOf(vn.Var);
			double effDelta = (nNow - nBase) * pol;
			string judge = (pol == 0 || effDelta == 0.0) ? "" : ((effDelta > 0.0) ? "（变好）" : "（变坏）");
			list.Add(why + Escape(data.NameOf(vn.Var)) + " 由 " + Escape(EffectFormatter.Amount(vn.BaseOp, vn.BaseVal)) + " 变为 " + Escape(EffectFormatter.Amount(vn.NowOp, vn.NowVal)) + judge);
		}
		return (list.Count != 0) ? string.Join("；", list) : null;
	}

	private static List<string> Sources(IEnumerable<string> ids, EffectDataset data)
	{
		List<string> list = new List<string>();
		foreach (string id in ids)
		{
			if (data.Choices.TryGetValue(id, out var value))
			{
				list.Add("「" + PlainSnippet(value.Menu, 24) + "」");
			}
		}
		return list;
	}

	private static double Parse(string op, string val)
	{
		if (!double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return 0.0;
		}
		return (op == "-=") ? (0.0 - result) : result;
	}

	internal static string FromInstruction(string code, EffectDataset data, SuffixOptions o, string label = null)
	{
		if (string.IsNullOrEmpty(code))
		{
			return null;
		}
		List<string> list = new List<string>();
		foreach (RawEffect item in InstructionParser.Parse(code))
		{
			if (item.Var != null && data.VarNames.ContainsKey(item.Var))
			{
				EffectLine effectLine = EffectFormatter.Effect(item.Op, item.Val, item.Var, data);
				if (effectLine.Sign != EffectSign.None || item.Op == "=")
				{
					list.Add(Color("[" + Escape(effectLine.Text) + "]", SignColorOf(effectLine.Sign), o));
				}
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		string text = string.Join(" ", list);
		if (label != null)
		{
			text = Color(label + " ", "#b9b9b9", o) + text;
		}
		return text;
	}

	internal static string SignColorOf(EffectSign sign)
	{
		return sign switch
		{
			EffectSign.Positive => PosColor,
			EffectSign.Negative => NegColor,
			EffectSign.Neutral => NeutralColor,
			_ => "#b9b9b9",
		};
	}

	internal static string Color(string text, string color, SuffixOptions o)
	{
		if (!o.UseColor)
		{
			return text;
		}
		return "<color=" + color + ">" + text + "</color>";
	}

	public static string Escape(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		if (s.IndexOf('<') < 0 && s.IndexOf('>') < 0 && s.IndexOf('&') < 0)
		{
			return s;
		}
		return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
	}
}
