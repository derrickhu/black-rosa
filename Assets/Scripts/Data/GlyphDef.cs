using UnityEngine;

namespace InkLine
{
    // 一个字属于哪一族，决定它落在 BattleWorld.ResolveHit 的第几步。
    public enum GlyphFamily
    {
        None,
        Hurt,       // 伤：只改数字
        Status,     // 状：产敌方可见状态
        Move,       // 位：改位置，不改血
        Ballistic,  // 道：改弹道
        Area        // 域：一次命中多出结算点
    }

    // 软状态（灼烧 / 中毒 / 缓）随便叠，同名取强；
    // 硬控（冻 / 晕 / 惑）同时只生效一个，优先级见 GlyphTable.HardRank。
    // 破（易伤）是软状态：同名取强，不占硬控位。
    // 封不是硬控，不跟冻 / 晕 / 惑抢位置。它只让对方的技能停一会儿。
    public enum StatusKind { None, Burn, Poison, Slow, Freeze, Stun, Confuse, Break, Seal, Chain }

    // 位族的位移轴：同轴取最大，异轴都执行。Center 是聚：把身边的往命中点拉。
    public enum MoveAxis { None, Column, Lateral, Center }

    // 炮弹五槽。同槽只亮优先级最高的一个形，颜色可以混；异槽全亮。
    // 招牌两两只替换「体」槽那一张，所以 12 张图就够覆盖组合。
    public enum ShotFx
    {
        None = 0,
        // 体
        FormFire, FormIce, FormWater, FormPoison, FormEarth, FormExplode,
        FormKill, FormCleave, FormKnock, FormArrow, FormPierce, FormSplit,
        FormThunder, FormWind,
        // 体 · 招牌两两
        FormFrostFire, FormScorchBolt, FormHailBolt, FormBlightFire, FormConduct,
        FormMoltenGold, FormWardGold, FormRotLife, FormRamEarth, FormColdWind,
        FormBlaze, FormThunderCut,
        // 尾
        TrailAccel, TrailTrack, TrailWind,
        // 环
        HaloStun, HaloThunder, HaloGold,
        // 绕
        OrbitWind, OrbitSplit, OrbitWood,
        // 晕光
        BloomHeavy, BloomGold,
        // 体 · 重的秤砣。后补的，接在最后不挪前面的值
        FormHeavy,
        // 第二幕：破的环、聚的绕、返的尾、千钧的体，和四对新招牌
        HaloBreak, OrbitGather, TrailRebound, FormCrush,
        FormCrumble, FormCollapse, FormWhirl, FormRiposte,
        // 第二幕后加的组合：鬼火、失魂、风火轮、穿云箭、定海针。接在最后。
        FormGhostFire, FormSoul, FormFireWheel, FormCloudArrow, FormNeedle,
        // 第十五、十六章：横扫与两套新三字诀。
        FormSweep, FormBladeStorm, FormHeavySweep,
        // 第十七～十九章：惊鸿镜、天罚、破军星陨、九霄神雷。
        FormShockMirror, FormHeavenPunish, FormStarMeteor, FormNineThunder,
        // 第二十～二十二章（第四幕）：链环与四新秘卷、三新三字诀专属炮弹形态。
        HaloChain, FormWaterMirror, FormWealthShadow, FormGuardRebound, FormChainBreak,
        FormSeaCrush, FormChainCleave, FormMirrorExecute
    }

    // 三档数值。星只放大数字，★3 才允许加新动词。
    // 每星一个数。名字还叫 Tri 是因为现在 MaxStar = 3，但内部按数组存：
    // 以后把星级上限提到四星五星，超出表长的那几星按末两项的比例等比往上续，
    // 25 个字不用逐条补表。
    public readonly struct Tri
    {
        readonly float[] _v;

        public Tri(float s1, float s2, float s3)
        {
            _v = new[] { s1, s2, s3 };
        }

        public Tri(float flat)
        {
            _v = new[] { flat };
        }

        public Tri(params float[] perStar)
        {
            _v = perStar != null && perStar.Length > 0 ? perStar : null;
        }

        public float At(int star)
        {
            if (_v == null) return 0f;
            int i = Mathf.Max(1, star) - 1;
            if (i < _v.Length) return _v[i];
            int n = _v.Length;
            float last = _v[n - 1];
            if (n < 2 || _v[n - 2] == 0f) return last;
            // 末两项的比值就是这条线自己的成长节奏，照着它往上推。
            // 夹一下上限，免得某条表末两项差得离谱时外推炸掉。
            float ratio = Mathf.Clamp(last / _v[n - 2], 1f, 4f);
            return last * Mathf.Pow(ratio, i - (n - 1));
        }

        public int IntAt(int star) => Mathf.RoundToInt(At(star));

        public bool Any
        {
            get
            {
                if (_v == null) return false;
                for (int i = 0; i < _v.Length; i++)
                    if (_v[i] != 0f) return true;
                return false;
            }
        }
    }

