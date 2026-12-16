using System.Collections.Generic;
using UnityEngine;

namespace InkLine
{
    public enum Act4TargetKind
    {
        TidePearl,
        ScrollTome,
        OriginSeal
    }

    // 第二十～二十二章首领召唤的可击破机关靶标（潮汐龙珠 / 护法古卷 / 太初砚印）。
    public sealed class Act4TargetActor
    {
        public int Id;
        public int OwnerId;
        public Act4TargetKind Kind;
        public int Phase;          // 仅太初砚印用：1 墨海潮卷 / 2 藏经合篆 / 3 太初终墨
        public int Col;
        public Vector2 Pos;
        public int Hp;
        public int MaxHp;
        public float Timer;
        public float MaxTimer;
        public float Flash;
    }

    // 「链」单字与「连环绝斩」在敌群/机关靶标之间拉起的同命墨链连线。
    public sealed class ChainEdge
    {
        public int A;
        public int B;
        public bool BIsTarget;     // B 为 Act3Target 或 Act4Target 机关靶标
        public float Time;
        public float MaxTime;
        public float Share;        // 伤害传导比例（锁心破额外 +10%）
        public bool BreakLinked;   // 锁心破：整链同步破防
    }

    // 第四幕（第 20–22 章 · 墨海 / 藏经 / 太初）专属机制：
    // 唯一新单字「链」、四新秘卷「水镜 / 招财影 / 金壁回澜 / 锁心破」、三新三字诀「镇海千钧 / 连环绝斩 / 镜花诛心」、
    // 两种活棋盘「潮汐格 / 篆炉格」、三新兵「潮傀 / 经灵 / 太初墨偶」与三新首领「归墟龙君 / 万卷阁主 / 太初书祖」。
    public sealed partial class BattleWorld
    {
        public const float TideCycle = 10f;
        public const float TideHighSpan = 6f;
        public const int FurnaceNeed = 6;

        public readonly List<Act4TargetActor> Act4Targets = new List<Act4TargetActor>();
        public readonly List<ChainEdge> ChainEdges = new List<ChainEdge>();
        public readonly int[,] FurnaceCharge = new int[GameConstants.Columns, GameConstants.Rows];

        readonly float[] _tideColCd = new float[GameConstants.Columns];
        public float TideClock;
        public float ForcedHighTide;
        public float OriginCritTime;

        float _act4WardFloatCd;
        bool _tideTaught;
        bool _furnaceTaught;
        bool _leviathanTaught;
        bool _librarianTaught;
        bool _originTaught;

        // 潮汐格全盘相位同步：0..6s 涨潮（双倍蓄力+轻推），6..10s 落潮（伤害 ×1.35）；击碎双龙珠强制涨潮 3.5s。
        public bool TideHigh => ForcedHighTide > 0f || (TideClock % TideCycle) < TideHighSpan;

        public float TidePhase01
        {
            get
            {
                if (ForcedHighTide > 0f) return 1f;
                float t = TideClock % TideCycle;
                return t < TideHighSpan ? t / TideHighSpan : (t - TideHighSpan) / (TideCycle - TideHighSpan);
            }
        }

        public bool HasAnyTideCell
        {
            get
            {
                for (int c = 0; c < GameConstants.Columns; c++)
                for (int r = 0; r < GameConstants.Rows; r++)
                    if (Terrain[c, r] == CellTerrain.Tide && Open[c, r]) return true;
                return false;
            }
        }

        void BeginAct4()
        {
            Act4Targets.Clear();
            ChainEdges.Clear();
            TideClock = 0f;
            ForcedHighTide = 0f;
            OriginCritTime = 0f;
            _act4WardFloatCd = 0f;
            _tideTaught = false;
            _furnaceTaught = false;
            _leviathanTaught = false;
            _librarianTaught = false;
            _originTaught = false;
            for (int c = 0; c < GameConstants.Columns; c++)
            {
                _tideColCd[c] = 0f;
                for (int r = 0; r < GameConstants.Rows; r++)
                    FurnaceCharge[c, r] = 0;
            }
        }

        void TickAct4(float dt)
        {
            TideClock += dt;
            if (ForcedHighTide > 0f) ForcedHighTide = Mathf.Max(0f, ForcedHighTide - dt);
            if (OriginCritTime > 0f) OriginCritTime = Mathf.Max(0f, OriginCritTime - dt);
            if (_act4WardFloatCd > 0f) _act4WardFloatCd -= dt;

            for (int c = 0; c < GameConstants.Columns; c++)
                if (_tideColCd[c] > 0f) _tideColCd[c] = Mathf.Max(0f, _tideColCd[c] - dt);

            // 轮询同命墨链连线生命周期，剔除失效端点
            for (int i = ChainEdges.Count - 1; i >= 0; i--)
            {
                ChainEdge edge = ChainEdges[i];
                edge.Time -= dt;
                if (edge.Time <= 0f || !HasLiveEnemy(edge.A)
                    || (edge.BIsTarget ? !HasLiveTarget(edge.B) : !HasLiveEnemy(edge.B)))
                {
                    ChainEdges.RemoveAt(i);
                }
            }

            // 轮询第四幕首领机关靶标（潮汐龙珠 / 护法古卷 / 太初砚印）
            for (int i = Act4Targets.Count - 1; i >= 0; i--)
            {
                Act4TargetActor t = Act4Targets[i];
                if (!HasLiveEnemy(t.OwnerId))
                {
                    Act4Targets.RemoveAt(i);
                    Bursts.Add(new FxBurst { Pos = t.Pos, Kind = HitFx.Ice, Tint = InkTheme.GoldHi, Scale = 0.85f });
                    continue;
                }
                if (t.Flash > 0f) t.Flash = Mathf.Max(0f, t.Flash - dt);
                t.Timer -= dt;
                if (t.Timer <= 0f)
                {
                    Act4Targets.RemoveAt(i);
                    if (t.Kind == Act4TargetKind.ScrollTome)
                        ApplyColumnDust(t.Col, 2.8f);
                    Bursts.Add(new FxBurst { Pos = t.Pos, Kind = HitFx.Water, Tint = InkTheme.TideHi, Scale = 1.0f });
                }
            }
        }

        bool HasLiveTarget(int id)
        {
            for (int i = 0; i < Act4Targets.Count; i++)
                if (Act4Targets[i].Id == id) return true;
            for (int i = 0; i < Act3Targets.Count; i++)
                if (Act3Targets[i].Id == id) return true;
            return false;
        }

        public bool TryGetTargetPos(int id, out Vector2 pos)
        {
            for (int i = 0; i < Act4Targets.Count; i++)
                if (Act4Targets[i].Id == id) { pos = Act4Targets[i].Pos; return true; }
            for (int i = 0; i < Act3Targets.Count; i++)
                if (Act3Targets[i].Id == id) { pos = Act3Targets[i].Pos; return true; }
            pos = Vector2.zero;
            return false;
        }

        public EnemyActor FindLiveEnemy(int id)
        {
            for (int i = 0; i < Enemies.Count; i++)
                if (!Enemies[i].Dead && Enemies[i].Id == id) return Enemies[i];
            return null;
        }

