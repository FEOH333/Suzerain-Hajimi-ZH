using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using ChoiceEffects.Core;
using HarmonyLib;
using Il2CppInterop.Runtime;
using TMPro;

namespace ChoiceEffects.Mod;

internal static class ResponseText
{
    private static readonly Dictionary<IntPtr, string> NodeByInstance = new Dictionary<IntPtr, string>();
    private static int _logged;

    internal static void Apply(TemplateConversationResponse self, Choice response)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null || response == null) return;
        try
        {
            string nodeId = response.NodeId;
            IntPtr ptr = IL2CPP.Il2CppObjectBaseToPtrNotNull(self);
            if (!ChoiceEffectsPlugin.Data.TryGet(nodeId, out ChoiceEntry entry))
            {
                NodeByInstance.Remove(ptr);
                TextOverlayTracker.Clear(self.text);
                return;
            }

            NodeByInstance[ptr] = EffectDataset.NormalizeId(nodeId);
            ChoiceEffectsPlugin.RefreshLive();
            ResolvedChoice resolved = ChoiceEffectsPlugin.Resolver.Resolve(nodeId);
            var optsDetail = ChoiceEffectsPlugin.CurrentOptions(detailOverride: true);
            var optsCompact = ChoiceEffectsPlugin.CurrentOptions(detailOverride: false);
            string suffixDetail = SuffixComposer.Compose(resolved, ChoiceEffectsPlugin.Data, optsDetail, out int shown);
            string suffixCompact = SuffixComposer.Compose(resolved, ChoiceEffectsPlugin.Data, optsCompact, out _);
            if (suffixDetail != null || suffixCompact != null)
            {
                bool applied = TextOverlayTracker.Apply(self.text, suffixDetail, optsDetail.UseColor, suffixCompact);
                if (applied && _logged < 8)
                {
                    _logged++;
                    ChoiceEffectsPlugin.Logger?.LogInfo($"{ChoiceEffectsPlugin.Tag} “{EffectFormatter.Clean(entry.Menu, 28)}” + {shown} 条（实时变量 {LiveVariables.LastHits}/{ChoiceEffectsPlugin.Data.Defaults.Count}，未满足条件 {resolved.Hidden}）");
                }
            }
            else
            {
                TextOverlayTracker.Clear(self.text);
            }
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 处理对话选项失败：{ex.Message}");
        }
    }

    internal static void Reapply(TemplateConversationResponse self)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null) return;
        try
        {
            IntPtr ptr = IL2CPP.Il2CppObjectBaseToPtrNotNull(self);
            if (!NodeByInstance.TryGetValue(ptr, out string nodeId)) return;
            if (self.id != null && !string.Equals(EffectDataset.NormalizeId(self.id), nodeId, StringComparison.Ordinal)) return;

            ResolvedChoice resolved = ChoiceEffectsPlugin.Resolver.Resolve(nodeId);
            var optsDetail = ChoiceEffectsPlugin.CurrentOptions(detailOverride: true);
            var optsCompact = ChoiceEffectsPlugin.CurrentOptions(detailOverride: false);
            string suffixDetail = SuffixComposer.Compose(resolved, ChoiceEffectsPlugin.Data, optsDetail, out _);
            string suffixCompact = SuffixComposer.Compose(resolved, ChoiceEffectsPlugin.Data, optsCompact, out _);
            if (suffixDetail != null || suffixCompact != null)
            {
                TextOverlayTracker.Apply(self.text, suffixDetail, optsDetail.UseColor, suffixCompact);
            }
            else
            {
                TextOverlayTracker.Clear(self.text);
            }
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 刷新对话选项失败：{ex.Message}");
        }
    }
}

internal static class PanelText
{
    private static int _logged;

