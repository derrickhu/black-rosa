using System.Collections.Generic;
using UnityEngine;

namespace InkLine
{
    // 第四幕（第 20–22 章 · 墨海 / 藏经 / 太初）战场表现层：
    // 1) 首领机关靶标渲染（潮汐龙珠 / 护法古卷 / 太初砚印）；
    // 2) 实时朱金同命墨链连线（3 层硬边 LineRenderer：深墨描边 + 朱红链身 + 鎏金链芯）与经灵金色护契连线；
    // 3) 潮傀潜浪水罩、太初墨偶狂草红金光环、归墟龙君/万卷阁主/太初书祖护阵光轮。
    public sealed partial class BattleView
    {
        sealed class ChainLine
        {
            public LineRenderer Outer, Body, Core;
        }

        readonly Dictionary<int, SpriteRenderer> _act4Targets = new Dictionary<int, SpriteRenderer>();
        readonly List<ChainLine> _chainLines = new List<ChainLine>();
        readonly Vector3[] _chainPts = new Vector3[12];

        void SyncAct4(BattleWorld w)
        {
            // 1) 首领机关靶标（潮汐龙珠 / 护法古卷 / 太初砚印）
            _seen.Clear();
            Sprite pearlSp = InkSprites.Load("Vfx/tide_pearl") ?? InkFx.SoftDisc();
            Sprite tomeSp = InkSprites.Load("Vfx/scroll_tome") ?? InkFx.SoftDisc();
            Sprite sealSp = InkSprites.Load("Vfx/origin_seal") ?? InkFx.SoftDisc();

            for (int i = 0; i < w.Act4Targets.Count; i++)
            {
                Act4TargetActor t = w.Act4Targets[i];
                _seen.Add(t.Id);
                Sprite art = t.Kind == Act4TargetKind.TidePearl ? pearlSp
                    : t.Kind == Act4TargetKind.ScrollTome ? tomeSp : sealSp;
                float u = 1f - Mathf.Clamp01(t.Timer / Mathf.Max(0.1f, t.MaxTimer));
                float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * (5.5f + u * 8f) + t.Id);
                float punch = 1f + 0.24f * Mathf.Clamp01(t.Flash / 0.18f);
                Color tint = Color.white;
                if (t.Flash > 0.02f)
                    tint = Color.Lerp(Color.white, InkTheme.GoldHi, 0.55f);
                else if (t.Kind == Act4TargetKind.OriginSeal && t.Phase == 3)
                    tint = Color.Lerp(Color.white, InkTheme.ChainHi, 0.28f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f + i)));