        // ---- 1. 活棋盘：潮汐格 & 篆炉格 ----

        // 本列是否有开启且未被浮墨蒙蔽的潮汐格（或全盘处于强制涨潮期）。
        bool ColumnHasActiveTideHigh(int col)
        {
            if (col < 0 || col >= GameConstants.Columns) return false;
            if (ForcedHighTide > 0f) return true;
            if (!TideHigh) return false;
            for (int r = 0; r < OpenRows; r++)
                if (Open[col, r] && Terrain[col, r] == CellTerrain.Tide && DustTimer[col, r] <= 0f)
                    return true;
            return false;
        }

        int ColumnChargeStep(int col)
        {
            if (!ColumnHasActiveTideHigh(col)) return 1;
            if (_tideColCd[col] > 0f) return 1;
            _tideColCd[col] = 0.45f;
            if (!_tideTaught && HasAnyTideCell)
            {
                _tideTaught = true;
                ShowToast("潮汐格：涨潮双倍蓄力+轻推 · 落潮基础伤害 ×1.35！", 2.5f);
            }
            return 2;
        }

        void CheckTideAndFurnacePass(BulletActor b, int col, int row)
        {
            if (!b.Mother || b.Ghost || row < 0 || row >= GameConstants.Rows) return;
            if (!Open[col, row] || DustTimer[col, row] > 0f) return;

            CellTerrain terr = Terrain[col, row];
            int bit = 1 << (col * GameConstants.Rows + row);

            if (terr == CellTerrain.Tide && (b.TideMask & bit) == 0)
            {
                b.TideMask |= bit;
                if (TideHigh)
                {
                    b.Mods.PushColumn = Mathf.Max(b.Mods.PushColumn, 0.15f);
                    if (b.Mods.Color.maxColorComponent < 0.12f) b.Mods.Color = InkTheme.Tide;
                }
                else
                {
                    b.Mods.BaseDamage *= 1.35f;
                    if (!_tideTaught)
                    {
                        _tideTaught = true;
                        ShowToast("潮汐格：涨潮双倍蓄力+轻推 · 落潮基础伤害 ×1.35！", 2.5f);
                    }
                }
                Beat(CellBeat.Pass, col, row);
            }
            else if (terr == CellTerrain.Furnace && (b.FurnaceMask & bit) == 0)
            {
                b.FurnaceMask |= bit;
                FurnaceCharge[col, row]++;
                if (FurnaceCharge[col, row] < FurnaceNeed) return;
                FurnaceCharge[col, row] = 0;

                // 炉火淬字！临时借用同行左右两格常驻单字（不含分/影/半边词），有效星级封顶 ★3，并附 ×1.20 增伤！
                Vector2 selfPos = FieldLayout.CellPos(col, row);
                int borrowed = 0;
                for (int dir = -1; dir <= 1; dir += 2)
                {
                    int nc = col + dir;
                    if (nc < 0 || nc >= GameConstants.Columns) continue;
                    if (!Open[nc, row] || DustTimer[nc, row] > 0f || !Grid[nc, row].HasValue) continue;
                    CardId cid = Grid[nc, row].Value;
                    if (cid == CardId.Split || cid == CardId.Shadow) continue;
                    if (CardCatalog.Get(cid).Wake != CardWake.Always) continue;
                    int star = Mathf.Min(GameConstants.MaxStar, EffectiveStar(nc, row));
                    ApplyMod(b, cid, star);
                    Arcs.Add(new ArcFx { A = FieldLayout.CellPos(nc, row), B = selfPos, Tint = InkTheme.FurnaceHi });
                    Beat(CellBeat.Pass, nc, row);
                    borrowed++;
                }
                b.Mods.FinalMul *= 1.20f;
                SignaturePairs.Tune(b.Mods);
                Beat(CellBeat.Fire, col, row);
                AudioBus.ChargeFire(true);
                ShowFloat(selfPos + Vector2.up * 0.36f, borrowed > 0 ? "炉火淬字！" : "篆炉淬火！", InkTheme.FurnaceHi, 1.12f);
                if (!_furnaceTaught)
                {
                    _furnaceTaught = true;
                    ShowToast("篆炉格：每 6 发横借左右常驻字并淬火增伤！", 2.5f);
                }
            }
        }

        // ---- 2. 唯一新单字「链」与秘卷「锁心破」 ----

        void ApplyChainStatus(EnemyActor hit, StatusHit s, ShotMods m)
        {
            if (hit == null || hit.Dead) return;
            float share = s.Power + (m.ChainBreak ? 0.10f : 0f);
            float time = Mathf.Max(2.5f, s.Time);
            float radius = Mathf.Max(1.2f, s.Radius);
            int maxLinks = Mathf.Max(1, s.Chain);

            // 检查是否命中经灵护契——立即反噬！
            if (hit.ScrollWardOwner > 0 || hit.ScrollWardTarget > 0)
            {
                ShowFloat(hit.Pos + Vector2.up * 0.38f, "契约反噬！", InkTheme.ChainHi, 1.16f);
            }

            // 收集半径内最近的敌人 + 可击破首领靶标
            var candEnemy = new List<EnemyActor>();
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor other = Enemies[i];
                if (other.Dead || other.Doom > 0f || other.Hidden || other.Id == hit.Id) continue;
                float reach = radius + other.Radius;
                if ((other.Pos - hit.Pos).sqrMagnitude <= reach * reach) candEnemy.Add(other);
            }
            Vector2 from = hit.Pos;
            candEnemy.Sort((a, b) => (a.Pos - from).sqrMagnitude.CompareTo((b.Pos - from).sqrMagnitude));

            int linked = 0;
            for (int i = 0; i < candEnemy.Count && linked < maxLinks; i++)
            {
                EnemyActor other = candEnemy[i];
                AddOrRefreshChainEdge(hit.Id, other.Id, false, time, share, m.ChainBreak);
                Arcs.Add(new ArcFx { A = hit.Pos, B = other.Pos, Tint = InkTheme.ChainHi });
                linked++;
            }

            // 若还有名额，顺手把半径内的首领靶标（龙珠/古卷/砚印/星印/阵眼）也锁进墨链！
            if (linked < maxLinks)
            {
                for (int i = 0; i < Act4Targets.Count && linked < maxLinks; i++)
                {
                    Act4TargetActor t = Act4Targets[i];
                    if ((t.Pos - hit.Pos).sqrMagnitude <= (radius + 0.55f) * (radius + 0.55f))
                    {
                        AddOrRefreshChainEdge(hit.Id, t.Id, true, time, share, m.ChainBreak);
                        Arcs.Add(new ArcFx { A = hit.Pos, B = t.Pos, Tint = InkTheme.ChainHi });
                        linked++;
                    }
                }
                for (int i = 0; i < Act3Targets.Count && linked < maxLinks; i++)
                {
                    Act3TargetActor t = Act3Targets[i];
                    if ((t.Pos - hit.Pos).sqrMagnitude <= (radius + 0.55f) * (radius + 0.55f))
                    {
                        AddOrRefreshChainEdge(hit.Id, t.Id, true, time, share, m.ChainBreak);
                        Arcs.Add(new ArcFx { A = hit.Pos, B = t.Pos, Tint = InkTheme.ChainHi });
                        linked++;
                    }
                }
            }

