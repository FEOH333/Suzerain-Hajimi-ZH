using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using ChoiceEffects.Core;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChoiceEffects.Mod;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public sealed class ChoiceEffectsPlugin : BasePlugin
{
    public const string PluginGuid = "qinxiao.hakimi.ChoiceEffects";
    public const string PluginName = "Suzerain ChoiceEffects (天眼通·哈基米 V6 深度优化版)";
    public const string PluginVersion = "0.7.0";
    internal const string Tag = "[ChoiceEffects]";

    private Harmony _harmony;
    private ConfigFile _cfgFile;
    private static bool _ready;
    private static ChoiceEffectsPlugin _instance;

    internal static ManualLogSource Logger;
    internal static EffectDataset Data;
    internal static VariableStore Store;
    internal static Resolver Resolver;

    private static ConfigEntry<bool> _cfgEnabled;
    private static ConfigEntry<string> _cfgToggleKey;
    private static ConfigEntry<bool> _cfgDetailMode;
    private static ConfigEntry<string> _cfgDetailToggleKey;
    private static ConfigEntry<bool> _cfgShowImmediate;
    private static ConfigEntry<bool> _cfgShowUnlock;
    private static ConfigEntry<bool> _cfgShowLock;
    private static ConfigEntry<bool> _cfgShowEndings;
    private static ConfigEntry<bool> _cfgShowHiddenCount;
    private static ConfigEntry<bool> _cfgUseColor;
    private static ConfigEntry<int> _cfgFontSizePercent;
    private static ConfigEntry<int> _cfgMaxGated;
    private static ConfigEntry<bool> _cfgShowNotes;
    private static ConfigEntry<bool> _cfgShowEventEffects;

    public override void Load()
    {
        _instance = this;
        Logger = Log;
        try
        {
            RegisterLocalAssemblyResolver();
            InitConfig();
            string datasetPath = FindDataset();
            if (datasetPath == null)
            {
                Logger.LogError($"{Tag} 找不到 choice_effects.json（已查找插件目录、BepInEx\\config\\ChoiceEffects、UserData\\ChoiceEffects），功能已安全关闭。");
                _ready = false;
                return;
            }

            Data = LoadDatasetNoInline(datasetPath);
            Store = new VariableStore();
            Store.LoadDefaults(Data.Defaults);
            Resolver = new Resolver(Data, Store);
            Resolver.ExternalEval = expr =>
            {
                try
                {
                    return VeinsLuaHelper.IsTrue(expr);
                }
                catch
                {
                    return false;
                }
            };

            Logger.LogInfo($"{Tag} 数据集 {Path.GetFileName(datasetPath)} 加载完成：database_version={Data.DbVersion}，选项 {Data.Choices.Count}，条件 {Data.Conds.Count}，变量 {Data.Defaults.Count}，极性映射 {Data.VarPolarity.Count}");

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll(Assembly.GetExecutingAssembly());

            try
            {
                if (!ClassInjector.IsTypeRegisteredInIl2Cpp<ChoiceEffectsHotkeyRunner>())
                {
                    ClassInjector.RegisterTypeInIl2Cpp<ChoiceEffectsHotkeyRunner>();
                }
                AddComponent<ChoiceEffectsHotkeyRunner>();
            }
            catch (Exception hkEx)
            {
                Logger.LogWarning($"{Tag} 注册局内热键组件失败（不影响预览功能）：{hkEx.Message}");
            }

            _ready = true;
            Logger.LogInfo($"{Tag} 原生 BepInEx 6 插件 v{PluginVersion} 初始化完成！按 [{GetToggleKey()}] 显隐，按 [{GetDetailToggleKey()}] 切换详尽/精简模式（当前：{(IsDetailMode() ? "详尽" : "精简")}）。");
        }
        catch (Exception ex)
        {
            Logger.LogError($"{Tag} 初始化失败（不影响游戏正常运行）：{ex}");
            _ready = false;
        }
    }

    public override bool Unload()
    {
        try
        {
            TextOverlayTracker.ApplyVisibilityAll(false);
            _harmony?.UnpatchSelf();
        }
        catch (Exception ex)
        {
            Logger?.LogWarning($"{Tag} 卸载钩子异常：{ex.Message}");
        }
        _ready = false;
        return base.Unload();
    }

    private void InitConfig()
    {
        const string sec = "ChoiceEffects";
        string cfgPath = Path.Combine(Paths.ConfigPath, "ChoiceEffects.cfg");
        _cfgFile = new ConfigFile(cfgPath, true);
        _cfgEnabled = _cfgFile.Bind(sec, "Enabled", true, "总开关：启用或关闭选项效果预览（局内按 ToggleKey 可即时热切换）。");
        _cfgToggleKey = _cfgFile.Bind(sec, "ToggleKey", "F8", "局内显隐开关热键（例如 F8、F9、F10、Backquote 等，留空禁用）。");
        _cfgDetailMode = _cfgFile.Bind(sec, "DetailMode", true, "详尽模式（推荐）：完整显示所有后续数值、隐藏数值、结局影响、解锁事件与具体对话差分，不随意截断（局内按 DetailToggleKey 切换详尽/精简）。");
        _cfgDetailToggleKey = _cfgFile.Bind(sec, "DetailToggleKey", "F7", "局内详尽/精简模式切换热键（默认 F7，留空禁用）。");
        _cfgShowImmediate = _cfgFile.Bind(sec, "ShowImmediate", true, "显示即时效果：选项后到下一句台词之间的直接变量改动，如 [+2 权威]（已按三态极性精准标色：利好绿 / 利空红 / 倾向金）。");
        _cfgShowUnlock = _cfgFile.Bind(sec, "ShowUnlock", true, "显示「选了之后」的后续后果：选择该项后触发/改变的对话、事件与数值。");
        _cfgShowLock = _cfgFile.Bind(sec, "ShowLock", true, "显示「没选」的后果：未选择时会走向的差分与数值。");
        _cfgShowEndings = _cfgFile.Bind(sec, "ShowEndings", true, "显示结局/尾声影响（紫色高亮，避免遗漏关键结局分支）。");
        _cfgShowHiddenCount = _cfgFile.Bind(sec, "ShowHiddenCount", true, "详尽模式下显示未满足前置条件的隐藏分支数量提示。");
        _cfgUseColor = _cfgFile.Bind(sec, "UseColor", true, "使用彩色富文本标注（利好绿、利空红、倾向/中性金、信息蓝、结局紫、说明棕）。");
        _cfgFontSizePercent = _cfgFile.Bind(sec, "FontSizePercent", 84, "效果标注字号百分比（65~100，默认 84%，兼顾详尽信息与按钮排版）。");
        _cfgMaxGated = _cfgFile.Bind(sec, "MaxGated", 5, "每类最多列出的后续场景数（1~8，详尽模式默认 5，精简模式自动收紧至 2）。");
        _cfgShowNotes = _cfgFile.Bind(sec, "ShowNotes", true, "显示原因说明：当某选项因先前抉择解锁或数值变化时注明原因与利弊方向。");
        _cfgShowEventEffects = _cfgFile.Bind(sec, "ShowEventEffects", true, "标注强制事件的数值影响：在事件按钮和决议标题上标注强制触发的数值变动。");
    }

    internal static SuffixOptions CurrentOptions(bool? detailOverride = null)
    {
        bool detail = detailOverride ?? (_cfgDetailMode?.Value ?? true);
        int maxGated = Math.Clamp(_cfgMaxGated?.Value ?? 5, 1, 8);
        return new SuffixOptions
        {
            ShowImmediate = _cfgShowImmediate?.Value ?? true,
            ShowUnlock = _cfgShowUnlock?.Value ?? true,
            ShowLock = _cfgShowLock?.Value ?? true,
            ShowEndings = _cfgShowEndings?.Value ?? true,
            ShowHiddenCount = _cfgShowHiddenCount?.Value ?? true,
            UseColor = _cfgUseColor?.Value ?? true,
            MaxGated = detail ? maxGated : Math.Min(maxGated, 2),
            ShowNotes = _cfgShowNotes?.Value ?? true,
            DetailMode = detail
        };
    }

    internal static int FontSizePercent() => Math.Clamp(_cfgFontSizePercent?.Value ?? 84, 65, 100);

    internal static bool IsEnabled() => _ready && (_cfgEnabled?.Value ?? false);

    internal static bool IsDetailMode() => _cfgDetailMode?.Value ?? true;

    internal static bool IsShowEventEffectsConfigured() => _cfgShowEventEffects?.Value ?? true;

    internal static bool ShowEventEffects() => IsEnabled() && IsShowEventEffectsConfigured();

    private static Key ParseKey(string raw, Key fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return Key.None;
        if (Enum.TryParse<Key>(raw.Trim(), true, out Key parsed)) return parsed;
        return fallback;
    }

    private static KeyCode ParseLegacyKey(string raw, KeyCode fallback)
    {
        if (string.IsNullOrWhiteSpace(raw)) return KeyCode.None;
        string trimmed = raw.Trim();
        if (string.Equals(trimmed, "Backquote", StringComparison.OrdinalIgnoreCase)) return KeyCode.BackQuote;
        if (Enum.TryParse<KeyCode>(trimmed, true, out KeyCode parsed)) return parsed;
        return fallback;
    }

    internal static Key GetToggleKey() => ParseKey(_cfgToggleKey?.Value, Key.F8);
    internal static KeyCode GetLegacyToggleKey() => ParseLegacyKey(_cfgToggleKey?.Value, KeyCode.F8);

    internal static Key GetDetailToggleKey() => ParseKey(_cfgDetailToggleKey?.Value, Key.F7);
    internal static KeyCode GetLegacyDetailToggleKey() => ParseLegacyKey(_cfgDetailToggleKey?.Value, KeyCode.F7);

    internal static void ToggleEnabledLive()
    {
        if (!_ready || _cfgEnabled == null) return;
        bool next = !_cfgEnabled.Value;
        _cfgEnabled.Value = next;
        try { _instance?._cfgFile?.Save(); } catch { }
        TextOverlayTracker.ApplyDisplayAll(next, IsDetailMode());
        Logger?.LogInfo($"{Tag} 局内热键切换：天眼通已{(next ? "【开启】" : "【关闭】")}");
    }

    internal static void ToggleDetailModeLive()
    {
        if (!_ready || _cfgDetailMode == null) return;
        bool next = !_cfgDetailMode.Value;
        _cfgDetailMode.Value = next;
        try { _instance?._cfgFile?.Save(); } catch { }
        TextOverlayTracker.ApplyDisplayAll(IsEnabled(), next);
        Logger?.LogInfo($"{Tag} 局内热键切换：显示模式已切换为{(next ? "【详尽模式】" : "【精简模式】")}");
    }

    internal static void RefreshLive()
    {
        if (Data != null && Store != null)
        {
            LiveVariables.Refresh(Data, Store, Environment.TickCount64);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static EffectDataset LoadDatasetNoInline(string path) => EffectDataset.Load(path);

    private static string _pluginDir = "";
    [ThreadStatic]
    private static bool _resolving;

    private static void RegisterLocalAssemblyResolver()
    {
        _pluginDir = Path.GetDirectoryName(typeof(ChoiceEffectsPlugin).Assembly.Location) ?? "";
        AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
        AssemblyLoadContext.Default.Resolving += OnAlcResolving;
    }

    private static Assembly TryLoadLocal(string simpleName)
    {
        if (_resolving || string.IsNullOrEmpty(simpleName) || string.IsNullOrEmpty(_pluginDir)) return null;
        string candidate = Path.Combine(_pluginDir, simpleName + ".dll");
        if (!File.Exists(candidate)) return null;
        try
        {
            _resolving = true;
            return AssemblyLoadContext.Default.LoadFromAssemblyPath(candidate);
        }
        catch
        {
            return null;
        }
        finally
        {
            _resolving = false;
        }
    }

    private static Assembly OnAlcResolving(AssemblyLoadContext ctx, AssemblyName name) => TryLoadLocal(name?.Name);

    private static Assembly OnAssemblyResolve(object sender, ResolveEventArgs args)
    {
        try { return TryLoadLocal(new AssemblyName(args.Name).Name); }
        catch { return null; }
    }

    private static string FindDataset()
    {
        const string fileName = "choice_effects.json";
        string pluginDir = Path.GetDirectoryName(typeof(ChoiceEffectsPlugin).Assembly.Location) ?? "";
        string[] candidates = new[]
        {
            Path.Combine(pluginDir, fileName),
            Path.Combine(Paths.ConfigPath, "ChoiceEffects", fileName),
            Path.Combine(Paths.PluginPath, "ChoiceEffects", fileName),
            Path.Combine(Paths.GameRootPath, "UserData", "ChoiceEffects", fileName),
        };
        foreach (string path in candidates)
        {
            if (File.Exists(path)) return path;
        }
        return null;
    }
}

public sealed class ChoiceEffectsHotkeyRunner : MonoBehaviour
{
    private static bool _legacyFailed;

    public ChoiceEffectsHotkeyRunner(IntPtr ptr) : base(ptr) { }

    private void Update()
    {
        try
        {
            Key toggleKey = ChoiceEffectsPlugin.GetToggleKey();
            Key detailKey = ChoiceEffectsPlugin.GetDetailToggleKey();

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (toggleKey != Key.None)
                {
                    var ctrl = kb[toggleKey];
                    if (ctrl != null && ctrl.wasPressedThisFrame)
                    {
                        ChoiceEffectsPlugin.ToggleEnabledLive();
                    }
                }
                if (detailKey != Key.None)
                {
                    var dctrl = kb[detailKey];
                    if (dctrl != null && dctrl.wasPressedThisFrame)
                    {
                        ChoiceEffectsPlugin.ToggleDetailModeLive();
                    }
                }
                return;
            }

            if (!_legacyFailed)
            {
                try
                {
                    KeyCode lToggle = ChoiceEffectsPlugin.GetLegacyToggleKey();
                    if (lToggle != KeyCode.None && Input.GetKeyDown(lToggle))
                    {
                        ChoiceEffectsPlugin.ToggleEnabledLive();
                    }
                    KeyCode lDetail = ChoiceEffectsPlugin.GetLegacyDetailToggleKey();
                    if (lDetail != KeyCode.None && Input.GetKeyDown(lDetail))
                    {
                        ChoiceEffectsPlugin.ToggleDetailModeLive();
                    }
                }
                catch
                {
                    _legacyFailed = true;
                }
            }
        }
        catch
        {
            // Never disrupt game loop
        }
    }
}
