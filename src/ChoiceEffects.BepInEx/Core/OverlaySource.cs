using System;
using System.Collections.Generic;

namespace ChoiceEffects.Core;

public sealed class OverlaySource : IVariableSource
{
	private readonly IVariableSource _inner;

	private readonly Dictionary<string, LuaValue> _overlay;

	public OverlaySource(IVariableSource inner, IEnumerable<KeyValuePair<string, LuaValue>> overlay)
	{
		_inner = inner;
		_overlay = new Dictionary<string, LuaValue>(StringComparer.Ordinal);
		if (overlay == null)
		{
			return;
		}
		foreach (KeyValuePair<string, LuaValue> item in overlay)
		{
			_overlay[item.Key] = item.Value;
		}
	}

	public void Set(string name, LuaValue value)
	{
		_overlay[name] = value;
	}

	public bool TryGet(string name, out LuaValue value)
	{
		if (_overlay.TryGetValue(name, out value))
		{
			return true;
		}
		return _inner.TryGet(name, out value);
	}
}