    public sealed class GlyphDef
    {
        public CardId Id;
        public GlyphFamily Family = GlyphFamily.None;

        // 伤族
        public Tri AddDamage;   // 加算，最先算
        public Tri MulDamage;   // 乘算，最后算
        public Tri Leech;       // 结算总伤转吸血池的比例
        public Tri LeechCap;    // 每波回城上限

        // 状族
        public StatusKind Status = StatusKind.None;
        public Tri Power;       // 灼烧 / 中毒 DPS，或减速后的移速系数
        public Tri Time;        // 状态时长；位族借用为落地硬直
        public Tri Radius;      // 0 表示单体
        public Tri Stacks;      // 可叠层数，0 表示不可叠

        // 位族
        public MoveAxis Axis = MoveAxis.None;
        public Tri Move;        // 纵向格数，或横向列数

        // 道族
        public Tri Ballistic;   // 追踪转向速度 / 加速倍率
        public Tri Count;       // 分路数 / 穿透数 / 雷连带数
        public Tri Decay;       // 每多打一个目标的伤害衰减
        public Tri Size;        // 视觉放大，不动碰撞半径
        public Tri Rebound;     // 返：折回那一程的伤害系数

        // 表现
        public ShotFx Form;
        public ShotFx Trail;
        public ShotFx Halo;
        public ShotFx Orbit;
        public ShotFx Bloom;
        public int Hit = HitFx.Ink;
    }

    public sealed class WordDef
    {
        public WordId Id;
        public int Charge;
        public Tri ExecuteHp;   // 非头目直接死的血线
        public Tri ExecuteBoss; // 头目按最大生命的比例
        public Tri Count;       // 箭数 / 连斩跳数
        public Tri Damage;      // 每箭伤害
        public Tri Decay;       // 连斩每跳衰减
        public Tri Move;        // 击退距离
        public ShotFx Form;
        public int Hit = HitFx.Ink;
    }

