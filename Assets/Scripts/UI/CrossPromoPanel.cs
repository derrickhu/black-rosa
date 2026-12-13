using System;
using UnityEngine;
using UnityEngine.UI;

namespace InkLine
{
    /// <summary>
    /// 工作室 15 游矩阵远端热更互推弹窗（墨字防线原生 ModalKit 奶油墨风）：
    /// - 展示目标游戏标题、卖点、专属口令，未来换推其他游戏无需发包；
    /// - 点击主按钮同步复制口令并调用 WX.NavigateToMiniProgram 直跳。
    /// </summary>
    public sealed class CrossPromoPanel : MonoBehaviour
    {
        const float BoardW = 648f;
        const float BoardH = 540f;

        RectTransform _layer;
        RectTransform _stage;
        MatrixCrossPromoRule _rule;

        public static void Show(RectTransform layer, MatrixCrossPromoRule rule)
        {
            if (layer == null || rule == null) return;
            Analytics.CrossPromoClick(rule.target_game_key, rule.slot, rule.creative_id, "open_modal");

            RectTransform dim = null;
            Action close = () =>
            {
                AudioBus.Tap();
                if (dim != null) UnityEngine.Object.Destroy(dim.gameObject);
            };

            dim = ModalKit.Stage(layer, "cross_promo_modal", 0.78f, close, out RectTransform stage);
            var panel = dim.gameObject.AddComponent<CrossPromoPanel>();
            panel._layer = layer;
            panel._stage = stage;
            panel._rule = rule;

            string headTitle = string.IsNullOrEmpty(rule.badge_text) ? "同厂新作" : rule.badge_text;
            string strip = string.IsNullOrEmpty(rule.title) ? "幸运呱同厂精品推荐" : rule.title;
            var board = ModalKit.Shell(stage, BoardW, BoardH, headTitle, null, strip, null, null, close,
                out _, out _, animate: true);

            // 中部暖色卡片：展示游戏简介 + 老玩家专属口令
            var tray = ModalKit.Sliced(board, "tray", "Ui/modal_sub_warm", ModalKit.BorderSub18,
                28f, 156f, BoardW - 56f, 232f, false);

            string desc = string.IsNullOrEmpty(rule.subtitle)
                ? $"{DouyinBridge.HostDisplayName}免下载秒开试玩，不占手机存储空间"
                : rule.subtitle;
            ModalKit.SolidText(tray, "desc", desc, 22, 24f, 22f, BoardW - 104f, 76f,
                ModalKit.TextBody, TextAnchor.MiddleCenter, false);

            string codeTitle = string.IsNullOrEmpty(rule.gift_code)
                ? "免下载即点即玩 · 同厂老友直达"
                : "老玩家专属口令：" + rule.gift_code;
            ModalKit.SolidText(tray, "code_val", codeTitle, 26, 20f, 114f, BoardW - 96f, 44f,
                InkTheme.Hex("B82914"), TextAnchor.MiddleCenter, true);

            string codeHint = string.IsNullOrEmpty(rule.gift_code)
                ? "点击下方按钮直跳体验，随时可切回墨字防线"
                : "点击下方按钮自动复制口令并直跳，进游左上角兑换";
            ModalKit.SolidText(tray, "code_hint", codeHint, 18, 20f, 166f, BoardW - 96f, 36f,
                InkTheme.TextDim, TextAnchor.MiddleCenter, false);

            string cta = string.IsNullOrEmpty(rule.gift_code) ? "立即免下载试玩" : "复制口令并试玩";
            var btn = ModalKit.HexBtn(board, "wide_yellow", (BoardW - 314f) * 0.5f, 418f, cta, () =>
            {
                AudioBus.Tap();
                MatrixCrossPromoService.TriggerJump(rule, (ok, msg) =>
                {
                    if (!ok && (msg == null || msg.IndexOf("cancel", StringComparison.OrdinalIgnoreCase) < 0))
                    {
                        string tip = string.IsNullOrEmpty(rule.gift_code)
                            ? $"{DouyinBridge.HostDisplayName}搜一搜即可免费试玩同厂新作"
                            : "已复制口令 " + rule.gift_code + $"，{DouyinBridge.HostDisplayName}搜目标游戏即可兑换";
                        InkToast.Show(layer, tip);
                    }
                });
                if (dim != null) UnityEngine.Object.Destroy(dim.gameObject);
            }, out _);

            if (btn != null) UiAnim.On(board).Breathe(btn.transform, 0.5f, 0.03f, 1.35f);
        }

        void OnRectTransformDimensionsChange()
        {
            if (_stage != null && _layer != null) ModalKit.FitStage(_stage, _layer);
        }
    }
}
