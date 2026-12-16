using System.Collections.Generic;
using UnityEngine;

namespace InkLine
{
    public sealed partial class BattleView
    {
        readonly Transform _root;
        readonly List<SpriteRenderer> _grid = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _terrains = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _hints = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _stamps = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _plates = new List<SpriteRenderer>();
        readonly List<TextMesh> _ranks = new List<TextMesh>();
        readonly List<SpriteRenderer> _pips = new List<SpriteRenderer>();
        readonly float[] _pipFlash = new float[GameConstants.Columns * GameConstants.Rows];
        readonly int[] _pipWas = new int[GameConstants.Columns * GameConstants.Rows];
        readonly float[] _pipTick = new float[GameConstants.Columns * GameConstants.Rows];
        const int PipN = 6;
        readonly List<SpriteRenderer> _emitters = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _muzzles = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _skins = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _washes = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _glints = new List<SpriteRenderer>();
        // 字卡品质：字底下一团光、字外一圈品质框、左上角等级牌，传说再绕一颗亮星。
        readonly List<SpriteRenderer> _studyGlows = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _studyFrames = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> _studyTags = new List<SpriteRenderer>();
        readonly List<TextMesh> _studyLv = new List<TextMesh>();
        readonly List<SpriteRenderer> _studySparks = new List<SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _halos = new Dictionary<int, SpriteRenderer>();
        readonly CellJuice _juice;

        // 皮肤直接换炮身图，底下再垫一团同色的光。钢珠的 tint 是透明，不能拿它判断换没换皮肤。
        public int EmitterSkin;
        public Color EmitterTint = Color.clear;
        int _skinPainted = -1;
        readonly Dictionary<int, SpriteRenderer> _enemies = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _bullets = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _darts = new Dictionary<int, SpriteRenderer>();
        readonly SpriteRenderer _leak;
        readonly HashSet<int> _seen = new HashSet<int>();
        readonly Color[] _colWash = new Color[GameConstants.Columns];

        public BattleView(Transform parent)
        {
            _root = new GameObject("BattleView").transform;
            _root.SetParent(parent, false);
            InkVfx.Ensure();
            InkVfx.BindRoot(_root);
            InkPops.BindRoot(_root);
            InkSpill.BindRoot(_root);
            InkDrops.BindRoot(_root);
            ChestView.BindRoot(_root);
            var slab = Make("slab", InkFx.SoftDisc(), new Vector3(0f, 0.35f, 0f), 1f);
            _slab = slab;
            slab.sortingOrder = -2;
            slab.transform.localScale = new Vector3(FieldLayout.FieldWidth * 1.35f, 13.5f, 1f);
            InkFx.PaintSprite(slab, InkTheme.StageLift);
            for (int c = 0; c < GameConstants.Columns; c++)
            {
                var wash = Make("wash", InkFx.SoftDisc(), new Vector3(FieldLayout.ColumnX(c), 0.8f, 0f), 1f);
                wash.sortingOrder = -1;
                wash.transform.localScale = new Vector3(1.28f, 5.4f, 1f);
                wash.enabled = false;
                InkFx.PaintAdd(wash, Color.clear);
                _washes.Add(wash);
            }
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
            {
                var cell = Make("cell", InkArt.Cell(), FieldLayout.CellPos(c, r), GameConstants.CellWidth);
                cell.sortingOrder = 0;
                _grid.Add(cell);
                var terr = Make("terrain", InkSprites.Load("Ui/cell_inkwell") ?? InkArt.Cell(), FieldLayout.CellPos(c, r), GameConstants.CellWidth);
                terr.sortingOrder = 5;
                terr.enabled = false;
                _terrains.Add(terr);
                var hint = Make("hint", InkArt.Cell(), FieldLayout.CellPos(c, r), GameConstants.CellWidth);
                hint.sortingOrder = 6;
                hint.enabled = false;
                _hints.Add(hint);
                var stamp = Make("stamp", InkArt.Heap(CardId.Fire, 128), FieldLayout.CellPos(c, r), 0.92f);
                stamp.sortingOrder = 2;
                stamp.enabled = false;
                _stamps.Add(stamp);
                var glint = Make("glint", stamp.sprite, FieldLayout.CellPos(c, r), 1f);
                glint.transform.SetParent(stamp.transform, false);
                glint.transform.localPosition = Vector3.zero;
                glint.transform.localScale = Vector3.one;
                glint.sortingOrder = 3;
                glint.enabled = false;
                InkFx.PaintAdd(glint, Color.clear);
                _glints.Add(glint);
                var plate = Make("plate", LevelPlate(), FieldLayout.CellPos(c, r), 1f);
                plate.sortingOrder = 4;
                plate.enabled = false;
                InkFx.PaintSprite(plate, Color.white);
                _plates.Add(plate);
                _ranks.Add(MakeRank());
                var sGlow = Make("study_glow", InkFx.SoftDisc(), FieldLayout.CellPos(c, r), 1f);
                sGlow.sortingOrder = 1;
                sGlow.enabled = false;
                InkFx.PaintAdd(sGlow, Color.clear);
                _studyGlows.Add(sGlow);
                var sFrame = Make("study_frame", StudyFrame(), FieldLayout.CellPos(c, r), 1f);
                sFrame.sortingOrder = 3;
                sFrame.enabled = false;
                InkFx.PaintSprite(sFrame, Color.white);
                _studyFrames.Add(sFrame);
                var sTag = Make("study_tag", LevelPlate(), FieldLayout.CellPos(c, r), 1f);
                sTag.sortingOrder = 4;
                sTag.enabled = false;
                InkFx.PaintSprite(sTag, Color.white);
                _studyTags.Add(sTag);
                var sLv = MakeRank();
                sLv.name = "study_lv";
                _studyLv.Add(sLv);
                var sSpark = Make("study_spark", InkFx.SoftDisc(), FieldLayout.CellPos(c, r), 1f);
                sSpark.sortingOrder = 6;
                sSpark.enabled = false;
                InkFx.PaintAdd(sSpark, Color.clear);
                _studySparks.Add(sSpark);
                for (int p = 0; p < PipN; p++)
                {
                    var pip = Make("pip", InkFx.Pill(), FieldLayout.CellPos(c, r), 1f);
                    pip.sortingOrder = 3;
                    pip.enabled = false;
                    InkFx.PaintSprite(pip, Color.white);
                    _pips.Add(pip);
                }
            }
            for (int i = 0; i < GameConstants.AdEmitterCap; i++)
            {
                var skin = Make("skin", InkFx.SoftDisc(), new Vector3(0, GameConstants.EmitterY, 0), 1f);
                skin.sortingOrder = 4;
                skin.transform.localScale = new Vector3(1.05f, 1.05f, 1f);
                skin.enabled = false;
                InkFx.PaintAdd(skin, Color.clear);
                _skins.Add(skin);
                // 炮图内容约占 256 画布的 85%，0.60 时一门约 1.0 宽，相邻两格（1.16）之间还留一道缝。
                var gun = Make("gun", InkSprites.CannonSkin(0), new Vector3(0, GameConstants.EmitterY, 0), 0.60f);
                gun.sortingOrder = 5;
                _emitters.Add(gun);
                var muzzle = Make("muzzle", InkFx.SoftDisc(), new Vector3(0, GameConstants.EmitterY, 0), 0.22f);
                muzzle.sortingOrder = 6;
                muzzle.enabled = false;
                _muzzles.Add(muzzle);
            }
            _leak = Make("leak", InkArt.Heap(InkShape.Bar, new Color(InkTheme.Ink.r, InkTheme.Ink.g, InkTheme.Ink.b, 0.35f), 64), new Vector3(0, GameConstants.LeakY, 0), 1f);
            _leak.sortingOrder = 1;
            _leak.transform.localScale = new Vector3(FieldLayout.FieldWidth, 0.05f, 1f);
            _juice = new CellJuice(_root);
        }

