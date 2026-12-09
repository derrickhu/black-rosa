using System.Collections.Generic;
using UnityEngine;

namespace InkLine
{
    // 第十七～十九章战场表现层：
    // 1) 破镜阵眼 / 坠星靶标 / 天劫星印机关渲染；
    // 2) 九霄神雷紫电雷池地面脉冲圈；
    // 3) 玄镜仙官冰镜光环与昊天墨圣星劫金轮。
    public sealed partial class BattleView
    {
        readonly Dictionary<int, SpriteRenderer> _act3Targets = new Dictionary<int, SpriteRenderer>();
        readonly Dictionary<int, SpriteRenderer> _thunderPools = new Dictionary<int, SpriteRenderer>();
        MaterialPropertyBlock _act3Mpb;

        void SyncAct3(BattleWorld w)
        {
            if (_act3Mpb == null) _act3Mpb = new MaterialPropertyBlock();
            // 1) 机关靶标（破镜阵眼 / 坠星 / 天劫星印）
            _seen.Clear();
            Sprite mirrorSp = InkSprites.Load("Vfx/mirror_eye") ?? InkFx.SoftDisc();
            Sprite starSp = InkSprites.Load("Vfx/star_orb") ?? InkFx.SoftDisc();
            for (int i = 0; i < w.Act3Targets.Count; i++)
            {
                Act3TargetActor t = w.Act3Targets[i];
                _seen.Add(t.Id);
                Sprite art = t.Kind == Act3TargetKind.MirrorEye ? mirrorSp : starSp;
                float u = 1f - Mathf.Clamp01(t.Timer / Mathf.Max(0.1f, t.MaxTimer));
                float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * (5.5f + u * 8f) + t.Id);
                float punch = 1f + 0.22f * Mathf.Clamp01(t.Flash / 0.18f);
                Color tint = Color.white;
                if (t.Flash > 0.02f)
                    tint = Color.Lerp(Color.white, InkTheme.GoldHi, 0.55f);
                else if (t.Kind == Act3TargetKind.CelestialSeal)
                    tint = Color.Lerp(Color.white, InkTheme.GoldHi, 0.22f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f + i)));
                float bodyW = Mathf.Max(0.01f, art != null ? art.bounds.size.x : 1f);
                float targetWorldW = t.Kind == Act3TargetKind.MirrorEye ? 1.12f : 1.02f;
                float baseScale = targetWorldW / bodyW;
                SpriteRenderer sr = Bind(_act3Targets, t.Id, art, t.Pos, baseScale * pulse * punch, 12, tint);
                float rot = t.Kind == Act3TargetKind.MirrorEye
                    ? Mathf.Sin(Time.unscaledTime * 3.2f + t.Id) * 7f
                    : Time.unscaledTime * 42f + t.Id * 30f;
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
            }
            Purge(_act3Targets);

            // 2) 九霄神雷紫电雷池（采用硬边三色流光 Shader + 外圈旋转电环，浅色宣纸上清晰立得住）
            _seen.Clear();
            Sprite poolArt = InkFlowArt.VortexMask() ?? InkFx.SoftDisc();
            Sprite ringArt = InkFlowArt.RingMask();
            Color poolCore = InkTheme.Hex("F7F0FF");
            Color poolMid = InkTheme.Hex("8A3DFF");
            Color poolRim = InkTheme.Hex("200A42");
            Color goldMid = InkTheme.Hex("FFC93C");
            for (int i = 0; i < w.ThunderPools.Count; i++)
            {
                ThunderPoolActor p = w.ThunderPools[i];
                _seen.Add(p.Id);
                float fade = Mathf.Clamp01(p.Left / 0.45f);
                float pulse = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 11f + p.Id);
                float span = p.Radius * 2.05f * pulse;
                float sUnit = poolArt != null ? Mathf.Max(0.01f, poolArt.bounds.size.x) : 1f;
                SpriteRenderer sr = Bind(_thunderPools, p.Id, poolArt, p.Pos, span / sUnit, 2, Color.white);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 75f);
                float dissolve = Mathf.Lerp(0.72f, 0.12f, fade);
                InkFlowArt.Apply(sr, _act3Mpb, poolCore, poolMid, poolRim,
                    new Vector4(2.2f, -1.8f, 1f, 1.35f),
                    new Vector4(dissolve, 0.20f, p.Id * 1.7f, 1f), 0.78f * fade);

                // 外圈紫金雷戒子层：反向旋转强化雷池边界与电弧感
                Transform rt = sr.transform.Find("rim");
                SpriteRenderer rimSr = rt != null ? rt.GetComponent<SpriteRenderer>() : null;
                if (rimSr == null && ringArt != null)
                {
                    var go = new GameObject("rim");
                    go.transform.SetParent(sr.transform, false);
                    rimSr = go.AddComponent<SpriteRenderer>();
                    rimSr.sprite = ringArt;
                }
                if (rimSr != null)
                {
                    rimSr.enabled = fade > 0.02f;
                    rimSr.sortingOrder = 3;
                    rimSr.transform.localPosition = Vector3.zero;
                    rimSr.transform.localScale = Vector3.one * (1.06f + 0.04f * Mathf.Sin(Time.unscaledTime * 16f + p.Id));
                    rimSr.transform.localRotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 155f);
                    InkFlowArt.Apply(rimSr, _act3Mpb, poolCore, goldMid, poolRim,
                        new Vector4(-2.8f, 1.6f, 1f, 1.1f),
                        new Vector4(dissolve * 0.85f, 0.16f, p.Id * 2.3f + 3f, 1f), 0.85f * fade);
                }
            }
            Purge(_thunderPools);

            // 3) 玄镜仙官与昊天墨圣护阵光轮
            for (int i = 0; i < w.Enemies.Count; i++)
            {
                EnemyActor e = w.Enemies[i];
                if (e.Dead || !_enemies.TryGetValue(e.Id, out SpriteRenderer host) || host == null) continue;
                PaintAct3BossWard(host, e);
            }
        }

        static void PaintAct3BossWard(SpriteRenderer host, EnemyActor e)
        {
            Transform t = host.transform.Find("act3Ward");
            SpriteRenderer sr = t != null ? t.GetComponent<SpriteRenderer>() : null;
            bool on = e.MirrorWard > 0f || e.CelestialArray > 0f;
            if (!on)
            {
                if (sr != null) sr.enabled = false;
                return;
            }
            if (sr == null)
            {
                var go = new GameObject("act3Ward");
                go.transform.SetParent(host.transform, false);
                sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = InkFlowArt.VortexMask();
                InkFx.PaintSprite(sr, Color.white);
            }
            sr.enabled = true;
            sr.sortingOrder = host.sortingOrder - 1;
            sr.transform.localPosition = Vector3.zero;
            bool celestial = e.CelestialArray > 0f;
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * (celestial ? 135f : -95f));
            float pulse = (celestial ? 1.82f : 1.58f) + 0.12f * Mathf.Sin(Time.unscaledTime * 6.5f);
            sr.transform.localScale = Vector3.one * pulse;
            sr.color = celestial
                ? new Color(1.0f, 0.80f, 0.28f, 0.72f)
                : new Color(0.42f, 0.88f, 1.0f, 0.68f);
        }
    }
}