    public static class GlyphTable
    {
        static readonly GlyphDef[] All =
        {
            // ---- 伤族 ----
            new GlyphDef
            {
                Id = CardId.Gold, Family = GlyphFamily.Hurt,
                AddDamage = new Tri(1.5f, 2.6f, 4.5f),
                Halo = ShotFx.HaloGold, Bloom = ShotFx.BloomGold, Hit = HitFx.Gold
            },
            new GlyphDef
            {
                Id = CardId.Heavy, Family = GlyphFamily.Hurt,
                MulDamage = new Tri(1.6f, 1.9f, 2.3f),
                // Size 只拉长、加粗拖尾。重不换弹体，叠上别的字时炮弹仍是那个字的样子。
                Size = new Tri(1.15f, 1.35f, 1.6f),
                Hit = HitFx.Heavy
            },
            new GlyphDef
            {
                Id = CardId.Wood, Family = GlyphFamily.Hurt,
                Leech = new Tri(0.12f, 0.20f, 0.30f),
                LeechCap = new Tri(1f, 2f, 3f),
                Orbit = ShotFx.OrbitWood, Hit = HitFx.Wood
            },

            // ---- 状族 ----
            // 火高 DPS、短、不可叠；毒低 DPS、长、可叠层。
            new GlyphDef
            {
                Id = CardId.Fire, Family = GlyphFamily.Status, Status = StatusKind.Burn,
                Power = new Tri(1.8f, 3.15f, 5f), Time = new Tri(3f),
                Form = ShotFx.FormFire, Hit = HitFx.Fire
            },
            new GlyphDef
            {
                Id = CardId.Poison, Family = GlyphFamily.Status, Status = StatusKind.Poison,
                Power = new Tri(1.15f, 1.9f, 2.9f), Time = new Tri(6f),
                Stacks = new Tri(2f, 3f, 4f),
                Form = ShotFx.FormPoison, Hit = HitFx.Poison
            },
            // 冰单体直接冻住，水才是范围减速。冻的时间盖过一发间隔，打中就停在原地。
            new GlyphDef
            {
                Id = CardId.Ice, Family = GlyphFamily.Status, Status = StatusKind.Freeze,
                Time = new Tri(1.0f, 1.35f, 1.7f),
                Form = ShotFx.FormIce, Hit = HitFx.Ice
            },
            new GlyphDef
            {
                Id = CardId.Water, Family = GlyphFamily.Status, Status = StatusKind.Slow,
                Power = new Tri(0.85f, 0.75f, 0.62f), Time = new Tri(1.5f),
                // 一格宽 1.16。范围按到怪身边缘算，0.9 能溅到隔壁列贴得近的那只。
                Radius = new Tri(0.9f),
                Form = ShotFx.FormWater, Hit = HitFx.Water
            },
            // 雷常驻、范围、短控；晕蓄力、单体、长控。雷不额外加伤。
            new GlyphDef
            {
                Id = CardId.Thunder, Family = GlyphFamily.Status, Status = StatusKind.Stun,
                Time = new Tri(0.5f, 0.75f, 1.0f),
                // 连带要能跳到隔壁列，否则只在同一列里串，玩家根本看不到传导。
                Radius = new Tri(1.3f, 1.5f, 1.8f),
                Count = new Tri(1f, 2f, 3f),
                Form = ShotFx.FormThunder, Hit = HitFx.Thunder
            },
            new GlyphDef
            {
                Id = CardId.Stun, Family = GlyphFamily.Status, Status = StatusKind.Stun,
                // 蓄力单体，要比雷那下短晕长得能看见人停住。雷仍是 0.5 / 0.75 / 1 秒。
                Time = new Tri(2f, 2.5f, 3.2f),
                Halo = ShotFx.HaloStun, Hit = HitFx.Stun
            },
            new GlyphDef
            {
                Id = CardId.Confuse, Family = GlyphFamily.Status, Status = StatusKind.Confuse,
                Time = new Tri(3f, 4f, 5f),
                Power = new Tri(0.30f), // 对头目无效，只降这么多输出
                Hit = HitFx.Confuse
            },
            // 破：易伤，之后所有伤害（含灼烧、中毒）按这个比例放大。★3 打中直接拆掉一层盾。
            new GlyphDef
            {
                Id = CardId.Break, Family = GlyphFamily.Status, Status = StatusKind.Break,
                Power = new Tri(0.15f, 0.25f, 0.35f), Time = new Tri(3f),
                Halo = ShotFx.HaloBreak, Hit = HitFx.Heavy
            },
            // 封：光环、分裂、隐身、狂化停掉。不封甲，也不免击退。头目时长减半。
            new GlyphDef
            {
                Id = CardId.Seal, Family = GlyphFamily.Status, Status = StatusKind.Seal,
                Time = new Tri(2f, 3f, 4f),
                Hit = HitFx.Ink
            },

            // ---- 位族 ----
            new GlyphDef
            {
                Id = CardId.Earth, Family = GlyphFamily.Move, Axis = MoveAxis.Column,
                Move = new Tri(0.5f, 0.8f, 1.1f), Time = new Tri(0.4f),
                Form = ShotFx.FormEarth, Hit = HitFx.Earth
            },
            new GlyphDef
            {
                Id = CardId.Wind, Family = GlyphFamily.Move, Axis = MoveAxis.Lateral,
                Move = new Tri(1f, 2f, 2f), Time = new Tri(0f, 0f, 0.3f),
                Form = ShotFx.FormWind, Hit = HitFx.Wind
            },
            // 聚：命中点半径内的敌人往中心拉，★3 拉完定住一下。头目和推不动的不拉。
            new GlyphDef
            {
                Id = CardId.Gather, Family = GlyphFamily.Move, Axis = MoveAxis.Center,
                Radius = new Tri(0.6f, 0.8f, 1.0f), Move = new Tri(0.3f, 0.45f, 0.6f),
                Time = new Tri(0f, 0f, 0.3f),
                Orbit = ShotFx.OrbitGather, Hit = HitFx.Wind
            },

            // ---- 道族 ----
            // 分只裂弹，不换弹形。裂开之后每发还是原来那颗墨点。
            new GlyphDef
            {
                Id = CardId.Split, Family = GlyphFamily.Ballistic,
                Count = new Tri(2f, 3f, 4f), Decay = new Tri(0.68f)
            },
            new GlyphDef
            {
                Id = CardId.Track, Family = GlyphFamily.Ballistic,
                Ballistic = new Tri(2.4f, 4.2f, 6.4f),
                Trail = ShotFx.TrailTrack
            },
            new GlyphDef
            {
                Id = CardId.Accel, Family = GlyphFamily.Ballistic,
                Ballistic = new Tri(1.18f, 1.34f, 1.5f),
                Trail = ShotFx.TrailAccel
            },
            new GlyphDef
            {
                Id = CardId.Pierce, Family = GlyphFamily.Ballistic,
                Count = new Tri(1f, 2f, 3f), Decay = new Tri(0.92f),
                Form = ShotFx.FormPierce
            },
            // 返：飞到场顶（或穿透用完）折回来往下再打一遍，回程伤害按这个系数。
            new GlyphDef
            {
                Id = CardId.Rebound, Family = GlyphFamily.Ballistic,
                Rebound = new Tri(0.6f, 0.75f, 0.9f),
                Trail = ShotFx.TrailRebound
            },
            // 影：这一列每 4 发，补一发紧跟在后面的影弹。影弹只吃常驻字，不再套影。
            new GlyphDef
            {
                Id = CardId.Shadow, Family = GlyphFamily.Ballistic,
                Power = new Tri(0.4f, 0.5f, 0.6f)
            },

            // ---- 域族 ----
            new GlyphDef
            {
                Id = CardId.Explode, Family = GlyphFamily.Area,
                // ★1 炸到同列和贴边的邻列，★2 盖住左右各一列，★3 再大一圈。
                Radius = new Tri(0.85f, 1.15f, 1.45f), Decay = new Tri(0.68f),
                Form = ShotFx.FormExplode, Hit = HitFx.Explode
            },

            // ---- 词组字：数值在 WordTable，单字只管长相 ----
            new GlyphDef { Id = CardId.Sec, Form = ShotFx.FormKill, Hit = HitFx.Kill },
            new GlyphDef { Id = CardId.Kill, Form = ShotFx.FormKill, Hit = HitFx.Kill },
            new GlyphDef { Id = CardId.Myriad, Form = ShotFx.FormArrow, Hit = HitFx.Arrow },
            new GlyphDef { Id = CardId.Arrow, Form = ShotFx.FormArrow, Hit = HitFx.Arrow },
            new GlyphDef { Id = CardId.Strike, Form = ShotFx.FormKnock, Hit = HitFx.Knock },
            new GlyphDef { Id = CardId.Back, Form = ShotFx.FormKnock, Hit = HitFx.Knock },
            new GlyphDef { Id = CardId.Link, Form = ShotFx.FormCleave, Hit = HitFx.Cleave },
            new GlyphDef { Id = CardId.Slash, Form = ShotFx.FormCleave, Hit = HitFx.Cleave },
            new GlyphDef { Id = CardId.Qian, Form = ShotFx.FormCrush, Hit = HitFx.Heavy },
            new GlyphDef { Id = CardId.Jun, Form = ShotFx.FormCrush, Hit = HitFx.Heavy },
            new GlyphDef { Id = CardId.Heng, Form = ShotFx.FormSweep, Hit = HitFx.Cleave },
            new GlyphDef { Id = CardId.Sao, Form = ShotFx.FormSweep, Hit = HitFx.Cleave },

            // ---- 第十五、十六章单字：财（击杀爆元宝）、护（底线金盾） ----
            new GlyphDef
            {
                Id = CardId.Wealth, Family = GlyphFamily.Hurt,
                AddDamage = new Tri(0.8f, 1.4f, 2.2f),
                Power = new Tri(0.28f, 0.44f, 0.65f),
                Radius = new Tri(1.25f), Time = new Tri(0.5f),
                Halo = ShotFx.HaloGold, Hit = HitFx.Gold
            },
            new GlyphDef
            {
                Id = CardId.Guard, Family = GlyphFamily.Move, Axis = MoveAxis.Column,
                Move = new Tri(0.25f, 0.40f, 0.60f), Time = new Tri(0.25f),
                Count = new Tri(1f, 2f, 3f),
                Halo = ShotFx.HaloGold, Hit = HitFx.Knock
            },
            // ---- 第十七～十九章：镜（斜折射分身弹）、天罚（天+罚） ----
            new GlyphDef
            {
                Id = CardId.Mirror, Family = GlyphFamily.Ballistic,
                Power = new Tri(0.65f, 0.85f, 1.10f),
                Trail = ShotFx.TrailRebound, Hit = HitFx.Ice
            },
            new GlyphDef { Id = CardId.Tian, Form = ShotFx.FormHeavenPunish, Hit = HitFx.Thunder },
            new GlyphDef { Id = CardId.Fa, Form = ShotFx.FormHeavenPunish, Hit = HitFx.Thunder },
            // ---- 第二十一章唯一新单字：链（同命墨链传导，★1~★4 灵砚极意） ----
            new GlyphDef
            {
                Id = CardId.Chain, Family = GlyphFamily.Status, Status = StatusKind.Chain,
                Power = new Tri(0.24f, 0.32f, 0.40f, 0.48f),
                Time = new Tri(3.5f, 4.5f, 5.5f, 6.5f),
                Radius = new Tri(1.45f, 1.70f, 1.95f, 2.15f),
                Count = new Tri(1f, 2f, 3f, 4f),
                Halo = ShotFx.HaloChain, Hit = HitFx.Heavy
            }
        };

