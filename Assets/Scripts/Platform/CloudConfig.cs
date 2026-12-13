namespace InkLine
{
    // 后端是 CloudBase 云函数 cloudfunctions/blackrosa-api，和 huahua / caizhu 同一个环境。
    // GameKey、云函数目录名、云端 GAME_KEY 环境变量三处必须一致。
    // 新建网关路由要几分钟才能从 service 域名访问，刚建时会报 INVALID_PATH。
    public static class CloudConfig
    {
        public const string GameKey = "blackrosa";
        public const string DouyinAppId = "tte70791ba797641fd07";
        public const string BaseUrl = "https://rosa-env-d7grf78r5dbd37323.service.tcloudbase.com";
        const string Prefix = "/" + GameKey + "-api";

#if DOUYIN_MINIGAME
        const string ChannelSuffix = "_tt";
#else
        const string ChannelSuffix = "";
#endif

        public const string LoginPath = Prefix + "/login";
        public const string PullPath = Prefix + "/save/pull";
        public const string PushPath = Prefix + "/save/push";
        public const string RankSubmitPath = Prefix + "/rank/submit";
        public const string RankListPath = Prefix + "/rank/list";
        public const string GameClubDailyPath = Prefix + "/gameclub/daily";
        public const string WechatGiftQueryPath = Prefix + "/wechat-gift/queryPending";
        public const string WechatGiftMarkPath = Prefix + "/wechat-gift/markGranted";
        public const string WechatGiftGrantedKey = GameKey + "_wechat_gift_granted_ids" + ChannelSuffix;
        public const string MailListPath = Prefix + "/mail/list";
        public const string MailClaimPath = Prefix + "/mail/claim";
        public const int RankListLimit = 50;

        public const int RequestTimeoutSec = 10;
        public const int SchemaVersion = 1;

        // 只存本机，不上云；微信与抖音按 ChannelSuffix 严格隔离防串档。
        public const string TokenKey = GameKey + "_token" + ChannelSuffix;
        public const string AnonKey = GameKey + "_anon_id" + ChannelSuffix;
        public const string SyncMetaKey = GameKey + "_cloud_meta" + ChannelSuffix;
        public const string ProfileKey = GameKey + "_wx_profile" + ChannelSuffix;
        public const string RankSentKey = GameKey + "_rank_sent" + ChannelSuffix;

        public const float StartupTimeout = 6f;
        public const float Debounce = 1.5f;
        public const float BaseDelay = 1.5f;
        public const float MaxBackoff = 30f;
        public const int MaxFail = 5;
        public const float RetryInterval = 60f;
    }
}
