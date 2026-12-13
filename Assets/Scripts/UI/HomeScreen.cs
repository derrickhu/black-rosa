using System;
using UnityEngine;
using UnityEngine.UI;

namespace InkLine
{
    // 首页：常驻顶栏 + 五段底栏（字卡 / 炮台 / 出征 / 道具 / 副本）。
    // 有 Prefabs/Home 就只绑定；没有才走下面那套临时代码搭壳。
    public sealed partial class HomeScreen
    {
        public const int TabForge = 0;
        public const int TabSortie = 1;
        public const int TabSpell = 2;
        public const int TabDungeon = 3;
        // 后加的，编号接在最后，摆在最左边。
        public const int TabStudy = 4;
        public static readonly int[] TabSlots = { 1, 2, 3, 4, 0 };

        const float CardW = 322f;
        const float CardH = 152f;
        const float ColStep = 338f;
        const float CardGap = 12f;

        readonly RectTransform _layer;
        readonly MetaProgress _meta;
        readonly Action<int> _start;
        readonly RectTransform[] _pages = new RectTransform[5];
        HomeView _view;
        Button[] _tabs;
        Text _ink;
        Text _diamond;
        Text _stamina;
        HomeChestRow _chests;
        Text _stamTip;
        int _tab = TabSortie;

        HomeScreen(RectTransform layer, MetaProgress meta, Action<int> start)
        {
            _layer = layer;
            _meta = meta;
            _start = start;
        }

        public static HomeScreen Build(RectTransform layer, MetaProgress meta, Action<int> start, Action reload,
            int tab = TabSortie)
        {
            var h = new HomeScreen(layer, meta, start);
            UiKit.PaperSheet(layer);
            if (!h.TryPrefab()) h.BuildShell();
            h.FitFrame();
            if (tab == TabDungeon && !meta.EndlessOpen) tab = TabSortie;
            if (tab == TabStudy && !meta.StudyOpen) tab = TabSortie;
            h.Pick(Mathf.Clamp(tab, TabForge, TabStudy));
            h.RefreshTop();
            // 排行榜上线前就有进度的老玩家，进大厅补报一次；报过的同样关数不会重发。
            RankService.Submit(meta);
            if (WxBridge.IsSimulator)
                GmBar.Attach(layer, meta, reload, h.RefreshAfterGm);
            return h;
        }

        void RefreshAfterGm()
        {
            RefreshTop();
            Rebuild(_tab);
        }

        bool TryPrefab()
        {
            var prefab = Resources.Load<GameObject>("Prefabs/Home");
            if (prefab == null) return false;
            var go = UnityEngine.Object.Instantiate(prefab, _layer, false);
            go.name = "Home";
            _view = go.GetComponent<HomeView>();
            if (_view == null || _view.ForgePage == null || _view.SortiePage == null || _view.SpellPage == null)
            {
                UnityEngine.Object.Destroy(go);
                _view = null;
                return false;
            }
            UiKit.ApplyTo(go.transform);
            _stamina = _view.Stamina;
            _ink = _view.Ink;
            _stamTip = _view.StamTip;
            _tabs = _view.Tabs;
            _pages[0] = _view.ForgePage != null ? _view.ForgePage.GetComponent<RectTransform>() : null;
            _pages[1] = _view.SortiePage != null ? _view.SortiePage.GetComponent<RectTransform>() : null;
            _pages[2] = _view.SpellPage != null ? _view.SpellPage.GetComponent<RectTransform>() : null;
            _pages[3] = EnsureDungeonPage();
            EnsureDungeonTab();
            _pages[TabStudy] = EnsureStudyPage();
            EnsureStudyTab();
            if (_tabs != null)
            {
                for (int i = 0; i < _tabs.Length; i++)
                {
                    if (_tabs[i] == null) continue;
                    int idx = i;
                    _tabs[i].onClick.RemoveAllListeners();
                    _tabs[i].onClick.AddListener(() => Pick(idx));
                }
            }
            if (_view.GoButton != null)
            {
                _view.GoButton.onClick.RemoveAllListeners();
                _view.GoButton.onClick.AddListener(() =>
                {
                    int next = NextStage();
                    if (_meta.CanEnter(next)) _start(next);
                });
            }
            if (_view.AdButton != null)
            {
                _view.AdButton.onClick.RemoveAllListeners();
                _view.AdButton.onClick.AddListener(WatchStaminaAd);
            }
            BindTopBar();
            HomeReskin.ApplyChrome(_view);
            RenameItemTab();
            Paint(_view.Board, "Ui/panel_board");
            return true;
        }

        void BuildShell()
        {
            float top = TopBarY;
            var size = new Vector2(200f, ChipH);
            _stamina = UiKit.Chip(_layer, "cs", InkSprites.Ui("stamina"), "",
                new Vector2(-ChipStep, top), size, Pin.Top, out RectTransform stam);
            _ink = UiKit.Chip(_layer, "ci", InkSprites.Ui("ink"), "",
                new Vector2(0f, top), size);
            _diamond = UiKit.Chip(_layer, "cd", InkSprites.Ui("diamond"), "",
                new Vector2(ChipStep, top), size);
            _stamTip = UiKit.Label(_layer, "stamtip", "", 16, new Vector2(-ChipStep, top + ChipH + 2f),
                new Vector2(200, 22), TextAnchor.MiddleCenter, Pin.Top);
            _stamTip.color = InkTheme.TextMid;
            StaminaTap(stam);

            for (int i = 0; i < _pages.Length; i++) _pages[i] = Page("page" + i);
            _tabs = UiKit.TabBar(_layer, new[] { "炮台", "出征", "道具", "副本", "字卡" },
                new[]
                {
                    InkSprites.Ui("tab_forge"), InkSprites.Ui("tab_sortie"), InkSprites.Ui("tab_spell"),
                    InkSprites.Ui(DungeonTabIcon), StudyTabIcon
                },
                Pick);
            DungeonPageBuilder.Build(_pages[TabDungeon]);
            StudyPage.Build(_pages[TabStudy]);
        }

        const float ChipStep = 232f;

        // 预制体只烘了体力和墨两颗药丸。钻石照墨那颗复制一份。
        // 新首页三颗改走 FitBars。这里若按旧的居中坐标去摆，体力会被推出屏幕左边。
        void BindTopBar()
        {
            var stam = _view.Stamina != null ? _view.Stamina.transform.parent as RectTransform : null;
            var ink = _view.Ink != null ? _view.Ink.transform.parent as RectTransform : null;
            if (stam == null || ink == null) return;
            Transform old = ink.parent.Find("diamond");
            var gem = old != null ? (RectTransform)old
                : (RectTransform)UnityEngine.Object.Instantiate(ink.gameObject, ink.parent).transform;
            gem.name = "diamond";
            foreach (var img in gem.GetComponentsInChildren<Image>(true))
                if (img.transform != gem) img.sprite = InkSprites.Ui("diamond");
            _diamond = gem.GetComponentInChildren<Text>(true);
            StaminaTap(stam);
            HomeReskin.FitBars(stam, ink, gem, _stamTip);
        }

        // 点体力药丸弹补体力。右侧挂个小加号，告诉玩家这里能点。
        void StaminaTap(RectTransform chip)
        {
            if (chip == null) return;
            var img = chip.GetComponent<Image>();
            if (img != null) img.raycastTarget = true;
            var btn = chip.GetComponent<Button>() ?? chip.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(OpenStamina);
            Transform oldPlus = chip.Find("plus");
            if (oldPlus != null) UnityEngine.Object.Destroy(oldPlus.gameObject);
            if (HomeReskin.Ready) return;
            var ring = UiKit.Icon(chip, UiSprites.Disc(), new Vector2(chip.sizeDelta.x * 0.5f - 6f, 0f), 34f);
            ring.gameObject.name = "plus";
            ring.color = InkTheme.Outline;
            UiKit.Icon(ring.transform, UiSprites.Disc(), Vector2.zero, 28f).color = InkTheme.Accel;
            var p = UiKit.Label(ring.transform, "t", "+", 28, new Vector2(0f, 1f), new Vector2(34f, 34f));
            p.color = InkTheme.CardFace;
            UiKit.Bold(p);
        }

        void OpenStamina()
        {
            AudioBus.Tap();
            StaminaPanel.Show(_layer, _meta, AfterReward);
        }

        void RenameItemTab()
        {
            if (_tabs == null || _tabs.Length <= TabSpell || _tabs[TabSpell] == null) return;
            var t = _tabs[TabSpell].transform.Find("t")?.GetComponent<Text>();
            if (t != null) t.text = "道具";
        }

        static void CardIcon(Transform parent, Sprite icon, Vector2 pos, float size, bool live)
        {
            if (icon == null) return;
            UiKit.Icon(parent, icon, pos, size).color =
                live ? Color.white : new Color(1f, 1f, 1f, 0.50f);
        }

        RectTransform Page(string name)
        {
            var rt = UiKit.Panel(_layer, name, Vector2.zero, Vector2.zero, Color.clear);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(0f, ScreenFit.BottomPad + UiKit.TabBarH);
            rt.offsetMax = new Vector2(0f, -PageTop);
            rt.GetComponent<Image>().raycastTarget = false;
            rt.gameObject.SetActive(false);
            return rt;
        }

        const float ChipH = 54f;
        const float ChromeGap = 6f;

