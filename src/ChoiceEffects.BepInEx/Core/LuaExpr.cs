using System;
using System.Collections.Generic;
using System.Globalization;

namespace ChoiceEffects.Core;

public static class LuaExpr
{
	private enum T
	{
		Ident,
		Number,
		And,
		Or,
		Not,
		Eq,
		Ne,
		Lt,
		Le,
		Gt,
		Ge,
		Plus,
		Minus,
		Mul,
		Div,
		Mod,
		LParen,
		RParen,
		True,
		False,
		Nil,
		End
	}

	private sealed class Tok
	{
		public T Type;

		public string Text;

		public double Num;

		public int Pos;
	}

	private sealed class Parser
	{
		private readonly List<Tok> _toks;

		private readonly IVariableSource _vars;

		private int _i;

		public Parser(List<Tok> toks, IVariableSource vars)
		{
			_toks = toks;
			_vars = vars;
		}

		public Tok Peek()
		{
			return _toks[_i];
		}

		public LuaExprException Fail(string message)
		{
			return new LuaExprException(message + " at " + Peek().Pos);
		}

		private void Take()
		{
			_i++;
		}

		public LuaValue ParseOr()
		{
			LuaValue luaValue = ParseAnd();
			while (Peek().Type == T.Or)
			{
				Take();
				LuaValue luaValue2 = ParseAnd();
				luaValue = (luaValue.Truthy ? luaValue : luaValue2);
			}
			return luaValue;
		}

		public LuaValue ParseAnd()
		{
			LuaValue luaValue = ParseCmp();
			while (Peek().Type == T.And)
			{
				Take();
				LuaValue luaValue2 = ParseCmp();
				luaValue = (luaValue.Truthy ? luaValue2 : luaValue);
			}
			return luaValue;
		}

		private LuaValue ParseCmp()
		{
			LuaValue luaValue = ParseAdd();
			T type = Peek().Type;
			if (type == T.Eq || type == T.Ne || type == T.Lt || type == T.Le || type == T.Gt || type == T.Ge)
			{
				Take();
				LuaValue b = ParseAdd();
				return Compare(type, luaValue, b);
			}
			return luaValue;
		}

		private LuaValue ParseAdd()
		{
			LuaValue result = ParseMul();
			while (Peek().Type == T.Plus || Peek().Type == T.Minus)
			{
				T type = Peek().Type;
				Take();
				LuaValue luaValue = ParseMul();
				if (result.Kind != LuaKind.Number || luaValue.Kind != LuaKind.Number)
				{
					return LuaValue.Nil;
				}
				result = LuaValue.FromNumber((type == T.Plus) ? (result.N + luaValue.N) : (result.N - luaValue.N));
			}
			return result;
		}

		private LuaValue ParseMul()
		{
			LuaValue result = ParseUnary();
			while (Peek().Type == T.Mul || Peek().Type == T.Div || Peek().Type == T.Mod)
			{
				T type = Peek().Type;
				Take();
				LuaValue luaValue = ParseUnary();
				if (result.Kind != LuaKind.Number || luaValue.Kind != LuaKind.Number)
				{
					return LuaValue.Nil;
				}
				result = LuaValue.FromNumber(type switch
				{
					T.Mul => result.N * luaValue.N, 
					T.Div => (luaValue.N == 0.0) ? double.NaN : (result.N / luaValue.N), 
					_ => (luaValue.N == 0.0) ? double.NaN : (result.N - Math.Floor(result.N / luaValue.N) * luaValue.N), 
				});
			}
			return result;
		}

		private LuaValue ParseUnary()
		{
			switch (Peek().Type)
			{
			case T.Not:
				Take();
				return LuaValue.FromBool(!ParseUnary().Truthy);
			case T.Minus:
			{
				Take();
				LuaValue luaValue = ParseUnary();
				if (luaValue.Kind != LuaKind.Number)
				{
					return LuaValue.Nil;
				}
				return LuaValue.FromNumber(0.0 - luaValue.N);
			}
			default:
				return ParsePrimary();
			}
		}

		private LuaValue ParsePrimary()
		{
			Tok tok = Peek();
			switch (tok.Type)
			{
			case T.Number:
				Take();
				return LuaValue.FromNumber(tok.Num);
			case T.True:
				Take();
				return LuaValue.True;
			case T.False:
				Take();
				return LuaValue.False;
			case T.Nil:
				Take();
				return LuaValue.Nil;
			case T.Ident:
			{
				Take();
				if (_vars == null || !_vars.TryGet(tok.Text, out var value))
				{
					return LuaValue.Nil;
				}
				return value;
			}
			case T.LParen:
			{
				Take();
				LuaValue result = ParseOr();
				if (Peek().Type != T.RParen)
				{
					throw Fail("')' expected");
				}
				Take();
				return result;
			}
			default:
				throw Fail("unexpected '" + tok.Text + "'");
			}
		}
	}

	public static bool TryEvaluate(string expr, IVariableSource vars, out LuaValue value, out string error)
	{
		try
		{
			value = Evaluate(expr, vars);
			error = null;
			return true;
		}
		catch (LuaExprException ex)
		{
			value = LuaValue.Nil;
			error = ex.Message;
			return false;
		}
	}

	public static LuaValue Evaluate(string expr, IVariableSource vars)
	{
		if (expr == null)
		{
			throw new LuaExprException("expression is null");
		}
		Parser parser = new Parser(Tokenize(expr), vars);
		LuaValue result = parser.ParseOr();
		if (parser.Peek().Type != T.End)
		{
			throw parser.Fail("unexpected '" + parser.Peek().Text + "'");
		}
		return result;
	}

