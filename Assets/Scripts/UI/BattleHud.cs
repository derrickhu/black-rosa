using UnityEngine;
using UnityEngine.UI;

namespace InkLine
{
    public sealed class BattleHud
    {
        // 一个道具键就是道具本身：冷却中整只发灰发淡，亮色从底下往上灌满；
        // 灌满了背后起一圈品质色的光，等时机自己丢出去。
        public sealed class ItemKey
        {
            public RectTransform Root;
            public RectTransform Visual;
            public Image Glow;
            public Image Ring;
            public Image Dim;
            public RectTransform Fill;
            public Image Art;
            public int Slot;
            public int Shown = -1;
            public float Cast;
            public float SeenFlash;
        }

        public readonly Text Gold;
        public readonly RectTransform GoldChip;
        public readonly Image[] Hearts;
        public readonly Text Wave;
        public readonly Text Mire;
        public readonly Text Toast;
        public readonly Text Ink;
        public readonly RectTransform InkChip;
        public readonly Button Draft;
        public readonly Button Settings;
        public readonly Text DraftLabel;
        public readonly ItemKey[] Keys;
        readonly RectTransform _layer;
        readonly RectTransform _heartsWrap;
        readonly RectTransform _wavePlate;
        RectTransform _adGun;
        RectTransform _gmClear;
        Button _speedBtn;
        bool _speed2x;

        BattleHud(RectTransform layer, Text gold, RectTransform goldChip, Image[] hearts,
            RectTransform heartsWrap, RectTransform wavePlate, Text wave, Text mire, Text toast, Text ink, RectTransform inkChip,
            Button draft, Button retreat, Text draftLabel, ItemKey[] keys)
        {
            _layer = layer;
            _wavePlate = wavePlate;
            Gold = gold;
            GoldChip = goldChip;
            Hearts = hearts;
            _heartsWrap = heartsWrap;
            Wave = wave;
            Mire = mire;
            Toast = toast;
            Ink = ink;
            InkChip = inkChip;
            Draft = draft;
            Settings = retreat;
            DraftLabel = draftLabel;
            Keys = keys;
        }

        public static BattleHud Build(RectTransform layer, BattleWorld world,
            System.Action retreat, System.Action draft, System.Action addEmitter,
            System.Action toggleSpeed = null, bool speed2x = false)
        {
            // ScreenFit 在没有刘海时也保底 36，那是给首页顶栏的呼吸。
            // 战斗页贴着安全区上沿排，不再往下加一截，免得读数掉进走怪区。
            float pad = ScreenFit.TopPad;
            float top = pad <= 36.1f ? 10f : pad;

            // 金币、墨、波次都不铺白底，图标加描边字直接写在地图上。
            var gold = Readout(layer, "gold", InkSprites.Ui("gold"), "0", false, Pin.TopLeft, out RectTransform goldChip);
            var ink = Readout(layer, "ink", InkSprites.Ui("ink"), "0", true, Pin.TopRight, out RectTransform inkChip);
            var wave = ReadoutText(layer, "wave", "", 36, new Vector2(220f, Gear), Pin.Top);
            // 无尽魔气减伤，夹在波次和金币之间。平时藏着，有数值才亮。
            var mire = ReadoutText(layer, "mire", "", 30, new Vector2(280f, ReadH), Pin.Top);
            mire.color = InkTheme.Hex("FF7AD9");
            var mireEdge = mire.GetComponent<Outline>();
            if (mireEdge != null)
            {
                mireEdge.effectColor = new Color(0.28f, 0.04f, 0.16f, 0.95f);
                mireEdge.effectDistance = new Vector2(2f, -2f);
            }
            mire.gameObject.SetActive(false);

            // 波次下面不放提示。这条留着是为了不改预制和刷新入口，字永远是空的。
            var toast = UiKit.Label(layer, "toast", "", 24, new Vector2(0, top + 62f), new Vector2(640, 44),
                TextAnchor.MiddleCenter, Pin.Top);
            toast.fontSize = 24;
            toast.color = InkTheme.TextDark;
            toast.gameObject.SetActive(false);

            // 左上角是设置。底栏左边是看广告加炮，右边是改装，都用尖角主按钮，技能在格子右侧。
            var draftBtn = ModalKit.HexBtn(layer, "wide_yellow", 0f, 0f, "改装", draft, out var draftLabel);
            draftBtn.name = "draft";
            var settingsBtn = GearButton(layer, retreat);

            var keys = new ItemKey[GameConstants.ItemSlots];
            for (int i = 0; i < keys.Length; i++)
                keys[i] = MakeKey(layer, i, Vector2.zero);

            int maxHp = world != null ? world.MaxBaseHp : GameConstants.BaseHp;
            var hearts = UiKit.Hearts(layer, Vector2.zero, 36f, maxHp, Pin.Center);
            var heartsWrap = hearts.Length > 0 ? hearts[0].transform.parent as RectTransform : null;

            var hud = new BattleHud(layer, gold, goldChip, hearts, heartsWrap, wave.rectTransform, wave, mire, toast,
                ink, inkChip, draftBtn, settingsBtn, draftLabel, keys);
            hud._fx = ItemFx.Build(layer);
            hud._world = world;
            for (int i = 0; i < keys.Length; i++)
            {
                ItemKey k = keys[i];
                var hit = k.Root.GetComponent<Image>();
                hit.raycastTarget = true;
                var btn = k.Root.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = hit;
                btn.onClick.AddListener(() => hud.ToggleTip(k));
            }
            hud.BuildAdGun(addEmitter);
            if (toggleSpeed != null && world != null && world.Stage != null
                && world.Stage.Endless && !world.Stage.Daily && !world.Stage.Frenzy)
            {
                hud.BuildSpeedBtn(toggleSpeed, speed2x);
            }
            if (WxBridge.IsSimulator && world != null && world.Stage != null && world.Stage.Daily)
                hud._gmClear = GmClearButton(layer, () => world.GmClear());
            hud.Layout();
            return hud;
        }