        // 货币条只让开胶囊。纯刘海的安全区让一半就够 —— 整段让完，
        // 顶上会空出一条比货币条还高的白带，三页看着都像没排满。
        static float TopBarY => ScreenFit.CapsuleGuard > 0f
            ? ScreenFit.CapsuleGuard
            : Mathf.Clamp(ScreenFit.TopPad * 0.5f, 6f, 52f);

        static float PageTop => TopBarY + ChipH + ChromeGap;

        void Pick(int tab)
        {
            if (tab == TabDungeon && !_meta.EndlessOpen)
            {
                AudioBus.Deny();
                InkToast.Show(_layer, "通关第二章开放副本");
                PaintDungeonLock();
                return;
            }
            if (tab == TabStudy && !_meta.StudyOpen)
            {
                AudioBus.Deny();
                InkToast.Show(_layer, "通关第四章开放字卡");
                PaintStudyLock();
                return;
            }
            _tab = tab;
            for (int i = 0; i < _pages.Length; i++)
                if (_pages[i] != null) _pages[i].gameObject.SetActive(i == tab);
            HomeReskin.FitDock(_view, _tabs, tab, TabSlots);
            Rebuild(tab);
            TabPicked?.Invoke(tab);
        }

        // ---------- 新手指引要用的几个落点 ----------

        public int Tab => _tab;
        public event Action<int> TabPicked;
        // 词条买成功后报一声，下标是词条。
        public event Action<int> ForgeBought;

        public RectTransform TabRect(int tab) =>
            _tabs != null && tab >= 0 && tab < _tabs.Length && _tabs[tab] != null ? _tabs[tab].transform as RectTransform : null;

        public RectTransform GoRect => _view != null && _view.GoButton != null ? _view.GoButton.transform as RectTransform : null;

        public RectTransform BoostAct(int line)
        {
            if (_view == null || _view.Boosts == null || line < 0 || line >= _view.Boosts.Length) return null;
            HomeBoostRow slot = _view.Boosts[line];
            Button act = slot != null && slot.Ui != null ? slot.Ui.Act : null;
            return act != null ? act.transform as RectTransform : null;
        }

        public void RefreshWallet()
        {
            _shownSec = -1;
            Rebuild(_tab);
        }

        // 顶栏三个格子，奖励飞进来落在这里。
        public RectTransform WalletChip(string key)
        {
            Text t = key == "diamond" ? _diamond : key == "ink" ? _ink : _stamina;
            if (t == null) return null;
            Transform p = t.transform.parent;
            return (p != null ? p : t.transform) as RectTransform;
        }

