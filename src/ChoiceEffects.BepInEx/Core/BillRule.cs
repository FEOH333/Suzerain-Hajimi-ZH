namespace ChoiceEffects.Core;

public sealed class BillRule
{
	public string Title;

	public RulePack Sign = new RulePack();

	public RulePack Veto = new RulePack();
}