                float bodyW = Mathf.Max(0.01f, art != null ? art.bounds.size.x : 1f);
                float targetWorldW = t.Kind == Act4TargetKind.OriginSeal ? 1.12f : 1.06f;
                float baseScale = targetWorldW / bodyW;
                SpriteRenderer sr = Bind(_act4Targets, t.Id, art, t.Pos, baseScale * pulse * punch, 12, tint);
                float rot = t.Kind == Act4TargetKind.ScrollTome
                    ? Mathf.Sin(Time.unscaledTime * 3.4f + t.Id) * 8f
                    : Time.unscaledTime * (t.Kind == Act4TargetKind.OriginSeal ? 48f : 32f) + t.Id * 37f;
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
            }
            Purge(_act4Targets);

            // 2) 实时朱金同命墨链连线 + 经灵护契金丝
            int lineIdx = 0;
            float now = Time.unscaledTime;
            for (int i = 0; i < w.ChainEdges.Count; i++)
            {
                ChainEdge edge = w.ChainEdges[i];
                EnemyActor a = w.FindLiveEnemy(edge.A);
                if (a == null) continue;
                Vector2 posB;
                if (edge.BIsTarget)
                {
                    if (!w.TryGetTargetPos(edge.B, out posB)) continue;
                }
                else
                {
                    EnemyActor b = w.FindLiveEnemy(edge.B);
                    if (b == null) continue;
                    posB = b.Pos;
                }
                float fade = Mathf.Clamp01(edge.Time / 0.55f);
                DrawTether(lineIdx++, a.Pos, posB,
                    InkTheme.Hex("2B0810"),
                    edge.BreakLinked ? InkTheme.Hex("FF2A4A") : InkTheme.Chain,
                    InkTheme.ChainHi,
                    edge.BreakLinked ? 0.13f : 0.105f,
                    fade, now + i * 0.7f);
            }

            // 经灵护契淡金经线
            for (int i = 0; i < w.Enemies.Count; i++)
            {
                EnemyActor e = w.Enemies[i];
                if (e.Dead || e.Type != EnemyId.ScrollKeeper || e.ScrollWardTarget <= 0 || e.ScrollWardTime <= 0f) continue;
                EnemyActor ally = w.FindLiveEnemy(e.ScrollWardTarget);
                if (ally == null) continue;
                DrawTether(lineIdx++, e.Pos, ally.Pos,
                    InkTheme.Hex("4D2E08"), InkTheme.Furnace, InkTheme.FurnaceHi,
                    0.085f, Mathf.Clamp01(e.ScrollWardTime / 0.4f), now * 0.8f + e.Id);
            }

            for (int i = lineIdx; i < _chainLines.Count; i++)
            {
                _chainLines[i].Outer.enabled = false;
                _chainLines[i].Body.enabled = false;
                _chainLines[i].Core.enabled = false;
            }

            // 3) 新兵与首领护阵视觉：潮傀潜浪罩、太初墨偶狂草光环、归墟/万卷/太初护阵光轮
            for (int i = 0; i < w.Enemies.Count; i++)
            {
                EnemyActor e = w.Enemies[i];
                if (e.Dead || !_enemies.TryGetValue(e.Id, out SpriteRenderer host) || host == null) continue;
                PaintAct4EnemyAura(host, e);
            }
        }

        void DrawTether(int slot, Vector2 a, Vector2 b, Color rim, Color mid, Color core, float width, float fade, float phase)
        {
            while (_chainLines.Count <= slot)
            {
                _chainLines.Add(new ChainLine
                {
                    Outer = MakeTetherLine("chainOuter", 9),
                    Body = MakeTetherLine("chainBody", 10),
                    Core = MakeTetherLine("chainCore", 11)
                });
            }
            ChainLine cl = _chainLines[slot];
            Vector2 d = b - a;
            float len = d.magnitude;
            Vector2 n = len > 0.01f ? new Vector2(-d.y / len, d.x / len) : Vector2.up;
            float sag = Mathf.Clamp(len * 0.08f, 0.04f, 0.22f);
            for (int p = 0; p < _chainPts.Length; p++)
            {
                float u = p / (float)(_chainPts.Length - 1);
                float arch = Mathf.Sin(u * Mathf.PI);
                float ripple = Mathf.Sin(u * Mathf.PI * 3f + phase * 6f) * 0.03f * arch;
                Vector2 pt = Vector2.Lerp(a, b, u) + n * (sag * arch * 0.45f + ripple) + Vector2.down * (sag * 0.35f * arch);
                _chainPts[p] = new Vector3(pt.x, pt.y, 0f);
            }

            rim.a = 0.92f * fade;
            mid.a = 0.95f * fade;
            core.a = (0.75f + 0.25f * Mathf.Sin(phase * 10f)) * fade;

            cl.Outer.enabled = true;
            cl.Outer.SetPositions(_chainPts);
            cl.Outer.widthMultiplier = width;
            cl.Outer.startColor = cl.Outer.endColor = rim;

            cl.Body.enabled = true;
            cl.Body.SetPositions(_chainPts);
            cl.Body.widthMultiplier = width * 0.62f;
            cl.Body.startColor = cl.Body.endColor = mid;

            cl.Core.enabled = true;
            cl.Core.SetPositions(_chainPts);
            cl.Core.widthMultiplier = width * 0.24f;
            cl.Core.startColor = cl.Core.endColor = core;
        }

        LineRenderer MakeTetherLine(string name, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = _chainPts.Length;
            lr.numCornerVertices = 2;
            lr.numCapVertices = 3;
            lr.sortingOrder = order;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = InkFx.SpriteMat();
            lr.enabled = false;
            return lr;
        }

        static void PaintAct4EnemyAura(SpriteRenderer host, EnemyActor e)
        {
            Transform t = host.transform.Find("act4Ward");
            SpriteRenderer sr = t != null ? t.GetComponent<SpriteRenderer>() : null;
            bool submerge = e.Type == EnemyId.TideWalker && e.TideSubmerge > 0f;
            bool frenzy = e.Type == EnemyId.OriginGolem && e.GolemFrenzy;
            bool bossWard = e.Act4Ward > 0f;
            bool on = submerge || frenzy || bossWard;
            if (!on)
            {
                if (sr != null) sr.enabled = false;
                return;
            }
            if (sr == null)
            {
                var go = new GameObject("act4Ward");
                go.transform.SetParent(host.transform, false);
                sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = InkFlowArt.VortexMask();
                InkFx.PaintSprite(sr, Color.white);
            }
            sr.enabled = true;
            sr.sortingOrder = submerge ? host.sortingOrder + 2 : host.sortingOrder - 1;
            sr.transform.localPosition = Vector3.zero;
            float speed = bossWard ? 115f : frenzy ? -160f : 75f;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * speed + e.Id * 21f);
            float pulse = (bossWard ? 1.80f : frenzy ? 1.48f : 1.32f) + 0.10f * Mathf.Sin(Time.unscaledTime * 6.5f + e.Id);
            sr.transform.localScale = Vector3.one * pulse;

            if (submerge)
            {
                sr.color = new Color(0.28f, 0.84f, 0.96f, 0.56f);
                Color hCol = host.color;
                hCol.a = 0.62f;
                host.color = hCol;
            }
            else if (frenzy)
            {
                sr.color = new Color(0.98f, 0.34f, 0.28f, 0.58f);
            }
            else if (e.Type == EnemyId.BossLeviathan)
            {
                sr.color = new Color(0.24f, 0.86f, 0.98f, 0.72f);
            }
            else if (e.Type == EnemyId.BossLibrarian)
            {
                sr.color = new Color(0.96f, 0.74f, 0.28f, 0.72f);
            }
            else
            {
                sr.color = new Color(1.0f, 0.84f, 0.34f, 0.78f);
            }
        }
    }
}