        void Rebuild(int tab)
        {
            if (_view != null)
            {
                if (tab == TabForge) BindForge();
                else if (tab == TabSortie) BindSortie();
                else if (tab == TabDungeon) BindDungeon();
                else if (tab == TabStudy) BindStudy();
                else ShowItems(_pages[TabSpell]);
                RefreshTop();
                ForgeTabDot();
                ItemTabDot();
                DungeonTabDot();
                StudyTabDot();
                PaintDungeonLock();
                PaintStudyLock();
                return;
            }
            RectTransform page = _pages[tab];
            if (tab == TabStudy)
            {
                BindStudy();
                RefreshTop();
                StudyTabDot();
                PaintStudyLock();
                return;
            }
            if (tab == TabDungeon)
            {
                BindDungeon();
                RefreshTop();
                DungeonTabDot();
                PaintDungeonLock();
                return;
            }
            if (tab == TabSpell)
            {
                ShowItems(page);
                RefreshTop();
                PaintDungeonLock();
                return;
            }
            for (int i = page.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(page.GetChild(i).gameObject);
            if (tab == TabForge) BuildForge(page);
            else if (tab == TabSortie) BuildSortie(page);
            RefreshTop();
            PaintDungeonLock();
            PaintStudyLock();
            StudyTabDot();
        }

        float _fitW = -1f;
        float _fitH = -1f;
        float _fitScale = -1f;
        bool _fitFill;

        // 设计稿是 720×1280。Unity 预览正好是这个尺寸，坐标原样。
        // 手机更高时整页铺满，底栏以上的间距按原比例拉开，顶上的货币和底下的底栏仍贴着各自的边。
        // 比设计稿更矮才整体缩小，避免裁切。
        void FitFrame()
        {
            if (_view == null) return;
            var rt = _view.transform as RectTransform;
            if (rt == null) return;
            var parent = rt.parent as RectTransform;
            float cw = parent != null ? parent.rect.width : 0f;
            float ch = parent != null ? parent.rect.height : 0f;
            if (cw < 2f || ch < 2f)
            {
                cw = ScreenFit.CanvasW;
                ch = ScreenFit.CanvasH;
            }
            if (cw < 2f || ch < 2f) return;

            bool shortScreen = ch < ScreenFit.DesignH - 1f || cw < ScreenFit.DesignW - 1f;
            if (shortScreen)
            {
                float bot = WxBridge.IsMiniGame ? ScreenFit.BottomPad : 0f;
                float availH = Mathf.Max(1f, ch - bot);
                float scale = Mathf.Min(cw / ScreenFit.DesignW, availH / ScreenFit.DesignH);
                if (scale < 0.01f) return;
                HomeReskin.SetFrame(ScreenFit.DesignW, ScreenFit.DesignH, true);
                if (Mathf.Approximately(scale, _fitScale) && Mathf.Approximately(cw, _fitW) && Mathf.Approximately(ch, _fitH))
                {
                    HomeReskin.FitStage(_view);
                    PositionDouyinEntries();
                    PositionCrossPromoButton();
                    HomeReskin.FitDungeon(_view);
                    FitStudy();
                    return;
                }
                _fitFill = false;
                _fitW = cw;
                _fitH = ch;
                _fitScale = scale;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(ScreenFit.DesignW, ScreenFit.DesignH);
                rt.localScale = new Vector3(scale, scale, 1f);
                float half = ScreenFit.DesignH * scale * 0.5f;
                bool laidOut = parent != null && parent.rect.height > 2f;
                Rect prect = laidOut ? parent.rect : new Rect(-cw * 0.5f, -ch * 0.5f, cw, ch);
                float centerY = (prect.yMin + prect.yMax) * 0.5f;
                float pivotY = prect.yMin + bot + half;
                rt.anchoredPosition = new Vector2(0f, pivotY - centerY);
            }
            else
            {
                HomeReskin.SetFrame(cw, ch, false);
                if (!_fitFill || !Mathf.Approximately(cw, _fitW) || !Mathf.Approximately(ch, _fitH))
                {
                    _fitFill = true;
                    _fitW = cw;
                    _fitH = ch;
                    _fitScale = 1f;
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                    rt.localScale = Vector3.one;
                    rt.anchoredPosition = Vector2.zero;
                }
            }
            HomeReskin.FitStage(_view);
            PositionDouyinEntries();
            PositionCrossPromoButton();
            if (_chests != null) HomeReskin.FitChests(_chests.Root);
            var stam = _stamina != null ? _stamina.rectTransform.parent as RectTransform : null;
            var ink = _ink != null ? _ink.rectTransform.parent as RectTransform : null;
            var gem = ink != null && ink.parent != null ? ink.parent.Find("diamond") as RectTransform : null;
            if (stam != null || ink != null) HomeReskin.FitBars(stam, ink, gem, _stamTip);
            HomeReskin.FitItems(_view);
            HomeReskin.FitDungeon(_view);
            FitStudy();
        }

        public void Tick()
        {
            FitFrame();
            int before = _meta.Stamina;
            _meta.Refresh();
            RefreshTop();
            if (_tab == TabSortie) _chests?.Refresh(_meta);
            if (_meta.Stamina != before && _tab == TabSortie) Rebuild(TabSortie);
        }

        int _shownSec = -1;

        void RefreshTop()
        {
            if (_stamina == null) return;
            _stamina.text = _meta.Stamina + "/" + GameConstants.StaminaMax;
            _ink.text = _meta.Ink.ToString();
            if (_diamond != null) _diamond.text = _meta.Diamond.ToString();
            int sec = _meta.SecondsToNextStamina();
            if (sec == _shownSec) return;
            _shownSec = sec;
            if (_stamTip != null)
            {
                bool full = sec <= 0;
                _stamTip.gameObject.SetActive(!full);
                if (!full) _stamTip.text = $"{sec / 60:00}:{sec % 60:00} 后 +1";
            }
        }

        void WatchStaminaAd()
        {
            Transform fromBtn = _view != null && _view.AdButton != null ? _view.AdButton.transform : WalletChip("stamina");
            AdStub.Reward("stamina", () =>
            {
                _meta.GrantAdStamina();
                RewardFly.Play(_layer, RewardFly.Local(_layer, fromBtn),
                    new[] { RewardFly.Stamina(_layer, GameConstants.AdStaminaGain) });
                Rebuild(_tab);
            });
        }

        static void Dim(RectTransform box, bool live)
        {
            if (live) return;
            box.GetComponent<Image>().color = InkTheme.CardDim;
            Transform ln = box.Find("ln");
            if (ln != null) ln.GetComponent<Image>().color = InkTheme.LineDim;
        }

        static float PageH =>
            ScreenFit.CanvasH - PageTop - (ScreenFit.BottomPad + UiKit.TabBarH);

        static Vector2 Slot(int i, float topY, int count)
        {
            int rows = Mathf.Max(1, (count + 1) / 2);
            float avail = PageH - topY - 20f;
            float gap = Mathf.Clamp((avail - rows * CardH) / Mathf.Max(1, rows - 1), 0f, CardGap);
            float block = rows * CardH + (rows - 1) * gap;
            float slack = Mathf.Max(0f, avail - block);
            return UiKit.GridPos(i, 2, ColStep, CardH + gap)
                   + new Vector2(0f, topY + slack * 0.5f);
        }

        static void Paint(Image img, string key, Vector4 border = default)
        {
            if (img == null) return;
            Sprite spr = border.sqrMagnitude > 0.01f
                ? InkSprites.LoadSliced(key, border)
                : InkSprites.Load(key);
            if (spr == null) return;
            img.sprite = spr;
            img.type = spr.border.sqrMagnitude > 1f || border.sqrMagnitude > 0.01f
                ? Image.Type.Sliced
                : Image.Type.Simple;
            img.preserveAspect = img.type == Image.Type.Simple;
        }

        static void Write(Text t, string s, Color c, bool bold = false)
        {
            if (t == null) return;
            t.font = bold ? UiKit.FontBold : UiKit.Font;
            t.text = s;
            t.color = c;
        }

        static void Fade(Image img, bool live)
        {
            if (img == null) return;
            Color c = img.color;
            c.a = live ? 1f : 0.50f;
            img.color = c;
        }

        // ---------- 预制体绑定 ----------

        void BindForge()
        {
            LayoutForgeTray();
            var page = _view.Board != null ? _view.Board.transform.parent as RectTransform : _pages[TabForge];
            if (page != null)
            {
                BindShowcase(page, SkinShowcase.ScreenToPage(page, 0f));
                EnsureForgeChrome(page);
            }
            BindBoostList();
        }

        // 深色词条区和红色标题。数字是运行时写的，不进图。
        void EnsureForgeChrome(RectTransform page)
        {
            float panelY = SkinShowcase.ScreenToPage(page, SkinShowcase.PanelScreenY);
            var panel = page.Find("forgePanel") as RectTransform;
            if (panel == null)
                panel = UiKit.Panel(page, "forgePanel", Vector2.zero, new Vector2(720f, 400f), ItemPageBuilder.PanelInk, Pin.TopLeft);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = new Vector2(0f, -panelY);
            var panelImg = panel.GetComponent<Image>();
            ItemPageBuilder.PaintPanel(panelImg);
            panelImg.raycastTarget = false;

            var plate = page.Find("forgePlate") as RectTransform;
            if (plate == null)
            {
                plate = UiKit.Panel(page, "forgePlate", Vector2.zero, new Vector2(260f, 52f), Color.white, Pin.TopLeft);
                var img = plate.GetComponent<Image>();
                img.sprite = InkSprites.Load("Ui/item_plate_codex");
                img.type = Image.Type.Simple;
                img.preserveAspect = false;
                img.raycastTarget = false;
                var title = UiKit.Label(plate, "t", "炮台词条", 28, Vector2.zero, new Vector2(244f, 48f));
                title.color = ItemPageBuilder.Paper;
                title.alignment = TextAnchor.MiddleCenter;
                UiKit.Bold(title);
                var edge = title.gameObject.AddComponent<Outline>();
                edge.effectColor = HomeReskin.Ink;
                edge.effectDistance = new Vector2(1.2f, -1.2f);
                var tr = title.rectTransform;
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = new Vector2(8f, 2f);
                tr.offsetMax = new Vector2(-8f, 0f);
            }
            HomeReskin.TopLeft(plate, 24f, SkinShowcase.ScreenToPage(page, 672f), 260f, 52f);

            var count = page.Find("forgeCount") as RectTransform;
            if (count == null)
            {
                count = new GameObject("forgeCount", typeof(RectTransform)).GetComponent<RectTransform>();
                count.SetParent(page, false);
                var n = UiKit.Label(count, "t", "", 18, Vector2.zero, new Vector2(336f, 40f), TextAnchor.MiddleRight, Pin.TopLeft);
                n.color = ItemPageBuilder.Paper;
                n.alignment = TextAnchor.MiddleRight;
                UiKit.Bold(n);
                var edge = n.gameObject.AddComponent<Outline>();
                edge.effectColor = HomeReskin.Ink;
                edge.effectDistance = new Vector2(1.2f, -1.2f);
                HomeReskin.TopLeft(n.rectTransform, 0f, 0f, 336f, 40f);
            }
            HomeReskin.TopLeft(count, 360f, SkinShowcase.ScreenToPage(page, 678f), 336f, 40f);
            SetForgeCount(page);

            if (_showcase != null && _showcase.Root != null) _showcase.Root.SetAsFirstSibling();
            panel.SetSiblingIndex(_showcase != null && _showcase.Root != null ? 1 : 0);
            int above = panel.GetSiblingIndex() + 1;
            plate.SetSiblingIndex(above);
            count.SetSiblingIndex(above + 1);
        }

        void SetForgeCount(RectTransform page)
        {
            if (page == null) return;
            var t = page.Find("forgeCount/t")?.GetComponent<Text>();
            if (t == null) return;
            int on = 0;
            for (int i = 0; i < ForgeCatalog.LineCount; i++)
                if (ListShown(i)) on++;
            t.text = "生效词条 " + on + "/" + ForgeCatalog.LineCount;
        }

        // 专属词条不论买没买那款炮，都只跟着展台上正在看的那一款出现，排在列表最上面。
        int SkinInView => _skinFocus >= 0 ? _skinFocus : _meta.Skin;

        bool ListShown(int line)
        {
            ForgeDef d = ForgeCatalog.Get(line);
            return d.Exclusive ? d.Skin == SkinInView : _meta.ForgeShown(line);
        }

        // 展台换了一款炮，只刷词条列表，展台自己的滑入动画不打断。
        void RefreshBoosts()
        {
            if (_view != null)
            {
                BindBoostList();
                return;
            }
            RectTransform page = _pages[TabForge];
            Transform old = page != null ? page.Find("boosts") : null;
            if (old == null) return;
            old.name = "boosts_old";
            UnityEngine.Object.Destroy(old.gameObject);
            BuildBoosts(page, SkinShowcase.ScreenToPage(page, SkinShowcase.ListScreenY));
        }

        void BindBoostList()
        {
            int stars = _meta.ClearedCount();
            int locked = ForgeCatalog.NextLocked(stars, _meta.Forge);
            _forgeFresh |= _meta.TakeForgeNew();
            if (_view.Boosts == null || _view.Boosts.Length == 0 || _view.Boosts[0] == null) return;
            EnsureBoostRows();
            EnsureBoostScroll();
            for (int i = 0; i < _view.Boosts.Length; i++)
            {
                var row = _view.Boosts[i];
                if (row == null) continue;
                bool shown = i < ForgeCatalog.LineCount && ListShown(i);
                bool tease = i == locked;
                row.gameObject.SetActive(shown || tease);
                var le = row.GetComponent<LayoutElement>();
                if (le != null) le.minHeight = le.preferredHeight = HomeForgeRow.Height;
            }
            // 列表按解锁先后排，专属在顶，预告垫底。预制体里是按词条下标烘的。
            int[] order = ForgeOrder();
            for (int k = 0; k < order.Length; k++)
                if (_view.Boosts[order[k]] != null) _view.Boosts[order[k]].transform.SetSiblingIndex(k);
            if (locked >= 0 && _view.Boosts[locked] != null) _view.Boosts[locked].transform.SetAsLastSibling();
            var list = _view.Boosts[0].transform.parent as RectTransform;
            if (list != null) LayoutRebuilder.ForceRebuildLayoutImmediate(list);
            SetForgeCount(list != null ? list.parent.parent as RectTransform : null);
            for (int i = 0; i < _view.Boosts.Length && i < ForgeCatalog.LineCount; i++)
            {
                var row = _view.Boosts[i];
                if (row == null || !row.gameObject.activeSelf) continue;
                if (i == locked) BindBoostTease(row, i);
                else BindBoost(row, i);
            }
        }

        long _forgeFresh;

        int[] ForgeOrder()
        {
            var ids = new System.Collections.Generic.List<int>();
            for (int i = 0; i < ForgeCatalog.LineCount; i++) ids.Add(i);
            ids.Sort((a, b) => ForgeCatalog.Rank(a).CompareTo(ForgeCatalog.Rank(b)));
            return ids.ToArray();
        }

        // 预制体只烘了当时那几条。新加的词条照第一行复制，不用回去重烘整页。
        void EnsureBoostRows()
        {
            int have = _view.Boosts.Length;
            if (have >= ForgeCatalog.LineCount) return;
            var src = _view.Boosts[0];
            var rows = new HomeBoostRow[ForgeCatalog.LineCount];
            for (int i = 0; i < have; i++) rows[i] = _view.Boosts[i];
            for (int i = have; i < rows.Length; i++)
            {
                var go = UnityEngine.Object.Instantiate(src.gameObject, src.transform.parent, false);
                go.name = "fg" + i;
                var slot = go.GetComponent<HomeBoostRow>();
                slot.Ui = null;
                rows[i] = slot;
            }
            _view.Boosts = rows;
        }

        // 五条线加高之后超出页面，挂一层竖向滚动。底栏卷轴会盖住页脚，视口在它上面停住。
        void EnsureBoostScroll()
        {
            if (_view.Boosts.Length == 0 || _view.Boosts[0] == null) return;
            var box = _view.Boosts[0].transform.parent as RectTransform;
            if (box == null) return;
            var fit = box.GetComponent<ContentSizeFitter>();
            if (fit == null) fit = box.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = box.GetComponent<VerticalLayoutGroup>();
            if (layout != null)
            {
                layout.spacing = 12f;
                layout.padding = new RectOffset(0, 0, 20, 20);
            }
            float top = SkinShowcase.ListScreenY;
            RectTransform view = box.parent != null && box.parent.name == "boostView" ? box.parent as RectTransform : null;
            if (view == null)
            {
                var host = box.parent as RectTransform;
                if (host == null) return;
                var go = new GameObject("boostView", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
                view = go.GetComponent<RectTransform>();
                view.SetParent(host, false);
                var img = go.GetComponent<Image>();
                img.color = new Color(1f, 1f, 1f, 0f);
                img.raycastTarget = true;
                box.SetParent(view, false);
                var scroll = go.AddComponent<ScrollRect>();
                scroll.content = box;
                scroll.viewport = view;
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 40f;
                scroll.inertia = true;
            }
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            var page = view.parent as RectTransform;
            float listTop = SkinShowcase.ScreenToPage(page, top);
            view.offsetMin = new Vector2(0f, 0f);
            view.offsetMax = new Vector2(0f, -listTop);
            view.SetAsLastSibling();
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 1f);
            box.pivot = new Vector2(0.5f, 1f);
            box.anchoredPosition = Vector2.zero;
            box.sizeDelta = new Vector2(HomeForgeRow.Width, box.sizeDelta.y);
        }

        SkinShowcase _showcase;
        int _skinFocus = -1;

        // 展台记着上次看到哪一款；第一次进来、或者刚买完换上，停在正在用的那款。
        void BindShowcase(RectTransform page, float top)
        {
            _showcase = SkinShowcase.Ensure(_showcase, page, top, _meta,
                f => { _skinFocus = f; RefreshBoosts(); },
                () => { _skinFocus = _meta.Skin; Rebuild(TabForge); });
            _showcase.Root.SetAsFirstSibling();
            _showcase.Bind(_skinFocus >= 0 ? _skinFocus : _meta.Skin);
            if (_meta.SkinNew != 0)
            {
                _meta.SkinNew = 0;
                _meta.Save();
            }
        }

        // 结算页「去看看」新开放的炮台时，炮台页直接停在那一款上。
        public void FocusSkin(int skin)
        {
            _skinFocus = Mathf.Clamp(skin, 0, SkinCatalog.Count - 1);
            if (_tab == TabForge) Rebuild(TabForge);
        }

        void BindBoost(HomeBoostRow slot, int line)
        {
            if (slot.Row != null)
            {
                slot.Row.sprite = null;
                slot.Row.color = Color.clear;
                slot.Row.type = Image.Type.Simple;
            }
            var ui = HomeForgeRow.Ensure(slot, slot.transform as RectTransform);
            if (ui == null) return;
            ForgeDef d = ForgeCatalog.Get(line);
            if (d.Exclusive && !_meta.ForgeShown(line))
            {
                ui.BindPreview(_meta, line);
                MuteRow(slot);
                return;
            }
            int idx = line;
            ui.Bind(_meta, line, () =>
                {
                    if (!_meta.BuyForge(idx)) return;
                    Rebuild(TabForge);
                    ItemCelebrate.Row(_layer, BoostRow(idx), "Lv." + _meta.ForgeLevel(idx));
                    ForgeBought?.Invoke(idx);
                },
                (_forgeFresh & (1L << line)) != 0);
            MuteRow(slot);
        }

        RectTransform BoostRow(int line)
        {
            if (_view != null)
                return _view.Boosts != null && line < _view.Boosts.Length && _view.Boosts[line] != null
                    ? _view.Boosts[line].transform as RectTransform : null;
            Transform page = _pages[TabForge];
            return page != null ? page.Find("boosts/list/fg" + line) as RectTransform : null;
        }

        void BindBoostTease(HomeBoostRow slot, int line)
        {
            if (slot.Row != null)
            {
                slot.Row.sprite = null;
                slot.Row.color = Color.clear;
                slot.Row.type = Image.Type.Simple;
            }
            var ui = HomeForgeRow.Ensure(slot, slot.transform as RectTransform);
            if (ui == null) return;
            ui.BindTease(_meta, line);
            MuteRow(slot);
        }

        // 整行不再是按钮，只有右边的升级键能点，免得滑动列表时误买。
        static void MuteRow(HomeBoostRow slot)
        {
            if (slot.Button == null) return;
            slot.Button.onClick.RemoveAllListeners();
            slot.Button.interactable = false;
        }

        int _chapter = -1;

        void BindSortie()
        {
            if (_pages[1] != null)
            {
            HomeReskin.ApplyChrome(_view);
            if (_pages[1] != null)
            {
                SortiePageBuilder.Ensure(_view, _pages[1]);
                SortiePageBuilder.EnsureSides(_view, _pages[1]);
            }
            int next = NextStage();
            bool canGo = _meta.CanEnter(next);
            if (_view.GoLabel != null)
                _view.GoLabel.text = (_meta.Stars[next] > 0 ? "重打" : "继续") + $"  第 {next + 1} 关";
            if (_view.GoButton != null)
            {
                _view.GoButton.interactable = true;
                _view.GoButton.onClick.RemoveAllListeners();
                _view.GoButton.onClick.AddListener(() => Go(NextStage()));
                HomeReskin.FitGo(_view, canGo);
            }
            BindSortieCopybook(_pages[1]);
            if (_view.AdButton != null) _view.AdButton.gameObject.SetActive(false);
            EnsureChests(_pages[1]);
            if (_view.Help != null) _view.Help.gameObject.SetActive(false);
            if (_view.Chapter != null) BindChapter(next);
            else if (_view.Seals != null)
                for (int i = 0; i < _view.Seals.Length && i < GameConstants.StageCount; i++)
                    BindSeal(_view.Seals[i], i);
            WireSides();
            }
        }

        // 底下一排宝箱托盘，「继续」压在托盘上面、章节卡下面。
        const float ChestY = 8f;
        const float GoY = ChestY + HomeChestRow.Slot + 10f;
        const float GoH = 90f;

        void Go(int stage)
        {
            if (_meta.CanEnter(stage))
            {
                _start(stage);
                return;
            }
            OpenStamina();
        }

        void EnsureChests(RectTransform page)
        {
            if (page == null) return;
            if (_chests == null || _chests.Root == null)
            {
                var existing = page.Find("chests") as RectTransform;
                if (existing != null) _chests = HomeChestRow.Adopt(existing, OpenChestSlot);
                if (_chests == null)
                {
                    if (existing != null) UnityEngine.Object.Destroy(existing.gameObject);
                    _chests = HomeChestRow.Build(page, new Vector2(0f, HomeChestRow.BarY), OpenChestSlot);
                }
            }
            PlaceWaitingChests();
            _chests.Refresh(_meta);
            SyncHoldChip(page);
            HomeReskin.FitChests(_chests.Root);
        }

        // 之前寄着的箱子，只要有空位就放进去。挑选页还开着时格子是满的，这里放不进去。
        void PlaceWaitingChests()
        {
            int n = 0;
            var slots = new int[2];
            var tiers = new ChestTier[2];
            while (n < slots.Length && _meta.HasOverflow)
            {
                tiers[n] = _meta.OverflowTier;
                int slot = _meta.PlaceOverflow();
                if (slot < 0) break;
                slots[n++] = slot;
            }
            if (n <= 0 || _layer == null) return;
            var pieces = new RewardFly.Piece[n];
            for (int i = 0; i < n; i++) pieces[i] = RewardFly.Chest(_layer, tiers[i], slots[i]);
            RewardFly.Play(_layer, new Vector2(0f, -80f), pieces);
            InkToast.Show(_layer, "空位放进了新宝箱");
        }

        void SyncHoldChip(RectTransform page)
        {
            Transform old = page.Find("hold");
            Transform sh = page.Find("hold_sh");
            if (!_meta.HasOverflow)
            {
                if (old != null) UnityEngine.Object.Destroy(old.gameObject);
                if (sh != null) UnityEngine.Object.Destroy(sh.gameObject);
                return;
            }
            if (old != null) return;
            UiKit.Btn(page, "hold", "新箱待放", new Vector2(0f, GoY + GoH + 12f), new Vector2(210f, 52f), () =>
            {
                ChestOverflowView.Show(_layer, _meta, RefreshWallet);
            }, true, Pin.Bottom).transform.SetAsLastSibling();
        }

        void OpenChestSlot(int slot)
        {
            if (_meta.ChestStateOf(slot) == ChestState.Empty)
            {
                AudioBus.Deny();
                InkToast.Show(_layer, "通关就能拿宝箱");
                return;
            }
            AudioBus.Tap();
            ChestPanel panel = ChestPanel.Show(_layer, _meta, slot, AfterReward, ChestFree);
            if (panel != null) ChestOpened?.Invoke(panel);
        }

        // 新手指引那一次开箱免费加速。
        public bool ChestFree;
        public event Action<ChestPanel> ChestOpened;

        public RectTransform ChestRect(int slot)
        {
            if (_chests == null || _chests.Root == null) return null;
            return _chests.Root.Find("c" + slot) as RectTransform;
        }

        public RectTransform ItemCardRect(int item)
        {
            HomeItemPage host = ItemPage();
            return host != null ? host.CardOf(item) : null;
        }

        public RectTransform ItemShelfRect()
        {
            HomeItemPage host = ItemPage();
            return host != null ? host.ShelfRect : null;
        }

        public RectTransform ItemSlotRect(int slot)
        {
            HomeItemPage host = ItemPage();
            return host != null ? host.SlotRect(slot) : null;
        }

        HomeItemPage ItemPage()
        {
            RectTransform page = _pages != null && _pages.Length > TabSpell ? _pages[TabSpell] : null;
            return page != null ? page.GetComponent<HomeItemPage>() : null;
        }

        void BindChapter(int frontier)
        {
            HomeChapterBoard board = _view.Chapter;
            if (_chapter < 0) _chapter = _hardView ? _hardChapter : SortiePageBuilder.ChapterOf(frontier);
            _chapter = Mathf.Clamp(_chapter, 0, SortiePageBuilder.ChapterCount - 1);
            bool home = board.transform.Find("reskin") != null;
            if (board.Art != null && !home)
            {
                string art = "Ui/chapter_" + (_chapter + 1);
                if (InkSprites.Load(art) == null) art = "Ui/chapter_1";
                CdnAssets.Bind(board.Art, art);
            }
            // 左右翻页和点「出征」都不用等图：相邻两章的章节图和本章战场先拉。
            CdnAssets.Prefetch("Ui/chapter_" + _chapter);
            CdnAssets.Prefetch("Ui/chapter_" + (_chapter + 2));
            CdnAssets.Prefetch(StageCatalog.BattleBackdrop(_chapter));
            if (_hardView && !_meta.HardOpen(_chapter))
            {
                int open = LatestHardChapter();
                if (open < 0) _hardView = false;
                else _chapter = open;
            }
            if (_hardView) _hardChapter = _chapter;
            if (home) HomeReskin.ApplyLawn(board.Art, _chapter);
            HideHardToggle(board);
            BindModeTabs(board);
            if (board.Title != null)
            {
                // 飘带只放得下六七个字，精英时去掉章名只留「第几章」。
                board.Title.text = _hardView
                    ? "精英 · " + StageCatalog.ChapterLabel(_chapter)
                    : SortiePageBuilder.ChapterTitle(_chapter);
            }
            BindStarChest(board);
            if (home) HomeReskin.FitTitle(board.Title);
            if (board.StarChest != null)
            {
                board.StarChest.gameObject.SetActive(true);
                board.StarChest.transform.SetAsLastSibling();
            }
            int count = Mathf.Min(SortiePageBuilder.PerChapter,
                GameConstants.StageCount - _chapter * SortiePageBuilder.PerChapter);
            if (board.Route != null && !home)
            {
                board.Route.color = _hardView ? HardInk : InkTheme.Outline;
                board.Route.SetPoints(SortiePageBuilder.RoutePoints(count));
            }
            if (board.Nodes != null)
            {
                for (int i = 0; i < board.Nodes.Length; i++)
                {
                    HomeSealCell slot = board.Nodes[i];
                    if (slot == null) continue;
                    bool show = i < count;
                    slot.gameObject.SetActive(show);
                    if (!show) continue;
                    int index = _chapter * SortiePageBuilder.PerChapter + i;
                    if (_hardView) BindHardNode(slot, index);
                    else BindNode(slot, index, frontier);
                }
            }
            SortiePageBuilder.RepairChrome(board);
            if (board.Dots != null)
            {
                for (int i = 0; i < board.Dots.Length; i++)
                {
                    if (board.Dots[i] == null) continue;
                    board.Dots[i].color = i == _chapter ? InkTheme.Cta : InkTheme.LineDim;
                }
            }
            bool prevShown = _chapter > 0;
            bool prevOk = prevShown && CanShift(_chapter - 1);
            bool nextOk = _chapter + 1 < SortiePageBuilder.ChapterCount && CanShift(_chapter + 1);
            if (home)
            {
                if (board.Prev != null) board.Prev.gameObject.SetActive(true);
                if (board.Next != null) board.Next.gameObject.SetActive(true);
                HomeReskin.PaintArrow(board.Prev, prevOk, false);
                HomeReskin.PaintArrow(board.Next, nextOk, true);
            }
            else
            {
                if (board.Prev != null) board.Prev.gameObject.SetActive(prevShown);
                if (board.PrevLabel != null)
                    board.PrevLabel.color = prevOk ? InkTheme.TextMid : InkTheme.TextDim;
                if (board.NextLabel != null)
                    board.NextLabel.color = nextOk ? InkTheme.TextDark : InkTheme.TextDim;
            }
            var swipe = board.GetComponent<ChapterSwipe>();
            if (swipe != null) swipe.Moved = ShiftChapter;
            if (board.Prev != null)
            {
                board.Prev.onClick.RemoveAllListeners();
                board.Prev.onClick.AddListener(() => ShiftChapter(-1));
            }
            if (board.Next != null)
            {
                board.Next.onClick.RemoveAllListeners();
                board.Next.onClick.AddListener(() => ShiftChapter(1));
            }
        }

        // ---------- 精英 ----------
        // 章节卡上沿两枚画好的小页签：普通、精英。精英开局锁着，一章九关都三星后
        // 这一章的精英才开。选了标签，翻页看到的都是这一边的内容；
        // 下一章的精英没开，就不能点下一章。炮台宝箱普通和精英各领一次。

        static readonly Color HardInk = InkTheme.Hex("8A2C77");
        static readonly Color HardPlate = InkTheme.Hex("F2B8E4");

        // 打完精英回主页，首页是重建的，停在原来那章的精英页上。
        static bool _hardView;
        static int _hardChapter;

        public Action<int> StartHard;

        void HideHardToggle(HomeChapterBoard board)
        {
            Transform old = board.transform.Find("hardtog");
            Transform oldSh = board.transform.Find("hardtog_sh");
            if (old != null) old.gameObject.SetActive(false);
            if (oldSh != null) oldSh.gameObject.SetActive(false);
        }

        void BindModeTabs(HomeChapterBoard board)
        {
            var page = board.transform.parent as RectTransform;
            if (page == null) return;
            bool eliteOpen = _meta.AnyHardOpen;
            PaintModeTab(page, "modetab0", "普通", false, false, () => SelectMode(false));
            bool fresh = false;
            if (eliteOpen && !_hardView)
            {
                for (int c = 0; c < SortiePageBuilder.ChapterCount; c++)
                    if (_meta.HardOpen(c) && _meta.HardCleared(c) == 0) { fresh = true; break; }
            }
            PaintModeTab(page, "modetab1", "精英", !eliteOpen, fresh, () => SelectMode(true));
            Transform back = page.Find(_hardView ? "modetab0" : "modetab1");
            Transform front = page.Find(_hardView ? "modetab1" : "modetab0");
            if (back != null) back.SetAsLastSibling();
            if (front != null) front.SetAsLastSibling();
        }

        void PaintModeTab(RectTransform page, string name, string label, bool locked, bool dot, UnityEngine.Events.UnityAction click)
        {
            bool selected = (name == "modetab1") == _hardView;
            HomeReskin.PaintTag(page, name, label, name == "modetab1", locked, dot, click, selected);
        }

        void SelectMode(bool hard)
        {
            if (hard == _hardView) return;
            if (hard && !_meta.AnyHardOpen)
            {
                AudioBus.Deny();
                InkToast.Show(_layer, "一章九关都三星，才开这一章的精英");
                return;
            }
            AudioBus.Tap();
            _hardView = hard;
            if (hard && !_meta.HardOpen(_chapter))
            {
                int open = LatestHardChapter();
                if (open >= 0) _chapter = open;
            }
            if (hard) _hardChapter = _chapter;
            BindChapter(NextStage());
        }

        int LatestHardChapter()
        {
            for (int c = SortiePageBuilder.ChapterCount - 1; c >= 0; c--)
                if (_meta.HardOpen(c)) return c;
            return -1;
        }

        void BindHardNode(HomeSealCell slot, int index)
        {
            bool open = _meta.HardUnlocked(index);
            int stars = _meta.HardStars[index];
            bool cleared = stars > 0;
            bool current = open && !cleared;
            bool last = (index % SortiePageBuilder.PerChapter) == SortiePageBuilder.PerChapter - 1
                || index == GameConstants.StageCount - 1;
            string key = cleared ? "node_done" : current ? "node_now" : last ? "node_boss" : "node_lock";
            Sprite face = HomeReskin.NodeSprite(key) ?? InkSprites.Ui(key);
            if (slot.Plate != null)
            {
                if (face != null) slot.Plate.sprite = face;
                slot.Plate.color = HomeReskin.Ready ? Color.white : HardPlate;
            }
            if (slot.Lock != null) slot.Lock.gameObject.SetActive(false);
            NodeStars(slot, stars);
            SeatNode(slot, index, key);
            if (slot.Tag != null) slot.Tag.text = "";
            if (slot.Button == null) return;
            slot.Button.interactable = open;
            slot.Button.onClick.RemoveAllListeners();
            int idx = index;
            slot.Button.onClick.AddListener(() =>
            {
                if (!_meta.HardUnlocked(idx)) return;
                if (_meta.Stamina < _meta.StageCost(idx))
                {
                    OpenStamina();
                    return;
                }
                StartHard?.Invoke(idx);
            });
        }

        void BindStarChest(HomeChapterBoard board)
        {
            if (board.StarChest == null)
            {
                var host = new GameObject("starchest", typeof(RectTransform), typeof(Image), typeof(Button));
                host.transform.SetParent(board.transform, false);
                var rt = host.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-10f, -12f);
                rt.sizeDelta = new Vector2(112f, 118f);
                var hit = host.GetComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0f);
                var btn = host.GetComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = hit;
                board.StarChest = btn;
                board.StarArt = UiKit.Icon(host.transform, InkSprites.Load("Ui/chest_royal"), new Vector2(0f, 16f), 72f);
                board.StarLabel = UiKit.Label(host.transform, "t", "", 16, new Vector2(0f, -36f), new Vector2(112f, 24f));
                UiKit.Bold(board.StarLabel);
            }
            bool hard = _hardView;
            bool claimed = hard ? _meta.HardChapterChestClaimed(_chapter) : _meta.ChapterChestClaimed(_chapter);
            bool full = hard ? _meta.HardChapterCleared(_chapter) : _meta.ChapterFullStars(_chapter);
            string key = "chest_" + ChestCatalog.CannonArt + (claimed ? "_open" : "");
            Sprite art = InkSprites.Load("Ui/" + key);
            if (art == null) art = InkSprites.Load(claimed ? "Ui/chest_royal_open" : "Ui/chest_royal");
            if (board.StarArt != null)
            {
                if (art != null) board.StarArt.sprite = art;
                board.StarArt.color = full || claimed ? Color.white : new Color(0.55f, 0.55f, 0.58f, 1f);
            }
            if (board.StarLabel != null) board.StarLabel.gameObject.SetActive(false);
            board.StarChest.onClick.RemoveAllListeners();
            board.StarChest.onClick.AddListener(OnStarChest);
            if (HomeReskin.Ready && board.StarChest != null)
                HomeReskin.FitStarChest(
                    board.StarChest.transform as RectTransform,
                    board.StarArt != null ? board.StarArt.rectTransform : null,
                    board.StarLabel);
        }

