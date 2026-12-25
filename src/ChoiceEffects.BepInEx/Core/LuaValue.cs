using System;
using System.Globalization;

namespace ChoiceEffects.Core;

public readonly struct LuaValue
{
	public static readonly LuaValue Nil = new LuaValue(LuaKind.Nil, b: false, 0.0);

	public static readonly LuaValue True = new LuaValue(LuaKind.Bool, b: true, 0.0);

	public static readonly LuaValue False = new LuaValue(LuaKind.Bool, b: false, 0.0);

	public LuaKind Kind { get; }

	public bool B { get; }

	public double N { get; }

	public bool Truthy
	{
		get
		{
			if (Kind != LuaKind.Number)
			{
				if (Kind == LuaKind.Bool)
				{
					return B;
				}
				return false;
			}
			return true;
		}
	}

	private LuaValue(LuaKind kind, bool b, double n)
	{
		Kind = kind;
		B = b;
		N = n;
	}

	public static LuaValue FromBool(bool b)
	{
		if (!b)
		{
			return False;
		}
		return True;
	}

	public static LuaValue FromNumber(double n)
	{
		return new LuaValue(LuaKind.Number, b: false, n);
	}

	public bool SameAs(LuaValue other)
	{
		if (Kind != other.Kind)
		{
			return false;
		}
		return Kind switch
		{
			LuaKind.Nil => true, 
			LuaKind.Bool => B == other.B, 
			_ => N == other.N, 
		};
	}

	public static LuaValue FromDefaultString(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return Nil;
		}
		string text2 = text.Trim();
		if (string.Equals(text2, "True", StringComparison.OrdinalIgnoreCase))
		{
			return True;
		}
		if (string.Equals(text2, "False", StringComparison.OrdinalIgnoreCase))
		{
			return False;
		}
		if (double.TryParse(text2, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return FromNumber(result);
		}
		return Nil;
	}

	public override string ToString()
	{
		switch (Kind)
		{
		case LuaKind.Nil:
			return "nil";
		case LuaKind.Bool:
			if (!B)
			{
				return "false";
			}
			return "true";
		default:
			return N.ToString("0.###", CultureInfo.InvariantCulture);
		}
	}
}