        // 只在模拟器的每日残局出现。贴在设置齿轮右边，不挡波次。
        static RectTransform GmClearButton(RectTransform layer, System.Action clear)
        {
            var hold = UiKit.Panel(layer, "gmclear", Vector2.zero, new Vector2(112f, 44f), Color.clear, Pin.TopLeft);
            hold.GetComponent<Image>().raycastTarget = false;
            var btn = UiKit.Btn(hold, "b", "通关", Vector2.zero, new Vector2(112f, 44f), clear, false);
            var label = btn.GetComponentInChildren<Text>();
            if (label != null) label.fontSize = 22;
            return hold;
        }

        static ItemKey MakeKey(RectTransform layer, int slot, Vector2 pos)
        {
            var root = UiKit.Panel(layer, "key" + slot, pos, new Vector2(KeyW, KeyH), Color.clear, Pin.BottomRight);
            root.GetComponent<Image>().raycastTarget = false;
            var visual = UiKit.Panel(root, "v", Vector2.zero, new Vector2(KeyW, KeyH), Color.clear);
            visual.GetComponent<Image>().raycastTarget = false;
            // 浅灰透明垫在图标下，收在图标自己的尺寸里，不往格子上摊。
            var shade = UiKit.Panel(visual, "shade", Vector2.zero, new Vector2(KeyW, KeyH),
                new Color(0.55f, 0.52f, 0.48f, 0.42f));
            var shadeImg = shade.GetComponent<Image>();
            shadeImg.sprite = UiSprites.Fill(16);
            shadeImg.type = Image.Type.Sliced;
            shadeImg.raycastTarget = false;
            var glow = UiKit.Icon(visual, InkFx.SoftDisc(), Vector2.zero, KeyW * 1.2f);
            var ring = UiKit.Icon(visual, InkFx.SoftRing(), Vector2.zero, KeyW);
            ring.enabled = false;
            var dim = UiKit.Icon(visual, null, Vector2.zero, KeyW);

            // 裁切框钉在图标下沿，高度跟着冷却走。框里的彩色图标是满尺寸、底对齐，
            // 所以露出来的永远是图标的下半截，往上长。
            var fillGo = new GameObject("fill", typeof(RectTransform), typeof(RectMask2D));
            fillGo.transform.SetParent(visual, false);
            var fill = fillGo.GetComponent<RectTransform>();
            fill.anchorMin = fill.anchorMax = new Vector2(0.5f, 0f);
            fill.pivot = new Vector2(0.5f, 0f);
            fill.anchoredPosition = Vector2.zero;
            fill.sizeDelta = new Vector2(KeyW, 0f);
            var art = UiKit.Icon(fill, null, Vector2.zero, KeyW);
            var artRt = art.rectTransform;
            artRt.anchorMin = artRt.anchorMax = new Vector2(0.5f, 0f);
            artRt.pivot = new Vector2(0.5f, 0f);
            artRt.anchoredPosition = Vector2.zero;
            artRt.sizeDelta = new Vector2(KeyW, KeyH);
            return new ItemKey
            {
                Root = root, Visual = visual, Glow = glow, Ring = ring, Dim = dim, Fill = fill, Art = art, Slot = slot
            };
        }