    internal static void ApplyDecisionButtons(DecisionPanel panel)
    {
        if (ChoiceEffectsPlugin.Data == null || panel == null) return;
        var list = panel.instantiatedDecisionOptionButtons;
        if (list != null)
        {
            for (int i = 0; i < list.Count; i++)
            {
                ApplyDecision(list[i], panel, i);
            }
        }
        var children = panel.GetComponentsInChildren<TemplateDecisionOptionButton>(true);
        if (children != null)
        {
            for (int i = 0; i < children.Length; i++)
            {
                ApplyDecision(children[i], panel, -1);
            }
        }
    }

    private static void ApplyDecision(TemplateDecisionOptionButton b, DecisionPanel panel, int position)
    {
        if (b == null) return;
        try
        {
            if (b.currentDecisionData == null || b.currentDecisionOption == null)
            {
                if (panel.currentDecisionData?.DecisionProperties == null) return;
                var options = panel.currentDecisionData.DecisionProperties.Options;
                if (position < 0 || position >= options.Count) return;
                b.currentDecisionData = panel.currentDecisionData;
                b.currentDecisionOption = options[position];
                b.index = position;
            }
            ApplyDecision(b);
        }
        catch { }
    }

    internal static void ApplyAssignment(TemplateAssignmentEntry self)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null) return;
        try
        {
            var data = self.currentEntryData;
            if (data?.NameInDatabase != null && data.AssignmentEntryProperties != null)
            {
                ApplyToTmp(self.title, "assign:" + data.NameInDatabase, data.AssignmentEntryProperties.SelectInstruction, "任命 " + data.NameInDatabase);
            }
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 任命条目处理失败：{ex.Message}");
        }
    }

    internal static void ApplyDecision(TemplateDecisionOptionButton self)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null) return;
        try
        {
            var data = self.currentDecisionData;
            if (data != null && self.currentDecisionOption != null)
            {
                string who = "决策 " + data.NameInDatabase + "#" + self.index;
                ApplyToTmp(self.decisionOptionText, data.NameInDatabase + "#" + self.index, self.currentDecisionOption.Instruction, who);
            }
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 决策选项处理失败：{ex.Message}");
        }
    }

    internal static void ApplyMultipleChoice(TemplateMultipleChoiceOption self)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null) return;
        try
        {
            var data = self.currentChoiceData;
            if (data?.MultipleChoiceOptionProperties != null)
            {
                ApplyToTmp(self.title, data.NameInDatabase, data.MultipleChoiceOptionProperties.Instruction, "多选 " + data.NameInDatabase);
            }
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 多选选项处理失败：{ex.Message}");
        }
    }

    internal static void ApplyCarousel(TemplateCarouselChoiceOption self)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null) return;
        try
        {
            var data = self.selectedChoiceData;
            if (data?.CarouselChoiceOptionProperties != null)
            {
                ApplyToTmp(self.carouselText ?? self.description, data.NameInDatabase, data.CarouselChoiceOptionProperties.Instruction, "轮播 " + data.NameInDatabase);
            }
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 轮播选项处理失败：{ex.Message}");
        }
    }

    private static void ApplyToTmp(TextMeshProUGUI tmp, string key, string instruction, string who)
    {
        if (tmp == null) return;
        ChoiceEffectsPlugin.RefreshLive();
        var opts = ChoiceEffectsPlugin.CurrentOptions();

        string suffixDetail;
        string suffixCompact;
        if (ChoiceEffectsPlugin.Data.Rules.Panel.TryGetValue(key, out RulePack pack))
        {
            var vis = ChoiceEffectsPlugin.Resolver.Visible(pack);
            suffixDetail = SuffixComposer.FromRuleItems(vis, ChoiceEffectsPlugin.Data, opts, 8);
            suffixCompact = SuffixComposer.FromRuleItems(vis, ChoiceEffectsPlugin.Data, opts, 4);
        }
        else if (!string.IsNullOrEmpty(instruction))
        {
            suffixDetail = SuffixComposer.FromInstruction(instruction, ChoiceEffectsPlugin.Data, opts);
            suffixCompact = suffixDetail;
        }
        else
        {
            TextOverlayTracker.Clear(tmp);
            return;
        }

        if (suffixDetail == null)
        {
            TextOverlayTracker.Clear(tmp);
            return;
        }

        string sizedDetail = opts.UseColor ? $" <size={ChoiceEffectsPlugin.FontSizePercent()}%>{suffixDetail}</size>" : (" " + suffixDetail);
        string sizedCompact = opts.UseColor ? $" <size={ChoiceEffectsPlugin.FontSizePercent()}%>{suffixCompact}</size>" : (" " + suffixCompact);
        if (TextOverlayTracker.Apply(tmp, sizedDetail, opts.UseColor, sizedCompact) && _logged < 8)
        {
            _logged++;
            ChoiceEffectsPlugin.Logger?.LogInfo($"{ChoiceEffectsPlugin.Tag} {who}：{Regex.Replace(suffixDetail, "<[^>]+>", "")}");
        }
    }
}