            if (linked > 0)
            {
                hit.ChainTime = Mathf.Max(hit.ChainTime, time);
                PairPop(PairFx.ChainSnap, hit.Pos, 0.95f);
            }

            // 锁心破：整条链同步满额破防
            if (m.ChainBreak && hit.VulnTime > 0f)
                PropagateChainBreak(hit, hit.Vuln, hit.VulnTime);
        }

        void AddOrRefreshChainEdge(int a, int b, bool bIsTarget, float time, float share, bool breakLinked)
        {
            if (a == b) return;
            for (int i = 0; i < ChainEdges.Count; i++)
            {
                ChainEdge e = ChainEdges[i];
                bool same = (!bIsTarget && !e.BIsTarget && ((e.A == a && e.B == b) || (e.A == b && e.B == a)))
                            || (bIsTarget && e.BIsTarget && e.A == a && e.B == b);
                if (!same) continue;
                e.Time = Mathf.Max(e.Time, time);
                e.MaxTime = Mathf.Max(e.MaxTime, time);
                e.Share = Mathf.Max(e.Share, share);
                e.BreakLinked = e.BreakLinked || breakLinked;
                return;
            }
            if (ChainEdges.Count >= 44) ChainEdges.RemoveAt(0);
            ChainEdges.Add(new ChainEdge
            {
                A = a,
                B = b,
                BIsTarget = bIsTarget,
                Time = time,
                MaxTime = time,
                Share = share,
                BreakLinked = breakLinked
            });
        }

        // 锁心破：主目标挂破防时，整条同命墨链上的所有敌军同步挂满额破防！
        void PropagateChainBreak(EnemyActor src, float vulnPower, float vulnTime)
        {
            if (src == null || vulnPower <= 0f || vulnTime <= 0f || ChainEdges.Count == 0) return;
            bool any = false;
            for (int i = 0; i < ChainEdges.Count; i++)
            {
                ChainEdge e = ChainEdges[i];
                if (e.BIsTarget) continue;
                int otherId = e.A == src.Id ? e.B : e.B == src.Id ? e.A : -1;
                if (otherId < 0) continue;
                EnemyActor other = FindLiveEnemy(otherId);
                if (other == null) continue;
                other.Vuln = Mathf.Max(other.Vuln, vulnPower);
                other.VulnTime = Mathf.Max(other.VulnTime, vulnTime);
                any = true;
            }
            if (any)
            {
                PairPop(PairFx.ChainBreak, src.Pos, 1.25f);
                ShowFloat(src.Pos + Vector2.up * 0.36f, "锁心破！", InkTheme.ChainHi, 1.15f);
            }
        }

        // 同命墨链伤害传导（严格禁止 HitSource.Chain 再次递归！范围伤仅主命中触发，防指数爆炸）。
        void PropagateChainDamage(EnemyActor src, float dealtDmg, HitSource from, ShotMods m)
        {
            if (src == null || dealtDmg <= 0.05f || from == HitSource.Chain || ChainEdges.Count == 0) return;
            // 范围伤/溅射/回响不重复传导，避免群伤叠加指数爆炸
            if (from == HitSource.Area || from == HitSource.Splash || from == HitSource.Echo) return;

            for (int i = 0; i < ChainEdges.Count; i++)
            {
                ChainEdge edge = ChainEdges[i];
                if (edge.BIsTarget)
                {
                    if (edge.A != src.Id) continue;
                    // 集火首领时顺手磨碎锁着的龙珠/古卷/砚印！
                    if (dealtDmg >= 2.0f)
                        DamageTargetById(edge.B, 1);
                    continue;
                }
                int otherId = edge.A == src.Id ? edge.B : edge.B == src.Id ? edge.A : -1;
                if (otherId < 0) continue;
                EnemyActor other = FindLiveEnemy(otherId);
                if (other == null || other.Doom > 0f) continue;

                float share = edge.Share;
                // 若双方存在经灵护契关系，新字「链」直接反噬为双倍传导！
                bool pactInvert = (src.ScrollWardOwner == other.Id || other.ScrollWardOwner == src.Id
                                   || src.ScrollWardTarget == other.Id || other.ScrollWardTarget == src.Id);
                if (pactInvert) share *= 2.0f;
                if (other.IsBoss) share *= 0.70f;

                float transfer = Mathf.Max(1f, dealtDmg * share);
                float prevHp = other.Hp;
                other.Hp -= transfer;
                NoteDarumaHit(other, prevHp);
                other.HitFlash = 0.14f;
                ShowDamage(other, transfer, InkTheme.ChainHi, 0.96f, pactInvert, 83);
                if (other.Hp <= 0f) Kill(other, m);
            }
        }

        // 灼烧/中毒每跳伤害同步传导给同链目标（不触发二次递归）
        void PropagateDotChain(EnemyActor src, float dotDmg)
        {
            if (src == null || dotDmg <= 0.05f || ChainEdges.Count == 0) return;
            for (int i = 0; i < ChainEdges.Count; i++)
            {
                ChainEdge edge = ChainEdges[i];
                if (edge.BIsTarget) continue;
                int otherId = edge.A == src.Id ? edge.B : edge.B == src.Id ? edge.A : -1;
                if (otherId < 0) continue;
                EnemyActor other = FindLiveEnemy(otherId);
                if (other == null || other.Doom > 0f) continue;
                float share = edge.Share * (other.IsBoss ? 0.70f : 1f);
                float t = dotDmg * share;
                other.Hp -= t;
                other.BurnShown += t;
                if (other.Hp <= 0f) { FlushDot(other); Kill(other, null); }
            }
        }

        // 击碎被墨链连着的机关靶标时，把传导震伤灌给相连的敌人（如首领）！
        void BacklashChainedFromTarget(int targetId, Vector2 pos, float ratio)
        {
            for (int i = 0; i < ChainEdges.Count; i++)
            {
                ChainEdge edge = ChainEdges[i];
                if (!edge.BIsTarget || edge.B != targetId) continue;
                EnemyActor linked = FindLiveEnemy(edge.A);
                if (linked == null || linked.Doom > 0f) continue;
                float dmg = Mathf.Max(10f, linked.MaxHp * ratio * edge.Share);
                linked.Hp -= dmg;
                linked.HitFlash = 0.22f;
                Arcs.Add(new ArcFx { A = pos, B = linked.Pos, Tint = InkTheme.ChainHi });
                ShowFloat(linked.Pos + Vector2.up * 0.42f, "链震反噬！", InkTheme.ChainHi, 1.18f);
                ShowDamage(linked, dmg, InkTheme.ChainHi, 1.25f, true, 84);
                if (linked.Hp <= 0f) Kill(linked, null);
            }
        }