        void OnStarChest()
        {
            int chapter = _chapter;
            if (_hardView)
            {
                if (_meta.HardChapterChestClaimed(chapter))
                {
                    InkToast.Show(_layer, "这章的精英" + ChestCatalog.CannonName + "已经领过");
                    return;
                }
                if (!_meta.HardChapterCleared(chapter))
                {
                    AudioBus.Deny();
                    InkToast.Show(_layer, "精英九关都三星，送一只" + ChestCatalog.CannonName);
                    return;
                }
                ChestLoot hardLoot = _meta.ClaimHardChest(chapter);
                if (hardLoot == null) return;
                AudioBus.Tap();
                ChestOpenView.Show(_layer, _meta, hardLoot, () => BindChapter(NextStage()));
                return;
            }
            if (_meta.ChapterChestClaimed(chapter))
            {
                InkToast.Show(_layer, "这章的" + ChestCatalog.CannonName + "已经领过");
                return;
            }
            if (!_meta.ChapterFullStars(chapter))
            {
                AudioBus.Deny();
                InkToast.Show(_layer, ChapterStars.Preview(chapter));
                return;
            }
            ChestLoot loot = _meta.ClaimStarChest(chapter);
            if (loot == null) return;
            AudioBus.Tap();
            ChestOpenView.Show(_layer, _meta, loot, () => BindChapter(NextStage()));
        }

