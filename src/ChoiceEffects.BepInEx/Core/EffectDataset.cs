using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace ChoiceEffects.Core;

public sealed class EffectDataset
{
	public int Format;

	public int DbVersion;

	public Dictionary<string, string> VarNames = new Dictionary<string, string>(StringComparer.Ordinal);

	public Dictionary<string, int> VarPolarity = new Dictionary<string, int>(StringComparer.Ordinal);

	public Dictionary<string, string> Defaults = new Dictionary<string, string>(StringComparer.Ordinal);

	public Dictionary<string, string> Conds = new Dictionary<string, string>(StringComparer.Ordinal);

	public Dictionary<string, SceneInfo> Scenes = new Dictionary<string, SceneInfo>(StringComparer.Ordinal);

	public Dictionary<string, Dictionary<string, int[]>> LawVotes = new Dictionary<string, Dictionary<string, int[]>>(StringComparer.Ordinal);

	public RuleTables Rules = new RuleTables();

	public Dictionary<string, ChoiceEntry> Choices = new Dictionary<string, ChoiceEntry>(StringComparer.Ordinal);

	public const int SupportedFormat = 7;

	public static string NormalizeId(string id)
	{
		if (string.IsNullOrEmpty(id))
		{
			return null;
		}
		string text = id.Trim();
		if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
		{
			string text2 = text.Substring(2).ToUpperInvariant();
			if (text2.Length > 16)
			{
				text2 = text2.TrimStart('0');
			}
			if (text2.Length < 16)
			{
				text2 = text2.PadLeft(16, '0');
			}
			return "0x" + text2;
		}
		if (ulong.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return "0x" + result.ToString("X16");
		}
		return text.ToUpperInvariant();
	}

	public static string IdOf(ulong id)
	{
		return "0x" + id.ToString("X16");
	}

	public bool TryGet(string choiceId, out ChoiceEntry entry)
	{
		entry = null;
		string text = NormalizeId(choiceId);
		if (text != null)
		{
			return Choices.TryGetValue(text, out entry);
		}
		return false;
	}

	public string NameOf(string var)
	{
		if (var != null && VarNames.TryGetValue(var, out var value) && !string.IsNullOrEmpty(value))
		{
			return value;
		}
		if (string.IsNullOrEmpty(var))
		{
			return "?";
		}
		int num = var.LastIndexOf('.');
		return var.Substring(num + 1).Replace('_', ' ');
	}

	/// <summary>
	/// Returns semantic polarity of a variable:
	///  +1 = higher is better (green on increase, red on decrease)
	///  -1 = higher is worse (red on increase, green on decrease — e.g. Stress, Father_Debt, Unrest, Risk, Suspicion)
	///   0 = neutral / ideological / bias / directional counter (soft gold, never misleading green/red)
	/// </summary>
	public int PolarityOf(string var)
	{
		if (!string.IsNullOrEmpty(var) && VarPolarity.TryGetValue(var, out int pol))
		{
			return pol;
		}
		return 1;
	}

	public string SceneRef(string displayName)
	{
		if (!string.IsNullOrEmpty(displayName) && Scenes.TryGetValue(displayName, out var value) && !string.IsNullOrEmpty(value.Name))
		{
			return ((value.Turn > 0) ? ("第" + value.Turn + "幕") : "") + "「" + value.Name + "」";
		}
		if (string.IsNullOrWhiteSpace(displayName))
		{
			return "后续剧情";
		}
		return "「" + displayName + "」";
	}

