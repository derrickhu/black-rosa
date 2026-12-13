using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

namespace InkLine
{
    [Serializable]
    public sealed class MatrixCrossPromoRule
    {
        public int rule_id;
        public string target_game_key;
        public string target_app_id;
        public string slot;
        public string title;
        public string subtitle;
        public string badge_text;
        public string gift_code;
        public string creative_id;
        public string campaign_id;
        public string utm_query;
        public int weight;
        public int min_cleared_stage;
    }

    [Serializable]
    sealed class MatrixRulesResponse
    {
        public bool ok;
        public MatrixCrossPromoRule[] rules;
    }

    /// <summary>
    /// 工作室 15 游矩阵远端热更互推服务（墨字防线 · blackrosa）：
    /// - 直连已加微信白名单的 CloudBase HTTP 域：CloudConfig.BaseUrl + "/game-analysis/api/client/matrix-rules"；
    /// - 未来在 GameOS 发行中台修改目标游戏、文案、口令、关卡门槛或开关，60 秒内全网生效，无需再发包；
    /// - 严格非阻塞：拉取异常静默降级不展示，绝不干扰主线游玩。
    /// </summary>
    public static class MatrixCrossPromoService
    {
        const string Endpoint = CloudConfig.BaseUrl + "/game-analysis/api/client/matrix-rules?source_game=" + CloudConfig.GameKey;
        const float CacheTtlSec = 300f;

        static readonly List<MatrixCrossPromoRule> Rules = new List<MatrixCrossPromoRule>();
        static readonly HashSet<string> ExposedKeys = new HashSet<string>();
        static float _lastFetchedAt = -999f;
        static bool _inflight;
        static Runner _runner;

        public static event Action Updated;

        sealed class Runner : MonoBehaviour { }

        static Runner EnsureRunner()
        {
            if (_runner != null) return _runner;
            var go = new GameObject("MatrixCrossPromoRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<Runner>();
            return _runner;
        }

        public static void Refresh(bool force = false)
        {
            if (_inflight) return;
            if (!force && _lastFetchedAt > 0f && Time.realtimeSinceStartup - _lastFetchedAt < CacheTtlSec)
                return;
            _inflight = true;
            EnsureRunner().StartCoroutine(FetchRoutine());
        }

        static IEnumerator FetchRoutine()
        {
            using (var req = UnityWebRequest.Get(Endpoint))
            {
                req.timeout = 6;
                yield return req.SendWebRequest();
                _inflight = false;
                if (req.result != UnityWebRequest.Result.Success)
                    yield break;

                string text = req.downloadHandler != null ? req.downloadHandler.text : null;
                if (string.IsNullOrEmpty(text)) yield break;

                MatrixRulesResponse parsed = null;
                try
                {
                    parsed = JsonUtility.FromJson<MatrixRulesResponse>(text);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[MatrixCrossPromo] parse error: " + e.Message);
                    yield break;
                }

                Rules.Clear();
                if (parsed != null && parsed.rules != null)
                {
                    for (int i = 0; i < parsed.rules.Length; i++)
                    {
                        var r = parsed.rules[i];
                        if (r == null || string.IsNullOrEmpty(r.target_app_id) || string.IsNullOrEmpty(r.target_game_key))
                            continue;
                        if (string.Equals(r.target_game_key, CloudConfig.GameKey, StringComparison.OrdinalIgnoreCase))
                            continue;
                        Rules.Add(r);
                    }
                    Rules.Sort((a, b) => b.weight.CompareTo(a.weight));
                }
                _lastFetchedAt = Time.realtimeSinceStartup;
                Updated?.Invoke();
            }
        }

        /// <summary>根据玩家当前通关进度选出权重最高的一条生效互推规则（未过首关门槛或中台关闭则返回 null）。</summary>
        public static MatrixCrossPromoRule PickActive(MetaProgress meta)
        {
            if (meta == null || Rules.Count == 0) return null;
            bool isDy = DouyinBridge.IsDouyin;
            for (int i = 0; i < Rules.Count; i++)
            {
                var r = Rules[i];
                if (isDy && !r.target_app_id.StartsWith("tt", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!isDy && r.target_app_id.StartsWith("tt", StringComparison.OrdinalIgnoreCase))
                    continue;
                int gate = Mathf.Max(0, r.min_cleared_stage);
                if (gate == 0 || meta.Unlocked(gate))
                    return r;
            }
            return null;
        }

        public static void MarkExposed(MatrixCrossPromoRule rule)
        {
            if (rule == null) return;
            string key = (rule.target_game_key ?? "") + ":" + (rule.creative_id ?? "");
            if (!ExposedKeys.Add(key)) return;
            Analytics.CrossPromoExpose(rule.target_game_key, rule.slot, rule.creative_id);
        }

        public static void TriggerJump(MatrixCrossPromoRule rule, Action<bool, string> onDone = null)
        {
            if (rule == null) return;
            Analytics.CrossPromoClick(rule.target_game_key, rule.slot, rule.creative_id, "jump");
            if (!string.IsNullOrEmpty(rule.gift_code))
                WxBridge.CopyText(rule.gift_code);

            string path = string.IsNullOrEmpty(rule.utm_query)
                ? "?utm_source=studio_matrix&utm_medium=" + (rule.slot ?? "settle_card") + "&from_game=" + CloudConfig.GameKey
                : (rule.utm_query.StartsWith("?", StringComparison.Ordinal) ? rule.utm_query : "?" + rule.utm_query);

            WxBridge.NavigateToMiniProgram(rule.target_app_id, path, onDone);
        }
    }
}