        SpriteRenderer _backdrop;
        SpriteRenderer _slab;
        Sprite[] _fireFrames;

        // 一发的动作要在最快射速的间隔内播完，再快就从头重播。
        const float FireDur = 0.26f;
        // 帧图宽度对应的世界宽度。所有皮肤共用一个裁切框，钢珠炮身约占框宽 84%，落在一格里还留缝。
        const float FireBoxW = 1.07f;
        // 车轮压的位置，和横炮的底边对齐，底下 HUD 按这条线排。
        const float FireFoot = GameConstants.EmitterY - 0.46f;

        Vector3 PaintFire(SpriteRenderer gun, Vector3 at, float age)
        {
            int moves = _fireFrames.Length - 1;
            int f = age < FireDur ? 1 + Mathf.Min(moves - 1, (int)(age / FireDur * moves)) : 0;
            gun.sprite = _fireFrames[f];
            Vector2 size = _fireFrames[0].bounds.size;
            float k = FireBoxW / Mathf.Max(0.01f, size.x);
            gun.transform.localScale = new Vector3(k, k, 1f);
            return new Vector3(at.x, FireFoot + size.y * k * 0.5f, 0f);
        }

        // 每章一张地面，铺满镜头（cover）。图没导进来就留原来的纯色底和中间那块提亮。
        // 包里是缩略图，高清版由 CdnAssets 换上，尺寸变了 Sync 里每帧的 FitBackdrop 会重新铺。
        public void SetBackdrop(int chapter) => SetBackdrop(StageCatalog.BattleBackdrop(chapter));

        public void SetBackdrop(string name)
        {
            Sprite s = InkSprites.Load(name);
            if (s == null) return;
            if (_slab != null) _slab.enabled = false;
            if (_backdrop == null)
            {
                _backdrop = Make("backdrop", s, Vector3.zero, 1f);
                _backdrop.sortingOrder = -10;
            }
            CdnAssets.Bind(_backdrop, name);
            SetDark(name == StageCatalog.EndlessBackdrop ? StageCatalog.EndlessDarkBackdrop : null);
            FitBackdrop();
        }

        // 无尽的魔化莲池叠在原图上面，透明度跟着波数往上走。
        SpriteRenderer _dark;
        float _darkK;

        void SetDark(string name)
        {
            _darkK = 0f;
            Sprite s = name != null ? InkSprites.Load(name) : null;
            if (s == null)
            {
                if (_dark != null) _dark.enabled = false;
                return;
            }
            if (_dark == null)
            {
                _dark = Make("backdrop_dark", s, Vector3.zero, 1f);
                _dark.sortingOrder = -9;
            }
            _dark.enabled = true;
            if (_reveal == null)
            {
                var mat = Resources.Load<Material>(RevealMat);
                if (mat != null) _reveal = new Material(mat);
            }
            if (_reveal != null) _dark.sharedMaterial = _reveal;
            Paint(0f);
            CdnAssets.Bind(_dark, name);
        }

        // 魔气从顶上往下渗；材质没进包时退回整张淡入。
        const string RevealMat = "Fx/endless_reveal";
        static readonly int RevealId = Shader.PropertyToID("_Reveal");
        Material _reveal;

        void Paint(float k)
        {
            if (_reveal != null)
            {
                _reveal.SetFloat(RevealId, k);
                _dark.color = Color.white;
            }
            else _dark.color = new Color(1f, 1f, 1f, k);
        }

        void TickDark(BattleWorld w)
        {
            if (_dark == null || !_dark.enabled) return;
            float want = w.Stage != null ? w.Stage.DarkAt(w.WaveIndex) : 0f;
            _darkK = Mathf.MoveTowards(_darkK, want, Time.deltaTime / DarkFadeSecs);
            Paint(_darkK);
        }

        // 每一档（一成）魔化用几秒慢慢渗下来，不在换波那一下跳色。
        const float DarkFadeSecs = 30f;

        void FitBackdrop()
        {
            Fit(_backdrop);
            if (_dark != null && _dark.enabled) Fit(_dark);
        }

        static void Fit(SpriteRenderer sr)
        {
            Camera cam = Camera.main;
            if (sr == null || sr.sprite == null || cam == null) return;
            float h = cam.orthographicSize * 2f;
            float w = h * cam.aspect;
            Vector2 size = sr.sprite.bounds.size;
            float k = Mathf.Max(w / Mathf.Max(0.01f, size.x), h / Mathf.Max(0.01f, size.y));
            Transform t = sr.transform;
            t.localScale = new Vector3(k, k, 1f);
            t.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        }