        static readonly WordDef[] Words =
        {
            new WordDef
            {
                Id = WordId.InstantKill, Charge = 4,
                ExecuteHp = new Tri(0.35f, 0.45f, 0.60f),
                ExecuteBoss = new Tri(0.12f, 0.16f, 0.20f),
                Form = ShotFx.FormKill, Hit = HitFx.Kill
            },
            new WordDef
            {
                Id = WordId.ArrowRain, Charge = 6,
                Count = new Tri(3f, 4f, 6f),
                // 这一发普通炮弹（加算、乘算、终乘都算完）的份额。
                // 满屏箭多，1 星一半，2 星四分之三，3 星一整发。
                Damage = new Tri(0.5f, 0.75f, 1f),
                Form = ShotFx.FormArrow, Hit = HitFx.Arrow
            },
            new WordDef
            {
                Id = WordId.Knockback, Charge = 3,
                Move = new Tri(0.55f, 0.85f, 1.2f),
                Form = ShotFx.FormKnock, Hit = HitFx.Knock
            },
            new WordDef
            {
                Id = WordId.Cleave, Charge = 4,
                Count = new Tri(1f, 2f, 3f),
                Decay = new Tri(0.84f),
                Form = ShotFx.FormCleave, Hit = HitFx.Cleave
            },
            // 千钧：按目标**当前**生命的比例追加一截，头目减半。只算炮弹本体那一下。
            // 越肉越疼 —— 专拆第二幕的高血关底，打残血的就不如秒杀。
            new WordDef
            {
                Id = WordId.Crush, Charge = 4,
                Damage = new Tri(0.08f, 0.12f, 0.16f),
                Form = ShotFx.FormCrush, Hit = HitFx.Heavy
            },
            // 横扫：每 3 发蓄满一次，命中时劈开跨列金黑弧月刀波，扫荡横向整排敌人。
            new WordDef
            {
                Id = WordId.Sweep, Charge = 3,
                Count = new Tri(3f, 5f, 6f),
                Damage = new Tri(0.75f, 0.95f, 1.20f),
                Form = ShotFx.FormSweep, Hit = HitFx.Cleave
            },
            // 天罚：每 4 发蓄满一次，劈落紫金天雷巨剑碎除 1 层盾、按已损生命追加斩杀，并向周身十字落雷溅射。
            new WordDef
            {
                Id = WordId.HeavenPunish, Charge = 4,
                Damage = new Tri(1.40f, 1.85f, 2.40f),
                ExecuteHp = new Tri(0.12f, 0.16f, 0.22f),
                ExecuteBoss = new Tri(0.04f, 0.055f, 0.07f),
                Decay = new Tri(0.72f),
                Form = ShotFx.FormHeavenPunish, Hit = HitFx.Thunder
            }
        };

        static readonly GlyphDef Empty = new GlyphDef { Id = CardId.None };
        static readonly WordDef NoWord = new WordDef { Id = WordId.None };

        public static GlyphDef Get(CardId id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            return Empty;
        }

        public static WordDef Word(WordId id)
        {
            for (int i = 0; i < Words.Length; i++)
                if (Words[i].Id == id) return Words[i];
            return NoWord;
        }

        // 硬控同时只生效一个，数大的赢；输的那个降级成等时长的缓。
        public static int HardRank(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Freeze: return 3;
                case StatusKind.Stun: return 2;
                case StatusKind.Confuse: return 1;
                default: return 0;
            }
        }

        public static bool IsHard(StatusKind kind) => HardRank(kind) > 0;

        // 惑：被迷住的那只每口咬同伴多少，固定值不跟谁的血量走 ——
        // 按血量比例的话杂兵咬一口才 1 点，玩家根本看不出它在打人。
        static readonly float[] ConfuseBites = { 5f, 7f, 10f };
        public const float ConfuseBiteCd = 0.6f;
        public static float ConfuseBite(int star) => ConfuseBites[Mathf.Clamp(star, 1, 3) - 1];

        public static bool BurnPop(int star) => star >= 2;
    }
}