	public static EffectDataset Load(string path)
	{
		JObject jObject = JObject.Parse(File.ReadAllText(path));
		EffectDataset effectDataset = new EffectDataset();
		effectDataset.Format = (int)jObject["format"];
		effectDataset.DbVersion = (int)jObject["db_version"];
		if (effectDataset.Format != 7)
		{
			throw new InvalidDataException("choice_effects.json format " + effectDataset.Format + " is not supported (expected " + 7 + "); re-run tools/build_dataset.py");
		}
		foreach (JProperty item in ((JObject)jObject["var_names"]).Properties())
		{
			effectDataset.VarNames[item.Name] = (string?)item.Value;
		}
		if (jObject["var_polarity"] is JObject polObj)
		{
			foreach (JProperty itemPol in polObj.Properties())
			{
				effectDataset.VarPolarity[itemPol.Name] = ((int?)itemPol.Value).GetValueOrDefault(1);
			}
		}
		foreach (JProperty item2 in ((JObject)jObject["defaults"]).Properties())
		{
			effectDataset.Defaults[item2.Name] = (string?)item2.Value;
		}
		foreach (JProperty item3 in ((JObject)jObject["conds"]).Properties())
		{
			effectDataset.Conds[NormalizeId(item3.Name)] = (string?)item3.Value;
		}
		if (jObject["law_votes"] is JObject jObject2)
		{
			foreach (JProperty item4 in jObject2.Properties())
			{
				Dictionary<string, int[]> dictionary = new Dictionary<string, int[]>(StringComparer.Ordinal);
				foreach (JProperty item5 in ((JObject)item4.Value).Properties())
				{
					JObject jObject3 = (JObject)item5.Value;
					dictionary[item5.Name] = new int[2]
					{
						((int?)jObject3["pos"]).GetValueOrDefault(),
						((int?)jObject3["neg"]).GetValueOrDefault()
					};
				}
				effectDataset.LawVotes[item4.Name] = dictionary;
			}
		}
		if (jObject["rules"] is JObject root)
		{
			effectDataset.Rules = RuleTables.Read(root);
		}
		if (jObject["scenes"] is JObject jObject4)
		{
			foreach (JProperty item6 in jObject4.Properties())
			{
				JObject jObject5 = (JObject)item6.Value;
				effectDataset.Scenes[item6.Name] = new SceneInfo
				{
					Turn = ((int?)jObject5["turn"]).GetValueOrDefault(),
					Name = (string?)jObject5["name"]
				};
			}
		}
		foreach (JProperty item7 in ((JObject)jObject["choices"]).Properties())
		{
			JObject jObject6 = (JObject)item7.Value;
			ChoiceEntry choiceEntry = new ChoiceEntry();
			choiceEntry.Menu = (string?)jObject6["menu"];
			choiceEntry.Scene = (string?)jObject6["scene"];
			choiceEntry.Flags = new Dictionary<string, bool>(StringComparer.Ordinal);
			JObject jObject7 = (JObject)jObject6["flags"];
			if (jObject7 != null)
			{
				foreach (JProperty item8 in jObject7.Properties())
				{
					choiceEntry.Flags[item8.Name] = (bool)item8.Value;
				}
			}
			choiceEntry.Immediate = ReadImmediate((JArray)jObject6["immediate"]);
			choiceEntry.Unlock = ReadGated((JArray)jObject6["unlock"]);
			choiceEntry.Lock = ReadGated((JArray)jObject6["lock"]);
			JToken jToken = jObject6["variants"];
			if (jToken != null && jToken.HasValues)
			{
				choiceEntry.Variants = new ImmediateEffect[jToken.Count()];
				for (int i = 0; i < choiceEntry.Variants.Length; i++)
				{
					choiceEntry.Variants[i] = ReadOneImmediate((JObject)jToken[i]);
				}
			}
			JToken jToken2 = jObject6["hidden"];
			if (jToken2 != null && jToken2.HasValues)
			{
				choiceEntry.Hidden = ReadImmediate((JArray)jToken2);
			}
			JToken jToken3 = jObject6["chain"];
			if (jToken3 != null && jToken3.HasValues)
			{
				choiceEntry.Chain = ReadImmediate((JArray)jToken3);
			}
			JToken jToken4 = jObject6["vote"];
			if (jToken4 != null && jToken4.HasValues)
			{
				choiceEntry.Vote = new VoteItem[jToken4.Count()];
				for (int j = 0; j < choiceEntry.Vote.Length; j++)
				{
					JObject jObject8 = (JObject)jToken4[j];
					choiceEntry.Vote[j] = new VoteItem
					{
						Law = (string?)jObject8["law"],
						V = ((bool?)jObject8["v"]).GetValueOrDefault(),
						Guards = ReadGuards((JArray)jObject8["g"])
					};
				}
			}
			JToken jToken5 = jObject6["unlockedBy"];
			if (jToken5 != null && jToken5.HasValues)
			{
				choiceEntry.UnlockedBy = jToken5.Select((JToken t) => NormalizeId((string?)t)).ToArray();
			}
			effectDataset.Choices[NormalizeId(item7.Name)] = choiceEntry;
		}
		return effectDataset;
	}

	private static Guard[] ReadGuards(JArray arr)
	{
		if (arr == null || arr.Count == 0)
		{
			return new Guard[0];
		}
		Guard[] array = new Guard[arr.Count];
		for (int i = 0; i < arr.Count; i++)
		{
			JArray jArray = (JArray)arr[i];
			array[i] = new Guard(NormalizeId((string?)jArray[0]), (bool)jArray[1]);
		}
		return array;
	}

	private static ImmediateEffect[] ReadImmediate(JArray arr)
	{
		if (arr == null || arr.Count == 0)
		{
			return new ImmediateEffect[0];
		}
		ImmediateEffect[] array = new ImmediateEffect[arr.Count];
		for (int i = 0; i < arr.Count; i++)
		{
			array[i] = ReadOneImmediate((JObject)arr[i]);
		}
		return array;
	}

	private static ImmediateEffect ReadOneImmediate(JObject o)
	{
		ImmediateEffect immediateEffect = new ImmediateEffect
		{
			Var = (string?)o["var"],
			Op = (string?)o["op"],
			Val = (string?)o["val"],
			Guards = ReadGuards((JArray)o["g"])
		};
		JToken jToken = o["src"];
		if (jToken != null && jToken.HasValues)
		{
			immediateEffect.Src = jToken.Select((JToken t) => NormalizeId((string?)t)).ToArray();
		}
		JToken jToken2 = o["expr"];
		if (jToken2 != null)
		{
			immediateEffect.Expr = ((string?)jToken2) ?? "";
		}
		return immediateEffect;
	}

	private static GatedItem[] ReadGated(JArray arr)
	{
		if (arr == null || arr.Count == 0)
		{
			return new GatedItem[0];
		}
		GatedItem[] array = new GatedItem[arr.Count];
		for (int i = 0; i < arr.Count; i++)
		{
			JObject jObject = (JObject)arr[i];
			array[i] = new GatedItem
			{
				Kind = (string?)jObject["k"],
				Text = (string?)jObject["text"],
				Var = (string?)jObject["var"],
				Op = (string?)jObject["op"],
				Val = (string?)jObject["val"],
				Scene = (string?)jObject["scene"],
				Type = (string?)jObject["type"],
				Where = (string?)jObject["where"],
				Expr = (string?)jObject["expr"],
				Flag = (string?)jObject["flag"],
				Set = (jObject["set"] != null && (bool)jObject["set"]),
				End = (jObject["end"] != null && (int)jObject["end"] != 0),
				Guards = ReadGuards((JArray)jObject["g"])
			};
		}
		return array;
	}
}
