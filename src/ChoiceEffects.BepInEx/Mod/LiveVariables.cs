using System;
using System.Runtime.InteropServices;
using ChoiceEffects.Core;
using Il2CppInterop.Runtime;

namespace ChoiceEffects.Mod;

internal static class LiveVariables
{
    private static bool _warnedOnce;
    private static long _lastRefreshMs;
    private static VariableStore _lastStore;
    private static int _lastHits;

    public static int LastHits => _lastHits;

    public static bool TryGet(string name, out LuaValue value)
    {
        value = LuaValue.Nil;
        try
        {
            LuaResult variable = VeinsLuaHelper.GetVariable(name);
            if (variable.IsNil) return false;

            Il2CppSystem.Object boxed = variable.value;
            if (boxed == null) return false;

            IntPtr objPtr = IL2CPP.Il2CppObjectBaseToPtrNotNull(boxed);
            if (objPtr == IntPtr.Zero) return false;

            IntPtr klass = IL2CPP.il2cpp_object_get_class(objPtr);
            if (klass == IntPtr.Zero) return false;

            IntPtr namePtr = IL2CPP.il2cpp_class_get_name(klass);
            if (namePtr == IntPtr.Zero) return false;

            string typeName = Marshal.PtrToStringAnsi(namePtr);
            switch (typeName)
            {
                case "Boolean":
                    value = LuaValue.FromBool(Marshal.ReadByte(IL2CPP.il2cpp_object_unbox(objPtr)) != 0);
                    return true;
                case "Int32":
                    value = LuaValue.FromNumber(Marshal.ReadInt32(IL2CPP.il2cpp_object_unbox(objPtr)));
                    return true;
                case "Int64":
                    value = LuaValue.FromNumber(Marshal.ReadInt64(IL2CPP.il2cpp_object_unbox(objPtr)));
                    return true;
                case "Single":
                    value = LuaValue.FromNumber(Marshal.PtrToStructure<float>(IL2CPP.il2cpp_object_unbox(objPtr)));
                    return true;
                case "Double":
                    value = LuaValue.FromNumber(Marshal.PtrToStructure<double>(IL2CPP.il2cpp_object_unbox(objPtr)));
                    return true;
                default:
                    return false;
            }
        }
        catch (Exception ex)
        {
            if (!_warnedOnce)
            {
                _warnedOnce = true;
                ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 读取实时变量失败（保持默认值）：{ex.Message}");
            }
            return false;
        }
    }

    public static void Refresh(EffectDataset data, VariableStore store, long nowMs, int intervalMs = 250)
    {
        if (_lastRefreshMs != 0L && nowMs - _lastRefreshMs < intervalMs && _lastStore == store)
        {
            return;
        }
        _lastRefreshMs = nowMs;
        _lastStore = store;
        int hits = 0;
        foreach (string key in data.Defaults.Keys)
        {
            if (TryGet(key, out LuaValue value))
            {
                store.Set(key, value);
                hits++;
            }
        }
        _lastHits = hits;
    }
}
