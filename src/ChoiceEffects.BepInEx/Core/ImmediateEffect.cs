namespace ChoiceEffects.Core;

public sealed class ImmediateEffect
{
	public string Var;

	public string Op;

	public string Val;

	public Guard[] Guards;

	public string[] Src = new string[0];

	public string Expr = "";
}
