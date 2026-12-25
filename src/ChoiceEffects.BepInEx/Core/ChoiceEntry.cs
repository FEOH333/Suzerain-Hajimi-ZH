using System.Collections.Generic;

namespace ChoiceEffects.Core;

public sealed class ChoiceEntry
{
	public string Menu;

	public string Scene;

	public Dictionary<string, bool> Flags;

	public ImmediateEffect[] Immediate;

	public GatedItem[] Unlock;

	public GatedItem[] Lock;

	public ImmediateEffect[] Variants = new ImmediateEffect[0];

	public string[] UnlockedBy = new string[0];

	public VoteItem[] Vote = new VoteItem[0];

	public ImmediateEffect[] Hidden = new ImmediateEffect[0];

	public ImmediateEffect[] Chain = new ImmediateEffect[0];
}
