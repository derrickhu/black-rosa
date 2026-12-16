using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkLine
{
    public sealed class EnemyActor
    {
        public int Id;
        public EnemyId Type;
        public Vector2 Pos;
        public float Hp;
        public float MaxHp;
        public float Speed;
        public float Radius;
        public int Gold;
        public float Ink;
        public bool Shield;
        public bool Strafe;
        public bool PreferEmpty;
        public bool IsBoss;
        public bool ColorPhase;
        public float Armor;        // 每发固定减伤，保底仍掉 1
        public float RageSpeed;    // 半血后的速度倍率，1 表示不狂化
        public bool StunImmune;    // 冻/晕降级成缓
        public bool NoKnock;       // 退/风推不动
        public float HealAura;     // 每秒奶范围内的其他敌人
        public int SplitCount;     // 死后在原地裂出几只墨粒
        public bool Dead;
        // 成群刷出来时分到的血量份额。裂出来的墨粒照这个份额继承 ——
        // 不继承的话，一只被拆成两只的双生就会裂出双份满血的墨粒。
        public float HpShare = 1f;
        // 第几波刷出来的，裂出来的跟着母体。整波死光时给炮台一阵狂暴。
        public int Wave = -1;
        // 墨潮里拆成两半的那一只不再掷宝箱，一对合起来才是表里那一只。
        public bool NoChest;
        public float BurnDps;
        public float BurnTime;
        public float PoisonDps;
        public float PoisonTime;
        public int PoisonStacks;
        // 灼烧 / 中毒每帧只掉零点几，攒够整数再飘，DotClock 控制多久飘一次。
        public float BurnShown;
        public float PoisonShown;
        public float DotClock;
        public float Slow = 1f;
        public float SlowTime;
        // 硬控同时只生效一个，输的那个降级成等时长的缓。
        public StatusKind Hard = StatusKind.None;
        public float HardTime;
        public float StunGuard;
        public float HoldTime;     // 土的落地硬直，不算硬控
        public float ConfuseCd;
        public float ConfuseBite;
        public float PoisonLeech;  // 蚀生：毒伤入吸血池的每波上限，0 表示不入
        public float Shock;        // 焦雷：晕结束时要补的那一下
        public int BurnLook;       // 身上这把火是哪种秘卷火，见 BurnLooks
        public float LeechFxCd;
        public float StrafeDir = 1f;
        public float HitFlash;
        // 挨打时往后一顿。纯表现，不进碰撞，由视图加到绘制位置上。
        public Vector2 Recoil;
        public bool Colored;
        // 秒杀定身：光刀插在身上停一下，到点爆开才算死。期间不吃别的炮弹，也不往前走。
        public float Doom;
        public ShotMods DoomBy;
        // 击退的冲击波把它一路顶回去，顶完这段才接着走。
        public float KnockLeft;
        // 聚 / 旋风 / 坍缩的平滑向心拉扯偏移，大约 0.16 秒拉到位，告别单帧瞬移。
        public Vector2 PullLeft;
        // 魔化词缀（精英、魔化词缀局）：见 DemonKind。Ward 是它自己带的减伤比例，和魔气护体相加。
        public DemonKind Demon;
        public float Ward;
        // 第二幕。Vuln 是破的易伤比例；Hidden 是墨影 / 幻影还没被炮弹本体打中显形。
        public float Vuln;
        public float VulnTime;
        // 烈度印章。HardAmp：冻 / 晕期间额外受伤，硬控结束就不算；Mark：被推拉之后一小段额外受伤。
        public float HardAmp;
        public float MarkAmp;
        public float MarkTime;
        public bool Hidden;
        public float SkillSeal;   // 封：这段时间里不放技能
        public float ShieldAura;
        public float Bell;
        public float AuraCd;
        public int Phantoms;
        // 盾是别人挂上去的（墨僧、钟魔、魔化），视图要另画一圈罩子。
        public bool ShieldGiven;
        // 第十五、十六章：鼓吏擂鼓冷却与提速时长、判官落印冷却、魔尊渊墨护壁时长。
        public float FinaleCd;
        public float DrumBoost;
        public float AbyssVortex;
        public int AbyssWallHits;
        public bool OverdueEnraged;
        // 第十七～十九章：踏星卫瞬步标记、玄镜仙官宝镜护体、昊天墨圣星劫阵阶段。
        public bool StarStepped;
        public float MirrorWard;
        public float CelestialArray;
        public int CelestialPhase;
        // 第二十～二十二章（第四幕）：同命墨链、潮傀潜浪、经灵护契、太初墨偶双相、归墟/万卷/太初三阶。
        public float ChainTime;
        public float TideDist;
        public float TideSubmerge;
        public float TideBrokenVuln;
        public int ScrollWardOwner;
        public int ScrollWardTarget;
        public float ScrollWardTime;
        public bool GolemFrenzy;
        public float Act4Ward;
        public int Act4Phase;
        public float Act4DustCd;

        public bool Held => HardTime > 0f && (Hard == StatusKind.Freeze || Hard == StatusKind.Stun);
        public bool Confused => HardTime > 0f && Hard == StatusKind.Confuse;
        public bool Frozen => HardTime > 0f && Hard == StatusKind.Freeze;
    }

    public enum DemonKind { None, Shield, Swift, Ward }

    // 只留运动学，所有字带来的改动都在 Mods 里。
    public sealed class BulletActor
    {
        public int Id;
        public Vector2 Pos;
        public Vector2 Vel;
        public float Radius = 0.11f;
        public int NextRow;
        public bool Dead;
        public bool Mother = true;
        public bool Returning;     // 返：已经折回来往下飞
        public bool Ghost;         // 影弹：不再套第二发
        public bool GhostArmed;
        public bool MirrorBounce;  // 镜影折射弹：撞左右场边可镜面反弹一次回场
        public int ChargedMask;
        public int SplitMask;
        public int NexusMask;
        public int TideMask;
        public int FurnaceMask;
        public readonly ShotMods Mods = new ShotMods();
        public readonly HashSet<int> HitIds = new HashSet<int>();
    }

    // 飘字的四种读法。数字和字要长得不一样，否则满屏都是同一种噪音。
    public enum PopKind { Damage, Crit, Word, Heal }

    public sealed class FloatText
    {
        public int Id;
        // 同一只怪身上的连续伤害并进同一个数往上滚。一炮打十下就飘十个 1，
        // 是这套战斗最吵也最看不懂的地方 —— 累加之后玩家读到的是「这一轮打掉多少」。
        public int OwnerId;
        // 同一只怪身上，炮弹伤害、灼烧、中毒各滚各的数，Tag 不同不合并。
        public int Tag;
        public PopKind Kind;
        public Vector2 Pos;
        public Vector2 Vel;
        public string Text;
        public float Value;
        public Color Color;
        public float Scale = 1f;
        // 每次并入都重新弹一下，视图按它做那一瞬的放大。
        public float Punch = 1f;
        public float Life = 0.72f;
        public float MaxLife = 0.72f;
    }

    // 格子上的每一次变化。世界只记「发生了什么」，手感和声音都归视图。
    public enum CellBeat { Drop, Upgrade, Replace, Word, Unword, Fire, Pass, Deny, Unlock }

    public struct CellPulse
    {
        public int Col, Row;
        public CellBeat Beat;
        public CardId Card;
        public CardId Old;
        public int Star;
        public WordId Word;
        // 成词时另一半在哪一行，没有就是 -1。
        public int Mate;
    }

    public enum DropKind { Gold, Ink }

    // 掉落物。弹出来、落地、躺一下，然后飞进顶栏的药丸里。
    // 到账放在飞到的那一刻，不在击杀那一刻 —— 让「打死」和「我变富了」
    // 是同一件看得见的事，而不是角落里一个数字自己跳了一下。
    public sealed class DropItem
    {
        public int Id;
        public DropKind Kind;
        public int Amount;
        public Vector2 Pos;
        public Vector2 Vel;
        public float Ground;
        public float Rest;
        public float Age;       // 落地后活了多久。墨摊靠它算摊开的进度
        public float Gather;    // 0~1。墨摊收拢成一颗墨珠的进度，金币恒为 1
        public float Fly;       // >0 表示已经起飞，1 到账
        public Vector2 From;
        public float Size;      // 墨摊按死者的体型摊开；金币恒为 1
        public float Seed;
        public bool Dead;
    }

    // 一次死亡。视图拿去铺地上那摊墨和剪影爆白，世界这边不留状态。
    public struct DeathFx
    {
        public Vector2 Pos;
        public EnemyId Type;
        public float Radius;
        public bool Boss;
    }

    // 雷的连带：一道从 A 打到 B 的电弧，只是表现，结算在 SpreadStatus 里已经做完。
    public struct ArcFx
    {
        public Vector2 A;
        public Vector2 B;
        public Color Tint;
    }

    // 秒杀 / 连斩 / 击退的光效投递单。视图拿 Target 跟着怪走：
    // 秒杀等它爆开，击退等它被顶到位，世界这边不等视图。
    public struct WordHit
    {
        public WordId Word;
        public EnemyActor Target;
        public Vector2 From;
        public int Step;    // 连斩第几跳，0 是炮弹本体那一下
    }

    // 这一下伤害是哪来的。域和连斩不再走斩杀，也不再触发新的域。Chain 严禁二次递归。
    public enum HitSource { Direct, Cleave, Area, Arrow, Echo, Splash, Chain }

    // 命中三层的投递单：底层永远是墨溅，Kind 是唯一那个元素层，
    // Event 是斩杀 / 晕 / 位移这类事件层，被压掉的元素退化成 Dots 个色点。
    public struct FxBurst
    {
        public Vector2 Pos;
        public int Kind;
        public int Event;
        public Color Tint;
        public Color Dot0;
        public Color Dot1;
        public int Dots;
        public float Scale;
        // 第二幕发光命中。GlowOverlay 为假时整张换成发光爆点；
        // 为真时命中层归了别的字，墨溅照播，发光爆点缩小叠在上面。
        public string GlowArt;
        public string GlowShards;
        public Color GlowHalo;
        public bool GlowOverlay;
    }

    // 万箭蓄满后的一支上射箭。同一波共用 Claimed，每只敌人只挨一箭。
    public sealed class RainArrow
    {
        public int Id;
        public Vector2 Pos;
        public float Speed;
        public float Dmg;
        public ShotMods Mods;
        public BulletActor Src;
        public List<int> Claimed;
        public bool Cloud;         // 穿云箭：打中不散
        public bool Spent;
    }

    sealed class PendingGhost
    {
        public float In;
        public Vector2 Pos;
        public Vector2 Vel;
        public ShotMods Mods;
    }

    public sealed partial class BattleWorld
    {
        public bool Paused;
        public float HitStop;
        public int Gold;
        public int BaseHp = GameConstants.BaseHp;
        public int MaxBaseHp = GameConstants.BaseHp;
        public int RevivesUsed;
        public int DraftCount;
        public int OpenRows = 1;

        // 哪些格子能放字。粒度到格不到行 —— 新手关只开第一排中间两格，
        // 不是开一整排。OpenRows 留着给「按行往上扫」的那几处循环用
        // （没开的格子永远没有字，扫到最高开放行就够了）。
        public bool[,] Open = new bool[GameConstants.Columns, GameConstants.Rows];

        public bool IsOpen(int col, int row) =>
            col >= 0 && col < GameConstants.Columns &&
            row >= 0 && row < GameConstants.Rows && Open[col, row];

        // 能放字的格子都有字了。还能点同字升星，但不再自动弹改装。
        // 铲子关还有没挖开的格子时不算满，改装照旧弹，好继续挖。
        public bool BoardFull
        {
            get
            {
                if (Grid == null) return false;
                bool dig = Stage != null && (Stage.Dig || Stage.Daily);
                bool any = false;
                for (int c = 0; c < GameConstants.Columns; c++)
                for (int r = 0; r < GameConstants.Rows; r++)
                {
                    if (dig && !IsOpen(c, r)) return false;
                    if (!IsOpen(c, r)) continue;
                    any = true;
                    if (!Grid[c, r].HasValue) return false;
                }
                return any;
            }
        }

        public int EmitterCount = 2;
        // 进局时锻造给的炮数。无尽的广告加炮按这个数往上加，不加在已经加过的上面。
        int _emitterBase = 2;
        public float RailX;
        public bool Victory;
        public bool Defeat;
        public static bool PreviewFill = false;
        // GM 里看特效。不进结算、不记图鉴。0 鬼火失魂，1 三字诀，2 雷诀和四对新秘卷。
        public static bool GmLook = false;
        public static int GmLookKind = -1;
        public int PreviewPage;
        public float PreviewAge;
        public string PreviewLabel = "";
        float _previewClock;
        public bool BossSpawned;
        public bool BossKilled;
        public int WaveIndex;
        public float WaveTime;
        float _earlyClearWait;
        bool _overdueShouted;

        // 同一组多于一只时，不要在同一帧倒出来。先出一只，剩下的隔开再进。
        // 活动关不走这条：一列在同一帧出完，只沿这一列前后错开。
        const float DripGap = 1.1f;
        float _eventFileTime = -1f;
        int _eventFileCol = -2;
        int _eventFile;
        struct Drip
        {
            public EnemyId Id;
            public int Column;
            public int Left;
            public int Ord;
            public float Wait;
        }
        readonly List<Drip> _drip = new List<Drip>();
        public float BattleTime;
        public int NextActorId = 1;
        public StageDef Stage;
        public CardId?[,] Grid;
        public int[,] Stars;
        public readonly List<EnemyActor> Enemies = new List<EnemyActor>();
        public readonly List<BulletActor> Bullets = new List<BulletActor>();
        public readonly List<FloatText> Floats = new List<FloatText>();
        public readonly List<FxBurst> Bursts = new List<FxBurst>();
        public readonly List<RainArrow> Rain = new List<RainArrow>();
        readonly List<EnemyActor> _rainPick = new List<EnemyActor>();
        readonly List<PendingGhost> _ghosts = new List<PendingGhost>();
        int _rainSeq;
        public readonly List<DropItem> Drops = new List<DropItem>();
        public readonly List<DeathFx> Deaths = new List<DeathFx>();
        public readonly List<ArcFx> Arcs = new List<ArcFx>();
        public readonly List<WordHit> WordHits = new List<WordHit>();
        public readonly List<CellPulse> Pulses = new List<CellPulse>();

        // 顶栏两个药丸在世界里的位置，由 BattleView 每帧按画布算好塞进来。
        // 给一组兜底值，省得视图还没跑起来时掉落物往原点飞。
        public Vector2 GoldChip = new Vector2(-2.2f, 6.6f);
        public Vector2 InkChip = new Vector2(2.2f, 6.6f);
        // 到账脉冲：顶栏拿去弹一下。视图每帧自己衰减，世界只负责踢。
        public float GoldPop;
        public float InkPop;
        // 震屏请求。视图取走就清零，衰减归视图管 —— 顿帧期间世界是停的，
        // 震动不能跟着一起停，否则最该有反馈的那一下反而是静止的。
        public float ShakeWanted;
        public string LastReveal;
        public float RevealTime;
        public string Toast;
        public float ToastTime;

        // 清波、连杀、墨潮的大字。和道具演出一样，HUD 每帧取走清空。
        public enum ShoutKind { Rush, Combo, Horde }
        public struct Shout
        {
            public ShoutKind Kind;
            public string Text;
            public string Sub;
            public int Tier;
        }
        public readonly List<Shout> Shouts = new List<Shout>();

        // 一波的怪全部打死（不是计时走完）就给炮台一阵狂暴：射速翻倍几秒。
        // 最后一波不给，清完就是通关。
        public float RushTime;
        const float RushSecs = 3.5f;
        const float RushInterval = 0.5f;
        int[] _waveLeft;
        bool[] _waveSeen;
        bool[] _waveRushed;

        // 连杀：两次击杀隔不到 ComboGap 秒就算连着。到档喊一次，一档比一档字大、音高。
        public int Combo;
        float _comboGap;
        int _comboTier;
        const float ComboGap = 1.6f;
        static readonly int[] ComboAt = { 8, 15, 25, 40, 60 };
        static readonly string[] ComboWord = { "漂亮", "横扫", "势如破竹", "一扫而空", "所向披靡" };
        const int ComboPastTop = 30;

        // 主线最后一波是墨潮：没护盾、不裂、不奶、没甲的杂兵一只拆成两只半血的。
        // 总血量和掉落不变，只数翻倍 —— 收尾这一波打起来是成片融化，不是一只只磨。
        // 头两关是教学，不拆。
        const int HordeFrom = 2;
        const float HordeShare = 0.5f;
        bool HordeWave => Stage != null && !Stage.Event && !Stage.Endless && Stage.Index >= HordeFrom
                          && Stage.Waves.Length > 1 && WaveIndex == Stage.Waves.Length - 1;

        // 每日功课的局内计数，结算时交给 MetaProgress。
        public int Kills;
        public readonly int[] KillsWith = new int[CardCatalog.IdCount];
        public int WordsLit;
        public int PairsLit;
        public int TopStars;
        public int ItemsUsed;
        public int BestCombo;
        readonly bool[] _pairLit = new bool[SignaturePairs.All.Length];

        // 魔化：魔速快这么多；魔护体减这么多伤；关底在精英里带的魔护体轻一点。
        const float DemonSpeed = 1.25f;
        const float DemonWard = 0.15f;
        const float DemonBossWard = 0.12f;
        // 魔气护体和魔化减伤相加，最多减到这么多。
        const float WardCap = 0.3f;

        // 当前这一波全场的魔气减伤百分点。HUD 和结算共用。
        public int WardPercent => Stage != null ? Stage.WardPercentAt(WaveIndex) : 0;

        // 图鉴：炮弹第一次真的带上某个字 / 词 / 招牌两两时报一次，一局内同一条只报一回。
        public System.Action<CodexKind, int> CodexHit;
        readonly bool[] _codexGlyph = new bool[CardCatalog.IdCount];
        readonly bool[] _codexWord = new bool[CardCatalog.WordCount];
        readonly bool[] _codexPair = new bool[SignaturePairs.All.Length];
        readonly bool[] _codexTrio = new bool[SignatureTrios.All.Length];

        // 局外升级只改这两个系数和开局条件，结算骨架一步都不动。
        float _damageMul = 1f;
        float _skinDamage;
        float _skinInterval = 1f;
        int _skinId;
        float _intervalMul = 1f;

        readonly float[] _fireCd = new float[GameConstants.AdEmitterCap];
        // 每门炮离上一发过了多久，表现层按它播开炮帧。
        public readonly float[] ShotAge = InitShotAge();

        static float[] InitShotAge()
        {
            var a = new float[GameConstants.AdEmitterCap];
            for (int i = 0; i < a.Length; i++) a[i] = 99f;
            return a;
        }
        readonly List<int> _deadBullets = new List<int>();
        float _leechPool;
        float _leechGiven;
        const int ChPierce = 0;
        const int ChExplode = 1;
        const int ChHeavy = 2;
        const int ChStun = 3;
        const int ChWord = 4;
        const int ChShadow = 5;
        const int ChCount = 6;
        int[,] _charge;
        float _critChance;
        float _goldGain = 1f;
        // GM 调局内捡金币的倍数，只在模拟器里能改，不落盘。
        public static int GmGoldMul = 1;
        float _goldFrac;
        WordId[] _word;
        int[] _wordStar;
        // 万箭固定每 6 发，升星不再缩短。
        int[] _wordGate;
        int[] _pierceStar;
        int[] _explodeStar;
        int[] _heavyStar;
        int[] _stunStar;
        int[] _shadowStar;

        public int DraftCost => Stage != null
            ? Mathf.Max(1, Mathf.RoundToInt(Stage.DraftCostAt(DraftCount) * _draftMul))
            : GameConstants.FirstDraftCost + DraftCount * GameConstants.DraftCostStep;
        float _draftMul = 1f;
        float _itemCdMul = 1f;
        public bool CanDraft => Gold >= DraftCost && !Victory && !Defeat;
        public int AliveEnemies
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Enemies.Count; i++) if (!Enemies[i].Dead) n++;
                return n;
            }
        }

        // 字卡等级，开局前由 GameFlow 写入。null 表示这一局不吃字卡。
        public int[] StudyGlyph;
        public int[] StudyWord;
        // 只乘在出怪的血上：字卡补的那份和后期补强。掉落仍按关卡血算。
        float _spawnHp = 1f;

        public int StudyTrialGlyph;
        public int StudyTrialWord;

        // 印章加成，开局前由 GameFlow 写入。null 表示这一局不吃印章（每日残局、插槽没开）。
        public SealPack Seals;

        float StudyMul(ShotMods m) => StudyGlyph == null ? 1f : StudyCatalog.ShotMul(m, StudyGlyph, StudyWord, Seals);

        // 下面几个按条目取印章加成，没有就是 0。
        float SealFierce(CardId id) => Seals == null ? 0f : Seals.Fierce[(int)id];
        float SealFierce(WordId w) => Seals == null ? 0f : Seals.Fierce[SealCatalog.KeyOf(w)];
        float SealLast(CardId id) => Seals == null ? 0f : Seals.Last[(int)id];
        float SealWide(CardId id) => Seals == null ? 0f : Seals.Wide[(int)id];
        float SealMove(CardId id) => Seals == null ? 0f : Seals.Move[(int)id];
        float SealMove(WordId w) => Seals == null ? 0f : Seals.Move[SealCatalog.KeyOf(w)];
        float SealKeep(CardId id) => Seals == null ? 0f : Seals.Keep[(int)id];
        float SealKeep(WordId w) => Seals == null ? 0f : Seals.Keep[SealCatalog.KeyOf(w)];
        float SealSplash(int key) => Seals == null ? 0f : Seals.Splash[key];

        // 这一发第一次带上某个字时，把它的溅射记到炮弹上。
        static void TakeSplash(ShotMods m, float r)
        {
            if (r > m.Splash) m.Splash = r;
        }

        // 重那一截：乘算里超出 1 的部分 × (1 + 烈度)。
        static float Swell(float mul, float fierce) => 1f + (mul - 1f) * (1f + fierce);

        // 状族的数值按印章调：持久乘时长，广域乘半径，烈度按字分两种（乘强度 / 挂受伤加成）。
        StatusHit SealStatus(CardId id, StatusHit s)
        {
            if (Seals == null) return s;
            float f = SealFierce(id);
            s.Time *= 1f + SealLast(id);
            s.Radius *= 1f + SealWide(id);
            switch (s.Kind)
            {
                case StatusKind.Burn:
                case StatusKind.Poison:
                case StatusKind.Break:
                case StatusKind.Chain:
                    s.Power *= 1f + f;
                    break;
                case StatusKind.Confuse:
                    s.Power = Mathf.Min(0.9f, s.Power * (1f + f));
                    break;
                case StatusKind.Slow:
                    s.Power = Mathf.Max(0.05f, 1f - (1f - s.Power) * (1f + f));
                    break;
                case StatusKind.Freeze:
                case StatusKind.Stun:
                    s.Amp = Mathf.Max(s.Amp, f);
                    break;
            }
            return s;
        }

        public float ShotStudyLevel(ShotMods m) =>
            StudyGlyph == null ? 0f : StudyCatalog.ShotLevel(m, StudyGlyph, StudyWord);

        // 这一局里这个字的字卡等级（含试用），-1 是不吃字卡或成词的半边字。
        public int StudyLevelOf(CardId id)
        {
            int i = (int)id;
            return StudyGlyph == null || i <= 0 || i >= StudyGlyph.Length ? -1 : StudyGlyph[i];
        }

        public int StudyLevelOf(WordId w)
        {
            int i = (int)w;
            return StudyWord == null || i <= 0 || i >= StudyWord.Length ? -1 : StudyWord[i];
        }

        // 放下 / 成词时在格子上冒一行「Lv.7 +14%」，玩家看得见自己花的钱。
        // 有锋芒时后面接「锋芒 +Y%」；镶着金印章的字整行换成金色、大一号。
        void StudyPop(Vector2 at, int level, bool trial, int key)
        {
            if (level <= 0) return;
            StudyCatalog.Tier t = StudyCatalog.TierOf(level);
            string text = (trial ? "试用 Lv." : "Lv.") + level + " +" + Mathf.RoundToInt(StudyCatalog.BonusOf(level) * 100f) + "%";
            float edge = Seals != null && key >= 0 && key < Seals.Edge.Length ? Seals.Edge[key] : 0f;
            if (edge > 0f) text += " 锋芒 +" + Mathf.RoundToInt(edge * 100f) + "%";
            bool gold = Seals != null && key >= 0 && key < Seals.Gold.Length && Seals.Gold[key];
            Color col = trial ? InkTheme.Teal : gold ? StudyCatalog.TierColor(StudyCatalog.Tier.Gold) : StudyCatalog.TierColor(t);
            ShowFloat(at + Vector2.up * 0.5f, text, col, gold ? 1.05f : t >= StudyCatalog.Tier.Purple ? 0.95f : 0.8f);
        }

        public void Begin(StageDef stage, ForgeStats forge, int[] equipped)
        {
            Stage = stage;
            _spawnHp = StudyCatalog.HpMul(stage) * StageCatalog.LateHpOf(stage);
            OpenRows = Mathf.Clamp(stage.OpenRows, 1, GameConstants.Rows);
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
                Open[c, r] = stage.CellOpen(c, r);
            Grid = new CardId?[GameConstants.Columns, GameConstants.Rows];
            Stars = new int[GameConstants.Columns, GameConstants.Rows];
            _charge = new int[GameConstants.Columns, ChCount];
            _word = new WordId[GameConstants.Columns];
            _wordStar = new int[GameConstants.Columns];
            _wordGate = new int[GameConstants.Columns];
            _pierceStar = new int[GameConstants.Columns];
            _explodeStar = new int[GameConstants.Columns];
            _heavyStar = new int[GameConstants.Columns];
            _stunStar = new int[GameConstants.Columns];
            _shadowStar = new int[GameConstants.Columns];
            Gold = forge.StartGold;
            EmitterCount = Mathf.Clamp(forge.Emitters, 1, GameConstants.MaxEmitters);
            RailX = FieldLayout.ColumnX(Mathf.Max(0, (GameConstants.Columns - EmitterCount) / 2));
            _damageMul = Mathf.Max(0.1f, forge.DamageMul);
            _intervalMul = Mathf.Clamp(forge.IntervalMul, 0.3f, 2f);
            _critChance = Mathf.Clamp01(forge.CritChance);
            _draftMul = forge.DraftMul > 0f ? Mathf.Clamp(forge.DraftMul, 0.5f, 1f) : 1f;
            _itemCdMul = forge.ItemCdMul > 0f ? Mathf.Clamp(forge.ItemCdMul, 0.5f, 1f) : 1f;
            _goldGain = Mathf.Max(1f, forge.GoldMul);
            if (stage.Endless) _goldGain = 1f + (_goldGain - 1f) * StageCatalog.EndlessGainBoost;
            _goldFrac = 0f;
            MaxBaseHp = Mathf.Max(1, forge.BaseHp);
            if (stage.Rule != null)
            {
                Gold += stage.Rule.StartGold;
                MaxBaseHp = Mathf.Max(1, MaxBaseHp + stage.Rule.BaseHp);
            }
            BaseHp = MaxBaseHp;
            BeginItems(equipped);
            Enemies.Clear();
            Bullets.Clear();
            Floats.Clear();
            Bursts.Clear();
            Drops.Clear();
            Deaths.Clear();
            Arcs.Clear();
            WordHits.Clear();
            Pulses.Clear();
            Rain.Clear();
            _ghosts.Clear();
            PairFxs.Clear();
            Fields.Clear();
            Shouts.Clear();
            if (StudyTrialGlyph > 0)
                ShowToast("今日试用 · " + CardCatalog.Get((CardId)StudyTrialGlyph).Name + " +" + StudyCatalog.TrialBonus + " 级", 2.2f);
            else if (StudyTrialWord > 0)
                ShowToast("今日试用 · " + CardCatalog.WordName((WordId)StudyTrialWord) + " +" + StudyCatalog.TrialBonus + " 级", 2.2f);
            int waves = stage.Waves != null ? stage.Waves.Length : 0;
            _waveLeft = new int[waves];
            _waveSeen = new bool[waves];
            _waveRushed = new bool[waves];
            WaveIndex = 0;
            WaveTime = 0f;
            _earlyClearWait = 0f;
            _overdueShouted = false;
            DraftCount = 0;
            Ink = 0;
            _inkCarry = 0f;
            RushTime = 0f;
            Combo = 0;
            _comboGap = 0f;
            _comboTier = 0;
            ResetChests();
            BeginTerrainAndFrenzy();
            BeginFinale();
            BeginAct3();
            BeginAct4();
            if (stage.Preset != null)
                for (int i = 0; i < stage.Preset.Length; i++)
                {
                    PresetGlyph p = stage.Preset[i];
                    if (!IsOpen(p.Col, p.Row))
                    {
                        Open[p.Col, p.Row] = true;
                        OpenRows = Mathf.Max(OpenRows, p.Row + 1);
                    }
                    Grid[p.Col, p.Row] = p.Id;
                    Stars[p.Col, p.Row] = Mathf.Clamp(p.Star, 1, GameConstants.MaxStar);
                }
            if (stage.StartWave > 0 && waves > 0)
            {
                int skip = Mathf.Clamp(stage.StartWave, 0, waves - 1);
                WaveIndex = skip;
                for (int w = 0; w < skip; w++)
                {
                    _waveSeen[w] = true;
                    _waveLeft[w] = 0;
                    _waveRushed[w] = true;
                }
                if (stage.Endless && stage.WaveCells != null)
                    GrantEndlessCells(true);
                Ink += Mathf.Max(0, stage.StartInk);
                DraftCount = Mathf.Max(0, stage.StartDraftCount);
                Gold += Mathf.Max(0, Mathf.RoundToInt(stage.StartGoldBonus * _goldGain));
            }
            if (PreviewFill)
            {
                OpenRows = GameConstants.Rows;
                EmitterCount = GameConstants.MaxEmitters;
                PreviewPage = 0;
                PreviewAge = 0f;
                ApplyPreviewFill();
                RailX = FieldLayout.ColumnX(0);
            }
            ClampRail();
            _emitterBase = EmitterCount;
            for (int c = 0; c < GameConstants.Columns; c++) RefreshCol(c);
        }

        // 这局还能加到几门炮。无尽和每日残局只允许多看两次广告（续命附赠的一门也占名额）。
        public int EmitterCap =>
            Stage != null && Stage.Endless && !Stage.Frenzy
                ? Mathf.Min(GameConstants.AdEmitterCap, _emitterBase + GameConstants.EndlessAdEmitters)
                : GameConstants.AdEmitterCap;

        // 进关之后再套皮肤：默认弹伤和开局金币加上去，改装的乘算、加算照旧。
        public void ApplySkin(int skin)
        {
            SkinDef d = SkinCatalog.Get(skin);
            _skinId = skin;
            _skinDamage = d.DamageAdd;
            _skinInterval = d.RateAdd > 0.001f ? Mathf.Max(0.75f, 1f - d.RateAdd) : 1f;
            if (d.GoldAdd != 0) Gold += d.GoldAdd;
        }

        void WipePreviewGrid()
        {
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
            {
                Grid[c, r] = null;
                Stars[c, r] = 0;
            }
        }

        const int PreviewPages = 7;

        void ApplyPreviewFill()
        {
            OpenRows = GameConstants.Rows;
            // 预览台要摆满整盘，不受关卡的格子开放限制。
            for (int c = 0; c < GameConstants.Columns; c++)
            for (int r = 0; r < GameConstants.Rows; r++)
                Open[c, r] = true;
            WipePreviewGrid();
            switch (PreviewPage % PreviewPages)
            {
                case 0:
                    PutPreview(0, 0, CardId.Fire, 1);
                    PutPreview(1, 0, CardId.Ice, 1);
                    PutPreview(2, 0, CardId.Track, 1);
                    PutPreview(3, 0, CardId.Accel, 1);
                    PreviewLabel = "火 · 冰 · 瞄 · 速";
                    break;
                case 1:
                    PutPreview(0, 0, CardId.Split, 1);
                    PutPreview(1, 0, CardId.Pierce, 1);
                    PutPreview(2, 0, CardId.Explode, 1);
                    PutPreview(3, 0, CardId.Heavy, 1);
                    PreviewLabel = "分 · 穿 · 炸 · 重";
                    break;
                case 2:
                    PutPreview(0, 0, CardId.Stun, 1);
                    PutPreview(1, 0, CardId.Sec, 1);
                    PutPreview(1, 1, CardId.Kill, 1);
                    PutPreview(2, 0, CardId.Myriad, 1);
                    PutPreview(2, 1, CardId.Arrow, 1);
                    PutPreview(3, 0, CardId.Strike, 1);
                    PutPreview(3, 1, CardId.Back, 1);
                    PreviewLabel = "晕 · 秒杀 · 万箭 · 击退";
                    break;
                case 3:
                    PutPreview(0, 0, CardId.Link, 1);
                    PutPreview(0, 1, CardId.Slash, 1);
                    PutPreview(1, 0, CardId.Fire, 1);
                    PutPreview(1, 1, CardId.Ice, 1);
                    PutPreview(2, 0, CardId.Track, 1);
                    PutPreview(2, 1, CardId.Accel, 1);
                    PutPreview(3, 0, CardId.Explode, 1);
                    PutPreview(3, 1, CardId.Heavy, 1);
                    PreviewLabel = "连斩 · 火冰 · 瞄速 · 炸重";
                    break;
                // 后面三页是还没进关卡牌池的新元素和招牌两两，只在预览里看长相。
                case 4:
                    PutPreview(0, 0, CardId.Gold, 2);
                    PutPreview(1, 0, CardId.Wood, 2);
                    PutPreview(2, 0, CardId.Water, 2);
                    PutPreview(3, 0, CardId.Earth, 2);
                    PreviewLabel = "金 · 木 · 水 · 土";
                    break;
                case 5:
                    PutPreview(0, 0, CardId.Wind, 2);
                    PutPreview(1, 0, CardId.Thunder, 2);
                    PutPreview(2, 0, CardId.Poison, 2);
                    PutPreview(3, 0, CardId.Confuse, 2);
                    PreviewLabel = "风 · 雷 · 毒 · 惑";
                    break;
                default:
                    PutPreview(0, 0, CardId.Fire, 2);
                    PutPreview(0, 1, CardId.Ice, 2);
                    PutPreview(1, 0, CardId.Fire, 2);
                    PutPreview(1, 1, CardId.Thunder, 2);
                    PutPreview(2, 0, CardId.Gold, 2);
                    PutPreview(2, 1, CardId.Heavy, 2);
                    PutPreview(3, 0, CardId.Wood, 2);
                    PutPreview(3, 1, CardId.Poison, 2);
                    PreviewLabel = "霜火 · 焦雷 · 镇金 · 蚀生";
                    break;
            }
            Toast = PreviewLabel;
            ToastTime = 5.5f;
        }

        void TickPreview(float dt)
        {
            PreviewAge += dt;
            _previewClock += dt;
            if (_previewClock < 6.5f) return;
            _previewClock = 0f;
            PreviewAge = 0f;
            PreviewPage = (PreviewPage + 1) % PreviewPages;
            ApplyPreviewFill();
            for (int c = 0; c < GameConstants.Columns; c++) RefreshCol(c);
        }

        void PutPreview(int col, int row, CardId id, int star)
        {
            Grid[col, row] = id;
            Stars[col, row] = Mathf.Clamp(star, 1, GameConstants.MaxStar);
        }

        public void Tick(float dt)
        {
            if (Paused || Victory || Defeat) return;
            // 箭雨自己打出的命中会顿帧。落箭继续走，不然一整屏箭会一截一截地停。
            TickRain(dt);
            if (HitStop > 0f)
            {
                HitStop -= dt;
                // 顿帧停的是战斗，不是反馈。飘字和掉落照走，否则一次重击的
                // 0.12 秒里画面整个僵住，读起来像是卡了而不是「打得重」。
                TickFloats(dt);
                TickDrops(dt);
                return;
            }

            BattleTime += dt;
            if (RageTime > 0f) RageTime -= dt;
            if (RushTime > 0f) RushTime -= dt;
            if (_comboGap > 0f) _comboGap -= dt;
            if (HaltAura > 0f) HaltAura -= dt;
            if (FrostLeft > 0f) FrostLeft -= dt;
            if (PreviewFill) TickPreview(dt);
            TickFrenzy(dt);
            TickFinale(dt);
            TickAct3(dt);
            TickAct4(dt);
            TickWaves(dt);
            TickEmitters(dt);
            TickBullets(dt);
            TickFields(dt);
            TickEnemies(dt);
            TickItems(dt);
            TickChests(dt);
            TickFloats(dt);
            TickDrops(dt);
            if (ToastTime > 0f) ToastTime -= dt;
            if (RevealTime > 0f) RevealTime -= dt;
            CheckEnd(dt);
        }

        void TickWaves(float dt)
        {
            if (WaveIndex >= Stage.Waves.Length) return;
            WaveDef wave = Stage.Waves[WaveIndex];
            WaveTime += dt;
            float lastSpawn = 0f;
            for (int i = 0; i < wave.Spawns.Length; i++)
            {
                SpawnSpec s = wave.Spawns[i];
                if (s.Time > lastSpawn) lastSpawn = s.Time;
                if (WaveTime - dt < s.Time && WaveTime >= s.Time)
                    Spawn(s, i);
            }
            TickDrip(dt);
            // 纯无尽模式：本波全部刷完且场上存活怪清零后，留 0.6s 收尾缓冲即刻切入下一波，省去空屏干等。
            bool pureEndless = Stage.Endless && !Stage.Daily && !Stage.Frenzy;
            bool earlyCleared = false;
            if (pureEndless && WaveTime > lastSpawn + 0.05f && _drip.Count == 0 && AliveEnemies == 0)
            {
                _earlyClearWait += dt;
                if (_earlyClearWait >= 0.6f) earlyCleared = true;
            }
            else
            {
                _earlyClearWait = 0f;
            }
            // 这一组还在陆续进场时不切波，免得后半截被下一波掐掉，或和下一波挤在同一帧。
            if ((WaveTime >= wave.Duration || earlyCleared) && _drip.Count == 0)
            {
                // 纯无尽最多允许叠 1 波：若上一波（WaveIndex - 1 及更早）仍有残敌未死，
                // 锁住波次号不再虚涨，并令超时残敌进入免控免推狂暴冲线，保住火力检定同时根除波数歧义。
                if (pureEndless && WaveIndex > 0 && EnrageOverdueEnemies(WaveIndex - 1))
                {
                    if (!_overdueShouted)
                    {
                        _overdueShouted = true;
                        Shouts.Add(new Shout { Kind = ShoutKind.Horde, Text = "残敌狂暴！", Sub = "清完上波残敌再进下一波" });
                        AudioBus.Horde();
                        AddShake(0.18f);
                    }
                    return;
                }
                _earlyClearWait = 0f;
                _overdueShouted = false;
                WaveIndex++;
                WaveTime = 0f;
                _eventFileTime = -1f;
                _leechGiven = 0f;
                RefillGuardsForNewWave();
                if (Stage.Event) PayInterest();
                // 上一波在计时走完之前就被打光了，切波这一刻补发狂暴。
                WaveDone(WaveIndex - 1);
                if (HordeWave)
                {
                    Shouts.Add(new Shout { Kind = ShoutKind.Horde, Text = "墨潮来了", Sub = "最后一波" });
                    AudioBus.Horde();
                    AddShake(0.16f);
                }
                else if (Stage.Endless && Stage.BossWave(WaveIndex))
                {
                    Shouts.Add(new Shout { Kind = ShoutKind.Horde, Text = "第 " + (WaveIndex + 1) + " 波", Sub = "关底来了" });
                    AudioBus.Horde();
                    AddShake(0.16f);
                }
                if (Stage.Endless && WaveIndex < Stage.Waves.Length)
                {
                    if (Stage.WaveCells != null) GrantEndlessCells();
                    if (WaveIndex == Stage.DarkShout)
                        Shouts.Add(new Shout { Kind = ShoutKind.Rush, Text = "魔气入侵！", Sub = "莲池正在被侵染" });
                }
            }
        }

        // 无尽开局只有第一排，按波数往上补格：第二排随机挑空格，满了再轮到第三排。
        // 开出来的格子这一局一直留着，续命也不收回。
        void GrantEndlessCells(bool silent = false)
        {
            int want = Stage.WaveCells[Mathf.Clamp(WaveIndex, 0, Stage.WaveCells.Length - 1)];
            int have = 0;
            for (int r = 1; r < GameConstants.Rows; r++)
            for (int c = 0; c < GameConstants.Columns; c++)
                if (Open[c, r]) have++;
            int row = -1;
            for (; have < want; have++)
            {
                row = GameConstants.Rows;
                for (int r = 1; r < GameConstants.Rows && row == GameConstants.Rows; r++)
                for (int c = 0; c < GameConstants.Columns; c++)
                    if (!Open[c, r]) { row = r; break; }
                if (row >= GameConstants.Rows) break;
                int pick = UnityEngine.Random.Range(0, ClosedIn(row));
                for (int c = 0; c < GameConstants.Columns; c++)
                {
                    if (Open[c, row] || pick-- > 0) continue;
                    Open[c, row] = true;
                    OpenRows = Mathf.Max(OpenRows, row + 1);
                    if (!silent) Beat(CellBeat.Unlock, c, row);
                    break;
                }
            }
            if (silent || row < 1 || row >= GameConstants.Rows) return;
            int left = ClosedIn(row);
            string sub = left > 0 ? $"第{(row == 1 ? "二" : "三")}排还差 {left} 格"
                : row == 1 ? "第二排开满，接着开第三排" : "格子全开了";
            Shouts.Add(new Shout { Kind = ShoutKind.Rush, Text = "新格子！", Sub = sub });
            AudioBus.CellUpgrade(3);
        }

        int ClosedIn(int row)
        {
            int n = 0;
            for (int c = 0; c < GameConstants.Columns; c++)
                if (!Open[c, row]) n++;
            return n;
        }

        bool EnrageOverdueEnemies(int maxOldWave)
        {
            bool any = false;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Wave < 0 || e.Wave > maxOldWave) continue;
                any = true;
                if (e.OverdueEnraged) continue;
                e.OverdueEnraged = true;
                e.Colored = true;
                e.StunImmune = true;
                e.NoKnock = true;
                e.KnockLeft = 0f;
                e.PullLeft = Vector2.zero;
                e.HoldTime = 0f;
                if (e.Hard == StatusKind.Freeze || e.Hard == StatusKind.Stun || e.Hard == StatusKind.Confuse)
                {
                    e.Hard = StatusKind.None;
                    e.HardTime = 0f;
                }
                e.Speed *= 1.55f;
            }
            return any;
        }

        void WaveDone(int w)
        {
            if (PreviewFill || _waveLeft == null || w < 0 || w >= _waveLeft.Length - 1) return;
            if (w >= WaveIndex || _waveRushed[w] || !_waveSeen[w] || _waveLeft[w] > 0) return;
            _waveRushed[w] = true;
            RushTime = RushSecs;
            // 冷却也一起砍到底，喊完字的下一瞬间炮就开始连发，不用等上一发的间隔走完。
            for (int i = 0; i < EmitterCount && i < _fireCd.Length; i++)
                _fireCd[i] = Mathf.Min(_fireCd[i], 0.06f);
            Shouts.Add(new Shout { Kind = ShoutKind.Rush, Text = "清波！", Sub = "射速 ×2" });
            AudioBus.Rush();
            AddShake(0.12f);
        }

        void Chain()
        {
            if (PreviewFill) return;
            if (_comboGap <= 0f)
            {
                Combo = 0;
                _comboTier = 0;
            }
            Combo++;
            if (Combo > BestCombo) BestCombo = Combo;
            _comboGap = ComboGap;
            int top = ComboAt.Length - 1;
            int need = _comboTier <= top
                ? ComboAt[_comboTier]
                : ComboAt[top] + ComboPastTop * (_comboTier - top);
            if (Combo < need) return;
            int k = Mathf.Min(_comboTier, top);
            _comboTier++;
            Shouts.Add(new Shout { Kind = ShoutKind.Combo, Text = ComboWord[k], Sub = Combo + " 连杀", Tier = k });
            AudioBus.Combo(k);
        }

        void TickDrip(float dt)
        {
            for (int i = _drip.Count - 1; i >= 0; i--)
            {
                Drip d = _drip[i];
                d.Wait -= dt;
                while (d.Left > 0 && d.Wait <= 0f)
                {
                    Emit(d.Id, d.Column, false, d.Ord, false);
                    d.Left--;
                    d.Ord++;
                    d.Wait += DripGap;
                }
                if (d.Left <= 0) _drip.RemoveAt(i);
                else _drip[i] = d;
            }
        }

        // 活动关：每波收尾按钱袋余额给利息。钱压着不花才有，这是「存」的那一半。
        public int Interest;

        void PayInterest()
        {
            int n = EventCatalog.Interest(Gold, EventCatalog.InterestCap);
            if (n <= 0) return;
            Gold += n;
            Interest += n;
            GoldPop = 1f;
            AudioBus.Coin();
            ShowFloat(GoldChip + new Vector2(0f, -0.7f), "利息 +" + n, InkTheme.CoinDeep, 1.1f);
        }

        void Spawn(SpawnSpec spec, int spawnIndex)
        {
            int count = BodyCount(spawnIndex, spec);
            // 只数在关卡表里已经按每波密度（最后一波最密）摊过。这里只负责进场。
            // 血和掉落都不摊 —— 每只吃满表血、掉满自己那份。
            // 关底成对进场仍是同一下。杂兵多于一只就隔开出，不在出生点叠成一串。
            bool boss = EnemyIds.IsBoss(spec.Id);
            if (count <= 0) return;
            // 活动关同一拍已经按列分好。一列里多于一只时只在这一列前后错开。
            if (Stage.Event && !boss)
            {
                int col = spec.Column >= 0 ? spec.Column : PickColumn();
                col = Mathf.Clamp(col, 0, GameConstants.Columns - 1);
                if (spec.Time != _eventFileTime || col != _eventFileCol)
                {
                    _eventFileTime = spec.Time;
                    _eventFileCol = col;
                    _eventFile = 0;
                }
                float x = FieldLayout.ColumnX(col);
                for (int i = 0; i < count; i++)
                    Enemies.Add(Make(spec.Id, new Vector2(x, GameConstants.SpawnY + (_eventFile + i) * 0.46f)));
                _eventFile += count;
                return;
            }
            if (count == 1 || boss)
            {
                for (int i = 0; i < count; i++)
                    Emit(spec.Id, spec.Column, boss, i, true);
                return;
            }
            Emit(spec.Id, spec.Column, false, 0, false);
            _drip.Add(new Drip
            {
                Id = spec.Id,
                Column = spec.Column,
                Left = count - 1,
                Ord = 1,
                Wait = DripGap
            });
        }

        void Emit(EnemyId id, int column, bool boss, int ordinal, bool stack)
        {
            int col = column;
            if (col < 0) col = boss ? UnityEngine.Random.Range(0, GameConstants.Columns) : PickColumn();
            int picked = column < 0 ? col : -1;
            col = Mathf.Clamp(col + Fan(ordinal), 0, GameConstants.Columns - 1);
            // 随机挑中的空列已经是按份额给的，不再挪；指定列和铺开落进空列的才挪。
            // 每日残局格子要自己挖，怪按原列分散走。再把空列并到有格子的那一列，整波会挤成一队。
            if (!boss && col != picked && (Stage == null || !Stage.Daily)) col = SteerColumn(col);
            float y = GameConstants.SpawnY + UnityEngine.Random.Range(0f, 0.12f);
            if (stack) y += ordinal / 3 * 0.62f;
            var at = new Vector2(FieldLayout.ColumnX(col) + UnityEngine.Random.Range(-0.1f, 0.1f), y);
            if (boss || !HordeWave || !Splittable(id))
            {
                Enemies.Add(Make(id, at));
                return;
            }
            // 金币按整数拆，两只加起来正好是原来那一只；墨是小数，各一半。
            EnemyActor a = Make(id, at, HordeShare);
            float side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            float x = Mathf.Clamp(at.x + side * 0.24f,
                FieldLayout.ColumnX(0), FieldLayout.ColumnX(GameConstants.Columns - 1));
            EnemyActor b = Make(id, new Vector2(x, at.y + 0.44f), HordeShare);
            b.Gold = a.Gold / 2;
            a.Gold -= b.Gold;
            a.Ink *= 0.5f;
            b.Ink *= 0.5f;
            b.NoChest = true;
            Enemies.Add(a);
            Enemies.Add(b);
        }

        bool Splittable(EnemyId id)
        {
            if (id == EnemyId.Drummer || id == EnemyId.Imp || id == EnemyId.RuneGuard || id == EnemyId.StarStepper
                || id == EnemyId.TideWalker || id == EnemyId.ScrollKeeper || id == EnemyId.OriginGolem) return false;
            EnemyDef d = EnemyCatalog.Get(id, Stage.Hp);
            return !d.IsBoss && !d.HasShield && d.SplitCount == 0 && d.HealAura <= 0f && d.Armor <= 0f;
        }

        // Bodies 是这一拨摊过密度、章节折扣和开局曲线之后的只数。表没铺上时退回旧算法。
        int BodyCount(int spawnIndex, SpawnSpec spec)
        {
            int[][] grid = Stage.Bodies;
            if (grid != null && WaveIndex >= 0 && WaveIndex < grid.Length)
            {
                int[] row = grid[WaveIndex];
                if (row != null && spawnIndex >= 0 && spawnIndex < row.Length) return row[spawnIndex];
            }
            return spec.Count * EnemyCatalog.Density(spec.Id);
        }

        // 前几章格子没开满，怪要多走有格子的列，玩家放的字才打得着。
        // 没格子的列不是不出：随机出场的怪固定分它们一小份，作者指定列或成群铺开落进去的，也留一部分照走。
        const float EmptyColumnShare = 0.15f;
        const float EmptyColumnKeep = 0.3f;

        int ColumnCells(int col)
        {
            int n = 0;
            for (int r = 0; r < OpenRows; r++)
                if (IsOpen(col, r)) n++;
            return n;
        }

        // 随机出场列：先按固定份额决定落不落空列，落有格子的列再按格子数加权。
        int PickColumn()
        {
            int empty = 0;
            float sum = 0f;
            for (int c = 0; c < GameConstants.Columns; c++)
            {
                int cells = ColumnCells(c);
                if (cells == 0) empty++;
                else sum += 1f + cells;
            }
            if (empty > 0 && (sum <= 0f || UnityEngine.Random.value < EmptyColumnShare))
            {
                int k = UnityEngine.Random.Range(0, empty);
                for (int c = 0; c < GameConstants.Columns; c++)
                    if (ColumnCells(c) == 0 && k-- == 0) return c;
            }
            float roll = UnityEngine.Random.value * sum;
            for (int c = 0; c < GameConstants.Columns; c++)
            {
                int cells = ColumnCells(c);
                if (cells == 0) continue;
                roll -= 1f + cells;
                if (roll <= 0f) return c;
            }
            return GameConstants.Columns - 1;
        }

        // 落在没格子的列上：大多挪到最近的有格子的列，留一小部分照走。
        int SteerColumn(int col)
        {
            if (ColumnCells(col) > 0 || UnityEngine.Random.value < EmptyColumnKeep) return col;
            int best = -1, bestD = 99;
            for (int c = 0; c < GameConstants.Columns; c++)
            {
                if (ColumnCells(c) == 0) continue;
                int d = Mathf.Abs(c - col);
                if (d < bestD || (d == bestD && UnityEngine.Random.value < 0.5f)) { best = c; bestD = d; }
            }
            return best >= 0 ? best : col;
        }

        // 成群进场时第 i 只站哪一列：从中间往两边交替铺开。
        static int Fan(int i)
        {
            int k = (i % 5 + 1) / 2;
            return i % 5 % 2 == 1 ? -k : k;
        }

        // 特性拷贝只写这一遍。裂出来的墨粒也走这里 —— 否则哪天加了新特性，
        // 很容易只在 Spawn 里拷了，分裂出来的那批悄悄少一个字段。
        EnemyActor Make(EnemyId id, Vector2 at, float hpShare = 1f, int wave = -1)
        {
            if (wave < 0) wave = WaveIndex;
            if (_waveLeft != null && wave < _waveLeft.Length)
            {
                _waveLeft[wave]++;
                _waveSeen[wave] = true;
            }
            EnemyDef def = EnemyCatalog.Get(id, Stage.HpAt(wave));
            float hp = Stage.Endless
                ? Mathf.Max(1f, StageCatalog.SurvivalHpOf(id, Stage.HpAt(wave)) * hpShare
                    * (Stage.Daily || Stage.Frenzy ? 1f : StageCatalog.EndlessLateHp(wave)))
                : Mathf.Max(1f, def.Hp * hpShare * _spawnHp);
            float speed = def.Speed * StageCatalog.SpeedOf(Stage.Chapter) * Stage.SpeedAt(wave);
            var e = new EnemyActor
            {
                Id = NextActorId++,
                Type = id,
                Pos = at,
                Hp = hp,
                MaxHp = hp,
                HpShare = hpShare,
                Speed = speed,
                Radius = def.Radius,
                Gold = Stage.WaveGold != null ? EnemyCatalog.Drop(EnemyCatalog.Base(id).Gold, Stage.GoldAt(wave)) : def.Gold,
                Ink = Stage.Event ? 0f
                    : def.Ink * StageCatalog.InkOf(Stage.Chapter)
                        * (Stage.Daily ? StageCatalog.DailyInkShare
                            : Stage.Frenzy ? 0.5f
                            : Stage.Endless ? StageCatalog.EndlessInkShare(wave) : 1f),
                Shield = def.HasShield,
                Strafe = def.Strafe,
                PreferEmpty = def.PreferEmpty,
                IsBoss = def.IsBoss,
                ColorPhase = def.ColorsInPhase2,
                Armor = def.Armor,
                RageSpeed = def.RageSpeed,
                StunImmune = def.StunImmune,
                NoKnock = def.NoKnock,
                HealAura = def.HealAura,
                SplitCount = def.SplitCount,
                Wave = wave,
                Hidden = def.Stealth && !PreviewFill,
                ShieldAura = def.ShieldAura,
                Bell = def.Bell,
                Phantoms = def.Phantoms,
                FinaleCd = id == EnemyId.BossJudge || id == EnemyId.BossMirror || id == EnemyId.BossLeviathan ? 3.2f
                    : id == EnemyId.BossStar || id == EnemyId.BossLibrarian ? 3.4f
                    : id == EnemyId.Drummer || id == EnemyId.ScrollKeeper ? UnityEngine.Random.Range(1.5f, 3.0f) : 1.0f
            };
            e.AuraCd = def.Bell > 0f ? BellFirst : def.ShieldAura * UnityEngine.Random.Range(0.4f, 0.8f);
            if (e.IsBoss) BossSpawned = true;
            Demonize(e, id);
            return e;
        }

        // 精英里关底一律魔护体；杂兵按概率挑一条。墨粒（裂出来的、墨群）太小，不挂。
        void Demonize(EnemyActor e, EnemyId id)
        {
            if (PreviewFill || Stage.DemonChance <= 0f || id == EnemyId.Swarm) return;
            if (e.IsBoss)
            {
                if (!Stage.Hard) return;
                e.Demon = DemonKind.Ward;
                e.Ward = DemonBossWard;
                return;
            }
            if (UnityEngine.Random.value >= Stage.DemonChance) return;
            int roll = UnityEngine.Random.Range(0, 3);
            if (roll == 0 && e.Shield) roll = 2;
            if (roll == 0)
            {
                e.Demon = DemonKind.Shield;
                e.Shield = true;
                e.ShieldGiven = true;
            }
            else if (roll == 1)
            {
                e.Demon = DemonKind.Swift;
                e.Speed *= DemonSpeed;
            }
            else
            {
                e.Demon = DemonKind.Ward;
                e.Ward = DemonWard;
            }
        }

        // 裂：在死亡位置就地刷墨粒，不回顶部出生点。
        // 往 Enemies 里追加是安全的 —— 全工程对 Enemies 都是索引循环，没有 foreach。
        void SpawnSplit(EnemyActor from, int count)
        {
            float min = FieldLayout.ColumnX(0);
            float max = FieldLayout.ColumnX(GameConstants.Columns - 1);
            for (int i = 0; i < count; i++)
            {
                float ox = (i - (count - 1) * 0.5f) * 0.34f;
                Enemies.Add(Make(EnemyId.Swarm,
                    new Vector2(Mathf.Clamp(from.Pos.x + ox, min, max), from.Pos.y), from.HpShare, from.Wave));
            }
            ShowFloat(from.Pos + Vector2.up * 0.3f, "裂", InkTheme.Explode, 1.15f);
        }

        // 广告格跟在最后一门右边，不占列。滑到头时格子可以出屏。
        int RailSpan => Mathf.Clamp(EmitterCount, 1, GameConstants.Columns);

        public Vector2 AdSlotPos => new Vector2(
            RailX + EmitterCount * GameConstants.CellWidth, GameConstants.EmitterY);

        void RailBounds(out float min, out float max)
        {
            float lo = FieldLayout.ColumnX(0);
            float hi = FieldLayout.ColumnX(Mathf.Max(0, GameConstants.Columns - RailSpan));
            if (hi - lo < 0.01f)
            {
                min = lo - GameConstants.FullRailNudge;
                max = hi + GameConstants.FullRailNudge;
            }
            else
            {
                min = lo;
                max = hi;
            }
        }

        void ClampRail()
        {
            RailBounds(out float min, out float max);
            RailX = Mathf.Clamp(RailX, min, max);
        }

        // 预览局：两门炮对准指定列，影的蓄力差一发就满，怪漏下来也不容易把基地打穿。
        public void GmWatch(int emitters, float railX, int shadowCol)
        {
            EmitterCount = Mathf.Clamp(emitters, 1, GameConstants.AdEmitterCap);
            _emitterBase = EmitterCount;
            RailX = railX;
            ClampRail();
            Gold = 0;
            BaseHp = 30;
            MaxBaseHp = 30;
            if (_charge != null && shadowCol >= 0 && shadowCol < GameConstants.Columns)
                _charge[shadowCol, ChShadow] = 3;
            if (GmLookKind == 2 && _charge != null)
            {
                // 差一发就满，进场第一发就能看到击中那下。
                _charge[1, ChHeavy] = Mathf.Max(0, CardCatalog.ChargeNeed(CardId.Heavy, 3) - 1);
                _charge[2, ChExplode] = Mathf.Max(0, CardCatalog.Get(CardId.Explode).ChargeNeed - 1);
                _charge[4, ChPierce] = Mathf.Max(0, CardCatalog.Get(CardId.Pierce).ChargeNeed - 1);
            }
            for (int i = 0; i < EmitterCount && i < _fireCd.Length; i++)
                _fireCd[i] = 0.05f;
        }

        // 预览局把这一列的常驻字先标上，出膛就是三字诀的样子。伤害仍等炮弹爬过格子再结算一次。
        void GmPreviewMods(BulletActor b, int col)
        {
            if (b.Mods == null || Grid == null) return;
            for (int row = 0; row < OpenRows; row++)
            {
                if (!Open[col, row] || !Grid[col, row].HasValue) continue;
                CardId id = Grid[col, row].Value;
                // 新特效预览把蓄力字、词组字也先标上，出膛就是秘卷的样子。
                if (GmLookKind != 2 && CardCatalog.Get(id).Wake != CardWake.Always) continue;
                b.Mods.Mark(id, EffectiveStar(col, row));
            }
            NotePairs(b.Mods);
        }

        public bool AddEmitter(bool toast = true)
        {
            if (EmitterCount >= EmitterCap) return false;
            int i = EmitterCount;
            EmitterCount++;
            if (i >= 0 && i < _fireCd.Length) _fireCd[i] = 0.15f;
            ClampRail();
            if (toast) ShowToast("多一门炮");
            return true;
        }

        void TickEmitters(float dt)
        {
            ClampRail();
            for (int i = 0; i < EmitterCount; i++)
            {
                int col = FieldLayout.ColumnAtX(RailX + i * GameConstants.CellWidth);
                float interval = GameConstants.BaseFireInterval * _intervalMul * _skinInterval;
                if (RushTime > 0f) interval *= RushInterval;
                ShotAge[i] += dt;
                _fireCd[i] -= dt;
                if (_fireCd[i] > 0f) continue;
                _fireCd[i] = interval;
                ShotAge[i] = 0f;
                float x = RailX + i * GameConstants.CellWidth;
                FireBullet(new Vector2(x, GameConstants.EmitterY + 0.24f), Vector2.up);
                AudioBus.Shot(ShotPitch(_skinId));
            }
        }

        BulletActor FireBullet(Vector2 pos, Vector2 dir)
        {
            var b = new BulletActor
            {
                Id = NextActorId++,
                Pos = pos,
                Vel = dir.normalized * GameConstants.BulletSpeed,
                NextRow = 0
            };
            // 皮肤加的是单发默认伤害，算在基础里；炮台伤害线和「强攻」是终乘，
            // 要连金字的加算一起放大。分裂弹靠 CopyFrom 继承。
            b.Mods.BaseDamage += _skinDamage;
            b.Mods.FinalMul = _damageMul * (RageTime > 0f ? RageMul : 1f);
            Bullets.Add(b);
            return b;
        }

        void TickBullets(float dt)
        {
            TickGhosts(dt);
            _deadBullets.Clear();
            for (int i = 0; i < Bullets.Count; i++)
            {
                BulletActor b = Bullets[i];
                if (b.Dead) continue;
                if (b.Mods.Homing > 0f)
                    Steer(b, dt);
                b.Pos += b.Vel * dt;
                if (b.MirrorBounce)
                {
                    float wallX = FieldLayout.FieldWidth * 0.5f - 0.14f;
                    if (b.Pos.x < -wallX && b.Vel.x < 0f)
                    {
                        b.Pos.x = -wallX;
                        b.Vel.x = -b.Vel.x;
                        b.MirrorBounce = false;
                    }
                    else if (b.Pos.x > wallX && b.Vel.x > 0f)
                    {
                        b.Pos.x = wallX;
                        b.Vel.x = -b.Vel.x;
                        b.MirrorBounce = false;
                    }
                }
                ApplyRows(b);
                ArmGhost(b);
                if (b.Mods.Rebound > 0f && !b.Returning && b.Pos.y > ReboundTop) Turn(b, null);
                if (b.Pos.y > GameConstants.WorldHalfHeight + 1f || (b.Returning && b.Pos.y < ReboundFloor))
                    b.Dead = true;
                else
                    HitTest(b);
                if (b.Dead) _deadBullets.Add(i);
            }
            for (int i = _deadBullets.Count - 1; i >= 0; i--)
                Bullets.RemoveAt(_deadBullets[i]);
        }

        void Steer(BulletActor b, float dt)
        {
            EnemyActor best = null;
            float bestD = 999f;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Hidden) continue;
                float d = (e.Pos - b.Pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            if (best == null) return;
            Vector2 want = (best.Pos - b.Pos).normalized;
            b.Vel = Vector2.Lerp(b.Vel.normalized, want, b.Mods.Homing * dt).normalized * b.Vel.magnitude;
        }

        void ApplyRows(BulletActor b)
        {
            int maxRow = Mathf.Max(OpenRows, GameConstants.Rows);
            while (b.NextRow < maxRow && b.Pos.y >= FieldLayout.RowApplyY(b.NextRow))
            {
                int col = FieldLayout.ColumnAtX(b.Pos.x);
                CheckCrystalPass(b, col, b.NextRow);
                CheckNexusPass(b, col, b.NextRow);
                CheckTideAndFurnacePass(b, col, b.NextRow);
                if (b.NextRow < OpenRows)
                {
                    if (b.Mother && (_charge != null) && (b.ChargedMask & (1 << col)) == 0)
                        StampColumn(b, col);
                    CardId? id = Grid[col, b.NextRow];
                    if (id.HasValue)
                    {
                        CardDef def = CardCatalog.Get(id.Value);
                        if (def.Wake == CardWake.Always && DustTimer[col, b.NextRow] <= 0f)
                        {
                            ApplyMod(b, id.Value, EffectiveStar(col, b.NextRow));
                            if (b.Mother) Beat(CellBeat.Pass, col, b.NextRow);
                        }
                    }
                }
                b.NextRow++;
            }
        }

        void StampColumn(BulletActor b, int col)
        {
            WashColumnDust(col);
            NoteTrios(col);
            if (GmLook) GmPreviewMods(b, col);
            b.ChargedMask |= 1 << col;
            ShotMods m = b.Mods;
            m.SourceCol = col;
            int chargeStep = ColumnChargeStep(col);
            // 图鉴按「这列摆过」记。这一发蓄满没有，跟收录无关。
            if (_pierceStar[col] > 0) NoteGlyph(CardId.Pierce);
            if (_explodeStar[col] > 0) NoteGlyph(CardId.Explode);
            if (_heavyStar[col] > 0) NoteGlyph(CardId.Heavy);
            if (_stunStar[col] > 0) NoteGlyph(CardId.Stun);
            if (_shadowStar[col] > 0) NoteGlyph(CardId.Shadow);
            if (_word[col] != WordId.None) NoteWord(_word[col]);

            // 没蓄满就不算带上这个字：不换弹形，也不加它的伤、状态和招牌。
            if (_pierceStar[col] > 0 && PullCharge(col, ChPierce, CardCatalog.Get(CardId.Pierce).ChargeNeed, chargeStep))
            {
                GlyphDef g = GlyphTable.Get(CardId.Pierce);
                m.Mark(CardId.Pierce, _pierceStar[col]);
                m.Pierce += g.Count.IntAt(_pierceStar[col]);
                m.PierceDecay = Mathf.Min(1f, g.Decay.At(_pierceStar[col]) + SealKeep(CardId.Pierce));
                if (m.FirstSeal(CardId.Pierce)) m.FinalMul *= 1f + SealFierce(CardId.Pierce);
                TakeSplash(m, SealSplash((int)CardId.Pierce));
            }
            if (_explodeStar[col] > 0 && PullCharge(col, ChExplode, CardCatalog.Get(CardId.Explode).ChargeNeed, chargeStep))
            {
                GlyphDef g = GlyphTable.Get(CardId.Explode);
                m.Mark(CardId.Explode, _explodeStar[col]);
                m.ExplodeR = Mathf.Max(m.ExplodeR, g.Radius.At(_explodeStar[col]) * (1f + SealWide(CardId.Explode)));
                m.ExplodeShare = Mathf.Min(1f, g.Decay.At(_explodeStar[col]) + SealKeep(CardId.Explode))
                                 * (1f + SealFierce(CardId.Explode));
            }
            if (_heavyStar[col] > 0 && PullCharge(col, ChHeavy, CardCatalog.ChargeNeed(CardId.Heavy, _heavyStar[col]), chargeStep))
            {
                // 只放大视觉，碰撞半径不动 —— 之前连 Radius 一起乘，炮弹会撑满格。
                m.Mark(CardId.Heavy, _heavyStar[col]);
                m.MulDamage *= Swell(GlyphTable.Get(CardId.Heavy).MulDamage.At(_heavyStar[col]), SealFierce(CardId.Heavy));
                TakeSplash(m, SealSplash((int)CardId.Heavy));
                if (ColumnHas(col, CardId.Gold) && ColumnHas(col, CardId.Break))
                {
                    m.StarMeteor = true;
                    m.Mark(CardId.Gold, Mathf.Max(1, ColumnBestStar(col, CardId.Gold)));
                    m.Mark(CardId.Break, Mathf.Max(1, ColumnBestStar(col, CardId.Break)));
                }
            }
            if (_stunStar[col] > 0 && PullCharge(col, ChStun, CardCatalog.Get(CardId.Stun).ChargeNeed, chargeStep))
            {
                m.Mark(CardId.Stun, _stunStar[col]);
                m.AddStatus(SealStatus(CardId.Stun, new StatusHit
                {
                    Kind = StatusKind.Stun,
                    Time = GlyphTable.Get(CardId.Stun).Time.At(_stunStar[col])
                }));
                TakeSplash(m, SealSplash((int)CardId.Stun));
            }
            if (_shadowStar[col] > 0 && PullCharge(col, ChShadow, CardCatalog.Get(CardId.Shadow).ChargeNeed, chargeStep))
            {
                GlyphDef g = GlyphTable.Get(CardId.Shadow);
                m.Mark(CardId.Shadow, _shadowStar[col]);
                m.GhostShare = Mathf.Max(m.GhostShare, g.Power.At(_shadowStar[col]));
            }
            int wordNeed = _word[col] == WordId.ArrowRain
                ? CardCatalog.WordChargeNeed(_word[col], _wordGate[col])
                : CardCatalog.WordChargeNeed(_word[col]);
            if (_word[col] != WordId.None && PullCharge(col, ChWord, wordNeed, chargeStep))
            {
                WordId id = _word[col];
                WordDef w = GlyphTable.Word(id);
                int ws = Mathf.Max(1, _wordStar[col]);
                m.Word = id;
                m.WordLook = id;
                // 「斩」不走 ApplyMod。只有连斩这一发真正打出来，才算带着它，雷决/连环绝斩才会亮。
                if (id == WordId.Cleave)
                {
                    m.Mark(CardId.Link, Mathf.Max(1, ws));
                    m.Mark(CardId.Slash, Mathf.Max(1, ws));
                }
                float f = SealFierce(id);
                TakeSplash(m, SealSplash(SealCatalog.KeyOf(id)));
                switch (id)
                {
                    case WordId.InstantKill:
                        m.Mark(CardId.Sec, ws);
                        m.Mark(CardId.Kill, ws);
                        m.InstantKill = true;
                        m.ExecuteHp = Mathf.Max(m.ExecuteHp, Mathf.Min(0.95f, w.ExecuteHp.At(ws) * (1f + f)));
                        m.ExecuteBoss = Mathf.Max(m.ExecuteBoss, Mathf.Min(0.25f, w.ExecuteBoss.At(ws) * (1f + f)));
                        if (ColumnHas(col, CardId.Mirror))
                        {
                            m.MirrorExecute = true;
                            m.Mark(CardId.Mirror, Mathf.Max(1, ColumnBestStar(col, CardId.Mirror)));
                        }
                        break;
                    case WordId.ArrowRain:
                        // 万、箭平时不写进炮弹。穿也在这一发上时，体槽才能换成穿云箭。
                        m.Mark(CardId.Myriad, ws);
                        m.Mark(CardId.Arrow, ws);
                        RainArrows(col, ws, b);
                        break;
                    case WordId.Knockback:
                        m.PushColumn = Mathf.Max(m.PushColumn, w.Move.At(ws) * (1f + SealMove(id)));
                        m.MarkPush = Mathf.Max(m.MarkPush, f);
                        break;
                    case WordId.Cleave:
                        m.CleaveLeft = Mathf.Max(m.CleaveLeft, w.Count.IntAt(ws));
                        m.CleaveDecay = Mathf.Min(1f, w.Decay.At(ws) + SealKeep(id)) * (1f + f);
                        if (ColumnHas(col, CardId.Chain))
                        {
                            m.ChainCleave = true;
                            m.Mark(CardId.Chain, Mathf.Max(1, ColumnBestStar(col, CardId.Chain)));
                        }
                        break;
                    case WordId.Crush:
                        m.Mark(CardId.Qian, ws);
                        m.Mark(CardId.Jun, ws);
                        m.Crush = Mathf.Max(m.Crush, w.Damage.At(ws) * (1f + f));
                        if (ColumnHas(col, CardId.Gather))
                        {
                            m.SeaCrush = true;
                            m.Mark(CardId.Gather, Mathf.Max(1, ColumnBestStar(col, CardId.Gather)));
                        }
                        break;
                    case WordId.Sweep:
                        m.Mark(CardId.Heng, ws);
                        m.Mark(CardId.Sao, ws);
                        m.SweepCols = Mathf.Max(m.SweepCols, w.Count.IntAt(ws));
                        m.SweepShare = Mathf.Max(m.SweepShare, w.Damage.At(ws) * (1f + f));
                        if (ColumnHas(col, CardId.Heavy))
                        {
                            m.HeavySweep = true;
                            m.Mark(CardId.Heavy, Mathf.Max(1, _heavyStar[col]));
                        }
                        break;
                    case WordId.HeavenPunish:
                        m.Mark(CardId.Tian, ws);
                        m.Mark(CardId.Fa, ws);
                        m.HeavenMul = Mathf.Max(m.HeavenMul, w.Damage.At(ws) * (1f + f));
                        m.HeavenMissing = Mathf.Max(m.HeavenMissing, w.ExecuteHp.At(ws) * (1f + f));
                        m.HeavenBossCap = Mathf.Max(m.HeavenBossCap, w.ExecuteBoss.At(ws) * (1f + f));
                        if (ColumnHas(col, CardId.Thunder))
                        {
                            m.NineThunder = true;
                            m.Mark(CardId.Thunder, Mathf.Max(1, ColumnBestStar(col, CardId.Thunder)));
                        }
                        break;
                }
            }
            NotePairs(m);
        }

        // 过 N 发：这一发先占一格，满 N 格当发就生效并清零。
        // 原先是满了再等下一发才放，格子会满着空等，和「进度满了就放」对不上。
        bool PullCharge(int col, int kind, int need, int step = 1)
        {
            if (PreviewFill) return true;
            if (need <= 0) return true;
            int n = _charge[col, kind] + Mathf.Max(1, step);
            if (n < need)
            {
                _charge[col, kind] = n;
                return false;
            }
            _charge[col, kind] = 0;
            BeatCharged(col, kind);
            return true;
        }

        void BeatCharged(int col, int kind)
        {
            bool fired = false;
            for (int r = 0; r < OpenRows; r++)
            {
                if (!Grid[col, r].HasValue) continue;
                CardDef def = CardCatalog.Get(Grid[col, r].Value);
                bool mine = kind == ChWord
                    ? def.Wake == CardWake.WordPart && def.Word == _word[col]
                    : def.Wake == CardWake.Charge && ChargeKind(def.Id) == kind;
                if (!mine) continue;
                var p = Pulse(CellBeat.Fire, col, r);
                p.Word = kind == ChWord ? _word[col] : WordId.None;
                Pulses.Add(p);
                fired = true;
            }
            if (fired) AudioBus.ChargeFire(kind == ChWord);
        }

        CellPulse Pulse(CellBeat beat, int col, int row)
        {
            CardId? id = Grid != null ? Grid[col, row] : null;
            return new CellPulse
            {
                Col = col, Row = row, Beat = beat,
                Card = id ?? CardId.None,
                Old = CardId.None,
                Star = Stars != null ? Stars[col, row] : 0,
                Mate = -1
            };
        }

        void Beat(CellBeat beat, int col, int row) => Pulses.Add(Pulse(beat, col, row));

        public void DenyCell(int col, int row) => Beat(CellBeat.Deny, col, row);

        // 铲子挖开一格。指定位置，不要求和已开的格子相连。
        public bool Dig(int col, int row)
        {
            if (col < 0 || col >= GameConstants.Columns || row < 0 || row >= GameConstants.Rows) return false;
            if (Open[col, row]) return false;
            Open[col, row] = true;
            OpenRows = Mathf.Max(OpenRows, row + 1);
            Beat(CellBeat.Unlock, col, row);
            AudioBus.CellUpgrade(2);
            return true;
        }

        // 单支 = 这一发普通炮弹（暴击和甲之前）× 星级份额。
        // 蓄满发生在进列的时候，上面几格的常驻字还没走到，这里补进同一发里，
        // 这样落箭和这发炮弹打到顶上时的伤害是同一条公式。
        float RainDamage(BulletActor src, int col, int star)
        {
            var m = new ShotMods();
            m.CopyFrom(src.Mods);
            for (int row = src.NextRow; row < OpenRows; row++)
            {
                CardId? id = Grid[col, row];
                if (!id.HasValue) continue;
                if (CardCatalog.Get(id.Value).Wake != CardWake.Always) continue;
                int s = EffectiveStar(col, row);
                GlyphDef g = GlyphTable.Get(id.Value);
                m.Mark(id.Value, s);
                if (g.Family != GlyphFamily.Hurt) continue;
                float f = SealFierce(id.Value);
                m.AddDamage += g.AddDamage.At(s) * (1f + f);
                if (g.MulDamage.Any) m.MulDamage *= Swell(g.MulDamage.At(s), f);
            }
            SignaturePairs.Tune(m);
            float share = GlyphTable.Word(WordId.ArrowRain).Damage.At(star) * (1f + SealFierce(WordId.ArrowRain));
            float dmg = m.BaseDamage * m.Decay;
            dmg = m.GoldRidesMul ? (dmg + m.AddDamage) * m.MulDamage : dmg * m.MulDamage + m.AddDamage;
            dmg *= m.FinalMul * StudyMul(m);
            return dmg * share;
        }

        void RainArrows(int col, int star, BulletActor src)
        {
            // 箭从炮口一带铺满六列往上射。密度跟星走，伤害在箭尖经过敌人时才结算。
            // 普通万箭打中第一只就散。同一列有「穿」时是穿云箭，打中不散，继续射上面那只。
            // 同一波共用 Claimed，每只敌人仍然只挨一支。
            bool cloud = ColumnHas(col, CardId.Pierce);
            float dmg = RainDamage(src, col, star);
            // 穿云箭打中不散，同一支能连着打上面的敌人，单支比万箭略低。
            if (cloud) dmg *= 0.85f;
            // 和万箭同一套支数：1 星 12、2 星 16、3 星 20。
            int n = 8 + star * 4;
            float left = FieldLayout.ColumnX(0);
            float right = FieldLayout.ColumnX(GameConstants.Columns - 1);
            var claimed = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float u = n == 1 ? 0.5f : i / (n - 1f);
                float x = Mathf.Lerp(left, right, u) + UnityEngine.Random.Range(-0.06f, 0.06f);
                Rain.Add(new RainArrow
                {
                    Id = ++_rainSeq,
                    Pos = new Vector2(x, GameConstants.EmitterY - UnityEngine.Random.Range(0.15f, 2.2f)),
                    Speed = UnityEngine.Random.Range(4.6f, 5.8f),
                    Dmg = dmg,
                    Mods = src.Mods,
                    Src = src,
                    Claimed = claimed,
                    Cloud = cloud
                });
            }
            if (cloud)
            {
                ShowFloat(new Vector2(FieldLayout.ColumnX(col), 2.4f), "穿云", InkTheme.GoldHi, 1.55f);
                AddShake(0.24f);
            }
            else
            {
                ShowFloat(new Vector2(FieldLayout.ColumnX(col), 2.4f), "万箭", InkTheme.Word, 1.25f);
                AddShake(0.14f);
            }
            AudioBus.Spell(cloud ? 1.22f : 1.08f);
        }

        bool ColumnHas(int col, CardId id)
        {
            if (col < 0 || col >= GameConstants.Columns || Grid == null) return false;
            for (int r = 0; r < OpenRows; r++)
                if (Open[col, r] && Grid[col, r] == id && Stars[col, r] > 0) return true;
            return false;
        }

        void TickRain(float dt)
        {
            for (int i = Rain.Count - 1; i >= 0; i--)
            {
                RainArrow a = Rain[i];
                float y0 = a.Pos.y;
                a.Pos.y += a.Speed * dt;
                bool gone = a.Pos.y > GameConstants.WorldHalfHeight + 1.4f;
                if (!gone) StrikeRain(a, y0);
                if (gone || a.Spent) Rain.RemoveAt(i);
            }
        }

        void StrikeRain(RainArrow a, float y0)
        {
            if (a.Claimed == null || a.Mods == null) return;
            float band = GameConstants.CellWidth * 0.62f;
            _rainPick.Clear();
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Hidden || a.Claimed.Contains(e.Id)) continue;
                if (Mathf.Abs(e.Pos.x - a.Pos.x) > band) continue;
                // 这一帧箭尖扫过的那段。怪身和这段重叠才算打中，避免从怪身上穿过去没结算。
                float top = Mathf.Max(y0, a.Pos.y);
                float bot = Mathf.Min(y0, a.Pos.y);
                if (e.Pos.y > top + e.Radius) continue;
                if (e.Pos.y + e.Radius < bot) continue;
                _rainPick.Add(e);
            }
            // 箭往上飞，同一帧叠在一起时先打下面那只。
            for (int i = 1; i < _rainPick.Count; i++)
            {
                EnemyActor key = _rainPick[i];
                int j = i - 1;
                while (j >= 0 && _rainPick[j].Pos.y > key.Pos.y)
                {
                    _rainPick[j + 1] = _rainPick[j];
                    j--;
                }
                _rainPick[j + 1] = key;
            }
            for (int i = 0; i < _rainPick.Count; i++)
            {
                EnemyActor e = _rainPick[i];
                if (e.Dead || a.Claimed.Contains(e.Id)) continue;
                a.Claimed.Add(e.Id);
                ResolveHit(e, a.Mods, a.Src, HitSource.Arrow, a.Dmg);
                if (!a.Cloud)
                {
                    a.Spent = true;
                    return;
                }
                PairPop(PairFx.Cloud, e.Pos, 2.1f);
            }
        }

        // 常驻字过格时生效。全部按族查表，加字不用改这里。
        void ApplyMod(BulletActor b, CardId id, int star)
        {
            GlyphDef g = GlyphTable.Get(id);
            ShotMods m = b.Mods;
            m.Mark(id, star);
            float f = SealFierce(id);
            TakeSplash(m, SealSplash((int)id));

            switch (g.Family)
            {
                case GlyphFamily.Hurt:
                    m.AddDamage += g.AddDamage.At(star) * (1f + f);
                    if (g.MulDamage.Any) m.MulDamage *= Swell(g.MulDamage.At(star), f);
                    if (g.Leech.Any)
                    {
                        m.Leech += g.Leech.At(star) * (1f + f);
                        m.LeechCap = Mathf.Max(m.LeechCap, g.LeechCap.At(star));
                    }
                    if (id == CardId.Wealth)
                        m.WealthChance = Mathf.Max(m.WealthChance, g.Power.At(star));
                    break;
                case GlyphFamily.Status:
                    m.AddStatus(SealStatus(id, new StatusHit
                    {
                        Kind = g.Status,
                        Power = g.Power.At(star),
                        Time = g.Time.At(star),
                        Radius = g.Radius.At(star),
                        Stacks = g.Stacks.IntAt(star),
                        Chain = g.Count.IntAt(star)
                    }));
                    // 冰 ★3 才有几率把缓升成冻，掷点留到命中时
                    if (id == CardId.Fire) m.BurnPop = m.BurnPop || GlyphTable.BurnPop(star);
                    break;
                case GlyphFamily.Move:
                    if (g.Axis == MoveAxis.Column)
                    {
                        m.PushColumn = Mathf.Max(m.PushColumn, g.Move.At(star) * (1f + SealMove(id)));
                        m.PushHold = Mathf.Max(m.PushHold, g.Time.At(star) * (1f + SealLast(id)));
                        m.MarkPush = Mathf.Max(m.MarkPush, f);
                    }
                    else if (g.Axis == MoveAxis.Lateral)
                    {
                        m.PushLateral = Mathf.Max(m.PushLateral, g.Move.IntAt(star));
                        m.LateralExtra = Mathf.Max(m.LateralExtra, Mathf.Min(1f, g.Move.At(star) * SealMove(id)));
                        m.MarkWind = Mathf.Max(m.MarkWind, f);
                        // 风 ★3 带一小段缓
                        if (g.Time.At(star) > 0f)
                            m.AddStatus(new StatusHit
                            {
                                Kind = StatusKind.Slow,
                                Power = 0.8f,
                                Time = g.Time.At(star)
                            });
                    }
                    else if (g.Axis == MoveAxis.Center)
                    {
                        m.GatherR = Mathf.Max(m.GatherR, g.Radius.At(star) * (1f + SealWide(id)));
                        m.GatherPull = Mathf.Max(m.GatherPull, g.Move.At(star) * (1f + SealMove(id)));
                        m.GatherHold = Mathf.Max(m.GatherHold, g.Time.At(star));
                        m.MarkGather = Mathf.Max(m.MarkGather, f);
                    }
                    break;
                case GlyphFamily.Ballistic:
                    if ((id == CardId.Track || id == CardId.Accel) && f > 0f && m.FirstSeal(id))
                        m.FinalMul *= 1f + f;
                    if (id == CardId.Track) m.Homing = Mathf.Max(m.Homing, g.Ballistic.At(star));
                    else if (id == CardId.Accel)
                        b.Vel = b.Vel.normalized * (b.Vel.magnitude * g.Ballistic.At(star));
                    else if (id == CardId.Split)
                    {
                        int col = FieldLayout.ColumnAtX(b.Pos.x);
                        if ((b.SplitMask & (1 << col)) == 0)
                        {
                            b.SplitMask |= 1 << col;
                            Split(b, star);
                        }
                    }
                    // 烈度留到折返时再乘。和分裂叠在同一发上要先封顶，乘早了会被封顶吃掉。
                    else if (id == CardId.Rebound) m.Rebound = Mathf.Max(m.Rebound, g.Rebound.At(star));
                    else if (id == CardId.Shadow)
                        m.GhostShare = Mathf.Max(m.GhostShare, g.Power.At(star));
                    else if (id == CardId.Mirror)
                        m.MirrorShare = Mathf.Max(m.MirrorShare, (g.Power.At(star) + SealKeep(CardId.Mirror)) * (1f + f));
                    break;
            }
            PaintBodyColor(m);
            NoteGlyph(id);
            NotePairs(m);
        }

        void NoteTrios(int col)
        {
            if (PreviewFill || CodexHit == null) return;
            for (int i = 0; i < _codexTrio.Length; i++)
            {
                if (_codexTrio[i]) continue;
                SignatureTrio t = SignatureTrios.All[i];
                if (!ColumnHas(col, t.A) || !ColumnHas(col, t.B) || !ColumnHas(col, t.C)) continue;
                _codexTrio[i] = true;
                CodexHit(CodexKind.Trio, i);
            }
        }

        // 影弹紧跟触发它的那一发，不跟母弹一起死。只继承这一列的常驻字。
        // 以前要等爬完列再从炮口补，中间还空 0.2 秒。射速一快，下一发普通弹先出去，
        // 影子就落在火后面，看起来像差了一个间隔。
        void ArmGhost(BulletActor b)
        {
            if (b.Ghost || b.GhostArmed || b.Mods.GhostShare <= 0f) return;
            b.GhostArmed = true;
            ShotMods mods = BuildGhostMods(b);
            Vector2 vel = PendingGhostSpeed.sqrMagnitude > 0.01f
                ? PendingGhostSpeed
                : (b.Vel.sqrMagnitude > 0.01f ? b.Vel : Vector2.up * GameConstants.BulletSpeed);
            Vector2 dir = vel.sqrMagnitude > 0.01f ? vel.normalized : Vector2.up;
            const float follow = 0.72f;
            Vector2 pos = b.Pos - dir * follow;
            float muzzle = GameConstants.EmitterY + 0.24f;
            if (pos.y < muzzle) pos.y = muzzle;
            _ghosts.Add(new PendingGhost
            {
                In = 0f,
                Pos = pos,
                Vel = vel,
                Mods = mods
            });
        }

        ShotMods BuildGhostMods(BulletActor src)
        {
            int col = FieldLayout.ColumnAtX(src.Pos.x);
            var dummy = new BulletActor
            {
                Pos = src.Pos,
                Vel = Vector2.up * GameConstants.BulletSpeed,
                Mother = false,
                Ghost = true,
                NextRow = OpenRows
            };
            dummy.Mods.BaseDamage = src.Mods.BaseDamage;
            dummy.Mods.FinalMul = src.Mods.FinalMul;
            if (Grid != null)
            {
                for (int row = 0; row < OpenRows; row++)
                {
                    if (!Open[col, row]) continue;
                    CardId? id = Grid[col, row];
                    if (!id.HasValue || id.Value == CardId.Shadow || id.Value == CardId.Split) continue;
                    if (CardCatalog.Get(id.Value).Wake != CardWake.Always) continue;
                    ApplyMod(dummy, id.Value, EffectiveStar(col, row));
                }
            }
            float share = Mathf.Clamp(src.Mods.GhostShare, 0.05f, 1f);
            ShotMods m = dummy.Mods;
            m.Decay *= share;
            m.AddDamage *= share;
            // 蓄力在进列那一下就记上了，火字可能还在上面一排。鬼火按这一列有没有火来认。
            bool fullBurn = (src.Mods.Has(CardId.Fire) || ColumnHas(col, CardId.Fire))
                && (src.Mods.Has(CardId.Shadow) || ColumnHas(col, CardId.Shadow));
            m.ScalePowers(share, fullBurn ? StatusKind.Burn : StatusKind.None);
            m.GhostShare = 0f;
            m.GhostFire = fullBurn;
            bool wealthShadow = (src.Mods.Has(CardId.Wealth) || ColumnHas(col, CardId.Wealth))
                && (src.Mods.Has(CardId.Shadow) || ColumnHas(col, CardId.Shadow));
            if (wealthShadow)
            {
                m.WealthShadow = true;
                m.Mark(CardId.Wealth, Mathf.Max(1, ColumnBestStar(col, CardId.Wealth)));
                m.Mark(CardId.Shadow, Mathf.Max(1, _shadowStar[col]));
            }
            dummy.Vel = dummy.Vel.sqrMagnitude > 0.01f ? dummy.Vel : Vector2.up * GameConstants.BulletSpeed;
            // 加速字改的是 dummy 的速度，补弹要用那一档。
            PendingGhostSpeed = dummy.Vel;
            return m;
        }

        Vector2 PendingGhostSpeed;

        void TickGhosts(float dt)
        {
            for (int i = _ghosts.Count - 1; i >= 0; i--)
            {
                PendingGhost g = _ghosts[i];
                g.In -= dt;
                if (g.In > 0f) continue;
                _ghosts.RemoveAt(i);
                var b = new BulletActor
                {
                    Id = NextActorId++,
                    Pos = g.Pos,
                    Vel = g.Vel.sqrMagnitude > 0.01f ? g.Vel : Vector2.up * GameConstants.BulletSpeed,
                    NextRow = OpenRows,
                    Mother = false,
                    Ghost = true,
                    GhostArmed = true
                };
                b.Mods.CopyFrom(g.Mods);
                Bullets.Add(b);
            }
        }

        void NoteGlyph(CardId id)
        {
            if (CodexHit == null || PreviewFill || _codexGlyph[(int)id]) return;
            _codexGlyph[(int)id] = true;
            CodexHit(CodexKind.Glyph, (int)id);
        }

        void NoteWord(WordId id)
        {
            if (CodexHit == null || PreviewFill || _codexWord[(int)id]) return;
            _codexWord[(int)id] = true;
            CodexHit(CodexKind.Word, (int)id);
        }

        void NotePairs(ShotMods m)
        {
            if (PreviewFill) return;
            for (int i = 0; i < _pairLit.Length; i++)
            {
                if (_pairLit[i] || !SignaturePairs.Lit(m, i)) continue;
                _pairLit[i] = true;
                PairsLit++;
            }
            if (CodexHit == null) return;
            for (int i = 0; i < _codexPair.Length; i++)
            {
                if (_codexPair[i] || !SignaturePairs.Lit(m, i)) continue;
                _codexPair[i] = true;
                CodexHit(CodexKind.Pair, i);
            }
        }

        // 弹体主色取所有元素字的均值，槽位表现另算。
        static void PaintBodyColor(ShotMods m)
        {
            Color sum = Color.clear;
            int n = 0;
            for (int i = 0; i < CardCatalog.IdCount; i++)
            {
                var id = (CardId)i;
                if (m.Star(id) <= 0) continue;
                Color a = CardCatalog.Accent(id);
                float sat = Mathf.Max(a.r, Mathf.Max(a.g, a.b)) - Mathf.Min(a.r, Mathf.Min(a.g, a.b));
                if (sat < 0.12f) continue;
                sum += a;
                n++;
            }
            if (n > 0) m.Color = sum / n;
        }

        void Split(BulletActor source, int star)
        {
            GlyphDef g = GlyphTable.Get(CardId.Split);
            int extra = g.Count.IntAt(star) - 1;
            float spread = 13f;
            for (int i = 0; i < extra; i++)
            {
                float side = extra == 1 ? (i == 0 ? -1f : 1f) : (i - (extra - 1) * 0.5f);
                float ang = side * spread;
                Vector2 dir = Quaternion.Euler(0f, 0f, ang) * Vector2.up;
                BulletActor clone = FireBullet(source.Pos, dir);
                clone.Mods.CopyFrom(source.Mods);
                // 影弹跟着走过「影」那一格的那发走，裂开的子弹不把已经排上的补弹再复制一份。
                clone.Mods.GhostShare = 0f;
                clone.GhostArmed = false;
                clone.Mods.Decay *= Mathf.Min(1f, g.Decay.At(star) + SealKeep(CardId.Split));
                clone.Mods.FinalMul *= 1f + SealFierce(CardId.Split);
                clone.Radius = source.Radius;
                clone.NextRow = source.NextRow + 1;
                clone.Vel = dir * source.Vel.magnitude;
                clone.Mother = false;
                clone.ChargedMask = source.ChargedMask;
                clone.SplitMask = source.SplitMask;
            }
        }

        void HitTest(BulletActor b)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Doom > 0f || b.HitIds.Contains(e.Id)) continue;
                if ((e.Pos - b.Pos).sqrMagnitude > (e.Radius + b.Radius) * (e.Radius + b.Radius)) continue;
                b.HitIds.Add(e.Id);
                Vector2 dir = b.Vel.sqrMagnitude > 0.01f ? b.Vel.normalized : Vector2.up;
                _cleaveFrom = b.Pos - dir * 1.1f;
                _cleaveStep = 0;
                _cleaveWeb.Clear();
                ResolveHit(e, b.Mods, b, HitSource.Direct);
                SkinEcho(e, b);
                TryWealthShadowHit(b, e);
                if (b.Mods.MirrorShare > 0f) SpawnMirrorRefract(b, e);
                if (b.Mods.StarMeteor) StrikeStarMeteor(b, e);
                if (b.Mods.SeaCrush && b.Mods.Crush > 0f) StrikeSeaCrush(b, e);
                if (b.Mods.HeavenMul > 0f) StrikeHeavenPunish(b, e);
                if (b.Mods.SweepCols > 0) StrikeSweep(b, e);
                if (b.Mods.Splash > 0f) Splash(b, e);
                if (b.Mods.ChainCleave) OnChainCleaveStep(b, e, b.Mods.CleaveLeft <= 0);
                while (b.Mods.CleaveLeft > 0) Cleave(b);
                if (b.Mods.GatherR > 0f) Gather(b, e);
                if (b.Mods.ExplodeR > 0f) Explode(b.Pos, b.Mods, b);
                if (b.Mods.Pierce > 0) { b.Mods.Pierce--; b.Mods.Decay *= b.Mods.PierceDecay; }
                else if (b.Mods.Rebound > 0f && !b.Returning)
                {
                    Turn(b, e);
                    break;
                }
                else
                {
                    b.Dead = true;
                    break;
                }
            }
            if (!b.Dead && HitJudgeSeals(b)) b.Dead = true;
            if (!b.Dead && HitAct3Targets(b)) b.Dead = true;
            if (!b.Dead && HitAct4Targets(b)) b.Dead = true;
            if (!b.Dead && HitChests(b)) b.Dead = true;
        }

        // 海浪：命中时把四成伤害溅到身边的怪。闪电：再电最近的一只，伤害五成半。
        // 只从本体命中长出来，回响自己不再往外跳。
        void SkinEcho(EnemyActor hit, BulletActor b)
        {
            if (hit == null || b == null) return;
            ShotMods m = b.Mods;
            float flat = m.BaseDamage * m.Decay * m.FinalMul * StudyMul(m);
            if (_skinId == SkinCatalog.Tide)
            {
                hit.Slow = Mathf.Min(hit.Slow, SkinCatalog.TideSlow);
                hit.SlowTime = Mathf.Max(hit.SlowTime, SkinCatalog.TideSlowTime);
                Bursts.Add(new FxBurst
                {
                    Pos = hit.Pos, Kind = HitFx.Water, Tint = InkTheme.WaterHi, Scale = 0.95f
                });
                float reach0 = 0.95f;
                for (int i = 0; i < Enemies.Count; i++)
                {
                    EnemyActor e = Enemies[i];
                    if (e.Dead || e.Doom > 0f || e.Hidden || e.Id == hit.Id || b.HitIds.Contains(e.Id)) continue;
                    float reach = reach0 + e.Radius;
                    if ((e.Pos - hit.Pos).sqrMagnitude > reach * reach) continue;
                    b.HitIds.Add(e.Id);
                    ResolveHit(e, m, b, HitSource.Echo, flat * 0.40f);
                    Bursts.Add(new FxBurst
                    {
                        Pos = e.Pos, Kind = HitFx.Water, Tint = InkTheme.WaterHi, Scale = 0.7f
                    });
                }
                return;
            }
            if (_skinId != SkinCatalog.Bolt) return;
            EnemyActor best = null;
            float bestD = 2.3f * 2.3f;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Doom > 0f || e.Hidden || e.Id == hit.Id || b.HitIds.Contains(e.Id)) continue;
                float d = (e.Pos - hit.Pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            if (best == null) return;
            b.HitIds.Add(best.Id);
            Arcs.Add(new ArcFx { A = hit.Pos, B = best.Pos, Tint = InkTheme.Hex("7EB6FF") });
            Bursts.Add(new FxBurst
            {
                Pos = best.Pos, Kind = HitFx.Thunder, Tint = InkTheme.ThunderHi, Scale = 0.85f
            });
            AudioBus.Zap();
            ResolveHit(best, m, b, HitSource.Echo, flat * 0.55f);
        }

        // 广域印章给没有半径的字加的那块溅射：命中点身边的怪吃五成伤害，状态和推拉照常上。
        void Splash(BulletActor b, EnemyActor hit)
        {
            if (hit == null) return;
            float r = b.Mods.Splash;
            int n = 0;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Doom > 0f || e.Hidden || e.Id == hit.Id || b.HitIds.Contains(e.Id)) continue;
                float reach = r + e.Radius;
                if ((e.Pos - hit.Pos).sqrMagnitude > reach * reach) continue;
                b.HitIds.Add(e.Id);
                ResolveHit(e, b.Mods, b, HitSource.Splash);
                n++;
            }
            if (n > 0)
                Bursts.Add(new FxBurst { Pos = hit.Pos, Kind = HitFx.Ink, Tint = InkTheme.GoldHi, Scale = 0.6f + r });
        }

        // 被推拉的怪挂一小段额外受伤。几种同时来取大的。
        const float MarkHold = 2f;

        static void MarkHurt(EnemyActor e, float amp)
        {
            if (amp <= 0f) return;
            e.MarkAmp = e.MarkTime > 0f ? Mathf.Max(e.MarkAmp, amp) : amp;
            e.MarkTime = MarkHold;
        }

        // 连斩光效从哪一只跳到哪一只，ResolveHit 里按它投递。
        Vector2 _cleaveFrom;
        int _cleaveStep;

        void Cleave(BulletActor b)
        {
            EnemyActor best = null;
            float bestD = 2.4f * 2.4f;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Doom > 0f || e.Hidden || b.HitIds.Contains(e.Id)) continue;
                float d = (e.Pos - b.Pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            // 找不到下一个就把跳数清零，否则 HitTest 的 while 会空转
            if (best == null)
            {
                b.Mods.CleaveLeft = 0;
                if (b.Mods.ChainCleave && _cleaveWeb.Count > 0)
                    OnChainCleaveStep(b, _cleaveWeb[_cleaveWeb.Count - 1], true);
                return;
            }
            b.Mods.CleaveLeft--;
            b.HitIds.Add(best.Id);
            ResolveHit(best, b.Mods, b, HitSource.Cleave);
            if (b.Mods.ChainCleave) OnChainCleaveStep(b, best, b.Mods.CleaveLeft <= 0);
            ShowFloat(best.Pos + Vector2.up * 0.1f, "斩", InkTheme.Ink, 0.88f);
        }

        void Explode(Vector2 pos, ShotMods m, BulletActor src)
        {
            float r = m.ExplodeR;
            if (m.Collapse) PairPop(PairFx.Collapse, pos, r);
            // 火球只在爆心炸一次，烟圈正好盖住伤害范围；圈里的怪各自只播普通命中。
            Bursts.Add(new FxBurst { Pos = pos, Kind = HitFx.Explode, Tint = InkTheme.Explode, Scale = r * BlastScale });
            AudioBus.Boom();
            PulseHitStop(0.10f);
            AddShake(0.18f);
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Doom > 0f || e.Hidden) continue;
                // 量到怪身边缘：大个子半个身子在圈里就该挨炸。
                float reach = r + e.Radius;
                if ((e.Pos - pos).sqrMagnitude > reach * reach) continue;
                if (!src.HitIds.Contains(e.Id))
                {
                    src.HitIds.Add(e.Id);
                    ResolveHit(e, m, src, HitSource.Area);
                }
            }
            // 烈爆：爆圈里留一片火地，圈里的、之后走进来的都按半程灼烧烧。
            if (m.BlazeGround) LightField(pos, r, m.StatusPower(StatusKind.Burn) * 0.5f, m.BurnLook);
            BlastChests(pos, r, m, src);
            DamageAct3TargetsInArea(pos, r, 1, src);
            DamageAct4TargetsInArea(pos, r, 1, src);
        }

        // 十步结算。所有伤害、状态、位移都从这里过，叠加规则只有这一份。
        // 第 9 步（域触发额外结算点）留在 HitTest，免得域里再套域。
        void ResolveHit(EnemyActor e, ShotMods m, BulletActor src, HitSource from, float flat = -1f)
        {
            // 招牌两两只在第一次命中前调一次数值，之后骨架照常走
            SignaturePairs.Tune(m);
            // 斩杀只在本体命中时生效，域伤害不再走斩杀
            bool execute = m.InstantKill && from == HitSource.Direct;

            // -1 隐身：只有炮弹本体打得着，打中就显形，这一下照常结算。
            if (e.Hidden)
            {
                if (from != HitSource.Direct) return;
                Reveal(e);
            }

            // 影弹的光效打在怪身上。鬼火是大团紫火，单独的影是一小团影子。
            if (from == HitSource.Direct && src != null && src.Ghost)
                PairPop(PairFx.Ghost, e.Pos, m.GhostFire ? 1f : 0.62f);

            // 0 盾：普通弹只破盾；斩杀、破 ★3、天罚破盾后本发继续结算伤害
            if (e.Shield)
            {
                e.Shield = false;
                e.ShieldGiven = false;
                OnRuneShieldBroken(e);
                e.HitFlash = 0.16f;
                PulseHitStop(0.06f);
                bool breaker = from == HitSource.Direct && m.Star(CardId.Break) >= 3;
                bool heavenBreak = from == HitSource.Direct && m.HeavenMul > 0f;
                ShowFloat(e.Pos + Vector2.up * 0.18f,
                    heavenBreak ? "碎盾" : breaker ? "破" : "挡",
                    heavenBreak ? InkTheme.GoldHi : breaker ? InkTheme.Break : InkTheme.Ink, 0.92f);
                if (!execute && !breaker && !heavenBreak)
                {
                    AudioBus.Hit();
                    return;
                }
            }

            // 落箭的 flat 已经是「这一发普通炮弹 × 星级份额」，这里不再乘第二遍。
            // 皮肤回响同样把份额算好再送进来，不再乘爆炸分担。
            bool arrowPriced = from == HitSource.Arrow && flat >= 0f;
            bool echo = from == HitSource.Echo && flat >= 0f;
            float dmg;
            if (arrowPriced || echo)
            {
                dmg = flat;
                if (m.Shatter && e.Frozen) dmg *= 1.4f;
            }
            else
            {
                // 2 基础弹伤 × 道族衰减
                dmg = flat >= 0f ? flat : m.BaseDamage * m.Decay;
                if (from == HitSource.Cleave) dmg *= m.CleaveDecay;
                else if (from == HitSource.Area) dmg *= m.ExplodeShare;
                else if (from == HitSource.Splash) dmg *= SealCatalog.SplashShare;
                // 3 加算池先全部求和，4 乘算池最后连乘。
                // 加算默认不吃乘算 —— 否则「镇金」那条招牌就没意义了。
                if (m.GoldRidesMul) dmg = (dmg + m.AddDamage) * m.MulDamage;
                else dmg = dmg * m.MulDamage + m.AddDamage;
                // 霰雷：打在已冻结的目标上算碎冰
                if (m.Shatter && e.Frozen) dmg *= 1.4f;
                // 4.2 局外成长的终乘。排在盘面加算之后，炮台伤害线才真的在放大整发伤害。
                dmg *= m.FinalMul * StudyMul(m);
            }
            // 4.3 暴击词条（太初书祖终阶破星印赐必暴期间 100% 暴击）
            bool crit = OriginCritTime > 0f || (_critChance > 0f && UnityEngine.Random.value < _critChance);
            if (crit) dmg *= ForgeCatalog.CritMul;
            // 4.35 魔尊半血渊墨护壁、第三幕与第四幕新兵/首领减伤结算
            dmg *= ResolveAbyssVortex(e, m, from);
            dmg *= ResolveAct3Defense(e, m, from);
            dmg *= ResolveAct4Defense(e, m, from);
            // 4.4 破：易伤放大整发，排在甲前面，甲照样按固定值削。
            if (e.VulnTime > 0f) dmg *= 1f + e.Vuln;
            // 4.41 烈度印章：冻 / 晕期间、被推拉之后的那一小段，额外受伤。
            if (e.HardAmp > 0f && e.Held) dmg *= 1f + e.HardAmp;
            if (e.MarkTime > 0f) dmg *= 1f + e.MarkAmp;

            // 4.5 甲：每发固定减伤，放在乘算之后、斩杀之前。
            // 放这里有两个原因：一是减伤要吃满所有增伤，不然重击流被削两次；
            // 二是斩杀靠 Max 抬伤害，排在甲后面才不会被甲削掉。
            // 崩山：带重的弹打在已破防的目标上无视甲。
            bool crumble = m.Crumble && e.VulnTime > 0f;
            if (e.Armor > 0f && dmg > 0f && !crumble) dmg = Mathf.Max(1f, dmg - e.Armor);
            if (crumble && e.Armor > 0f && !echo)
            {
                PairPop(PairFx.Crumble, e.Pos, e.Radius);
                ShowFloat(e.Pos + Vector2.up * 0.42f, "崩", InkTheme.Break, 1.25f);
            }
            else if (GmLook && GmLookKind == 2 && m.Crumble && from == HitSource.Direct && !echo)
                PairPop(PairFx.Crumble, e.Pos, Mathf.Max(0.45f, e.Radius));

            // 4.6 魔气护体：无尽按侵染进度减伤，满了是 12%；魔化的怪再加自己那份。排在斩杀前面，
            // 斩和秒杀仍把伤害抬回去，不会被这层削掉。
            if (dmg > 0f)
            {
                float ward = Mathf.Min(WardCap, WardPercent * 0.01f + e.Ward);
                if (ward > 0f) dmg = Mathf.Max(1f, dmg * (1f - ward));
            }

            // 4.7 千钧：按目标当前生命追加一截，头目减半。排在甲和护体之后，不被削。
            if (m.Crush > 0f && from == HitSource.Direct && e.Hp > 0f)
            {
                dmg += e.Hp * m.Crush * (e.IsBoss ? 0.5f : 1f);
                ShowFloat(e.Pos + Vector2.up * 0.32f, "钧", InkTheme.Word, 1.3f);
            }
            // 4.75 天罚：主目标吃巨剑倍率放大并按已损生命追加雷罚斩杀（头目受上限约束），同走统一结算管线。
            if (m.HeavenMul > 0f && from == HitSource.Direct && e.Hp > 0f)
            {
                dmg *= m.HeavenMul;
                float missing = Mathf.Max(0f, e.MaxHp - e.Hp);
                float execBonus = e.IsBoss
                    ? Mathf.Min(e.MaxHp * m.HeavenBossCap, missing * m.HeavenMissing)
                    : missing * m.HeavenMissing;
                if ( WardPercent > 0 || e.Ward > 0f )
                {
                    float ward = Mathf.Min(WardCap, WardPercent * 0.01f + e.Ward);
                    if (ward > 0f) execBonus *= 1f - ward;
                }
                dmg += execBonus;
            }

            // 1 斩杀优先级最高：只会把伤害抬上去，不会被别的字压低
            if (execute)
            {
                if (e.IsBoss) dmg = Mathf.Max(dmg, e.MaxHp * m.ExecuteBoss);
                else if (e.Hp <= e.MaxHp * m.ExecuteHp) dmg = Mathf.Max(dmg, e.Hp);
                if (m.ThunderCut && (e.IsBoss || dmg >= e.Hp)) ThunderCutStrike(e);
                else ShowFloat(e.Pos + Vector2.up * 0.32f, e.IsBoss ? "创" : "斩", InkTheme.Heart, 1.35f);
            }
            else if (GmLook && GmLookKind == 2 && m.ThunderCut && from == HitSource.Direct && dmg >= e.Hp)
                ThunderCutStrike(e);
            bool heavy = m.Has(CardId.Heavy);
            if (!echo && m.Shatter && e.Frozen)
            {
                PairPop(PairFx.Shatter, e.Pos, e.Radius);
                ShowFloat(e.Pos + Vector2.up * 0.4f, "碎", InkTheme.Ice, 1.2f);
                AudioBus.HitIce();
            }
            if (from == HitSource.Direct && m.GoldRidesMul && heavy && m.AddDamage > 0f)
                PairPop(PairFx.WardGold, e.Pos, e.Radius);

            // 5 木：按真正吃进去的量记吸血池。回响不再吸一次，免得一发弹吸两口。
            if (m.Leech > 0f && !echo) PourLeech(Mathf.Min(dmg, e.Hp) * m.Leech, m.LeechCap);

            // 6 扣血
            float prevHp = e.Hp;
            e.Hp -= dmg;
            NoteDarumaHit(e, prevHp);
            ApplyScrollKeeperShare(e, dmg, from);
            e.HitFlash = heavy || execute ? 0.2f : 0.16f;

            // 7 状族、8 位族。回响只补伤害，不把灼烧和击退再铺一圈。
            if (!echo)
            {
                ApplyStatusSet(e, m);
                ApplyPush(e, m);
            }
            PropagateChainDamage(e, Mathf.Min(dmg, Mathf.Max(0f, prevHp)), from, m);
            if (execute && m.MirrorExecute && (e.IsBoss || e.Hp <= 0f))
                OnMirrorExecuteScore(m, e);

            if (from == HitSource.Arrow)
            {
                var hit = BuildBurst(e.Pos, m, false);
                hit.Kind = HitFx.Arrow;
                hit.Tint = InkTheme.GoldHi;
                hit.Scale = 1.75f;
                Bursts.Add(hit);
                e.HitFlash = 0.28f;
                Recoil(e, Vector2.down, 0.38f);
                AudioBus.Hit();
                AddShake(0.1f);
            }
            else
            {
                // 秒杀 / 连斩 / 击退的命中整套换成光效，和单字炮弹的墨溅分开。
                if (WordGlow(e, m, from, execute))
                {
                    WordHits.Add(new WordHit
                    {
                        Word = m.Word,
                        Target = e,
                        From = m.Word == WordId.Cleave ? _cleaveFrom : src != null ? src.Pos : e.Pos,
                        Step = m.Word == WordId.Cleave ? _cleaveStep : 0
                    });
                    if (m.Word == WordId.Cleave)
                    {
                        _cleaveFrom = e.Pos;
                        _cleaveStep++;
                    }
                }
                else if (!echo && m.FireWheel)
                    PairPop(PairFx.FireWheel, e.Pos, 1.2f);
                else if (!echo && m.Pin)
                    PairPop(PairFx.Needle, e.Pos, 1.2f);
                else if (!echo) Bursts.Add(BuildBurst(e.Pos, m, execute));
                if (!echo)
                {
                    PlayHit(m, execute);
                    PulseHitStop(HitStopOf(m, execute));
                }
            }
            // 挨打往炮弹来的方向顿一下。本体命中才推，域伤害不推 ——
            // 一圈爆炸把周围的怪全推歪，看着像是被吹散而不是被炸到。
            if (from == HitSource.Direct && src != null)
                Recoil(e, src.Vel, heavy || execute ? 0.34f : 0.24f);
            // 普通命中不震屏。每秒六到二十下都震，屏幕就一直在抖，
            // 真正该有分量的那几下反而分不出来了。
            AddShake(execute ? 0.34f : heavy ? 0.18f : 0f);
            Color ink = m.Color.r + m.Color.g + m.Color.b < 0.12f ? InkTheme.Ink : m.Color;
            if (from == HitSource.Arrow)
                ShowDamage(e, dmg, InkTheme.CoinFace, 1.5f, false, 77);
            else
                ShowDamage(e, dmg, execute || crit ? InkTheme.Heart : ink, heavy || crit ? 1.42f : 1f, heavy || execute || crit);
            if (e.Hp <= 0f)
            {
                if (execute && e.Doom <= 0f)
                {
                    e.Doom = DoomTime;
                    e.DoomBy = m;
                }
                else Kill(e, m);
            }
        }

        // 光刀插进去到爆开的这一段。比这长，成片秒杀时场面会拖。
        const float DoomTime = 0.32f;

        static bool WordGlow(EnemyActor e, ShotMods m, HitSource from, bool execute)
        {
            switch (m.Word)
            {
                case WordId.InstantKill: return execute;
                case WordId.Cleave: return from == HitSource.Direct || from == HitSource.Cleave;
                case WordId.Knockback: return m.PushColumn > 0f && !e.NoKnock;
                default: return false;
            }
        }

        void ApplyStatusSet(EnemyActor e, ShotMods m)
        {
            var list = m.Status;
            for (int i = 0; i < list.Count; i++)
            {
                StatusHit s = list[i];
                ApplyStatus(e, s, m);
                if (m.Conduct && s.Kind == StatusKind.Stun) ConductRing(e.Pos, Mathf.Max(s.Radius, 0.9f));
                if (s.Radius > 0f && s.Kind != StatusKind.Chain) SpreadStatus(e, s, m);
            }
        }

        readonly List<EnemyActor> _spread = new List<EnemyActor>();

        // 水是范围内全体，雷是主目标外再连带 Chain 个，从最近的挑起。
        // 被波及的怪各自冒一下小特效，雷还要从主目标拉一道电弧过去，看得出是传过去的。
        void SpreadStatus(EnemyActor hit, StatusHit s, ShotMods m)
        {
            _spread.Clear();
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Hidden || e.Id == hit.Id) continue;
                float reach = s.Radius + e.Radius;
                if ((e.Pos - hit.Pos).sqrMagnitude > reach * reach) continue;
                _spread.Add(e);
            }
            if (_spread.Count == 0) return;
            Vector2 from = hit.Pos;
            _spread.Sort((a, b) => (a.Pos - from).sqrMagnitude.CompareTo((b.Pos - from).sqrMagnitude));
            int cap = s.Chain > 0 ? Mathf.Min(s.Chain, _spread.Count) : _spread.Count;
            bool chain = s.Chain > 0;
            for (int i = 0; i < cap; i++)
            {
                EnemyActor e = _spread[i];
                ApplyStatus(e, s, m);
                if (chain) Arcs.Add(new ArcFx { A = hit.Pos, B = e.Pos, Tint = InkTheme.Thunder });
                Bursts.Add(new FxBurst
                {
                    Pos = e.Pos,
                    Kind = chain ? HitFx.Thunder : HitFx.Water,
                    Event = s.Kind == StatusKind.Stun ? HitEvent.Stun : HitEvent.None,
                    Tint = chain ? InkTheme.ThunderHi : InkTheme.WaterHi,
                    Scale = 0.8f
                });
            }
            if (chain) AudioBus.Zap();
        }

        void ApplyStatus(EnemyActor e, StatusHit s, ShotMods m)
        {
            StatusKind kind = s.Kind;
            float time = s.Time;
            if (GlyphTable.IsHard(kind))
            {
                ApplyHard(e, kind, time, s.Power, s.Amp);
                if (kind == StatusKind.Confuse && e.Confused)
                    e.ConfuseBite = GlyphTable.ConfuseBite(m.Star(CardId.Confuse)) * (1f + SealFierce(CardId.Confuse));
                // 焦雷：这一下的账记在敌人身上，晕结束时再结
                if (kind == StatusKind.Stun && m.Shock > 0f)
                    e.Shock = Mathf.Max(e.Shock, m.Shock);
                return;
            }
            switch (kind)
            {
                case StatusKind.Burn:
                    // 熔金：灼烧改成按目标最大生命计，对高血量目标才有意义
                    float dps = m.BurnByMaxHp ? Mathf.Max(s.Power, e.MaxHp * 0.01f) : s.Power;
                    e.BurnDps = Mathf.Max(e.BurnDps, dps);
                    e.BurnTime = Mathf.Max(e.BurnTime, time);
                    if (m.BurnLook != BurnLooks.Plain) e.BurnLook = m.BurnLook;
                    break;
                case StatusKind.Poison:
                    // 毒是唯一可叠层的，层数吃字的上限
                    e.PoisonStacks = Mathf.Min(Mathf.Max(1, s.Stacks), e.PoisonStacks + 1);
                    e.PoisonDps = Mathf.Max(e.PoisonDps, s.Power);
                    e.PoisonTime = Mathf.Max(e.PoisonTime, time);
                    e.PoisonLeech = Mathf.Max(e.PoisonLeech, m.PoisonLeech);
                    break;
                case StatusKind.Slow:
                    e.Slow = Mathf.Min(e.Slow, s.Power);
                    e.SlowTime = Mathf.Max(e.SlowTime, time);
                    BreakTideSubmerge(e);
                    break;
                case StatusKind.Chain:
                    ApplyChainStatus(e, s, m);
                    break;
                case StatusKind.Seal:
                {
                    // 头目减半。不占冻 / 晕 / 惑的硬控位，甲和免击退也不动。
                    float sealedFor = time * (e.IsBoss ? 0.5f : 1f);
                    if (sealedFor <= 0f) break;
                    if (e.SkillSeal <= 0f)
                    {
                        if (m.Has(CardId.Confuse) && m.Has(CardId.Seal))
                            PairPop(PairFx.Soul, e.Pos, 0.85f);
                        else
                        {
                            ShowFloat(e.Pos + Vector2.up * 0.2f, "封", InkTheme.SealHi, 1.15f);
                            PairPop(PairFx.Seal, e.Pos, e.Radius + 0.15f);
                        }
                    }
                    e.SkillSeal = Mathf.Max(e.SkillSeal, sealedFor);
                    if (e.Hidden) Reveal(e);
                    break;
                }
                case StatusKind.Break:
                    if (e.VulnTime <= 0f) ShowFloat(e.Pos + Vector2.left * 0.14f, "破", InkTheme.Break, 0.95f);
                    e.Vuln = e.VulnTime > 0f ? Mathf.Max(e.Vuln, s.Power) : s.Power;
                    e.VulnTime = Mathf.Max(e.VulnTime, time);
                    if (m.ChainBreak || e.ChainTime > 0f) PropagateChainBreak(e, e.Vuln, e.VulnTime);
                    break;
            }
        }

        // 硬控同时只生效一个：冻 > 晕 > 惑，输的那个降级成等时长的缓。
        void ApplyHard(EnemyActor e, StatusKind kind, float time, float power, float amp = 0f)
        {
            if (time <= 0f) return;
            BreakTideSubmerge(e);
            // 头目不吃惑，按比例掉输出代替
            if (kind == StatusKind.Confuse && e.IsBoss)
            {
                e.Slow = Mathf.Min(e.Slow, 1f - power);
                e.SlowTime = Mathf.Max(e.SlowTime, time);
                return;
            }
            // 免定身的照惑那套降级成缓，不要直接吞掉 —— 完全没反应玩家会以为控没生效，
            // 降级成缓至少能看到它变慢了，配合飘出来的「稳」字才知道是这只免控。
            if (e.StunImmune && (kind == StatusKind.Stun || kind == StatusKind.Freeze))
            {
                e.Slow = Mathf.Min(e.Slow, 0.6f);
                e.SlowTime = Mathf.Max(e.SlowTime, time);
                ShowFloat(e.Pos + Vector2.right * 0.12f, "稳", InkTheme.GraphiteHi, 0.95f);
                return;
            }
            if (kind == StatusKind.Stun && e.StunGuard > 0f) return;
            int rank = GlyphTable.HardRank(kind);
            int cur = e.HardTime > 0f ? GlyphTable.HardRank(e.Hard) : 0;
            if (rank < cur)
            {
                e.Slow = Mathf.Min(e.Slow, 0.5f);
                e.SlowTime = Mathf.Max(e.SlowTime, time);
                return;
            }
            if (rank == cur && e.Hard == kind)
            {
                e.HardTime = Mathf.Max(e.HardTime, time);
                e.HardAmp = Mathf.Max(e.HardAmp, amp);
                return;
            }
            e.Hard = kind;
            e.HardTime = Mathf.Max(e.HardTime, time);
            e.HardAmp = amp;
            if (kind == StatusKind.Stun) e.StunGuard = time + 0.35f;
            ShowFloat(e.Pos + Vector2.right * 0.12f, HardWord(kind), InkTheme.Ink, 0.95f);
        }

        static string HardWord(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Freeze: return "冻";
                case StatusKind.Stun: return "晕";
                default: return "惑";
            }
        }

        // 纵横两轴都执行；同轴取最大在收集阶段就做过了。
        void ApplyPush(EnemyActor e, ShotMods m)
        {
            // 免击退的要飘个字。一声不响地不动，玩家只会觉得「退」这个字坏了。
            if (e.NoKnock)
            {
                if (m.PushColumn > 0f || m.PushLateral > 0)
                    ShowFloat(e.Pos, "稳", InkTheme.GraphiteHi, 0.9f);
                return;
            }
            Vector2 was = e.Pos;
            if (m.PushColumn > 0f)
            {
                BreakTideSubmerge(e);
                // 定海针还要钉住，上推减半，避免又推又钉互相抵消。
                float push = m.Pin ? m.PushColumn * 0.5f : m.PushColumn;
                float top = GameConstants.SpawnY - 0.35f;
                // 击退这一词是冲击波一路顶回去，不是瞬移；土的落地硬直还按原样一下到位。
                if (m.Word == WordId.Knockback)
                    e.KnockLeft = Mathf.Max(e.KnockLeft, Mathf.Min(top, e.Pos.y + push) - e.Pos.y);
                else
                    e.Pos.y = Mathf.Min(top, e.Pos.y + push);
                if (m.PushHold > 0f) e.HoldTime = Mathf.Max(e.HoldTime, m.PushHold);
                MarkHurt(e, m.MarkPush);
                ShowFloat(e.Pos, "退", InkTheme.GraphiteHi, 0.9f);
                if (m.RamEarth)
                {
                    float land = Mathf.Min(top, was.y + push);
                    PairPop(PairFx.RamEarth, was, new Vector2(was.x, land), e.Radius);
                    AddShake(0.12f);
                }
            }
            if (m.PushLateral > 0)
            {
                int col = FieldLayout.ColumnAtX(e.Pos.x);
                int far = m.PushLateral + (m.LateralExtra > 0f && UnityEngine.Random.value < m.LateralExtra ? 1 : 0);
                int step = UnityEngine.Random.Range(1, far + 1);
                MarkHurt(e, m.MarkWind);
                if (UnityEngine.Random.value < 0.5f) step = -step;
                int to = Mathf.Clamp(col + step, 0, GameConstants.Columns - 1);
                e.Pos.x = FieldLayout.ColumnX(to);
                if (m.ColdWind) PairPop(PairFx.ColdWind, was, e.Pos, e.Radius);
                if (m.FireWheel)
                {
                    float dps = m.StatusPower(StatusKind.Burn);
                    if (dps > 0f) LightField(e.Pos, 0.62f, dps * 0.5f, m.BurnLook);
                }
                ShowFloat(e.Pos, m.FireWheel ? "轮" : m.ColdWind ? "寒" : "风",
                    m.FireWheel ? InkTheme.Fire : m.ColdWind ? InkTheme.Ice : InkTheme.Wind,
                    m.FireWheel ? 1.15f : 0.9f);
            }
        }

        // 木：攒够一点就补一格城墙，每波有上限。
        void PourLeech(float amount, float cap)
        {
            if (amount <= 0f) return;
            _leechPool += amount;
            while (_leechPool >= 1f
                   && BaseHp < MaxBaseHp
                   && (cap <= 0f || _leechGiven < cap))
            {
                _leechPool -= 1f;
                _leechGiven += 1f;
                BaseHp++;
                Push(PopKind.Heal, 0, new Vector2(0f, GameConstants.EmitterY + 0.7f), "+1", InkTheme.Wood, 1.15f, 0.9f);
            }
        }

        static Color HitTint(ShotMods m, bool execute)
        {
            if (execute) return InkTheme.Heart;
            if (m.ExplodeR > 0f) return InkTheme.Explode;
            if (m.Has(CardId.Fire)) return Color.white;
            if (m.Has(CardId.Ice)) return InkTheme.IceHi;
            if (m.HasStatus(StatusKind.Stun)) return InkTheme.Word;
            if (m.Color.maxColorComponent > 0.12f) return m.Color;
            return Color.white;
        }

        // 命中只播优先级最高的那一层，其余元素靠墨溅上的色点表示。
        static readonly CardId[] HitOrder =
        {
            CardId.Explode, CardId.Heavy, CardId.Thunder, CardId.Stun, CardId.Fire,
            CardId.Ice, CardId.Water, CardId.Poison, CardId.Earth, CardId.Wind,
            CardId.Gold, CardId.Wood, CardId.Confuse, CardId.Break, CardId.Gather, CardId.Chain
        };

        static FxBurst BuildBurst(Vector2 pos, ShotMods m, bool execute)
        {
            var fx = new FxBurst
            {
                Pos = pos,
                Kind = HitKindOf(m, execute),
                Event = HitEventOf(m, execute),
                Tint = HitTint(m, execute),
                Scale = HitScale(m, execute)
            };
            // 没抢到元素层的字，各留一个自己颜色的小点，最多两个。
            int shown = 0;
            for (int i = 0; i < HitOrder.Length && fx.Dots < 2; i++)
            {
                CardId id = HitOrder[i];
                if (m.Star(id) <= 0) continue;
                if (id == CardId.Explode && m.ExplodeR > 0.01f) continue;
                if (shown == 0 && GlyphTable.Get(id).Hit == fx.Kind) { shown = 1; continue; }
                Color c = CardCatalog.Accent(id);
                if (fx.Dots == 0) fx.Dot0 = c;
                else fx.Dot1 = c;
                fx.Dots++;
            }
            if (!execute && GlowShot.HitOf(m, HitWinner(m), out GlowShot.Look look, out bool overlay))
            {
                fx.GlowArt = look.Key + "_burst";
                fx.GlowShards = look.Key + "_shards";
                fx.GlowHalo = look.Halo;
                fx.GlowOverlay = overlay;
            }
            return fx;
        }

        // 赢下命中层的那个字。词组 / 火冰这类专属命中也算被别人赢走。
        static CardId HitWinner(ShotMods m)
        {
            if (m.Word == WordId.Cleave || m.WordLook == WordId.Cleave || m.PushColumn > 0f
                || m.WordLook == WordId.Knockback || m.WordLook == WordId.ArrowRain)
                return CardId.Split;
            if (m.Has(CardId.Fire) && m.Has(CardId.Ice)) return CardId.Fire;
            for (int i = 0; i < HitOrder.Length; i++)
                if (HitOrder[i] != CardId.Explode && m.Has(HitOrder[i])) return HitOrder[i];
            return CardId.None;
        }

        static int HitEventOf(ShotMods m, bool execute)
        {
            if (execute) return HitEvent.Kill;
            if (m.HasStatus(StatusKind.Stun)) return HitEvent.Stun;
            if (m.PushColumn > 0f || m.PushLateral > 0) return HitEvent.Push;
            if (m.Pierce > 0) return HitEvent.Pierce;
            return HitEvent.None;
        }

        static int HitKindOf(ShotMods m, bool execute)
        {
            if (execute) return HitFx.Kill;
            if (m.Word == WordId.Cleave || m.WordLook == WordId.Cleave) return HitFx.Cleave;
            if (m.PushColumn > 0f || m.WordLook == WordId.Knockback) return HitFx.Knock;
            if (m.WordLook == WordId.ArrowRain) return HitFx.Arrow;
            if (m.Has(CardId.Fire) && m.Has(CardId.Ice)) return HitFx.FireIce;
            for (int i = 0; i < HitOrder.Length; i++)
                if (HitOrder[i] != CardId.Explode && m.Has(HitOrder[i])) return GlyphTable.Get(HitOrder[i]).Hit;
            return HitFx.Ink;
        }

        // 爆炸帧的烟圈半径约是画布半宽的 0.85
        public const float BlastScale = 1.18f;

        static float HitScale(ShotMods m, bool execute)
        {
            if (execute) return 1.55f;
            if (m.Has(CardId.Heavy)) return 1.42f;
            return 1.2f;
        }

        static void PlayHit(ShotMods m, bool execute)
        {
            if (execute || m.WordLook == WordId.Crush || m.Has(CardId.Explode)) AudioBus.Boom();
            else if (m.Has(CardId.Heavy) || m.Has(CardId.Earth) || m.WordLook == WordId.Knockback) AudioBus.HitHeavy();
            else if (m.Has(CardId.Thunder)) AudioBus.Zap();
            else if (m.Has(CardId.Fire)) AudioBus.HitFire();
            else if (m.Has(CardId.Ice)) AudioBus.HitIce();
            else if (m.Has(CardId.Break) || m.Has(CardId.Slash) || m.Has(CardId.Pierce)
                     || m.Has(CardId.Gold) || m.WordLook == WordId.Cleave) AudioBus.HitBlade();
            else if (m.Has(CardId.Wind) || m.Has(CardId.Gather) || m.Has(CardId.Water) || m.Has(CardId.Poison)) AudioBus.HitWind();
            else AudioBus.Hit();
        }

        static float ShotPitch(int skin)
        {
            switch (skin)
            {
                case 1: return 0.94f;
                case 2: return 1.08f;
                case 3: return 0.9f;
                case SkinCatalog.Flame: return 0.84f;
                case SkinCatalog.Lucky: return 1.16f;
                case SkinCatalog.Tide: return 1.06f;
                case SkinCatalog.Bolt: return 1.14f;
                default: return 1f;
            }
        }

        static float HitStopOf(ShotMods m, bool execute)
        {
            if (execute) return 0.15f;
            if (m.Has(CardId.Heavy)) return 0.10f;
            // 普通命中每秒好几下，整场停 0.07 读起来是卡。分量交给怪身上的闪白和后坐。
            return 0.025f;
        }

        void PulseHitStop(float time)
        {
            if (HitStop <= 0.02f) HitStop = time;
        }

        void Kill(EnemyActor e, ShotMods m)
        {
            e.Dead = true;
            e.Hard = StatusKind.None;
            e.HardTime = 0f;
            e.SlowTime = 0f;
            e.BurnTime = 0f;
            e.PoisonTime = 0f;
            ClearScrollPact(e);
            if (e.IsBoss) AudioBus.Boss();
            else AudioBus.Kill();
            Deaths.Add(new DeathFx { Pos = e.Pos, Type = e.Type, Radius = e.Radius, Boss = e.IsBoss });
            DropLoot(e);
            // 小兵只给一下很轻的震，成片死时取最大值不叠加，不会抖成一片。
            AddShake(e.IsBoss ? 0.42f : e.Radius > 0.3f ? 0.16f : 0.07f);
            PulseHitStop(e.IsBoss ? 0.2f : e.Radius > 0.3f ? 0.07f : 0.04f);
            if (e.IsBoss) BossKilled = true;
            if (!PreviewFill)
            {
                Kills++;
                if (m != null)
                    for (int i = 1; i < KillsWith.Length; i++)
                        if (m.Has((CardId)i)) KillsWith[i]++;
            }
            if (e.SplitCount > 0 && e.SkillSeal <= 0f) SpawnSplit(e, e.SplitCount);
            if (m != null && m.BurnPop) BurnPop(e.Pos, m);
            TryWealthBurst(e, m);
            if (CodexHit != null && !PreviewFill) CodexHit(CodexKind.Enemy, (int)e.Type);
            Chain();
            // 放在裂之后：裂出来的墨粒算同一波，先记上再减母体，这一波才不会提前判清。
            if (_waveLeft != null && e.Wave >= 0 && e.Wave < _waveLeft.Length)
            {
                _waveLeft[e.Wave]--;
                WaveDone(e.Wave);
            }
        }

        public void AddShake(float amount)
        {
            if (amount > 0f) ShakeWanted = Mathf.Max(ShakeWanted, amount);
        }

        static void Recoil(EnemyActor e, Vector2 dir, float power)
        {
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
            e.Recoil = Vector2.ClampMagnitude(e.Recoil + dir.normalized * power, 0.42f);
        }

        // 场上最多同时挂多少件掉落物。超了的直接记账 ——
        // 割草关一秒能死十几只，全都弹出来既看不清也白烧渲染。
        // 72 试过了，太多：一次清屏的技能能同时挂五六十件，全都沿同一条线飞向顶栏，
        // 堆成一坨糊住半个战场，反而看不见自己赚了什么。留一条看得清的流就够。
        const int DropCap = 40;
        const float DropRestTime = 0.26f;
        const float DropFlyTime = 0.38f;
        // 墨摊在地上待得久一些：它是死亡留下的痕迹，要够时间看清才谈得上「收走」。
        const float PuddleRestTime = 0.85f;
        // 摊开的墨团成一颗珠子要多久。这一下必须在原地做完再起飞 ——
        // 边缩边飞的话两件事叠在一起，看着只是「那摊墨忽然没了」。
        const float PuddleGatherTime = 0.3f;
        // 团起来时珠子离地多高。收拢本身就该把墨从地面提起来。
        const float PuddleLift = 0.2f;

        // 一只怪掉几枚金币、几滴墨。拆成几份是为了「一片金币叮叮当当飞过去」，
        // 一份一大枚反而没有收获感；份数跟着体型走，关底死时该铺满半个屏。
        void DropLoot(EnemyActor e)
        {
            Scatter(e, DropKind.Gold, e.Gold, Mathf.Clamp(e.Gold, 1, e.IsBoss ? 14 : 4));
            // 墨是怪自己的掉落。杂兵写 0，中段以上才出墨 —— 零头攒着，满 1 才淌一摊。
            // 墨只出一摊。它是尸体留在地上那摊，不是一把零钱 ——
            // 一只怪摊开好几摊，看着就不像同一具身体流出来的了。
            _inkCarry += e.Ink;
            int ink = Mathf.FloorToInt(_inkCarry);
            if (ink > 0)
            {
                _inkCarry -= ink;
                Scatter(e, DropKind.Ink, ink, 1);
            }
            RollChest(e);
        }

        void Scatter(EnemyActor e, DropKind kind, int total, int pieces) =>
            ScatterAt(e.Pos, e.Radius, e.IsBoss, kind, total, pieces);

        void ScatterAt(Vector2 at, float radius, bool big, DropKind kind, int total, int pieces)
        {
            if (total <= 0) return;
            pieces = Mathf.Max(1, Mathf.Min(pieces, total));
            for (int i = 0; i < pieces; i++)
            {
                int amount = total / pieces + (i < total % pieces ? 1 : 0);
                if (amount <= 0) continue;
                if (Drops.Count >= DropCap)
                {
                    Collect(kind, amount, true);
                    continue;
                }
                float side = pieces == 1 ? UnityEngine.Random.Range(-1f, 1f) : (i - (pieces - 1) * 0.5f) / pieces * 2f;
                // 墨是从尸体底下淌出来的，不会被抛到空中：一开始就贴在地上，
                // 慢慢摊开再被吸走。金币才是弹出来、滚一下、躺平。
                bool puddle = kind == DropKind.Ink;
                float ground = Mathf.Max(GameConstants.LeakY + 0.3f,
                    at.y - (puddle ? radius * 0.55f : UnityEngine.Random.Range(0.3f, 0.9f)));
                Drops.Add(new DropItem
                {
                    Id = NextActorId++,
                    Kind = kind,
                    Amount = amount,
                    Pos = puddle ? new Vector2(at.x, ground) : at,
                    Vel = puddle
                        ? Vector2.zero
                        : new Vector2(side * 1.9f + UnityEngine.Random.Range(-0.35f, 0.35f),
                            UnityEngine.Random.Range(2.4f, 3.8f)),
                    Ground = ground,
                    // 那摊墨要摊开、晃一会儿才被吸走，不然「流出来一摊」根本来不及看见。
                    Rest = (puddle ? PuddleRestTime : DropRestTime) + UnityEngine.Random.Range(0f, 0.16f),
                    Gather = puddle ? 0f : 1f,
                    Size = puddle ? Mathf.Max(0.42f, radius) * (big ? 2.9f : 2.1f) : 1f,
                    Seed = UnityEngine.Random.value * 10f
                });
            }
        }

        void TickDrops(float dt)
        {
            for (int i = Drops.Count - 1; i >= 0; i--)
            {
                DropItem d = Drops[i];
                d.Age += dt;
                if (d.Fly > 0f)
                {
                    // 越飞越快，落点那一下才有「被吸进去」的收束感。
                    d.Fly += dt / DropFlyTime;
                    Vector2 to = d.Kind == DropKind.Gold ? GoldChip : InkChip;
                    float u = Mathf.Clamp01(d.Fly);
                    float e = u * u;
                    // 起手先往侧上方甩一点再拐向药丸，直线飞过去像是在瞬移。
                    Vector2 bend = new Vector2((to.x - d.From.x) * 0.25f + Mathf.Sin(d.Seed) * 0.9f,
                        Mathf.Max(d.From.y, to.y) + 1.1f);
                    Vector2 a = Vector2.Lerp(d.From, bend, e);
                    Vector2 b = Vector2.Lerp(bend, to, e);
                    d.Pos = Vector2.Lerp(a, b, e);
                    if (u >= 1f)
                    {
                        Collect(d.Kind, d.Amount, true);
                        Drops.RemoveAt(i);
                    }
                    continue;
                }
                // 正在团起来的墨珠也离了地，但它不归重力管 ——
                // 不挡住的话下一帧就被当成没落地的金币拽回地面，收拢永远做不完。
                if (d.Gather >= 1f && d.Pos.y > d.Ground)
                {
                    d.Vel.y -= 15f * dt;
                    d.Pos += d.Vel * dt;
                    if (d.Pos.y <= d.Ground)
                    {
                        d.Pos.y = d.Ground;
                        // 弹一下再躺平。掉地上「咚」的那半下是掉落物的全部重量感。
                        if (d.Vel.y < -2.6f) d.Vel = new Vector2(d.Vel.x * 0.4f, -d.Vel.y * 0.32f);
                        else d.Vel = Vector2.zero;
                    }
                    continue;
                }
                d.Rest -= dt;
                if (d.Rest > 0f) continue;
                if (d.Gather < 1f)
                {
                    d.Gather = Mathf.Min(1f, d.Gather + dt / PuddleGatherTime);
                    // 边团边抬。位置得真的动，不能只在视图里偏移 ——
                    // 起飞点用的是 d.Pos，对不上就会在起飞那一帧闪回地面。
                    d.Pos.y = d.Ground + PuddleLift * d.Gather;
                    continue;
                }
                d.Fly = 0.0001f;
                d.From = d.Pos;
            }
        }

        void Collect(DropKind kind, int amount, bool sound = false)
        {
            if (sound) { if (kind == DropKind.Gold) AudioBus.Coin(); else AudioBus.Pickup(); }
            if (kind == DropKind.Gold)
            {
                // 单枚掉落只有一两块，按枚取整会把加成全吞掉，零头攒着凑整。
                _goldFrac += amount * (_goldGain - 1f);
                int extra = Mathf.FloorToInt(_goldFrac);
                _goldFrac -= extra;
                Gold += (amount + extra) * Mathf.Max(1, GmGoldMul);
                GoldPop = 1f;
            }
            else
            {
                Ink += amount;
                InkPop = 1f;
            }
        }

        // 一局收尾时把还在天上飞的全部记账。不结的话最后一波的收入会凭空少一截，
        // 而那一截恰好是玩家刚刚看着掉出来的。
        void FlushDrops()
        {
            for (int i = 0; i < Drops.Count; i++) Collect(Drops[i].Kind, Drops[i].Amount, false);
            Drops.Clear();
        }

        // 火 ★2 的死亡爆燃。走独立的一次性溅射，不再回到 ResolveHit，免得连锁。
        void BurnPop(Vector2 pos, ShotMods m)
        {
            float dmg = Mathf.Max(1.2f, m.StatusPower(StatusKind.Burn) * 1.4f);
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead) continue;
                if ((e.Pos - pos).sqrMagnitude > 0.25f) continue;
                e.Hp -= dmg;
                e.HitFlash = 0.14f;
                ShowDamage(e, dmg, InkTheme.Fire, 1f, false, TagBurn);
                if (e.Hp <= 0f) Kill(e, null);
            }
            Bursts.Add(new FxBurst
            {
                Pos = pos, Kind = HitFx.Fire, Tint = InkTheme.FireHi, Scale = 1.35f
            });
        }

        // 持续伤害的飘字。间隔要短于 ShowDamage 的合并窗口（0.5 秒），一整段灼烧才会滚成一个数。
        const float DotPopGap = 0.4f;
        const int TagBurn = 1;
        const int TagPoison = 2;

        void TickDotPop(EnemyActor e, float dt)
        {
            e.DotClock -= dt;
            if (e.DotClock > 0f) return;
            e.DotClock = DotPopGap;
            PopDot(e, ref e.BurnShown, BurnLooks.Number(e.BurnLook), TagBurn, 1f);
            PopDot(e, ref e.PoisonShown, InkTheme.Poison, TagPoison, 1f);
        }

        // 被烧死、毒死的那一下，零头也飘出来，不然最后那口伤害看不见。
        void FlushDot(EnemyActor e)
        {
            PopDot(e, ref e.BurnShown, BurnLooks.Number(e.BurnLook), TagBurn, 0.3f);
            PopDot(e, ref e.PoisonShown, InkTheme.Poison, TagPoison, 0.3f);
        }

        void PopDot(EnemyActor e, ref float shown, Color color, int tag, float least)
        {
            if (shown < least) return;
            int n = Mathf.Max(1, Mathf.FloorToInt(shown));
            shown = Mathf.Max(0f, shown - n);
            ShowDamage(e, n, color, 0.9f, false, tag);
        }

        // 奶光环：每秒给范围内的**其他**敌人回血。不回自己 —— 这样「先杀奶妈」
        // 才是正解，落单的奶妈也不会变成打不死的肉盾。
        void TickHealAura(EnemyActor src, float dt)
        {
            float amount = src.HealAura * dt;
            float r2 = EnemyCatalog.HealRange * EnemyCatalog.HealRange;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Id == src.Id || e.Hp >= e.MaxHp) continue;
                if ((e.Pos - src.Pos).sqrMagnitude > r2) continue;
                e.Hp = Mathf.Min(e.MaxHp, e.Hp + amount);
            }
        }

        void TickEnemies(float dt)
        {
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead) continue;
                if (e.Doom > 0f)
                {
                    e.Doom -= dt;
                    if (e.HitFlash > 0f) e.HitFlash -= dt;
                    if (e.Doom <= 0f)
                    {
                        Kill(e, e.DoomBy);
                        e.DoomBy = null;
                    }
                    continue;
                }
                if (FrostLeft > 0f)
                {
                    e.Slow = Mathf.Min(e.Slow, FrostSlow);
                    e.SlowTime = Mathf.Max(e.SlowTime, FrostLeft);
                }
                if (e.HitFlash > 0f) e.HitFlash -= dt;
                if (e.Recoil.sqrMagnitude > 0.0001f)
                    e.Recoil = Vector2.Lerp(e.Recoil, Vector2.zero, 1f - Mathf.Exp(-16f * dt));
                if (e.StunGuard > 0f) e.StunGuard -= dt;
                if (e.ColorPhase && e.Hp <= e.MaxHp * 0.5f) e.Colored = true;
                if (e.HealAura > 0f && e.SkillSeal <= 0f) TickHealAura(e, dt);
                TickAct2(e, dt);
                TickFinaleEnemy(e, dt);
                TickAct3Enemy(e, dt);
                TickAct4Enemy(e, dt);
                float vuln = e.VulnTime > 0f ? 1f + e.Vuln : 1f;
                if (e.BurnTime > 0f)
                {
                    e.BurnTime -= dt;
                    float burn = e.BurnDps * vuln * dt;
                    e.Hp -= burn;
                    e.BurnShown += burn;
                    PropagateDotChain(e, burn);
                    if (e.Hp <= 0f) { FlushDot(e); Kill(e, null); continue; }
                    if (e.BurnTime <= 0f) e.BurnLook = BurnLooks.Plain;
                }
                if (e.PoisonTime > 0f)
                {
                    e.PoisonTime -= dt;
                    float tick = e.PoisonDps * e.PoisonStacks * vuln * dt;
                    e.Hp -= tick;
                    e.PoisonShown += tick;
                    PropagateDotChain(e, tick);
                    // 蚀生：毒造成的伤害全额进吸血池
                    if (e.PoisonLeech > 0f)
                    {
                        PourLeech(tick, e.PoisonLeech);
                        if (BaseHp < MaxBaseHp) TickLeechFx(e, dt);
                    }
                    if (e.PoisonTime <= 0f) { e.PoisonStacks = 0; e.PoisonLeech = 0f; }
                    if (e.Hp <= 0f) { FlushDot(e); Kill(e, null); continue; }
                }
                TickDotPop(e, dt);
                if (e.HardTime > 0f)
                {
                    bool wasStun = e.Hard == StatusKind.Stun;
                    e.HardTime -= dt;
                    if (e.HardTime <= 0f)
                    {
                        e.Hard = StatusKind.None;
                        // 焦雷：晕一结束就补上那一下
                        if (wasStun && e.Shock > 0f)
                        {
                            e.Hp -= e.Shock;
                            e.HitFlash = 0.22f;
                            ScorchStrike(e);
                            ShowDamage(e, e.Shock, InkTheme.ThunderHi, 1.35f, true);
                            e.Shock = 0f;
                            if (e.Hp <= 0f) { Kill(e, null); continue; }
                        }
                    }
                }
                if (e.PullLeft.sqrMagnitude > 0.0001f)
                {
                    // 先快后慢平滑拉向中心，视觉特效和物理位移同步。
                    float len = e.PullLeft.magnitude;
                    float step = Mathf.Min(len, Mathf.Max(len * 14f, 2.4f) * dt);
                    Vector2 d = e.PullLeft * (step / len);
                    e.Pos += d;
                    e.Pos.y = Mathf.Clamp(e.Pos.y, GameConstants.LeakY + 0.4f, GameConstants.SpawnY - 0.35f);
                    e.PullLeft -= d;
                    if (e.PullLeft.sqrMagnitude < 0.0004f) e.PullLeft = Vector2.zero;
                }
                if (e.KnockLeft > 0f)
                {
                    // 先快后慢地顶回去，大约 0.3 秒到位，冲击波跟着它走完才散。
                    float step = Mathf.Min(e.KnockLeft, Mathf.Max(e.KnockLeft * 11f, 1.2f) * dt);
                    e.Pos.y += step;
                    e.KnockLeft -= step;
                    if (e.KnockLeft < 0.01f) e.KnockLeft = 0f;
                    continue;
                }
                // 闹钟只定住已走进战场的非免控普通怪；刚刷在顶线外的怪不卡死以免拖长单局，首领与免定身怪降级为减速。
                if (HaltAura > 0f && !e.IsBoss && !e.StunImmune && e.Pos.y < GameConstants.SpawnY - 0.65f)
                {
                    if (e.SlowTime > 0f) e.SlowTime -= dt;
                    else e.Slow = 1f;
                    continue;
                }
                if (e.Held) continue;
                if (e.HoldTime > 0f) { e.HoldTime -= dt; continue; }
                if (e.SlowTime > 0f) e.SlowTime -= dt;
                else e.Slow = 1f;
                if (e.Confused && !e.OverdueEnraged) { TickConfused(e, dt); continue; }

                float effSlow = e.IsBoss ? Mathf.Lerp(1f, e.Slow, 0.5f) : e.Slow;
                if (e.OverdueEnraged) effSlow = Mathf.Max(0.75f, effSlow);
                float speed = e.Speed * effSlow;
                if (HaltAura > 0f && (e.IsBoss || e.StunImmune)) speed *= 0.48f;
                if (e.DrumBoost > 0f) speed *= 1.28f;
                if (e.Type == EnemyId.TideWalker && e.TideSubmerge > 0f) speed *= 1.20f;
                if (e.Type == EnemyId.OriginGolem && e.GolemFrenzy) speed *= 1.45f;
                if (!e.IsBoss && AnyLeviathanWardActive()) speed *= 1.15f;
                // 狂化：半血后提速。这几只同时开了 ColorPhase，所以染红那个
                // 反馈现在就是「它加速了」的信号，不再只是装饰。
                if (e.SkillSeal <= 0f && e.RageSpeed > 1f && e.Hp <= e.MaxHp * 0.5f) speed *= e.RageSpeed;
                if (e.PreferEmpty)
                {
                    int col = FieldLayout.ColumnAtX(e.Pos.x);
                    if (!ColumnHasMod(col)) speed *= 1.28f;
                }
                float stepY = speed * dt;
                e.Pos.y -= stepY;
                if (e.Type == EnemyId.TideWalker && e.TideSubmerge <= 0f && e.TideBrokenVuln <= 0f && e.SkillSeal <= 0f)
                {
                    e.TideDist += stepY;
                    if (e.TideDist >= 2.2f)
                    {
                        e.TideDist = 0f;
                        e.TideSubmerge = 2.5f;
                        Bursts.Add(new FxBurst { Pos = e.Pos, Kind = HitFx.Water, Tint = InkTheme.TideHi, Scale = 0.85f });
                        ShowFloat(e.Pos + Vector2.up * 0.26f, "潜浪", InkTheme.TideHi, 0.90f);
                    }
                }
                if (e.Strafe)
                {
                    e.Pos.x += e.StrafeDir * 0.55f * dt;
                    float min = FieldLayout.ColumnX(0);
                    float max = FieldLayout.ColumnX(GameConstants.Columns - 1);
                    if (e.Pos.x < min || e.Pos.x > max)
                    {
                        e.StrafeDir *= -1f;
                        e.Pos.x = Mathf.Clamp(e.Pos.x, min, max);
                    }
                }
                if (e.Pos.y <= GameConstants.LeakY)
                {
                    if (HandleFrenzyLeak(e)) continue;
                    if (TryGuardBounce(e)) continue;
                    // 漏进基地只扣血，不算出死（首领突破扣 2 血，普通怪扣 1 血）。送回入口，打死才算清掉，
                    // 否则最后一只撞线的瞬间场上没人，会直接判过关。
                    int leakDmg = e.IsBoss ? 2 : 1;
                    BaseHp = Mathf.Max(0, BaseHp - leakDmg);
                    AudioBus.Leak();
                    AddShake(0.7f);
                    ShowToast("防线被突破");
                    SendBack(e);
                }
            }
            Enemies.RemoveAll(e => e.Dead);
        }

        // 惑：扑向身边最近的同类，贴上了就咬，咬一口固定掉 ConfuseBite。
        // 附近没有同类就掉头往回走。以前只会往回走，和往下走的同伴一错身就够不着了。
        const float ConfuseSeek = 2.6f;
        const float ConfuseReach = 0.3f;

        void TickConfused(EnemyActor e, float dt)
        {
            if (e.ConfuseCd > 0f) e.ConfuseCd -= dt;
            EnemyActor best = null;
            float bestD = ConfuseSeek * ConfuseSeek;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor other = Enemies[i];
                if (other.Dead || other.Id == e.Id) continue;
                float d = (other.Pos - e.Pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = other; }
            }
            float speed = e.Speed * e.Slow;
            if (best == null)
            {
                e.Pos.y = Mathf.Min(GameConstants.SpawnY - 0.35f, e.Pos.y + speed * 0.5f * dt);
                return;
            }
            Vector2 to = best.Pos - e.Pos;
            float gap = to.magnitude - e.Radius - best.Radius;
            if (gap > ConfuseReach)
            {
                Vector2 step = to.normalized * Mathf.Min(gap, speed * 1.4f * dt);
                e.Pos += step;
                e.Pos.y = Mathf.Clamp(e.Pos.y, GameConstants.LeakY + 0.4f, GameConstants.SpawnY - 0.35f);
                return;
            }
            if (e.ConfuseCd > 0f) return;
            e.ConfuseCd = GlyphTable.ConfuseBiteCd;
            float dmg = Mathf.Max(1f, e.ConfuseBite);
            best.Hp -= dmg;
            best.HitFlash = 0.14f;
            Recoil(e, to, 0.3f);
            Recoil(best, to, 0.2f);
            ShowDamage(best, dmg, InkTheme.Confuse, 1.05f, false);
            Bursts.Add(new FxBurst
            {
                Pos = Vector2.Lerp(e.Pos, best.Pos, 0.6f), Kind = HitFx.Confuse,
                Tint = InkTheme.ConfuseHi, Scale = 0.9f
            });
            AudioBus.Hit();
            if (best.Hp <= 0f) Kill(best, null);
        }

        bool ColumnHasMod(int col)
        {
            for (int r = 0; r < OpenRows; r++)
                if (Grid[col, r].HasValue) return true;
            return false;
        }

        void TickFloats(float dt)
        {
            for (int i = Floats.Count - 1; i >= 0; i--)
            {
                FloatText f = Floats[i];
                f.Life -= dt;
                // 抛出去再落回来。原来是匀速上飘，一排数字像电梯一样齐步走，
                // 看不出哪个是刚打的；给点初速和重力，新的那个自己会跳出来。
                f.Vel.y -= 5.2f * dt;
                f.Pos += f.Vel * dt;
                if (f.Punch > 0f) f.Punch = Mathf.Max(0f, f.Punch - dt * 7f);
                if (f.Life <= 0f) Floats.RemoveAt(i);
            }
        }

        // 最后一只打死之后留一拍，死亡动画先播出来，再盖通关页。
        const float ClearHold = 0.4f;
        float _clearHold;

        void CheckEnd(float dt)
        {
            if (BaseHp <= 0)
            {
                _clearHold = 0f;
                Defeat = true;
                Paused = true;
                FlushDrops();
                return;
            }
            if (Stage != null && Stage.Frenzy)
            {
                if (BattleTime >= GameConstants.FrenzySeconds)
                {
                    Victory = true;
                    Paused = true;
                    FlushDrops();
                    Chests.Clear();
                }
                return;
            }
            // 前两关是教学关，没有关底。原来这里硬要求 BossKilled，
            // 无 boss 的关会永远停在最后一波打不完。
            bool bossDone = !Stage.HasBoss || BossKilled;
            // 地上还躺着宝箱就先不收：玩家看着它掉出来，得让他打完或等它过期。
            bool clear = bossDone && AliveEnemies == 0 && WaveIndex >= Stage.Waves.Length && Chests.Count == 0;
            if (!clear)
            {
                _clearHold = 0f;
                return;
            }
            _clearHold += dt;
            if (_clearHold < ClearHold) return;
            Victory = true;
            Paused = true;
            FlushDrops();
            Chests.Clear();
        }

        // 模拟器里的每日残局：直接按全部守住结算。已经在场上的怪不再逐个打死，墨只算已经拾到的。
        public void GmClear()
        {
            if (PreviewFill || Stage == null || !Stage.Daily || Victory || Defeat) return;
            Victory = true;
            Paused = true;
            FlushDrops();
            Chests.Clear();
        }

        // 漏怪或续命时把怪送回入口。叠在同一高度会糊成一团，按编号错开一点。
        static void SendBack(EnemyActor e)
        {
            e.Pos.y = GameConstants.SpawnY - 0.4f - (e.Id % 4) * 0.28f;
            e.Recoil = Vector2.zero;
        }

        public bool TryRevive()
        {
            // 无尽和每日残局一局只续一次。主线仍是两次。结算页按这个次数决定出不出续命页，这里再挡一次。
            int cap = Stage != null && Stage.Endless ? GameConstants.EndlessRevives : GameConstants.MaxRevives;
            if (RevivesUsed >= cap || (!Defeat && BaseHp > 0)) return false;
            RevivesUsed++;
            Defeat = false;
            // 只回一半，奇数往上进。三格血回两格，四格回两格。
            // 压进格子里的杂兵清掉。裂出来的还站在线上，同一轮循环会接着清。
            // 关底不白送，还在线上的送回入口。
            BaseHp = Mathf.Max(1, (MaxBaseHp + 1) / 2);
            SweepLine();
            bool gun = AddEmitter(false);
            Paused = false;
            ShowToast(gun ? "半血续上 · 多一门炮" : "半血续上", 1.6f);
            return true;
        }

        // 已经走进格子的杂兵算站在防线上，清掉并照常掉东西。
        // 关底留着：看一次广告不该直接打过章底。
        void SweepLine()
        {
            float line = FieldLayout.GridTop;
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.IsBoss || e.Pos.y >= line) continue;
                Kill(e, null);
            }
            for (int i = 0; i < Enemies.Count; i++)
            {
                EnemyActor e = Enemies[i];
                if (e.Dead || e.Pos.y >= line) continue;
                SendBack(e);
            }
        }

        // 无尽模式的成绩：这一波已经出完、而且出的怪全打光了才算。关底拖着没死，后面清掉的照样算。
        public int WavesCleared
        {
            get
            {
                if (Victory) return Stage.Waves.Length;
                if (_waveLeft == null) return 0;
                int n = 0;
                for (int w = 0; w < _waveLeft.Length && w < WaveIndex; w++)
                    if (_waveSeen[w] && _waveLeft[w] <= 0) n++;
                return n;
            }
        }

        // 通关评星见 StarRules：剩七成血且没续命是三星，剩三成半是两星，续过命最多两星。
        public int StarsEarned => StarRules.Earn(BaseHp, MaxBaseHp, RevivesUsed);

        // 本关完成度，失败页说「已完成 xx%」用。按波次时间推进算，
        // 有关底的关把最后两成留给 boss 的血量。封顶 99%：没赢就不能说 100%。
        public float Progress
        {
            get
            {
                float total = 0f, done = 0f;
                for (int i = 0; i < Stage.Waves.Length; i++)
                {
                    float d = Mathf.Max(0.01f, Stage.Waves[i].Duration);
                    total += d;
                    if (i < WaveIndex) done += d;
                    else if (i == WaveIndex) done += Mathf.Min(WaveTime, d);
                }
                float time = total > 0f ? done / total : 0f;
                float p;
                if (Stage.HasBoss)
                {
                    float boss = BossKilled ? 1f : 0f;
                    if (!BossKilled && BossSpawned)
                        for (int i = 0; i < Enemies.Count; i++)
                            if (Enemies[i].IsBoss && Enemies[i].MaxHp > 0f)
                                boss = Mathf.Max(boss, 1f - Enemies[i].Hp / Enemies[i].MaxHp);
                    p = time * 0.8f + boss * 0.2f;
                }
                else p = time * 0.95f;
                return Mathf.Clamp(p, 0.01f, 0.99f);
            }
        }

        public enum PlaceResult { Placed, Upgraded, NeedConfirm, RejectedMaxStar, LockedRow }

        public PlaceResult PeekPlace(CardId id, int col, int row)
        {
            if (HasCrystal(col, row)) return PlaceResult.LockedRow;
            if (!IsOpen(col, row)) return PlaceResult.LockedRow;
            if (!Grid[col, row].HasValue) return PlaceResult.Placed;
            if (Grid[col, row] == id)
                return Stars[col, row] >= GameConstants.MaxStar ? PlaceResult.RejectedMaxStar : PlaceResult.Upgraded;
            if (IsStele(col, row)) return PlaceResult.RejectedMaxStar;
            return PlaceResult.NeedConfirm;
        }

        // 这一手下刚凑成的词。没有就是 None。试用要等词真的出现才算用掉。
        public WordId FormedWord;

        public PlaceResult Place(CardId id, int col, int row, bool overwrite)
        {
            FormedWord = WordId.None;
            PlaceResult peek = PeekPlace(id, col, row);
            if (peek == PlaceResult.LockedRow || peek == PlaceResult.RejectedMaxStar) return peek;
            if (peek == PlaceResult.NeedConfirm && !overwrite) return peek;
            CardId old = Grid[col, row] ?? CardId.None;
            Vector2 cell = FieldLayout.CellPos(col, row);
            if (peek == PlaceResult.Upgraded)
            {
                Stars[col, row]++;
                if (Stars[col, row] >= GameConstants.MaxStar) TopStars++;
                int eff = EffectiveStar(col, row);
                ShowToast(eff >= 4
                    ? $"灵砚极意 · {CardCatalog.Get(id).Name} 4 星！"
                    : $"{CardCatalog.Get(id).Name} {eff} 星");
                if (eff >= 4) ShowFloat(cell + Vector2.up * 0.42f, "四星·极意！", InkTheme.GoldHi, 1.16f);
            }
            else
            {
                Grid[col, row] = id;
                bool frenzyJump = Stage != null && Stage.Frenzy && !PreviewFill && UnityEngine.Random.value < 0.22f;
                Stars[col, row] = frenzyJump ? 2 : 1;
                int eff = EffectiveStar(col, row);
                if (Terrain[col, row] == CellTerrain.Inkwell)
                    ShowFloat(cell + Vector2.up * 0.38f, $"灵砚 ★{eff}", InkTheme.GoldHi, 1.05f);
                else if (frenzyJump)
                    ShowFloat(cell + Vector2.up * 0.35f, "狂潮直升 ★2", InkTheme.GoldHi, 0.98f);
            }
            WordId before = _word != null ? _word[col] : WordId.None;
            RefreshCol(col);
            // 换了字，这一格原来攒的蓄力就不算数了；同字升星接着攒。
            if (peek == PlaceResult.NeedConfirm) ClearCharge(col, old);

            var beat = Pulse(peek == PlaceResult.Upgraded ? CellBeat.Upgrade
                : peek == PlaceResult.NeedConfirm ? CellBeat.Replace : CellBeat.Drop, col, row);
            beat.Old = old;
            Pulses.Add(beat);
            if (peek != PlaceResult.Upgraded) StudyPop(cell, StudyLevelOf(id), (int)id == StudyTrialGlyph, SealCatalog.KeyOf(id));

            if (_word[col] != WordId.None && _word[col] != before)
            {
                LastReveal = CardCatalog.WordName(_word[col]);
                RevealTime = 1.6f;
                WordsLit++;
                ShowToast("成词 · " + LastReveal);
                BeatWord(col, _word[col]);
                FormedWord = _word[col];
                StudyPop(cell + Vector2.up * 0.45f, StudyLevelOf(_word[col]), (int)_word[col] == StudyTrialWord,
                    SealCatalog.KeyOf(_word[col]));
            }
            else if (before != WordId.None && _word[col] != before)
            {
                for (int r = 0; r < OpenRows; r++)
                {
                    if (r == row || !Grid[col, r].HasValue) continue;
                    CardDef def = CardCatalog.Get(Grid[col, r].Value);
                    if (def.Wake == CardWake.WordPart && def.Word == before)
                    {
                        var p = Pulse(CellBeat.Unword, col, r);
                        p.Word = before;
                        Pulses.Add(p);
                    }
                }
            }
            return peek == PlaceResult.NeedConfirm ? PlaceResult.Placed : peek;
        }

        void BeatWord(int col, WordId word)
        {
            int a = -1, b = -1;
            for (int r = 0; r < OpenRows; r++)
            {
                if (!Grid[col, r].HasValue) continue;
                CardDef def = CardCatalog.Get(Grid[col, r].Value);
                if (def.Wake != CardWake.WordPart || def.Word != word) continue;
                if (a < 0) a = r;
                else if (b < 0) b = r;
            }
            if (a < 0) return;
            var p = Pulse(CellBeat.Word, col, a);
            p.Word = word;
            p.Mate = b;
            Pulses.Add(p);
            if (b < 0) return;
            var q = Pulse(CellBeat.Word, col, b);
            q.Word = word;
            q.Mate = a;
            Pulses.Add(q);
        }

        void ClearCharge(int col, CardId old)
        {
            if (old == CardId.None || _charge == null) return;
            CardDef def = CardCatalog.Get(old);
            if (def.Wake == CardWake.Charge)
            {
                for (int r = 0; r < OpenRows; r++)
                    if (Grid[col, r] == old) return;
                _charge[col, ChargeKind(old)] = 0;
            }
            else if (def.Wake == CardWake.WordPart && _word[col] != def.Word) _charge[col, ChWord] = 0;
        }

        void RefreshCol(int col)
        {
            if (_word == null) return;
            _word[col] = WordId.None;
            _wordStar[col] = 0;
            _wordGate[col] = 0;
            _pierceStar[col] = 0;
            _explodeStar[col] = 0;
            _heavyStar[col] = 0;
            _stunStar[col] = 0;
            _shadowStar[col] = 0;
            bool sec = false, kill = false, myriad = false, arrow = false, strike = false, back = false, link = false, slash = false;
            int secS = 0, killS = 0, myriadS = 0, arrowS = 0, strikeS = 0, backS = 0, linkS = 0, slashS = 0;
            bool qian = false, jun = false, heng = false, sao = false, tian = false, fa = false;
            int qianS = 0, junS = 0, hengS = 0, saoS = 0, tianS = 0, faS = 0;
            for (int r = 0; r < OpenRows; r++)
            {
                if (!Grid[col, r].HasValue) continue;
                CardId id = Grid[col, r].Value;
                int star = EffectiveStar(col, r);
                if (id == CardId.Pierce) _pierceStar[col] = Mathf.Max(_pierceStar[col], star);
                if (id == CardId.Explode) _explodeStar[col] = Mathf.Max(_explodeStar[col], star);
                if (id == CardId.Heavy) _heavyStar[col] = Mathf.Max(_heavyStar[col], star);
                if (id == CardId.Stun) _stunStar[col] = Mathf.Max(_stunStar[col], star);
                if (id == CardId.Shadow) _shadowStar[col] = Mathf.Max(_shadowStar[col], star);
                if (id == CardId.Sec) { sec = true; secS = star; }
                if (id == CardId.Kill) { kill = true; killS = star; }
                if (id == CardId.Myriad) { myriad = true; myriadS = star; }
                if (id == CardId.Arrow) { arrow = true; arrowS = star; }
                if (id == CardId.Strike) { strike = true; strikeS = star; }
                if (id == CardId.Back) { back = true; backS = star; }
                if (id == CardId.Link) { link = true; linkS = star; }
                if (id == CardId.Slash) { slash = true; slashS = star; }
                if (id == CardId.Qian) { qian = true; qianS = star; }
                if (id == CardId.Jun) { jun = true; junS = star; }
                if (id == CardId.Heng) { heng = true; hengS = star; }
                if (id == CardId.Sao) { sao = true; saoS = star; }
                if (id == CardId.Tian) { tian = true; tianS = star; }
                if (id == CardId.Fa) { fa = true; faS = star; }
            }
            if (sec && kill) { _word[col] = WordId.InstantKill; _wordStar[col] = Mathf.Max(secS, killS); }
            else if (myriad && arrow)
            {
                _word[col] = WordId.ArrowRain;
                _wordStar[col] = Mathf.Max(myriadS, arrowS);
                _wordGate[col] = Mathf.Min(myriadS, arrowS);
            }
            else if (strike && back) { _word[col] = WordId.Knockback; _wordStar[col] = Mathf.Max(strikeS, backS); }
            else if (link && slash) { _word[col] = WordId.Cleave; _wordStar[col] = Mathf.Max(linkS, slashS); }
            else if (qian && jun) { _word[col] = WordId.Crush; _wordStar[col] = Mathf.Max(qianS, junS); }
            RefreshFinaleCol(col, heng, hengS, sao, saoS);
            RefreshAct3Col(col, tian, tianS, fa, faS);
        }

        public bool CellAsleep(int col, int row)
        {
            if (Grid == null || !Grid[col, row].HasValue) return false;
            if (DustTimer[col, row] > 0f) return true;
            CardDef def = CardCatalog.Get(Grid[col, row].Value);
            return def.Wake == CardWake.WordPart && _word[col] != def.Word;
        }

        public bool CellWordLit(int col, int row)
        {
            if (Grid == null || !Grid[col, row].HasValue) return false;
            CardDef def = CardCatalog.Get(Grid[col, row].Value);
            return def.Wake == CardWake.WordPart && _word[col] == def.Word;
        }

        public void CellCharge(int col, int row, out int now, out int need)
        {
            now = 0;
            need = 0;
            if (Grid == null || _charge == null || !Grid[col, row].HasValue) return;
            CardDef def = CardCatalog.Get(Grid[col, row].Value);
            if (def.Wake == CardWake.Charge)
            {
                need = CardCatalog.ChargeNeed(def.Id, def.Id == CardId.Heavy ? _heavyStar[col] : EffectiveStar(col, row));
                now = Mathf.Min(_charge[col, ChargeKind(def.Id)], need);
            }
            else if (def.Wake == CardWake.WordPart && _word[col] == def.Word)
            {
                need = def.Word == WordId.ArrowRain
                    ? CardCatalog.WordChargeNeed(def.Word, _wordGate[col])
                    : CardCatalog.WordChargeNeed(def.Word);
                now = _charge[col, ChWord];
            }
        }

        static int ChargeKind(CardId id)
        {
            if (id == CardId.Pierce) return ChPierce;
            if (id == CardId.Explode) return ChExplode;
            if (id == CardId.Heavy) return ChHeavy;
            if (id == CardId.Stun) return ChStun;
            if (id == CardId.Shadow) return ChShadow;
            return ChWord;
        }

        public void ShowToast(string text, float time = 1.4f)
        {
            Toast = text;
            ToastTime = time;
        }

        public void ShowFloat(Vector2 pos, string text, Color color, float scale = 1f)
        {
            Push(PopKind.Word, 0, pos, text, color, scale, 0.72f);
        }

        // 伤害数字。同一只怪在半秒内挨的所有伤害并成一个数往上滚 ——
        // 分裂弹一轮能打七八下，逐下飘出来就是一屏「1 1 1 1」，
        // 既读不出打了多少，也把真正的大数字盖住了。
        public void ShowDamage(EnemyActor e, float dmg, Color color, float scale, bool crit, int tag = 0)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(dmg));
            PopKind kind = crit ? PopKind.Crit : PopKind.Damage;
            for (int i = 0; i < Floats.Count; i++)
            {
                FloatText f = Floats[i];
                if (f.OwnerId != e.Id || f.Tag != tag) continue;
                if (f.Kind != PopKind.Damage && f.Kind != PopKind.Crit) continue;
                if (f.Life < f.MaxLife - 0.5f) continue;
                f.Value += n;
                f.Text = Mathf.RoundToInt(f.Value).ToString();
                // 按当前累计值重算，不按并入次数连乘。
                // 原先是 `旧缩放 × (1 + min(0.45, 值×0.012))`，灼烧 / 毒 / 分裂
                // 每跳并一次，十下就是 1.45^10 ≈ 40 倍，字直接铺满屏。
                f.Scale = PopScale(scale, f.Value);
                f.Punch = 1f;
                f.Life = f.MaxLife;
                f.Vel = new Vector2(f.Vel.x * 0.5f, 1.5f);
                f.Pos = Vector2.Lerp(f.Pos, e.Pos + Vector2.up * 0.3f, 0.45f);
                if (crit) { f.Kind = PopKind.Crit; f.Color = color; }
                return;
            }
            FloatText pop = Push(kind, e.Id, e.Pos + Vector2.up * 0.24f, n.ToString(), color, PopScale(scale, n), 0.78f);
            pop.Value = n;
            pop.Tag = tag;
        }

        // 数字越大字略大，对数长，大约 40 以上几乎不再长。
        // seed 是这一击自带的分量（重 1.42、斩杀走暴击那条），取和数值缩放里较大的。
        static float PopScale(float seed, float value)
        {
            float fromValue = 1f + 0.38f * Mathf.Log10(Mathf.Max(1f, value));
            return Mathf.Min(1.55f, Mathf.Max(seed, fromValue));
        }

        FloatText Push(PopKind kind, int owner, Vector2 pos, string text, Color color, float scale, float life)
        {
            var f = new FloatText
            {
                Id = NextActorId++,
                OwnerId = owner,
                Kind = kind,
                Pos = pos + new Vector2(UnityEngine.Random.Range(-0.16f, 0.16f), UnityEngine.Random.Range(0f, 0.08f)),
                Vel = new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(1.7f, 2.3f)),
                Text = text,
                Color = color,
                Scale = scale,
                Punch = 1f,
                Life = life,
                MaxLife = life
            };
            Floats.Add(f);
            return f;
        }

        public void SetRailFromWorldX(float x, bool snap)
        {
            float left = x - (EmitterCount - 1) * GameConstants.CellWidth * 0.5f;
            RailBounds(out float min, out float max);
            left = Mathf.Clamp(left, min, max);
            // 铺满之后没有整列可挪，松手就停在手指松开的位置，别吸回列心。
            float columnRoom = FieldLayout.ColumnX(Mathf.Max(0, GameConstants.Columns - RailSpan))
                - FieldLayout.ColumnX(0);
            if (snap && columnRoom > 0.01f)
            {
                int col = FieldLayout.ColumnAtX(left);
                col = Mathf.Clamp(col, 0, Mathf.Max(0, GameConstants.Columns - RailSpan));
                RailX = FieldLayout.ColumnX(col);
            }
            else RailX = left;
        }
    }
}