        // 地图上的读数：浅灰透明底，白字加深色描边，图标贴在字的一侧。
        static Text Readout(RectTransform layer, string name, Sprite icon, string value, bool iconOnRight, Pin pin,
            out RectTransform chip)
        {
            var root = UiKit.Panel(layer, name, Vector2.zero, new Vector2(ReadW, ReadH),
                new Color(0.78f, 0.75f, 0.70f, 0.40f), pin);
            var plate = root.GetComponent<Image>();
            plate.sprite = UiSprites.Fill(Mathf.RoundToInt(ReadH * 0.5f));
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;
            chip = root;
            float ix = iconOnRight ? ReadW * 0.5f - 8f - ReadIcon * 0.5f : -(ReadW * 0.5f - 8f - ReadIcon * 0.5f);
            float textW = ReadW - ReadIcon - 20f;
            float tx = iconOnRight ? -(ReadIcon * 0.5f + 6f) : ReadIcon * 0.5f + 6f;
            if (icon != null) UiKit.Icon(root, icon, new Vector2(ix, 0f), ReadIcon);
            var anchor = iconOnRight ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            return ReadoutText(root, "v", value, 34, new Vector2(tx, 0f), new Vector2(textW, ReadH), anchor, Pin.Center);
        }

        static Text ReadoutText(RectTransform parent, string name, string value, int size, Vector2 box, Pin pin)
        {
            return ReadoutText(parent, name, value, size, Vector2.zero, box, TextAnchor.MiddleCenter, pin);
        }

        static Text ReadoutText(Transform parent, string name, string value, int size, Vector2 pos, Vector2 box,
            TextAnchor anchor, Pin pin)
        {
            var t = UiKit.Label(parent, name, value, size, pos, box, anchor, pin);
            t.fontSize = size;
            t.color = InkTheme.CardFace;
            UiKit.Bold(t);
            var outline = t.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.10f, 0.07f, 0.05f, 0.92f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        static Button GearButton(RectTransform layer, System.Action open)
        {
            var go = new GameObject("settings", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(layer, false);
            var img = go.GetComponent<Image>();
            img.sprite = InkSprites.Ui("settings");
            img.preserveAspect = true;
            img.raycastTarget = true;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => open());
            return btn;
        }

        const float RowH = 80f;
        const float KeyW = 64f;
        const float KeyH = 64f;
        const float KeySide = 6f;
        const float KeyGap = 8f;
        const float Gear = 76f;
        const float ReadW = 148f;
        const float ReadH = 52f;
        const float ReadIcon = 46f;
        const float Side = 16f;

        public void Layout()
        {
            if (_layer == null) return;
            float bot = ScreenFit.BottomPad + 16f;
            float pad = ScreenFit.TopPad;
            float top = pad <= 36.1f ? 10f : pad;
            float row = top + Gear + 6f;
            PinTop(Settings.transform as RectTransform, new Vector2(Side, top),
                new Vector2(Gear, Gear), 6f, Pin.TopLeft);
            if (_speedBtn != null)
                PinTop(_speedBtn.transform as RectTransform, new Vector2(Side + Gear + 8f, top + 13f),
                    new Vector2(132f, 51f), 0f, Pin.TopLeft);
            if (_gmClear != null)
                PinTop(_gmClear, new Vector2(Side + Gear + 8f, top + 16f),
                    new Vector2(112f, 44f), 0f, Pin.TopLeft);
            PinTop(GoldChip, new Vector2(Side, row), new Vector2(ReadW, ReadH), 0f, Pin.TopLeft);
            // 波次和设置同一行，垂直居中在齿轮高度里。金币和墨仍在下一行。
            PinTop(_wavePlate, new Vector2(0f, top), new Vector2(236f, Gear), 0f, Pin.Top);
            if (Mire != null)
                PinTop(Mire.rectTransform, new Vector2(0f, row), new Vector2(340f, ReadH), 0f, Pin.Top);
            PinTop(InkChip, new Vector2(Side, row), new Vector2(ReadW, ReadH), 0f, Pin.TopRight);
            PinBottom(Draft.transform as RectTransform, new Vector2(0f, bot),
                new Vector2(DraftW, DraftH), 0f, Pin.Bottom);
            if (_heartsWrap != null)
            {
                // 格子下沿居中。Pin.Center，世界坐标转画布中心偏移。
                _heartsWrap.anchorMin = _heartsWrap.anchorMax = _heartsWrap.pivot = new Vector2(0.5f, 0.5f);
                _heartsWrap.anchoredPosition = WorldToCanvas(_layer, new Vector3(0f, FieldLayout.GridBottom - 0.20f, 0f));
            }

            FitCamera(bot + RowH, Mathf.Max(1f, _layer.rect.height));
            LayoutKeys();
        }

        // 道具竖排贴在格子右侧的边缝里，从格子上沿往上叠，不压到格子。
        // 相机定好之后再算，格子右沿才对得上。
        void LayoutKeys()
        {
            float w = Mathf.Max(1f, _layer.rect.width);
            float h = Mathf.Max(1f, _layer.rect.height);
            float gridTop = WorldToCanvas(_layer, new Vector3(0f, FieldLayout.GridTop, 0f)).y + h * 0.5f;
            float gridRight = WorldToCanvas(_layer, new Vector3(FieldLayout.FieldWidth * 0.5f, 0f, 0f)).x + w * 0.5f;
            float room = w - gridRight;
            _keyY0 = Mathf.Max(ScreenFit.BottomPad + 16f + RowH + 12f, gridTop + 8f);
            float pad = ScreenFit.TopPad;
            float top = pad <= 36.1f ? 10f : pad;
            int maxShown = Mathf.Max(1, GameConstants.ItemSlots);
            float topClear = maxShown >= 8 ? 28f : 12f;
            float topCeil = h - (top + Gear + 6f + ReadH + topClear);
            float gap = maxShown >= 8 ? 4f : KeyGap;
            float vFit = (topCeil - _keyY0 - (maxShown - 1) * gap) / maxShown;
            _keyFit = Mathf.Min(KeyW, Mathf.Max(36f, Mathf.Min(room - 8f, vFit)));
            _keyGap = gap;
            _keySide = Mathf.Max(4f, room - _keyFit - 4f);
            float scale = _keyFit / KeyW;
            for (int i = 0; i < Keys.Length; i++)
            {
                RectTransform rt = Keys[i].Root;
                if (rt == null) continue;
                rt.sizeDelta = new Vector2(_keyFit, _keyFit);
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-_keySide, _keyY0 + i * (_keyFit + _keyGap));
                if (Keys[i].Visual != null)
                    Keys[i].Visual.localScale = new Vector3(scale, scale, 1f);
            }
        }

