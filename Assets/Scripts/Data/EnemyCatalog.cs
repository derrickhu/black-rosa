using UnityEngine;

namespace InkLine
{
    public readonly struct EnemyDef
    {
        public readonly EnemyId Id;
        public readonly float Hp;
        public readonly float Speed;
        // 掉落是怪自己的固定属性，不再由关卡发预算往下摊。这样「补墨 5 金、
        // 厚甲 6 金」是一条学得会的知识，先打谁才有得算，也才做得了图鉴。
        public readonly int Gold;
        // 墨是小数：按需要的量级，一只杂兵大约只值 0.1 墨，取整会全抹成 0。
        // 零头由 BattleWorld 攒着，满 1 才淌一摊 —— 表现上和以前一模一样。
        public readonly float Ink;
        public readonly float Radius;
        public readonly bool HasShield;
        public readonly bool Strafe;
        public readonly bool PreferEmpty;
        public readonly bool IsBoss;
        public readonly bool ColorsInPhase2;

        // 以下五条是关底用的特性。设计意图是「互相制衡的答题卡」而不是数值梯度：
        // 每条专门惩罚一种偷懒配法，逼玩家换思路。见 docs/敌人设计.md。

        // 每发固定减伤。惩罚多段小伤害（分裂弹），奖励重击。保底仍掉 1 点，
        // 不做成完全免疫 —— 否则配错字的玩家会卡死，只会以为游戏坏了。
        public readonly float Armor;
        // 血量过半后的速度倍率，1 表示不狂化。惩罚「打到半血就换目标」。
        public readonly float RageSpeed;
        // 免定身：冻和晕都不吃，降级成等时长的缓。惩罚纯控制流派。
        public readonly bool StunImmune;
        // 免击退：退和风都推不动。惩罚只堆位移的配法。
        public readonly bool NoKnock;
        // 每秒给范围内的**其他**敌人回多少血，0 表示不回。不回自己 ——
        // 这样「先杀奶妈」才是正解，单独一只落单的奶妈也不会变成打不死的肉盾。
        public readonly float HealAura;
        // 死后在原地裂出几只墨粒。惩罚无脑范围清场，奖励单点集火。
        public readonly int SplitCount;

        // 第二幕的四条。
        // 隐身：炸圈、电弧、水圈、落箭、追踪都找不到它，只有炮弹本体打中才显形。惩罚纯范围流。
        public readonly bool Stealth;
        // 每隔几秒给身边没盾的同伴各挂一层「挡一发」，0 表示不挂。惩罚慢慢磨。
        public readonly float ShieldAura;
        // 每隔几秒敲一次钟，全场都挂上一层盾，0 表示不敲。
        public readonly float Bell;
        // 半血时分出几只幻影。
        public readonly int Phantoms;

        public EnemyDef(EnemyId id, float hp, float speed, int gold, float ink, float radius,
            bool shield = false, bool strafe = false, bool preferEmpty = false,
            bool boss = false, bool colorPhase = false, float armor = 0f,
            float rageSpeed = 1f, bool stunImmune = false, bool noKnock = false,
            float healAura = 0f, int splitCount = 0, bool stealth = false,
            float shieldAura = 0f, float bell = 0f, int phantoms = 0)
        {
            Id = id;
            Hp = hp;
            Speed = speed;
            Gold = gold;
            Ink = ink;
            Radius = radius;
            HasShield = shield;
            Strafe = strafe;
            PreferEmpty = preferEmpty;
            IsBoss = boss;
            ColorsInPhase2 = colorPhase;
            Armor = armor;
            RageSpeed = rageSpeed;
            StunImmune = stunImmune;
            NoKnock = noKnock;
            HealAura = healAura;
            SplitCount = splitCount;
            Stealth = stealth;
            ShieldAura = shieldAura;
            Bell = bell;
            Phantoms = phantoms;
        }

        // 套上关卡倍率。血按 t 走，掉落按缓得多的 dropMul 走，甲也按 t 走 ——
        // 甲是固定减伤，不跟着放大的话后期伤害一上来，厚甲和铁桶那一课就没了。
        // 金币原本有掉落的保底还留 1，免得低章节四舍五入成 0。
        EnemyDef(EnemyDef s, float t, float dropMul)
        {
            Id = s.Id;
            Hp = s.Hp * t;
            Speed = s.Speed;
            Gold = Drop(s.Gold, dropMul);
            Ink = s.Ink * dropMul;
            Radius = s.Radius;
            HasShield = s.HasShield;
            Strafe = s.Strafe;
            PreferEmpty = s.PreferEmpty;
            IsBoss = s.IsBoss;
            ColorsInPhase2 = s.ColorsInPhase2;
            Armor = s.Armor * t;
            RageSpeed = s.RageSpeed;
            StunImmune = s.StunImmune;
            NoKnock = s.NoKnock;
            HealAura = s.HealAura;
            SplitCount = s.SplitCount;
            Stealth = s.Stealth;
            ShieldAura = s.ShieldAura;
            Bell = s.Bell;
            Phantoms = s.Phantoms;
        }

        public EnemyDef Scale(float t, float dropMul) => new EnemyDef(this, t, dropMul);

        static int Drop(int v, float mul) => EnemyCatalog.Drop(v, mul);
    }

