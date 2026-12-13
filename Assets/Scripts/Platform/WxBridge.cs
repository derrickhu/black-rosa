using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkLine
{
    public static class WxBridge
    {
        static Type WxType()
        {
#if DOUYIN_MINIGAME
            return null;
#else
            if (DouyinBridge.IsDouyin) return null;
            return Type.GetType("WeChatWASM.WX, Wx") ?? Type.GetType("WeChatWASM.WX");
#endif
        }

        public static void InitSdk(Action ready)
        {
            if (DouyinBridge.IsDouyin)
            {
                DouyinBridge.Init();
                ready();
                return;
            }
            var wx = WxType();
            var init = wx != null ? wx.GetMethod("InitSDK", new[] { typeof(Action<int>) }) : null;
            if (init == null)
            {
                ready();
                return;
            }
            Action<int> cb = _ => ready();
            init.Invoke(null, new object[] { cb });
        }

        // 启动封面盖住 Unity 黑屏。游戏画面画出来之后再揭，中间不要空一截。
        public static void HideLoadingCover()
        {
            if (DouyinBridge.IsDouyin) return;
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (Application.isEditor) return;
            try { WeChatWASM.WX.HideLoadingPage(); }
            catch (Exception e) { Debug.LogWarning("[Wx] hide loading " + e.Message); }
#endif
        }

        // wx.login 拿一次性 code，换 openid 在云函数里做。非微信构建直接报失败。
        public static void Login(Action<string> ok, Action<string> fail)
        {
            if (DouyinBridge.IsDouyin)
            {
                DouyinBridge.Login((code, _) => ok(code), fail);
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            WeChatWASM.WX.Login(new WeChatWASM.LoginOption
            {
                success = r => ok(r.code),
                fail = e => fail(e.errMsg)
            });
#else
            fail("not minigame");
#endif
        }

        // 切后台（锁屏、回桌面、聊天顶部）。编辑器和其它平台由调用方走 OnApplicationPause。
        public static bool OnHide(Action hide)
        {
            if (DouyinBridge.IsDouyin)
            {
                if (Application.isEditor) return false;
                DouyinBridge.Init();
                DouyinBridge.AppHidden += hide;
                return true;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (Application.isEditor) return false;
            WeChatWASM.WX.OnHide(_ => hide());
            return true;
#else
            return false;
#endif
        }

        // 启动场景值（微信 scene / 抖音 scene）与启动 query，供经分归因上报。
        public static int LaunchScene { get; private set; }
        public static string LaunchSceneRaw { get; private set; } = "";
        public static string LaunchReferrerAppId { get; private set; } = "";
        public static readonly Dictionary<string, string> LaunchQuery = new Dictionary<string, string>(StringComparer.Ordinal);
        static bool _launchOptionsHooked;

        public static void EnsureLaunchOptions()
        {
            if (_launchOptionsHooked) return;
            _launchOptionsHooked = true;
            if (DouyinBridge.IsDouyin)
            {
                if (Application.isEditor) return;
                DouyinBridge.Init();
                SyncDouyinLaunchOptions();
                DouyinBridge.AppShown += SyncDouyinLaunchOptions;
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (Application.isEditor) return;
            try
            {
                var opt = WeChatWASM.WX.GetLaunchOptionsSync();
                CaptureLaunchPayload(opt);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxLaunch] GetLaunchOptionsSync failed: " + e.Message);
            }
            try
            {
                WeChatWASM.WX.OnShow(res => CaptureLaunchPayload(res));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxLaunch] OnShow hook failed: " + e.Message);
            }
#endif
        }

        static void SyncDouyinLaunchOptions()
        {
            DouyinBridge.RefreshLaunchInfo();
            if (!string.IsNullOrEmpty(DouyinBridge.LaunchScene))
            {
                LaunchSceneRaw = DouyinBridge.LaunchScene;
                if (int.TryParse(DouyinBridge.LaunchScene, out int parsed) && parsed > 0)
                    LaunchScene = parsed;
            }
            if (!string.IsNullOrEmpty(DouyinBridge.LaunchReferrerAppId))
                LaunchReferrerAppId = DouyinBridge.LaunchReferrerAppId;
            foreach (var kv in DouyinBridge.LaunchQuery)
            {
                if (!string.IsNullOrEmpty(kv.Key) && !string.IsNullOrEmpty(kv.Value))
                    LaunchQuery[kv.Key] = kv.Value;
            }
        }

        static void CaptureLaunchPayload(object payload)
        {
            if (payload == null) return;
            try
            {
                object scObj = Member(payload, "scene");
                if (scObj != null)
                {
                    string raw = Convert.ToString(scObj);
                    if (!string.IsNullOrEmpty(raw)) LaunchSceneRaw = raw;
                    int sc = Convert.ToInt32(scObj);
                    if (sc > 0) LaunchScene = sc;
                }
                object qObj = Member(payload, "query");
                if (qObj is IDictionary<string, string> dict)
                {
                    foreach (var kv in dict)
                    {
                        if (!string.IsNullOrEmpty(kv.Key) && !string.IsNullOrEmpty(kv.Value))
                            LaunchQuery[kv.Key] = kv.Value;
                    }
                }
                object refObj = Member(payload, "referrerInfo");
                if (refObj != null)
                {
                    object appIdObj = Member(refObj, "appId");
                    string appId = appIdObj != null ? Convert.ToString(appIdObj) : "";
                    if (!string.IsNullOrEmpty(appId)) LaunchReferrerAppId = appId;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[WxLaunch] parse payload failed: " + e.Message);
            }
        }

        // 真机上才有小游戏原生的授权与激励广告；编辑器以外的小游戏真机为 true。
        public static bool CanAskProfile
        {
            get
            {
                if (DouyinBridge.IsDouyin) return !Application.isEditor;
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
                return !Application.isEditor;
#else
                return false;
#endif
            }
        }

        // 后台改过隐私协议之后，微信需过隐私弹窗；抖音 game.json 已配 usePrivacyCheck=true 由宿主接管不重复弹。
        public static bool PrivacyAgreed { get; private set; }

        static bool _privacyBusy;
        static Action<bool> _privacyWait;

        public static void EnsurePrivacy(Action<bool> done)
        {
            if (DouyinBridge.IsDouyin || !CanAskProfile || PrivacyAgreed)
            {
                if (DouyinBridge.IsDouyin || !CanAskProfile) PrivacyAgreed = true;
                done?.Invoke(true);
                return;
            }
            _privacyWait += done;
            if (_privacyBusy) return;
            _privacyBusy = true;
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            try
            {
                WeChatWASM.WX.RequirePrivacyAuthorize(new WeChatWASM.RequirePrivacyAuthorizeOption
                {
                    success = _ => FinishPrivacy(true),
                    fail = _ => FinishPrivacy(false),
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Privacy] " + e.Message);
                FinishPrivacy(true);
            }
#else
            FinishPrivacy(true);
#endif
        }

        static void FinishPrivacy(bool ok)
        {
            _privacyBusy = false;
            if (ok) PrivacyAgreed = true;
            Action<bool> wait = _privacyWait;
            _privacyWait = null;
            wait?.Invoke(ok);
        }

#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
        static WeChatWASM.WXUserInfoButton _infoBtn;
#endif

        // 微信用透明原生按钮拿昵称头像；抖音走 RankPanel 按钮直调 DouyinBridge.RequestUserProfile。
        public static void ShowProfileButton(Rect screenRect, Action<string, string, string> got)
        {
            HideProfileButton();
            if (DouyinBridge.IsDouyin) return;
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (Application.isEditor) return;
            RectInt r = ToPhysical(screenRect);
            _infoBtn = WeChatWASM.WX.CreateUserInfoButton(r.x, r.y, r.width, r.height, "zh_CN", false);
            _infoBtn.OnTap(res =>
            {
                if (res == null || string.IsNullOrEmpty(res.userInfo.nickName))
                {
                    string err = res == null ? "no response" : (res.errCode + " " + res.errMsg);
                    Debug.LogWarning("[Profile] " + err);
                    got(null, null, err);
                    return;
                }
                got(res.userInfo.nickName, res.userInfo.avatarUrl ?? "", null);
            });
            _infoBtn.Show();
#endif
        }

        public static void AskOpenSetting(string content, Action<bool> done)
        {
            if (DouyinBridge.IsDouyin)
            {
                DouyinBridge.AskOpenSetting(content, done);
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (!Application.isEditor)
            {
                WeChatWASM.WX.ShowModal(new WeChatWASM.ShowModalOption
                {
                    title = "需要你的授权",
                    content = content,
                    confirmText = "去设置",
                    cancelText = "取消",
                    showCancel = true,
                    success = m =>
                    {
                        if (!m.confirm) { done?.Invoke(false); return; }
                        WeChatWASM.WX.OpenSetting(new WeChatWASM.OpenSettingOption
                        {
                            success = s =>
                            {
                                bool ok = s.authSetting != null && s.authSetting.ContainsKey("scope.userInfo")
                                          && s.authSetting["scope.userInfo"];
                                done?.Invoke(ok);
                            },
                            fail = _ => done?.Invoke(false),
                        });
                    },
                    fail = _ => done?.Invoke(false),
                });
                return;
            }
#endif
            done?.Invoke(false);
        }

        public static void HideProfileButton()
        {
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (_infoBtn == null) return;
            _infoBtn.Destroy();
            _infoBtn = null;
#endif
        }

        // 微信游戏圈入口；抖音端严格禁用（fail-closed）。
        public static bool CanUseClub => !DouyinBridge.IsDouyin && CanAskProfile;

#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
        static WeChatWASM.WXGameClubButton _clubBtn;
#endif

        public static void ShowClubButton(Rect screenRect)
        {
            if (DouyinBridge.IsDouyin) return;
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (Application.isEditor) return;
            RectInt r = ToWindow(screenRect);
            int font = Mathf.Max(16, r.height);
            if (_clubBtn != null)
            {
                WeChatWASM.WXGameClubButtonStyle s = _clubBtn.style;
                s.left = r.x;
                s.top = r.y;
                s.width = r.width;
                s.height = r.height;
                s.fontSize = font;
                s.lineHeight = font;
                return;
            }
            _clubBtn = WeChatWASM.WX.CreateGameClubButton(new WeChatWASM.WXCreateGameClubButtonParam
            {
                type = WeChatWASM.GameClubButtonType.text,
                text = "　　",
                style = new WeChatWASM.GameClubButtonStyle
                {
                    left = r.x,
                    top = r.y,
                    width = r.width,
                    height = r.height,
                    backgroundColor = "rgba(0,0,0,0)",
                    borderColor = "rgba(0,0,0,0)",
                    borderWidth = 0,
                    borderRadius = 0,
                    color = "rgba(0,0,0,0)",
                    textAlign = WeChatWASM.GameClubButtonTextAlign.center,
                    fontSize = font,
                    lineHeight = font,
                },
            });
            _clubBtn?.Show();
#endif
        }

        public static void HideClubButton()
        {
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (_clubBtn == null) return;
            _clubBtn.Destroy();
            _clubBtn = null;
#endif
        }

        public static void GameClubData(int dataType, Action<string, string, string> done)
        {
            if (DouyinBridge.IsDouyin)
            {
                done(null, null, "not wx");
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (!Application.isEditor)
            {
                WeChatWASM.WX.GetGameClubData(new WeChatWASM.GetGameClubDataOption
                {
                    dataTypeList = new[] { new WeChatWASM.DataType { type = dataType } },
                    success = r => done(r.encryptedData, r.iv, string.IsNullOrEmpty(r.encryptedData) ? "empty" : null),
                    fail = e => done(null, null, e != null ? e.errMsg : "fail"),
                });
                return;
            }
#endif
            done(null, null, "not minigame");
        }

        static bool _shareOn;

        public static void InstallShare()
        {
            if (_shareOn) return;
            _shareOn = true;
            if (DouyinBridge.IsDouyin)
            {
                if (Application.isEditor) return;
                ShareCatalog.Card card = ShareCatalog.Pick();
                DouyinBridge.InstallShare(card.Title, "");
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (Application.isEditor) return;
            try
            {
                WeChatWASM.WX.ShowShareMenu(new WeChatWASM.ShowShareMenuOption
                {
                    menus = new[] { "shareAppMessage", "shareTimeline" },
                });
                WeChatWASM.WX.OnShareAppMessage(MessageOf(ShareCatalog.Pick()), done =>
                {
                    ShareCatalog.Card card = ShareCatalog.Pick();
                    Analytics.ShareApp("wx_menu", card.Title, card.ImageUrl, card.ImageUrlId);
                    done(MessageOf(card));
                });
                WeChatWASM.WX.OnShareTimeline(done =>
                {
                    ShareCatalog.Card card = ShareCatalog.Pick();
                    Analytics.ShareTimeline(card.Title, card.ImageUrl);
                    done(TimelineOf(card));
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Share] " + e.Message);
            }
#endif
        }

        public static void Share()
        {
            if (DouyinBridge.IsDouyin)
            {
                if (Application.isEditor) return;
                ShareCatalog.Card dyCard = ShareCatalog.Pick();
                Analytics.ShareApp("dy_share_game", dyCard.Title, "", "");
                DouyinBridge.ShareAppMessage(dyCard.Title, "", null, null);
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (Application.isEditor) return;
            ShareCatalog.Card card = ShareCatalog.Pick();
            Analytics.ShareApp("api_share_game", card.Title, card.ImageUrl, card.ImageUrlId);
            WeChatWASM.WX.ShareAppMessage(ActiveOf(card));
#endif
        }

        static Action _shareOk;
        static Action _shareNo;
        static float _shareAt;

        public static void ShareForReward(Action onOk, Action onNo)
        {
            ShareForReward(ShareCatalog.PickRevive(), "battle_revive", onOk, onNo);
        }

        public static void ShareForReward(ShareCatalog.Card card, string entry, Action onOk, Action onNo)
        {
            if (DouyinBridge.IsDouyin)
            {
                if (Application.isEditor)
                {
                    onOk?.Invoke();
                    return;
                }
                Analytics.ShareApp(entry, card.Title, "", "");
                DouyinBridge.ShareAppMessage(card.Title, "", onOk, onNo);
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (Application.isEditor)
            {
                onOk?.Invoke();
                return;
            }
            _shareOk = onOk;
            _shareNo = onNo;
            _shareAt = Time.realtimeSinceStartup;
            try
            {
                Analytics.ShareApp(entry, card.Title, card.ImageUrl, card.ImageUrlId);
                WeChatWASM.WX.ShareAppMessage(ActiveOf(card));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Share] " + e.Message);
                Action no = _shareNo;
                _shareOk = null;
                _shareNo = null;
                no?.Invoke();
            }
#else
            onOk?.Invoke();
#endif
        }

        public static void FinishShareReturn()
        {
            if (_shareOk == null && _shareNo == null) return;
            Action ok = _shareOk;
            Action no = _shareNo;
            float leftFor = Time.realtimeSinceStartup - _shareAt;
            _shareOk = null;
            _shareNo = null;
            if (leftFor >= 0.8f) ok?.Invoke();
            else no?.Invoke();
        }

        public static void CancelShareReturn()
        {
            _shareOk = null;
            _shareNo = null;
            if (DouyinBridge.IsDouyin) DouyinBridge.CancelShare();
        }

#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
        static WeChatWASM.WXShareAppMessageParam MessageOf(ShareCatalog.Card card)
        {
            var p = new WeChatWASM.WXShareAppMessageParam
            {
                title = card.Title,
                toCurrentGroup = true,
            };
            if (ShareCatalog.HasImage(card))
            {
                p.imageUrlId = card.ImageUrlId;
                p.imageUrl = card.ImageUrl;
            }
            return p;
        }

        static WeChatWASM.OnShareTimelineListenerResult TimelineOf(ShareCatalog.Card card)
        {
            var p = new WeChatWASM.OnShareTimelineListenerResult { title = card.Title };
            if (ShareCatalog.HasImage(card))
            {
                p.imageUrlId = card.ImageUrlId;
                p.imageUrl = card.ImageUrl;
            }
            return p;
        }

        static WeChatWASM.ShareAppMessageOption ActiveOf(ShareCatalog.Card card)
        {
            var p = new WeChatWASM.ShareAppMessageOption { title = card.Title };
            if (ShareCatalog.HasImage(card))
            {
                p.imageUrlId = card.ImageUrlId;
                p.imageUrl = card.ImageUrl;
            }
            return p;
        }
#endif

        public static bool OnShow(Action show)
        {
            if (DouyinBridge.IsDouyin)
            {
                if (Application.isEditor) return false;
                DouyinBridge.Init();
                DouyinBridge.AppShown += show;
                return true;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (Application.isEditor) return false;
            WeChatWASM.WX.OnShow(_ => show());
            return true;
#else
            return false;
#endif
        }

        static RectInt ToWindow(Rect screenRect)
        {
            float winW = Num(SystemInfo(), "windowWidth");
            float winH = Num(SystemInfo(), "windowHeight");
            float sx = winW > 0f ? winW / Mathf.Max(1, Screen.width) : 1f;
            float sy = winH > 0f ? winH / Mathf.Max(1, Screen.height) : sx;
            return new RectInt(
                Mathf.RoundToInt(screenRect.xMin * sx),
                Mathf.RoundToInt((Screen.height - screenRect.yMax) * sy),
                Mathf.Max(1, Mathf.RoundToInt(screenRect.width * sx)),
                Mathf.Max(1, Mathf.RoundToInt(screenRect.height * sy)));
        }

        static RectInt ToPhysical(Rect screenRect)
        {
            float winW = Num(SystemInfo(), "windowWidth");
            float dpr = Num(SystemInfo(), "pixelRatio");
            if (dpr < 1f) dpr = 1f;
            float scale = winW > 0f && Screen.width < winW * 1.5f ? dpr : 1f;
            return TopLeft(screenRect, scale);
        }

        static RectInt TopLeft(Rect screenRect, float scale)
        {
            return new RectInt(
                Mathf.RoundToInt(screenRect.xMin * scale),
                Mathf.RoundToInt((Screen.height - screenRect.yMax) * scale),
                Mathf.Max(1, Mathf.RoundToInt(screenRect.width * scale)),
                Mathf.Max(1, Mathf.RoundToInt(screenRect.height * scale)));
        }

        static Font _sysFont;
        static bool _sysFontAsked;
        static Action<Font> _sysFontWait;

        public static void SystemFont(Action<Font> done)
        {
            if (_sysFont != null || (_sysFontAsked && _sysFontWait == null)) { done(_sysFont); return; }
            _sysFontWait += done;
            if (_sysFontAsked) return;
            _sysFontAsked = true;
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (!Application.isEditor && !DouyinBridge.IsDouyin)
            {
                WeChatWASM.WX.GetWXFont(null, f => FinishFont(f));
                return;
            }
#endif
            if (DouyinBridge.IsDouyin && !Application.isEditor)
            {
                FinishFont(null);
                return;
            }
            FinishFont(Font.CreateDynamicFontFromOSFont(
                new[] { "PingFang SC", "Heiti SC", "Noto Sans CJK SC", "Arial Unicode MS" }, 28));
        }

        static void FinishFont(Font f)
        {
            _sysFont = f;
            Action<Font> wait = _sysFontWait;
            _sysFontWait = null;
            wait?.Invoke(f);
        }

        public static void KeepRuntime()
        {
            if (DouyinBridge.IsDouyin) return;
            var wx = WxType();
            wx?.GetMethod("GetSystemInfoSync", Type.EmptyTypes)?.Invoke(null, null);
        }

        public static void OverrideTouch(GameObject es)
        {
            if (DouyinBridge.IsDouyin) return;
            var t = Type.GetType("WXTouchInputOverride, Wx") ?? Type.GetType("WXTouchInputOverride");
            if (t == null || es.GetComponent(t) != null) return;
            es.AddComponent(t);
        }

        public static bool IsSimulator
        {
            get
            {
                if (Application.isEditor) return true;
                if (DouyinBridge.IsDouyin) return DouyinBridge.IsDevtools;
                try
                {
                    object raw = Member(SystemInfo(), "platform");
                    string name = raw as string;
                    return name != null && name.Equals("devtools", StringComparison.OrdinalIgnoreCase);
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        public static bool IsMiniGame
        {
            get
            {
                if (DouyinBridge.IsDouyin && !Application.isEditor) return true;
#if DOUYIN_MINIGAME || UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN
                return true;
#else
                string p = Application.platform.ToString();
                return p.IndexOf("MiniGame", StringComparison.OrdinalIgnoreCase) >= 0
                    || p.IndexOf("Weixin", StringComparison.OrdinalIgnoreCase) >= 0;
#endif
            }
        }

        static float _capsule = float.NaN;

        public static float CapsuleBottomFrac()
        {
            if (!float.IsNaN(_capsule)) return _capsule;
            if (DouyinBridge.IsDouyin)
            {
                if (Application.isEditor) { _capsule = -1f; return _capsule; }
                _capsule = 0.095f;
                if (DouyinBridge.TryGetSafeAreaFracs(out _, out _, out float dyCap) && dyCap > 0f)
                    _capsule = dyCap;
                return _capsule;
            }
            _capsule = IsMiniGame ? 0.095f : -1f;
            try
            {
                Type wx = WxType();
                object rect = wx?.GetMethod("GetMenuButtonBoundingClientRect", Type.EmptyTypes)
                                 ?.Invoke(null, null);
                float bottom = Num(rect, "bottom");
                float screenH = Num(SystemInfo(), "screenHeight");
                if (bottom > 0f && screenH > 0f) _capsule = bottom / screenH;
            }
            catch (Exception) { }
            return _capsule;
        }

        static Vector2 _inset = new Vector2(float.NaN, float.NaN);

        public static Vector2 SafeInsetFrac()
        {
            if (!float.IsNaN(_inset.x)) return _inset;
            _inset = new Vector2(-1f, -1f);
            if (DouyinBridge.IsDouyin)
            {
                if (!Application.isEditor && DouyinBridge.TryGetSafeAreaFracs(out float top, out float bot, out _))
                    _inset = new Vector2(top, bot);
                return _inset;
            }
            try
            {
                object sys = SystemInfo();
                float screenH = Num(sys, "screenHeight");
                object area = Member(sys, "safeArea");
                float top = Num(area, "top");
                float bottom = Num(area, "bottom");
                if (screenH > 0f && bottom > top && bottom <= screenH)
                    _inset = new Vector2(top / screenH, (screenH - bottom) / screenH);
            }
            catch (Exception) { }
            return _inset;
        }

        static object SystemInfo()
        {
            Type wx = WxType();
            return wx?.GetMethod("GetSystemInfoSync", Type.EmptyTypes)?.Invoke(null, null);
        }

        static object Member(object o, string name)
        {
            if (o == null) return null;
            Type t = o.GetType();
            var f = t.GetField(name);
            if (f != null) return f.GetValue(o);
            var p = t.GetProperty(name);
            return p?.GetValue(o);
        }

        static float Num(object o, string name)
        {
            object v = Member(o, name);
            return v == null ? 0f : Convert.ToSingle(v);
        }

        public static bool IsWeChatRuntime
        {
            get
            {
                if (DouyinBridge.IsDouyin) return false;
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
                return !Application.isEditor;
#else
                return false;
#endif
            }
        }

        public static void CopyText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (DouyinBridge.IsDouyin)
            {
                DouyinBridge.CopyText(text);
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (!Application.isEditor)
            {
                try
                {
                    WeChatWASM.WX.SetClipboardData(new WeChatWASM.SetClipboardDataOption
                    {
                        data = text,
                        fail = e => Debug.LogWarning("[Wx] setClipboard fail " + e?.errMsg)
                    });
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Wx] setClipboard " + e.Message);
                }
            }
#endif
            GUIUtility.systemCopyBuffer = text;
        }

        public static void NavigateToMiniProgram(string appId, string path, Action<bool, string> done = null)
        {
            if (string.IsNullOrEmpty(appId))
            {
                done?.Invoke(false, "empty_appid");
                return;
            }
            if (DouyinBridge.IsDouyin)
            {
                DouyinBridge.NavigateToMiniProgram(appId, path, done);
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (!Application.isEditor)
            {
                try
                {
                    WeChatWASM.WX.NavigateToMiniProgram(new WeChatWASM.NavigateToMiniProgramOption
                    {
                        appId = appId,
                        path = path ?? "",
                        envVersion = "release",
                        success = _ => done?.Invoke(true, "ok"),
                        fail = err =>
                        {
                            string msg = err != null ? (err.errMsg ?? "fail") : "fail";
                            Debug.LogWarning("[Wx] navigateToMiniProgram fail " + msg);
                            done?.Invoke(false, msg);
                        }
                    });
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Wx] navigateToMiniProgram " + e.Message);
                    done?.Invoke(false, e.Message);
                    return;
                }
            }
#endif
            Debug.Log("[Wx] preview navigateToMiniProgram appId=" + appId + " path=" + path);
            done?.Invoke(false, "editor_preview");
        }
    }
}
