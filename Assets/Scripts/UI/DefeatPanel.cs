using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace InkLine
{
    public sealed class DefeatArgs
    {
        public int Stage;
        public bool Hard;
        public float Progress;
        public int RetryCost;
        public bool CanRetry;
        public List<Advice> Advice;
        public Action Retry;
        public Action<int> Improve;   // 去首页的哪个页签
        public Action Home;
    }

    // 失败页：先放 DefeatFx 那段倒下的动画，再把进度、提升建议、再来一次依次弹出来。
    // 口径是「差一点 + 有办法变强」，别让人看完只剩挫败感。
    public sealed class DefeatPanel : MonoBehaviour
    {
        UiAnim _anim;
        RectTransform _root;

        public RectTransform Root => _root;

        public static DefeatPanel Show(RectTransform layer, DefeatArgs a)
        {
            var dim = UiKit.Dimmer(layer);
            dim.GetComponent<Image>().color = new Color(0.07f, 0.06f, 0.06f, 0f);
            var p = dim.gameObject.AddComponent<DefeatPanel>();
            p._root = dim;
            p._anim = UiAnim.On(p);
            ResultKit.SkipCatcher(dim, () => { if (p._anim.Playing) p._anim.Finish(); });
            var stage = ResultKit.Group(dim, "stage", Vector2.zero, new Vector2(ScreenFit.DesignW, ScreenFit.DesignH));
            float t = DefeatFx.Play(dim, stage, p._anim);
            p.Build(stage, a, t);
            AudioBus.Sweep(dim);
            return p;
        }

        void Build(RectTransform stage, DefeatArgs a, float at)
        {
            int pct = Mathf.Clamp(Mathf.RoundToInt(a.Progress * 100f), 1, 99);

            var sub = UiKit.Label(stage, "sub", (a.Hard ? "精英 · " : "") + $"第 {a.Stage + 1} 关", 28,
                new Vector2(0f, 70f), new Vector2(560f, 40f));
            sub.color = InkTheme.Hex("D8CFC4");
            _anim.Fade(sub, at - 0.3f, 0.3f, 0f, 1f);

            var prog = ResultKit.Group(stage, "prog", new Vector2(0f, 16f), new Vector2(520f, 60f));
            var pl = UiKit.Label(prog, "l", "进度", 26, new Vector2(-222f, 0f), new Vector2(80f, 40f));
            pl.color = InkTheme.Hex("EDE8DF");
            var fill = ResultKit.Bar(prog, new Vector2(20f, 0f), 340f, 30f, InkTheme.Hex("F58A34"));
            var pv = UiKit.Label(prog, "v", "0%", 30, new Vector2(232f, 0f), new Vector2(90f, 40f));
            UiKit.Bold(pv);
            pv.color = InkTheme.Hex("F6BE3C");
            float k0 = a.Progress;
            _anim.Pop(prog, at, 0.3f)
                 .Tween(at + 0.2f, 0.7f, k => ResultKit.SetBar(fill, k0 * Ease.OutCubic(k)))
                 .CountUp(pv, 0, pct, at + 0.2f, 0.7f, "{0}%", AudioBus.CountTick);

            var head = UiKit.Label(stage, "tip", "提升以下能力，下次更稳", 30, new Vector2(0f, -46f), new Vector2(560f, 44f));
            UiKit.Bold(head);
            head.color = InkTheme.Hex("FFE7B8");
            _anim.Fade(head, at + 0.5f, 0.3f, 0f, 1f);

            float t = BuildAdvice(stage, a, at + 0.65f);
            BuildButtons(stage, a, t);
        }

        float BuildAdvice(RectTransform stage, DefeatArgs a, float at)
        {
            List<Advice> list = a.Advice ?? new List<Advice>();
            int n = list.Count;
            // UiKit.Label 对 <28 号字会 +4 放大；给足卡片宽高与纵向留白，2 张宽排、3 张略收，杜绝标题/说明/缺口/按钮重叠。
            float w = n <= 2 ? 248f : 212f;
            float gap = n <= 2 ? 24f : 14f;
            const float H = 286f;
            float span = n * w + Mathf.Max(0, n - 1) * gap;
            for (int i = 0; i < n; i++)
            {
                Advice ad = list[i];
                float x = -span * 0.5f + w * 0.5f + i * (w + gap);
                var card = ResultKit.Group(stage, "adv" + i, new Vector2(x, -216f), new Vector2(w, H));
                UiKit.Stroke(card, "bg", Vector2.zero, new Vector2(w, H), Pin.Center, 5f,
                    fill: ad.Ready ? InkTheme.Hex("FFF6E2") : InkTheme.CardFace, radius: 26f);
                if (ad.Icon != null) UiKit.Icon(card, ad.Icon, new Vector2(0f, 96f), 68f);
                int titleLen = ad.Title != null ? ad.Title.Length : 0;
                int titleSz = n >= 3 && titleLen >= 6 ? 18 : titleLen >= 6 ? 20 : 21;
                var title = UiKit.Label(card, "t", ad.Title, titleSz, new Vector2(0f, 38f), new Vector2(w - 20f, 34f));
                UiKit.Bold(title);
                var line = UiKit.Label(card, "l", ad.Line, 15, new Vector2(0f, -4f), new Vector2(w - 24f, 48f));
                line.horizontalOverflow = HorizontalWrapMode.Wrap;
                line.lineSpacing = 1.05f;
                line.color = InkTheme.TextMid;

                bool hasBtn = ad.Tab >= 0 && a.Improve != null;
                var need = UiKit.Label(card, "n", ad.Need, 16, new Vector2(0f, hasBtn ? -50f : -80f), new Vector2(w - 20f, 28f));
                need.color = ad.Ready ? InkTheme.Accel : InkTheme.Rose;
                UiKit.Bold(need);

                if (hasBtn)
                {
                    int tab = ad.Tab;
                    string kind = ad.Ready ? "sm_yellow" : "sm_gray";
                    var slot = ResultKit.Group(card, "go", new Vector2(0f, -102f), new Vector2(132f, 51f));
                    ModalKit.HexBtn(slot, kind, 0f, 0f, "去提升", () => a.Improve(tab), out _);
                }
                float t0 = at + i * 0.12f;
                _anim.Pop(card, t0, 0.34f).At(t0 + 0.05f, AudioBus.Tap);
                if (ad.Ready && hasBtn) _anim.Breathe(card, t0 + 0.5f, 0.025f, 1.2f);
            }
            return at + n * 0.12f + 0.3f;
        }

        void BuildButtons(RectTransform stage, DefeatArgs a, float at)
        {
            var g = ResultKit.Group(stage, "retry", new Vector2(0f, -414f), new Vector2(314f, 80f));
            string retryKind = a.CanRetry ? "wide_yellow" : "wide_gray";
            var btn = ModalKit.HexBtn(g, retryKind, 0f, 0f, "再来一次", () =>
            {
                if (a.CanRetry) a.Retry?.Invoke();
                else AudioBus.Deny();
            }, out _);
            ModalKit.SetStaminaBtnLabel(btn, retryKind, "再来一次", a.RetryCost);
            if (!a.CanRetry) ModalKit.SetHexBtnGray(btn, "wide_yellow", "wide_gray", true);
            _anim.Pop(g, at, 0.34f);
            if (a.CanRetry) _anim.Breathe(g, at + 0.4f, 0.04f, 1.3f);

            var hg = ResultKit.Group(stage, "home", new Vector2(0f, -502f), new Vector2(176f, 63f));
            ModalKit.HexBtn(hg, "md_gray", 0f, 0f, "回首页", () => a.Home?.Invoke(), out _);
            _anim.Pop(hg, at + 0.12f, 0.3f);
        }
    }
}
