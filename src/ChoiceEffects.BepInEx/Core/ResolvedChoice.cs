using System.Collections.Generic;

namespace ChoiceEffects.Core;

public sealed class ResolvedChoice
{
	public string ChoiceId;

	public ChoiceEntry Entry;

	public List<ImmediateEffect> Immediate = new List<ImmediateEffect>();

	public List<GatedItem> Unlock = new List<GatedItem>();

	public List<GatedItem> Lock = new List<GatedItem>();

	public List<KeyValuePair<string, int>> VoteFx = new List<KeyValuePair<string, int>>();

	public List<ImmediateEffect> HiddenItems = new List<ImmediateEffect>();

	public List<ImmediateEffect> Chain = new List<ImmediateEffect>();

	public List<VariantNote> VariantNotes = new List<VariantNote>();

	public List<string> UnlockedByLive = new List<string>();

	public int Hidden;

	public int GuardErrors;

	public bool IsEmpty
	{
		get
		{
			if (Immediate.Count == 0 && Unlock.Count == 0)
			{
				return Lock.Count == 0;
			}
			return false;
		}
	}
}
