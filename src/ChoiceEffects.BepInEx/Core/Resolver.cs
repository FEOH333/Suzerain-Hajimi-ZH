using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ChoiceEffects.Core;

public sealed class Resolver
{
	private readonly Dictionary<string, string[]> _condVars = new Dictionary<string, string[]>(StringComparer.Ordinal);

	private static readonly Regex IdentRe = new Regex("[A-Za-z_]\\w*(?:\\.\\w+)+");

	public Func<string, bool> ExternalEval;

	public EffectDataset Data { get; private set; }

	public VariableStore Vars { get; private set; }

	public Resolver(EffectDataset data, VariableStore vars)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		if (vars == null)
		{
			throw new ArgumentNullException("vars");
		}
		Data = data;
		Vars = vars;
	}

	public ResolvedChoice Resolve(string choiceId)
	{
		if (!Data.TryGet(choiceId, out var entry))
		{
			return null;
		}
		ResolvedChoice r = new ResolvedChoice
		{
			ChoiceId = NormalizeId(choiceId),
			Entry = entry
		};
		OverlaySource live = new OverlaySource(Vars, null);
		for (int i = 0; i < entry.Immediate.Length; i++)
		{
			if (Holds(entry.Immediate[i].Guards, live, r))
			{
				r.Immediate.Add(entry.Immediate[i]);
			}
			else
			{
				r.Hidden++;
			}
		}
		OverlaySource overlaySource = new OverlaySource(Vars, ToLua(entry.Flags));
		OverlaySource hypo = new OverlaySource(Vars, Invert(entry.Flags));
		for (int j = 0; j < entry.Unlock.Length; j++)
		{
			if (ItemHolds(entry.Unlock[j], overlaySource, isUnlock: true, r))
			{
				r.Unlock.Add(entry.Unlock[j]);
			}
			else
			{
				r.Hidden++;
			}
		}
		for (int k = 0; k < entry.Lock.Length; k++)
		{
			if (ItemHolds(entry.Lock[k], hypo, isUnlock: false, r))
			{
				r.Lock.Add(entry.Lock[k]);
			}
			else
			{
				r.Hidden++;
			}
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
		VoteItem[] vote = entry.Vote;
		foreach (VoteItem voteItem in vote)
		{
			if (!Holds(voteItem.Guards, overlaySource, r) || (Vars.TryGet(voteItem.Law, out var value) && value.Truthy == voteItem.V) || !Data.LawVotes.TryGetValue(voteItem.Law, out var value2))
			{
				continue;
			}
			foreach (KeyValuePair<string, int[]> item in value2)
			{
				int num = item.Value[0];
				int num2 = item.Value[1];
				int num3 = ((!voteItem.V) ? ((num > 0) ? (-num) : ((num2 > 0) ? num2 : 0)) : ((num > 0) ? num : ((num2 > 0) ? (-num2) : 0)));
				if (num3 != 0)
				{
					dictionary[item.Key] = (dictionary.TryGetValue(item.Key, out var value3) ? value3 : 0) + num3;
				}
			}
		}
		foreach (KeyValuePair<string, int> item2 in dictionary)
		{
			r.VoteFx.Add(new KeyValuePair<string, int>(Data.NameOf(item2.Key), item2.Value));
		}
		ImmediateEffect[] hidden = entry.Hidden;
		foreach (ImmediateEffect immediateEffect in hidden)
		{
			if (Holds(immediateEffect.Guards, live, r) && ExprHolds(immediateEffect.Expr, overlaySource, r))
			{
				r.HiddenItems.Add(immediateEffect);
			}
			else
			{
				r.Hidden++;
			}
		}
		hidden = entry.Chain;
		foreach (ImmediateEffect immediateEffect2 in hidden)
		{
			if (ExprHolds(immediateEffect2.Expr, overlaySource, r))
			{
				r.Chain.Add(immediateEffect2);
			}
			else
			{
				r.Hidden++;
			}
		}
		if (entry.Variants.Length > 1)
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			hidden = entry.Variants;
			for (int l = 0; l < hidden.Length; l++)
			{
				Guard[] guards = hidden[l].Guards;
				for (int m = 0; m < guards.Length; m++)
				{
					Guard guard = guards[m];
					hashSet.UnionWith(CondVariables(guard.CondId));
				}
			}
			OverlaySource fresh = new OverlaySource(Vars, DefaultOverlay(hashSet));
			foreach (IGrouping<string, ImmediateEffect> item3 in entry.Variants.GroupBy<ImmediateEffect, string>((ImmediateEffect v) => v.Var, StringComparer.Ordinal))
			{
				ImmediateEffect immediateEffect3 = item3.FirstOrDefault((ImmediateEffect v) => Holds(v.Guards, live, r));
				ImmediateEffect immediateEffect4 = null;
				immediateEffect4 = item3.FirstOrDefault((ImmediateEffect v) => Holds(v.Guards, fresh, r));
				if (immediateEffect3 != null && immediateEffect4 != null && (!(immediateEffect3.Op == immediateEffect4.Op) || !(immediateEffect3.Val == immediateEffect4.Val)))
				{
					r.VariantNotes.Add(new VariantNote
					{
						Var = immediateEffect3.Var,
						NowOp = immediateEffect3.Op,
						NowVal = immediateEffect3.Val,
						BaseOp = immediateEffect4.Op,
						BaseVal = immediateEffect4.Val,
						Src = (immediateEffect3.Src ?? new string[0])
					});
				}
			}
		}
		string[] unlockedBy = entry.UnlockedBy;
		foreach (string text in unlockedBy)
		{
			if (!Data.Choices.TryGetValue(text, out var value4))
			{
				continue;
			}
			foreach (KeyValuePair<string, bool> flag in value4.Flags)
			{
				if (Vars.TryGet(flag.Key, out var value5) && value5.Truthy == flag.Value)
				{
					r.UnlockedByLive.Add(text);
					break;
				}
			}
		}
		return r;
	}

	private string NormalizeId(string id)
	{
		return EffectDataset.NormalizeId(id);
	}

	public string[] CondVariables(string condId)
	{
		if (_condVars.TryGetValue(condId, out var value))
		{
			return value;
		}
		value = (Data.Conds.TryGetValue(condId, out var value2) ? (from Match m in IdentRe.Matches(value2)
			select m.Value).Distinct().ToArray() : new string[0]);
		_condVars[condId] = value;
		return value;
	}

	private IEnumerable<KeyValuePair<string, LuaValue>> DefaultOverlay(IEnumerable<string> names)
	{
		foreach (string name in names)
		{
			string value;
			yield return new KeyValuePair<string, LuaValue>(name, Data.Defaults.TryGetValue(name, out value) ? LuaValue.FromDefaultString(value) : LuaValue.Nil);
		}
	}

	private bool ItemHolds(GatedItem item, OverlaySource hypo, bool isUnlock, ResolvedChoice r)
	{
		if (item.Kind == "ent" && !string.IsNullOrEmpty(item.Expr))
		{
			hypo.Set(item.Flag, LuaValue.FromBool(isUnlock ? item.Set : (!item.Set)));
			return Truthy(item.Expr, hypo, r);
		}
		return Holds(item.Guards, hypo, r);
	}

	private bool Holds(Guard[] guards, IVariableSource src, ResolvedChoice r)
	{
		for (int i = 0; i < guards.Length; i++)
		{
			if (!Data.Conds.TryGetValue(guards[i].CondId, out var value))
			{
				return false;
			}
			if (Truthy(value, src, r) != guards[i].Pol)
			{
				return false;
			}
		}
		return true;
	}

	private bool Truthy(string expr, IVariableSource src, ResolvedChoice r)
	{
		if (LuaExpr.TryEvaluate(expr, src, out var value, out var _))
		{
			return value.Truthy;
		}
		if (ExternalEval != null)
		{
			try
			{
				return ExternalEval(expr);
			}
			catch (Exception)
			{
				r.GuardErrors++;
				return false;
			}
		}
		r.GuardErrors++;
		return false;
	}

	private static IEnumerable<KeyValuePair<string, LuaValue>> ToLua(Dictionary<string, bool> flags)
	{
		foreach (KeyValuePair<string, bool> flag in flags)
		{
			yield return new KeyValuePair<string, LuaValue>(flag.Key, LuaValue.FromBool(flag.Value));
		}
	}

	private static IEnumerable<KeyValuePair<string, LuaValue>> Invert(Dictionary<string, bool> flags)
	{
		foreach (KeyValuePair<string, bool> flag in flags)
		{
			yield return new KeyValuePair<string, LuaValue>(flag.Key, LuaValue.FromBool(!flag.Value));
		}
	}

	private bool ExprHolds(string expr, IVariableSource src, ResolvedChoice r)
	{
		if (string.IsNullOrEmpty(expr))
		{
			return true;
		}
		return Truthy(expr, src, r);
	}

	public List<RuleItem> Visible(RulePack pack)
	{
		List<RuleItem> list = new List<RuleItem>();
		if (pack == null)
		{
			return list;
		}
		OverlaySource vars = new OverlaySource(Vars, pack.SetFlags.Select((string f) => new KeyValuePair<string, LuaValue>(f, LuaValue.True)));
		new ResolvedChoice();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (RuleItem item2 in pack.Items)
		{
			if (string.IsNullOrEmpty(item2.Expr) || (LuaExpr.TryEvaluate(item2.Expr, vars, out var value, out var _) && value.Truthy))
			{
				string item = item2.Var + "\u0001" + EffectFormatter.Amount(item2.Op, item2.Val);
				if (hashSet.Add(item))
				{
					list.Add(item2);
				}
			}
		}
		return list;
	}
}