	private static List<Tok> Tokenize(string s)
	{
		List<Tok> list = new List<Tok>();
		int i = 0;
		while (i < s.Length)
		{
			char c = s[i];
			if (char.IsWhiteSpace(c))
			{
				i++;
				continue;
			}
			if (c == '-' && i + 1 < s.Length && s[i + 1] == '-')
			{
				for (; i < s.Length && s[i] != '\n'; i++)
				{
				}
				continue;
			}
			int pos = i;
			if (char.IsDigit(c))
			{
				int j;
				for (j = i; j < s.Length && char.IsDigit(s[j]); j++)
				{
				}
				if (j < s.Length && s[j] == '.' && j + 1 < s.Length && char.IsDigit(s[j + 1]))
				{
					for (j++; j < s.Length && char.IsDigit(s[j]); j++)
					{
					}
				}
				string text = s.Substring(i, j - i);
				list.Add(new Tok
				{
					Type = T.Number,
					Text = text,
					Num = double.Parse(text, CultureInfo.InvariantCulture),
					Pos = pos
				});
				i = j;
				continue;
			}
			if (!char.IsLetter(c))
			{
				T t;
				int num;
				switch (c)
				{
				case '_':
					break;
				case '(':
					t = T.LParen;
					num = 1;
					goto IL_051d;
				case ')':
					t = T.RParen;
					num = 1;
					goto IL_051d;
				case '+':
					t = T.Plus;
					num = 1;
					goto IL_051d;
				case '-':
					t = T.Minus;
					num = 1;
					goto IL_051d;
				case '*':
					t = T.Mul;
					num = 1;
					goto IL_051d;
				case '/':
					t = T.Div;
					num = 1;
					goto IL_051d;
				case '%':
					t = T.Mod;
					num = 1;
					goto IL_051d;
				case '&':
					if (i + 1 < s.Length && s[i + 1] == '&')
					{
						t = T.And;
						num = 2;
					}
					else
					{
						t = T.End;
						num = 1;
					}
					goto IL_051d;
				case '|':
					if (i + 1 < s.Length && s[i + 1] == '|')
					{
						t = T.Or;
						num = 2;
					}
					else
					{
						t = T.End;
						num = 1;
					}
					goto IL_051d;
				case '=':
					if (i + 1 < s.Length && s[i + 1] == '=')
					{
						t = T.Eq;
						num = 2;
					}
					else
					{
						if (i + 1 >= s.Length || s[i + 1] != '~')
						{
							throw new LuaExprException("single '=' at " + i);
						}
						t = T.Ne;
						num = 2;
					}
					goto IL_051d;
				case '~':
					if (i + 1 < s.Length && s[i + 1] == '=')
					{
						t = T.Ne;
						num = 2;
						goto IL_051d;
					}
					throw new LuaExprException("'~' at " + i);
				case '!':
					if (i + 1 < s.Length && s[i + 1] == '=')
					{
						t = T.Ne;
						num = 2;
					}
					else
					{
						t = T.Not;
						num = 1;
					}
					goto IL_051d;
				case '<':
					if (i + 1 < s.Length && s[i + 1] == '=')
					{
						t = T.Le;
						num = 2;
					}
					else
					{
						t = T.Lt;
						num = 1;
					}
					goto IL_051d;
				case '>':
					if (i + 1 < s.Length && s[i + 1] == '=')
					{
						t = T.Ge;
						num = 2;
					}
					else
					{
						t = T.Gt;
						num = 1;
					}
					goto IL_051d;
				default:
					{
						throw new LuaExprException("unexpected character '" + c + "' at " + i);
					}
					IL_051d:
					if (t == T.End)
					{
						throw new LuaExprException("unexpected character '" + c + "' at " + i);
					}
					list.Add(new Tok
					{
						Type = t,
						Text = s.Substring(i, num),
						Pos = pos
					});
					i += num;
					continue;
				}
			}
			int k;
			for (k = i; k < s.Length && (char.IsLetterOrDigit(s[k]) || s[k] == '_'); k++)
			{
			}
			while (k + 1 < s.Length && s[k] == '.' && (char.IsLetter(s[k + 1]) || s[k + 1] == '_'))
			{
				for (k++; k < s.Length && (char.IsLetterOrDigit(s[k]) || s[k] == '_'); k++)
				{
				}
			}
			string text2 = s.Substring(i, k - i);
			T type;
			if (text2.IndexOf('.') < 0)
			{
				switch (text2.ToLowerInvariant())
				{
				case "and":
					type = T.And;
					break;
				case "or":
					type = T.Or;
					break;
				case "not":
					type = T.Not;
					break;
				case "true":
					type = T.True;
					break;
				case "false":
					type = T.False;
					break;
				case "nil":
				case "null":
					type = T.Nil;
					break;
				default:
					type = T.Ident;
					break;
				}
			}
			else
			{
				type = T.Ident;
			}
			list.Add(new Tok
			{
				Type = type,
				Text = text2,
				Pos = pos
			});
			i = k;
		}
		list.Add(new Tok
		{
			Type = T.End,
			Text = "<end>",
			Pos = s.Length
		});
		return list;
	}

	private static LuaValue Compare(T t, LuaValue a, LuaValue b)
	{
		switch (t)
		{
		case T.Eq:
			return LuaValue.FromBool(a.SameAs(b));
		case T.Ne:
			return LuaValue.FromBool(!a.SameAs(b));
		default:
			if (a.Kind != LuaKind.Number || b.Kind != LuaKind.Number)
			{
				return LuaValue.Nil;
			}
			return t switch
			{
				T.Lt => LuaValue.FromBool(a.N < b.N), 
				T.Le => LuaValue.FromBool(a.N <= b.N), 
				T.Gt => LuaValue.FromBool(a.N > b.N), 
				_ => LuaValue.FromBool(a.N >= b.N), 
			};
		}
	}
}
