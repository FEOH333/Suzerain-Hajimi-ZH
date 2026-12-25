using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using TMPro;

namespace ChoiceEffects.Mod;

/// <summary>
/// Tracks decorated TMP text elements using exact suffix bookkeeping (ZERO invisible Unicode glyphs!).
/// Supports:
///  1. Live F8 visibility toggle (hide/show all suffixes instantly).
///  2. Live F7 detail-mode toggle (switch between Detailed & Compact suffixes instantly without re-querying Lua).
///  3. Clean pooled-button recycling via Clear(tmp) so no stale suffix ever ghosts onto a reused button.
/// </summary>
internal static class TextOverlayTracker
{
    private sealed class Entry
    {
        public TextMeshProUGUI Tmp;
        public string DetailSuffix;
        public string CompactSuffix;
        public string LastWrittenSuffix;
        public bool UseColor;

        public string ActiveSuffix(bool detailMode)
        {
            if (detailMode)
            {
                return !string.IsNullOrEmpty(DetailSuffix) ? DetailSuffix : CompactSuffix;
            }
            return !string.IsNullOrEmpty(CompactSuffix) ? CompactSuffix : DetailSuffix;
        }
    }

    private static readonly Dictionary<IntPtr, Entry> Tracked = new Dictionary<IntPtr, Entry>();

    internal static string StripKnownSuffix(string raw, string knownA, string knownB = null, string knownC = null)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        if (!string.IsNullOrEmpty(knownA) && raw.EndsWith(knownA, StringComparison.Ordinal))
        {
            return raw.Substring(0, raw.Length - knownA.Length);
        }
        if (!string.IsNullOrEmpty(knownB) && raw.EndsWith(knownB, StringComparison.Ordinal))
        {
            return raw.Substring(0, raw.Length - knownB.Length);
        }
        if (!string.IsNullOrEmpty(knownC) && raw.EndsWith(knownC, StringComparison.Ordinal))
        {
            return raw.Substring(0, raw.Length - knownC.Length);
        }
        return raw;
    }

    internal static void Clear(TextMeshProUGUI tmp)
    {
        if (tmp == null) return;
        IntPtr key = IL2CPP.Il2CppObjectBaseToPtrNotNull(tmp);
        if (key == IntPtr.Zero) return;
        if (Tracked.TryGetValue(key, out Entry prev))
        {
            try
            {
                string current = tmp.text ?? "";
                string stripped = StripKnownSuffix(current, prev.LastWrittenSuffix, prev.DetailSuffix, prev.CompactSuffix);
                if (!string.Equals(current, stripped, StringComparison.Ordinal))
                {
                    tmp.text = stripped;
                }
            }
            catch { }
            Tracked.Remove(key);
        }
    }

    internal static bool Apply(TextMeshProUGUI tmp, string detailSuffix, bool useColor, string compactSuffix = null)
    {
        if (tmp == null) return false;
        string effCompact = string.IsNullOrEmpty(compactSuffix) ? detailSuffix : compactSuffix;
        if (string.IsNullOrEmpty(detailSuffix) && string.IsNullOrEmpty(effCompact))
        {
            Clear(tmp);
            return false;
        }

        IntPtr key = IL2CPP.Il2CppObjectBaseToPtrNotNull(tmp);
        if (key == IntPtr.Zero) return false;

        PruneIfLarge();

        Tracked.TryGetValue(key, out Entry prev);
        string current = tmp.text ?? "";
        string baseText = StripKnownSuffix(current, prev?.LastWrittenSuffix, prev?.DetailSuffix, prev?.CompactSuffix);
        baseText = StripKnownSuffix(baseText, detailSuffix, effCompact);

        var entry = new Entry
        {
            Tmp = tmp,
            DetailSuffix = detailSuffix,
            CompactSuffix = effCompact,
            LastWrittenSuffix = null,
            UseColor = useColor
        };
        Tracked[key] = entry;

        if (!ChoiceEffectsPlugin.IsEnabled())
        {
            if (!string.Equals(current, baseText, StringComparison.Ordinal))
            {
                tmp.text = baseText;
            }
            return false;
        }

        string active = entry.ActiveSuffix(ChoiceEffectsPlugin.IsDetailMode());
        if (string.IsNullOrEmpty(active))
        {
            if (!string.Equals(current, baseText, StringComparison.Ordinal))
            {
                tmp.text = baseText;
            }
            return false;
        }

        string desired = baseText + active;
        entry.LastWrittenSuffix = active;
        if (string.Equals(current, desired, StringComparison.Ordinal))
        {
            return false;
        }

        if (useColor)
        {
            tmp.richText = true;
        }
        tmp.text = desired;
        return true;
    }

    internal static void ApplyVisibilityAll(bool enabled)
    {
        ApplyDisplayAll(enabled, ChoiceEffectsPlugin.IsDetailMode());
    }

    internal static void ApplyDisplayAll(bool enabled, bool detailMode)
    {
        if (Tracked.Count == 0) return;

        List<IntPtr> dead = null;
        foreach (var kv in Tracked)
        {
            try
            {
                var entry = kv.Value;
                if (entry.Tmp == null || entry.Tmp.WasCollected || entry.Tmp.Pointer == IntPtr.Zero)
                {
                    (dead ??= new List<IntPtr>()).Add(kv.Key);
                    continue;
                }

                string current = entry.Tmp.text ?? "";
                string baseText = StripKnownSuffix(current, entry.LastWrittenSuffix, entry.DetailSuffix, entry.CompactSuffix);
                if (enabled)
                {
                    string active = entry.ActiveSuffix(detailMode);
                    if (entry.UseColor) entry.Tmp.richText = true;
                    string desired = string.IsNullOrEmpty(active) ? baseText : (baseText + active);
                    entry.LastWrittenSuffix = active;
                    if (!string.Equals(current, desired, StringComparison.Ordinal))
                    {
                        entry.Tmp.text = desired;
                    }
                }
                else
                {
                    entry.LastWrittenSuffix = null;
                    if (!string.Equals(current, baseText, StringComparison.Ordinal))
                    {
                        entry.Tmp.text = baseText;
                    }
                }
            }
            catch
            {
                (dead ??= new List<IntPtr>()).Add(kv.Key);
            }
        }

        if (dead != null)
        {
            foreach (IntPtr k in dead) Tracked.Remove(k);
        }
    }

    private static void PruneIfLarge()
    {
        if (Tracked.Count < 320) return;
        var dead = new List<IntPtr>();
        foreach (var kv in Tracked)
        {
            try
            {
                if (kv.Value.Tmp == null || kv.Value.Tmp.WasCollected || kv.Value.Tmp.Pointer == IntPtr.Zero)
                {
                    dead.Add(kv.Key);
                }
            }
            catch
            {
                dead.Add(kv.Key);
            }
        }
        foreach (IntPtr k in dead) Tracked.Remove(k);
        if (Tracked.Count > 512)
        {
            Tracked.Clear();
        }
    }
}