internal static class EventText
{
    private static int _logged;

    internal static void ApplyButton(TemplateInteractionButton self, StoryFragmentData data)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null) return;
        if (!ChoiceEffectsPlugin.IsShowEventEffectsConfigured() || data == null)
        {
            TextOverlayTracker.Clear(self.titleText);
            return;
        }
        try
        {
            DecisionData dec = data.TryCast<DecisionData>();
            if (dec?.StoryFragmentProperties != null)
            {
                string who = "事件按钮 " + (dec.NameInDatabase ?? "?");
                ApplyEvent(self.titleText, dec.StoryFragmentProperties.OnStoryFragmentBeginInstruction, dec.StoryFragmentProperties.OnStoryFragmentEndInstruction, who, small: true);
            }
            else
            {
                TextOverlayTracker.Clear(self.titleText);
            }
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 事件按钮处理失败：{ex.Message}");
        }
    }

    internal static void ApplyPanel(DecisionPanel self, DecisionData data)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null) return;
        if (!ChoiceEffectsPlugin.IsShowEventEffectsConfigured() || data == null)
        {
            TextOverlayTracker.Clear(self.decisionTitleText);
            return;
        }
        try
        {
            if (data.StoryFragmentProperties != null)
            {
                string who = "决议面板 " + (data.NameInDatabase ?? "?");
                ApplyEvent(self.decisionTitleText, data.StoryFragmentProperties.OnStoryFragmentBeginInstruction, data.StoryFragmentProperties.OnStoryFragmentEndInstruction, who, small: false);
            }
            else
            {
                TextOverlayTracker.Clear(self.decisionTitleText);
            }
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 决议面板处理失败：{ex.Message}");
        }
    }

    private static void ApplyEvent(TextMeshProUGUI tmp, string begin, string end, string who, bool small)
    {
        if (tmp == null) return;
        var opts = ChoiceEffectsPlugin.CurrentOptions();
        string s1 = SuffixComposer.FromInstruction(begin, ChoiceEffectsPlugin.Data, opts);
        string s2 = SuffixComposer.FromInstruction(end, ChoiceEffectsPlugin.Data, opts, "结束时");
        string combined = (s1 != null && s2 != null) ? (s1 + " " + s2) : (s1 ?? s2);
        if (combined == null)
        {
            TextOverlayTracker.Clear(tmp);
            return;
        }

        string payload = (small && opts.UseColor)
            ? $" <size={ChoiceEffectsPlugin.FontSizePercent()}%>{combined}</size>"
            : (" " + combined);

        if (TextOverlayTracker.Apply(tmp, payload, opts.UseColor) && _logged < 8)
        {
            _logged++;
            ChoiceEffectsPlugin.Logger?.LogInfo($"{ChoiceEffectsPlugin.Tag} {who}：{Regex.Replace(combined, "<[^>]+>", "")}");
        }
    }
}

internal static class RuleText
{
    private static int _logged;

