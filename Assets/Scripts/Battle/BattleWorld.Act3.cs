using System.Collections.Generic;
using UnityEngine;

namespace InkLine
{
    public enum Act3TargetKind
    {
        MirrorEye,
        StarOrb,
        CelestialSeal
    }

    // 第十七～十九章首领召唤的可击破机关靶标（破镜阵眼 / 坠星靶标 / 天劫星印）。
    public sealed class Act3TargetActor
    {
        public int Id;
        public int OwnerId;
        public Act3TargetKind Kind;
        public int Col;
        public Vector2 Pos;
        public float FallSpeed;
        public int Hp;
        public int MaxHp;
        public float Timer;
        public float MaxTimer;
        public float Flash;
    }

    // 九霄神雷（天 + 罚 + 雷）落点残留的紫电雷池：持续电击并麻痹踏入其中的敌军。
    public sealed class ThunderPoolActor
    {
        public int Id;
        public Vector2 Pos;
        public float Radius;
        public float Dps;
        public float Left;
        public float MaxLeft;
        public float TickCd;
    }

    // 第十七章（昆仑）、第十八章（星河）、第十九章（天阙）专属机制：
    // 新字「镜」、新词「天罚」、新秘卷「惊鸿镜」、三字诀「破军星陨」「九霄神雷」、
    // 活棋盘「星璇共鸣格」，以及「符卫」「踏星卫」「玄镜仙官」「司命星君」「昊天墨圣」。
    public sealed partial class BattleWorld
    {
        public readonly List<Act3TargetActor> Act3Targets = new List<Act3TargetActor>();
        public readonly List<ThunderPoolActor> ThunderPools = new List<ThunderPoolActor>();
        readonly float[,] _nexusCd = new float[GameConstants.Columns, GameConstants.Rows];

        float _nexusFloatCd;
        float _mirrorWardFloatCd;
        bool _nexusTaught;
        bool _mirrorTaught;
        bool _starTaught;
        bool _celestialTaught;
        int _mirrorSideToggle;

        void BeginAct3()
        {
            Act3Targets.Clear();
            ThunderPools.Clear();
            _nexusFloatCd = 0f;
            _mirrorWardFloatCd = 0f;
            _nexusTaught = false;
            _mirrorTaught = false;
            _starTaught = false;
            _celestialTaught = false;
            _mirrorSideToggle = 0;
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
                _nexusCd[c, r] = 0f;
        }

        void RefreshAct3Col(int col, bool tian, int tianS, bool fa, int faS)
        {
            if (tian && fa && _word[col] == WordId.None)
            {
                _word[col] = WordId.HeavenPunish;
                _wordStar[col] = Mathf.Max(tianS, faS);
            }
        }

        int ColumnBestStar(int col, CardId id)
        {
            int best = 0;
            if (col < 0 || col >= GameConstants.Columns || Grid == null) return 0;
            for (int r = 0; r < OpenRows; r++)
                if (Open[col, r] && Grid[col, r] == id)
                    best = Mathf.Max(best, EffectiveStar(col, r));
            return best;
        }

        void TickAct3(float dt)
        {
            if (_nexusFloatCd > 0f) _nexusFloatCd -= dt;
            if (_mirrorWardFloatCd > 0f) _mirrorWardFloatCd -= dt;

            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
                if (_nexusCd[c, r] > 0f) _nexusCd[c, r] = Mathf.Max(0f, _nexusCd[c, r] - dt);

            // 轮询破镜阵眼 / 坠星 / 天劫星印
            for (int i = Act3Targets.Count - 1; i >= 0; i--)
            {
                Act3TargetActor t = Act3Targets[i];
                if (!HasLiveEnemy(t.OwnerId))
                {
                    Act3Targets.RemoveAt(i);
                    Bursts.Add(new FxBurst { Pos = t.Pos, Kind = HitFx.Ice, Tint = InkTheme.GoldHi, Scale = 0.85f });
                    continue;
                }
                if (t.Flash > 0f) t.Flash = Mathf.Max(0f, t.Flash - dt);
                t.Timer -= dt;
                if (t.FallSpeed > 0f)
                {
                    t.Pos.y -= t.FallSpeed * dt;
                    if (t.Pos.y <= FieldLayout.GridTop + 0.12f)
                    {
                        Act3Targets.RemoveAt(i);
                        ApplyColumnDust(t.Col, 3.0f);
                        Bursts.Add(new FxBurst { Pos = t.Pos, Kind = HitFx.Ice, Tint = InkTheme.IceHi, Scale = 1.15f });
                        continue;
                    }
                }
                if (t.Timer <= 0f)
                {
                    Act3Targets.RemoveAt(i);
                    if (t.Kind == Act3TargetKind.CelestialSeal)
                    {
                        ApplyColumnDust(t.Col, 2.6f);
                        Bursts.Add(new FxBurst { Pos = t.Pos, Kind = HitFx.Thunder, Tint = InkTheme.Violet, Scale = 1.1f });
                    }
                }
            }

            // 轮询九霄神雷紫电雷池
            for (int i = ThunderPools.Count - 1; i >= 0; i--)
            {
                ThunderPoolActor p = ThunderPools[i];
                p.Left -= dt;
                if (p.Left <= 0f)
                {
                    ThunderPools.RemoveAt(i);
                    continue;
                }
                p.TickCd -= dt;
                if (p.TickCd > 0f) continue;
                p.TickCd = 0.48f;
                float tickDmg = Mathf.Max(1f, p.Dps * 0.48f);
                bool zapped = false;
                for (int k = 0; k < Enemies.Count; k++)
                {
                    EnemyActor e = Enemies[k];
                    if (e.Dead || e.Doom > 0f || e.Hidden) continue;
                    float reach = p.Radius + e.Radius;
                    if ((e.Pos - p.Pos).sqrMagnitude > reach * reach) continue;
                    if (e.Shield)
                    {
                        e.Shield = false;
                        e.ShieldGiven = false;
                        OnRuneShieldBroken(e);
                        e.HitFlash = 0.14f;
                        ShowFloat(e.Pos + Vector2.up * 0.18f, "挡", InkTheme.Ink, 0.88f);
                        continue;
                    }
                    float vuln = e.VulnTime > 0f ? 1f + e.Vuln : 1f;
                    float ward = Mathf.Min(WardCap, WardPercent * 0.01f + e.Ward);
                    float finalDmg = Mathf.Max(1f, tickDmg * vuln * (1f - ward));
                    float prevHp = e.Hp;
                    e.Hp -= finalDmg;
                    NoteDarumaHit(e, prevHp);
                    e.HitFlash = 0.14f;
                    ApplyHard(e, StatusKind.Stun, 0.28f, 0f);
                    ShowDamage(e, finalDmg, InkTheme.ThunderHi, 0.95f, false, 81);
                    if (!zapped)
                    {
                        zapped = true;
                        Bursts.Add(new FxBurst { Pos = e.Pos, Kind = HitFx.Thunder, Tint = InkTheme.ThunderHi, Scale = 0.78f });
                    }
                    if (e.Hp <= 0f) Kill(e, null);
                }
            }
        }