        void ShiftChapter(int dir)
        {
            int to = _chapter + dir;
            if (to < 0 || to >= SortiePageBuilder.ChapterCount) return;
            if (!CanShift(to))
            {
                AudioBus.Deny();
                return;
            }
            AudioBus.Tap();
            _chapter = to;
            if (_hardView) _hardChapter = _chapter;
            BindChapter(NextStage());
        }

        static void SeatNode(HomeSealCell slot, int index, string key)
        {
            if (slot == null) return;
            HomeReskin.PlaceNode(slot.transform as RectTransform, index % SortiePageBuilder.PerChapter);
            Text num = slot.Number;
            if (num == null)
            {
                Transform found = slot.transform.Find("n");
                if (found != null) num = found.GetComponent<Text>();
            }
            HomeReskin.PlaceNumber(num, index + 1, key == "node_boss");
        }

        // 普通：往后必须这章已开，往前随便翻。精英：这一章的精英没开就不能翻过去。
        bool CanShift(int chapter)
        {
            if (chapter < 0 || chapter >= SortiePageBuilder.ChapterCount) return false;
            if (_hardView) return _meta.HardOpen(chapter);
            return chapter <= _chapter || ChapterOpen(chapter);
        }

        bool ChapterOpen(int chapter)
        {
            if (chapter <= 0) return true;
            int first = chapter * SortiePageBuilder.PerChapter;
            return first < GameConstants.StageCount && _meta.Unlocked(first);
        }