        public void Sync(BattleWorld w)
        {
            FitBackdrop();
            TickDark(w);
            _juice.Consume(w);
            _juice.Tick();
            int i = 0;
            for (int c = 0; c < GameConstants.Columns; c++) _colWash[c] = Color.clear;
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++, i++)
            {
                bool open = w.IsOpen(c, r);
                bool crystal = w.HasCrystal(c, r);
                CellTerrain terr = w.Terrain[c, r];
                Vector3 home = FieldLayout.CellPos(c, r);
                _grid[i].enabled = open || crystal;
                _juice.Base(c, r, out Vector2 baseShift, out Color baseTint);
                _grid[i].color = terr == CellTerrain.Stele ? Color.Lerp(baseTint, InkTheme.Teal, 0.25f) : baseTint;
                _grid[i].transform.position = home + (Vector3)baseShift;
                PaintTerrain(i, terr, crystal ? w.CrystalHp[c, r] : 0, w, c, r, home + (Vector3)baseShift);
                _hints[i].enabled = false;
                if (open && !crystal && w.Grid[c, r].HasValue)
                {
                    CardId id = w.Grid[c, r].Value;
                    _stamps[i].enabled = true;
                    int star = Mathf.Max(1, w.EffectiveStar(c, r));
                    PaintStamp(_stamps[i], id, star);
                    bool sleep = w.CellAsleep(c, r);
                    _juice.Shape(c, r, out Vector2 squash, out Vector2 shift, out float alpha, out Color glint);
                    Transform st = _stamps[i].transform;
                    // 三星慢悠悠胀一下，满级站在盘面上就能认出来。
                    float breathe = !sleep && star >= 3
                        ? 1f + 0.028f * Mathf.Sin(Time.unscaledTime * 3.2f + i * 0.65f)
                        : 1f;
                    st.localScale = new Vector3(
                        st.localScale.x * squash.x * breathe,
                        st.localScale.y * squash.y * breathe,
                        1f);
                    st.position = home + (Vector3)shift;
                    _stamps[i].color = new Color(1f, 1f, 1f, (sleep ? 0.38f : 1f) * alpha);
                    PaintGlint(i, glint);
                    PaintZi(_stamps[i], id, sleep);
                    if (!sleep && (id == CardId.Fire || id == CardId.Ice))
                        InkVfx.PlayGlow(_stamps[i], id == CardId.Fire ? InkTheme.Fire : InkTheme.Ice, 1.08f);
                    else
                        InkVfx.StopAura(_stamps[i]);
                    if (!sleep) AccrueWash(c, id);
                    w.CellCharge(c, r, out int charged, out int need);
                    PaintMark(i, _stamps[i], id, star, sleep, charged, need, _juice.Badge(c, r));
                    PaintStudy(i, w.StudyLevelOf(id), (int)id == w.StudyTrialGlyph, sleep);
                }
                else
                {
                    InkVfx.Stop(_stamps[i]);
                    InkVfx.StopAura(_stamps[i]);
                    _stamps[i].enabled = false;
                    _glints[i].enabled = false;
                    HideMark(i);
                    HideStudy(i);
                    PaintZi(_stamps[i], CardId.None, true);
                }
            }
            PaintWashes();

            if (_skinPainted != EmitterSkin)
            {
                _skinPainted = EmitterSkin;
                _fireFrames = InkSprites.CannonFire(EmitterSkin);
                Sprite body = InkSprites.CannonSkin(EmitterSkin);
                for (int e = 0; e < _emitters.Count; e++)
                {
                    _emitters[e].sprite = body;
                    _emitters[e].color = Color.white;
                    _emitters[e].transform.localScale = new Vector3(0.60f, 0.60f, 1f);
                    // 竖炮压在子弹上面，子弹看起来是从炮口出来的
                    _emitters[e].sortingOrder = _fireFrames != null ? 7 : 5;
                }
            }
            // 清波狂暴期间炮身一闪一闪烧成金色，和射速翻倍对上。
            Color gun = w.RushTime > 0f
                ? Color.Lerp(Color.white, InkTheme.CoinFace, 0.35f + 0.25f * Mathf.Sin(Time.time * 18f))
                : Color.white;
            for (int e = 0; e < _emitters.Count; e++)
            {
                bool on = e < w.EmitterCount;
                _emitters[e].enabled = on;
                _emitters[e].color = gun;
                if (_skins.Count > e) _skins[e].enabled = false;
                if (_muzzles.Count > e) _muzzles[e].enabled = false;
                if (!on) continue;
                var at = new Vector3(w.RailX + e * GameConstants.CellWidth, GameConstants.EmitterY, 0f);
                if (_fireFrames != null) at = PaintFire(_emitters[e], at, w.ShotAge[e]);
                _emitters[e].transform.position = at;
            }

