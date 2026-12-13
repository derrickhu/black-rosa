using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InkLine
{
    public sealed partial class GameFlow : MonoBehaviour
    {
        // 买量录屏的自动演示挂在这三处，只在 PROMO_CAPTURE 宏下有实现（GameFlow.Promo.cs）。
        partial void PromoStart(ref bool took);
        partial void PromoBoot(ref bool took);
        partial void PromoTick();

        enum Screen { Lobby, Intro, Battle, Draft, Place, Confirm, Reveal, Result }

        MetaProgress _meta;
        BattleWorld _world;
        BattleView _view;
        BattleHud _hud;
        HomeScreen _home;
        Canvas _canvas;
        RectTransform _layer;
        Screen _screen = Screen.Lobby;
        int _pickStage;
        // 正在打的活动档位，主线关是 -1。
        int _eventTier = -1;
        bool _endless;
        // 每日残局也走闯波那一套（_endless 同时为真），结算和次数另算，不上榜。
        bool _daily;
        bool _frenzy;
        bool _hard;
        bool _speed2x;

        bool PureEndless => _endless && !_daily && !_frenzy && !BattleWorld.PreviewFill && !BattleWorld.GmLook;
        // 这一局的功课已经记过了。赢、输、撤退各走各的路，只记一次。
        bool _tallied;
        ResultInfo _result;
        bool _inkDoubled;
        CardId[] _offer = new CardId[3];
        // 和 _offer 对齐。真表示这一张是铲子，不是字。
        bool[] _offerDig = new bool[3];
        bool _digging;
        CardId _held;
        bool _rerolled;
        // 关掉改装没选，这组牌留着。再开还是这三张，只有看广告重刷才换。
        bool _offerKept;
        // 字卡开放后这一局的三选一字池（账号已解锁的全部字），null 时用关卡自己的池。
        CardId[] _offerPool;
        // 这关还没首通，本关新字仍然抬权重。
        bool _offerFresh;
        int _draftPaid;
        bool _taughtStar;
        bool _dragging;
        // 金币够了自动弹改装。够了先等一小下再弹，免得刚捡到钱画面就被盖住；
        // 玩家自己关掉改装框，说明这会儿想攒钱，静默一阵再弹。
        float _autoWait;
        float _autoMute;
        const float AutoDelay = 0.35f;
        const float AutoMuteAfterClose = 6f;
        string _tip;
        // 第一关：字放下之后才提示怎么瞄准，手指一滑就收掉。
        bool _teachAim;
        // 宝箱位满的挑选页被关掉（箱子还留着）之后，这次先别再挡操作。下次回家再提醒。
        bool _overflowSnooze;
        const string AimTip = "按住底部左右滑，对准敌人";
        Transform _overlay;
        // 新手第一关：_guide 管整局（没有设置、没有广告加炮、抽牌不能关），
        // _teach 是局里的三步教学：1 选字、2 放字、3 滑炮，0 教完了。
        bool _guide;
        int _teach;
        // 再抽到盘上已有的字时教一次升星：4 选那张、5 放到同字上。
        bool _taughtUp;
        GuideMask _mask;
        // 首页道具指引：正在教的道具，-1 是没在教；_itemPhase 1 教解锁、2 教装备。
        int _itemTeach = -1;
        int _itemPhase;
        int _shotPage = -1;
        readonly bool[] _shotGot = new bool[4];
        readonly Queue<string> _codexToasts = new Queue<string>();
        readonly Queue<CodexEntry> _discoveries = new Queue<CodexEntry>();
        float _audioSweep;
        // 启动封面还盖着。第一屏画出来再揭，0 表示已经揭过或不用揭。
        int _loadingCover;

        static GameFlow _it;

        // 转发会把游戏盖住。不先按住的话，切回来会被当成离开游戏：
        // 战斗里弹设置，大厅里云档一回来还会整页重建，看起来像重新进了游戏。
        public static void ArmShareReturn()
        {
            if (_it == null) return;
            _it._holdForShare = true;
            _it._leftGame = false;
        }

        public static void DisarmShareReturn()
        {
            if (_it == null) return;
            _it._holdForShare = false;
            _it._leftGame = false;
        }

        void Start()
        {
            _it = this;
            bool promo = false;
            PromoStart(ref promo);
            if (promo)
            {
                Begin();
                return;
            }
            Analytics.Ensure();
            WxBridge.InitSdk(() => CloudSync.Startup(Begin));
            CloudSync.Imported += OnCloudImported;
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
            if (_it == this) _it = null;
            CloudSync.Imported -= OnCloudImported;
            ItemPanel.Opened -= OnItemPanel;
            ItemPanel.UnlockDone -= OnItemUnlocked;
            ItemPanel.EquipDone -= OnItemEquipped;
        }

        // 进大厅后才到的云端档（启动超时后晚到、或上行被 409 打回）。
        // 战斗里只换存档不打断，结算时就记到新档上。
        void OnCloudImported()
        {
            if (_canvas == null) return;
            // 转发还没回来时不要整页重建。云档先落了盘，回来后玩家这次操作会再存回去。
            if (_holdForShare || Time.realtimeSinceStartup < _shareSettleUntil) return;
            _meta = MetaProgress.Load();
            if (_screen == Screen.Lobby) Enter();
        }

        void Begin()
        {
            if (_canvas != null) return;
            _meta = MetaProgress.Load();
            _canvas = UiKit.CreateCanvas("InkUI");
            _layer = _canvas.GetComponent<RectTransform>();
            GmBar.Preview = GmPreview;
            GmBar.Look = StartLook;
            GmBar.Trio = StartTrio;
            GmBar.Fresh = StartFresh;
            ScreenFit.Apply(Camera.main, _canvas);
            string force = Path.Combine(Application.dataPath, "../Library/ink_shot_preview.force");
            if (File.Exists(force))
                BattleWorld.PreviewFill = true;
            WxBridge.OnHide(NoteLeft);
            WxBridge.OnShow(NoteBack);
            WxBridge.InstallShare();
            WxRecommend.Preload();
            ItemPanel.Opened += OnItemPanel;
            ItemPanel.UnlockShown += _ => CloseMask();
            ItemPanel.UnlockDone += OnItemUnlocked;
            ItemPanel.EquipDone += OnItemEquipped;
            bool promo = false;
            PromoBoot(ref promo);
            if (promo) return;
            if (BattleWorld.PreviewFill)
            {
                ShowHome();
                StartStage(0);
            }
            else Enter();
            _loadingCover = 2;
            StartCoroutine(WechatGift.Sync(_meta, _layer, RefreshHomeWallet));
            StartCoroutine(Mailbox.Refresh(RefreshHomeWallet));
        }

        // 新玩家不看首页，直接进第一关；指引走到一半杀进程的，回到对应那一步。
        void Enter()
        {
            if (_meta.GuideStep == MetaProgress.GuideBattle) StartStage(0);
            else if (_meta.GuideStep == MetaProgress.GuideForge) ShowHome(HomeScreen.TabForge);
            else ShowHome();
        }

        void OnApplicationPause(bool paused)
        {
            // 编辑器一切出游戏视图就会暂停，不在这里弹设置。真机切后台走微信的 OnHide。
            if (Application.isEditor) return;
            if (paused) NoteLeft();
            else NoteBack();
        }

        void Update()
        {
            if (_loadingCover > 0)
            {
                _loadingCover--;
                if (_loadingCover == 0) WxBridge.HideLoadingCover();
            }
            if (_canvas == null) return;
            bool fastBattle = PureEndless && _speed2x && _screen == Screen.Battle
                && _world != null && !_world.Paused && !_world.Victory && !_world.Defeat && !_askingRetreat;
            float wantScale = fastBattle ? 2f : 1f;
            if (Mathf.Abs(Time.timeScale - wantScale) > 0.01f) Time.timeScale = wantScale;
            PromoTick();
            if (_leftGame)
            {
                _leftGame = false;
                if (Time.realtimeSinceStartup < _shareSettleUntil) return;
                PauseForReturn();
            }
            ScreenFit.Apply(Camera.main, _canvas);
            AudioBus.Duck(_screen == Screen.Draft || _screen == Screen.Confirm || _screen == Screen.Reveal || _screen == Screen.Result);
            AudioBus.Tick();
            _audioSweep -= Time.unscaledDeltaTime;
            if (_audioSweep <= 0f)
            {
                _audioSweep = 0.35f;
                AudioBus.Sweep(_layer);
            }
            InkPointer.Pump();
            if (InkPointer.Down) AudioBus.Unlock();
            bool uiHit = EventSystemOverUi();
            if (_screen == Screen.Lobby && _home != null) _home.Tick();
            if (_screen == Screen.Intro || _screen == Screen.Battle || _screen == Screen.Place || _screen == Screen.Draft
                || _screen == Screen.Confirm || _screen == Screen.Reveal)
            {
                if (_world != null && _hud != null)
                {
                    // 掉落物要飞进顶栏，得先知道两个药丸现在在世界的哪儿 ——
                    // 安全区一变（转屏、不同机型）位置就不一样，不能写死。
                    _world.GoldChip = BattleHud.ChipInWorld(_hud.GoldChip, _world.GoldChip);
                    _world.InkChip = BattleHud.ChipInWorld(_hud.InkChip, _world.InkChip);
                }
                if (_world != null && _screen == Screen.Battle)
                {
                    // 拖动中途滑到按钮上松手，也得把这次拖动收掉，不然自动改装一直被挡着。
                    if (!uiHit || _dragging) HandleRail();
                    // 切后台再回来，这一帧的 deltaTime 能到几十秒。按这个往前算，
                    // 波次和道具时长会一下跳完，看起来就是卡住。
                    float stepDt = Mathf.Min(Time.unscaledDeltaTime, 0.04f);
                    _world.Tick(stepDt);
                    if (fastBattle && !_world.Paused && !_world.Victory && !_world.Defeat)
                        _world.Tick(stepDt);
                    PumpCodexToast();
                    PumpDiscovery();
                    TickAutoDraft();
                }
                if (_world != null && _view != null)
                {
                    _view.Sync(_world);
                    if (_screen == Screen.Place) PaintPlaceHighlights();
                }
                // 先把最后一帧画出来再结算。原先胜负一成立就 return，
                // 死亡当帧的画面被跳过，怪还站在场上通关页就盖上来了。
                if (_world != null && _screen == Screen.Battle && !_askingRetreat)
                {
                    if (_world.Victory) { Finish(true); return; }
                    if (_world.Defeat) { Finish(false); return; }
                }
                if (_hud != null)
                {
                    if (BattleWorld.PreviewFill && _world != null && !string.IsNullOrEmpty(_world.PreviewLabel))
                        _tip = _world.PreviewLabel;
                    _hud.Refresh(_world, _screen == Screen.Battle, _tip);
                }
                if (BattleWorld.PreviewFill && _world != null && _screen == Screen.Battle)
                    TryCapturePreview();
                if (!uiHit && _screen == Screen.Place) HandlePlaceClick();
            }
        }

        void ReloadSave()
        {
            _meta = MetaProgress.Load();
            Enter();
        }

        void ShowHome() => ShowHome(HomeScreen.TabSortie);

        bool _askingRetreat;
        bool _leftGame;
        // 看广告加炮时战斗已经停了。广告自己会触发切后台，不能再弹一层设置把暂停状态弄乱。
        bool _holdForAd;
        bool _holdForShare;
        // 转发界面回来时，OnShow 和 OnApplicationPause 会各叫一次。这段时间里不再弹设置。
        float _shareSettleUntil;
        // 红包这类原生页盖住时，不要在底下把三选一弹出来。回来再留一拍，松手那下不会点到牌上。
        float _inputQuietUntil;

        // 切出去、锁屏、被盖住。回来时设置页已经在上面，点继续才接着打。
        void NoteLeft()
        {
            if (_holdForAd || _holdForShare) return;
            _inputQuietUntil = float.PositiveInfinity;
            InkPointer.ArmFresh();
            _dragging = false;
            AbortUnfinishedDraft();
            _leftGame = true;
            PauseForReturn();
        }

        void NoteBack()
        {
            _inputQuietUntil = Time.realtimeSinceStartup + 1.2f;
            InkPointer.ArmFresh();
            _dragging = false;
            StartCoroutine(WechatGift.Sync(_meta, _layer, RefreshHomeWallet));
            StartCoroutine(Mailbox.Refresh(RefreshHomeWallet));
            if (_holdForShare || Time.realtimeSinceStartup < _shareSettleUntil)
            {
                bool finish = _holdForShare;
                _holdForShare = false;
                _shareSettleUntil = Time.realtimeSinceStartup + 1.2f;
                _leftGame = false;
                if (finish) WxBridge.FinishShareReturn();
                return;
            }
            if (_holdForAd) return;
            _leftGame = true;
        }

        void RefreshHomeWallet()
        {
            if (_home != null) _home.RefreshWallet();
        }

        void PauseForReturn()
        {
            if (_world == null || _hud == null || _askingRetreat || _guide) return;
            if (_screen == Screen.Lobby || _screen == Screen.Result) return;
            OpenSettings();
        }

        // 战斗里的设置：音乐、音效、继续，或者撤退。体力进关就扣了，撤退不退。
        void OpenSettings()
        {
            if (_world == null || _askingRetreat || _hud == null || _guide) return;
            if (_screen == Screen.Lobby) return;
            _askingRetreat = true;
            Time.timeScale = 1f;
            bool wasPaused = _world.Paused;
            _world.Paused = true;
            RectTransform dim = null;
            void Stay()
            {
                if (!_askingRetreat) return;
                AudioBus.Tap();
                _askingRetreat = false;
                if (_world != null) _world.Paused = wasPaused;
                if (dim != null) Destroy(dim.gameObject);
            }
            void Leave()
            {
                if (!_askingRetreat) return;
                AudioBus.Tap();
                _askingRetreat = false;
                if (dim != null) Destroy(dim.gameObject);
                if (BattleWorld.GmLook)
                {
                    BattleWorld.GmLook = false;
                    BattleWorld.GmLookKind = -1;
                    ShowHome();
                    return;
                }
                // 无尽/狂潮撤退也按已取得的成绩直接结算，不白打。
                if (_frenzy)
                {
                    SettleFrenzy(false);
                    return;
                }
                if (_endless)
                {
                    SettleEndless(false);
                    return;
                }
                int pct = _world == null ? 0 : Mathf.Clamp(Mathf.RoundToInt(_world.Progress * 100f), 0, 99);
                Analytics.LevelFail("give_up", pct);
                Tally(false);
                bool fromEvent = _eventTier >= 0;
                ShowHome();
                if (fromEvent) _home?.OpenEvent();
            }

            string leaveNote = BattleWorld.GmLook ? "这局只是预览，撤退不记进度"
                : _frenzy ? "提前收兵将按当前击破数直接结算，次数不退还"
                : _endless ? "撤退按已打完的波数结算，次数不退还"
                : _eventTier >= 0 ? "撤退不存金币，次数也不退还" : "撤退后没有奖励，体力也不退还";
            dim = SettingsPanel.Show(_layer, leaveNote, Stay, Leave);
        }

        void RefreshHome()
        {
            if (_home != null) _home.RefreshWallet();
        }

        // 新宝箱没处放时先弹出挑选。选完才继续；关掉只是先留着，这次不再挡。
        bool HoldOverflow(System.Action then)
        {
            if (_overflowSnooze || !_meta.HasOverflow || _layer == null) return false;
            if (_layer.Find("chest_overflow") != null) return true;
            ChestOverflowView.Show(_layer, _meta, RefreshHome, () =>
            {
                if (_meta.HasOverflow) _overflowSnooze = true;
                then?.Invoke();
            });
            return true;
        }

        void ShowHome(int tab)
        {
            _meta.StorePending();
            if (_screen == Screen.Result && HoldOverflow(() => ShowHome(tab))) return;
            Time.timeScale = 1f;
            _screen = Screen.Lobby;
            ClearLayer();
            if (_view != null) { _view.Dispose(); _view = null; }
            _world = null;
            _hud = null;
            BattleHud.ReleaseCamera();
            if (DouyinBridge.IsDouyin) DouyinBridge.StopRecord();
            _guide = false;
            _teach = 0;
            _eventTier = -1;
            _endless = false;
            _frenzy = false;
            InkSprites.EnemyTheme = null;
            _home = HomeScreen.Build(_layer, _meta, StartStage, ReloadSave, tab);
            _home.StartEvent = StartEvent;
            _home.StartEndless = StartEndless;
            _home.StartDaily = StartDaily;
            _home.StartFrenzy = StartFrenzy;
            _home.StartHard = StartHard;
            AudioBus.Music("bgm_home");
            AudioBus.Warm("bgm_battle");
            if (_meta.DailyOpen) AudioBus.Warm("bgm_daily");
            if (_meta.EndlessOpen || _meta.FrenzyOpen) AudioBus.Warm("bgm_endless");
            _home.TabPicked += OnHomeTab;
            _home.ForgeBought += OnHomeForge;
            _home.ChestOpened += OnChestPanel;
            _itemTeach = -1;
            ItemPanel.HoldEquip = false;
            bool remindChest = _overflowSnooze && _meta.HasOverflow;
            if (HoldOverflow(GuideHome)) return;
            GuideHome();
            if (remindChest) InkToast.Show(_layer, "新宝箱先留着，出征页上可以再放");
            MaybeRecommend();
        }

        // 通关第二章之后，第一次回到首页再拉起。结算页还在播横幅和砸星，不在那里盖。
        void MaybeRecommend()
        {
            if (_holdForShare || _meta == null || _meta.Guiding) return;
            if (!_meta.ChapterCleared(GameConstants.RecommendChapter)) return;
            WxRecommend.TryShow();
        }

        // ---------- 新手指引：首页这半段（升伤害 → 开箱 → 领奖励 → 弹弓 → 出征第二关） ----------

        void GuideHome()
        {
            if (_home == null) return;
            int step = _meta.GuideStep;
            _home.ChestFree = step == MetaProgress.GuideChest;
            if (step == MetaProgress.GuideForge) GuideForge();
            else if (step == MetaProgress.GuideChest) GuideChest();
            else if (step == MetaProgress.GuideGift) GuideGift();
            else if (step == MetaProgress.GuideItem) GuideItem();
            else if (step == MetaProgress.GuideSortie) GuideSortie();
            else if (!_meta.ItemGuideDone && _meta.FirstUnlockable >= 0) GuideItem();
            else
            {
                CloseMask();
                MaybeCheckIn();
            }
        }

        // 每天第一次停在出征页时弹出签到。关不关、签不签，当天都只弹这一次。
        // 新手指引还占着首页时不弹，等指引走完再进出征才算。
        void MaybeCheckIn()
        {
            if (BattleWorld.PreviewFill || _home == null || _layer == null) return;
            if (_home.Tab != HomeScreen.TabSortie || !_meta.CheckPopDue) return;
            if (_layer.Find("check_in") != null) return;
            _meta.MarkCheckPop();
            AudioBus.Tap();
            CheckInPanel.Show(_layer, _meta, () => { if (_home != null) _home.RefreshWallet(); });
        }

        // 升完伤害教开箱：点宝箱 → 免费加速 → 打开 → 看完开箱演出接新手奖励。
        void GuideChest()
        {
            int slot = _meta.FirstChestSlot;
            if (slot < 0)
            {
                _meta.SetGuide(MetaProgress.GuideGift);
                GuideHome();
                return;
            }
            if (_home.Tab != HomeScreen.TabSortie)
            {
                PointAt(_home.TabRect(HomeScreen.TabSortie), "通关送了宝箱，去出征页看看");
                return;
            }
            PointAt(_home.ChestRect(slot), "点开宝箱");
        }

        void OnChestPanel(ChestPanel panel)
        {
            if (_meta.GuideStep != MetaProgress.GuideChest || panel == null) return;
            if (_meta.ChestStateOf(_meta.FirstChestSlot) == ChestState.Ready)
                PointAt(panel.OpenRect, "打开宝箱");
            else
                PointAt(panel.SpeedRect, "不同宝箱等待时间不同\n这次可以免费解锁", panel.StateRect);
            panel.Sped += () => PointAt(panel.OpenRect, "加速好了，打开宝箱");
            panel.Opening += CloseMask;
            panel.Revealed += () =>
            {
                if (_meta.GuideStep != MetaProgress.GuideChest) return;
                _meta.SetGuide(MetaProgress.GuideGift);
                GuideHome();
            };
        }

        // ---------- 道具指引：新手奖励后教弹弓；以后第一次攒够别的卡也走这里 ----------

        void GuideItem()
        {
            bool sling = _meta.GuideStep == MetaProgress.GuideItem;
            int pinned = (int)ItemId.Snipe;
            if (sling && _meta.EquippedSlot(pinned) >= 0)
            {
                ExplainShelf();
                return;
            }
            if (sling && _meta.ItemRank(pinned) <= 0 && !_meta.CanUpgradeItem(pinned, out _))
            {
                _itemTeach = -1;
                ItemPanel.HoldEquip = false;
                _meta.SetGuide(MetaProgress.GuideSortie);
                GuideSortie();
                return;
            }
            int item = _itemTeach >= 0 ? _itemTeach : (sling ? pinned : _meta.FirstUnlockable);
            if (item < 0)
            {
                CloseMask();
                return;
            }
            if (_itemTeach < 0)
            {
                _itemTeach = item;
                _itemPhase = _meta.ItemRank(item) > 0 ? 2 : 1;
                ItemPanel.HoldEquip = _itemPhase == 1;
            }
            if (_home.Tab != HomeScreen.TabSpell)
            {
                PointAt(_home.TabRect(HomeScreen.TabSpell), sling ? "弹弓卡攒够了\n去道具页" : "道具卡攒够了，去解锁道具");
                return;
            }
            PointAt(_home.ItemCardRect(item), sling
                ? (_itemPhase == 1 ? "点开弹弓" : "再点开弹弓，把它装上")
                : (_itemPhase == 1 ? "点开这个道具" : "再点开它，把它装上"));
        }

        void OnItemPanel(ItemPanel panel)
        {
            if (_itemTeach < 0 || panel == null || panel.Item != _itemTeach) return;
            bool sling = _meta.GuideStep == MetaProgress.GuideItem;
            if (_itemPhase == 1) PointAt(panel.UpRect, sling ? "点解锁，把弹弓升起来" : "攒够卡了，点解锁");
            else PointAt(panel.EquipRect, "点装备，下一局自动放出来");
        }

        void OnItemUnlocked(int item)
        {
            if (item != _itemTeach || _home == null) return;
            _itemPhase = 2;
            ItemPanel.HoldEquip = false;
            GuideItem();
        }

        void OnItemEquipped(int item)
        {
            if (item != _itemTeach) return;
            bool sling = _meta.GuideStep == MetaProgress.GuideItem;
            _itemTeach = -1;
            ItemPanel.HoldEquip = false;
            if (sling)
            {
                ExplainShelf();
                return;
            }
            _meta.SetItemGuideDone();
            CloseMask();
            InkToast.Show(_layer, "装好了，进关后道具会自动释放");
        }

        // 装上之后先把道具栏亮出来讲一句，点一下再去出征。
        void ExplainShelf()
        {
            if (_home == null) return;
            if (_home.Tab != HomeScreen.TabSpell)
            {
                PointAt(_home.TabRect(HomeScreen.TabSpell), "看看道具栏");
                return;
            }
            RectTransform shelf = _home.ItemShelfRect();
            if (shelf == null)
            {
                FinishSlingshot();
                return;
            }
            int slot = _meta.EquippedSlot((int)ItemId.Snipe);
            RectTransform cell = _home.ItemSlotRect(slot);
            ShowMask().HoleOn(shelf, 12f);
            _mask.FingerOn(cell != null ? cell : shelf);
            _mask.Say("弹弓装在道具栏\n进关后会自动放出");
            _mask.WhenTapped(FinishSlingshot);
        }

        void FinishSlingshot()
        {
            _itemTeach = -1;
            ItemPanel.HoldEquip = false;
            _meta.SetItemGuideDone();
            _meta.SetGuide(MetaProgress.GuideSortie);
            GuideSortie();
        }

        void GuideForge()
        {
            if (_meta.ForgeLevel((int)ForgeLine.Damage) > 0)
            {
                _meta.SetGuide(MetaProgress.GuideGift);
                GuideGift();
                return;
            }
            if (_home.Tab != HomeScreen.TabForge)
            {
                PointAt(_home.TabRect(HomeScreen.TabForge), "去炮台");
                return;
            }
            RectTransform act = _home.BoostAct((int)ForgeLine.Damage);
            if (act == null)
            {
                _meta.SetGuide(MetaProgress.GuideGift);
                GuideGift();
                return;
            }
            PointAt(act, "升级伤害，下一局就生效");
        }

        void GuideGift()
        {
            CloseMask();
            GuideGiftPanel.Show(_layer, _meta, _home.TabRect(HomeScreen.TabSpell), () =>
            {
                if (_home == null) return;
                _home.RefreshWallet();
                GuideHome();
            });
        }

        void GuideSortie()
        {
            if (_home.Tab != HomeScreen.TabSortie)
            {
                PointAt(_home.TabRect(HomeScreen.TabSortie), "去出征");
                return;
            }
            RectTransform go = _home.GoRect;
            if (go == null)
            {
                _meta.SetGuide(MetaProgress.GuideDone);
                CloseMask();
                MaybeCheckIn();
                return;
            }
            PointAt(go, "开始第二关");
        }

        void PointAt(RectTransform target, string say, RectTransform clear = null)
        {
            if (target == null)
            {
                CloseMask();
                return;
            }
            ShowMask().HoleOn(target, 10f);
            _mask.ClearOf(clear);
            _mask.TapHole();
            _mask.Say(say);
        }

        void OnHomeTab(int tab)
        {
            int step = _meta.GuideStep;
            if (step == MetaProgress.GuideForge || step == MetaProgress.GuideChest || step == MetaProgress.GuideItem
                || step == MetaProgress.GuideSortie || _itemTeach >= 0)
                GuideHome();
            else
                MaybeCheckIn();
        }

        // 升级的庆祝先演完，再收遮罩去教开箱。
        void OnHomeForge(int line)
        {
            if (_meta.GuideStep != MetaProgress.GuideForge || line != (int)ForgeLine.Damage) return;
            ShowMask().Block(false);
            _meta.SetGuide(MetaProgress.GuideChest);
            HomeScreen home = _home;
            UiAnim.On(_mask).At(1.1f, () =>
            {
                if (_home != home || _home == null) return;
                GuideHome();
            });
        }

        void StartStage(int index)
        {
            _meta.StorePending();
            if (HoldOverflow(() => StartStage(index))) return;
            _overflowSnooze = false;
            bool guide = index == 0 && _meta.GuideStep == MetaProgress.GuideBattle && !BattleWorld.PreviewFill;
            // 新手第一关不收体力，输了重打也不收。
            if (!BattleWorld.PreviewFill && !guide)
            {
                int cost = _meta.StageCost(index);
                if (!_meta.CanEnter(index)) return;
                _meta.SpendStamina(cost);
            }
            if (_meta.GuideStep == MetaProgress.GuideSortie) _meta.SetGuide(MetaProgress.GuideDone);
            _guide = guide;
            _teach = guide ? 1 : 0;
            _pickStage = index;
            _eventTier = -1;
            _endless = false;
            _daily = false;
            _frenzy = false;
            _hard = false;
            _teachAim = index == 0 && !guide;
            BeginBattle(StageCatalog.Get(index));
            if (_world != null && _world.Stage.Dig)
                _world.ShowToast("格子埋着，改装里的铲子能挖开", 2.4f);
        }

        // 精英：体力和主线一样收，章内按顺序开。
        void StartHard(int index)
        {
            _meta.StorePending();
            if (HoldOverflow(() => StartHard(index))) return;
            _overflowSnooze = false;
            if (!_meta.HardUnlocked(index) || !_meta.CanEnter(index)) return;
            _meta.SpendStamina(_meta.StageCost(index));
            _guide = false;
            _teach = 0;
            _pickStage = index;
            _eventTier = -1;
            _endless = false;
            _daily = false;
            _frenzy = false;
            _hard = true;
            _teachAim = false;
            BeginBattle(StageCatalog.HardStage(index));
            _world.ShowToast(_world.Stage.Dig
                ? "精英：怪更硬。格子埋着，铲子能挖开"
                : "精英：怪更硬，洋红色的带魔化词缀", 2.4f);
        }

        // 每日残局：扣当天次数，不扣体力。全服同一局。
        void StartDaily()
        {
            if (!_meta.DailyOpen) return;
            _meta.StorePending();
            if (HoldOverflow(StartDaily)) return;
            _overflowSnooze = false;
            if (!_meta.SpendDailyPlay()) return;
            _guide = false;
            _teach = 0;
            _eventTier = -1;
            _endless = true;
            _daily = true;
            _frenzy = false;
            _hard = false;
            _teachAim = false;
            StageDef stage = StageCatalog.DailyStage(DayClock.Today, DayClock.Week);
            BeginBattle(stage);
            _world.ShowToast("今日词缀 · " + stage.Rule.Name + "：" + stage.Rule.Desc, 3f);
        }

        // 招财进宝：扣当天的活动次数，不扣体力。
        void StartEvent(int tier)
        {
            if (!_meta.EventOpen || !_meta.EventTierOpen(tier)) return;
            _meta.StorePending();
            if (HoldOverflow(() => StartEvent(tier))) return;
            _overflowSnooze = false;
            if (!_meta.SpendEventPlay()) return;
            _guide = false;
            _teach = 0;
            _eventTier = tier;
            _endless = false;
            _daily = false;
            _frenzy = false;
            _hard = false;
            _teachAim = false;
            BeginBattle(StageCatalog.EventStage(tier, _meta.EventPool()));
            if (_meta.EventDone) _world.ShowToast("奖励已全部领取，本局不会获得任何奖励", 2.4f);
        }

        // 无尽：扣当天的无尽次数，不扣体力。字池和活动一样，打到哪关就用那关的字。
        void StartEndless() => StartEndless(0);

        void StartEndless(int skipWaves)
        {
            if (!_meta.EndlessOpen) return;
            _meta.StorePending();
            if (HoldOverflow(() => StartEndless(skipWaves))) return;
            _overflowSnooze = false;
            if (!_meta.SpendEndlessPlay()) return;
            _guide = false;
            _teach = 0;
            _eventTier = -1;
            _endless = true;
            _daily = false;
            _frenzy = false;
            _hard = false;
            _teachAim = false;
            StageRule rule = StageRules.ThisWeek;
            CardId[] pool = _meta.EventPool();
            int maxSkip = StageCatalog.EndlessSkipWave(_meta.EndlessBest);
            int actualSkip = skipWaves > 0 ? Mathf.Clamp(skipWaves, 0, maxSkip) : 0;
            PresetGlyph[] preset = actualSkip > 0 ? _meta.BuildEndlessSkipPreset(pool) : null;
            BeginBattle(StageCatalog.EndlessStage(pool, rule, actualSkip, preset));
            if (actualSkip > 0)
            {
                _world.ShowToast($"破阵直通第 {actualSkip + 1} 波 · 已配发双列成词与前 {actualSkip} 波军饷灵墨", 3.2f);
            }
            else
            {
                string best = _meta.EndlessWeekBest > 0 ? "，本周最好第 " + _meta.EndlessWeekBest + " 波" : "";
                _world.ShowToast("本周词缀 · " + rule.Name + "：" + rule.Desc + best, 3f);
            }
        }

        // 百鬼狂潮：扣当天狂潮次数，不扣体力，96 秒爽刷割草。
        void StartFrenzy()
        {
            if (!_meta.FrenzyOpen) return;
            _meta.StorePending();
            if (HoldOverflow(StartFrenzy)) return;
            _overflowSnooze = false;
            if (!_meta.SpendFrenzyPlay()) return;
            _guide = false;
            _teach = 0;
            _eventTier = -1;
            _endless = false;
            _daily = false;
            _frenzy = true;
            _hard = false;
            _teachAim = false;
            BeginBattle(StageCatalog.FrenzyStage(_meta.EventPool(), _meta.ClearedCount() / GameConstants.ChapterSize));
            _world.ShowToast("百鬼狂潮：中央灵砚直冲 ★4 极意，射碎墨晶白送字牌！", 3.2f);
        }

        // 首页 GM：盘上已经是鬼火和失魂，两门炮对准这两列。不扣体力，不记进度。
        void StartLook()
        {
            _guide = false;
            _teach = 0;
            _pickStage = 0;
            _eventTier = -1;
            _endless = false;
            _daily = false;
            _hard = false;
            _teachAim = false;
            BeginBattle(LookStage(), true);
        }

        // 首页 GM：三门炮分别是风火轮、穿云箭、定海针。不扣体力，不记进度。
        void StartTrio()
        {
            _guide = false;
            _teach = 0;
            _pickStage = 0;
            _eventTier = -1;
            _endless = false;
            _daily = false;
            _hard = false;
            _teachAim = false;
            BeginBattle(TrioStage(), true, 1);
        }

        // 首页 GM：五门炮从左到右是雷诀、崩山、坍缩、旋风、回锋。
        void StartFresh()
        {
            _guide = false;
            _teach = 0;
            _pickStage = 0;
            _eventTier = -1;
            _endless = false;
            _daily = false;
            _hard = false;
            _teachAim = false;
            BeginBattle(FreshStage(), true, 2);
        }

        static StageDef FreshStage()
        {
            const int each = 18;
            var spawns = new SpawnSpec[each * 5];
            var bodies = new int[spawns.Length];
            int n = 0;
            for (int i = 0; i < each; i++)
            {
                float t = 0.35f + i * 3.6f;
                spawns[n] = new SpawnSpec(t, EnemyId.Ball, 0);
                bodies[n++] = 1;
                spawns[n] = new SpawnSpec(t + 0.15f, EnemyId.Chubby, 1);
                bodies[n++] = 1;
                spawns[n] = new SpawnSpec(t + 0.3f, EnemyId.Chubby, 2);
                bodies[n++] = 1;
                spawns[n] = new SpawnSpec(t + 0.45f, EnemyId.Chubby, 3);
                bodies[n++] = 1;
                spawns[n] = new SpawnSpec(t + 0.6f, EnemyId.Chubby, 4);
                bodies[n++] = 1;
            }
            return new StageDef
            {
                Index = 0,
                Chapter = 0,
                Title = "看特效",
                Name = "雷诀 · 崩山 · 坍缩 · 旋风 · 回锋",
                Mask = new[] { "XXXXXX", "XXXXXX" },
                Pool = new CardId[0],
                Waves = new[] { new WaveDef(each * 3.6f + 12f, spawns) },
                Bodies = new[] { bodies },
                Hp = 1f,
                Preset = new[]
                {
                    new PresetGlyph(0, 0, CardId.Thunder, 3),
                    new PresetGlyph(0, 1, CardId.Slash, 3),
                    new PresetGlyph(1, 0, CardId.Break, 3),
                    new PresetGlyph(1, 1, CardId.Heavy, 3),
                    new PresetGlyph(2, 0, CardId.Gather, 3),
                    new PresetGlyph(2, 1, CardId.Explode, 3),
                    new PresetGlyph(3, 0, CardId.Wind, 3),
                    new PresetGlyph(3, 1, CardId.Gather, 3),
                    new PresetGlyph(4, 0, CardId.Rebound, 3),
                    new PresetGlyph(4, 1, CardId.Pierce, 3),
                },
                Backdrop = "Bg/battle_bg_13",
            };
        }

        static StageDef LookStage()
        {
            const int each = 28;
            var spawns = new SpawnSpec[each * 2];
            var bodies = new int[spawns.Length];
            int n = 0;
            for (int i = 0; i < each; i++)
            {
                float t = 0.3f + i * 3.2f;
                spawns[n] = new SpawnSpec(t, EnemyId.Chubby, 2);
                bodies[n++] = 1;
                spawns[n] = new SpawnSpec(t + 0.4f, EnemyId.Chubby, 3);
                bodies[n++] = 1;
            }
            return new StageDef
            {
                Index = 0,
                Chapter = 0,
                Title = "看特效",
                Name = "鬼火 · 失魂",
                Mask = new[] { "XXXXXX", "XXXXXX" },
                Pool = new CardId[0],
                Waves = new[] { new WaveDef(each * 3.2f + 12f, spawns) },
                Bodies = new[] { bodies },
                Hp = 1f,
                Preset = new[]
                {
                    new PresetGlyph(2, 0, CardId.Fire, 3),
                    new PresetGlyph(2, 1, CardId.Shadow, 3),
                    new PresetGlyph(3, 0, CardId.Confuse, 3),
                    new PresetGlyph(3, 1, CardId.Seal, 3),
                },
                Backdrop = "Bg/battle_bg_13",
            };
        }

        static StageDef TrioStage()
        {
            const int each = 24;
            var spawns = new SpawnSpec[each * 3];
            var bodies = new int[spawns.Length];
            int n = 0;
            for (int i = 0; i < each; i++)
            {
                float t = 0.4f + i * 3.4f;
                spawns[n] = new SpawnSpec(t, EnemyId.Chubby, 2);
                bodies[n++] = 1;
                spawns[n] = new SpawnSpec(t + 0.35f, EnemyId.Chubby, 3);
                bodies[n++] = 1;
                spawns[n] = new SpawnSpec(t + 0.7f, EnemyId.Chubby, 4);
                bodies[n++] = 1;
            }
            return new StageDef
            {
                Index = 0,
                Chapter = 0,
                Title = "看特效",
                Name = "风火轮 · 穿云箭 · 定海针",
                Mask = new[] { "XXXXXX", "XXXXXX", "XXXXXX" },
                Pool = new CardId[0],
                Waves = new[] { new WaveDef(each * 3.4f + 12f, spawns) },
                Bodies = new[] { bodies },
                Hp = 1f,
                Preset = new[]
                {
                    new PresetGlyph(2, 0, CardId.Fire, 3),
                    new PresetGlyph(2, 1, CardId.Wind, 3),
                    new PresetGlyph(2, 2, CardId.Rebound, 3),
                    new PresetGlyph(3, 0, CardId.Myriad, 3),
                    new PresetGlyph(3, 1, CardId.Arrow, 3),
                    new PresetGlyph(3, 2, CardId.Pierce, 3),
                    new PresetGlyph(4, 0, CardId.Ice, 3),
                    new PresetGlyph(4, 1, CardId.Earth, 3),
                    new PresetGlyph(4, 2, CardId.Gather, 3),
                },
                Backdrop = "Bg/battle_bg_13",
            };
        }

        // 埋点里的关卡号。主线是正数，活动是 -1~-3，无尽、每日、狂潮各一个，精英在主线号上加 1000。
        const int EndlessLevelId = -100;
        const int DailyLevelId = -101;
        const int FrenzyLevelId = -102;
        const int HardLevelBase = 1000;

        void BeginBattle(StageDef stage, bool look = false, int lookKind = 0)
        {
            BattleWorld.GmLook = look;
            BattleWorld.GmLookKind = look ? lookKind : -1;
            _home = null;
            _taughtStar = false;
            _taughtUp = false;
            _tallied = false;
            _tip = "";
            InkSprites.EnemyTheme = stage.Event ? InkSprites.EventTheme : null;
            _world = new BattleWorld();
            _world.ItemRanks = _meta.ItemLevel;
            _meta.TakeStudy(stage.Daily, out _world.StudyGlyph, out _world.StudyWord,
                out _world.StudyTrialGlyph, out _world.StudyTrialWord);
            _world.Seals = _meta.TakeSeals(stage.Daily);
            _offerPool = !stage.Daily && _meta.StudyOpen ? _meta.AccountPool(stage) : null;
            _offerFresh = !stage.Endless && !stage.Event && !stage.Frenzy && !_meta.StageCleared(stage);
            _world.Begin(stage, _meta.Forged, look ? new int[0] : _meta.Equipped);
            _world.ApplySkin(_meta.Skin);
            if (!look && DouyinBridge.IsDouyin) DouyinBridge.StartRecord(120);
            if (look)
            {
                if (lookKind == 1)
                {
                    _world.GmWatch(3, FieldLayout.ColumnX(2), -1);
                    _world.ShowToast("左炮风火轮，中炮穿云箭，右炮定海针。看完去设置里撤退", 3.4f);
                }
                else if (lookKind == 2)
                {
                    _world.GmWatch(5, FieldLayout.ColumnX(0), -1);
                    _world.ShowToast("从左到右：雷诀、崩山、坍缩、旋风、回锋。看完去设置里撤退", 3.6f);
                }
                else
                {
                    _world.GmWatch(2, FieldLayout.ColumnX(2), 2);
                    _world.ShowToast("左炮鬼火，右炮失魂。看完去设置里撤退", 3.2f);
                }
            }
            _world.CodexHit = look ? null : OnCodex;
            _codexToasts.Clear();
            _discoveries.Clear();
            if (_view != null) _view.Dispose();
            _view = new BattleView(null);
            if (stage.Event) _view.SetBackdrop(StageCatalog.EventBackdrop);
            else if (!string.IsNullOrEmpty(stage.Backdrop)) _view.SetBackdrop(stage.Backdrop);
            else _view.SetBackdrop(_world.Stage.Chapter);
            _view.EmitterSkin = _meta.Skin;
            _view.EmitterTint = _meta.SkinTint;
            if (!BattleWorld.PreviewFill && !look)
            {
                int levelId = stage.Daily ? DailyLevelId : stage.Frenzy ? FrenzyLevelId : stage.Endless ? EndlessLevelId
                    : stage.Event ? -(stage.EventTier + 1)
                    : stage.Hard ? HardLevelBase + stage.Index + 1 : stage.Index + 1;
                Analytics.LevelStart(levelId, stage.Name ?? "");
            }
            BuildBattleHud();
            if (stage.Event) _hud.InkChip.gameObject.SetActive(false);
            _autoWait = stage.StartWave > 0 ? AutoDelay : 0f;
            _autoMute = 0f;
            _offerKept = false;
            _digging = false;
            _rerolled = false;
            _dragging = false;
            // 每日关也标着 Endless。先看每日，不然会和无限播同一首。
            AudioBus.Music(stage.Daily ? "bgm_daily" : (stage.Endless || stage.Frenzy) ? "bgm_endless" : "bgm_battle");
            if (BattleWorld.PreviewFill || look)
            {
                _screen = Screen.Battle;
                return;
            }
            _screen = Screen.Intro;
            BattleBanner.Show(_layer, () =>
            {
                if (_world == null || _screen != Screen.Intro) return;
                _screen = Screen.Battle;
            });
        }

        void TickAutoDraft()
        {
            if (_askingRetreat || _world == null || BattleWorld.PreviewFill || BattleWorld.GmLook || _world.Victory || _world.Defeat) return;
            if (Time.realtimeSinceStartup < _inputQuietUntil) return;
            if (_screen != Screen.Battle || _teach >= 3) return;
            // 活动关的钱要攒着存进聚宝盆，买不买改装让玩家自己点。
            if (_world.Stage.Event) return;
            float dt = Time.unscaledDeltaTime;
            if (_autoMute > 0f) _autoMute -= dt;
            // 道具从丢出到演出结束，面板盖上去会把效果挡住。回旋镖算到光球落地。
            // 格子满了只剩升星，等玩家自己点。
            if (!_world.CanDraft || _autoMute > 0f || _world.BoardFull || _world.ItemResolving
                || (_hud != null && _hud.ItemShow))
            {
                _autoWait = 0f;
                return;
            }
            // 正按着滑炮台的时候不弹，否则松手那一下会点到牌上。
            if (_dragging || InkPointer.Held) return;
            _autoWait += dt;
            if (_autoWait < AutoDelay) return;
            _autoWait = 0f;
            OpenDraft();
        }

        void OnCodex(CodexKind kind, int index)
        {
            // 活动怪换了皮，长得和墨谱里的不一样，不拿它们开新页。
            if (kind == CodexKind.Enemy && _eventTier >= 0) return;
            if (_world == null || !_meta.CodexLearn(kind, index)) return;
            if (kind == CodexKind.Enemy)
            {
                _codexToasts.Enqueue($"墨谱新页 · {CodexCatalog.Title(kind, index)}");
                return;
            }
            _discoveries.Enqueue(new CodexEntry(kind, index));
        }

        // 新字、新词、隐藏组合第一次打出来时弹卡。只在纯战斗态弹：
        // 抽牌、摆字、确认、撤退询问时都先排着，等回到战斗再弹，一次一张。
        void PumpDiscovery()
        {
            if (_discoveries.Count == 0 || _askingRetreat || _dragging || InkPointer.Held || _teach >= 3) return;
            if (_world.Victory || _world.Defeat) return;
            CodexEntry e = _discoveries.Dequeue();
            bool wasPaused = _world.Paused;
            _world.Paused = true;
            _screen = Screen.Reveal;
            DiscoveryCard.Show(_layer, e.Kind, e.Index, () =>
            {
                if (_world == null || _screen != Screen.Reveal) return;
                _world.Paused = wasPaused;
                _screen = Screen.Battle;
            });
        }

        // 和成词、升星提示共用一条 toast，排队等上一条放完，免得互相顶掉。
        void PumpCodexToast()
        {
            if (_codexToasts.Count == 0 || _world.ToastTime > 0f) return;
            _world.ShowToast(_codexToasts.Dequeue(), 1.8f);
        }

        void BuildBattleHud()
        {
            ClearLayer();
            _hud = BattleHud.Build(_layer, _world, OpenSettings, () =>
            {
                if (_screen != Screen.Battle || BattleWorld.GmLook || !_world.CanDraft || _teach >= 3) return;
                OpenDraft();
            }, () =>
            {
                if (_screen != Screen.Battle || _world == null || _holdForAd) return;
                if (_world.EmitterCount >= _world.EmitterCap) return;
                bool wasPaused = _world.Paused;
                _world.Paused = true;
                _holdForAd = true;
                bool started = AdStub.Reward("emitter", () =>
                {
                    if (_world != null) _world.AddEmitter();
                }, () =>
                {
                    _holdForAd = false;
                    _leftGame = false;
                    if (_world == null || _askingRetreat || _screen != Screen.Battle) return;
                    _world.Paused = wasPaused;
                });
                if (!started)
                {
                    _holdForAd = false;
                    _world.Paused = wasPaused;
                }
            }, PureEndless ? (System.Action)ToggleEndlessSpeed : null, PureEndless && _speed2x);
            _hud.GunSkin = _meta.Skin;
            _hud.Guided = _guide;
        }

        void ToggleEndlessSpeed()
        {
            if (!PureEndless) return;
            AudioBus.Tap();
            _speed2x = !_speed2x;
            if (_hud != null) _hud.SetSpeed2x(_speed2x);
            if (_world != null) _world.ShowToast(_speed2x ? "已开启 ×2 倍速" : "已恢复 ×1 原速", 1.2f);
        }

        static bool EventSystemOverUi()
        {
            if (EventSystem.current == null || !InkPointer.Down && !InkPointer.Held) return false;
            var ped = new PointerEventData(EventSystem.current) { position = InkPointer.ScreenPos };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(ped, hits);
            for (int i = 0; i < hits.Count; i++)
            {
                var g = hits[i].gameObject.GetComponent<Graphic>();
                if (g != null && g.raycastTarget) return true;
                if (hits[i].gameObject.GetComponentInParent<Button>() != null) return true;
            }
            return false;
        }

        void HandleRail()
        {
            if (InkPointer.Down && InRailZone(InkPointer.WorldOnPlane()))
            {
                _dragging = true;
                // 第三步：手指一按上滑轨就算学会，收掉遮罩、世界接着走，跟手的那一下马上看得见。
                if (_teach == 3)
                {
                    _teach = 0;
                    CloseMask();
                    if (_world != null) _world.Paused = false;
                }
                if (_teachAim)
                {
                    _teachAim = false;
                    if (_tip == AimTip) _tip = "";
                }
            }
            if (_dragging && InkPointer.Held)
                _world.SetRailFromWorldX(InkPointer.WorldOnPlane().x, false);
            if (_dragging && InkPointer.Up)
            {
                _world.SetRailFromWorldX(InkPointer.WorldOnPlane().x, true);
                _dragging = false;
            }
            else if (_dragging && !InkPointer.Held)
                _dragging = false;
        }

        static bool InRailZone(Vector3 world)
        {
            return world.y < GameConstants.LeakY - 0.15f;
        }

        void OpenDraft()
        {
            if (!_world.CanDraft) return;
            _draftPaid = _world.DraftCost;
            _world.Gold -= _draftPaid;
            _world.DraftCount++;
            _world.Paused = true;
            if (!_offerKept)
            {
                _rerolled = false;
                RollOffer();
                _offerKept = true;
            }
            _screen = Screen.Draft;
            ShowDraftPanel();
            AudioBus.Draft();
        }

        // 牌池不足三个字时就少发几张。第一关只有「分」一个字，发三张一样的看着像
        // 出了 bug。顺带修掉原来那句 `pool.Count > 3`：池子正好三个时它不去重，
        // 会发出重复项。
        void RollOffer()
        {
            var pool = new List<CardId>(_offerPool ?? _world.Stage.Pool);
            var weight = new List<int>();
            for (int i = 0; i < pool.Count; i++)
                weight.Add(OfferWeight(pool[i]));
            int n = Mathf.Min(3, pool.Count);
            if (_offer == null || _offer.Length != n) _offer = new CardId[n];
            if (_offerDig == null || _offerDig.Length != n) _offerDig = new bool[n];
            for (int i = 0; i < n; i++)
            {
                int pick = WeightedIndex(pool, weight);
                _offer[i] = pool[pick];
                _offerDig[i] = false;
                pool.RemoveAt(pick);
                weight.RemoveAt(pick);
            }
            if (OfferShovel(n))
                _offerDig[Random.Range(0, n)] = true;
        }

        // 每日残局和十一、十二章把三选一里的一张换成铲子。格子挖满了就不再出。
        // 盘上一个格子都没有时这一抽必有，否则大约一半的改装会刷到。
        bool OfferShovel(int slots)
        {
            if (slots <= 0 || _world == null || _world.Stage == null) return false;
            if (!_world.Stage.Daily && !_world.Stage.Dig) return false;
            int open = 0;
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
                if (_world.IsOpen(c, r)) open++;
            int all = GameConstants.Columns * GameConstants.Rows;
            if (open >= all) return false;
            if (open == 0) return true;
            float chance = _world.Stage.Daily ? StageCatalog.DailyShovelChance : StageCatalog.DigShovelChance;
            return Random.value < chance;
        }

        // 后期牌池有二十多个字，均匀抽几乎凑不出同字升星，也很难第一时间摸到本关的新字。
        // 本关新字没上过盘时最重；盘上已有的字次之，方便升星；成词另一半在盘上时也抬高。
        int OfferWeight(CardId id)
        {
            if (_offerPool != null) return OpenWeight(id);
            CardDef def = CardCatalog.Get(id);
            bool onBoard = HasSameOnBoard(id);
            if (!onBoard && IsFresh(id)) return 26;
            if (def.Wake == CardWake.WordPart)
            {
                CardId mate = CardCatalog.Partner(id);
                int w = mate != CardId.None && HasSameOnBoard(mate) ? 22 : onBoard ? 12 : 6;
                // 万箭是满屏清场，和别的词一样好凑就太强了，压到六成左右。
                if (def.Word == WordId.ArrowRain) w = (w * 3 + 2) / 5;
                return w;
            }
            return onBoard ? 16 : 10;
        }

        // 字卡开放后：账号已解锁的字全进池，底子一样重，半边字不打折。
        // 只留局内两档（同字在盘上方便升星、成词另一半在盘上方便凑词），本关新字只在首通前抬。
        // 字卡等级不进权重。最后乘字运。
        int OpenWeight(CardId id)
        {
            CardDef def = CardCatalog.Get(id);
            bool onBoard = HasSameOnBoard(id);
            bool frenzy = _world != null && _world.Stage != null && _world.Stage.Frenzy;
            int w = 10;
            if (_offerFresh && !onBoard && IsFresh(id)) w = 26;
            else if (def.Wake == CardWake.WordPart && HasSameOnBoard(CardCatalog.Partner(id))) w = frenzy ? 32 : 22;
            else if (onBoard) w = frenzy ? 24 : 16;
            return Mathf.Max(1, Mathf.RoundToInt(w * _meta.OfferLuck(id)));
        }

        bool IsFresh(CardId id)
        {
            CardId[] fresh = _world.Stage.Fresh;
            if (fresh == null) return false;
            for (int i = 0; i < fresh.Length; i++)
                if (fresh[i] == id) return true;
            return false;
        }

        static int WeightedIndex(List<CardId> pool, List<int> weight)
        {
            int sum = 0;
            for (int i = 0; i < weight.Count; i++) sum += weight[i];
            int roll = Random.Range(0, Mathf.Max(1, sum));
            for (int i = 0; i < weight.Count; i++)
            {
                roll -= weight[i];
                if (roll < 0) return i;
            }
            return pool.Count - 1;
        }

        void ShowDraftPanel()
        {
            DropOverlay();
            bool shovel = false;
            if (_offerDig != null)
                for (int i = 0; i < _offerDig.Length; i++) shovel |= _offerDig[i];
            string title = shovel ? "铲子可以挖开一格" : _offer != null && _offer.Length <= 1 ? "点下面的字" : "";
            System.Action reroll = () =>
            {
                AdStub.Reward("reroll", () =>
                {
                    _rerolled = true;
                    RollOffer();
                    ShowDraftPanel();
                });
            };
            _overlay = DraftPanel.Show(_layer, title, _offer, _offerDig, _rerolled, PickSlot,
                _guide ? null : reroll, _guide ? null : (System.Action)CloseDraft, _meta);
            int pick = 0;
            if (_teach == 0 && _guide && !_taughtUp && _offer != null)
            {
                pick = -1;
                for (int i = 0; i < _offer.Length && pick < 0; i++)
                {
                    if (_offerDig != null && i < _offerDig.Length && _offerDig[i]) continue;
                    if (HasSameOnBoard(_offer[i])) pick = i;
                }
                if (pick >= 0) _teach = 4;
            }
            if (_teach != 1 && _teach != 4) return;
            var view = _overlay.GetComponent<DraftView>();
            var card = view != null && view.Cards != null && view.Cards.Length > pick && view.Cards[pick] != null
                ? view.Cards[pick].transform as RectTransform : null;
            if (card == null)
            {
                if (_teach == 4) _teach = 0;
                return;
            }
            ShowMask().HoleOn(card, 10f);
            _mask.TapHole();
            _mask.Say(_teach == 1 ? "点这个字，装上炮台" : "又来一个同样的字，点它");
        }

        GuideMask ShowMask()
        {
            if (_mask == null) _mask = GuideMask.Show(_layer);
            return _mask;
        }

        void CloseMask()
        {
            if (_mask != null) _mask.Close();
            _mask = null;
        }

        // 第二步：只露一个能放的空格。
        void TeachPlace()
        {
            for (int r = 0; r < _world.OpenRows; r++)
            for (int c = 0; c < GameConstants.Columns; c++)
            {
                if (!_world.IsOpen(c, r) || _world.PeekPlace(_held, c, r) != BattleWorld.PlaceResult.Placed) continue;
                Vector3 at = FieldLayout.CellPos(c, r);
                var half = new Vector3(GameConstants.CellWidth * 0.5f, GameConstants.CellHeight * 0.5f, 0f);
                ShowMask().HoleWorld(at - half, at + half, 4f);
                _mask.TapHole();
                _mask.Say("点这个格子，把字放下");
                return;
            }
            CloseMask();
        }

        // 第三步：世界停着，只露底部滑轨，手指左右比划。
        void TeachAim()
        {
            float w = FieldLayout.FieldWidth * 0.5f;
            float top = GameConstants.LeakY - 0.15f;
            float bot = GameConstants.EmitterY - 0.9f;
            ShowMask().HoleWorld(new Vector3(-w, bot, 0f), new Vector3(w, top, 0f), 0f);
            Vector2 a = BattleHud.WorldToCanvas(_layer, new Vector3(-w * 0.6f, GameConstants.EmitterY, 0f));
            Vector2 b = BattleHud.WorldToCanvas(_layer, new Vector3(w * 0.6f, GameConstants.EmitterY, 0f));
            _mask.Swipe(a, b);
            _mask.Say("按住这里左右滑，炮跟着走，对准敌人");
        }

        // 原生页盖上来时，三选一或已经点中的牌不能留在半空。否则松手会落在牌上，
        // 战斗停在放牌，炮台拖不动，看起来像整局卡住。
        void AbortUnfinishedDraft()
        {
            if (_guide || _world == null) return;
            if (_screen == Screen.Draft)
            {
                CloseDraft();
                return;
            }
            if (_screen != Screen.Place && _screen != Screen.Confirm) return;
            _world.Gold += _draftPaid;
            _world.DraftCount = Mathf.Max(0, _world.DraftCount - 1);
            _digging = false;
            _held = CardId.None;
            _autoMute = AutoMuteAfterClose;
            _autoWait = 0f;
            CloseMask();
            ResumeBattle();
        }

        void CloseDraft()
        {
            if (_world == null || _screen != Screen.Draft) return;
            _world.Gold += _draftPaid;
            _world.DraftCount = Mathf.Max(0, _world.DraftCount - 1);
            _autoMute = AutoMuteAfterClose;
            _tip = "";
            ResumeBattle();
            AudioBus.Back();
        }

        void PickSlot(int slot)
        {
            bool dig = _offerDig != null && slot >= 0 && slot < _offerDig.Length && _offerDig[slot];
            if (!dig && OpenCellCount() == 0)
            {
                _world.ShowToast("先用铲子挖开一格");
                return;
            }
            if (dig)
            {
                _offerKept = false;
                _digging = true;
                _held = CardId.None;
                _tip = "点没开的格子挖开。";
                _screen = Screen.Place;
                DropOverlay();
                return;
            }
            if (_offer == null || slot < 0 || slot >= _offer.Length) return;
            Pick(_offer[slot]);
        }

        int OpenCellCount()
        {
            int n = 0;
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
                if (_world.IsOpen(c, r)) n++;
            return n;
        }

        void Pick(CardId id)
        {
            _offerKept = false;
            _digging = false;
            _held = id;
            if (_world.Stage.TeachStar && !_taughtStar && HasSameOnBoard(id))
            {
                _taughtStar = true;
                _tip = "点空格铺开，或点已有同牌升到 2 星。";
            }
            else _tip = "点一个格子放下。";
            _screen = Screen.Place;
            DropOverlay();
            if (_teach == 1)
            {
                _teach = 2;
                _tip = "";
                TeachPlace();
            }
            else if (_teach == 4)
            {
                _teach = 5;
                _tip = "";
                TeachUp();
            }
        }

        // 升星：只露盘上那个同字的格子。
        void TeachUp()
        {
            for (int r = 0; r < _world.OpenRows; r++)
            for (int c = 0; c < GameConstants.Columns; c++)
            {
                if (!_world.IsOpen(c, r) || _world.PeekPlace(_held, c, r) != BattleWorld.PlaceResult.Upgraded) continue;
                Vector3 at = FieldLayout.CellPos(c, r);
                var half = new Vector3(GameConstants.CellWidth * 0.5f, GameConstants.CellHeight * 0.5f, 0f);
                ShowMask().HoleWorld(at - half, at + half, 4f);
                _mask.TapHole();
                _mask.Say("放到已有的同字上，升到 2 星，效果更好");
                return;
            }
            _teach = 0;
            _taughtUp = true;
            CloseMask();
        }

        bool HasSameOnBoard(CardId id)
        {
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < _world.OpenRows; r++)
                if (_world.Grid[c, r] == id) return true;
            return false;
        }

        void HandlePlaceClick()
        {
            if (!InkPointer.Down || Camera.main == null) return;
            Vector3 w = InkPointer.WorldOnPlane();
            if (_digging)
            {
                if (!FieldLayout.TryCellAt(w, GameConstants.Rows, out int digCol, out int digRow)) return;
                if (_world.IsOpen(digCol, digRow))
                {
                    _world.ShowToast("这格已经开了");
                    return;
                }
                if (!_world.Dig(digCol, digRow)) return;
                _digging = false;
                AfterPlace();
                return;
            }
            if (!FieldLayout.TryCellAt(w, _world.OpenRows, out int col, out int row)) return;
            var result = _world.PeekPlace(_held, col, row);
            // 同一排里没开的格子也点得到（TryCellAt 只按行卡范围），得在这儿拦下来，
            // 否则会悄悄放进一个画成灰底的格子里。
            if (result == BattleWorld.PlaceResult.LockedRow)
            {
                _world.DenyCell(col, row);
                _world.ShowToast(_world.HasCrystal(col, row) ? "先用炮弹射碎墨晶！" : "这格还没开");
                return;
            }
            if (result == BattleWorld.PlaceResult.RejectedMaxStar)
            {
                _world.DenyCell(col, row);
                _world.ShowToast(_world.Terrain[col, row] == CellTerrain.Stele ? "古碑铭文不可替换" : "已满星");
                return;
            }
            if (result == BattleWorld.PlaceResult.NeedConfirm)
            {
                _screen = Screen.Confirm;
                ShowConfirm(col, row);
                return;
            }
            CommitPlace(col, row, false);
        }

        void CommitPlace(int col, int row, bool overwrite)
        {
            _world.Place(_held, col, row, overwrite);
            if (!BattleWorld.PreviewFill) _meta.NoteTrialUse(_held, _world.FormedWord);
            AfterPlace();
        }

        void ShowConfirm(int col, int row)
        {
            DropOverlay();
            _overlay = ConfirmPanel.Show(_layer, () =>
            {
                CommitPlace(col, row, true);
            }, () =>
            {
                _screen = Screen.Place;
                DropOverlay();
            });
        }

        void PaintPlaceHighlights()
        {
            if (_digging)
            {
                _view.ShowClosedCells(_world);
                return;
            }
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
            {
                if (!_world.IsOpen(c, r)) continue;
                var p = _world.PeekPlace(_held, c, r);
                if (p == BattleWorld.PlaceResult.RejectedMaxStar) continue;
                bool drop = p == BattleWorld.PlaceResult.Placed || p == BattleWorld.PlaceResult.Upgraded;
                _view.HighlightCell(c, r, drop);
            }
        }

        void AfterPlace()
        {
            _digging = false;
            _tip = _teachAim ? AimTip : "";
            ResumeBattle();
            if (_teach == 2)
            {
                _teach = 3;
                _world.Paused = true;
                TeachAim();
            }
            else if (_teach == 5)
            {
                _teach = 0;
                _taughtUp = true;
                CloseMask();
            }
        }

        void ResumeBattle()
        {
            DropOverlay();
            _world.Paused = false;
            _screen = Screen.Battle;
        }

        // 结算只算一次。翻倍广告只让面板把墨数再滚一遍，不要再回 Finish，
        // 否则 ApplyResult 会把这一局拾到的墨再入一次账。
        // 输了先给续命页；没得续、不续、续了又死，才放失败动画和失败页。
        void Finish(bool win)
        {
            if (BattleWorld.GmLook)
            {
                BattleWorld.GmLook = false;
                BattleWorld.GmLookKind = -1;
                ShowHome();
                return;
            }
            Time.timeScale = 1f;
            if (DouyinBridge.IsDouyin)
            {
                if (win) DouyinBridge.RecordClip(2, 3);
                DouyinBridge.StopRecord();
            }
            _screen = Screen.Result;
            _world.Paused = true;
            _inkDoubled = false;
            if (_frenzy)
            {
                if (!win && _world.RevivesUsed < GameConstants.EndlessRevives) ShowRevive();
                else SettleFrenzy(win);
                return;
            }
            if (_eventTier >= 0)
            {
                FinishEvent(win);
                return;
            }
            if (_endless)
            {
                if (!win && _world.RevivesUsed < GameConstants.EndlessRevives) ShowRevive();
                else SettleEndless(win);
                return;
            }
            if (win)
            {
                AudioBus.Win();
                Analytics.LevelClear(_world.StarsEarned);
                _result = _meta.ApplyResult(_pickStage, _world.Ink, _world.StarsEarned,
                    _world.BaseHp, _world.MaxBaseHp, _world.RevivesUsed > 0, _hard);
                Tally(true);
                RankService.Submit(_meta);
                ShowVictory(_pickStage, _result);
            }
            else if (_guide)
            {
                // 新手关输了不给续命也不给回首页，提示一句就原地免费重来。
                CloseMask();
                _world.ShowToast("差一点！再来一次", 1.6f);
                UiAnim.On(_layer).At(1.6f, () =>
                {
                    if (_screen == Screen.Result && _guide) StartStage(0);
                });
            }
            else if (_world.RevivesUsed < GameConstants.MaxRevives) ShowRevive();
            else ShowDefeat(_pickStage, _world.Progress);
        }

        void ShowVictory(int stage, ResultInfo info, bool preview = false)
        {
            DropOverlay();
            CloseMask();
            bool guide = _guide && !preview;
            int next = stage + 1;
            bool hard = info.Hard && !preview;
            bool hasNext = next < GameConstants.StageCount
                && (preview || (hard ? _meta.HardUnlocked(next) : _meta.Unlocked(next)));
            // 一个广告同时管墨翻倍和当场开这关的宝箱。位满了也能开，开了就不占格子。
            bool canInk = info.Ink > 0;
            bool canChest = !preview && info.Chest >= 0 && _meta.HasPendingChest;
            VictoryPanel panel = null;
            panel = VictoryPanel.Show(_layer, new VictoryArgs
            {
                Stage = stage,
                Info = info,
                NextCost = hasNext ? _meta.StageCost(next) : -1,
                NextAffordable = hasNext && (preview || _meta.CanEnter(next)),
                Next = preview ? (System.Action)ShowHome : hard ? () => StartHard(next) : () => StartStage(next),
                DoubleInk = !canInk && !canChest ? (System.Action)null : () =>
                {
                    if (_inkDoubled) return;
                    AdStub.Reward("double", () =>
                    {
                        if (_inkDoubled) return;
                        _inkDoubled = true;
                        if (canInk && !preview)
                        {
                            _meta.AddInk(info.Ink);
                        }
                        ChestLoot loot = canChest ? _meta.OpenPending() : null;
                        if (loot == null)
                        {
                            if (panel != null) panel.Doubled(false);
                            return;
                        }
                        // 先开箱，收下之后再回结算页滚翻倍的墨，两段演出不抢画面。
                        ChestOpenView.Show(_layer, _meta, loot, () => { if (panel != null) panel.Doubled(true); });
                    });
                },
                DoubleText = canInk && canChest ? "墨翻倍 + 开宝箱" : canInk ? "墨翻倍" : "立即开宝箱",
                Home = ShowHome,
                ShareVideo = (!DouyinBridge.IsDouyin || preview) ? (System.Action)null : () =>
                {
                    AudioBus.Tap();
                    string title = $"墨字防线第{stage + 1}关通关！汉字组合太解压了";
                    DouyinBridge.ShareRecordedVideo(title, "墨字防线,汉字塔防,抖音小游戏", (ok, msg) =>
                    {
                        if (!ok)
                        {
                            if (msg == "short_video") InkToast.Show(_layer, "录屏不足 3 秒，暂无法发抖音");
                            return;
                        }
                        if (_meta != null && _meta.ClaimDyVideoShare())
                        {
                            InkToast.Show(_layer, $"拍抖音成功！获 灵墨×{MetaProgress.DyVideoInk}、钻石×{MetaProgress.DyVideoDiamond}");
                        }
                        else
                        {
                            InkToast.Show(_layer, "分享成功！");
                        }
                    });
                },
                ShareVideoLabel = (_meta != null && !_meta.DyVideoSharedToday) ? "拍抖音有礼" : "拍抖音",
                OpenStarChest = preview || !info.HasStarChest ? null : () =>
                {
                    ChestLoot loot = info.Hard
                        ? _meta.ClaimHardChest(info.StarChest)
                        : _meta.ClaimStarChest(info.StarChest);
                    if (loot == null) return;
                    ChestOpenView.Show(_layer, _meta, loot, null);
                },
                Forge = () => ShowHome(HomeScreen.TabForge),
                Skin = skin =>
                {
                    ShowHome(HomeScreen.TabForge);
                    _home?.FocusSkin(skin);
                },
                Guide = guide,
                OnCard = go =>
                {
                    if (go == null)
                    {
                        ShowHome(HomeScreen.TabForge);
                        return;
                    }
                    ShowMask().HoleOn(go, 12f);
                    _mask.TapHole();
                    _mask.Say("解锁了新词条，去炮台升级");
                }
            });
            _overlay = panel.Root;
            // 新手：结算演出照放，但下一关、回首页、翻倍都先挡住，只等词条卡上的「去炮台」。
            if (guide) ShowMask().Block(false);
        }

        void ShowRevive()
        {
            DropOverlay();
            int left = ((_endless || _frenzy) ? GameConstants.EndlessRevives : GameConstants.MaxRevives) - _world.RevivesUsed;
            bool gun = _world.EmitterCount < _world.EmitterCap;
            bool share = _meta.ShareReviveReady;
            float progress = _frenzy ? Mathf.Clamp01(_world.BattleTime / GameConstants.FrenzySeconds)
                : _endless ? _world.WavesCleared / (float)_world.Stage.Waves.Length : _world.Progress;
            string done = _frenzy ? "已击破 " + _world.Kills + " 只"
                : _endless ? "已撑过 " + _world.WavesCleared + " 波" : null;
            _overlay = RevivePanel.Show(_layer, progress, left, gun, share, () =>
            {
                if (share) ShareRevive();
                else AdStub.Reward("revive", () =>
                {
                    if (_world == null || !_world.TryRevive()) return;
                    DropOverlay();
                    _screen = Screen.Battle;
                });
            }, () =>
            {
                _holdForShare = false;
                WxBridge.CancelShareReturn();
                ShowLoss();
            }, done).Root;
        }

        void ShareRevive()
        {
            _holdForShare = true;
            _leftGame = false;
            WxBridge.ShareForReward(() =>
            {
                _holdForShare = false;
                _leftGame = false;
                if (_world == null || !_meta.ShareReviveReady || !_world.TryRevive()) return;
                _meta.TakeShareRevive();
                DropOverlay();
                _screen = Screen.Battle;
            }, () =>
            {
                _holdForShare = false;
                _leftGame = false;
                if (_layer != null) InkToast.Show(_layer, "转发后才能复活");
            });
        }

        void ShowLoss()
        {
            if (_frenzy)
            {
                SettleFrenzy(false);
                return;
            }
            if (_endless)
            {
                SettleEndless(false);
                return;
            }
            if (_eventTier >= 0)
            {
                int purse = _world != null ? Mathf.Max(0, _world.Gold) : 0;
                int pct = _world == null ? 0 : Mathf.Clamp(Mathf.RoundToInt(_world.Progress * 100f), 0, 99);
                Analytics.LevelFail("hp_zero", pct);
                ShowEventResult(false, 0, "", purse);
            }
            else ShowDefeat(_pickStage, _world != null ? _world.Progress : 0f);
        }

        // 活动关不进主线结算：不记星、不发墨、不上排行。赢了把钱袋余额存进聚宝盆。
        void FinishEvent(bool win)
        {
            if (!win)
            {
                if (_world.RevivesUsed < GameConstants.MaxRevives) ShowRevive();
                else ShowLoss();
                return;
            }
            AudioBus.Win();
            Analytics.LevelClear(_world.StarsEarned);
            bool fresh = _meta.MarkEventTier(_eventTier);
            string unlocked = fresh && _eventTier + 1 < EventCatalog.TierCount
                ? EventCatalog.Tier(_eventTier + 1).Name + "开了"
                : "";
            int banked = _meta.EventDone ? 0 : Mathf.Max(0, _world.Gold);
            _meta.BankEvent(banked);
            ShowEventResult(true, banked, unlocked);
        }

        // 局后记功课。读的是 BattleWorld 自己数的计数，赢输撤退都记，同一局只记一次。
        void Tally(bool win)
        {
            if (_tallied || _world == null || BattleWorld.PreviewFill || BattleWorld.GmLook) return;
            _tallied = true;
            StageDef s = _world.Stage;
            _meta.NoteBattle(new BattleTally
            {
                Win = win,
                Main = !s.Endless && !s.Event && !s.Frenzy && !s.Hard,
                Hard = s.Hard,
                Daily = s.Daily,
                Endless = s.Endless && !s.Daily && !s.Frenzy,
                Waves = _world.WavesCleared,
                Kills = _world.Kills,
                KillsWith = _world.KillsWith,
                Words = _world.WordsLit,
                Pairs = _world.PairsLit,
                TopStars = _world.TopStars,
                Items = _world.ItemsUsed,
                Combo = _world.BestCombo,
            });
        }

        void SettleFrenzy(bool win = true)
        {
            Time.timeScale = 1f;
            if (DouyinBridge.IsDouyin)
            {
                if (win) DouyinBridge.RecordClip(2, 3);
                DouyinBridge.StopRecord();
            }
            _screen = Screen.Result;
            if (_world != null) _world.Paused = true;
            DropOverlay();
            if (win) AudioBus.Win();
            int kills = _world != null ? _world.Kills : 0;
            int earnedFoil = _world != null ? _world.FrenzyTotalFoil : 0;
            if (win) Analytics.LevelClear(3);
            else Analytics.LevelFail("hp_zero", Mathf.Clamp(Mathf.RoundToInt((_world != null ? _world.BattleTime : 0f) / GameConstants.FrenzySeconds * 100f), 0, 99));
            FrenzyGrant g = _meta.ApplyFrenzy(kills, earnedFoil);
            Tally(win);
            _inkDoubled = false;
            FrenzyResultPanel panel = null;
            panel = FrenzyResultPanel.Show(_layer, _meta, new FrenzyResultArgs
            {
                Win = win,
                Grant = g,
                Double = g.Ink <= 0 && g.Foil <= 0 ? (System.Action)null : () =>
                {
                    if (_inkDoubled) return;
                    AdStub.Reward("frenzy_double", () =>
                    {
                        if (_inkDoubled) return;
                        _inkDoubled = true;
                        _meta.DoubleFrenzyReward(g.Foil, g.Ink);
                        if (panel != null) panel.Doubled();
                    });
                },
                Again = () =>
                {
                    if (_meta.FrenzyPlaysLeft <= 0 || !_meta.FrenzyOpen)
                    {
                        AudioBus.Deny();
                        if (_layer != null) InkToast.Show(_layer, "今日狂潮次数已用完，明天再来爽刷");
                        return;
                    }
                    StartFrenzy();
                },
                Home = () => ShowHome(HomeScreen.TabDungeon)
            });
            _overlay = panel.Root;
        }

        void ShowEventResult(bool win, int banked, string unlocked, int purse = 0)
        {
            DropOverlay();
            Tally(win);
            int tier = _eventTier;
            int salvage = !win && !_meta.EventDone ? EventCatalog.Salvage(purse) : 0;
            bool salvaged = false;
            EventResultPanel panel = null;
            panel = EventResultPanel.Show(_layer, _meta, new EventResultArgs
            {
                Win = win,
                Done = _meta.EventDone,
                Banked = banked,
                Purse = purse,
                SalvageGold = salvage,
                Unlocked = unlocked,
                Interest = _world != null ? _world.Interest : 0,
                CanDouble = _meta.CanDoubleEvent,
                Double = () =>
                {
                    if (_inkDoubled) return;
                    AdStub.Reward("event_double", () =>
                    {
                        if (_inkDoubled || !_meta.DoubleEvent(banked)) return;
                        _inkDoubled = true;
                        if (panel != null) panel.Doubled();
                    });
                },
                Salvage = salvage <= 0 ? null : () =>
                {
                    AdStub.Reward("event_salvage", () =>
                    {
                        if (salvaged) return;
                        salvaged = true;
                        _meta.BankEvent(salvage);
                        if (panel != null) panel.Salvaged();
                    });
                },
                Again = () =>
                {
                    if (_meta.EventPlaysLeft <= 0 || !_meta.EventOpen)
                    {
                        AudioBus.Deny();
                        return;
                    }
                    StartEvent(tier);
                },
                Back = () =>
                {
                    ShowHome();
                    _home?.OpenEvent();
                }
            });
            _overlay = panel.Root;
        }

        // 无尽结算只算一次：阵亡（续过命或不续）、撤退、打完全部波次都走这里。
        void SettleEndless(bool win)
        {
            Time.timeScale = 1f;
            if (DouyinBridge.IsDouyin)
            {
                if (win) DouyinBridge.RecordClip(2, 3);
                DouyinBridge.StopRecord();
            }
            _screen = Screen.Result;
            if (_world != null) _world.Paused = true;
            DropOverlay();
            int waves = _world != null ? _world.WavesCleared : 0;
            if (win)
            {
                AudioBus.Win();
                Analytics.LevelClear(_world.StarsEarned);
            }
            int total = _world != null ? _world.Stage.Waves.Length : StageCatalog.EndlessWaves;
            if (!win) Analytics.LevelFail("hp_zero", Mathf.Clamp(waves * 100 / Mathf.Max(1, total), 0, 99));
            bool daily = _daily;
            int collected = _world != null ? _world.Ink : 0;
            EndlessResult r = daily ? _meta.ApplyDaily(waves, collected) : _meta.ApplyEndless(waves, collected);
            Tally(win);
            RankService.Submit(_meta);
            _inkDoubled = false;
            EndlessResultPanel panel = null;
            panel = EndlessResultPanel.Show(_layer, _meta, new EndlessResultArgs
            {
                Win = win,
                Daily = daily,
                Total = total,
                Result = r,
                Double = r.Ink <= 0 ? (System.Action)null : () =>
                {
                    if (_inkDoubled) return;
                    AdStub.Reward(daily ? "daily_double" : "endless_double", () =>
                    {
                        if (_inkDoubled) return;
                        _inkDoubled = true;
                        _meta.AddInk(r.Ink);
                        if (panel != null) panel.Doubled();
                    });
                },
                Again = () =>
                {
                    if (daily)
                    {
                        if (_meta.DailyPlaysLeft <= 0 || !_meta.DailyOpen)
                        {
                            AudioBus.Deny();
                            if (_layer != null) InkToast.Show(_layer, "今天的残局次数用完了，明天换一局");
                            return;
                        }
                        StartDaily();
                        return;
                    }
                    if (_meta.EndlessPlaysLeft <= 0 || !_meta.EndlessOpen)
                    {
                        AudioBus.Deny();
                        if (_layer != null) InkToast.Show(_layer, "今天的无尽次数用完了，明天再来");
                        return;
                    }
                    StartEndless();
                },
                Rank = daily ? null : () =>
                {
                    ShowHome(HomeScreen.TabDungeon);
                    if (_screen == Screen.Lobby && _layer != null)
                        RankPanel.Show(_layer, _meta, RankService.BoardWeekly);
                },
                Home = () => ShowHome(HomeScreen.TabDungeon)
            });
            _overlay = panel.Root;
        }

        void ShowDefeat(int stage, float progress, bool preview = false)
        {
            if (!preview)
            {
                Analytics.LevelFail("hp_zero", Mathf.Clamp(Mathf.RoundToInt(progress * 100f), 0, 99));
                Tally(false);
            }
            DropOverlay();
            bool hard = _hard && !preview;
            _overlay = DefeatPanel.Show(_layer, new DefeatArgs
            {
                Stage = stage,
                Hard = hard,
                Progress = progress,
                RetryCost = _meta.StageCost(stage),
                CanRetry = preview || _meta.CanEnter(stage),
                Advice = DefeatAdvice.Build(_meta),
                Retry = preview ? (System.Action)ShowHome : hard ? () => StartHard(stage) : () => StartStage(stage),
                Improve = ShowHome,
                Home = ShowHome
            }).Root;
        }

        // GM 里预览三张结算页，不碰存档。
        void GmPreview(int kind)
        {
            if (_screen != Screen.Lobby) return;
            int stage = Mathf.Clamp(_meta.ClearedCount(), 0, GameConstants.StageCount - 2);
            _inkDoubled = false;
            if (kind == 0)
            {
                ShowVictory(stage, new ResultInfo
                {
                    Ink = 86, DailyDouble = true, Diamonds = 5,
                    Chest = (int)ChestTier.Gold, ChestFull = true, ChestInk = 50, Stars = 3, NewBest = true, FirstClear = true,
                    HpLeft = 3, HpMax = 3,
                    NewSkins = new[] { SkinCatalog.Flame, SkinCatalog.Lucky },
                    NewLines = new[] { (int)ForgeLine.BaseHp }
                }, true);
            }
            else if (kind == 1)
            {
                DropOverlay();
                _overlay = RevivePanel.Show(_layer, 0.83f, GameConstants.MaxRevives, true,
                    _meta.ShareReviveReady, DropOverlay, () => ShowDefeat(stage, 0.83f, true)).Root;
            }
            else ShowDefeat(stage, 0.64f, true);
        }

        void DropOverlay()
        {
            if (_overlay != null) Destroy(_overlay.gameObject);
            _overlay = null;
        }

        void ClearLayer()
        {
            DropOverlay();
            for (int i = _layer.childCount - 1; i >= 0; i--)
                Destroy(_layer.GetChild(i).gameObject);
            _hud = null;
            _mask = null;
        }

        void TryCapturePreview()
        {
            int page = _world.PreviewPage;
            if (_world.PreviewAge < 2.2f) return;
            if (page == _shotPage) return;
            if (page < 0 || page >= _shotGot.Length) return;
            _shotPage = page;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../game_assets/black-rosa/美术/runtime/vfx/preview"));
            Directory.CreateDirectory(dir);
            DumpGame(Path.Combine(dir, "page_" + page + ".png"));
            _shotGot[page] = true;
            bool all = true;
            for (int i = 0; i < _shotGot.Length; i++)
                if (!_shotGot[i]) all = false;
            if (all)
                File.WriteAllText(Path.Combine(Application.dataPath, "../Library/ink_shot_preview.done"), "ok");
        }

        static void DumpGame(string path)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            const int w = 720;
            const int h = 1280;
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 24);
            RenderTexture prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply(false, false);
            cam.targetTexture = prev;
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