        bool HasLiveEnemy(int id)
        {
            for (int i = 0; i < Enemies.Count; i++)
                if (Enemies[i].Id == id && !Enemies[i].Dead) return true;
            return false;
        }

        // 星璇共鸣格：炮弹穿过此格时，激发盘面上配对的另一枚星璇格齐射一发星璇幻弹！
        // 双格镶字越多共鸣越强（空盘 50% -> 单侧镶字 68% -> 双侧镶字 85%），被浮墨蒙住时暂时失灵。
        void CheckNexusPass(BulletActor b, int col, int row)
        {
            if (!b.Mother || b.Ghost || row < 0 || row >= GameConstants.Rows) return;
            if (!Open[col, row] || Terrain[col, row] != CellTerrain.Nexus || DustTimer[col, row] > 0f) return;
            int bit = 1 << (col * GameConstants.Rows + row);
            if ((b.NexusMask & bit) != 0 || _nexusCd[col, row] > 0f) return;

            // 寻找另一枚开启且未被浮墨蒙蔽的星璇共鸣格（若有多个则按炮弹序号轮转）。
            int matchCount = 0;
            int tc = -1, tr = -1;
            int pickOffset = b.Id;
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
            {
                if ((c == col && r == row) || Terrain[c, r] != CellTerrain.Nexus || !Open[c, r] || DustTimer[c, r] > 0f) continue;
                if (matchCount == 0 || ((pickOffset + matchCount) % (matchCount + 1) == 0))
                {
                    tc = c;
                    tr = r;
                }
                matchCount++;
            }
            if (tc < 0) return;

            b.NexusMask |= bit;
            _nexusCd[col, row] = 0.32f;

            Vector2 fromPos = FieldLayout.CellPos(col, row);
            Vector2 twinPos = FieldLayout.CellPos(tc, tr);
            BulletActor twin = FireBullet(twinPos + Vector2.up * 0.12f, Vector2.up);
            twin.Mother = false;
            twin.Ghost = true;
            twin.GhostArmed = true;
            twin.NextRow = OpenRows;

            int inlaid = 0;
            if (Grid != null)
            {
                if (Grid[col, row].HasValue) inlaid++;
                if (Grid[tc, tr].HasValue) inlaid++;
                for (int r = 0; r < OpenRows; r++)
                {
                    if (Open[col, r] && Grid[col, r].HasValue && Grid[col, r].Value != CardId.Split && Grid[col, r].Value != CardId.Shadow)
                    {
                        CardId cid = Grid[col, r].Value;
                        if (CardCatalog.Get(cid).Wake == CardWake.Always && DustTimer[col, r] <= 0f)
                            ApplyMod(twin, cid, EffectiveStar(col, r));
                    }
                }
                for (int r = 0; r < OpenRows; r++)
                {
                    if (Open[tc, r] && Grid[tc, r].HasValue && Grid[tc, r].Value != CardId.Split && Grid[tc, r].Value != CardId.Shadow)
                    {
                        CardId tid = Grid[tc, r].Value;
                        if (CardCatalog.Get(tid).Wake == CardWake.Always && DustTimer[tc, r] <= 0f)
                            ApplyMod(twin, tid, EffectiveStar(tc, r));
                    }
                }
            }
            SignaturePairs.Tune(twin.Mods);
            float nexusShare = inlaid >= 2 ? 0.85f : inlaid == 1 ? 0.68f : 0.50f;
            twin.Mods.Decay *= nexusShare;
            twin.Mods.AddDamage *= nexusShare;
            twin.Mods.ScalePowers(nexusShare, StatusKind.None);
            twin.Mods.MirrorShare *= nexusShare;
            if (twin.Mods.Color.r + twin.Mods.Color.g + twin.Mods.Color.b < 0.15f)
                twin.Mods.Color = InkTheme.Hex("5CE1E6");

            Arcs.Add(new ArcFx { A = fromPos, B = twinPos, Tint = InkTheme.Hex("5CE1E6") });
            Beat(CellBeat.Pass, tc, tr);
            if (!_nexusTaught)
            {
                _nexusTaught = true;
                ShowToast("星璇共鸣：跨列齐射幻弹，双格镶字威力倍增！", 2.4f);
            }
            if (_nexusFloatCd <= 0f)
            {
                _nexusFloatCd = 2.4f;
                ShowFloat(twinPos + Vector2.up * 0.34f, inlaid >= 2 ? "双星满鸣！" : "星璇共鸣！", InkTheme.Hex("5CE1E6"), 0.96f);
            }
        }

