using System;
using System.Collections.Generic;
using Gp.PublishSdk;
using UnityEngine;

namespace InkLine
{
    /// <summary>
    /// 《墨守防线》经分埋点薄门面：统一委托至 com.gp.publish-sdk 的 PublishSdk.Analytics
    /// （自动捕获微信 launch_scene / query / referrerInfo 归因触点、机型档位、网络类型、双域容灾与死信队列；编辑器不打点）。
    /// </summary>
    public static class Analytics
    {
        static bool _ready;
        static bool _sessionStarted;
        static bool _hideHooked;
        static string _boundUserId = "";
        static int _levelId;
        static string _levelName = "";
        static float _levelAt;
        static bool _levelOpen;
        static float _lastEndAt = -10f;
        static long _lastHideMs;
        static Pump _pump;

        public static int LevelId => _levelOpen ? _levelId : 0;

        static bool TelemetryDisabled
        {
            get
            {
#if PROMO_CAPTURE
                return true;
#else
                return Application.isEditor;
#endif
            }
        }

        public static void Ensure()
        {
            if (_ready) return;
            _ready = true;
            BlackRosaPublishBridge.EnsureInitialized();
            WxBridge.EnsureLaunchOptions();

            if (!TelemetryDisabled)
            {
                var go = new GameObject("Analytics");
                UnityEngine.Object.DontDestroyOnLoad(go);
                _pump = go.AddComponent<Pump>();
                _hideHooked = WxBridge.OnHide(() => OnHide("app-hide"));
                WxBridge.OnShow(OnShow);
            }
        }

        static PublishLaunchOptions BuildFallbackLaunchOptions()
        {
            WxBridge.EnsureLaunchOptions();
            string sceneStr = !string.IsNullOrEmpty(WxBridge.LaunchSceneRaw)
                ? WxBridge.LaunchSceneRaw
                : (WxBridge.LaunchScene > 0 ? WxBridge.LaunchScene.ToString() : "");
            if (string.IsNullOrEmpty(sceneStr) && string.IsNullOrEmpty(WxBridge.LaunchReferrerAppId) && WxBridge.LaunchQuery.Count == 0)
            {
                return null;
            }
            var lo = new PublishLaunchOptions
            {
                Scene = sceneStr,
                ReferrerAppId = WxBridge.LaunchReferrerAppId ?? "",
            };
            foreach (var kv in WxBridge.LaunchQuery)
            {
                if (!string.IsNullOrEmpty(kv.Key) && !string.IsNullOrEmpty(kv.Value))
                    lo.Query[kv.Key] = kv.Value;
            }
            return lo;
        }

        // 登录协程结束时调用。有 userId 同步绑定并补发 login，随后发出 session_start。
        public static void BindUser(string userId)
        {
            Ensure();
            if (TelemetryDisabled) return;

            if (!string.IsNullOrEmpty(userId) && !string.Equals(_boundUserId, userId, StringComparison.Ordinal))
            {
                _boundUserId = userId;
                PublishSdk.Analytics.SetUserId(userId, trackLogin: true, flushImmediately: true);
            }

            if (_sessionStarted) return;
            _sessionStarted = true;
            if (string.IsNullOrEmpty(PublishSdk.Analytics.LatestLaunchScene))
            {
                var fallback = BuildFallbackLaunchOptions();
                if (fallback != null)
                    PublishSdk.Analytics.CaptureLaunchAttribution(fallback, isReengagement: false);
                else
                    PublishSdk.Analytics.CaptureLaunchAttribution();
            }
            PublishSdk.Analytics.TrackSessionStart("main", string.IsNullOrEmpty(_boundUserId) ? "anon" : "confirmed");
            _ = PublishSdk.Analytics.FlushAsync("session_start");
        }

        public static void OnHide(string reason)
        {
            if (!_ready || TelemetryDisabled) return;
            if (Time.realtimeSinceStartup - _lastEndAt < 1f)
            {
                Flush();
                return;
            }
            _lastEndAt = Time.realtimeSinceStartup;
            _lastHideMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (_sessionStarted)
                PublishSdk.Analytics.TrackSessionEnd(string.IsNullOrEmpty(reason) ? "app-hide" : reason);
            Flush();
        }

        static void OnShow()
        {
            if (!_ready || TelemetryDisabled) return;
            if (_lastHideMs <= 0) return;
            long bgMs = Math.Max(0L, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - _lastHideMs);
            _lastHideMs = 0;
            var lo = BuildFallbackLaunchOptions();
            if (lo != null)
                PublishSdk.Analytics.TrackAppShow(bgMs, lo);
            else
                PublishSdk.Analytics.TrackAppShow(bgMs);
            Flush();
        }

        public static void LevelStart(int levelId, string name)
        {
            Ensure();
            if (_levelOpen) LevelFail("quit_to_home", 0);
            _levelOpen = true;
            _levelId = levelId;
            _levelName = name ?? "";
            _levelAt = Time.realtimeSinceStartup;
            if (TelemetryDisabled) return;
            PublishSdk.Analytics.TrackLevelStart(_levelId.ToString(), new Dictionary<string, object>
            {
                ["level_name"] = _levelName,
                ["mode"] = "stage",
            });
        }

        public static void LevelClear(int stars)
        {
            if (!_levelOpen) return;
            _levelOpen = false;
            if (TelemetryDisabled) return;
            long durationMs = Mathf.Max(0, Mathf.RoundToInt((Time.realtimeSinceStartup - _levelAt) * 1000f));
            PublishSdk.Analytics.TrackLevelClear(_levelId.ToString(), durationMs, new Dictionary<string, object>
            {
                ["level_name"] = _levelName,
                ["mode"] = "stage",
                ["stars"] = stars,
            });
        }

