using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace InkLine
{
    /// <summary>
    /// 抖音侧边栏复访每日补给弹窗（奶油墨风 ModalKit，图大于文 + 货币图标芯片）：
    /// - 严格执行抖音官方提审 3 条硬标准：
    ///   1. 仅在 tt.checkScene({ scene: 'sidebar' }) 支持时开放入口；
    ///   2. 严格校验 scene === '021036' && launch_from === 'homepage' && location === 'sidebar_card' 后才可领奖；
    ///   3. 监听 DouyinBridge.StateChanged（来自 tt.onShow），从侧边栏卡片返回后按钮自动翻为「领取奖励」，无需重启。
    /// </summary>
    public sealed class DouyinSidebarPanel : MonoBehaviour
    {
        const float BoardW = 648f;
        const float BoardH = 640f;
        const float StageW = 600f;
        const float StageH = 228f;
        const float TrackW = 600f;
        const float TrackH = 30f;

        MetaProgress _meta;
        Action _changed;
        RectTransform _layer;
        RectTransform _stage;
        RectTransform _board;
        RectTransform _progFill;
        Text _progTitle;
        Button _main;
        Text _mainLabel;

        public static void Show(RectTransform layer, MetaProgress meta, Action changed)
        {
            if (layer == null || meta == null) return;
            RectTransform dim = null;
            Action close = () =>
            {
                AudioBus.Tap();
                if (dim != null) UnityEngine.Object.Destroy(dim.gameObject);
            };

            dim = ModalKit.Stage(layer, "douyin_sidebar_modal", 0.80f, close, out RectTransform stage);
            var panel = dim.gameObject.AddComponent<DouyinSidebarPanel>();
            panel._meta = meta;
            panel._changed = changed;
            panel._layer = layer;
            panel._stage = stage;
            panel.Build(stage, close);
        }

        void OnEnable()
        {
            DouyinBridge.StateChanged += Refresh;
        }

        void OnDisable()
        {
            DouyinBridge.StateChanged -= Refresh;
        }

        void OnRectTransformDimensionsChange()
        {
            if (_stage != null && _layer != null) ModalKit.FitStage(_stage, _layer);
        }

        void Build(RectTransform stage, Action close)
        {
            _board = ModalKit.Shell(stage, BoardW, BoardH, "侧边栏礼", "Ui/chest_gold",
                "从抖音首页侧边栏卡片进入 · 每日领补给", null, null, close, out _, out _, animate: false);

            var rewardStage = ModalKit.Sliced(_board, "reward_stage", "Ui/modal_sub_warm", ModalKit.BorderSub18,
                24f, 150f, StageW, StageH, false);

            // 3 枚 96×96 货币图标芯片（图大于文，0 纯文字奖励墙）
            const float s = 96f, gap = 44f;
            float x0 = Mathf.Round((StageW - (3f * s + 2f * gap)) * 0.5f);
            string[] tones = { ModalKit.InkTone, ModalKit.CurrencyTone, ModalKit.CurrencyTone };
            string[] icons = { "Ui/ico_ink", "Ui/ico_stamina", "Ui/ico_diamond" };
            string[] names = { "灵墨", "体力", "钻石" };
            string[] cnts =
            {
                MetaProgress.DySidebarInk.ToString(),
                MetaProgress.DySidebarStamina.ToString(),
                MetaProgress.DySidebarDiamond.ToString(),
            };
            for (int i = 0; i < 3; i++)
            {
                float sx = x0 + i * (s + gap);
                var slot = ModalKit.ItemSlot(rewardStage, tones[i], 96, sx, 16f,
                    ModalKit.Load(icons[i]), cnts[i], forceNodes: true);
                slot.name = "slot" + i;
                ModalKit.SolidText(rewardStage, "nm" + i, names[i], 16, sx - 12f, 118f, 120f, 24f,
                    ModalKit.TextBody, TextAnchor.MiddleCenter, true);
            }

            // 底部 3 步指引胶囊条
            string[] steps = { "1 点去侧边栏", "2 首页选卡片", "3 回游领补给" };
            const float pillW = 176f, pillH = 44f, pillGap = 14f;
            float px0 = Mathf.Round((StageW - (3f * pillW + 2f * pillGap)) * 0.5f);
            for (int i = 0; i < steps.Length; i++)
            {
                float px = px0 + i * (pillW + pillGap);
                var pill = ModalKit.Sliced(rewardStage, "step" + i, "Ui/modal_rank_row_n", ModalKit.BorderSub16,
                    px, 162f, pillW, pillH, false);
                ModalKit.SolidText(pill, "t", steps[i], 16, 4f, 0f, pillW - 8f, pillH,
                    ModalKit.TextDark, TextAnchor.MiddleCenter, true);
            }

            _progTitle = ModalKit.SolidText(_board, "prog_title", "今日侧边栏复访（0 / 1）", 20, 28f, 404f, 540f, 30f,
                ModalKit.TextDark, TextAnchor.MiddleLeft, true);
            ModalKit.ProgressBar(_board, 24f, 442f, TrackW, TrackH, 0f, "", out _progFill, out _);

            _main = ModalKit.HexBtn(_board, "lg_cyan", 176f, 500f, "前往侧边栏", OnMainTap, out _mainLabel);
            _main.name = "main_action";

            PanelKit.Enlarge(_board);
            PanelKit.Open(_board);
            Refresh();
        }

        void Refresh()
        {
            if (this == null || _meta == null) return;
            bool claimed = _meta.DySidebarClaimedToday;
            bool arrived = DouyinBridge.LaunchedFromSidebar;
            int done = (claimed || arrived) ? 1 : 0;

            if (_progFill != null)
            {
                float w = Mathf.Max(0f, (TrackW - 10f) * done);
                _progFill.sizeDelta = new Vector2(w, TrackH - 10f);
                _progFill.gameObject.SetActive(done > 0);
            }

            if (_progTitle != null)
            {
                _progTitle.text = claimed
                    ? "今日侧边栏复访（1 / 1）· 已领取"
                    : (arrived ? "已从侧边栏进入（1 / 1）· 可领取" : "今日侧边栏复访（0 / 1）");
            }

            if (claimed)
            {
                if (_mainLabel != null) _mainLabel.text = "今日已领";
                ModalKit.SetHexBtnGray(_main, "lg_yellow", "lg_gray", true);
            }
            else if (arrived)
            {
                if (_mainLabel != null) _mainLabel.text = "领取奖励";
                ModalKit.SetHexBtnGray(_main, "lg_yellow", "lg_gray", false);
            }
            else
            {
                if (_mainLabel != null) _mainLabel.text = "前往侧边栏";
                ModalKit.SetHexBtnGray(_main, "lg_cyan", "lg_gray", false);
            }
        }

        void OnMainTap()
        {
            AudioBus.Tap();
            if (_meta.DySidebarClaimedToday)
            {
                InkToast.Show(_layer, "今天已经领过了");
                return;
            }
            if (!DouyinBridge.LaunchedFromSidebar)
            {
                DouyinBridge.NavigateToSidebar((ok, msg) =>
                {
                    if (this == null) return;
                    if (!ok)
                    {
                        InkToast.Show(_layer, "请返回抖音首页侧边栏进入本游戏");
                    }
                    Refresh();
                });
                return;
            }
            if (!_meta.ClaimDySidebar()) return;

            Vector2 from = RewardFly.Local(_layer, _main != null ? _main.transform : transform);
            var pieces = new List<RewardFly.Piece>(3)
            {
                RewardFly.Ink(_layer, MetaProgress.DySidebarInk),
                RewardFly.Stamina(_layer, MetaProgress.DySidebarStamina),
                RewardFly.Diamond(_layer, MetaProgress.DySidebarDiamond),
            };
            InkToast.Show(_layer, $"已领取 灵墨×{MetaProgress.DySidebarInk}、体力×{MetaProgress.DySidebarStamina}、钻石×{MetaProgress.DySidebarDiamond}");
            RewardFly.Play(_layer, from, pieces.ToArray());
            _changed?.Invoke();
            Refresh();
        }
    }
}
