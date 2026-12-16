using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace InkLine
{
    // 整套声音都是「湿墨落在宣纸上」。
    // 按钮是纸页轻响，落子是印章，命中是一滴墨。音乐若在 Resources/Audio 里就循环，没有就静音。
    // 在 CdnManifest 里的音乐（如 bgm_battle）从云上拉，没拉到之前也是静音。
    public static class AudioBus
    {
        const float MusicHome = 0.26f;
        const float MusicBattle = 0.18f;

        static AudioSource _music;
        static AudioSource[] _voices;
        static int _next;
        static string _musicName = "";
        static bool _duck;
        static float _heroDuckUntil;
        static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, float> _readyAt = new Dictionary<string, float>();

        static float MinorGain => Time.unscaledTime < _heroDuckUntil ? 0.62f : 1f;
        static void HeroDuck(float dur = 0.14f) => _heroDuckUntil = Mathf.Max(_heroDuckUntil, Time.unscaledTime + dur);

        public static void Tap() => Cue("ui_tap", 0.72f, 0.03f, 0.035f);
        public static void Back() => Cue("ui_back", 0.7f, 0.05f, 0.02f);
        public static void Deny() => Cue("ui_deny", 0.62f, 0.08f, 0f);
        public static void Stamp() => Cue("stamp", 0.9f, 0.06f, 0.02f);
        public static void Chime() => Cue("chime", 0.82f, 0.12f, 0f);
        public static void Draft() => Cue("draft", 0.75f, 0.2f, 0f);
        public static void BattleStart() => CueOr("battle_start", "draft", 1f, 0.5f, 1f);

        // 格子上的变化。一套软胶玩具的音色：落是闷弹一下，升星往上走，成词是一串铃。
        public static void CellDrop() => CueOr("cell_drop", "stamp", 0.95f, 0.05f, 1f);
        public static void CellUpgrade(int star) => CueOr("cell_upgrade", "chime", 0.9f, 0.08f, 1f + 0.12f * Mathf.Max(0, star - 2));
        public static void CellSwap() => CueOr("cell_swap", "stamp", 0.95f, 0.06f, 1f);
        public static void WordForm() => CueOr("word_form", "chime", 1f, 0.3f, 1f);
        public static void WordBreak() => CueOr("word_break", "ui_deny", 0.8f, 0.15f, 1f);

        // 蓄力字 / 成词格蓄满触发上膛弹射音。
        public static void ChargeFire(bool word) =>
            Cue("charge_fire", (word ? 0.68f : 0.56f) * MinorGain, 0.085f, 0.04f, word ? 1.10f : 1.02f);

        // 发弹是全场最密的声音：轻快清脆的竹弩弹射，大招爆发期间自动微避让。
        public static void Shot(float pitch) =>
            Cue("shot", 0.42f * MinorGain, 0.06f, 0.06f, Mathf.Max(0.96f, pitch * 1.05f));

        // 普通命中：清脆Q弹的硬木麻将牌/皮靶脆响，音高微散，连射爽快解压。
        public static void Hit() => Cue("hit", 0.74f * MinorGain, 0.04f, 0.10f, Random.Range(0.98f, 1.08f));

        public static void HitFire() =>
            Cue("hit_fire", 0.88f * MinorGain, 0.048f, 0.06f, Random.Range(0.98f, 1.06f));

        public static void HitIce() =>
            Cue("hit_ice", 0.88f * MinorGain, 0.048f, 0.05f, Random.Range(0.98f, 1.08f));

        // 金 / 穿 / 斩 / 破：利刃劈青竹的爽脆快斩。
        public static void HitBlade() =>
            CueOr("hit_blade", "hit", 0.86f * MinorGain, 0.046f, Random.Range(0.98f, 1.10f));

        // 土 / 重 / 击退：Q弹重木槌砸裂陶砖。
        public static void HitHeavy()
        {
            CueOr("hit_heavy", "boom", 0.92f, 0.052f, Random.Range(0.98f, 1.06f));
            Cue("hit_thud", 0.48f, 0.055f, 0.04f, 1.04f);
        }

        // 风 / 水 / 毒 / 聚：折扇开合清亮风鞭。
        public static void HitWind() =>
            CueOr("hit_wind", "hit", 0.82f * MinorGain, 0.046f, Random.Range(0.98f, 1.10f));

        // 雷命中与连带传导：清脆电火花啪滋。
        public static void Zap() => CueOr("hit_zap", "hit_ice", 0.84f * MinorGain, 0.05f, Random.Range(0.98f, 1.12f));

        public static void Boom()
        {
            HeroDuck(0.12f);
            Cue("boom", 0.98f, 0.06f, 0.05f, Random.Range(0.98f, 1.06f));
            Cue("hit_thud", 0.55f, 0.06f, 0.04f, 1.0f);
        }

        // 连杀：按清亮欢快的中国大调五声音阶（宫商角徵羽高宫：0, +2, +4, +7, +9, +12）往上跳，越杀越爽快解压！
        static readonly int[] StreakSteps = { 0, 2, 4, 7, 9, 12 };
        const float StreakWindow = 0.85f;
        static int _streak;
        static float _lastKill = -10f;

        public static void Kill()
        {
            float now = Time.unscaledTime;
            _streak = now - _lastKill < StreakWindow ? Mathf.Min(_streak + 1, StreakSteps.Length - 1) : 0;
            _lastKill = now;
            if (_streak >= 2) HeroDuck(0.09f);
            float pitch = Mathf.Pow(2f, StreakSteps[_streak] / 12f);
            Cue("kill_pop", 0.98f, 0.03f, 0f, pitch);
            Cue("kill", 0.50f, 0.08f, 0.04f, 1.04f);
        }

        public static void Boss()
        {
            HeroDuck(0.28f);
            Cue("boss", 1f, 0.4f, 0f);
            Cue("boom", 0.95f, 0.2f, 0f, 0.76f);
            Cue("hit_thud", 1f, 0.4f, 0f, 0.68f);
        }
        public static void Leak() => Cue("leak", 0.86f, 0.2f, 0f);
        public static void Pickup() => Cue("pickup", 0.58f, 0.07f, 0.05f);
        // 金币入账。短促的硬币碰撞，音量留在能连着听的程度。
        public static void Coin() => Cue("coin", 0.68f, 0.05f, 0.04f);
        // 万箭齐发 / 穿云箭齐射：强劲弓弦崩响 + 破空箭雨。
        public static void Spell(float pitch)
        {
            HeroDuck(0.15f);
            Cue("spell", 0.92f, 0.14f, 0.03f, pitch);
        }
        // 敲钟怪给全场套盾：深沉铜钟震鸣。
        public static void BellShield()
        {
            Cue("chime", 0.90f, 0.2f, 0f, 0.68f);
            Cue("hit_thud", 0.82f, 0.2f, 0f, 0.76f);
        }
        // 秘卷与三字诀现场爆发专属音效（与 PairFxView 动画关键帧一一咬合）。
        public static void PairTrigger(int kind, float size)
        {
            switch (kind)
            {
                case PairFx.Collapse:
                    HeroDuck(0.26f);
                    CueOr("sfx_collapse", "boom", 1f, 0.18f, Random.Range(0.96f, 1.04f));
                    break;
                case PairFx.Needle:
                    HeroDuck(0.26f);
                    CueOr("sfx_needle", "boom", 1f, 0.16f, Random.Range(0.96f, 1.04f));
                    break;
                case PairFx.FireWheel:
                    if (size >= 2f) HeroDuck(0.20f);
                    CueOr("sfx_firewheel", "hit_fire", size >= 2f ? 0.98f : 0.72f, 0.10f,
                        size >= 2f ? Random.Range(0.94f, 1.02f) : Random.Range(1.08f, 1.18f));
                    break;
                case PairFx.Riposte:
                    CueOr("sfx_riposte", "hit_blade", 0.88f, 0.08f, Random.Range(0.95f, 1.06f));
                    break;
                case PairFx.ThunderCut:
                    HeroDuck(0.18f);
                    CueOr("sfx_thundercut", "hit_zap", 0.96f, 0.12f, Random.Range(0.96f, 1.05f));
                    break;
                case PairFx.Crumble:
                    HeroDuck(0.16f);
                    CueOr("hit_heavy", "boom", 0.96f, 0.10f, 1.02f);
                    CueOr("hit_blade", "hit", 0.68f, 0.10f, 1.04f);
                    break;
                case PairFx.Whirl:
                    CueOr("hit_wind", "hit", 0.90f, 0.10f, 1.02f);
                    CueOr("hit_wind", "hit", 0.62f, 0.04f, 1.28f);
                    break;
                case PairFx.Cloud:
                    CueOr("hit_blade", "hit", 0.78f, 0.06f, 1.18f);
                    break;
                case PairFx.Seal:
                case PairFx.Soul:
                    CueOr("sfx_seal", "chime", 0.88f, 0.10f, kind == PairFx.Soul ? 1.02f : 1.12f);
                    break;
                case PairFx.Ghost:
                    if (size >= 0.4f)
                    {
                        Cue("hit_fire", 0.82f * MinorGain, 0.07f, 0.05f, 1.12f);
                        CueOr("sfx_seal", "hit", 0.42f * MinorGain, 0.08f, 1.24f);
                    }
                    break;
                case PairFx.Shatter:
                    Cue("hit_ice", 0.92f, 0.08f, 0.04f, 1.04f);
                    CueOr("hit_zap", "hit_ice", 0.72f, 0.08f, 1.10f);
                    break;
                case PairFx.Conduct:
                    CueOr("hit_zap", "hit_ice", 0.84f, 0.08f, 1.04f);
                    break;
                case PairFx.RamEarth:
                    CueOr("hit_heavy", "boom", 0.90f, 0.10f, 1.02f);
                    break;
                case PairFx.ColdWind:
                    CueOr("hit_wind", "hit", 0.80f, 0.08f, 1.12f);
                    Cue("hit_ice", 0.65f, 0.08f, 0.04f, 1.16f);
                    break;
                case PairFx.ChainSnap:
                    CueOr("hit_blade", "hit", 0.78f, 0.07f, Random.Range(1.06f, 1.18f));
                    CueOr("sfx_seal", "chime", 0.45f, 0.09f, 1.22f);
                    break;
                case PairFx.WaterMirror:
                    CueOr("hit_ice", "chime", 0.84f, 0.08f, 1.14f);
                    CueOr("sfx_riposte", "hit_blade", 0.56f, 0.08f, 1.22f);
                    break;
                case PairFx.WealthShadow:
                    CueOr("chime", "res_star", 0.88f, 0.08f, 1.10f);
                    CueOr("hit_heavy", "hit", 0.62f, 0.09f, 1.06f);
                    break;
                case PairFx.GuardRebound:
                    HeroDuck(0.16f);
                    CueOr("sfx_riposte", "chime", 0.94f, 0.09f, 0.92f);
                    CueOr("hit_heavy", "boom", 0.72f, 0.10f, 1.04f);
                    break;
                case PairFx.ChainBreak:
                    HeroDuck(0.16f);
                    CueOr("sfx_thundercut", "hit_blade", 0.92f, 0.10f, 0.96f);
                    CueOr("hit_heavy", "boom", 0.76f, 0.10f, 1.06f);
                    break;
                case PairFx.SeaCrush:
                    HeroDuck(0.24f);
                    CueOr("sfx_collapse", "boom", 0.98f, 0.16f, 0.90f);
                    CueOr("hit_ice", "hit_wind", 0.66f, 0.12f, 0.86f);
                    break;
                case PairFx.ChainCleave:
                    HeroDuck(0.22f);
                    CueOr("sfx_thundercut", "hit_blade", 0.98f, 0.12f, 1.04f);
                    CueOr("sfx_seal", "chime", 0.62f, 0.10f, 1.18f);
                    break;
                case PairFx.MirrorExecute:
                    HeroDuck(0.26f);
                    CueOr("sfx_needle", "boom", 1f, 0.15f, 1.06f);
                    CueOr("sfx_riposte", "chime", 0.76f, 0.10f, 1.24f);
                    break;
            }
        }
        public static void ItemFire(float pitch) => CueOr("item_fire", "spell", 0.8f, 0.12f, pitch);
        // 连杀一档比一档高半个全音左右，听得出「还在往上走」。
        public static void Combo(int tier) => CueOr("combo", "res_star", 0.95f, 0.1f, 1f + 0.12f * Mathf.Clamp(tier, 0, 6));
        public static void Rush() => CueOr("rush", "item_rage", 0.95f, 0.3f, 1.15f);
        public static void Horde() => CueOr("horde", "battle_start", 1f, 0.5f, 0.85f);
        // 每个道具一段专属音，从起手一路响到生效。没入库时退回通用的丢出声。
        public static void Item(ItemId id)
        {
            string name = "item_" + id.ToString().ToLowerInvariant();
            if (Clip(name) != null) Cue(name, 1f, 0.2f, 0f, 1f);
            else ItemFire(1f);
        }
        // 回旋镖光球：一路弹一路响，连着撞上的几下按五声音阶往上爬，像弹珠台。
        const float DartChain = 0.9f;
        static int _dartChain;
        static float _lastDartHit = -10f;

        public static void PrimeDart()
        {
            Clip("dart_hit");
            Clip("dart_bounce");
            Clip("dart_end");
        }

        public static void DartHit()
        {
            float now = Time.unscaledTime;
            _dartChain = now - _lastDartHit < DartChain ? Mathf.Min(_dartChain + 1, StreakSteps.Length - 1) : 0;
            _lastDartHit = now;
            float pitch = Mathf.Pow(2f, StreakSteps[_dartChain] / 12f);
            CueOr("dart_hit", "hit_zap", 0.92f, 0.05f, pitch);
            Cue("hit_thud", 0.55f, 0.06f, 0.05f, 1.15f);
        }

        public static void DartBounce() => CueOr("dart_bounce", "ui_tap", 0.45f, 0.12f, 1f);

        public static void DartEnd()
        {
            CueOr("dart_end", "chime", 1f, 0.2f, 1f);
            Cue("hit_thud", 0.8f, 0.2f, 0f, 0.8f);
        }

        public static void ItemReady() => CueOr("item_ready", "chime", 0.55f, 0.3f, 1f);
        public static void ChestLand() => CueOr("chest_land", "stamp", 0.9f, 0.2f, 1f);
        public static void ChestUnlock() => CueOr("chest_unlock", "chime", 0.85f, 0.2f, 1f);
        public static void ChestOpen() => CueOr("chest_open", "res_unlock", 0.72f, 0.4f, 1f);
        public static void CardFlip(float pitch) => CueOr("card_flip", "ui_tap", 0.8f, 0.05f, pitch);
        public static void CardReveal(ItemQuality q)
        {
            if (q == ItemQuality.Purple) CueOr("card_rare", "chime", 1f, 0.2f, 1f);
            else if (q == ItemQuality.Blue) CueOr("card_blue", "card_flip", 0.95f, 0.08f, 1.05f);
            else CueOr("card_green", "card_flip", 0.9f, 0.06f, 1f);
        }
        public static void CardRare() => CardReveal(ItemQuality.Purple);
        public static void Win() => Cue("win", 0.9f, 0.4f, 0f);
        public static void Lose() => Cue("lose", 0.85f, 0.4f, 0f);

        // 结算页一套。新音效还没入库时退回相近的旧音效，别让演出变哑。
        public static void StarLand(int i) => CueOr("res_star", "stamp", 0.95f, 0.05f, 1f + i * 0.14f);
        public static void Confetti() => CueOr("res_confetti", "win", 0.85f, 0.4f, 1f);
        public static void CountTick() => CueOr("res_tick", "pickup", 0.42f, 0.055f, 1.15f);
        public static void Heartbeat() => CueOr("res_heart", "hit_thud", 0.8f, 0.35f, 0.8f);
        public static void Crumble() => CueOr("res_crumble", "boom", 0.9f, 0.3f, 0.85f);
        public static void UnlockSting() => CueOr("res_unlock", "chime", 0.9f, 0.3f, 1f);

        // 字卡升级。study_up 的爆点在 0.3 秒，和 StudyUpFx.Hit 对齐；品质提升再叠一条。
        public static void StudyUp() => CueOr("study_up", "res_unlock", 1f, 0.12f, 1f);
        public static void StudyTier() => CueOr("study_tier", "card_rare", 1f, 0.4f, 1f);

        // 每日残局的印章转轮。
        public static void SlotLever() => CueOr("slot_lever", "draft", 1f, 0.3f, 1f);
        public static void SlotTick(float pitch) => CueOr("slot_tick", "res_tick", 0.38f, 0.045f, pitch);
        public static void SlotStop(int reel) => CueOr("slot_stop", "stamp", 1f, 0.05f, 1f + 0.06f * reel);
        public static void SlotTense() => CueOr("slot_tense", "res_heart", 0.9f, 0.5f, 1f);
        public static void SlotJackpot() => CueOr("slot_jackpot", "study_tier", 1f, 0.5f, 1f);
        public static void SlotPair() => CueOr("slot_pair", "card_rare", 1f, 0.4f, 1f);
        public static void SlotSmall() => CueOr("slot_small", "chime", 0.9f, 0.3f, 1f);

        static void CueOr(string name, string fallback, float volume, float gap, float pitch)
        {
            Cue(Clip(name) != null ? name : fallback, volume, gap, 0f, pitch);
        }

        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt(MusicKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(MusicKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool SfxOn
        {
            get => PlayerPrefs.GetInt(SfxKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(SfxKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        const string MusicKey = "inkline.audio.music";
        const string SfxKey = "inkline.audio.sfx";

        public static void Music(string name)
        {
            if (name == _musicName) return;
            _musicName = name;
            Ensure();
            StopStream();
            _music.Stop();
            _music.clip = null;
            if (CdnAssets.Has("Audio/" + name))
            {
                PlayRemote(name);
                return;
            }
            AudioClip clip = Clip(name);
            if (clip != null) PlayClip(clip);
        }

        static void PlayClip(AudioClip clip)
        {
            _music.clip = clip;
            _music.loop = true;
            _music.volume = 0f;
            _music.Play();
        }

        // 编辑器里由 CdnAudioHook 填上。微信包走 InnerAudioContext，不经过这里。
        public static System.Func<string, AudioClip> EditorMusic;

        // 云上的长音乐提前拉好（大厅里调），进战斗时就不用等。
        public static void Warm(string name)
        {
            if (!CdnAssets.Has("Audio/" + name)) return;
            if (DouyinBridge.IsDouyin && !Application.isEditor)
            {
                DouyinBridge.MusicWarm(name, CdnAssets.Url("Audio/" + name));
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (!Application.isEditor)
            {
                Stream(name);
                return;
            }
#endif
            if (EditorMusic != null) EditorMusic(name);
        }

        public static void Duck(bool on) => _duck = on;

        static bool _dyStreamOn;
        static float _dyStreamVol;

        public static void Tick()
        {
            float bed = _musicName == "bgm_battle" || _musicName == "bgm_endless" || _musicName == "bgm_daily"
                ? MusicBattle : MusicHome;
            float target = MusicOn ? bed * (_duck ? 0.4f : 1f) : 0f;
            float step = Time.unscaledDeltaTime * 0.7f;
            if (_dyStreamOn)
            {
                float next = Mathf.MoveTowards(_dyStreamVol, target, step);
                if (Mathf.Abs(next - _dyStreamVol) > 0.002f)
                {
                    _dyStreamVol = next;
                    DouyinBridge.MusicSetVolume(_dyStreamVol);
                }
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (_stream != null && _streamOn)
            {
                _streamVol = Mathf.MoveTowards(_streamVol, target, step);
                _stream.volume = _streamVol;
            }
#endif
            if (_music == null || _music.clip == null) return;
            _music.volume = Mathf.MoveTowards(_music.volume, target, step);
        }

        static void PlayRemote(string name)
        {
            if (DouyinBridge.IsDouyin && !Application.isEditor)
            {
                _dyStreamOn = true;
                _dyStreamVol = 0f;
                DouyinBridge.MusicPlay(name, CdnAssets.Url("Audio/" + name), 0f);
                return;
            }
#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
            if (!Application.isEditor)
            {
                _stream = Stream(name);
                _streamOn = true;
                _streamVol = 0f;
                _stream.volume = 0f;
                if (Ready.Contains(name)) _stream.Play();
                return;
            }
#endif
            AudioClip local = EditorMusic != null ? EditorMusic(name) : null;
            if (local != null && _musicName == name) PlayClip(local);
        }

#if WECHAT_WASM_SDK && !DOUYIN_MINIGAME && (UNITY_MINIGAME || WEIXINMINIGAME || UNITY_WEIXINMINIGAME || MINIGAME_SUBPLATFORM_WEIXIN)
        // 微信里长音乐交给 InnerAudioContext：needDownload 让 SDK 整首下完落盘再播，下次秒开；
        // 切后台 / 来电打断后的续播 SDK 自己会做。每首只建一个，切走时暂停不销毁。
        static readonly Dictionary<string, WeChatWASM.WXInnerAudioContext> Streams =
            new Dictionary<string, WeChatWASM.WXInnerAudioContext>();
        static readonly HashSet<string> Ready = new HashSet<string>();
        static WeChatWASM.WXInnerAudioContext _stream;
        static bool _streamOn;
        static float _streamVol;

        static WeChatWASM.WXInnerAudioContext Stream(string name)
        {
            if (Streams.TryGetValue(name, out var ctx)) return ctx;
            ctx = WeChatWASM.WX.CreateInnerAudioContext(new WeChatWASM.InnerAudioContextParam
            {
                src = CdnAssets.Url("Audio/" + name),
                loop = true,
                volume = 0f,
                needDownload = true,
            });
            ctx.OnCanplay(() =>
            {
                Ready.Add(name);
                if (_musicName == name && _stream == ctx && _streamOn) ctx.Play();
            });
            ctx.OnError(e => Debug.LogWarning($"[Audio] {name} stream error {e.errCode}"));
            Streams[name] = ctx;
            return ctx;
        }

        static void StopStream()
        {
            if (_dyStreamOn)
            {
                _dyStreamOn = false;
                DouyinBridge.MusicStop();
            }
            if (_stream == null) return;
            _stream.Pause();
            _stream.volume = 0f;
            _stream = null;
            _streamOn = false;
        }
#else
        static void StopStream()
        {
            if (_dyStreamOn)
            {
                _dyStreamOn = false;
                DouyinBridge.MusicStop();
            }
        }
#endif

        public static void Sweep(Transform root)
        {
            if (root == null) return;
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].GetComponent<AudioTap>() != null) continue;
                buttons[i].gameObject.AddComponent<AudioTap>();
            }
        }

        static bool _unlocked;

        // 第一次按下去时把音效数据拉起来。微信里要等用户点过，WebAudio 才真正开，
        // 在那之前解码会失败，这一局就一直没声音。
        public static void Unlock()
        {
            if (_unlocked) return;
            _unlocked = true;
            AudioClip[] all = Resources.LoadAll<AudioClip>("Audio");
            for (int i = 0; i < all.Length; i++)
            {
                AudioClip clip = all[i];
                if (clip == null) continue;
                _clips[clip.name] = clip;
                if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            }
        }

        static void Cue(string name, float volume, float gap, float jitter, float pitch = 1f)
        {
            if (!SfxOn) return;
            float now = Time.unscaledTime;
            if (_readyAt.TryGetValue(name, out float at) && now < at) return;
            AudioClip clip = Clip(name);
            if (clip == null || clip.loadState != AudioDataLoadState.Loaded) return;
            _readyAt[name] = now + gap;
            Ensure();
            AudioSource src = Voice();
            src.pitch = pitch + (jitter > 0f ? Random.Range(-jitter, jitter) : 0f);
            src.PlayOneShot(clip, volume);
        }

        static AudioClip Clip(string name)
        {
            if (_clips.TryGetValue(name, out AudioClip cached) && cached != null) return cached;
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) return null;
            _clips[name] = clip;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            return clip;
        }

        static void Ensure()
        {
            if (_voices != null) return;
            var go = new GameObject("Audio");
            Object.DontDestroyOnLoad(go);
            _music = go.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;
            _voices = new AudioSource[20];
            for (int i = 0; i < _voices.Length; i++)
            {
                _voices[i] = go.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
                _voices[i].spatialBlend = 0f;
            }
        }

        static AudioSource Voice()
        {
            for (int i = 0; i < _voices.Length; i++)
            {
                int idx = (_next + i) % _voices.Length;
                if (!_voices[idx].isPlaying)
                {
                    _next = (idx + 1) % _voices.Length;
                    return _voices[idx];
                }
            }
            AudioSource busy = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            busy.Stop();
            return busy;
        }
    }
}