        // 「镜」：首次命中敌人时，向斜前方折射弹出一枚继承本列词条的镜影分身弹。
        // 水镜（水+镜）：命中处爆强减速水纹并向另一邻列多折射 1 枚 45% 伤水镜分弹。
        // 镜花诛心（秒+杀+镜）：折射 2 枚全部继承秒杀斩杀线的冰绯镜影弹！
        void SpawnMirrorRefract(BulletActor src, EnemyActor hit)
        {
            float share = src.Mods.MirrorShare;
            if (share <= 0f || hit == null) return;
            src.Mods.MirrorShare = 0f;

            if (src.Mods.WaterMirror)
            {
                PairPop(PairFx.WaterMirror, hit.Pos, 1.35f);
                const float wr = 1.25f;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    EnemyActor other = Enemies[i];
                    if (other.Dead || other.Doom > 0f || other.Hidden) continue;
                    if ((other.Pos - hit.Pos).sqrMagnitude > (wr + other.Radius) * (wr + other.Radius)) continue;
                    other.Slow = Mathf.Min(other.Slow, 0.52f);
                    other.SlowTime = Mathf.Max(other.SlowTime, 2.0f);
                    BreakTideSubmerge(other);
                }
            }

            Vector2 dir = PickMirrorRefractDir(hit);
            SpawnOneMirrorBolt(src, hit, dir, share, src.Mods.MirrorExecute);

            if (src.Mods.WaterMirror || src.Mods.MirrorExecute)
            {
                Vector2 dir2 = new Vector2(-dir.x, dir.y);
                if (Mathf.Abs(dir2.x) < 0.25f) dir2 = (Quaternion.Euler(0f, 0f, 30f) * Vector2.up).normalized;
                float share2 = src.Mods.MirrorExecute ? share : 0.45f;
                SpawnOneMirrorBolt(src, hit, dir2.normalized, share2, src.Mods.MirrorExecute);
            }
        }

        void SpawnOneMirrorBolt(BulletActor src, EnemyActor hit, Vector2 dir, float share, bool keepExecute)
        {
            BulletActor clone = FireBullet(hit.Pos + dir * 0.20f, dir);
            clone.Mods.CopyFrom(src.Mods);
            clone.Mother = false;
            clone.Ghost = true;
            clone.GhostArmed = true;
            clone.MirrorBounce = true;
            clone.NextRow = OpenRows;
            clone.HitIds.Add(hit.Id);
            clone.Vel = dir * Mathf.Max(GameConstants.BulletSpeed, src.Vel.magnitude);

            clone.Mods.Decay *= share;
            clone.Mods.AddDamage *= share;
            clone.Mods.MirrorShare = 0f;
            clone.Mods.GhostShare = 0f;
            clone.Mods.SweepCols = 0;
            clone.Mods.HeavenMul = 0f;
            clone.Mods.ExplodeR = 0f;
            clone.Mods.Pierce = 0;
            clone.Mods.StarMeteor = false;
            clone.Mods.Crush = 0f;
            clone.Mods.SeaCrush = false;
            clone.Mods.CleaveLeft = 0;
            clone.Mods.ChainCleave = false;
            if (!keepExecute)
            {
                clone.Mods.Word = WordId.None;
                clone.Mods.InstantKill = false;
            }
            else
            {
                clone.Mods.Word = WordId.InstantKill;
                clone.Mods.WordLook = WordId.InstantKill;
                clone.Mods.InstantKill = true;
            }

            if (src.Mods.ShockMirror)
            {
                // 惊鸿镜（镜 + 雷）：折射弹必定触发雷暴短晕，电弧连带 +1！
                clone.Mods.AddStatus(new StatusHit
                {
                    Kind = StatusKind.Stun,
                    Time = Mathf.Max(0.75f, clone.Mods.StatusTime(StatusKind.Stun)),
                    Radius = 1.65f,
                    Chain = 3
                });
                Bursts.Add(new FxBurst { Pos = hit.Pos, Kind = HitFx.Thunder, Tint = InkTheme.ThunderHi, Scale = 0.92f });
            }
            else
            {
                Bursts.Add(new FxBurst { Pos = hit.Pos, Kind = HitFx.Ice, Tint = keepExecute ? InkTheme.Heart : InkTheme.IceHi, Scale = 0.82f });
            }
        }