    public static class EnemyCatalog
    {
        // 给按 EnemyId 索引的数组用，加怪时跟着枚举一起长。
        public const int IdCount = (int)EnemyId.BossOrigin + 1;

        public static string Name(EnemyId id)
        {
            switch (id)
            {
                case EnemyId.Walker: return "墨丁";
                case EnemyId.Runner: return "快脚";
                case EnemyId.Shield: return "盾墨";
                case EnemyId.Swarm: return "墨粒";
                case EnemyId.Strafer: return "横掠";
                case EnemyId.Chubby: return "胖墨";
                case EnemyId.Tall: return "高墨";
                case EnemyId.Ball: return "团墨";
                case EnemyId.BigHead: return "大头墨";
                case EnemyId.Belt: return "束墨";
                case EnemyId.Crawler: return "爬子";
                case EnemyId.Splitter: return "双生";
                case EnemyId.Sprinter: return "惊风";
                case EnemyId.Mender: return "补墨";
                case EnemyId.Bulwark: return "厚甲";
                case EnemyId.Elite: return "墨尊";
                case EnemyId.Warden: return "镇守";
                case EnemyId.BossDrum: return "鼓面";
                case EnemyId.BossInkbag: return "墨囊";
                case EnemyId.BossIron: return "铁桶";
                case EnemyId.BossTwin: return "双首";
                case EnemyId.BossWarden: return "牢头";
                case EnemyId.BossThunder: return "奔雷";
                case EnemyId.BossMedic: return "墨医";
                case EnemyId.BossKing: return "墨王";
                case EnemyId.Shade: return "墨影";
                case EnemyId.Monk: return "墨僧";
                case EnemyId.Phantom: return "幻影";
                case EnemyId.BossShade: return "影姬";
                case EnemyId.BossBell: return "钟魔";
                case EnemyId.Daruma: return "不倒金翁";
                case EnemyId.Drummer: return "鼓吏";
                case EnemyId.Imp: return "污墨童";
                case EnemyId.BossJudge: return "判官";
                case EnemyId.BossAbyss: return "魔尊";
                case EnemyId.RuneGuard: return "符卫";
                case EnemyId.StarStepper: return "踏星卫";
                case EnemyId.BossMirror: return "玄镜仙官";
                case EnemyId.BossStar: return "司命星君";
                case EnemyId.BossCelestial: return "昊天墨圣";
                case EnemyId.TideWalker: return "潮傀";
                case EnemyId.ScrollKeeper: return "经灵";
                case EnemyId.OriginGolem: return "太初墨偶";
                case EnemyId.BossLeviathan: return "归墟龙君";
                case EnemyId.BossLibrarian: return "万卷阁主";
                case EnemyId.BossOrigin: return "太初书祖";
                default: return "墨丁";
            }
        }

