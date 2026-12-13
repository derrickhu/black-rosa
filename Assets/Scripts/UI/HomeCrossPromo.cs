using UnityEngine;
using UnityEngine.UI;

namespace InkLine
{
    /// <summary>
    /// 墨字防线首页（出征页）右侧热更互推贴纸入口（partial 拆出，零修改 Home.prefab）：
    /// - 100% 由 GameOS 远端规则驱动，默认隐藏；拉到启用规则且玩家过首关后才自然显露；
    /// - 贴在右列新手礼包下方（新手礼包领完则自动上移补位），与左列邮箱对称零遮挡。
    /// </summary>
    public sealed partial class HomeScreen
    {
        Button _crossPromoBtn;
        Text _crossPromoCap;
        bool _crossPromoSubscribed;

        void RefreshCrossPromo()
        {
            if (!_crossPromoSubscribed)
            {
                _crossPromoSubscribed = true;
                MatrixCrossPromoService.Updated -= OnCrossPromoUpdated;
                MatrixCrossPromoService.Updated += OnCrossPromoUpdated;
                MatrixCrossPromoService.Refresh();
            }

            RectTransform sortiePage = _pages != null && _pages.Length > TabSortie ? _pages[TabSortie] : null;
            if (sortiePage == null || _meta == null) return;

            MatrixCrossPromoRule rule = MatrixCrossPromoService.PickActive(_meta);
            if (rule == null)
            {
                if (_crossPromoBtn != null) _crossPromoBtn.gameObject.SetActive(false);
                return;
            }

            EnsureCrossPromoButton(sortiePage);
            if (_crossPromoBtn == null) return;

            _crossPromoBtn.gameObject.SetActive(true);
            PositionCrossPromoButton();

            string label = string.IsNullOrEmpty(rule.badge_text) ? "同厂新作" : rule.badge_text;
            if (label.Length > 4) label = label.Substring(0, 4);
            if (_crossPromoCap != null) _crossPromoCap.text = label;

            _crossPromoBtn.onClick.RemoveAllListeners();
            _crossPromoBtn.onClick.AddListener(() =>
            {
                AudioBus.Tap();
                CrossPromoPanel.Show(_layer, rule);
            });

            RedDot(_crossPromoBtn, true);
            MatrixCrossPromoService.MarkExposed(rule);
        }

        void OnCrossPromoUpdated()
        {
            if (_layer == null)
            {
                MatrixCrossPromoService.Updated -= OnCrossPromoUpdated;
                _crossPromoSubscribed = false;
                return;
            }
            RefreshCrossPromo();
        }

        void EnsureCrossPromoButton(RectTransform page)
        {
            if (_crossPromoBtn != null) return;
            Transform existing = page.Find("cross_promo_act");
            if (existing != null)
            {
                _crossPromoBtn = existing.GetComponent<Button>();
                _crossPromoCap = existing.Find("t")?.GetComponent<Text>();
                if (_crossPromoBtn != null) return;
            }

            var go = new GameObject("cross_promo_act", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(page, false);
            var hit = go.GetComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;

            Sprite iconSpr = InkSprites.Ui("act_event") ?? InkSprites.Ui("skin_lucky");
            var icon = UiKit.Icon(go.transform, iconSpr, Vector2.zero, 62f);
            icon.gameObject.name = "icon";
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            icon.rectTransform.pivot = new Vector2(0.5f, 1f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            icon.rectTransform.sizeDelta = new Vector2(62f, 62f);

            var cap = UiKit.Label(go.transform, "t", "同厂新作", UiKit.ReadSize(16),
                new Vector2(0f, -64f), new Vector2(104f, 20f));
            cap.rectTransform.anchorMin = cap.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            cap.rectTransform.pivot = new Vector2(0.5f, 1f);
            cap.font = UiKit.FontBold;
            cap.fontStyle = FontStyle.Normal;
            cap.color = Color.white;
            cap.alignment = TextAnchor.MiddleCenter;
            cap.alignByGeometry = true;
            cap.horizontalOverflow = HorizontalWrapMode.Overflow;
            cap.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = cap.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.10f, 0.06f, 0.03f, 1f);
            outline.effectDistance = new Vector2(1.3f, -1.3f);

            _crossPromoBtn = btn;
            _crossPromoCap = cap;
        }

        void PositionCrossPromoButton()
        {
            if (_crossPromoBtn == null) return;
            var rt = (RectTransform)_crossPromoBtn.transform;
            float topDesignY = _meta.GiftClaimed ? 332f : 444f;
            // 抖音右列有「桌面」贴纸时自动顺延一格（+112），杜绝双贴纸重叠
            if (_dyDesktopBtn != null && _dyDesktopBtn.gameObject.activeSelf)
                topDesignY += 112f;
            if (HomeReskin.Ready)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(96f, 82f);
                rt.anchoredPosition = new Vector2(HomeReskin.PlaceX(ScreenFit.DesignW - 48f), -HomeReskin.PlaceY(topDesignY));
                rt.localScale = Vector3.one;
                HomeReskin.SeatDot(rt);
            }
            else
            {
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.sizeDelta = new Vector2(96f, 128f);
                rt.anchoredPosition = new Vector2(0f, -topDesignY);
            }
        }
    }
}
