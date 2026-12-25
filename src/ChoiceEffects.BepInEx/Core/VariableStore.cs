using System;
using System.Collections.Generic;

namespace ChoiceEffects.Core;

public sealed class VariableStore : IVariableSource
{
	private readonly Dictionary<string, LuaValue> _values = new Dictionary<string, LuaValue>(StringComparer.Ordinal);

	public int UnknownLookups { get; private set; }

	public void LoadDefaults(IEnumerable<KeyValuePair<string, string>> defaults)
	{
		foreach (KeyValuePair<string, string> @default in defaults)
		{
			_values[@default.Key] = LuaValue.FromDefaultString(@default.Value);
		}
	}

	public void Set(string name, LuaValue value)
	{
		if (!string.IsNullOrEmpty(name))
		{
			_values[name] = value;
		}
	}

	public void SetBool(string name, bool value)
	{
		Set(name, LuaValue.FromBool(value));
	}

	public void SetNumber(string name, double value)
	{
		Set(name, LuaValue.FromNumber(value));
	}

	public void SetParsed(string name, string raw)
	{
		LuaValue value = LuaValue.FromDefaultString(raw);
		Set(name, value);
	}

	public bool TryGet(string name, out LuaValue value)
	{
		if (_values.TryGetValue(name, out value))
		{
			return true;
		}
		UnknownLookups++;
		value = LuaValue.Nil;
		return false;
	}

	public void ResetUnknown()
	{
		UnknownLookups = 0;
	}
}
