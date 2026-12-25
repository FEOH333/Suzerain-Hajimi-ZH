namespace ChoiceEffects.Core;

public readonly struct Guard
{
	public readonly string CondId;

	public readonly bool Pol;

	public Guard(string condId, bool pol)
	{
		CondId = condId;
		Pol = pol;
	}

	public override string ToString()
	{
		return CondId + "=" + (Pol ? "true" : "false");
	}
}
