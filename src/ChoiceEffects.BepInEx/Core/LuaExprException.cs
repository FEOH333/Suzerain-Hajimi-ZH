using System;

namespace ChoiceEffects.Core;

public sealed class LuaExprException : Exception
{
	public LuaExprException(string message)
		: base(message)
	{
	}
}