        public static string Lore(EnemyId id)
        {
            switch (id)
            {
                case EnemyId.Walker: return "最普通的一团墨。大的慢、小的快，这条最朴素的规矩从它身上摸起。";
                case EnemyId.Runner: return "专走空列。中间堆满字也挡不住它从边上溜过去。";
                case EnemyId.Shield: return "身上挡一发。第一发炮弹只会敲掉盾，打空了才知道要准备第二发。";
                case EnemyId.Swarm: return "一小撮墨粒。一只不值几个钱，成群涌上来才难缠。";
                case EnemyId.Strafer: return "边走边横移。瞄着一列打会打空，得跟着它换列。";
                case EnemyId.Chubby: return "矮胖、血厚、步慢。好打、也好挡路。";
                case EnemyId.Tall: return "瘦高、步子大。和胖墨比，同样是纯墨，一个肉一个快。";
                case EnemyId.Ball: return "圆球。最快也最脆，一发就能拍扁。";
                case EnemyId.BigHead: return "头大身小。个头大，炮弹好命中。";
                case EnemyId.Belt: return "第一个带颜色的兵。走空列，但比快脚慢、比快脚肉。";
                case EnemyId.Crawler: return "走得慢，推不动。只堆位移的配法在它身上没用。";
                case EnemyId.Splitter: return "死后裂成两只墨粒。无脑范围清场会把自己淹没。";
                case EnemyId.Sprinter: return "半血之后突然加速。打到一半就换目标，它会从你眼皮底下冲过去。";
                case EnemyId.Mender: return "给周围的同伴回血，不奶自己。先杀它，别慢慢磨。";
                case EnemyId.Bulwark: return "每发炮弹都要削掉一点。多段小伤害打它像挠痒，得用重击。";
                case EnemyId.Elite: return "横着走，半血还会狂化。火力不够就拖成消耗战。";
                case EnemyId.Warden: return "挡一发，还吃不了定身。纯控制流打到它就卡死。";
                case EnemyId.BossDrum: return "章底。挡一发、还会横移，考的是最基本的输出和跟列。";
                case EnemyId.BossInkbag: return "章底。倒下还会裂成四只墨粒，死的时候别松懈。";
                case EnemyId.BossIron: return "章底。每发减得更狠，还推不动。不带重击就只能磨。";
                case EnemyId.BossTwin: return "章底。成对进场，半血加速。火力得分给两只。";
                case EnemyId.BossWarden: return "章底。免定身，还奶周围。控制流到这里要换思路。";
                case EnemyId.BossThunder: return "章底。半血速度翻倍，专走空列。收尾慢了就漏。";
                case EnemyId.BossMedic: return "章底。群奶又挡一发。先杀谁，这一课考到这里。";
                case EnemyId.BossKing: return "章底。前面七关的规矩各来一点，是第一幕墨谱的最后一页。";
                case EnemyId.Shade: return "身子是虚的。炸圈、电弧、落箭都找不着它，炮弹本体打中一下才显形。";
                case EnemyId.Monk: return "每隔几秒给身边的同伴各挂一层盾。先拆它，或者带上能连打的字。";
                case EnemyId.Phantom: return "影姬分出来的影子。和墨影一样，得用炮弹本体先打显形。";
                case EnemyId.BossShade: return "章底。打到半血分出两只幻影，三个一起往下压。范围清不掉影子。";
                case EnemyId.BossBell: return "章底。每 8 秒敲一次钟，全场都挂上一层盾。破的三星、穿和分专门拆盾。";
                case EnemyId.Daruma: return "百鬼狂潮压轴登场的黄金不倒翁。从不扣基地血，每挨痛打就往外喷落金箔与金币。";
                case EnemyId.Drummer: return "擂动战鼓催同伴疾行。封住或控住它，整列冲锋就歇了。";
                case EnemyId.Imp: return "倒下时溅一抹浮墨蒙住同列一格，连开三炮就冲刷干净；被封着打倒则溅不出墨。";
                case EnemyId.BossJudge: return "魔城章底。每隔数秒落一枚朱砂劫印，滑炮将其击碎即可反噬判官重创并爆出金币。";
                case EnemyId.BossAbyss: return "第二幕压轴魔尊。半血开启渊墨护壁削弱散弹，任一成词或秘卷大招命中即破盾大硬直、受创剧增。";
                case EnemyId.RuneGuard: return "昆仑符卫。入场自带金符盾，护盾在身时替周围同伴减免范围伤害；敲碎符盾瞬间反震周围敌群眩晕。";
                case EnemyId.StarStepper: return "星河轻骑。半血时若未被定身或封技，会踏星瞬步闪向较空的邻列并挣脱减速。";
                case EnemyId.BossMirror: return "昆仑章底。周期立起玄冰宝镜减免正面弹雨，同时在侧翼亮起破镜阵眼；滑炮或借「镜」折射击碎阵眼即破镜反噬仙官重创！";
                case EnemyId.BossStar: return "星河章底。周期召落缓降坠星，限时射碎坠星可反噬星君并爆金币；放任坠星落进盘面则会短暂冰封一格。";
                case EnemyId.BossCelestial: return "天阙终章首领。七成半与四成血量时开启昊天星劫阵并浮现三枚天劫星印，限时轰碎星印即可破劫反噬墨圣并触发全炮台狂暴连射！";
                case EnemyId.TideWalker: return "行进间周期潜浪减伤提速；吃控制、击退、聚拢或涨潮轻推立刻破浪显形并易伤。";
                case EnemyId.ScrollKeeper: return "周期以经卷契约替残血同伴分伤；用「封」断契，或用「链」反噬双倍传导。";
                case EnemyId.OriginGolem: return "满血重篆态高甲免定身；半血褪甲转为狂草态，甲散易伤却疾驰冲线。";
                case EnemyId.BossLeviathan: return "墨海章底。唤双潮汐龙珠立归墟潮甲，双珠全碎破甲并触发全盘强制涨潮。";
                case EnemyId.BossLibrarian: return "藏经章底。召双护法古卷结共命阵，击碎反噬重创并白送 ★2 字飞入盘面。";
                case EnemyId.BossOrigin: return "太初终章书祖。三阶万字归宗大阵，逐段击碎太初砚印引动全盘狂暴连射。";
                default: return "一团墨。";
            }
        }