        // 过了的关在节点底下挂三颗小星，亮几颗看最高评星。预制体里没烘星星，
        // 第一次用到时现挂到节点上，之后复用。
        static void NodeStars(HomeSealCell slot, int stars)
        {
            if (HomeReskin.LayoutStars(slot, stars)) return;
            if (slot.Stars == null || slot.Stars.Length < 3 || slot.Stars[0] == null)
            {
                if (stars <= 0) return;
                var rt = slot.GetComponent<RectTransform>();
                float size = rt != null ? rt.rect.width : 68f;
                float s = Mathf.Max(18f, size * 0.34f);
                slot.Stars = new Image[3];
                for (int i = 0; i < 3; i++)
                {
                    float x = (i - 1) * s * 0.92f;
                    float y = -size * 0.5f - s * 0.1f + (i == 1 ? -s * 0.18f : 0f);
                    slot.Stars[i] = UiKit.Icon(slot.transform, InkSprites.Load("Ui/result_star_on"), new Vector2(x, y), s);
                }
            }
            Sprite on = InkSprites.Load("Ui/result_star_on");
            Sprite off = InkSprites.Load("Ui/result_star_off");
            for (int i = 0; i < slot.Stars.Length; i++)
            {
                if (slot.Stars[i] == null) continue;
                slot.Stars[i].gameObject.SetActive(stars > 0);
                Sprite spr = i < stars ? on : off;
                if (spr != null) slot.Stars[i].sprite = spr;
            }
        }

        void BindNode(HomeSealCell slot, int index, int frontier)
        {
            bool open = _meta.Unlocked(index);
            bool cleared = open && _meta.Stars[index] > 0;
            bool current = open && index == frontier && !cleared;
            bool last = (index % SortiePageBuilder.PerChapter) == SortiePageBuilder.PerChapter - 1
                || index == GameConstants.StageCount - 1;
            string key = "node_lock";
            if (cleared) key = "node_done";
            else if (current) key = "node_now";
            else if (last) key = "node_boss";
            Sprite face = HomeReskin.NodeSprite(key) ?? InkSprites.Ui(key);
            if (slot.Plate != null && face != null) slot.Plate.sprite = face;
            if (slot.Plate != null) slot.Plate.color = Color.white;
            if (slot.Lock != null) slot.Lock.gameObject.SetActive(false);
            NodeStars(slot, cleared ? _meta.Stars[index] : 0);
            SeatNode(slot, index, key);
            if (slot.Tag != null) slot.Tag.text = "";
            int cost = _meta.StageCost(index);
            bool live = open && _meta.Stamina >= cost;
            if (slot.Button != null)
            {
                slot.Button.interactable = live;
                slot.Button.onClick.RemoveAllListeners();
                int idx = index;
                slot.Button.onClick.AddListener(() =>
                {
                    if (_meta.Unlocked(idx) && _meta.Stamina >= _meta.StageCost(idx)) _start(idx);
                });
            }
        }

        void WireSides()
        {
            if (_view.SideActs == null) return;
            for (int i = 0; i < _view.SideActs.Length; i++)
            {
                Button btn = _view.SideActs[i];
                if (btn == null) continue;
                btn.onClick.RemoveAllListeners();
                if (i == SideEvent) btn.onClick.AddListener(OpenEvent);
                else btn.onClick.AddListener(() => AudioBus.Tap());
                if (i == SideGift) btn.onClick.AddListener(() => StarterGiftPanel.Show(_layer, _meta, AfterReward));
                else if (i == SideMail) btn.onClick.AddListener(() => MailPanel.Show(_layer, _meta, AfterReward));
                else if (i == SideClub) btn.onClick.AddListener(() => GameClubPanel.Show(_layer, _meta, AfterReward));
                else if (i == SideCheckIn) btn.onClick.AddListener(() => CheckInPanel.Show(_layer, _meta, AfterReward));
                else if (i == SideCodex) btn.onClick.AddListener(() => CodexPanel.Show(_layer, _meta, AfterReward));
                else if (i == SideRank) btn.onClick.AddListener(() => RankPanel.Show(_layer, _meta));
            }
            if (_view.SideActs.Length != SortiePageBuilder.SideCount) return;
            Button gift = _view.SideActs[SideGift];
            if (gift != null) gift.gameObject.SetActive(!_meta.GiftClaimed);
            RedDot(gift, !_meta.GiftClaimed);
            RedDot(_view.SideActs[SideMail], Mailbox.Pending > 0);
            RedDot(_view.SideActs[SideClub], !_meta.ClubClaimedToday);
            RedDot(_view.SideActs[SideCheckIn], !_meta.CheckedToday);
            RedDot(_view.SideActs[SideCodex], _meta.CodexHasNew);
            Button ev = _view.SideActs[SideEvent];
            if (ev != null) ev.gameObject.SetActive(true);
            PaintLock(ev, !_meta.EventOpen);
            RedDot(ev, _meta.EventOpen && (_meta.EventHasClaim() || (!_meta.EventDone && _meta.EventPlaysLeft > 0)));
            RefreshDouyinEntries();
            RefreshCrossPromo();
        }