    internal static void DecreeRow(TemplateDecree self, DecreeData decree)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null || decree?.NameInDatabase == null) return;
        try
        {
            if (!ChoiceEffectsPlugin.Data.Rules.Decrees.TryGetValue(decree.NameInDatabase, out DecreeRule rule))
            {
                TextOverlayTracker.Clear(self.decreeTitle);
                return;
            }
            ChoiceEffectsPlugin.RefreshLive();
            var opts = ChoiceEffectsPlugin.CurrentOptions();
            var vis = ChoiceEffectsPlugin.Resolver.Visible(rule.Pack);
            string textDetail = SuffixComposer.FromRuleItems(vis, ChoiceEffectsPlugin.Data, opts, 6);
            string textCompact = SuffixComposer.FromRuleItems(vis, ChoiceEffectsPlugin.Data, opts, 3);
            if (textDetail == null)
            {
                TextOverlayTracker.Clear(self.decreeTitle);
                return;
            }

            string payloadDetail = opts.UseColor ? $" <size={ChoiceEffectsPlugin.FontSizePercent()}%>{textDetail}</size>" : (" " + textDetail);
            string payloadCompact = opts.UseColor ? $" <size={ChoiceEffectsPlugin.FontSizePercent()}%>{textCompact}</size>" : (" " + textCompact);
            if (TextOverlayTracker.Apply(self.decreeTitle, payloadDetail, opts.UseColor, payloadCompact) && _logged < 8)
            {
                _logged++;
                ChoiceEffectsPlugin.Logger?.LogInfo($"{ChoiceEffectsPlugin.Tag} 法令「{rule.Title}」：{Regex.Replace(textDetail, "<[^>]+>", "")}");
            }
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 法令行处理失败：{ex.Message}");
        }
    }

    internal static void DecreeDetails(DecreeDetailsPage self, DecreeData decree)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null || decree?.NameInDatabase == null) return;
        try
        {
            if (!ChoiceEffectsPlugin.Data.Rules.Decrees.TryGetValue(decree.NameInDatabase, out DecreeRule rule))
            {
                TextOverlayTracker.Clear(self.decreeDetailsDescription);
                return;
            }
            ChoiceEffectsPlugin.RefreshLive();
            var opts = ChoiceEffectsPlugin.CurrentOptions();
            string text = SuffixComposer.FromRuleItems(ChoiceEffectsPlugin.Resolver.Visible(rule.Pack), ChoiceEffectsPlugin.Data, opts, 16);
            if (text == null)
            {
                TextOverlayTracker.Clear(self.decreeDetailsDescription);
                return;
            }

            string payload = "\n" + SuffixComposer.Color("隐藏数值：", "#9fb7c9", opts) + text;
            TextOverlayTracker.Apply(self.decreeDetailsDescription, payload, opts.UseColor);
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 法令详情处理失败：{ex.Message}");
        }
    }

    internal static void Bill(BillPanel self, BillData bill)
    {
        if (ChoiceEffectsPlugin.Data == null || self == null || bill?.NameInDatabase == null) return;
        try
        {
            if (!ChoiceEffectsPlugin.Data.Rules.Bills.TryGetValue(bill.NameInDatabase, out BillRule rule))
            {
                TextOverlayTracker.Clear(self.billDescriptionText);
                return;
            }
            ChoiceEffectsPlugin.RefreshLive();
            var opts = ChoiceEffectsPlugin.CurrentOptions();
            string signTxt = SuffixComposer.FromRuleItems(ChoiceEffectsPlugin.Resolver.Visible(rule.Sign), ChoiceEffectsPlugin.Data, opts, 10);
            string vetoTxt = SuffixComposer.FromRuleItems(ChoiceEffectsPlugin.Resolver.Visible(rule.Veto), ChoiceEffectsPlugin.Data, opts, 10);
            if (signTxt == null && vetoTxt == null)
            {
                TextOverlayTracker.Clear(self.billDescriptionText);
                return;
            }

            string body = (signTxt != null ? SuffixComposer.Color("签署：", "#9fb7c9", opts) + signTxt : "")
                        + (signTxt != null && vetoTxt != null ? "   " : "")
                        + (vetoTxt != null ? SuffixComposer.Color("否决：", "#9fb7c9", opts) + vetoTxt : "");
            TextOverlayTracker.Apply(self.billDescriptionText, "\n" + body, opts.UseColor);
        }
        catch (Exception ex)
        {
            ChoiceEffectsPlugin.Logger?.LogWarning($"{ChoiceEffectsPlugin.Tag} 法案处理失败：{ex.Message}");
        }
    }
}