        // 图鉴里那一行特性。只写玩家能看见、能据此换配法的。
        public static string TraitLine(EnemyDef d)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (d.IsBoss) parts.Add("关底");
            if (d.HasShield) parts.Add("挡一发");
            if (d.Strafe) parts.Add("横移");
            if (d.PreferEmpty) parts.Add("走空列");
            if (d.Armor > 0f) parts.Add("每发减 " + d.Armor.ToString(d.Armor == Mathf.Round(d.Armor) ? "0" : "0.#"));
            if (d.RageSpeed > 1.01f) parts.Add("半血加速 ×" + d.RageSpeed.ToString("0.#"));
            if (d.StunImmune) parts.Add("免定身");
            if (d.NoKnock) parts.Add("推不动");
            if (d.HealAura > 0f) parts.Add("给周围回血");
            if (d.SplitCount > 0) parts.Add("死后裂成 " + d.SplitCount + " 只");
            if (d.Stealth) parts.Add("隐身");
            if (d.ShieldAura > 0f) parts.Add("给周围加盾");
            if (d.Bell > 0f) parts.Add("每 " + d.Bell.ToString("0") + " 秒全场加盾");
            if (d.Phantoms > 0) parts.Add("半血分出 " + d.Phantoms + " 只幻影");
            if (d.Id == EnemyId.Drummer) parts.Add("擂鼓加速周围同伴");
            if (d.Id == EnemyId.Imp) parts.Add("亡语浮墨蒙一格（开火即净）");
            if (d.Id == EnemyId.BossJudge) parts.Add("落朱砂劫印（击碎反噬掉血）");
            if (d.Id == EnemyId.BossAbyss) parts.Add("半血渊墨护壁（成词或秘卷破盾硬直）");
            if (d.Id == EnemyId.RuneGuard) parts.Add("符盾护同伴（碎盾反震眩晕）");
            if (d.Id == EnemyId.StarStepper) parts.Add("半血踏星换列解减速");
            if (d.Id == EnemyId.BossMirror) parts.Add("立玄冰宝镜（击碎侧翼阵眼反噬）");
            if (d.Id == EnemyId.BossStar) parts.Add("召坠星靶标（射碎反噬爆金）");
            if (d.Id == EnemyId.BossCelestial) parts.Add("昊天星劫阵（破三星印反噬狂暴）");
            if (d.Id == EnemyId.TideWalker) parts.Add("潜浪减伤提速（控/推/聚/涨潮破浪易伤）");
            if (d.Id == EnemyId.ScrollKeeper) parts.Add("经卷护契分伤（封断契 · 链反噬双倍）");
            if (d.Id == EnemyId.OriginGolem) parts.Add("双相笔意（半血褪甲狂草冲线）");
            if (d.Id == EnemyId.BossLeviathan) parts.Add("双潮汐龙珠（全碎破甲全盘涨潮）");
            if (d.Id == EnemyId.BossLibrarian) parts.Add("护法古卷（击碎反噬白送 ★2 字）");
            if (d.Id == EnemyId.BossOrigin) parts.Add("三阶万字归宗大阵（碎砚印狂暴连射）");
            return parts.Count == 0 ? "没有特别的本事" : string.Join(" · ", parts);
        }