        public Action StartDaily;

        public void OpenDailyPuzzle()
        {
            if (!_meta.DailyOpen)
            {
                AudioBus.Deny();
                InkToast.Show(_layer, "通关第" + GameConstants.ChapterName(GameConstants.DailyOpenChapter) + "章开放");
                return;
            }
            AudioBus.Tap();
            DailyPuzzlePanel.Show(_layer, _meta, () => StartDaily?.Invoke(), AfterReward);
        }

        // GameFlow 接上开打活动关；结算页「回活动」也从这里重开活动面板。
        public Action<int> StartEvent;

        public void OpenEvent()
        {
            if (!_meta.EventOpen)
            {
                AudioBus.Deny();
                InkToast.Show(_layer, "通关第一章开放");
                return;
            }
            AudioBus.Tap();
            EventPanel.Show(_layer, _meta, tier => StartEvent?.Invoke(tier), AfterReward);
        }

        public Action<int> StartEndless;

        public void OpenEndless()
        {
            if (!_meta.EndlessOpen)
            {
                AudioBus.Deny();
                InkToast.Show(_layer, "通关第二章开放");
                return;
            }
            AudioBus.Tap();
            EndlessPanel.Show(_layer, _meta, skip => StartEndless?.Invoke(skip), AfterReward);
        }

        public Action StartFrenzy;

        public void OpenFrenzy()
        {
            if (!_meta.FrenzyOpen)
            {
                AudioBus.Deny();
                InkToast.Show(_layer, "通关第" + GameConstants.ChapterName(GameConstants.FrenzyOpenChapter) + "章开放");
                return;
            }
            AudioBus.Tap();
            FrenzyPanel.Show(_layer, _meta, () => StartFrenzy?.Invoke(), AfterReward);
        }