            for (int n = 0; n < w.Enemies.Count; n++)
            {
                EnemyActor e = w.Enemies[n];
                if (e.Dead) continue;
                bool flash = e.HitFlash > 0f;
                Color tint = Color.white;
                // 狂化染红。从 0.4 压到 0.25：关底现在是带金冠玉佩的手绘图，
                // tint 是乘算的，压太狠会把配件的颜色一起糊掉，而配件颜色
                // 正是玩家判断危险度的依据。0.25 足够看出「它红了」。
                if (e.Colored) tint = Color.Lerp(Color.white, InkTheme.Explode, 0.25f);
                // 魔化的怪常驻一层洋红，和狂化的红分得开。
                else if (e.Demon != DemonKind.None) tint = Color.Lerp(Color.white, DemonTint, 0.32f);
                // 冻是整体染青，其余持续状态交给 InkDot 的记号层，不再抢本体颜色
                // 持续状态现在都由 InkDot 的分区图层来说，本体染色只留一点点「它变了色」。
                // 原来冻 0.45 / 烧 0.45 / 毒 0.32 是在图层之外再喊一遍，
                // 压那么狠会把怪糊成一块色板，图层的硬边反而看不出来。
                // 同时挂多个状态时也只能染一种色，越浓越容易误导。
                if (e.Frozen) tint = Color.Lerp(Color.white, InkTheme.Ice, 0.20f);
                else if (e.BurnTime > 0f) tint = Color.Lerp(Color.white, BurnLooks.Number(e.BurnLook), 0.22f);
                else if (e.PoisonTime > 0f) tint = Color.Lerp(Color.white, InkTheme.Poison, 0.18f);
                else if (e.VulnTime > 0f) tint = Color.Lerp(Color.white, InkTheme.Break, 0.22f);
                if (e.SkillSeal > 0f) tint = Color.Lerp(tint, InkTheme.SealHi, 0.55f);
                // 隐身的只留一层淡影，轻轻闪，让人知道那里有东西但范围打不着。
                if (e.Hidden) tint.a = 0.26f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f + e.Id);
                Sprite body = InkArt.Person(e.Type, Color.clear);
                float baseScale = e.Radius * 2.6f;
                // 墨粒半径最小，三只小粒和活动关的老鼠按贴图高度缩完只有旁边兵的一半，脸看不清。
                // 只放大绘制，碰撞还按原来的半径。
                if (e.Type == EnemyId.Swarm && body != null)
                {
                    float worldH = body.rect.height / Mathf.Max(1f, body.pixelsPerUnit) * baseScale;
                    const float readable = 1.05f;
                    if (worldH < readable) baseScale *= readable / worldH;
                }
                float wave = Time.unscaledTime * (e.Held ? 3.2f : 5.4f) + e.Id * 1.7f;
                float breath = 1f + 0.075f * Mathf.Sin(wave);
                float sx = baseScale * breath;
                float sy = baseScale * (2f - breath);
                if (flash)
                {
                    float punch = Mathf.Clamp01(e.HitFlash / 0.16f);
                    punch *= punch;
                    sx *= 1f + 0.32f * punch;
                    sy *= 1f - 0.26f * punch;
                }
                // 命中位移直接加在绘制位上：碰撞和走位还按 e.Pos 算，
                // 挨打顿一下只是看的人的事，不该影响谁先破防线。
                Vector2 at = e.Pos + e.Recoil + Vector2.up * (0.035f * Mathf.Sin(wave));
                SpriteRenderer sr = Bind(_enemies, e.Id, body, at, baseScale, 4, tint);
                sr.transform.localScale = new Vector3(sx, sy, 1f);
                // 持续状态一概不再叠柔光。冰锥 / 火焰 / 毒泡本身就是硬边图，
                // 外面再罩一圈雾正好把硬边泡软，而硬边是这套美术能立住的全部原因。
                InkVfx.StopAura(sr);
                var dots = sr.GetComponent<InkDot>();
                if (dots == null) dots = sr.gameObject.AddComponent<InkDot>();
                dots.Sync(e, 5, w.HaltAura > 0f);
                PaintHitFlash(sr, e);
                PaintWard(sr, e);
                var bar = sr.GetComponent<InkBar>();
                if (bar == null) bar = sr.gameObject.AddComponent<InkBar>();
                // 16 起步：压在命中特效（9~15）之上、飘字（19/20）之下。
                // 血条被爆点盖住的话，最该看清的那一刻恰好看不清。
                bar.Sync(e, 16);
            }
            for (int n = 0; n < w.Bullets.Count; n++)
            {
                BulletActor b = w.Bullets[n];
                if (b.Dead) continue;
                Sprite body = InkArt.Heap(InkShape.Circle, InkTheme.Ink, 48);
                PaintHalo(b, w.ShotStudyLevel(b.Mods));
                SpriteRenderer shot = Bind(_bullets, b.Id, body, b.Pos, 1f, 6, Color.white);
                var layer = shot.GetComponent<InkShot>();
                if (layer == null) layer = shot.gameObject.AddComponent<InkShot>();
                layer.Present(b, EmitterSkin);
                var glow = shot.GetComponent<WordGlow>();
                var neo = shot.GetComponent<GlowShot>();
                if (WordGlow.Owns(b.Mods))
                {
                    if (glow == null) glow = shot.gameObject.AddComponent<WordGlow>();
                    glow.Sync(b);
                    if (neo != null) neo.Hide();
                }
                else if (!ShotLook.Resolve(b.Mods).Hidden
                    && (GlowShot.Wants(b.Mods) || (b.Ghost && GlowShot.ArtReady("shadow_shot_00"))))
                {
                    if (glow != null) glow.Hide();
                    if (neo == null) neo = shot.gameObject.AddComponent<GlowShot>();
                    neo.Sync(b);
                }
                else
                {
                    if (glow != null) glow.Hide();
                    if (neo != null) neo.Hide();
                }
            }
            WordFx.Bind(_root);
            for (int n = 0; n < w.WordHits.Count; n++) WordFx.Hit(w.WordHits[n]);
            w.WordHits.Clear();

            for (int n = 0; n < w.Bursts.Count; n++)
            {
                FxBurst fx = w.Bursts[n];
                bool glowHit = !string.IsNullOrEmpty(fx.GlowArt) && GlowShot.ArtReady(fx.GlowArt);
                if (!glowHit || fx.GlowOverlay) InkVfx.SpawnHit(fx);
                if (glowHit) GlowShot.PlayHit(fx);
            }
            GlowShot.TickHits();
            w.Bursts.Clear();
            for (int n = 0; n < w.Deaths.Count; n++) InkSpill.Play(w.Deaths[n]);
            w.Deaths.Clear();
            for (int n = 0; n < w.Arcs.Count; n++) InkArc.Play(w.Arcs[n]);
            w.Arcs.Clear();
            PairFxView.Bind(_root);
            for (int n = 0; n < w.PairFxs.Count; n++) PairFxView.Play(w.PairFxs[n]);
            w.PairFxs.Clear();
            PairFxView.SyncFields(w.Fields);
            if (w.ShakeWanted > 0f)
            {
                InkShake.Kick(Camera.main, w.ShakeWanted);
                w.ShakeWanted = 0f;
            }
            InkPops.Sync(w.Floats);
            InkDrops.Sync(w.Drops);
            ChestView.Sync(w.Chests);

            _seen.Clear();
            for (int n = 0; n < w.Enemies.Count; n++) if (!w.Enemies[n].Dead) _seen.Add(w.Enemies[n].Id);
            Purge(_enemies);
            _seen.Clear();
            for (int n = 0; n < w.Bullets.Count; n++) if (!w.Bullets[n].Dead) _seen.Add(w.Bullets[n].Id);
            Purge(_bullets);
            Purge(_halos);

