namespace ChoiceEffects.Core;

public interface IVariableSource
{
	bool TryGet(string name, out LuaValue value);
}