        void DamageTargetById(int targetId, int dmg)
        {
            for (int i = Act4Targets.Count - 1; i >= 0; i--)
                if (Act4Targets[i].Id == targetId) { DamageAct4Target(i, dmg); return; }
            for (int i = Act3Targets.Count - 1; i >= 0; i--)
                if (Act3Targets[i].Id == targetId) { DamageAct3Target(i, dmg); return; }
        }

        // ---- 3. 四新秘卷 & 三新三字诀战斗触发 ----

        // 招财影（财 + 影）：影弹命中或击杀必掉小元宝，50% 几率触发爆金震晕！
        void TryWealthShadowHit(BulletActor src, EnemyActor e)
        {
            if (src == null || !src.Ghost || !src.Mods.WealthShadow || e == null || PreviewFill) return;
            ScatterAt(e.Pos, e.Radius, false, DropKind.Gold, 1, 1);
            AudioBus.Coin();
            if (Random.value >= 0.50f) return;

            PairPop(PairFx.WealthShadow, e.Pos, 1.15f);
            ShowFloat(e.Pos + Vector2.up * 0.34f, "招财影！", InkTheme.CoinFace, 1.12f);
            const float r2 = 1.20f * 1.20f;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor other = Enemies[i];
                if (other.Dead || other.Doom > 0f || other.Hidden) continue;
                if ((other.Pos - e.Pos).sqrMagnitude > r2) continue;
                ApplyHard(other, StatusKind.Stun, 0.50f, 0f);
            }
        }

        // 金壁回澜（护 + 返）：底线金盾弹回漏怪时沿本列向上回射 1 发 100% 满额折返弹！
        void FireGuardReboundShot(int col, Vector2 fromPos)
        {
            if (col < 0 || col >= GameConstants.Columns || !ColumnHas(col, CardId.Rebound)) return;
            BulletActor counter = FireBullet(fromPos + Vector2.up * 0.25f, Vector2.up);
            counter.Mother = false;
            counter.Ghost = false;
            counter.NextRow = OpenRows;
            if (Grid != null)
            {
                for (int r = 0; r < OpenRows; r++)
                {
                    if (!Open[col, r] || !Grid[col, r].HasValue) continue;
                    CardId cid = Grid[col, r].Value;
                    if (cid == CardId.Split || cid == CardId.Shadow) continue;
                    if (CardCatalog.Get(cid).Wake == CardWake.Always)
                        ApplyMod(counter, cid, EffectiveStar(col, r));
                }
            }
            counter.Mods.Mark(CardId.Guard, Mathf.Max(1, GuardStars[col]));
            counter.Mods.Mark(CardId.Rebound, Mathf.Max(1, ColumnBestStar(col, CardId.Rebound)));
            counter.Mods.Rebound = 1.0f;
            counter.Mods.GuardRebound = true;
            SignaturePairs.Tune(counter.Mods);
            PairPop(PairFx.GuardRebound, fromPos, 1.45f);
            ShowFloat(fromPos + Vector2.up * 0.65f, "金壁回澜！", InkTheme.GoldHi, 1.28f);
            AudioBus.Shot(1.15f);
        }

        // 镇海千钧（千 + 钧 + 聚）：千钧蓄满轰落前将半径 1.8 格敌群聚拢，整团结算千钧削血并震退 0.6 格！
        void StrikeSeaCrush(BulletActor b, EnemyActor hit)
        {
            ShotMods m = b.Mods;
            if (!m.SeaCrush || m.Crush <= 0f || hit == null) return;
            const float radius = 1.85f;
            Vector2 center = hit.Pos;

            PairPop(PairFx.SeaCrush, center, radius);
            ShowFloat(center + Vector2.up * 0.48f, "镇海千钧！", InkTheme.TideHi, 1.42f);
            AudioBus.Boom();
            AddShake(0.28f);

            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor other = Enemies[i];
                if (other.Dead || other.Doom > 0f || other.Hidden || other.Id == hit.Id) continue;
                float reach = radius + other.Radius;
                if ((other.Pos - center).sqrMagnitude > reach * reach) continue;

                // 先聚拢 + 破潮傀潜浪
                BreakTideSubmerge(other);
                if (!other.IsBoss && !other.NoKnock)
                {
                    Vector2 d = other.Pos - center;
                    float dist = d.magnitude;
                    float room = Mathf.Max(0f, dist - (other.Radius + hit.Radius) * 0.65f);
                    if (dist > 0.001f && room > 0.05f)
                        other.PullLeft = -(d / dist) * Mathf.Min(room, 1.25f);
                }

                // 整团千钧百分比削血（杂兵满额、首领半额）+ 震退 0.6 格
                float pctDmg = Mathf.Max(1f, other.Hp * m.Crush * (other.IsBoss ? 0.5f : 1f));
                float prevHp = other.Hp;
                other.Hp -= pctDmg;
                NoteDarumaHit(other, prevHp);
                other.HitFlash = 0.20f;
                if (!other.NoKnock) other.KnockLeft = Mathf.Max(other.KnockLeft, 0.60f);
                ShowDamage(other, pctDmg, InkTheme.TideHi, 1.22f, true, 85);
                if (other.Hp <= 0f) Kill(other, m);
            }
            if (!hit.Dead && !hit.NoKnock)
                hit.KnockLeft = Mathf.Max(hit.KnockLeft, 0.60f);

            DamageAct4TargetsInArea(center, radius + 0.3f, 2, b);
            DamageAct3TargetsInArea(center, radius + 0.3f, 2, b);
        }

        // 连环绝斩（连 + 斩 + 链）：把所有连斩受击目标编成墨链网，末跳对整链残血杂兵（≤18%）直接斩杀！
        readonly List<EnemyActor> _cleaveWeb = new List<EnemyActor>();

        void OnChainCleaveStep(BulletActor b, EnemyActor hit, bool isLastJump)
        {
            if (b == null || !b.Mods.ChainCleave || hit == null) return;
            if (!_cleaveWeb.Contains(hit)) _cleaveWeb.Add(hit);
            int chainStar = Mathf.Max(1, b.Mods.Star(CardId.Chain));
            GlyphDef cg = GlyphTable.Get(CardId.Chain);
            float share = cg.Power.At(chainStar) + (b.Mods.ChainBreak ? 0.10f : 0f);
            float time = cg.Time.At(chainStar);

            if (_cleaveWeb.Count >= 2)
            {
                EnemyActor prev = _cleaveWeb[_cleaveWeb.Count - 2];
                if (!prev.Dead && !hit.Dead)
                {
                    AddOrRefreshChainEdge(prev.Id, hit.Id, false, time, share, b.Mods.ChainBreak);
                    Arcs.Add(new ArcFx { A = prev.Pos, B = hit.Pos, Tint = InkTheme.ChainHi });
                }
            }

            if (!isLastJump) return;

            int executed = 0;
            for (int i = 0; i < _cleaveWeb.Count; i++)
            {
                EnemyActor e = _cleaveWeb[i];
                if (e.Dead || e.IsBoss || e.Doom > 0f) continue;
                if (e.Hp <= e.MaxHp * 0.18f)
                {
                    float chunk = e.Hp;
                    e.Hp = 0f;
                    PairPop(PairFx.ChainCleave, e.Pos, 1.35f);
                    ShowDamage(e, chunk, InkTheme.Heart, 1.45f, true, 86);
                    Kill(e, b.Mods);
                    executed++;
                }
            }
            if (executed > 0)
            {
                ShowFloat(hit.Pos + Vector2.up * 0.48f, "连环绝斩！", InkTheme.ChainHi, 1.40f);
                AudioBus.Spell(1.18f);
                AddShake(0.24f);
            }
            _cleaveWeb.Clear();
        }

        // 镜花诛心（秒 + 杀 + 镜）：每成功斩杀 1 只目标，来源列蓄力进度 +1！
        void OnMirrorExecuteScore(ShotMods m, EnemyActor e)
        {
            if (m == null || !m.MirrorExecute || e == null) return;
            PairPop(PairFx.MirrorExecute, e.Pos, 1.45f);
            ShowFloat(e.Pos + Vector2.up * 0.50f, "镜花诛心！", InkTheme.IceHi, 1.32f);
            int col = m.SourceCol;
            if (col >= 0 && col < GameConstants.Columns && _charge != null && _word[col] == WordId.InstantKill)
            {
                int need = CardCatalog.WordChargeNeed(WordId.InstantKill);
                _charge[col, ChWord] = Mathf.Min(need - 1, _charge[col, ChWord] + 1);
            }
        }

        // ---- 4. 第四幕三新兵 & 三章节首领机制 ----

        void BreakTideSubmerge(EnemyActor e)
        {
            if (e == null || e.Dead || e.Type != EnemyId.TideWalker || e.TideSubmerge <= 0f) return;
            e.TideSubmerge = 0f;
            e.TideBrokenVuln = 3.0f;
            Bursts.Add(new FxBurst { Pos = e.Pos, Kind = HitFx.Water, Tint = InkTheme.TideHi, Scale = 1.15f });
            ShowFloat(e.Pos + Vector2.up * 0.30f, "破浪！", InkTheme.TideHi, 1.04f);
        }

        float ResolveAct4Defense(EnemyActor e, ShotMods m, HitSource from)
        {
            float mul = 1f;

            // 1) 潮傀潜浪态减伤 30%；破浪显形期间易伤 +20%
            if (e.Type == EnemyId.TideWalker)
            {
                if (e.TideSubmerge > 0f) mul *= 0.70f;
                else if (e.TideBrokenVuln > 0f) mul *= 1.20f;
            }

            // 2) 太初墨偶半血狂草态：褪甲后全伤 +25%
            if (e.Type == EnemyId.OriginGolem && e.GolemFrenzy)
                mul *= 1.25f;

            // 3) 归墟龙君（45% 潮甲）/ 万卷阁主（50% 共命阵）/ 太初书祖（45% 大阵）
            if (e.Act4Ward > 0f)
            {
                if (e.Type == EnemyId.BossLeviathan)
                {
                    mul *= 0.55f;
                    if (_act4WardFloatCd <= 0f)
                    {
                        _act4WardFloatCd = 1.2f;
                        ShowFloat(e.Pos + Vector2.up * 0.36f, "归墟潮甲", InkTheme.TideHi, 0.94f);
                    }
                }
                else if (e.Type == EnemyId.BossLibrarian)
                {
                    mul *= 0.50f;
                    if (_act4WardFloatCd <= 0f)
                    {
                        _act4WardFloatCd = 1.2f;
                        ShowFloat(e.Pos + Vector2.up * 0.36f, "古卷护阵", InkTheme.FurnaceHi, 0.94f);
                    }
                }
                else if (e.Type == EnemyId.BossOrigin)
                {
                    bool spell = m.Word != WordId.None || ShotLook.Signature(m) != ShotFx.None
                                 || m.SeaCrush || m.ChainCleave || m.MirrorExecute || m.NineThunder || m.StarMeteor;
                    mul *= spell ? 0.78f : 0.55f;
                }
            }

            // 4) 经灵护契：若 e 正在被经灵保护（且未被链反噬），经灵替其分摊 50% 伤害
            if (e.ScrollWardOwner > 0 && from != HitSource.Chain)
            {
                EnemyActor keeper = FindLiveEnemy(e.ScrollWardOwner);
                if (keeper != null && keeper.SkillSeal <= 0f && keeper.ScrollWardTime > 0f)
                {
                    // 检查两者是否被「链」连结——连结则护契失效、反由 Chain 触发双倍传导！
                    bool inverted = AreEnemiesChained(e.Id, keeper.Id);
                    if (!inverted) mul *= 0.50f;
                }
            }

            return mul;
        }

        // 经灵替受保护同伴分摊那 50% 伤害（在扣血后调用）
        void ApplyScrollKeeperShare(EnemyActor victim, float actualDmg, HitSource from)
        {
            if (victim == null || victim.ScrollWardOwner <= 0 || from == HitSource.Chain || actualDmg <= 0.1f) return;
            EnemyActor keeper = FindLiveEnemy(victim.ScrollWardOwner);
            if (keeper == null || keeper.SkillSeal > 0f || keeper.ScrollWardTime <= 0f) return;
            if (AreEnemiesChained(victim.Id, keeper.Id)) return;

            keeper.Hp -= actualDmg;
            keeper.HitFlash = 0.12f;
            ShowDamage(keeper, actualDmg, InkTheme.FurnaceHi, 0.88f, false, 87);
            if (keeper.Hp <= 0f) Kill(keeper, null);
        }

        bool AreEnemiesChained(int idA, int idB)
        {
            for (int i = 0; i < ChainEdges.Count; i++)
            {
                ChainEdge e = ChainEdges[i];
                if (e.BIsTarget) continue;
                if ((e.A == idA && e.B == idB) || (e.A == idB && e.B == idA)) return true;
            }
            return false;
        }

        bool AnyLeviathanWardActive()
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (!e.Dead && e.Type == EnemyId.BossLeviathan && e.Act4Ward > 0f) return true;
            }
            return false;
        }

        void TickAct4Enemy(EnemyActor e, float dt)
        {
            if (e.ChainTime > 0f) e.ChainTime = Mathf.Max(0f, e.ChainTime - dt);
            if (e.TideSubmerge > 0f) e.TideSubmerge = Mathf.Max(0f, e.TideSubmerge - dt);
            if (e.TideBrokenVuln > 0f) e.TideBrokenVuln = Mathf.Max(0f, e.TideBrokenVuln - dt);
            if (e.Act4Ward > 0f) e.Act4Ward = Mathf.Max(0f, e.Act4Ward - dt);

            if (e.ScrollWardTime > 0f)
            {
                e.ScrollWardTime -= dt;
                if (e.ScrollWardTime <= 0f || e.SkillSeal > 0f)
                {
                    if (e.SkillSeal > 0f && e.ScrollWardTarget > 0)
                        ShowFloat(e.Pos + Vector2.up * 0.30f, "断契！", InkTheme.SealHi, 1.0f);
                    ClearScrollPact(e);
                }
            }

            // 太初墨偶：降至 50% 血褪甲震爆切换「狂草态」！
            if (e.Type == EnemyId.OriginGolem && !e.GolemFrenzy && e.Hp <= e.MaxHp * 0.50f)
            {
                e.GolemFrenzy = true;
                e.Armor = 0f;
                e.Colored = true;
                Bursts.Add(new FxBurst { Pos = e.Pos, Kind = HitFx.Heavy, Tint = InkTheme.GoldHi, Scale = 1.35f });
                ShowFloat(e.Pos + Vector2.up * 0.38f, "狂草褪甲！", InkTheme.Heart, 1.18f);
                AddShake(0.14f);
            }

            if (e.SkillSeal > 0f || e.Held) return;

            // 经灵：每 3.5s 牵住半径 1.8 格内最残血的 1 只同伴结护契
            if (e.Type == EnemyId.ScrollKeeper)
            {
                e.FinaleCd -= dt;
                if (e.FinaleCd > 0f) return;
                e.FinaleCd = 3.5f;
                EnemyActor best = null;
                float bestRatio = 1.01f;
                const float r2 = 1.85f * 1.85f;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    EnemyActor ally = Enemies[i];
                    if (ally.Dead || ally.Id == e.Id || ally.Doom > 0f || ally.IsBoss) continue;
                    if ((ally.Pos - e.Pos).sqrMagnitude > r2) continue;
                    float ratio = ally.Hp / Mathf.Max(1f, ally.MaxHp);
                    if (ratio < bestRatio) { bestRatio = ratio; best = ally; }
                }
                if (best != null)
                {
                    ClearScrollPact(e);
                    e.ScrollWardTarget = best.Id;
                    e.ScrollWardTime = 3.2f;
                    best.ScrollWardOwner = e.Id;
                    Arcs.Add(new ArcFx { A = e.Pos, B = best.Pos, Tint = InkTheme.FurnaceHi });
                    ShowFloat(e.Pos + Vector2.up * 0.30f, "经卷护契", InkTheme.FurnaceHi, 0.94f);
                }
                return;
            }

            // 归墟龙君（20-9 / 21-5）：每 9s 唤双潮汐龙珠 + 归墟潮甲
            if (e.Type == EnemyId.BossLeviathan)
            {
                e.FinaleCd -= dt;
                if (e.FinaleCd > 0f || CountAct4Targets(Act4TargetKind.TidePearl, e.Id) > 0) return;
                e.FinaleCd = 9.0f;
                e.Act4Ward = 6.0f;
                int bossCol = FieldLayout.ColumnAtX(e.Pos.x);
                int cA = bossCol >= 3 ? 0 : 1;
                int cB = bossCol >= 3 ? 4 : 5;
                if (cA == bossCol) cA = (bossCol + 2) % GameConstants.Columns;
                if (cB == bossCol || cB == cA) cB = (bossCol + 4) % GameConstants.Columns;
                float y = Mathf.Clamp(e.Pos.y - 1.35f, 1.55f, 3.85f);
                SpawnAct4Target(e, Act4TargetKind.TidePearl, cA, y, 5, 6.0f, 0);
                SpawnAct4Target(e, Act4TargetKind.TidePearl, cB, y - 0.25f, 5, 6.0f, 0);
                ShowFloat(e.Pos + Vector2.up * 0.56f, "归墟潮甲 · 双龙珠！", InkTheme.TideHi, 1.28f);
                if (!_leviathanTaught)
                {
                    _leviathanTaught = true;
                    ShowToast("击碎双潮汐龙珠破除潮甲，并触发 3.5 秒全盘强制涨潮！", 2.6f);
                }
                AudioBus.BellShield();
            }
            // 万卷阁主（21-9 / 22-5）：每 9.5s 召两卷护法古卷，古卷存活时每 4s 蒙浮墨；击碎白送 ★2 主题字！
            else if (e.Type == EnemyId.BossLibrarian)
            {
                if (CountAct4Targets(Act4TargetKind.ScrollTome, e.Id) > 0)
                {
                    e.Act4DustCd -= dt;
                    if (e.Act4DustCd <= 0f)
                    {
                        e.Act4DustCd = 4.0f;
                        ApplyColumnDust(Random.Range(0, GameConstants.Columns), 3.0f);
                    }
                    return;
                }
                e.FinaleCd -= dt;
                if (e.FinaleCd > 0f) return;
                e.FinaleCd = 9.5f;
                e.Act4Ward = 6.8f;
                e.Act4DustCd = 4.0f;
                int cA = PickFreeAct4Col(-1);
                int cB = PickFreeAct4Col(cA);
                float y = Mathf.Clamp(e.Pos.y - 1.30f, 1.55f, 3.85f);
                SpawnAct4Target(e, Act4TargetKind.ScrollTome, cA, y, 6, 6.8f, 0);
                SpawnAct4Target(e, Act4TargetKind.ScrollTome, cB, y - 0.30f, 6, 6.8f, 0);
                ShowFloat(e.Pos + Vector2.up * 0.56f, "护法古卷共命阵！", InkTheme.FurnaceHi, 1.28f);
                if (!_librarianTaught)
                {
                    _librarianTaught = true;
                    ShowToast("击碎护法古卷反噬阁主，还会白送 ★2 主题字飞入盘面！", 2.6f);
                }
                AudioBus.Spell(1.05f);
            }
            // 太初书祖（22-9）：三阶「万字归宗大阵」（75% / 45% / 20%）
            else if (e.Type == EnemyId.BossOrigin)
            {
                int want = e.Hp <= e.MaxHp * 0.20f ? 3 : e.Hp <= e.MaxHp * 0.45f ? 2 : e.Hp <= e.MaxHp * 0.75f ? 1 : 0;
                if (want <= e.Act4Phase) return;
                if (CountAct4Targets(Act4TargetKind.OriginSeal, e.Id) > 0) return;
                e.Act4Phase = want;

                if (want == 1)
                {
                    e.Act4Ward = 6.8f;
                    SpawnAct4Target(e, Act4TargetKind.OriginSeal, 1, Mathf.Clamp(e.Pos.y - 1.3f, 1.6f, 3.9f), 5, 6.8f, 1);
                    SpawnAct4Target(e, Act4TargetKind.OriginSeal, 4, Mathf.Clamp(e.Pos.y - 1.3f, 1.6f, 3.9f), 5, 6.8f, 1);
                    Shouts.Add(new Shout { Kind = ShoutKind.Horde, Text = "一阶 · 墨海潮卷！", Sub = "破双砚印引动全盘涨潮" });
                }
                else if (want == 2)
                {
                    e.Act4Ward = 7.2f;
                    int[] cols = { 0, 2, 5 };
                    for (int k = 0; k < cols.Length; k++)
                        SpawnAct4Target(e, Act4TargetKind.OriginSeal, cols[k], Mathf.Clamp(e.Pos.y - 1.25f - (k % 2) * 0.35f, 1.55f, 3.95f), 5, 7.2f, 2);
                    // 召 2 只经灵护驾
                    Enemies.Add(Make(EnemyId.ScrollKeeper, new Vector2(FieldLayout.ColumnX(1), Mathf.Min(GameConstants.SpawnY - 0.4f, e.Pos.y + 0.3f)), 0.85f, e.Wave));
                    Enemies.Add(Make(EnemyId.ScrollKeeper, new Vector2(FieldLayout.ColumnX(4), Mathf.Min(GameConstants.SpawnY - 0.4f, e.Pos.y + 0.3f)), 0.85f, e.Wave));
                    Shouts.Add(new Shout { Kind = ShoutKind.Horde, Text = "二阶 · 藏经合篆！", Sub = "破三砚印触发篆炉星璇齐射" });
                }
                else
                {
                    e.Act4Ward = 0f;
                    e.Armor = 0f;
                    e.Colored = true;
                    e.Speed *= 1.28f;
                    int[] cols = { 0, 2, 3, 5 };
                    for (int k = 0; k < cols.Length; k++)
                        SpawnAct4Target(e, Act4TargetKind.OriginSeal, cols[k], Mathf.Clamp(e.Pos.y - 1.15f - (k % 2) * 0.45f, 1.50f, 4.0f), 3, 7.6f, 3);
                    Shouts.Add(new Shout { Kind = ShoutKind.Horde, Text = "终阶 · 太初终墨！", Sub = "碎终墨星印 · 狂暴必暴连射！" });
                }
                if (!_originTaught) _originTaught = true;
                AudioBus.Horde();
                AddShake(0.32f);
            }
        }

        void ClearScrollPact(EnemyActor keeper)
        {
            if (keeper.ScrollWardTarget > 0)
            {
                EnemyActor ally = FindLiveEnemy(keeper.ScrollWardTarget);
                if (ally != null && ally.ScrollWardOwner == keeper.Id) ally.ScrollWardOwner = 0;
            }
            keeper.ScrollWardTarget = 0;
            keeper.ScrollWardTime = 0f;
        }

        void SpawnAct4Target(EnemyActor boss, Act4TargetKind kind, int col, float y, int hp, float timer, int phase)
        {
            col = Mathf.Clamp(col, 0, GameConstants.Columns - 1);
            Act4Targets.Add(new Act4TargetActor
            {
                Id = NextActorId++,
                OwnerId = boss.Id,
                Kind = kind,
                Phase = phase,
                Col = col,
                Pos = new Vector2(FieldLayout.ColumnX(col), y),
                Hp = hp,
                MaxHp = hp,
                Timer = timer,
                MaxTimer = timer,
                Flash = 0.25f
            });
        }

        int CountAct4Targets(Act4TargetKind kind, int ownerId = -1)
        {
            int n = 0;
            for (int i = 0; i < Act4Targets.Count; i++)
                if (Act4Targets[i].Kind == kind && (ownerId < 0 || Act4Targets[i].OwnerId == ownerId)) n++;
            return n;
        }

        int PickFreeAct4Col(int avoidCol)
        {
            int start = Random.Range(0, GameConstants.Columns);
            for (int k = 0; k < GameConstants.Columns; k++)
            {
                int c = (start + k) % GameConstants.Columns;
                if (c == avoidCol || ColumnCells(c) <= 0) continue;
                bool busy = false;
                for (int i = 0; i < Act4Targets.Count; i++)
                    if (Act4Targets[i].Col == c) busy = true;
                if (!busy) return c;
            }
            return (start + 2) % GameConstants.Columns;
        }

        bool HitAct4Targets(BulletActor b)
        {
            if (Act4Targets.Count == 0) return false;
            const float r = 0.58f;
            for (int i = Act4Targets.Count - 1; i >= 0; i--)
            {
                Act4TargetActor t = Act4Targets[i];
                if (b.HitIds.Contains(t.Id)) continue;
                float reach = r + b.Radius;
                if ((b.Pos - t.Pos).sqrMagnitude > reach * reach) continue;
                b.HitIds.Add(t.Id);
                int hitDmg = b.Mods.Has(CardId.Heavy) || b.Mods.Word != WordId.None || b.Mods.WaterMirror || b.Mods.ChainBreak ? 2 : 1;
                DamageAct4Target(i, hitDmg);
                if (b.Mods.Pierce > 0)
                {
                    b.Mods.Pierce--;
                    return false;
                }
                return true;
            }
            return false;
        }

        void DamageAct4TargetsInArea(Vector2 center, float radius, int dmg, BulletActor b)
        {
            float r2 = radius * radius;
            for (int i = Act4Targets.Count - 1; i >= 0; i--)
            {
                Act4TargetActor t = Act4Targets[i];
                if (b != null && b.HitIds.Contains(t.Id)) continue;
                if ((t.Pos - center).sqrMagnitude <= r2)
                {
                    if (b != null) b.HitIds.Add(t.Id);
                    DamageAct4Target(i, dmg);
                }
            }
        }

        void DamageAct4Target(int idx, int dmg)
        {
            if (idx < 0 || idx >= Act4Targets.Count) return;
            Act4TargetActor t = Act4Targets[idx];
            t.Hp -= dmg;
            t.Flash = 0.18f;
            if (t.Hp > 0)
            {
                Bursts.Add(new FxBurst { Pos = t.Pos, Kind = HitFx.Heavy, Tint = InkTheme.GoldHi, Scale = 0.78f });
                AudioBus.Hit();
                return;
            }

            int tid = t.Id;
            Vector2 pos = t.Pos;
            int ownerId = t.OwnerId;
            Act4TargetKind kind = t.Kind;
            int phase = t.Phase;
            Act4Targets.RemoveAt(idx);

            Bursts.Add(new FxBurst { Pos = pos, Kind = HitFx.Kill, Tint = InkTheme.GoldHi, Scale = 1.65f });
            AudioBus.SlotJackpot();
            AddShake(0.28f);
            BacklashChainedFromTarget(tid, pos, 0.05f);

            EnemyActor boss = FindLiveEnemy(ownerId);

            if (kind == Act4TargetKind.TidePearl)
            {
                ScatterAt(pos, 0.35f, false, DropKind.Gold, 10, 3);
                if (boss != null)
                {
                    float backlash = Mathf.Max(22f, boss.MaxHp * 0.07f);
                    boss.Hp -= backlash;
                    boss.HitFlash = 0.30f;
                    Arcs.Add(new ArcFx { A = pos, B = boss.Pos, Tint = InkTheme.TideHi });
                    ShowDamage(boss, backlash, InkTheme.Heart, 1.48f, true, 90);
                    int left = CountAct4Targets(Act4TargetKind.TidePearl, ownerId);
                    if (left == 0)
                    {
                        boss.Act4Ward = 0f;
                        boss.Hard = StatusKind.Stun;
                        boss.HardTime = Mathf.Max(boss.HardTime, 2.2f);
                        ForcedHighTide = Mathf.Max(ForcedHighTide, 3.5f);
                        Shouts.Add(new Shout { Kind = ShoutKind.Rush, Text = "双珠俱碎 · 全盘涨潮！", Sub = "3.5 秒全列双倍蓄力" });
                        AudioBus.Rush();
                    }
                    else
                    {
                        ShowFloat(boss.Pos + Vector2.up * 0.54f, "破珠反噬！", InkTheme.TideHi, 1.32f);
                    }
                    if (boss.Hp <= 0f) Kill(boss, null);
                }
            }
            else if (kind == Act4TargetKind.ScrollTome)
            {
                ScatterAt(pos, 0.35f, false, DropKind.Gold, 10, 3);
                GrantFreeThemeCard(pos);
                if (boss != null)
                {
                    float backlash = Mathf.Max(26f, boss.MaxHp * 0.08f);
                    boss.Hp -= backlash;
                    boss.HitFlash = 0.30f;
                    Arcs.Add(new ArcFx { A = pos, B = boss.Pos, Tint = InkTheme.FurnaceHi });
                    ShowFloat(boss.Pos + Vector2.up * 0.54f, "破卷反噬！", InkTheme.FurnaceHi, 1.36f);
                    ShowDamage(boss, backlash, InkTheme.Heart, 1.48f, true, 91);
                    if (CountAct4Targets(Act4TargetKind.ScrollTome, ownerId) == 0)
                    {
                        boss.Act4Ward = 0f;
                        boss.Hard = StatusKind.Stun;
                        boss.HardTime = Mathf.Max(boss.HardTime, 2.0f);
                    }
                    if (boss.Hp <= 0f) Kill(boss, null);
                }
            }
            else if (kind == Act4TargetKind.OriginSeal)
            {
                ScatterAt(pos, 0.35f, false, DropKind.Gold, 12, 3);
                int left = CountAct4Targets(Act4TargetKind.OriginSeal, ownerId);
                if (phase == 3)
                {
                    RushTime = Mathf.Max(RushTime, 2.2f);
                    OriginCritTime = Mathf.Max(OriginCritTime, 2.2f);
                    for (int k = 0; k < EmitterCount && k < _fireCd.Length; k++)
                        _fireCd[k] = Mathf.Min(_fireCd[k], 0.05f);
                    ShowFloat(pos + Vector2.up * 0.42f, "太初狂暴必暴！", InkTheme.GoldHi, 1.38f);
                    AudioBus.Rush();
                }
                if (boss != null)
                {
                    float pct = phase == 3 ? 0.045f : phase == 2 ? 0.05f : 0.06f;
                    float backlash = Mathf.Max(26f, boss.MaxHp * pct);
                    boss.Hp -= backlash;
                    boss.HitFlash = 0.30f;
                    Arcs.Add(new ArcFx { A = pos, B = boss.Pos, Tint = InkTheme.GoldHi });
                    ShowDamage(boss, backlash, InkTheme.Heart, 1.50f, true, 92);
                    if (left == 0)
                    {
                        boss.Act4Ward = 0f;
                        boss.Hard = StatusKind.Stun;
                        boss.HardTime = Mathf.Max(boss.HardTime, 2.4f);
                        if (phase == 1)
                        {
                            ForcedHighTide = Mathf.Max(ForcedHighTide, 3.5f);
                            Shouts.Add(new Shout { Kind = ShoutKind.Rush, Text = "破潮卷 · 全盘涨潮！", Sub = "3.5 秒全列双倍蓄力" });
                        }
                        else if (phase == 2)
                        {
                            TriggerOriginFurnaceNexusVolley();
                            Shouts.Add(new Shout { Kind = ShoutKind.Rush, Text = "破合篆 · 炉璇满鸣！", Sub = "全盘篆炉与星璇立刻齐射" });
                        }
                    }
                    if (boss.Hp <= 0f) Kill(boss, null);
                }
            }
        }

        // 万卷阁主击碎古卷奖励：白送 1 张本关主题 ★2 字牌飞入空格（或同字升星）！
        void GrantFreeThemeCard(Vector2 fromPos)
        {
            if (Grid == null || PreviewFill) return;
            CardId gift = RollCrystalGift(0);
            if (gift == CardId.None) return;

            // 先找空格，找不到则找已有 < 3 星的同字或普通格升星
            int tc = -1, tr = -1;
            for (int r = 0; r < OpenRows && tc < 0; r++)
            for (int c = 0; c < GameConstants.Columns; c++)
                if (Open[c, r] && !Grid[c, r].HasValue && !HasCrystal(c, r))
                { tc = c; tr = r; break; }

            if (tc >= 0)
            {
                Grid[tc, tr] = gift;
                Stars[tc, tr] = 2;
                RefreshCol(tc);
                Beat(CellBeat.Upgrade, tc, tr);
                Vector2 cellPos = FieldLayout.CellPos(tc, tr);
                Arcs.Add(new ArcFx { A = fromPos, B = cellPos, Tint = InkTheme.FurnaceHi });
                ShowFloat(cellPos + Vector2.up * 0.36f, $"破卷得「{CardCatalog.Get(gift).Name}」★2！", InkTheme.GoldHi, 1.15f);
                return;
            }

            // 满盘时给随机一格未满星字 +1 星
            for (int r = 0; r < OpenRows; r++)
            for (int c = 0; c < GameConstants.Columns; c++)
            {
                if (!Open[c, r] || !Grid[c, r].HasValue || Stars[c, r] >= GameConstants.MaxStar) continue;
                Stars[c, r]++;
                RefreshCol(c);
                Beat(CellBeat.Upgrade, c, r);
                Vector2 cellPos = FieldLayout.CellPos(c, r);
                Arcs.Add(new ArcFx { A = fromPos, B = cellPos, Tint = InkTheme.FurnaceHi });
                ShowFloat(cellPos + Vector2.up * 0.36f, $"古卷赐星「{CardCatalog.Get(Grid[c, r].Value).Name}」★{EffectiveStar(c, r)}！", InkTheme.GoldHi, 1.12f);
                return;
            }
        }

        // 太初书祖二阶破阵奖励：所有篆炉格立刻蓄满 + 所有星璇格立刻齐射一发！
        void TriggerOriginFurnaceNexusVolley()
        {
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
            {
                if (!Open[c, r]) continue;
                if (Terrain[c, r] == CellTerrain.Furnace)
                {
                    FurnaceCharge[c, r] = FurnaceNeed - 1;
                    Beat(CellBeat.Fire, c, r);
                }
                else if (Terrain[c, r] == CellTerrain.Nexus)
                {
                    Vector2 pos = FieldLayout.CellPos(c, r);
                    BulletActor shot = FireBullet(pos + Vector2.up * 0.14f, Vector2.up);
                    shot.Mother = false;
                    shot.Ghost = true;
                    shot.GhostArmed = true;
                    shot.NextRow = OpenRows;
                    for (int rr = 0; rr < OpenRows; rr++)
                        if (Open[c, rr] && Grid[c, rr].HasValue && CardCatalog.Get(Grid[c, rr].Value).Wake == CardWake.Always)
                            ApplyMod(shot, Grid[c, rr].Value, EffectiveStar(c, rr));
                    SignaturePairs.Tune(shot.Mods);
                    Beat(CellBeat.Fire, c, r);
                }
            }
            AudioBus.Spell(1.12f);
        }
    }
}