            _seen.Clear();
            for (int n = 0; n < w.Darts.Count; n++)
            {
                BattleWorld.DartActor dart = w.Darts[n];
                if (dart.Dead) continue;
                SpriteRenderer head = Bind(_darts, dart.Id, DartOrb.Shell, dart.Pos, DartScale, 13, Color.white);
                var orb = head.GetComponent<DartOrb>();
                if (orb == null) orb = head.gameObject.AddComponent<DartOrb>();
                orb.Sync(dart);
                _seen.Add(dart.Id);
            }
            Purge(_darts);
            DartFx.Bind(_root);
            for (int n = 0; n < w.DartPops.Count; n++) DartFx.Pop(w.DartPops[n]);
            w.DartPops.Clear();
            ArrowRainView.Bind(_root);
            ArrowRainView.Sync(w.Rain);
            SyncFinale(w);
            SyncAct3(w);
            SyncAct4(w);
        }

        public const float DartScale = 0.64f;
        static readonly Color DemonTint = InkTheme.Hex("E040B8");

        // 别人挂上去的盾（墨僧、钟魔、魔化）：一面金光盾立在身前，朝向打过来的炮弹。
        // 盾兵自己那面盾画在贴图里，不再罩。
        static void PaintWard(SpriteRenderer host, EnemyActor e)
        {
            Transform t = host.transform.Find("ward");
            SpriteRenderer sr = t != null ? t.GetComponent<SpriteRenderer>() : null;
            bool on = e.Shield && e.ShieldGiven;
            Sprite art = on ? InkSprites.Load("Vfx/ward_gold") : null;
            if (!on || art == null)
            {
                if (sr != null) sr.enabled = false;
                return;
            }
            if (sr == null)
            {
                var go = new GameObject("ward");
                go.transform.SetParent(host.transform, false);
                sr = go.AddComponent<SpriteRenderer>();
            }
            sr.sprite = art;
            sr.enabled = true;
            sr.sortingOrder = host.sortingOrder + 3;
            float a = 0.9f + 0.08f * Mathf.Sin(Time.unscaledTime * 2.4f + e.Id);
            if (e.Hidden) a *= 0.4f;
            sr.color = new Color(1f, 1f, 1f, a);
            Vector3 p = host.transform.localScale;
            float bodyH = host.sprite != null ? host.sprite.bounds.size.y : e.Radius * 2.6f;
            float artH = Mathf.Max(0.01f, art.bounds.size.y);
            float local = bodyH * 0.86f / artH;
            float pulse = 1f + 0.035f * Mathf.Sin(Time.unscaledTime * 3.1f + e.Id);
            float sx = Mathf.Max(0.01f, Mathf.Abs(p.x));
            float sy = Mathf.Max(0.01f, Mathf.Abs(p.y));
            sr.transform.localScale = new Vector3(local * pulse * sy / sx, local * pulse, 1f);
            sr.transform.localPosition = new Vector3(0f, -bodyH * 0.16f, 0f);
            sr.transform.localRotation = Quaternion.identity;
        }

        // 命中白闪。原来是整只换成纯白剪影，射速快的时候敌人大半时间都是一团白，
        // 既看不出是什么怪，也看不出血条打到哪了 —— 白闪反而把最该看的东西盖了。
        // 现在本体照常画，白版只当一层会淡掉的罩子叠在上面。
        static void PaintHitFlash(SpriteRenderer host, EnemyActor e)
        {
            Transform t = host.transform.Find("hit");
            SpriteRenderer sr = t != null ? t.GetComponent<SpriteRenderer>() : null;
            float a = Mathf.Clamp01(e.HitFlash / 0.16f);
            a = Mathf.Sqrt(a);
            if (a <= 0.01f)
            {
                if (sr != null) sr.enabled = false;
                return;
            }
            if (sr == null)
            {
                var go = new GameObject("hit");
                go.transform.SetParent(host.transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localScale = Vector3.one;
                sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = host.sortingOrder + 1;
                InkFx.PaintSprite(sr, Color.white);
            }
            sr.sprite = InkSprites.Flash(e.Type);
            sr.enabled = sr.sprite != null;
            sr.color = new Color(1f, 1f, 1f, a * 0.92f);
        }

        void AccrueWash(int col, CardId id)
        {
            Color a = InkTheme.Accent(id);
            float sat = Mathf.Max(a.r, Mathf.Max(a.g, a.b)) - Mathf.Min(a.r, Mathf.Min(a.g, a.b));
            if (sat < 0.12f) return;
            Color cur = _colWash[col];
            if (cur.a < 0.02f)
            {
                a.a = 0.20f;
                _colWash[col] = a;
                return;
            }
            Color mix = Color.Lerp(cur, a, 0.45f);
            mix.a = Mathf.Min(0.48f, cur.a + 0.12f);
            _colWash[col] = mix;
        }

        void PaintWashes()
        {
            for (int c = 0; c < _washes.Count; c++)
            {
                Color col = _colWash[c];
                bool on = col.a > 0.03f;
                _washes[c].enabled = on;
                if (on)
                {
                    col.a *= 0.55f;
                    InkFx.PaintSoft(_washes[c], col);
                }
            }
        }

        static void PaintStamp(SpriteRenderer stamp, CardId id, int star)
        {
            InkVfx.Stop(stamp);
            stamp.sprite = InkArt.Heap(id, star, 128);
            // 1 星 0.88，2 星略大，3 星明显大一圈，4 星极意略再丰满一点。
            float fit = star >= 4 ? 1.07f : star >= 3 ? 1.04f : star >= 2 ? 0.96f : 0.88f;
            stamp.transform.localScale = Vector3.one * fit;
        }

        void PaintTerrain(int i, CellTerrain terr, int crystalHp, BattleWorld w, int col, int row, Vector3 pos)
        {
            SpriteRenderer tr = _terrains[i];
            if (terr == CellTerrain.Crystal && crystalHp > 0)
            {
                Sprite sp = InkSprites.Load("Ui/cell_crystal");
                if (sp == null) { tr.enabled = false; return; }
                tr.sprite = sp;
                tr.enabled = true;
                tr.sortingOrder = 5;
                float bodyW = Mathf.Max(0.01f, sp.bounds.size.x);
                float baseFit = GameConstants.CellWidth * 0.90f / bodyW;
                float pulse = 1f + 0.025f * Mathf.Sin(Time.unscaledTime * 3.6f + i);
                // 血越少越亮，快敲开时闪紫金光。
                float low = 1f - Mathf.Clamp01(crystalHp / (float)BattleWorld.CrystalMaxHp);
                tr.color = Color.Lerp(Color.white, InkTheme.GoldHi, low * 0.35f);
                tr.transform.position = pos;
                tr.transform.localScale = Vector3.one * (baseFit * pulse);
                return;
            }
            if (terr == CellTerrain.Tide)
            {
                Sprite sp = InkSprites.Load("Ui/cell_tide");
                if (sp == null) { tr.enabled = false; return; }
                tr.sprite = sp;
                tr.enabled = true;
                tr.sortingOrder = 5;
                float bodyW = Mathf.Max(0.01f, sp.bounds.size.x);
                float baseFit = GameConstants.CellWidth * 1.04f / bodyW;
                bool high = w != null && w.TideHigh;
                float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (high ? 5.2f : 2.6f) + i * 0.6f);
                tr.color = high
                    ? Color.Lerp(new Color(0.80f, 0.98f, 1f, 0.96f), Color.white, beat * 0.5f)
                    : Color.Lerp(new Color(0.95f, 0.84f, 0.62f, 0.90f), new Color(1f, 0.92f, 0.72f, 0.95f), beat * 0.4f);
                tr.transform.position = pos;
                tr.transform.localScale = Vector3.one * (baseFit * (high ? 1f + 0.025f * beat : 1f));
                return;
            }
            if (terr == CellTerrain.Furnace)
            {
                Sprite sp = InkSprites.Load("Ui/cell_furnace");
                if (sp == null) { tr.enabled = false; return; }
                tr.sprite = sp;
                tr.enabled = true;
                tr.sortingOrder = 5;
                float bodyW = Mathf.Max(0.01f, sp.bounds.size.x);
                float baseFit = GameConstants.CellWidth * 1.04f / bodyW;
                int chg = w != null ? w.FurnaceCharge[col, row] : 0;
                float frac = Mathf.Clamp01(chg / (float)(BattleWorld.FurnaceNeed - 1));
                bool ready = chg >= BattleWorld.FurnaceNeed - 1;
                float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (ready ? 8.5f : 3.0f) + i * 0.5f);
                tr.color = ready
                    ? Color.Lerp(new Color(1f, 0.92f, 0.65f, 1f), Color.white, beat * 0.6f)
                    : Color.Lerp(new Color(0.94f, 0.88f, 0.78f, 0.86f), new Color(1f, 0.96f, 0.84f, 0.98f), frac);
                tr.transform.position = pos;
                tr.transform.localScale = Vector3.one * (baseFit * (ready ? 1f + 0.035f * beat : 1f));
                return;
            }
            if (terr == CellTerrain.Nexus)
            {
                Sprite sp = InkSprites.Load("Ui/cell_nexus");
                if (sp == null) { tr.enabled = false; return; }
                tr.sprite = sp;
                tr.enabled = true;
                tr.sortingOrder = 5;
                float bodyW = Mathf.Max(0.01f, sp.bounds.size.x);
                float baseFit = GameConstants.CellWidth * 1.04f / bodyW;
                float glow = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 3.4f + i * 0.8f);
                tr.color = new Color(0.95f, 0.98f, 1f, glow);
                tr.transform.position = pos;
                tr.transform.localScale = Vector3.one * baseFit;
                return;
            }
            if (terr == CellTerrain.Inkwell || terr == CellTerrain.Stele)
            {
                Sprite sp = InkSprites.Load("Ui/cell_inkwell");
                if (sp == null) { tr.enabled = false; return; }
                tr.sprite = sp;
                tr.enabled = true;
                tr.sortingOrder = 5;
                float bodyW = Mathf.Max(0.01f, sp.bounds.size.x);
                float baseFit = GameConstants.CellWidth * 1.04f / bodyW;
                if (terr == CellTerrain.Inkwell)
                {
                    float glow = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 2.8f + i * 0.7f);
                    tr.color = new Color(1f, 0.97f, 0.88f, glow);
                }
                else
                {
                    tr.color = new Color(0.55f, 0.94f, 0.86f, 0.88f);
                }
                tr.transform.position = pos;
                tr.transform.localScale = Vector3.one * baseFit;
                return;
            }
            tr.enabled = false;
        }

        static void PaintZi(SpriteRenderer stamp, CardId id, bool sleep)
        {
            Transform t = stamp.transform.Find("zi");
            TextMesh tm = t != null ? t.GetComponent<TextMesh>() : null;
            bool need = id != CardId.None && InkSprites.Heap(id) == null;
            if (!need)
            {
                if (tm != null) tm.gameObject.SetActive(false);
                return;
            }
            if (tm == null)
            {
                var go = new GameObject("zi");
                go.transform.SetParent(stamp.transform, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localScale = Vector3.one;
                tm = go.AddComponent<TextMesh>();
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.characterSize = 0.08f;
                tm.fontSize = 64;
                tm.font = Font.CreateDynamicFontFromOSFont(new[] { "PingFang SC", "Heiti SC", "STHeiti", "Songti SC" }, 64);
                if (tm.font != null) tm.GetComponent<MeshRenderer>().material = tm.font.material;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sortingOrder = 4;
            }
            tm.gameObject.SetActive(true);
            tm.text = CardCatalog.Get(id).Name;
            Color ink = CardCatalog.Get(id).Wake == CardWake.WordPart ? InkTheme.Word : InkTheme.Ink;
            tm.color = sleep ? new Color(ink.r, ink.g, ink.b, 0.5f) : ink;
        }

        // 方块色标，不做成圆章，免得读成金币。1 星是生蜂蜜黄，往上越亮、越大。
        static readonly Color Honey = new Color(0.93f, 0.72f, 0.32f, 1f);
        static readonly Color HoneyMid = new Color(0.96f, 0.58f, 0.12f, 1f);
        static readonly Color HoneyApex = InkTheme.Hex("FF5E2B");

        // 右上角方块是星级，星越高方块越大越亮。下面的槽：常驻字一整条茶叶绿，每发都生效；
        // 蓄力字按「过 N 发」分成 N 段，满格是茶叶绿，空格是淡青瓷。
        void PaintGlint(int i, Color glint)
        {
            SpriteRenderer g = _glints[i];
            if (glint.a <= 0.01f)
            {
                g.enabled = false;
                return;
            }
            g.sprite = _stamps[i].sprite;
            g.enabled = true;
            g.color = glint;
        }

        void PaintMark(int i, SpriteRenderer stamp, CardId id, int star, bool sleep, int charged, int need, float pop)
        {
            Bounds card = stamp.bounds;
            float half = Mathf.Min(card.extents.x, card.extents.y);
            half = Mathf.Min(half, GameConstants.CellWidth * 0.40f);
            Vector3 c = card.center;

            float margin = half * 2f * 0.08f;
            float rest = half * 2f * (star >= 4 ? 0.30f : star >= 3 ? 0.26f : star >= 2 ? 0.22f : 0.17f);
            float badge = rest * pop;
            var bp = new Vector3(
                c.x + half - margin - rest * 0.5f,
                c.y + half - margin - rest * 0.5f,
                0f);
            SpriteRenderer plate = _plates[i];
            plate.enabled = true;
            Color honey = star >= 4 ? HoneyApex : star >= 3 ? InkTheme.GoldHi : star >= 2 ? HoneyMid : Honey;
            if (star >= 4 && !sleep)
                honey = Color.Lerp(HoneyApex, InkTheme.GoldHi,
                    0.45f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.8f + i)));
            else if (star >= 3 && !sleep)
                honey = Color.Lerp(InkTheme.Gold, InkTheme.GoldHi,
                    0.62f + 0.38f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f + i)));
            if (sleep) honey.a = 0.4f;
            plate.color = honey;
            plate.transform.position = bp;
            plate.transform.localScale = Vector3.one * badge;

            TextMesh rank = _ranks[i];
            rank.gameObject.SetActive(true);
            rank.text = star.ToString();
            rank.characterSize = badge * 0.13f;
            Color ink = star >= 4 && !sleep ? Color.white : InkTheme.Ink;
            if (sleep) ink.a = 0.45f;
            rank.color = ink;
            rank.transform.position = bp;

            int segs;
            int filled;
            bool metering;
            if (CardCatalog.Get(id).Wake == CardWake.Always)
            {
                segs = 1;
                filled = 1;
                metering = false;
            }
            else if (need > 0)
            {
                segs = Mathf.Clamp(need, 1, PipN);
                filled = Mathf.Clamp(charged, 0, segs);
                metering = true;
            }
            else
            {
                segs = Mathf.Clamp(CardCatalog.ChargeNeed(id, star), 1, PipN);
                filled = 0;
                metering = false;
            }

            if (metering && _pipWas[i] > 0 && filled < _pipWas[i])
                _pipFlash[i] = 0.28f;
            if (metering && filled > _pipWas[i])
                _pipTick[i] = 0.2f;
            _pipWas[i] = metering ? filled : 0;
            if (_pipFlash[i] > 0f) _pipFlash[i] -= Time.unscaledDeltaTime;
            if (_pipTick[i] > 0f) _pipTick[i] -= Time.unscaledDeltaTime;
            bool burst = _pipFlash[i] > 0f;
            float tick = Mathf.Clamp01(_pipTick[i] / 0.2f);

            float width = half * 2f * 0.76f;
            float gap = segs > 1 ? width * 0.06f : 0f;
            float segW = (width - gap * (segs - 1)) / segs;
            float left = c.x - width * 0.5f;
            float h = half * 2f * (burst ? 0.09f : 0.07f);
            float y = c.y - half + margin + h * 0.5f;
            for (int p = 0; p < PipN; p++)
            {
                SpriteRenderer sr = _pips[i * PipN + p];
                if (p >= segs)
                {
                    sr.enabled = false;
                    continue;
                }
                bool on = burst || p < filled;
                Color col = on ? (burst ? InkTheme.AccelMid : InkTheme.Accel) : InkTheme.AccelHi;
                if (sleep) col.a = on ? 0.4f : 0.22f;
                sr.enabled = true;
                // 刚攒上的那一段鼓一下，看得出「这一发算进去了」。
                float grow = !burst && p == filled - 1 ? 1f + 0.9f * tick : 1f;
                if (grow > 1f) col = Color.Lerp(col, Color.white, 0.45f * tick);
                sr.color = col;
                sr.transform.position = new Vector3(left + p * (segW + gap), y, 0f);
                sr.transform.localScale = new Vector3(segW * (1f + 0.15f * (grow - 1f)), h * grow / InkFx.PillH, 1f);
            }
        }

        void HideMark(int i)
        {
            _plates[i].enabled = false;
            _ranks[i].gameObject.SetActive(false);
            _pipFlash[i] = 0f;
            _pipTick[i] = 0f;
            _pipWas[i] = 0;
            for (int p = 0; p < PipN; p++)
                _pips[i * PipN + p].enabled = false;
        }

        void PaintStudy(int i, int level, bool trial, bool sleep)
        {
            if (level <= 0)
            {
                HideStudy(i);
                return;
            }
            StudyCatalog.Tier tier = StudyCatalog.TierOf(level);
            Color hue = trial ? InkTheme.Teal : StudyCatalog.TierColor(tier);
            Bounds card = _stamps[i].bounds;
            float half = Mathf.Min(Mathf.Min(card.extents.x, card.extents.y), GameConstants.CellWidth * 0.40f);
            Vector3 c = card.center;
            float t = Time.unscaledTime;
            float beat = tier >= StudyCatalog.Tier.Purple && !sleep ? 0.5f + 0.5f * Mathf.Sin(t * 2.8f + i * 0.7f) : 0f;
            float dim = sleep ? 0.4f : 1f;

            SpriteRenderer glow = _studyGlows[i];
            glow.enabled = tier >= StudyCatalog.Tier.Blue && !sleep;
            if (glow.enabled)
            {
                float a = tier == StudyCatalog.Tier.Gold ? 0.62f : tier == StudyCatalog.Tier.Purple ? 0.48f : 0.3f;
                Color g = hue;
                g.a = a * (0.75f + 0.25f * beat);
                InkFx.PaintAdd(glow, g);
                glow.transform.position = c;
                glow.transform.localScale = Vector3.one * half * 2f * (1.55f + 0.18f * beat);
            }

            SpriteRenderer frame = _studyFrames[i];
            frame.enabled = true;
            Color fc = hue;
            if (tier == StudyCatalog.Tier.Gold && !sleep)
                fc = Color.Lerp(hue, Color.white, 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 4.2f + i)));
            fc.a = dim;
            frame.color = fc;
            frame.transform.position = c;
            frame.transform.localScale = Vector3.one * half * 2f * (1.1f + 0.03f * beat);

            float side = half * 2f;
            float tagW = side * (level >= 10 ? 0.5f : 0.42f);
            float tagH = side * 0.22f;
            var tp = new Vector3(c.x - half - side * 0.02f + tagW * 0.5f, c.y + half + side * 0.02f - tagH * 0.5f, 0f);
            SpriteRenderer tag = _studyTags[i];
            tag.enabled = true;
            Color tc = trial ? InkTheme.Teal : StudyCatalog.TierDeep(tier);
            tc.a = dim;
            tag.color = tc;
            tag.transform.position = tp;
            tag.transform.localScale = new Vector3(tagW, tagH, 1f);

            TextMesh lv = _studyLv[i];
            lv.gameObject.SetActive(true);
            lv.text = (trial ? "试" : "Lv") + level;
            lv.characterSize = tagH * 0.11f;
            lv.color = new Color(1f, 1f, 1f, dim);
            lv.transform.position = tp;

            SpriteRenderer spark = _studySparks[i];
            spark.enabled = tier == StudyCatalog.Tier.Gold && !sleep;
            if (spark.enabled)
            {
                // 沿品质框绕圈跑的一颗亮星。
                float k = Mathf.Repeat(t * 0.45f + i * 0.13f, 1f) * 4f;
                float e = half * 1.1f;
                int edge = (int)k;
                float f = k - edge;
                Vector2 o = edge == 0 ? new Vector2(-e + 2f * e * f, e)
                    : edge == 1 ? new Vector2(e, e - 2f * e * f)
                    : edge == 2 ? new Vector2(e - 2f * e * f, -e)
                    : new Vector2(-e, -e + 2f * e * f);
                spark.transform.position = c + (Vector3)o;
                spark.transform.localScale = Vector3.one * side * (0.32f + 0.08f * Mathf.Sin(t * 11f + i));
                InkFx.PaintAdd(spark, new Color(1f, 0.93f, 0.7f, 0.95f));
            }
        }

        void HideStudy(int i)
        {
            _studyGlows[i].enabled = false;
            _studyFrames[i].enabled = false;
            _studyTags[i].enabled = false;
            _studyLv[i].gameObject.SetActive(false);
            _studySparks[i].enabled = false;
        }

        void PaintHalo(BulletActor b, float level)
        {
            if (level < 1f)
            {
                if (_halos.TryGetValue(b.Id, out SpriteRenderer old)) old.enabled = false;
                return;
            }
            StudyCatalog.Tier tier = StudyCatalog.TierOf(Mathf.RoundToInt(level));
            float a = tier == StudyCatalog.Tier.Gold ? 0.75f : tier == StudyCatalog.Tier.Purple ? 0.6f : tier == StudyCatalog.Tier.Blue ? 0.48f : 0.36f;
            float flick = 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 14f + b.Id);
            float size = (0.5f + 0.035f * level) * flick;
            Color hue = StudyCatalog.TierColor(tier);
            hue.a = a;
            SpriteRenderer halo = Bind(_halos, b.Id, InkFx.SoftDisc(), b.Pos, size, 5, hue);
            InkFx.PaintAdd(halo, hue);
        }

        static Sprite _frame;
        static Sprite StudyFrame()
        {
            if (_frame != null) return _frame;
            const int n = 96;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float rad = n * 0.18f;
            float band = n * 0.055f;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = RoundBox(x + 0.5f, y + 0.5f, 1.2f, 1.2f, n - 1.2f, n - 1.2f, rad);
                float a = Mathf.Clamp01(Mathf.Min(0.5f - d, d + band + 0.5f));
                // 内侧再晕一层淡色，框不是一根死线。
                float inner = Mathf.Clamp01(1f - (-d - band) / (n * 0.09f)) * 0.35f;
                px[y * n + x] = new Color(1f, 1f, 1f, d > -band ? a : Mathf.Max(a, inner));
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            _frame = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return _frame;
        }

        TextMesh MakeRank()
        {
            var go = new GameObject("rank");
            go.transform.SetParent(_root, false);
            var tm = go.AddComponent<TextMesh>();
            tm.font = UiKit.FontBold;
            tm.fontSize = 72;
            tm.characterSize = 0.03f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = InkTheme.Ink;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sortingOrder = 5;
            if (tm.font != null) mr.material = tm.font.material;
            go.SetActive(false);
            return tm;
        }

        static Sprite _plate;
        static Sprite LevelPlate()
        {
            if (_plate != null) return _plate;
            const int n = 48;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float rad = n * 0.22f;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = RoundBox(x + 0.5f, y + 0.5f, 1.2f, 1.2f, n - 2.2f, n - 2.2f, rad);
                px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.9f - d));
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            _plate = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return _plate;
        }

        static float RoundBox(float px, float py, float x0, float y0, float x1, float y1, float rad)
        {
            float cx = (x0 + x1) * 0.5f;
            float cy = (y0 + y1) * 0.5f;
            float hx = (x1 - x0) * 0.5f - rad;
            float hy = (y1 - y0) * 0.5f - rad;
            float dx = Mathf.Abs(px - cx) - hx;
            float dy = Mathf.Abs(py - cy) - hy;
            float ax = Mathf.Max(dx, 0f);
            float ay = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay) + Mathf.Min(Mathf.Max(dx, dy), 0f) - rad;
        }

        SpriteRenderer Bind(Dictionary<int, SpriteRenderer> map, int id, Sprite sprite, Vector2 pos, float scale, int order, Color color)
        {
            if (!map.TryGetValue(id, out SpriteRenderer sr))
            {
                sr = Make("actor", sprite, Vector3.zero, scale);
                sr.sortingOrder = order;
                map[id] = sr;
            }
            sr.enabled = true;
            sr.sprite = sprite;
            sr.color = color;
            sr.transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.transform.localScale = Vector3.one * scale;
            return sr;
        }

        void Purge(Dictionary<int, SpriteRenderer> map)
        {
            var drop = new List<int>();
            foreach (var kv in map)
            {
                if (_seen.Contains(kv.Key)) continue;
                Object.Destroy(kv.Value.gameObject);
                drop.Add(kv.Key);
            }
            for (int i = 0; i < drop.Count; i++) map.Remove(drop[i]);
        }

        SpriteRenderer Make(string name, Sprite sprite, Vector3 pos, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 2;
            return sr;
        }

        // 拿着铲子时，没开的格子淡淡亮出来，好让人点。
        public void ShowClosedCells(BattleWorld w)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.4f);
            int i = 0;
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++, i++)
            {
                if (w.IsOpen(c, r)) continue;
                _grid[i].enabled = true;
                _grid[i].color = new Color(1f, 1f, 1f, Mathf.Lerp(0.32f, 0.7f, pulse));
                var hint = _hints[i];
                hint.enabled = true;
                hint.transform.position = _grid[i].transform.position;
                float s = GameConstants.CellWidth * (1f + 0.08f * pulse);
                hint.transform.localScale = new Vector3(s, s, 1f);
                hint.color = new Color(1f, 1f, 1f, 0.35f + 0.45f * pulse);
            }
        }

        // 手里拿着字时，每个能放的格子外圈黑框一起闪，空格闪得更明显。
        public void HighlightCell(int col, int row, bool empty)
        {
            int i = col * GameConstants.Rows + row;
            if (i < 0 || i >= _hints.Count || !_grid[i].enabled) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.4f);
            var hint = _hints[i];
            hint.enabled = true;
            hint.transform.position = _grid[i].transform.position;
            float grow = empty ? 0.12f : 0.05f;
            float s = GameConstants.CellWidth * (1f + grow * pulse);
            hint.transform.localScale = new Vector3(s, s, 1f);
            float a = empty ? pulse : Mathf.Lerp(0.28f, 0.72f, pulse);
            hint.color = new Color(1f, 1f, 1f, a);
            if (empty)
                _grid[i].color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.4f, pulse));
        }

        public void Dispose()
        {
            if (_root != null) Object.Destroy(_root.gameObject);
            ShotSparks.Clear();
        }
    }
}