        Vector2 PickMirrorRefractDir(EnemyActor hit)
        {
            // 优先朝侧前方的破镜阵眼 / 坠星 / 天劫星印或邻列敌群折射！
            Vector2 bestTarget = Vector2.zero;
            float bestScore = float.MaxValue;
            for (int i = 0; i < Act3Targets.Count; i++)
            {
                Act3TargetActor t = Act3Targets[i];
                if (t.Pos.y < hit.Pos.y - 0.8f) continue;
                float d = (t.Pos - hit.Pos).sqrMagnitude * 0.45f;
                if (d > 0.05f && d < bestScore) { bestScore = d; bestTarget = t.Pos; }
            }
            for (int i = 0; i < Act4Targets.Count; i++)
            {
                Act4TargetActor t = Act4Targets[i];
                if (t.Pos.y < hit.Pos.y - 0.8f) continue;
                float d = (t.Pos - hit.Pos).sqrMagnitude * 0.45f;
                if (d > 0.05f && d < bestScore) { bestScore = d; bestTarget = t.Pos; }
            }
            if (bestScore >= float.MaxValue)
            {
                for (int i = 0; i < Enemies.Count; i++)
                {
                    EnemyActor e = Enemies[i];
                    if (e.Dead || e.Hidden || e.Id == hit.Id || e.Pos.y < hit.Pos.y - 0.45f) continue;
                    if (Mathf.Abs(e.Pos.x - hit.Pos.x) < 0.35f) continue;
                    float d = (e.Pos - hit.Pos).sqrMagnitude;
                    if (d < bestScore) { bestScore = d; bestTarget = e.Pos; }
                }
            }
            if (bestScore < float.MaxValue)
            {
                Vector2 raw = (bestTarget - hit.Pos).normalized;
                if (raw.y < 0.42f) raw = new Vector2(Mathf.Sign(raw.x == 0f ? 1f : raw.x) * 0.82f, 0.57f).normalized;
                return raw;
            }
            _mirrorSideToggle = 1 - _mirrorSideToggle;
            int col = FieldLayout.ColumnAtX(hit.Pos.x);
            float sign = col <= 0 ? 1f : col >= GameConstants.Columns - 1 ? -1f : (_mirrorSideToggle == 0 ? 1f : -1f);
            return (Quaternion.Euler(0f, 0f, -sign * 28f) * Vector2.up).normalized;
        }

        // 「破军星陨」（金 + 破 + 重）：重击蓄满命中时震爆周围一圈敌人并挂满破防！
        void StrikeStarMeteor(BulletActor b, EnemyActor hit)
        {
            ShotMods m = b.Mods;
            if (!m.StarMeteor || hit == null) return;
            const float radius = 1.55f;
            int breakStar = Mathf.Max(1, m.Star(CardId.Break));
            float vulnPower = Mathf.Max(0.28f, GlyphTable.Get(CardId.Break).Power.At(breakStar) * (1f + SealFierce(CardId.Break)));
            float vulnTime = Mathf.Max(3.5f, GlyphTable.Get(CardId.Break).Time.At(breakStar) * (1f + SealLast(CardId.Break)));
            float shockDmg = (m.BaseDamage * m.MulDamage + m.AddDamage) * m.FinalMul * StudyMul(m) * 0.72f;

            ShowFloat(hit.Pos + Vector2.up * 0.40f, "破军星陨！", InkTheme.GoldHi, 1.32f);
            Bursts.Add(new FxBurst { Pos = hit.Pos, Kind = HitFx.Heavy, Tint = InkTheme.GoldHi, Scale = 1.65f });
            AudioBus.HitHeavy();
            AddShake(0.22f);

            hit.Vuln = Mathf.Max(hit.Vuln, vulnPower);
            hit.VulnTime = Mathf.Max(hit.VulnTime, vulnTime);

            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor other = Enemies[i];
                if (other.Dead || other.Doom > 0f || other.Hidden || other.Id == hit.Id) continue;
                float reach = radius + other.Radius;
                if ((other.Pos - hit.Pos).sqrMagnitude > reach * reach) continue;
                if (other.Shield)
                {
                    other.Shield = false;
                    other.ShieldGiven = false;
                    OnRuneShieldBroken(other);
                }
                other.Vuln = Mathf.Max(other.Vuln, vulnPower);
                other.VulnTime = Mathf.Max(other.VulnTime, vulnTime);
                ResolveHit(other, m, b, HitSource.Echo, shockDmg);
            }