        void BindSortieCopybook(RectTransform page)
        {
            if (page == null) return;
            Transform found = page.Find("copybook_btn");
            if (!_meta.StudyOpen)
            {
                if (found != null) found.gameObject.SetActive(false);
                return;
            }
            Button btn = found != null ? found.GetComponent<Button>() : null;
            if (btn == null)
            {
                var go = new GameObject("copybook_btn", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(page, false);
                var img = go.GetComponent<Image>();
                img.sprite = InkSprites.Load("Ui/home_tag_normal");
                img.type = Image.Type.Simple;
                img.preserveAspect = false;
                btn = go.GetComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = img;
                var lb = UiKit.Label(go.transform, "t", "字帖", 17, Vector2.zero, new Vector2(124f, 44f));
                lb.color = HomeReskin.Ink;
                UiKit.Bold(lb);
                var lr = lb.rectTransform;
                lr.anchorMin = Vector2.zero;
                lr.anchorMax = Vector2.one;
                lr.offsetMin = new Vector2(4f, 4f);
                lr.offsetMax = new Vector2(-4f, -2f);
                found = go.transform;
            }
            found.gameObject.SetActive(true);
            HomeReskin.TopLeft((RectTransform)found, HomeReskin.PlaceX(534f), HomeReskin.PlaceY(862f), 128f, 52f);
            var text = found.Find("t")?.GetComponent<Text>();
            if (text != null)
            {
                int total = _meta.CopyTotalCount;
                text.text = total > 0 ? $"字帖 {total}" : "字帖";
            }
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                AudioBus.Tap();
                CopybookPanel.Show(_layer, _meta, AfterReward);
            });
            found.SetAsLastSibling();
        }

        // 没开的入口留在原位，压一把锁，图标压暗。开了就把锁拿掉。
        static void PaintLock(Button btn, bool locked)
        {
            if (btn == null) return;
            var icon = btn.transform.Find("icon");
            if (icon != null)
            {
                var img = icon.GetComponent<Image>();
                if (img != null) img.color = locked ? new Color(0.62f, 0.62f, 0.62f, 1f) : Color.white;
            }
            Transform mark = btn.transform.Find("lock");
            if (locked && mark == null)
            {
                var img = UiKit.Icon(btn.transform, InkSprites.Load("icon_lock"), new Vector2(0f, 8f), 46f);
                img.gameObject.name = "lock";
                mark = img.transform;
            }
            if (mark != null) mark.gameObject.SetActive(locked);
        }

        // 领了礼包 / 游戏圈奖励：顶栏数值、礼包贴纸、皮肤页都要跟着变。
        void AfterReward()
        {
            _shownSec = -1;
            Rebuild(_tab);
        }

        // ---------- 副本页 ----------

        const string DungeonTabIcon = "tab_dungeon";

        // 老预制体没烘副本页时，运行时照烘焙那套搭一份，换到新预制体后这段就只是取引用。
        RectTransform EnsureDungeonPage()
        {
            if (_view.DungeonPage != null) return _view.DungeonPage.GetComponent<RectTransform>();
            var spell = _view.SpellPage.GetComponent<RectTransform>();
            var go = new GameObject("page_dungeon", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(spell.parent, false);
            rt.SetSiblingIndex(spell.GetSiblingIndex() + 1);
            rt.anchorMin = spell.anchorMin;
            rt.anchorMax = spell.anchorMax;
            rt.pivot = spell.pivot;
            rt.offsetMin = spell.offsetMin;
            rt.offsetMax = spell.offsetMax;
            DungeonPageBuilder.Build(rt);
            go.SetActive(false);
            _view.DungeonPage = go;
            return rt;
        }

        // 同上：老预制体只有三个页签，照「道具」复制出第四个。
        void EnsureDungeonTab()
        {
            if (_tabs == null || _tabs.Length > TabDungeon || _tabs.Length <= TabSpell || _tabs[TabSpell] == null) return;
            var copy = UnityEngine.Object.Instantiate(_tabs[TabSpell].gameObject, _tabs[TabSpell].transform.parent);
            copy.name = "tab" + TabDungeon;
            Transform dot = copy.transform.Find("dot");
            if (dot != null) UnityEngine.Object.Destroy(dot.gameObject);
            var icon = copy.transform.Find("icon")?.GetComponent<Image>();
            if (icon != null) icon.sprite = InkSprites.Ui(DungeonTabIcon);
            var t = copy.transform.Find("t")?.GetComponent<Text>();
            if (t != null) t.text = "副本";
            var tabs = new Button[TabDungeon + 1];
            for (int i = 0; i < _tabs.Length; i++) tabs[i] = _tabs[i];
            tabs[TabDungeon] = copy.GetComponent<Button>();
            _tabs = tabs;
            _view.Tabs = tabs;
        }

        void BindDungeon()
        {
            RectTransform page = _pages[TabDungeon];
            if (page == null) return;
            DungeonPage view = page.GetComponent<DungeonPage>();
            if (view == null) view = DungeonPageBuilder.Build(page);
            view.Bind(_meta, OpenDailyPuzzle, OpenEndless, AfterReward, OpenFrenzy);
            HomeReskin.FitDungeon(_view);
        }

        // 通关第二章之前，底栏「副本」一直锁着，点了只提示条件，不切页。
        void PaintDungeonLock() => PaintLock(TabDungeon, !_meta.EndlessOpen);

        void PaintLock(int tab, bool locked)
        {
            if (_tabs == null || _tabs.Length <= tab || _tabs[tab] == null) return;
            Transform btn = _tabs[tab].transform;
            var icon = btn.Find("icon")?.GetComponent<Image>();
            if (icon != null) icon.color = locked ? new Color(0.62f, 0.62f, 0.62f, 1f) : Color.white;
            Transform mark = icon != null ? icon.transform.Find("lock") : null;
            if (locked && mark == null && icon != null)
            {
                var img = UiKit.Icon(icon.transform, InkSprites.Load("icon_lock"), Vector2.zero, 48f);
                img.gameObject.name = "lock";
                mark = img.transform;
            }
            if (mark != null) mark.gameObject.SetActive(locked);
            if (HomeReskin.Ready) return;
            var label = btn.Find("t")?.GetComponent<Text>();
            if (label != null)
                label.color = locked ? InkTheme.TextDim : (_tab == tab ? InkTheme.Seal : InkTheme.TextMid);
        }

        // ---------- 字卡页 ----------

        static Sprite StudyTabIcon => InkSprites.Ui("tab_study") ?? InkSprites.Ui("card");

        // 通关第四章之前，底栏「字卡」锁着，和副本一样只提示条件。
        void PaintStudyLock() => PaintLock(TabStudy, !_meta.StudyOpen);

        RectTransform EnsureStudyPage()
        {
            var spell = _view.SpellPage.GetComponent<RectTransform>();
            Transform old = spell.parent.Find("page_study");
            if (old != null) return (RectTransform)old;
            var go = new GameObject("page_study", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(spell.parent, false);
            rt.SetSiblingIndex(spell.GetSiblingIndex() + 1);
            rt.anchorMin = spell.anchorMin;
            rt.anchorMax = spell.anchorMax;
            rt.pivot = spell.pivot;
            rt.offsetMin = spell.offsetMin;
            rt.offsetMax = spell.offsetMax;
            StudyPage.Build(rt);
            go.SetActive(false);
            return rt;
        }

        // 照「道具」复制出第五个页签。
        void EnsureStudyTab()
        {
            if (_tabs == null || _tabs.Length != TabStudy || _tabs[TabSpell] == null) return;
            var copy = UnityEngine.Object.Instantiate(_tabs[TabSpell].gameObject, _tabs[TabSpell].transform.parent);
            copy.name = "tab" + TabStudy;
            Transform dot = copy.transform.Find("dot");
            if (dot != null) UnityEngine.Object.Destroy(dot.gameObject);
            var icon = copy.transform.Find("icon")?.GetComponent<Image>();
            if (icon != null)
            {
                icon.sprite = StudyTabIcon;
                Transform lk = icon.transform.Find("lock");
                if (lk != null) UnityEngine.Object.Destroy(lk.gameObject);
            }
            var t = copy.transform.Find("t")?.GetComponent<Text>();
            if (t != null) t.text = "字卡";
            var tabs = new Button[TabStudy + 1];
            for (int i = 0; i < _tabs.Length; i++) tabs[i] = _tabs[i];
            tabs[TabStudy] = copy.GetComponent<Button>();
            _tabs = tabs;
            _view.Tabs = tabs;
        }

        void FitStudy()
        {
            if (_pages == null || _pages.Length <= TabStudy || _pages[TabStudy] == null) return;
            var page = _pages[TabStudy].GetComponent<StudyPage>();
            if (page != null) page.Relayout();
        }

        void BindStudy()
        {
            RectTransform page = _pages[TabStudy];
            if (page == null) return;
            StudyPage.Build(page).Bind(_meta, _layer, () =>
            {
                RefreshTop();
                StudyTabDot();
            });
            StudyTabDot();
        }

        // 字卡有能升的、或者刚开放还没点开过，底栏挂红点。
        void StudyTabDot()
        {
            if (_tabs == null || _tabs.Length <= TabStudy || _tabs[TabStudy] == null) return;
            Transform btn = _tabs[TabStudy].transform;
            HomeReskin.PlaceDot(btn, _meta.AnyStudyReady);
        }

        // 每日副本或无尽副本还有今日次数时，底栏「副本」挂红点。没开放时不挂。
        void DungeonTabDot()
        {
            if (_tabs == null || _tabs.Length <= TabDungeon || _tabs[TabDungeon] == null) return;
            Transform btn = _tabs[TabDungeon].transform;
            HomeReskin.PlaceDot(btn, _meta.EndlessOpen && DungeonPage.HasPlay(_meta));
        }

        // 有刚解锁、还没看过的词条时，底栏「炮台」的牌匾右上角挂红点。
        void ForgeTabDot()
        {
            if (_tabs == null || _tabs.Length <= TabForge || _tabs[TabForge] == null) return;
            Transform btn = _tabs[TabForge].transform;
            HomeReskin.PlaceDot(btn, _meta.ForgeNew != 0 || _meta.SkinNew != 0);
        }

        // 道具攒够了卡和墨、能解锁或升级时，底栏「道具」挂红点。
        void ItemTabDot()
        {
            if (_tabs == null || _tabs.Length <= TabSpell || _tabs[TabSpell] == null) return;
            Transform btn = _tabs[TabSpell].transform;
            HomeReskin.PlaceDot(btn, _meta.AnyItemReady);
        }

        static void RedDot(Button btn, bool on)
        {
            if (btn == null) return;
            HomeReskin.PlaceDot(btn.transform, on);
        }

        // 出征页侧边贴纸，顺序同 SortiePageBuilder.BuildSides。
        const int SideGift = 0;
        const int SideClub = 1;
        const int SideCheckIn = 2;
        const int SideCodex = 3;
        const int SideRank = 4;
        const int SideEvent = 5;
        const int SideMail = 6;

        void BindSeal(HomeSealCell slot, int index)
        {
            if (slot == null) return;
            bool open = _meta.Unlocked(index);
            int cost = _meta.StageCost(index);
            bool afford = _meta.Stamina >= cost;
            bool live = open && afford;
            Paint(slot.Plate, live ? "Ui/panel_card_on" : (open ? "Ui/panel_card" : "Ui/panel_card_dim"), CardSlice);
            if (slot.Lock != null) slot.Lock.gameObject.SetActive(!open);
            if (slot.Number != null)
            {
                slot.Number.gameObject.SetActive(open);
                slot.Number.text = (index + 1).ToString();
                slot.Number.color = live ? InkTheme.TextDark : InkTheme.TextDim;
            }
            if (slot.Stars != null)
                for (int s = 0; s < slot.Stars.Length; s++)
                    if (slot.Stars[s] != null) slot.Stars[s].gameObject.SetActive(false);
            if (slot.Tag != null)
            {
                if (!open || afford) slot.Tag.text = "";
                else
                {
                    slot.Tag.text = "体力 " + cost;
                    slot.Tag.color = InkTheme.Rose;
                }
            }
            if (slot.Button != null)
            {
                slot.Button.interactable = live;
                slot.Button.onClick.RemoveAllListeners();
                int idx = index;
                slot.Button.onClick.AddListener(() => { if (live) _start(idx); });
            }
        }

        void ShowItems(RectTransform page)
        {
            if (page == null) return;
            if (_view != null && _view.SpellTip != null) _view.SpellTip.gameObject.SetActive(false);
            HomeItemPage.Ensure(page, _layer, _meta, () => { RefreshTop(); ItemTabDot(); }).Refresh();
        }

        // ---------- 出征（无预制体时） ----------

        int NextStage()
        {
            int last = 0;
            for (int i = 0; i < GameConstants.StageCount; i++)
            {
                if (!_meta.Unlocked(i)) break;
                last = i;
                if (_meta.Stars[i] <= 0) return i;
            }
            return last;
        }

        void BuildSortie(RectTransform page)
        {
            var host = page.GetComponent<HomeView>();
            if (host == null) host = page.gameObject.AddComponent<HomeView>();
            SortiePageBuilder.Build(page, host);
            int next = NextStage();
            bool canGo = _meta.CanEnter(next);
            var go = UiKit.Btn(page, "go", (_meta.Stars[next] > 0 ? "重打" : "继续") + $"  第 {next + 1} 关",
                new Vector2(0f, GoY), new Vector2(460f, GoH), () => Go(next), true, Pin.Bottom);
            if (!canGo) PanelKit.Dim(go, true);
            _chests = null;
            EnsureChests(page);
        }

        // ---------- 炮台（无预制体时） ----------

        const float RowGap = 12f;

        static readonly Vector4 CardSlice = new Vector4(18f, 18f, 18f, 18f);
        // 词条行底图自带白边、描边和底唇，边要比普通票面宽，拉长时唇才不会被拉扁。
        static readonly Vector4 SkinSlice = new Vector4(30f, 34f, 30f, 30f);
        static readonly Vector4 PillSlice = new Vector4(44f, 8f, 44f, 8f);

        void BuildForge(RectTransform page)
        {
            _showcase = null;
            BindShowcase(page, SkinShowcase.ScreenToPage(page, 0f));
            EnsureForgeChrome(page);
            BuildBoosts(page, SkinShowcase.ScreenToPage(page, SkinShowcase.ListScreenY));
        }

        // 预制体里还烘着旧的棕盘和 2×2 皮肤卡，展台接管之后全部藏掉。
        void LayoutForgeTray()
        {
            if (_view.Board != null) _view.Board.gameObject.SetActive(false);
            if (_view.GunSummary != null)
                _view.GunSummary.transform.parent.gameObject.SetActive(false);
            if (_view.Skins != null)
                foreach (var slot in _view.Skins)
                    if (slot != null) slot.gameObject.SetActive(false);
        }

        void BuildBoosts(RectTransform page, float topY)
        {
            int stars = _meta.ClearedCount();
            _forgeFresh |= _meta.TakeForgeNew();
            var shown = new System.Collections.Generic.List<int>();
            foreach (int i in ForgeOrder())
                if (ListShown(i))
                    shown.Add(i);
            int locked = ForgeCatalog.NextLocked(stars, _meta.Forge);
            int n = shown.Count + (locked >= 0 ? 1 : 0);
            float viewH = Mathf.Max(140f, PageH - topY);
            float gap = RowGap;
            float contentH = 20f + n * HomeForgeRow.Height + Mathf.Max(0, n - 1) * gap + 8f;
            var view = UiKit.Panel(page, "boosts", new Vector2(0f, topY), new Vector2(720f, viewH), Color.clear, Pin.Top);
            view.GetComponent<Image>().raycastTarget = true;
            view.gameObject.AddComponent<RectMask2D>();
            var list = UiKit.Panel(view, "list", Vector2.zero, new Vector2(720f, Mathf.Max(viewH, contentH)), Color.clear, Pin.Top);
            list.GetComponent<Image>().raycastTarget = false;
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = list;
            scroll.horizontal = false;
            scroll.vertical = contentH > viewH + 1f;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 48f;
            for (int i = 0; i < shown.Count; i++)
                BindBoost(ForgeRow(list, "fg" + shown[i], 20f + i * (HomeForgeRow.Height + gap)), shown[i]);
            if (locked >= 0)
                BindBoostTease(ForgeRow(list, "lk" + locked, 20f + shown.Count * (HomeForgeRow.Height + gap)), locked);
            SetForgeCount(page);
        }

        static HomeBoostRow ForgeRow(RectTransform page, string name, float y)
        {
            var box = UiKit.Panel(page, name, new Vector2(0f, y),
                new Vector2(HomeForgeRow.Width, HomeForgeRow.Height), Color.clear, Pin.Top);
            var slot = box.gameObject.AddComponent<HomeBoostRow>();
            slot.Row = box.GetComponent<Image>();
            return slot;
        }
    }
}
