using UnityEngine;
using UnityEngine.UI;

namespace InkLine
{
    /// <summary>
    /// 抖音首页合规入口（partial 拆分，零修改 Home.prefab）：
    /// - 抖音端彻底隐藏微信「游戏圈」入口（SideClub）；
    /// - 在原游戏圈贴纸位（左 y=332）展示「侧边栏」入口（严格仅当 tt.checkScene({ scene: 'sidebar' }) 支持时展示）；
    /// - 在右列展示「桌面」入口（Android + iOS 全端支持，未领完前挂红点角标）；
    /// - 监听 DouyinBridge.StateChanged，checkScene / onShow 返回后即时刷新显隐与红点。
    /// </summary>
    public sealed partial class HomeScreen
    {
        Button _dySidebarBtn;
        Button _dyDesktopBtn;
        bool _dySubscribed;

        void RefreshDouyinEntries()
        {
            if (!_dySubscribed)
            {
                _dySubscribed = true;
                DouyinBridge.StateChanged -= OnDouyinStateChanged;
                DouyinBridge.StateChanged += OnDouyinStateChanged;
            }

            RectTransform sortiePage = _pages != null && _pages.Length > TabSortie ? _pages[TabSortie] : null;
            if (sortiePage == null || _meta == null) return;

            bool isDy = DouyinBridge.IsDouyin;

            // 微信「游戏圈」入口在抖音端彻底隐藏，非抖音端保持可见
            if (_view != null && _view.SideActs != null && _view.SideActs.Length > SideClub && _view.SideActs[SideClub] != null)
            {
                _view.SideActs[SideClub].gameObject.SetActive(!isDy);
            }

            if (!isDy)
            {
                if (_dySidebarBtn != null) _dySidebarBtn.gameObject.SetActive(false);
                if (_dyDesktopBtn != null) _dyDesktopBtn.gameObject.SetActive(false);
                RefreshCrossPromo();
                return;
            }

            // 1. 侧边栏入口：严格按 tt.checkScene({ scene: 'sidebar' }) 决定是否展示
            bool showSidebar = DouyinBridge.SidebarSupported;
            if (showSidebar)
            {
                EnsureDouyinSticker(sortiePage, ref _dySidebarBtn, "dy_sidebar_act", "侧边栏", "Ui/chest_gold");
                if (_dySidebarBtn != null)
                {
                    _dySidebarBtn.gameObject.SetActive(true);
                    PositionDouyinSticker(_dySidebarBtn, false, 332f);
                    _dySidebarBtn.onClick.RemoveAllListeners();
                    _dySidebarBtn.onClick.AddListener(() =>
                    {
                        AudioBus.Tap();
                        DouyinSidebarPanel.Show(_layer, _meta, AfterReward);
                    });
                    RedDot(_dySidebarBtn, !_meta.DySidebarClaimedToday);
                }
            }
            else if (_dySidebarBtn != null)
            {
                _dySidebarBtn.gameObject.SetActive(false);
            }

            // 2. 添加到桌面入口：Android + iOS 全端支持，位于右列（新手礼包下方，领完后自动上移）
            EnsureDouyinSticker(sortiePage, ref _dyDesktopBtn, "dy_desktop_act", "桌面", "Ui/chest_silver");
            if (_dyDesktopBtn != null)
            {
                _dyDesktopBtn.gameObject.SetActive(true);
                float desktopY = _meta.GiftClaimed ? 332f : 444f;
                PositionDouyinSticker(_dyDesktopBtn, true, desktopY);
                _dyDesktopBtn.onClick.RemoveAllListeners();
                _dyDesktopBtn.onClick.AddListener(() =>
                {
                    AudioBus.Tap();
                    DouyinDesktopPanel.Show(_layer, _meta, AfterReward);
                });
                RedDot(_dyDesktopBtn, !_meta.DyDesktopClaimed);
            }

            // 抖音/微信状态变化时联动刷新同厂互推（自动过滤非本端 AppID 并在右列错位防重叠）
            RefreshCrossPromo();
        }

        void OnDouyinStateChanged()
        {
            if (_layer == null)
            {
                DouyinBridge.StateChanged -= OnDouyinStateChanged;
                _dySubscribed = false;
                return;
            }
            RefreshDouyinEntries();
        }

        void PositionDouyinEntries()
        {
            if (_dySidebarBtn != null && _dySidebarBtn.gameObject.activeSelf)
                PositionDouyinSticker(_dySidebarBtn, false, 332f);
            if (_dyDesktopBtn != null && _dyDesktopBtn.gameObject.activeSelf && _meta != null)
            {
                float desktopY = _meta.GiftClaimed ? 332f : 444f;
                PositionDouyinSticker(_dyDesktopBtn, true, desktopY);
            }
        }

        static void EnsureDouyinSticker(RectTransform page, ref Button slot, string objName, string label, string iconPath)
        {
            if (slot != null) return;
            Transform existing = page.Find(objName);
            if (existing != null)
            {
                slot = existing.GetComponent<Button>();
                if (slot != null) return;
            }

            var go = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(page, false);
            var hit = go.GetComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;

            Sprite iconSpr = InkSprites.Load(iconPath) ?? InkSprites.Ui("act_event");
            var icon = UiKit.Icon(go.transform, iconSpr, Vector2.zero, 62f);
            icon.gameObject.name = "icon";
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            icon.rectTransform.pivot = new Vector2(0.5f, 1f);
            icon.rectTransform.anchoredPosition = Vector2.zero;
            icon.rectTransform.sizeDelta = new Vector2(62f, 62f);

            var cap = UiKit.Label(go.transform, "t", label, UiKit.ReadSize(16),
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

            slot = btn;
        }

        static void PositionDouyinSticker(Button btn, bool onRight, float topDesignY)
        {
            if (btn == null) return;
            var rt = (RectTransform)btn.transform;
            if (HomeReskin.Ready)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(96f, 82f);
                float designX = onRight ? (ScreenFit.DesignW - 48f) : 48f;
                rt.anchoredPosition = new Vector2(HomeReskin.PlaceX(designX), -HomeReskin.PlaceY(topDesignY));
                rt.localScale = Vector3.one;
                HomeReskin.SeatDot(rt);
            }
            else
            {
                float edge = onRight ? 1f : 0f;
                rt.anchorMin = rt.anchorMax = new Vector2(edge, 1f);
                rt.pivot = new Vector2(edge, 0.5f);
                rt.sizeDelta = new Vector2(96f, 128f);
                rt.anchoredPosition = new Vector2(0f, -topDesignY);
            }
        }
    }
}