            DamageAct3TargetsInArea(hit.Pos, radius + 0.35f, 2, b);
            DamageAct4TargetsInArea(hit.Pos, radius + 0.35f, 2, b);
        }

        // 「天罚」（天 + 罚）与三字诀「九霄神雷」（天 + 罚 + 雷）：
        // 主目标破盾、巨剑倍率与已损生命斩杀已在 ResolveHit 标准管线内一并结算；
        // 此处负责劈落巨剑演出、周身十字落雷溅射，以及九霄神雷的残留紫电雷池。
        void StrikeHeavenPunish(BulletActor b, EnemyActor hit)
        {
            ShotMods m = b.Mods;
            if (m.HeavenMul <= 0f || hit == null) return;

            WordHits.Add(new WordHit
            {
                Word = WordId.HeavenPunish,
                Target = hit,
                From = b.Pos,
                Step = m.NineThunder ? 1 : 0
            });
            AudioBus.Spell(m.NineThunder ? 0.88f : 1.04f);
            AudioBus.Zap();
            AddShake(m.NineThunder ? 0.30f : 0.20f);
            ShowFloat(hit.Pos + Vector2.up * 0.44f, m.NineThunder ? "九霄神雷！" : "天罚！",
                InkTheme.GoldHi, m.NineThunder ? 1.48f : 1.28f);

            float shotCore = (m.GoldRidesMul
                ? (m.BaseDamage * m.Decay + m.AddDamage) * m.MulDamage
                : m.BaseDamage * m.Decay * m.MulDamage + m.AddDamage) * m.FinalMul * StudyMul(m);

            // 周身十字与近邻落雷溅射
            float splashDmg = shotCore * m.HeavenMul * 0.68f;
            const float crossBand = 0.88f;
            const float crossSpan = 1.95f;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor other = Enemies[i];
                if (other.Dead || other.Doom > 0f || other.Hidden || other.Id == hit.Id) continue;
                float dx = Mathf.Abs(other.Pos.x - hit.Pos.x);
                float dy = Mathf.Abs(other.Pos.y - hit.Pos.y);
                bool inCross = (dx <= crossBand + other.Radius && dy <= crossSpan + other.Radius)
                               || (dy <= crossBand + other.Radius && dx <= crossSpan + other.Radius);
                if (!inCross) continue;
                b.HitIds.Add(other.Id);
                Arcs.Add(new ArcFx { A = hit.Pos, B = other.Pos, Tint = InkTheme.GoldHi });
                ResolveHit(other, m, b, HitSource.Echo, splashDmg);
                if (!other.Dead) ApplyHard(other, StatusKind.Stun, 0.45f, 0f);
            }

            DamageAct3TargetsInArea(hit.Pos, crossSpan, 3, b);
            DamageAct4TargetsInArea(hit.Pos, crossSpan, 3, b);

            // 九霄神雷：在落点残留 2.5 秒紫电雷池！
            if (m.NineThunder)
            {
                ThunderPools.Add(new ThunderPoolActor
                {
                    Id = NextActorId++,
                    Pos = hit.Pos,
                    Radius = 1.35f,
                    Dps = Mathf.Max(2.2f, shotCore * 0.55f),
                    Left = 2.5f,
                    MaxLeft = 2.5f,
                    TickCd = 0.20f
                });
            }
        }

        // ---- 第十七～十九章新兵与首领机制 ----

        // 符卫（RuneGuard）：金符盾碎裂瞬间反震周围同伴短暂眩晕！
        void OnRuneShieldBroken(EnemyActor guard)
        {
            if (guard == null || guard.Type != EnemyId.RuneGuard || guard.SkillSeal > 0f) return;
            const float r2 = 1.45f * 1.45f;
            int stunned = 0;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor ally = Enemies[i];
                if (ally.Dead || ally.Id == guard.Id || ally.Doom > 0f) continue;
                if ((ally.Pos - guard.Pos).sqrMagnitude > r2) continue;
                ApplyHard(ally, StatusKind.Stun, 0.75f, 0f);
                Arcs.Add(new ArcFx { A = guard.Pos, B = ally.Pos, Tint = InkTheme.GoldHi });
                stunned++;
            }
            Bursts.Add(new FxBurst { Pos = guard.Pos, Kind = HitFx.Gold, Tint = InkTheme.GoldHi, Scale = 1.25f });
            if (stunned > 0)
                ShowFloat(guard.Pos + Vector2.up * 0.34f, "符碎震晕！", InkTheme.GoldHi, 1.05f);
        }

        // 符卫在场且金符盾未破时，替近身同伴分担 35% 的范围/溅射伤害；首领玄冰镜与星劫阵减伤也在此一并结算。
        float ResolveAct3Defense(EnemyActor e, ShotMods m, HitSource from)
        {
            float mul = 1f;

            // 1) 符卫金符护阵：只护周围同伴的范围/溅射伤害，引导玩家先拆符卫的盾或用「封」。
            if ((from == HitSource.Area || from == HitSource.Splash || from == HitSource.Echo) && e.Type != EnemyId.RuneGuard)
            {
                const float wardR2 = 1.50f * 1.50f;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    EnemyActor g = Enemies[i];
                    if (g.Dead || !g.Shield || g.Type != EnemyId.RuneGuard || g.SkillSeal > 0f) continue;
                    if ((g.Pos - e.Pos).sqrMagnitude <= wardR2)
                    {
                        mul *= 0.65f;
                        break;
                    }
                }
            }

            // 2) 玄镜仙官「玄冰宝镜」：正面普通散弹减免 40%，击碎侧翼破镜阵眼或用成词即可破除！
            if (e.MirrorWard > 0f)
            {
                bool spell = m.Word != WordId.None || m.ShockMirror || m.StarMeteor;
                if (!spell)
                {
                    mul *= 0.60f;
                    if (_mirrorWardFloatCd <= 0f)
                    {
                        _mirrorWardFloatCd = 1.1f;
                        ShowFloat(e.Pos + Vector2.up * 0.30f, "宝镜卸力", InkTheme.IceHi, 0.92f);
                    }
                }
            }

            // 3) 昊天墨圣「昊天星劫阵」：天劫星印未破前普通散弹减半，成词/三字诀不受全额压制。
            if (e.CelestialArray > 0f)
            {
                bool spell = m.Word != WordId.None || ShotLook.Signature(m) != ShotFx.None
                             || m.StarMeteor || m.NineThunder || m.HeavySweep || m.BladeStorm || m.FireWheel;
                mul *= spell ? 0.80f : 0.50f;
            }

            return mul;
        }

        void TickAct3Enemy(EnemyActor e, float dt)
        {
            if (e.MirrorWard > 0f) e.MirrorWard = Mathf.Max(0f, e.MirrorWard - dt);
            if (e.CelestialArray > 0f) e.CelestialArray = Mathf.Max(0f, e.CelestialArray - dt);

            if (e.SkillSeal > 0f || e.Held) return;

            // 踏星卫：半血触发一次踏星瞬步，闪向较空的相邻列并挣脱普通减速！
            if (e.Type == EnemyId.StarStepper && !e.StarStepped && e.Hp <= e.MaxHp * 0.55f)
            {
                e.StarStepped = true;
                int curCol = FieldLayout.ColumnAtX(e.Pos.x);
                int bestCol = curCol;
                int bestLoad = 999;
                for (int d = -2; d <= 2; d++)
                {
                    if (d == 0) continue;
                    int nc = curCol + d;
                    if (nc < 0 || nc >= GameConstants.Columns || ColumnCells(nc) == 0) continue;
                    int load = 0;
                    for (int k = 0; k < ColumnsModCount(nc); k++) load++;
                    if (Mathf.Abs(d) == 1) load -= 1;
                    if (load < bestLoad) { bestLoad = load; bestCol = nc; }
                }
                if (bestCol != curCol)
                {
                    Vector2 oldPos = e.Pos;
                    e.Pos.x = FieldLayout.ColumnX(bestCol);
                    e.Slow = 1f;
                    e.SlowTime = 0f;
                    Arcs.Add(new ArcFx { A = oldPos, B = e.Pos, Tint = InkTheme.Hex("5CE1E6") });
                    Bursts.Add(new FxBurst { Pos = e.Pos, Kind = HitFx.Thunder, Tint = InkTheme.Hex("5CE1E6"), Scale = 0.88f });
                    ShowFloat(e.Pos + Vector2.up * 0.28f, "踏星闪！", InkTheme.Hex("5CE1E6"), 0.96f);
                }
                return;
            }

            if (e.Type == EnemyId.BossMirror)
            {
                e.FinaleCd -= dt;
                if (e.FinaleCd > 0f || CountAct3Targets(Act3TargetKind.MirrorEye, e.Id) >= 1) return;
                e.FinaleCd = 8.8f;
                e.MirrorWard = 5.6f;
                int bossCol = FieldLayout.ColumnAtX(e.Pos.x);
                int eyeCol = PickFlankCol(bossCol);
                Vector2 pos = new Vector2(FieldLayout.ColumnX(eyeCol), Mathf.Clamp(e.Pos.y - 1.35f, 1.55f, 3.85f));
                Act3Targets.Add(new Act3TargetActor
                {
                    Id = NextActorId++,
                    OwnerId = e.Id,
                    Kind = Act3TargetKind.MirrorEye,
                    Col = eyeCol,
                    Pos = pos,
                    Hp = 5,
                    MaxHp = 5,
                    Timer = 5.6f,
                    MaxTimer = 5.6f,
                    Flash = 0.25f
                });
                ShowFloat(e.Pos + Vector2.up * 0.52f, "玄冰宝镜！", InkTheme.IceHi, 1.25f);
                ShowFloat(pos + Vector2.up * 0.42f, "破镜阵眼", InkTheme.GoldHi, 1.12f);
                if (!_mirrorTaught)
                {
                    _mirrorTaught = true;
                    ShowToast("滑炮或借「镜」折射击碎阵眼 · 破镜反噬仙官！", 2.5f);
                }
                AudioBus.BellShield();
            }
            else if (e.Type == EnemyId.BossStar)
            {
                e.FinaleCd -= dt;
                if (e.FinaleCd > 0f || CountAct3Targets(Act3TargetKind.StarOrb, e.Id) >= 3) return;
                e.FinaleCd = 8.6f;
                int colA = PickFreeAct3Col(-1);
                int colB = PickFreeAct3Col(colA);
                SpawnStarOrb(e, colA, Mathf.Clamp(e.Pos.y - 0.8f, 2.5f, 4.8f));
                if (colB != colA) SpawnStarOrb(e, colB, Mathf.Clamp(e.Pos.y - 1.25f, 2.2f, 4.4f));
                ShowFloat(e.Pos + Vector2.up * 0.52f, "星陨天降！", InkTheme.GoldHi, 1.25f);
                if (!_starTaught)
                {
                    _starTaught = true;
                    ShowToast("射碎缓降坠星 · 反噬司命星君并爆金币！", 2.4f);
                }
                AudioBus.Spell(1.1f);
            }
            else if (e.Type == EnemyId.BossCelestial)
            {
                int wantStage = e.Hp <= e.MaxHp * 0.40f ? 2 : e.Hp <= e.MaxHp * 0.75f ? 1 : 0;
                if (wantStage <= e.CelestialPhase) return;
                if (CountAct3Targets(Act3TargetKind.CelestialSeal, e.Id) > 0) return;
                e.CelestialPhase = wantStage;
                e.CelestialArray = 7.2f;
                int[] cols = { 1, 3, 4 };
                if (wantStage == 2) cols = new[] { 0, 2, 5 };
                for (int k = 0; k < cols.Length; k++)
                {
                    int c = cols[k];
                    if (ColumnCells(c) == 0) c = k * 2;
                    Vector2 pos = new Vector2(FieldLayout.ColumnX(c), Mathf.Clamp(e.Pos.y - 1.25f - (k % 2) * 0.45f, 1.55f, 4.1f));
                    Act3Targets.Add(new Act3TargetActor
                    {
                        Id = NextActorId++,
                        OwnerId = e.Id,
                        Kind = Act3TargetKind.CelestialSeal,
                        Col = c,
                        Pos = pos,
                        Hp = 4,
                        MaxHp = 4,
                        Timer = 7.2f,
                        MaxTimer = 7.2f,
                        Flash = 0.28f
                    });
                }
                Shouts.Add(new Shout
                {
                    Kind = ShoutKind.Horde,
                    Text = wantStage == 1 ? "昊天星劫阵！" : "九霄终劫阵！",
                    Sub = "碎三星印破阵 · 全炮狂暴"
                });
                if (!_celestialTaught) _celestialTaught = true;
                AudioBus.Horde();
                AddShake(0.32f);
            }
        }

        void SpawnStarOrb(EnemyActor boss, int col, float y)
        {
            Act3Targets.Add(new Act3TargetActor
            {
                Id = NextActorId++,
                OwnerId = boss.Id,
                Kind = Act3TargetKind.StarOrb,
                Col = col,
                Pos = new Vector2(FieldLayout.ColumnX(col), y),
                FallSpeed = 0.48f,
                Hp = 4,
                MaxHp = 4,
                Timer = 9.0f,
                MaxTimer = 9.0f,
                Flash = 0.22f
            });
        }

        int ColumnsModCount(int col)
        {
            int n = 0;
            for (int r = 0; r < OpenRows; r++)
                if (Open[col, r] && Grid[col, r].HasValue) n++;
            return n;
        }

        int CountAct3Targets(Act3TargetKind kind, int ownerId = -1)
        {
            int n = 0;
            for (int i = 0; i < Act3Targets.Count; i++)
                if (Act3Targets[i].Kind == kind && (ownerId < 0 || Act3Targets[i].OwnerId == ownerId)) n++;
            return n;
        }

        bool ColumnHasAct3Target(int col)
        {
            for (int i = 0; i < Act3Targets.Count; i++)
                if (Act3Targets[i].Col == col) return true;
            for (int i = 0; i < JudgeSeals.Count; i++)
                if (JudgeSeals[i].Col == col) return true;
            return false;
        }

        int PickFreeAct3Col(int avoidCol)
        {
            int start = Random.Range(0, GameConstants.Columns);
            for (int k = 0; k < GameConstants.Columns; k++)
            {
                int c = (start + k) % GameConstants.Columns;
                if (c == avoidCol || ColumnCells(c) <= 0 || ColumnHasAct3Target(c)) continue;
                return c;
            }
            return (start + 2) % GameConstants.Columns;
        }

        int PickFlankCol(int bossCol)
        {
            int best = bossCol < 3 ? GameConstants.Columns - 1 : 0;
            int bestScore = -999;
            for (int c = 0; c < GameConstants.Columns; c++)
            {
                if (ColumnCells(c) <= 0) continue;
                int score = Mathf.Abs(c - bossCol) * 10 - (ColumnHasAct3Target(c) ? 25 : 0);
                if (score > bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        // 炮弹飞行途中可顺手命中破镜阵眼 / 坠星 / 天劫星印。
        bool HitAct3Targets(BulletActor b)
        {
            if (Act3Targets.Count == 0) return false;
            const float r = 0.56f;
            for (int i = Act3Targets.Count - 1; i >= 0; i--)
            {
                Act3TargetActor t = Act3Targets[i];
                if (b.HitIds.Contains(t.Id)) continue;
                float reach = r + b.Radius;
                if ((b.Pos - t.Pos).sqrMagnitude > reach * reach) continue;
                b.HitIds.Add(t.Id);
                int hitDmg = b.Mods.Has(CardId.Heavy) || b.Mods.Word != WordId.None || b.Mods.ShockMirror ? 2 : 1;
                DamageAct3Target(i, hitDmg);
                if (b.Mods.Pierce > 0)
                {
                    b.Mods.Pierce--;
                    return false;
                }
                return true;
            }
            return false;
        }

        void DamageAct3TargetsInArea(Vector2 center, float radius, int dmg, BulletActor b)
        {
            float r2 = radius * radius;
            for (int i = Act3Targets.Count - 1; i >= 0; i--)
            {
                Act3TargetActor t = Act3Targets[i];
                if (b != null && b.HitIds.Contains(t.Id)) continue;
                if ((t.Pos - center).sqrMagnitude <= r2)
                {
                    if (b != null) b.HitIds.Add(t.Id);
                    DamageAct3Target(i, dmg);
                }
            }
        }

        void DamageAct3Target(int idx, int dmg)
        {
            if (idx < 0 || idx >= Act3Targets.Count) return;
            Act3TargetActor t = Act3Targets[idx];
            t.Hp -= dmg;
            t.Flash = 0.18f;
            if (t.Hp > 0)
            {
                Bursts.Add(new FxBurst { Pos = t.Pos, Kind = HitFx.Heavy, Tint = InkTheme.GoldHi, Scale = 0.76f });
                AudioBus.Hit();
                return;
            }

            int tid = t.Id;
            Vector2 pos = t.Pos;
            int ownerId = t.OwnerId;
            Act3TargetKind kind = t.Kind;
            Act3Targets.RemoveAt(idx);
            Bursts.Add(new FxBurst { Pos = pos, Kind = HitFx.Kill, Tint = InkTheme.GoldHi, Scale = 1.6f });
            AudioBus.SlotJackpot();
            AddShake(0.26f);
            BacklashChainedFromTarget(tid, pos, 0.05f);

            if (kind == Act3TargetKind.MirrorEye)
            {
                ScatterAt(pos, 0.35f, false, DropKind.Gold, 14, 4);
                for (int k = 0; k < Enemies.Count; k++)
                {
                    EnemyActor boss = Enemies[k];
                    if (boss.Dead || (boss.Id != ownerId && boss.Type != EnemyId.BossMirror)) continue;
                    boss.MirrorWard = 0f;
                    boss.Hard = StatusKind.Stun;
                    boss.HardTime = Mathf.Max(boss.HardTime, 2.8f);
                    boss.Vuln = Mathf.Max(boss.Vuln, 0.35f);
                    boss.VulnTime = Mathf.Max(boss.VulnTime, 3.6f);
                    float backlash = Mathf.Max(18f, boss.MaxHp * 0.09f);
                    boss.Hp -= backlash;
                    boss.HitFlash = 0.30f;
                    Arcs.Add(new ArcFx { A = pos, B = boss.Pos, Tint = InkTheme.IceHi });
                    ShowFloat(boss.Pos + Vector2.up * 0.55f, "破镜反噬！", InkTheme.IceHi, 1.42f);
                    ShowDamage(boss, backlash, InkTheme.Heart, 1.48f, true, 89);
                    if (boss.Hp <= 0f) Kill(boss, null);
                    break;
                }
            }
            else if (kind == Act3TargetKind.StarOrb)
            {
                ScatterAt(pos, 0.32f, false, DropKind.Gold, 8, 3);
                for (int k = 0; k < Enemies.Count; k++)
                {
                    EnemyActor boss = Enemies[k];
                    if (boss.Dead || (boss.Id != ownerId && boss.Type != EnemyId.BossStar)) continue;
                    float backlash = Mathf.Max(14f, boss.MaxHp * 0.06f);
                    boss.Hp -= backlash;
                    boss.HitFlash = 0.25f;
                    Arcs.Add(new ArcFx { A = pos, B = boss.Pos, Tint = InkTheme.GoldHi });
                    ShowFloat(boss.Pos + Vector2.up * 0.48f, "碎星反噬！", InkTheme.GoldHi, 1.32f);
                    ShowDamage(boss, backlash, InkTheme.Heart, 1.42f, true, 90);
                    if (boss.Hp <= 0f) Kill(boss, null);
                    break;
                }
            }
            else if (kind == Act3TargetKind.CelestialSeal)
            {
                ScatterAt(pos, 0.32f, false, DropKind.Gold, 6, 2);
                int leftSeals = CountAct3Targets(Act3TargetKind.CelestialSeal, ownerId);
                if (leftSeals > 0)
                {
                    ShowFloat(pos + Vector2.up * 0.34f, $"碎星印（余{leftSeals}）", InkTheme.GoldHi, 1.12f);
                    return;
                }
                // 三枚天劫星印全破：破劫天倾，重创昊天墨圣并赋予全炮台 3.2 秒狂暴连射！
                ScatterAt(pos, 0.45f, true, DropKind.Gold, 16, 5);
                RushTime = Mathf.Max(RushTime, 3.2f);
                for (int k = 0; k < Enemies.Count; k++)
                {
                    EnemyActor boss = Enemies[k];
                    if (boss.Dead || (boss.Id != ownerId && boss.Type != EnemyId.BossCelestial)) continue;
                    boss.CelestialArray = 0f;
                    boss.Hard = StatusKind.Stun;
                    boss.HardTime = Mathf.Max(boss.HardTime, 3.5f);
                    boss.Vuln = Mathf.Max(boss.Vuln, 0.50f);
                    boss.VulnTime = Mathf.Max(boss.VulnTime, 4.5f);
                    float backlash = Mathf.Max(25f, boss.MaxHp * 0.12f);
                    boss.Hp -= backlash;
                    boss.HitFlash = 0.35f;
                    Arcs.Add(new ArcFx { A = pos, B = boss.Pos, Tint = InkTheme.GoldHi });
                    ShowFloat(boss.Pos + Vector2.up * 0.62f, "破劫天倾 · 全炮狂暴！", InkTheme.GoldHi, 1.52f);
                    ShowDamage(boss, backlash, InkTheme.Heart, 1.55f, true, 91);
                    AddShake(0.38f);
                    if (boss.Hp <= 0f) Kill(boss, null);
                    break;
                }
            }
        }
    }
}