        // 奶光环的半径，约一格半。再大就会隔着好几列偷偷奶到，玩家看不出因果。
        public const float HealRange = 1.4f;

        // 一只写在关卡表里的兵，实际刷几只。
        //
        // 关卡表里那些 1~3 只的批量摆在 6 列的场上太稀了。这里把轻甲杂兵按倍数
        // 铺开，每只吃满表血、也掉满自己那份 —— 人多就该更难打，也该更值钱。
        //
        // 有机制的那几只（奶妈、厚甲、盾、墨尊、镇守）和全部关底都留 1。
        // 它们各自在教一条规矩，复制一份只会把那一课变成数值消耗战。
        public static int Density(EnemyId id)
        {
            switch (id)
            {
                case EnemyId.Swarm:
                    return 3;
                case EnemyId.Ball:
                case EnemyId.Walker:
                case EnemyId.Tall:
                case EnemyId.Chubby:
                case EnemyId.BigHead:
                case EnemyId.Runner:
                case EnemyId.Strafer:
                case EnemyId.Belt:
                case EnemyId.Crawler:
                case EnemyId.Sprinter:
                case EnemyId.Splitter:
                case EnemyId.Shade:
                case EnemyId.Imp:
                case EnemyId.StarStepper:
                    return 2;
                default:
                    return 1;
            }
        }

        // 掉落的章节系数。血量吃满 t（第八章 4.99 倍），掉落吃得比它缓得多，
        // 否则后期每点伤害换来的金币会一路跌到五分之一。开 0.6 次方后
        // 第八章约 2.62 倍：后期刷更值，但「厚甲 6 金」这条知识全章都成立。
        public static float DropMul(float t) => Mathf.Pow(Mathf.Max(0.1f, t), 0.6f);