// ============================================================================
// Harmony Patches — Priority.Last ensures localization runs before suffix append
// ============================================================================

[HarmonyPatch(typeof(TemplateConversationResponse), "Setup")]
internal static class ResponseSetupPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateConversationResponse __instance, Choice response) => ResponseText.Apply(__instance, response);
}

[HarmonyPatch(typeof(TemplateConversationResponse), "SetLocalizableTexts")]
internal static class ResponseLocalizePatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateConversationResponse __instance) => ResponseText.Reapply(__instance);
}

[HarmonyPatch(typeof(TemplateAssignmentEntry), "Setup")]
internal static class AssignmentEntryPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateAssignmentEntry __instance) => PanelText.ApplyAssignment(__instance);
}

[HarmonyPatch(typeof(TemplateDecisionOptionButton), "SetLocalizableTexts")]
internal static class DecisionOptionLocalizePatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateDecisionOptionButton __instance) => PanelText.ApplyDecision(__instance);
}

[HarmonyPatch(typeof(DecisionPanel), "Setup")]
internal static class DecisionPanelPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(DecisionPanel __instance, DecisionData decisionData)
    {
        EventText.ApplyPanel(__instance, decisionData);
        PanelText.ApplyDecisionButtons(__instance);
    }
}

[HarmonyPatch(typeof(TemplateMultipleChoiceOption), "Setup")]
internal static class MultipleChoicePatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateMultipleChoiceOption __instance) => PanelText.ApplyMultipleChoice(__instance);
}

[HarmonyPatch(typeof(TemplateMultipleChoiceOption), "SetLocalizableTexts")]
internal static class MultipleChoiceLocalizePatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateMultipleChoiceOption __instance) => PanelText.ApplyMultipleChoice(__instance);
}

[HarmonyPatch(typeof(TemplateCarouselChoiceOption), "Setup")]
internal static class CarouselOptionPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateCarouselChoiceOption __instance) => PanelText.ApplyCarousel(__instance);
}

[HarmonyPatch(typeof(TemplateCarouselChoiceOption), "OnCarouselChanged")]
internal static class CarouselChangedPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateCarouselChoiceOption __instance) => PanelText.ApplyCarousel(__instance);
}

[HarmonyPatch(typeof(TemplateInteractionButton), "Setup", new[] { typeof(StoryFragmentData), typeof(TokenInteractionPanel.InteractionButtonIcons) })]
internal static class InteractionButtonPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateInteractionButton __instance, StoryFragmentData storyFragmentData) => EventText.ApplyButton(__instance, storyFragmentData);
}

[HarmonyPatch(typeof(TemplateInteractionButton), "SetLocalizableTexts")]
internal static class InteractionButtonLocalizePatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateInteractionButton __instance) => EventText.ApplyButton(__instance, __instance.storyFragmentData);
}

[HarmonyPatch(typeof(TemplateDecree), "Setup")]
internal static class DecreeRowPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(TemplateDecree __instance, DecreeData decreeData) => RuleText.DecreeRow(__instance, decreeData);
}

[HarmonyPatch(typeof(DecreeDetailsPage), "Setup")]
internal static class DecreeDetailsPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(DecreeDetailsPage __instance, DecreeData decreeData) => RuleText.DecreeDetails(__instance, decreeData);
}

[HarmonyPatch(typeof(BillPanel), "Setup")]
internal static class BillPanelPatch
{
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void Postfix(BillPanel __instance, BillData billData) => RuleText.Bill(__instance, billData);
}