        public static void LevelFail(string reason, int progressPct)
        {
            if (!_levelOpen) return;
            _levelOpen = false;
            if (TelemetryDisabled) return;
            long durationMs = Mathf.Max(0, Mathf.RoundToInt((Time.realtimeSinceStartup - _levelAt) * 1000f));
            PublishSdk.Analytics.TrackLevelFail(_levelId.ToString(), string.IsNullOrEmpty(reason) ? "fail" : reason, durationMs, new Dictionary<string, object>
            {
                ["level_name"] = _levelName,
                ["mode"] = "stage",
                ["progress_pct"] = progressPct,
            });
        }

        public static void AdRequest(string scene, string unit)
        {
            Ensure();
            if (TelemetryDisabled) return;
            PublishSdk.Analytics.TrackAdRequest(
                string.IsNullOrEmpty(scene) ? "unknown" : scene,
                "rewarded",
                unit ?? "",
                AdExtra());
        }

        public static void AdShow(string scene, string unit)
        {
            Ensure();
            if (TelemetryDisabled) return;
            PublishSdk.Analytics.TrackAdShow(
                string.IsNullOrEmpty(scene) ? "unknown" : scene,
                "rewarded",
                unit ?? "",
                AdExtra());
        }

        public static void AdClose(string scene, string unit, bool ended)
        {
            Ensure();
            if (TelemetryDisabled) return;
            var extra = AdExtra();
            extra["is_ended"] = ended;
            PublishSdk.Analytics.TrackAdClose(
                string.IsNullOrEmpty(scene) ? "unknown" : scene,
                ended,
                "rewarded",
                unit ?? "",
                extra);
        }

        public static void AdError(string scene, string unit, string msg)
        {
            Ensure();
            if (TelemetryDisabled) return;
            PublishSdk.Analytics.TrackAdError(
                string.IsNullOrEmpty(scene) ? "unknown" : scene,
                -1,
                string.IsNullOrEmpty(msg) ? "unknown" : msg,
                "rewarded",
                unit ?? "",
                AdExtra());
        }

        // 只记发起分享，不代表对方点进来。entry 上线后不要改名。
        public static void ShareApp(string entry, string title, string imageUrl, string imageUrlId = null)
        {
            Ensure();
            if (TelemetryDisabled) return;
            var extra = new Dictionary<string, object>
            {
                ["entry_point"] = string.IsNullOrEmpty(entry) ? "wx_other" : entry,
                ["title"] = title ?? "",
                ["image_url"] = imageUrl ?? "",
                ["image_url_id"] = imageUrlId ?? "",
                ["query"] = "",
            };
            if (_levelOpen) extra["level_id"] = _levelId;
            PublishSdk.Analytics.TrackShare(string.IsNullOrEmpty(entry) ? "wx_other" : entry, extra);
            Flush();
        }

        public static void ShareTimeline(string title, string imageUrl)
        {
            Ensure();
            if (TelemetryDisabled) return;
            var extra = new Dictionary<string, object>
            {
                ["entry_point"] = "wx_timeline",
                ["title"] = title ?? "",
                ["image_url"] = imageUrl ?? "",
                ["query"] = "",
            };
            if (_levelOpen) extra["level_id"] = _levelId;
            PublishSdk.Analytics.Track("share_timeline", extra);
        }

        /// <summary>工作室 15 游矩阵跨游互推曝光（对齐 GameOS 矩阵漏斗协议）。</summary>
        public static void CrossPromoExpose(string targetGame, string slotId, string creativeId)
        {
            Ensure();
            if (TelemetryDisabled) return;
            PublishSdk.Analytics.TrackCrossPromoEvent(
                "expose",
                targetGame ?? "",
                slotId ?? "",
                creativeId ?? "",
                new Dictionary<string, object> { ["from_game"] = CloudConfig.GameKey });
        }

        /// <summary>工作室 15 游矩阵跨游互推点击（跳转前立即 Flush，防切出小程序丢埋点）。</summary>
        public static void CrossPromoClick(string targetGame, string slotId, string creativeId, string action)
        {
            Ensure();
            if (TelemetryDisabled) return;
            PublishSdk.Analytics.TrackCrossPromoEvent(
                "click",
                targetGame ?? "",
                slotId ?? "",
                creativeId ?? "",
                new Dictionary<string, object>
                {
                    ["action"] = string.IsNullOrEmpty(action) ? "jump" : action,
                    ["from_game"] = CloudConfig.GameKey,
                });
            if (string.Equals(action, "jump", StringComparison.Ordinal)) Flush();
        }

        public static void Flush()
        {
            if (!_ready || TelemetryDisabled) return;
            _ = PublishSdk.Analytics.FlushAsync("manual");
        }

        static Dictionary<string, object> AdExtra()
        {
            var extra = new Dictionary<string, object>();
            if (_levelOpen) extra["level_id"] = _levelId;
            return extra;
        }

        sealed class Pump : MonoBehaviour
        {
            float _next;

            void Update()
            {
                if (Time.realtimeSinceStartup < _next) return;
                _next = Time.realtimeSinceStartup + 15f;
                if (PublishSdk.Analytics.PendingCount > 0) Flush();
            }

            void OnApplicationPause(bool paused)
            {
                if (paused && !_hideHooked) OnHide("app-hide");
            }

            void OnApplicationQuit()
            {
                OnHide("quit");
            }
        }
    }
}