        float _keyY0;
        float _keySide = KeySide;
        float _keyFit = KeyH;
        float _keyGap = KeyGap;

        // 任何长宽比下，炮的下沿都要高过底栏上沿。短了就加视野、必要时下移相机，
        // 同时保住刷怪点还在画面里。
        static void FitCamera(float uiTopFromBottom, float canvasH)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            canvasH = Mathf.Max(1f, canvasH);
            float needV = Mathf.Clamp01((uiTopFromBottom + 14f) / canvasH);
            float spawnTop = GameConstants.SpawnY + 0.20f;
            float cannonBot = GameConstants.EmitterY - 0.42f;
            float ortho = cam.orthographicSize;
            float needOrtho = (spawnTop - cannonBot) / (2f * Mathf.Max(0.20f, 1f - needV));
            if (needOrtho > ortho)
            {
                cam.orthographicSize = needOrtho;
                ortho = needOrtho;
            }
            float camMax = cannonBot + ortho - needV * 2f * ortho;
            float camMin = spawnTop - ortho;
            float y = Mathf.Clamp(0f, camMin, camMax);
            Vector3 p = cam.transform.position;
            cam.transform.position = new Vector3(0f, y, p.z);
            InkShake.Pin(cam);
        }

        public static void ReleaseCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 p = cam.transform.position;
            cam.transform.position = new Vector3(0f, 0f, p.z);
            InkShake.Pin(cam);
        }

        public static Vector2 WorldToCanvas(RectTransform layer, Vector3 world)
        {
            Camera cam = Camera.main;
            if (cam == null || layer == null) return Vector2.zero;
            Vector3 vp = cam.WorldToViewportPoint(world);
            return new Vector2((vp.x - 0.5f) * layer.rect.width, (vp.y - 0.5f) * layer.rect.height);
        }

        static void PinTop(RectTransform rt, Vector2 pos, Vector2 size, float shadowDy, Pin pin)
        {
            if (rt == null) return;
            rt.sizeDelta = size;
            switch (pin)
            {
                case Pin.Top:
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(pos.x, -pos.y);
                    break;
                case Pin.TopRight:
                    rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-pos.x, -pos.y);
                    break;
                default:
                    rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 1f);
                    rt.anchoredPosition = new Vector2(pos.x, -pos.y);
                    break;
            }
            var sh = rt.parent != null ? rt.parent.Find(rt.name + "_sh") as RectTransform : null;
            if (sh == null) return;
            sh.sizeDelta = size;
            sh.anchorMin = rt.anchorMin;
            sh.anchorMax = rt.anchorMax;
            sh.pivot = rt.pivot;
            sh.anchoredPosition = rt.anchoredPosition + new Vector2(0f, -shadowDy);
        }

        static void PinBottom(RectTransform rt, Vector2 pos, Vector2 size, float shadowDy, Pin pin)
        {
            if (rt == null) return;
            rt.sizeDelta = size;
            switch (pin)
            {
                case Pin.Bottom:
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(pos.x, pos.y);
                    break;
                case Pin.BottomLeft:
                    rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                    rt.pivot = new Vector2(0f, 0f);
                    rt.anchoredPosition = pos;
                    break;
                default:
                    rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
                    rt.pivot = new Vector2(1f, 0f);
                    rt.anchoredPosition = new Vector2(-pos.x, pos.y);
                    break;
            }
            var sh = rt.parent != null ? rt.parent.Find(rt.name + "_sh") as RectTransform : null;
            if (sh == null) return;
            sh.sizeDelta = size;
            sh.anchorMin = rt.anchorMin;
            sh.anchorMax = rt.anchorMax;
            sh.pivot = rt.pivot;
            sh.anchoredPosition = rt.anchoredPosition + new Vector2(0f, -shadowDy);
        }

        // 掉落物要飞到药丸上，得知道药丸在世界里的哪儿。画布是 ScreenSpaceOverlay，
        // RectTransform.position 本身就是屏幕像素，直接反投回去就行。
        public static Vector2 ChipInWorld(RectTransform chip, Vector2 fallback)
        {
            Camera cam = Camera.main;
            if (cam == null || chip == null) return fallback;
            Vector3 p = cam.ScreenToWorldPoint(new Vector3(chip.position.x, chip.position.y, 0f));
            return new Vector2(p.x, p.y);
        }

        public bool ItemShow => _fx != null && _fx.Playing;

        public void Refresh(BattleWorld world, bool inBattle, string tip)
        {
            if (world == null || Gold == null) return;
            Layout();
            Gold.text = world.Gold.ToString();
            // 到账脉冲由这里衰减：世界在暂停和顿帧里都不走 Tick，
            // 而金币飞进来那一下恰恰常常压在顿帧上。
            float dt = Time.unscaledDeltaTime;
            world.GoldPop = Mathf.Max(0f, world.GoldPop - dt * 3.4f);
            world.InkPop = Mathf.Max(0f, world.InkPop - dt * 3.4f);
            Pop(GoldChip, Gold, world.GoldPop, InkTheme.CoinDeep);
            Pop(InkChip, Ink, world.InkPop, InkTheme.Track);
            int hp = Mathf.Clamp(world.BaseHp, 0, Hearts.Length);
            for (int i = 0; i < Hearts.Length; i++)
                Hearts[i].color = i < hp ? Color.white : new Color(1f, 1f, 1f, 0.28f);
            // 最后一波计时走完，下标会拨到总波数外面，用来等场上的怪清完再结算。
            // 显示停在最后一波，清场时才不会看成 3/2、6/5。
            int wave = Mathf.Min(world.WaveIndex + 1, world.Stage.Waves.Length);
            if (world.Stage.Frenzy)
            {
                int sec = Mathf.CeilToInt(world.FrenzyLeft);
                string clock = $"{sec / 60:00}:{sec % 60:00}";
                Wave.text = world.DarumaActive ? $"金翁 {clock}" : $"狂潮 {clock}";
            }
            else if (world.Stage.Endless)
            {
                Wave.text = world.Stage.Daily
                    ? $"第 {wave}/{world.Stage.Waves.Length} 波"
                    : (wave <= StageCatalog.EndlessInkWaves ? $"第 {wave}/{StageCatalog.EndlessInkWaves} 波" : $"冲榜 第 {wave} 波");
            }
            else if (world.BossSpawned) Wave.text = world.Stage.Hard ? "精英 · 关底" : "关底";
            else Wave.text = world.Stage.Hard ? $"精英 {wave}/{world.Stage.Waves.Length}" : $"波 {wave}/{world.Stage.Waves.Length}";
            PaintMire(world);
            Ink.text = world.Ink.ToString();
            // 波次下面不写字：成词、升星、操作提示、显形都不落到这一行。
            if (Toast != null) Toast.text = "";
            RefreshKeys(world, inBattle);
            if (_fx != null) _fx.Hold(world.Paused);
            bool can = world.CanDraft && inBattle;
            Draft.interactable = inBattle;
            string draftKind = can ? "wide_yellow" : "wide_gray";
            ModalKit.SetBtnLabel(Draft, draftKind,
                can ? $"改装  {world.DraftCost}" : $"差  {Mathf.Max(0, world.DraftCost - world.Gold)}");
            ModalKit.SetHexBtnGray(Draft, "wide_yellow", "wide_gray", !can);
            Draft.transform.localScale = can
                ? Vector3.one * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 8f))
                : Vector3.one;
            PlaceAdGun(world, inBattle);
        }

        // 有魔气减伤的波次，波次正下方写出来。数字和结算用的是同一个百分比。
        void PaintMire(BattleWorld world)
        {
            if (Mire == null) return;
            if (world.Stage != null && world.Stage.Frenzy)
            {
                if (!Mire.gameObject.activeSelf) Mire.gameObject.SetActive(true);
                Mire.color = InkTheme.Hex("FFE455");
                Mire.text = $"击破 {world.Kills}  ·  金箔 +{world.FrenzyTotalFoil}";
                return;
            }
            int pct = world.WardPercent;
            bool on = pct > 0;
            bool showTide = !on && (world.ForcedHighTide > 0f || world.HasAnyTideCell);
            bool active = on || showTide;
            if (Mire.gameObject.activeSelf != active) Mire.gameObject.SetActive(active);
            if (on)
            {
                Mire.color = InkTheme.Hex("FF7AD9");
                bool rush = world.Stage != null && world.Stage.Endless && !world.Stage.Daily && !world.Stage.Frenzy
                    && world.WaveIndex >= StageCatalog.EndlessInkWaves;
                Mire.fontSize = rush ? 25 : 30;
                Mire.text = rush ? $"已清 {world.WavesCleared} 波 · 减伤 {pct}%" : "魔气减伤 " + pct + "%";
            }
            else if (showTide)
            {
                Mire.fontSize = 25;
                if (world.ForcedHighTide > 0f)
                {
                    Mire.color = InkTheme.TideHi;
                    Mire.text = $"强制涨潮 · 疾蓄 {world.ForcedHighTide:0.0}s";
                }
                else if (world.TideHigh)
                {
                    Mire.color = InkTheme.TideHi;
                    Mire.text = "潮涨 · 双倍蓄力";
                }
                else
                {
                    Mire.color = InkTheme.FurnaceHi;
                    Mire.text = "潮落 · 伤害 ×1.35";
                }
            }
        }

        // 看广告加炮：改装左边的青色中号尖角按钮，场记板图标加「加一门炮」。
        void BuildAdGun(System.Action addEmitter)
        {
            var btn = ModalKit.HexBtn(_layer, "md_cyan", 0f, 0f, "加一门炮", addEmitter, out _);
            btn.name = "adgun";
            ModalKit.SetAdBtnLabel(btn, "md_cyan", "加一门炮");
            _adGun = btn.transform as RectTransform;
            _adGun.gameObject.SetActive(false);
        }

        void BuildSpeedBtn(System.Action toggleSpeed, bool speed2x)
        {
            _speedBtn = ModalKit.HexBtn(_layer, "sm_cyan", 0f, 0f, "倍速 ×1", toggleSpeed, out _);
            _speedBtn.name = "speed_btn";
            SetSpeed2x(speed2x);
        }

        public void SetSpeed2x(bool speed2x)
        {
            _speed2x = speed2x;
            if (_speedBtn == null) return;
            string kind = speed2x ? "sm_yellow" : "sm_cyan";
            var img = _speedBtn.GetComponent<Image>();
            if (img != null) img.sprite = ModalKit.Load(speed2x ? "Ui/modal_btn_sm_yellow" : "Ui/modal_btn_sm_cyan");
            ModalKit.SetBtnLabel(_speedBtn, kind, speed2x ? "倍速 ×2" : "倍速 ×1");
        }

        // 新手第一关：不给设置（里面有撤退）和看广告加炮，只留打仗要用的。
        public bool Guided
        {
            get => _guided;
            set
            {
                _guided = value;
                if (Settings != null) Settings.gameObject.SetActive(!value);
                if (_speedBtn != null) _speedBtn.gameObject.SetActive(!value);
            }
        }
        bool _guided;

        public int GunSkin;
        const float AdW = 176f;
        const float AdH = 63f;
        const float DraftW = 314f;
        const float DraftH = 80f;
        const float PairGap = 16f;

        void PlaceAdGun(BattleWorld world, bool inBattle)
        {
            if (_adGun == null) return;
            bool show = inBattle && !Guided && world.EmitterCount < world.EmitterCap;
            _adGun.gameObject.SetActive(show);
            if (!show) return;
            float bot = ScreenFit.BottomPad + 16f;
            float group = AdW + PairGap + DraftW;
            float left = -group * 0.5f;
            PinBottom(_adGun, new Vector2(left + AdW * 0.5f, bot), new Vector2(AdW, AdH), 0f, Pin.Bottom);
            PinBottom(Draft.transform as RectTransform, new Vector2(left + AdW + PairGap + DraftW * 0.5f, bot),
                new Vector2(DraftW, DraftH), 0f, Pin.Bottom);
        }

        // 收到一笔就把药丸顶一下、数字染一下色。飞过去的金币要在这儿落地有声，
        // 否则那段飞行只是装饰，玩家仍然不知道自己赚到了。
        static void Pop(RectTransform chip, Text value, float pulse, Color flash)
        {
            if (chip == null) return;
            chip.localScale = Vector3.one * (1f + 0.12f * pulse);
            if (value != null) value.color = Color.Lerp(InkTheme.CardFace, flash, pulse);
        }

        ItemFx _fx;
        BattleWorld _world;
        RectTransform _tip;
        ItemKey _tipKey;
        Text _tipCd;
        float _tipLeft;
        const float TipW = 370f;
        const float TipShow = 3.2f;

        void PlayCasts(BattleWorld world)
        {
            if (world.Shouts.Count > 0)
            {
                if (_fx != null && !BattleWorld.PreviewFill)
                    for (int i = 0; i < world.Shouts.Count; i++) _fx.Shout(world.Shouts[i], world);
                world.Shouts.Clear();
            }
            if (world.ItemCasts.Count == 0) return;
            for (int i = 0; i < world.ItemCasts.Count; i++)
            {
                BattleWorld.ItemCast c = world.ItemCasts[i];
                if (_fx == null || BattleWorld.PreviewFill) continue;
                Vector2 key = new Vector2(_layer.rect.width * 0.5f - KeySide - KeyW * 0.5f, 0f);
                foreach (ItemKey k in Keys)
                {
                    if (k.Slot != c.Slot || k.Root == null) continue;
                    Vector3 wp = k.Root.TransformPoint(k.Root.rect.center);
                    key = (Vector2)_fx.transform.InverseTransformPoint(wp);
                }
                Vector2 hearts = _heartsWrap != null
                    ? _heartsWrap.anchoredPosition
                    : WorldToCanvas(_layer, new Vector3(0f, FieldLayout.GridBottom, 0f));
                _fx.Play(c, world, key, hearts);
            }
            world.ItemCasts.Clear();
        }

        // 点道具键：键左边弹一张小卡，写这件道具干什么、什么时候自己丢。再点一下或过几秒收起。
        void ToggleTip(ItemKey k)
        {
            bool same = _tip != null && _tipKey == k;
            CloseTip();
            if (same || _world == null) return;
            int id = _world.SlotItem(k.Slot);
            if (id < 0) return;
            AudioBus.Tap();
            ItemDef d = ItemCatalog.Get(id);
            int lv = _world.ItemRanks != null && id < _world.ItemRanks.Length ? Mathf.Max(1, _world.ItemRanks[id]) : 1;
            Color q = ItemCatalog.QualityColor(d.Quality);

            const float h = 196f;
            var card = UiKit.Stroke(_layer, "itemtip", Vector2.zero, new Vector2(TipW, h), Pin.Center, 5f,
                null, InkTheme.Hex("FFF8EA"), 24f);
            card.GetComponent<Image>().raycastTarget = false;
            Vector3 wp = k.Root.TransformPoint(k.Root.rect.center);
            Vector2 at = (Vector2)_layer.InverseTransformPoint(wp);
            float halfH = _layer.rect.height * 0.5f;
            Vector2 pos = new Vector2(at.x - KeyW * 0.5f - 14f - TipW * 0.5f,
                Mathf.Clamp(at.y, -halfH + h * 0.5f + 20f, halfH - h * 0.5f - 20f));
            card.anchoredPosition = pos;
            var sh = _layer.Find("itemtip_sh") as RectTransform;
            if (sh != null) sh.anchoredPosition = pos + new Vector2(0f, -6f);

            var band = UiKit.Panel(card, "band", new Vector2(0f, -4f), new Vector2(TipW - 10f, 8f), q, Pin.Top);
            band.GetComponent<Image>().raycastTarget = false;
            UiKit.Icon(card, InkSprites.Ui(d.Id), new Vector2(-TipW * 0.5f + 52f, h * 0.5f - 58f), 72f);
            var name = UiKit.Label(card, "name", d.Name, 30, new Vector2(-TipW * 0.5f + 96f + 70f, h * 0.5f - 42f),
                new Vector2(140f, 40f), TextAnchor.MiddleLeft);
            UiKit.Bold(name);
            var pill = UiKit.Panel(card, "q", new Vector2(TipW * 0.5f - 96f, h * 0.5f - 42f), new Vector2(64f, 30f), q);
            pill.GetComponent<Image>().sprite = UiSprites.Fill(UiSprites.TierFor(new Vector2(64f, 30f)));
            pill.GetComponent<Image>().type = Image.Type.Sliced;
            var ql = UiKit.Label(pill, "t", ItemCatalog.QualityName(d.Quality), 18, Vector2.zero, new Vector2(64f, 30f));
            ql.fontSize = 18;
            ql.color = Color.white;
            UiKit.Bold(ql);
            var lvl = UiKit.Label(card, "lv", "Lv." + lv, 20, new Vector2(TipW * 0.5f - 34f, h * 0.5f - 42f),
                new Vector2(56f, 30f));
            lvl.fontSize = 20;
            lvl.color = ItemCatalog.QualityDeep(d.Quality);
            UiKit.Bold(lvl);
            var cd = UiKit.Label(card, "cd", "", 18, new Vector2(-TipW * 0.5f + 96f + 110f, h * 0.5f - 76f),
                new Vector2(220f, 26f), TextAnchor.MiddleLeft);
            cd.fontSize = 18;
            cd.color = InkTheme.TextMid;
            var blurb = UiKit.Label(card, "b", ItemCatalog.Blurb(d, lv, _world.ShotBase), 21,
                new Vector2(0f, -22f), new Vector2(TipW - 36f, 56f), TextAnchor.UpperLeft);
            blurb.fontSize = 21;
            blurb.horizontalOverflow = HorizontalWrapMode.Wrap;
            var when = UiKit.Label(card, "w", "自动触发：" + d.When, 18, new Vector2(0f, -h * 0.5f + 26f),
                new Vector2(TipW - 36f, 26f), TextAnchor.MiddleLeft);
            when.fontSize = 18;
            when.color = q;
            UiKit.Bold(when);

            _tip = card;
            _tipKey = k;
            _tipCd = cd;
            _tipLeft = TipShow;
            card.localScale = Vector3.one * 0.6f;
        }

        void CloseTip()
        {
            if (_tip == null) return;
            var sh = _layer != null ? _layer.Find("itemtip_sh") : null;
            if (sh != null) Object.Destroy(sh.gameObject);
            Object.Destroy(_tip.gameObject);
            _tip = null;
            _tipKey = null;
            _tipCd = null;
        }

        void TickTip(BattleWorld world)
        {
            if (_tip == null) return;
            float dt = Time.unscaledDeltaTime;
            _tipLeft -= dt;
            if (_tipLeft <= 0f || _tipKey == null || world.SlotItem(_tipKey.Slot) < 0)
            {
                CloseTip();
                return;
            }
            float s = _tip.localScale.x;
            s = Mathf.MoveTowards(s, 1f, dt * 4f);
            _tip.localScale = new Vector3(s, s, 1f);
            if (_tipCd != null)
            {
                int slot = _tipKey.Slot;
                if (world.SlotSpent(slot)) _tipCd.text = "本局次数已用完";
                else
                {
                    float charge = world.SlotCharge(slot);
                    _tipCd.text = charge >= 1f ? "已就绪，等时机" : $"冷却 {Mathf.RoundToInt(charge * 100f)}%";
                }
            }
        }

        void RefreshKeys(BattleWorld world, bool inBattle)
        {
            float dt = Time.unscaledDeltaTime;
            PlayCasts(world);
            TickTip(world);
            int shown = 0;
            for (int i = 0; i < Keys.Length; i++)
            {
                ItemKey k = Keys[i];
                int id = world.SlotItem(k.Slot);
                bool has = id >= 0;
                if (k.Root.gameObject.activeSelf != has) k.Root.gameObject.SetActive(has);
                if (!has) continue;
                k.Root.anchoredPosition = new Vector2(-_keySide, _keyY0 + shown++ * (_keyFit + _keyGap));
                ItemDef d = ItemCatalog.Get(id);
                Color q = ItemCatalog.QualityColor(d.Quality);
                if (k.Shown != id)
                {
                    k.Shown = id;
                    Sprite icon = InkSprites.Ui(d.Id);
                    k.Dim.sprite = icon;
                    k.Art.sprite = icon;
                }
                float charge = world.SlotCharge(k.Slot);
                bool off = world.SlotSpent(k.Slot);
                bool ready = !off && charge >= 1f;

                // 底下一层始终是淡影。彩色只从下沿露出冷却走完的那一截，灌满才是整只实心图标。
                k.Dim.color = new Color(0.55f, 0.55f, 0.55f, off ? 0.22f : 0.34f);
                k.Art.color = Color.white;
                k.Fill.sizeDelta = new Vector2(KeyW, off ? 0f : KeyH * Mathf.Clamp01(charge));

                float fire = world.ItemFlash[k.Slot];
                float pop = world.ItemReadyFlash[k.Slot];
                world.ItemFlash[k.Slot] = Mathf.Max(0f, fire - dt * 3f);
                world.ItemReadyFlash[k.Slot] = Mathf.Max(0f, pop - dt * 2.5f);
                if (fire > k.SeenFlash + 0.2f) k.Cast = 1f;
                k.SeenFlash = fire;
                k.Cast = Mathf.Max(0f, k.Cast - dt / 0.48f);

                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.5f);
                float glow = ready ? 0.72f + 0.28f * pulse : 0f;
                glow = Mathf.Max(glow, pop, k.Cast * 0.85f);
                k.Glow.color = new Color(q.r, q.g, q.b, glow);
                k.Glow.enabled = glow > 0.02f;
                k.Glow.transform.localScale = Vector3.one * (ready ? 1.08f + 0.16f * pulse : 1f);

                float c = k.Cast;
                float kick = Mathf.Sin(c * Mathf.PI);
                float sc = 1f + 0.32f * kick + (ready && c <= 0f ? 0.05f * pulse : 0f);
                k.Visual.anchoredPosition = new Vector2(0f, kick * 28f);
                k.Visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin((1f - c) * Mathf.PI * 2f) * 18f * c);
                k.Visual.localScale = new Vector3(sc + kick * 0.1f, sc - kick * 0.06f, 1f);
                k.Ring.enabled = c > 0.02f;
                if (c > 0.02f)
                {
                    k.Ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.55f, 2.3f, 1f - c);
                    k.Ring.color = new Color(q.r, q.g, q.b, c * 0.95f);
                }
            }
        }
    }
}