        // 给掉落套倍率。本来有掉落的怪保底还留 1，免得倍率把它抹成 0。
        // 关卡定价（StageCatalog.Price）和局内发钱（BattleWorld.Make）都走这一份，
        // 各写一遍迟早会算出两个不一样的总收入。
        public static int Drop(int v, float mul) =>
            v <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(v * mul));

        // t 是关卡血量倍率，见 StageCatalog.HpOf。
        public static EnemyDef Get(EnemyId id, float t)
        {
            t = Mathf.Max(0.1f, t);
            return Base(id).Scale(t, DropMul(t));
        }

        // 图鉴口径的基础值：血、金、墨、甲都按「第一章那一只」写。
        // 关卡倍率一律由 Get 统一套，别在这张表里乘。
        public static EnemyDef Base(EnemyId id)
        {
            switch (id)
            {
                case EnemyId.Runner:
                    return new EnemyDef(id, 3.5f, 1.15f, 2, 0.1f, 0.22f, preferEmpty: true);
                case EnemyId.Shield:
                    return new EnemyDef(id, 10f, 0.42f, 4, 0.29f, 0.32f, shield: true);
                case EnemyId.Swarm:
                    return new EnemyDef(id, 3f, 0.7f, 1, 0.1f, 0.16f);
                case EnemyId.Strafer:
                    return new EnemyDef(id, 6.5f, 0.52f, 3, 0.24f, 0.24f, strafe: true);

                // 纯墨四只。一个特性都不给，只有体型、血、速的差别 —— 前六关就是
                // 要玩家先把「大的慢、小的快」这条最朴素的关系摸熟。之后每多一处
                // 颜色才有「又多了一条规矩」的意义；一开局就上带色的兵，
                // 「颜色越多越强」这条规则连对照物都没有。
                case EnemyId.Chubby:    // 胖墨 T0：矮胖，血厚步慢
                    return new EnemyDef(id, 8f, 0.40f, 2, 0.18f, 0.30f);
                case EnemyId.Tall:      // 高墨 T0：瘦高，步子大走得快
                    return new EnemyDef(id, 5f, 0.74f, 2, 0.18f, 0.24f);
                case EnemyId.Ball:      // 团墨 T0：圆球，最快也最脆
                    return new EnemyDef(id, 2.5f, 0.92f, 1, 0.1f, 0.18f);
                case EnemyId.BigHead:   // 大头墨 T0：头大身小，个头大好命中
                    return new EnemyDef(id, 6f, 0.50f, 2, 0.18f, 0.28f);

                // 束墨 T1芥黄：第一个带颜色的兵，只有一处配件、一个特性。
                // 走空列和快脚同特性，但一个快而脆、一个慢而肉，撞不到一起。
                // 它登场那关正好是第二排只开中间几格的时候 ——
                // 「中间堆满也挡不住外侧」这一课就靠它来上。
                case EnemyId.Belt:
                    return new EnemyDef(id, 12f, 0.46f, 3, 0.24f, 0.32f, preferEmpty: true);

                // 中段常规兵。每只专门惩罚一种偷懒配法，不是单纯的数值梯度。
                case EnemyId.Crawler:   // 爬子 T1黄：走得慢但推不动，惩罚只堆位移
                    return new EnemyDef(id, 7f, 0.34f, 3, 0.24f, 0.22f, noKnock: true);
                case EnemyId.Splitter:  // 双生 T2紫：死后裂成两只，惩罚无脑范围清场
                    return new EnemyDef(id, 9f, 0.55f, 3, 0.25f, 0.28f, splitCount: 2);
                case EnemyId.Sprinter:  // 惊风 T2橙：半血翻倍到 1.6，比快脚还快，惩罚打半血就换目标
                    return new EnemyDef(id, 6f, 0.80f, 4, 0.31f, 0.24f,
                        colorPhase: true, rageSpeed: 2f);
                case EnemyId.Mender:    // 补墨 T2绿：奶别人不奶自己，惩罚慢慢磨
                    return new EnemyDef(id, 8f, 0.46f, 5, 0.36f, 0.26f, healAura: 1.2f);
                case EnemyId.Bulwark:   // 厚甲 T2灰蓝：每发减 1，惩罚多段小伤害
                    return new EnemyDef(id, 22f, 0.26f, 6, 0.39f, 0.38f, armor: 1f);

                case EnemyId.Elite:     // 墨尊 T3：横移 + 半血狂化
                    return new EnemyDef(id, 28f, 0.38f, 8, 0.5f, 0.42f,
                        strafe: true, colorPhase: true);
                case EnemyId.Warden:    // 镇守 T3：挡一发 + 免定身，惩罚纯控制流
                    return new EnemyDef(id, 34f, 0.30f, 10, 0.6f, 0.44f,
                        shield: true, stunImmune: true);

                // 关底八只。colorPhase 只给真的会狂化的那几只 —— 半血染红这个
                // 反馈现在专门表示「它加速了」，不再是单纯的装饰。
                // 八只按章顺序当章底，基础血按出场顺序递增，乘上关卡倍率后
                // 章底 boss 血量逐章单调上升（check_stages.py 会核）。
                // 双首基础血特意压到别人一半 —— 它是两只，总量才对得上。
                case EnemyId.BossDrum:      // 一关 · 鼓面：挡一发 + 横移，考基础输出
                    return new EnemyDef(id, 60f, 0.22f, 14, 3.5f, 0.62f,
                        shield: true, strafe: true, boss: true);
                case EnemyId.BossInkbag:    // 二关 · 墨囊：死后裂成四只，考死时别松懈
                    return new EnemyDef(id, 85f, 0.26f, 16, 4.0f, 0.62f,
                        boss: true, splitCount: 4);
                case EnemyId.BossIron:      // 三关 · 铁桶：每发减 2 + 免击退，考重击
                    return new EnemyDef(id, 120f, 0.18f, 18, 4.5f, 0.66f,
                        boss: true, armor: 2f, noKnock: true);
                case EnemyId.BossTwin:      // 四关 · 双首：成对刷两只 + 半血加速，考火力分配
                    return new EnemyDef(id, 75f, 0.30f, 10, 2.5f, 0.58f,
                        boss: true, colorPhase: true, rageSpeed: 1.5f);
                case EnemyId.BossWarden:    // 五关 · 牢头：免定身 + 奶周围，考控制流
                    return new EnemyDef(id, 175f, 0.22f, 22, 5.5f, 0.66f,
                        boss: true, stunImmune: true, healAura: 1.8f);
                case EnemyId.BossThunder:   // 六关 · 奔雷：半血速度翻倍 + 走空列，考收尾速度
                    return new EnemyDef(id, 200f, 0.40f, 24, 6.0f, 0.56f,
                        boss: true, colorPhase: true, preferEmpty: true, rageSpeed: 2f);
                case EnemyId.BossMedic:     // 七关 · 墨医：强力群奶 + 挡一发，考先杀谁
                    return new EnemyDef(id, 215f, 0.24f, 26, 6.5f, 0.62f,
                        boss: true, shield: true, healAura: 3.5f);
                case EnemyId.BossKing:      // 八关 · 墨王：前面七关的机制各来一点
                    return new EnemyDef(id, 260f, 0.20f, 32, 8.0f, 0.72f,
                        boss: true, colorPhase: true, shield: true, armor: 1f,
                        stunImmune: true, rageSpeed: 1.5f);

                // 第二幕的兵和章底。见 docs/第二幕规划.md。
                case EnemyId.Shade:     // 墨影 T2：隐身，惩罚纯范围流
                    return new EnemyDef(id, 9f, 0.58f, 4, 0.33f, 0.25f, stealth: true);
                case EnemyId.Monk:      // 墨僧 T3：每 5 秒给身边同伴挂盾，惩罚慢慢磨
                    return new EnemyDef(id, 15f, 0.36f, 6, 0.42f, 0.30f, shieldAura: 5f);
                case EnemyId.Phantom:   // 幻影：影姬半血分出来，隐身、横移
                    return new EnemyDef(id, 45f, 0.34f, 3, 0.5f, 0.46f, strafe: true, stealth: true);
                case EnemyId.BossShade:     // 九关 · 影姬：横移 + 半血分出两只幻影，考单点和找影子
                    return new EnemyDef(id, 300f, 0.22f, 34, 8.5f, 0.66f,
                        boss: true, strafe: true, phantoms: 2);
                case EnemyId.BossBell:      // 十关 · 钟魔：每 8 秒全场加盾 + 甲 + 推不动，考拆盾
                    return new EnemyDef(id, 320f, 0.17f, 36, 9.0f, 0.74f,
                        boss: true, armor: 1f, noKnock: true, bell: 8f);
                case EnemyId.Daruma:        // 百鬼狂潮压轴金翁：慢步横晃，挨打狂喷金箔，不扣基地血
                    return new EnemyDef(id, 900f, 0.11f, 30, 8.0f, 0.68f,
                        strafe: true, stunImmune: true, noKnock: true);
                case EnemyId.Drummer:       // 十五章 · 鼓吏：每 4 秒擂鼓催动身边同伴加速
                    return new EnemyDef(id, 16f, 0.38f, 6, 0.44f, 0.31f);
                case EnemyId.Imp:           // 十六章 · 污墨童：亡语溅浮墨短蒙一格，开火三下即净
                    return new EnemyDef(id, 7.5f, 0.64f, 4, 0.32f, 0.24f);
                case EnemyId.BossJudge:     // 十五章底 · 判官：落朱砂劫印，击碎反噬掉血爆金
                    return new EnemyDef(id, 360f, 0.19f, 36, 9.2f, 0.70f,
                        boss: true, strafe: true, shield: true);
                case EnemyId.BossAbyss:     // 十六章底 · 魔尊：半血渊墨护壁，成词或秘卷破盾大硬直
                    return new EnemyDef(id, 420f, 0.17f, 38, 9.8f, 0.76f,
                        boss: true, shield: true, armor: 1f, noKnock: true);
                case EnemyId.RuneGuard:     // 十七章 · 符卫：符盾替同伴减免范围伤，破盾反震周围眩晕
                    return new EnemyDef(id, 20f, 0.35f, 7, 0.46f, 0.33f, shield: true);
                case EnemyId.StarStepper:   // 十八章 · 踏星卫：半血踏星瞬步闪向空列并解减速
                    return new EnemyDef(id, 11f, 0.68f, 5, 0.36f, 0.26f);
                case EnemyId.BossMirror:    // 十七章底 · 玄镜仙官：立玄冰镜并亮侧翼阵眼，击碎阵眼反噬硬直
                    return new EnemyDef(id, 480f, 0.18f, 40, 10.4f, 0.72f,
                        boss: true, shield: true, strafe: true);
                case EnemyId.BossStar:      // 十八章底 · 司命星君：召缓降坠星，射碎反噬爆金
                    return new EnemyDef(id, 540f, 0.17f, 42, 11.0f, 0.74f,
                        boss: true, armor: 1f, strafe: true);
                case EnemyId.BossCelestial: // 十九章底 · 昊天墨圣：两段昊天星劫阵，碎三星印反噬并赐全炮狂暴
                    return new EnemyDef(id, 640f, 0.16f, 48, 12.2f, 0.78f,
                        boss: true, shield: true, armor: 1f, noKnock: true);
                // 第四幕（二十～二十二章）：太初文境三新兵与三章节首领
                case EnemyId.TideWalker:    // 二十章 · 潮傀：周期潜浪减伤提速，控/推/聚/涨潮破浪显形易伤
                    return new EnemyDef(id, 18f, 0.42f, 7, 0.48f, 0.31f);
                case EnemyId.ScrollKeeper:  // 二十一章 · 经灵：经卷护契替残血分摊 50% 伤害，链反噬双倍传导
                    return new EnemyDef(id, 26f, 0.34f, 9, 0.54f, 0.34f, armor: 1f);
                case EnemyId.OriginGolem:   // 二十二章 · 太初墨偶：重篆态高甲免定身，半血褪甲狂草冲线
                    return new EnemyDef(id, 34f, 0.28f, 11, 0.62f, 0.39f, armor: 2f, stunImmune: true, colorPhase: true);
                case EnemyId.BossLeviathan: // 二十章底 · 归墟龙君：双潮汐龙珠 + 归墟潮甲，双碎全盘涨潮
                    return new EnemyDef(id, 740f, 0.16f, 52, 13.4f, 0.78f,
                        boss: true, shield: true, noKnock: true);
                case EnemyId.BossLibrarian: // 二十一章底 · 万卷阁主：护法古卷共命阵，击碎反噬并掉 ★2 主题字
                    return new EnemyDef(id, 850f, 0.15f, 58, 14.6f, 0.76f,
                        boss: true, armor: 1f, strafe: true);
                case EnemyId.BossOrigin:    // 二十二章底 · 太初书祖：三阶万字归宗大阵（涨潮 / 炉璇齐射 / 狂暴连射）
                    return new EnemyDef(id, 980f, 0.14f, 66, 16.0f, 0.82f,
                        boss: true, shield: true, armor: 1f, noKnock: true, stunImmune: true, colorPhase: true);

                default:
                    return new EnemyDef(EnemyId.Walker, 4.5f, 0.62f, 2, 0.18f, 0.26f);
            }
        }
    }
}
