namespace ChoiceEffects.Core;

public readonly struct EffectLine
{
	public readonly string Text;

	public readonly EffectSign Sign;

	public EffectLine(string text, EffectSign sign)
	{
		Text = text;
		Sign = sign;
	}
}
