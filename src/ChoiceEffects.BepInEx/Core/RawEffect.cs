namespace ChoiceEffects.Core;

public sealed class RawEffect
{
	public string Var;

	public string Op;

	public string Val;

	public RawEffect(string var, string op, string val)
	{
		Var = var;
		Op = op;
		Val = val;
	}

	public override string ToString()
	{
		return Var + " " + Op + " " + Val;
	}
}
