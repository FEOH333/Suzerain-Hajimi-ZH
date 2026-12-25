using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace ChoiceEffects.Core;

public sealed class RuleTables
{
	public Dictionary<string, List<RuleItem>> Flags = new Dictionary<string, List<RuleItem>>(StringComparer.Ordinal);

	public Dictionary<string, List<RuleItem>> Ci = new Dictionary<string, List<RuleItem>>(StringComparer.Ordinal);

	public Dictionary<string, DecreeRule> Decrees = new Dictionary<string, DecreeRule>(StringComparer.Ordinal);

	public Dictionary<string, BillRule> Bills = new Dictionary<string, BillRule>(StringComparer.Ordinal);

	public Dictionary<string, RulePack> Panel = new Dictionary<string, RulePack>(StringComparer.Ordinal);

	public static RuleTables Read(JObject root)
	{
		RuleTables ruleTables = new RuleTables();
		ruleTables.ReadItemLists(root["flags"] as JObject, ruleTables.Flags);
		ruleTables.ReadItemLists(root["ci"] as JObject, ruleTables.Ci);
		if (root["decrees"] is JObject jObject)
		{
			foreach (JProperty item in jObject.Properties())
			{
				JObject jObject2 = (JObject)item.Value;
				ruleTables.Decrees[item.Name] = new DecreeRule
				{
					Title = (((string?)jObject2["title"]) ?? item.Name),
					Pack = ReadPack(jObject2)
				};
			}
		}
		if (root["bills"] is JObject jObject3)
		{
			foreach (JProperty item2 in jObject3.Properties())
			{
				JObject jObject4 = (JObject)item2.Value;
				ruleTables.Bills[item2.Name] = new BillRule
				{
					Title = (((string?)jObject4["title"]) ?? item2.Name),
					Sign = ReadPack((JObject)jObject4["sign"]),
					Veto = ReadPack((JObject)jObject4["veto"])
				};
			}
		}
		if (root["panel"] is JObject jObject5)
		{
			foreach (JProperty item3 in jObject5.Properties())
			{
				ruleTables.Panel[item3.Name] = ReadPack((JObject)item3.Value);
			}
		}
		return ruleTables;
	}

	private void ReadItemLists(JObject o, Dictionary<string, List<RuleItem>> into)
	{
		if (o == null)
		{
			return;
		}
		foreach (JProperty item in o.Properties())
		{
			List<RuleItem> list = new List<RuleItem>();
			foreach (JToken item2 in (JArray)item.Value)
			{
				list.Add(ReadItem((JObject)item2));
			}
			if (list.Count > 0)
			{
				into[item.Name] = list;
			}
		}
	}

	public static RulePack ReadPack(JObject o)
	{
		RulePack rulePack = new RulePack();
		if (o == null)
		{
			return rulePack;
		}
		JToken jToken = o["items"];
		if (jToken != null)
		{
			foreach (JToken item in (IEnumerable<JToken>)jToken)
			{
				rulePack.Items.Add(ReadItem((JObject)item));
			}
		}
		JToken jToken2 = o["setflags"];
		if (jToken2 != null && jToken2.HasValues)
		{
			rulePack.SetFlags = jToken2.Select((JToken t) => (string?)t).ToArray();
		}
		return rulePack;
	}

	public static RuleItem ReadItem(JObject o)
	{
		return new RuleItem
		{
			Var = (string?)o["var"],
			Op = (string?)o["op"],
			Val = (string?)o["val"],
			Expr = (((string?)o["expr"]) ?? "")
		};
	}
}
