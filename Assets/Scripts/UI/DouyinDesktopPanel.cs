using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace InkLine
{
    /// <summary>
    /// 抖音「添加到桌面」快捷方式福利弹窗（Android + iOS 全端支持，含 21500 手势兜底）：
    /// - 奶油墨风 ModalKit 壳体 + 3 枚 96×96 物品芯片（灵墨×300 / 钻石×30 / 银宝箱×1）；
    /// - 按钮挂载 DouyinBridge.BindAddShortcutGesture，按下即预装填原生手势回调规避 21500 错误；
    /// - 订阅 DouyinBridge.StateChanged，完成添加或 onShow 检出已存在后立即翻为「领取奖励」。
    /// </summary>
    public sealed class DouyinDesktopPanel : MonoBehaviour
    {
        const float BoardW = 648f;
        const float BoardH = 612f;
        const float StageW = 600f;
        const float StageH = 210f;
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

            dim = ModalKit.Stage(layer, "douyin_desktop_modal", 0.80f, close, out RectTransform stage);
            var panel = dim.gameObject.AddComponent<DouyinDesktopPanel>();
            panel._meta = meta;
            panel._changed = changed;
            panel._layer = layer;
            panel._stage = stage;
            panel.Build(stage, close);
        }

        void OnEnable()
        {
            DouyinBridge.StateChanged += Refresh;
            DouyinBridge.CheckShortcut();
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
            _board = ModalKit.Shell(stage, BoardW, BoardH, "添加桌面", "Ui/chest_silver",
                "将墨字防线加到手机桌面 · 秒开领好礼", null, null, close, out _, out _, animate: false);

            var rewardStage = ModalKit.Sliced(_board, "reward_stage", "Ui/modal_sub_warm", ModalKit.BorderSub18,
                24f, 150f, StageW, StageH, false);

            const float s = 96f, gap = 44f;
            float x0 = Mathf.Round((StageW - (3f * s + 2f * gap)) * 0.5f);
            string[] tones = { ModalKit.InkTone, ModalKit.CurrencyTone, "blue" };
            string[] icons = { "Ui/ico_ink", "Ui/ico_diamond", "Ui/chest_silver" };
            string[] names = { "灵墨", "钻石", "银宝箱" };
            string[] cnts =
            {
                MetaProgress.DyDesktopInk.ToString(),
                MetaProgress.DyDesktopDiamond.ToString(),
                "1",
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

            ModalKit.SolidText(rewardStage, "tip", "添加桌面图标后下次一点直达防线，领一次性大礼", 16,
                24f, 156f, StageW - 48f, 40f, ModalKit.TextMuted, TextAnchor.MiddleCenter, false);

            _progTitle = ModalKit.SolidText(_board, "prog_title", "桌面快捷方式（未添加）", 20, 28f, 384f, 540f, 30f,
                ModalKit.TextDark, TextAnchor.MiddleLeft, true);
            ModalKit.ProgressBar(_board, 24f, 422f, TrackW, TrackH, 0f, "", out _progFill, out _);

            _main = ModalKit.HexBtn(_board, "lg_cyan", 176f, 476f, "添加到桌面", OnMainTap, out _mainLabel);
            _main.name = "main_action";

            PanelKit.Enlarge(_board);
            PanelKit.Open(_board);
            Refresh();
        }

        void Refresh()
        {
            if (this == null || _meta == null) return;
            bool claimed = _meta.DyDesktopClaimed;
            bool added = DouyinBridge.ShortcutAdded;
            int done = (claimed || added) ? 1 : 0;

            if (_progFill != null)
            {
                float w = Mathf.Max(0f, (TrackW - 10f) * done);
                _progFill.sizeDelta = new Vector2(w, TrackH - 10f);
                _progFill.gameObject.SetActive(done > 0);
            }

            if (_progTitle != null)
            {
                _progTitle.text = claimed
                    ? "桌面快捷方式（已添加 · 已领取）"
                    : (added ? "桌面快捷方式（已添加 · 可领取）" : "桌面快捷方式（未添加）");
            }

            if (claimed)
            {
                if (_mainLabel != null) _mainLabel.text = "已领取";
                ModalKit.SetHexBtnGray(_main, "lg_yellow", "lg_gray", true);
            }
            else if (added)
            {
                if (_mainLabel != null) _mainLabel.text = "领取奖励";
                ModalKit.SetHexBtnGray(_main, "lg_yellow", "lg_gray", false);
            }
            else
            {
                if (_mainLabel != null) _mainLabel.text = "添加到桌面";
                ModalKit.SetHexBtnGray(_main, "lg_cyan", "lg_gray", false);
                if (_main != null)
                    DouyinBridge.BindAddShortcutGesture(_main.GetComponent<RectTransform>(), OnShortcutResult);
            }
        }

        void OnMainTap()
        {
            AudioBus.Tap();
            if (_meta.DyDesktopClaimed)
            {
                InkToast.Show(_layer, "桌面奖励已经领过了");
                return;
            }
            if (!DouyinBridge.ShortcutAdded)
            {
                DouyinBridge.AddShortcut(OnShortcutResult);
                return;
            }
            ClaimReward();
        }

        void OnShortcutResult(bool ok, string msg)
        {
            if (this == null) return;
            if (ok)
            {
                InkToast.Show(_layer, "已添加到桌面，点击即可领取奖励");
                Refresh();
                return;
            }
            if (msg == "gesture_retry")
            {
                InkToast.Show(_layer, "请再轻点一次按钮完成添加");
            }
            else if (!string.IsNullOrEmpty(msg) && msg.IndexOf("cancel", StringComparison.OrdinalIgnoreCase) < 0)
            {
                InkToast.Show(_layer, "请在系统提示中确认添加到桌面");
            }
            Refresh();
        }

        void ClaimReward()
        {
            if (!_meta.ClaimDyDesktop(out int slot)) return;
            int shownInk = MetaProgress.DyDesktopInk;
            string chestName = ChestCatalog.Get(MetaProgress.DyDesktopChest).Name;
            string where;
            if (slot >= 0) where = chestName + "已放进宝箱位";
            else if (slot == -3)
            {
                shownInk += ChestCatalog.InkAvg(MetaProgress.DyDesktopChest);
                where = chestName + "换成灵墨";
            }
            else where = "宝箱位满了，选个位置放下";

            Vector2 from = RewardFly.Local(_layer, _main != null ? _main.transform : transform);
            var pieces = new List<RewardFly.Piece>(3)
            {
                RewardFly.Ink(_layer, shownInk),
                RewardFly.Diamond(_layer, MetaProgress.DyDesktopDiamond),
            };
            if (slot >= 0) pieces.Add(RewardFly.Chest(_layer, MetaProgress.DyDesktopChest, slot));
            InkToast.Show(_layer, $"已领取 灵墨×{MetaProgress.DyDesktopInk}、钻石×{MetaProgress.DyDesktopDiamond}，{where}");
            RewardFly.Play(_layer, from, pieces.ToArray());
            _changed?.Invoke();
            Refresh();
            if (slot == -1) ChestOverflowView.Show(_layer, _meta, _changed);
        }
    }
}
