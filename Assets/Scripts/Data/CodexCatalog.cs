using System.Collections.Generic;
using UnityEngine;

namespace InkLine
{
    public enum CodexKind { Glyph, Word, Pair, Enemy, Trio }

    // 图鉴顶上三栏。字谱把单字和词收在一起，秘卷收招牌两两，墨谱收怪。
    public enum CodexTab { Glyph, Pair, Enemy }

    // 图鉴一格。Glyph 的 Index 是 CardId，Word 是 WordId，Pair 是 SignaturePairs.All 的下标。
    public readonly struct CodexEntry
    {
        public readonly CodexKind Kind;
        public readonly int Index;

        public CodexEntry(CodexKind kind, int index)
        {
            Kind = kind;
            Index = index;
        }
    }

    public enum CodexState { Unknown, Seen, Known }

    // 字谱 = 单字 + 词（词的两个字算一格）；秘卷 = 招牌两两；墨谱 = 怪。
    // 数值一律现读 GlyphTable / EnemyCatalog，改平衡不用回来改文案。
    public readonly struct CodexMile
    {
        public readonly int Need;
        public readonly int Ink;

        public CodexMile(int need, int ink)
        {
            Need = need;
            Ink = ink;
        }
    }

    public static class CodexCatalog
    {
        static List<CodexEntry> _base;
        static CodexEntry[] _pairs;
        static CodexEntry[] _enemies;

        // 按关卡里第一次出现的先后排，没进任何关的字垫在最后。
        public static IReadOnlyList<CodexEntry> Base
        {
            get
            {
                if (_base != null) return _base;
                _base = new List<CodexEntry>();
                var added = new HashSet<long>();
                for (int s = 0; s < GameConstants.StageCount; s++)
                {
                    StageDef st = StageCatalog.Get(s);
                    if (st.Pool != null)
                        for (int i = 0; i < st.Pool.Length; i++) AddCard(st.Pool[i], added);
                }
                for (int i = 1; i < CardCatalog.IdCount; i++) AddCard((CardId)i, added);
                return _base;
            }
        }

        public static IReadOnlyList<CodexEntry> Enemies
        {
            get
            {
                if (_enemies != null) return _enemies;
                var list = new List<CodexEntry>();
                var added = new HashSet<int>();
                for (int s = 0; s < GameConstants.StageCount; s++)
                {
                    StageDef st = StageCatalog.Get(s);
                    if (st.Waves == null) continue;
                    for (int w = 0; w < st.Waves.Length; w++)
                    {
                        SpawnSpec[] sp = st.Waves[w].Spawns;
                        for (int k = 0; k < sp.Length; k++)
                        {
                            int id = (int)sp[k].Id;
                            if (added.Add(id)) list.Add(new CodexEntry(CodexKind.Enemy, id));
                        }
                    }
                }
                for (int i = 0; i <= (int)EnemyId.BossOrigin; i++)
                {
                    if ((EnemyId)i == EnemyId.Daruma) continue;
                    if (added.Add(i)) list.Add(new CodexEntry(CodexKind.Enemy, i));
                }
                _enemies = list.ToArray();
                return _enemies;
            }
        }

        public static IReadOnlyList<CodexEntry> Of(CodexTab tab)
        {
            switch (tab)
            {
                case CodexTab.Pair: return Pairs;
                case CodexTab.Enemy: return Enemies;
                default: return Base;
            }
        }

        public static string TabName(CodexTab tab)
        {
            switch (tab)
            {
                case CodexTab.Pair: return "秘卷";
                case CodexTab.Enemy: return "墨谱";
                default: return "字谱";
            }
        }

        public static string TabHint(CodexTab tab)
        {
            switch (tab)
            {
                case CodexTab.Pair: return "两个字叠在同一发炮弹上，会化出新的形。三字凑满一列，另有一诀";
                case CodexTab.Enemy: return "打倒过的怪才会写进墨谱，见过的只露个影";
                default: return "在关卡里用过一次的字，才会显出真本事";
            }
        }

        public static string TabIcon(CodexTab tab)
        {
            switch (tab)
            {
                case CodexTab.Pair: return "Ui/codex_tab_pair";
                case CodexTab.Enemy: return "Ui/codex_tab_enemy";
                default: return "Ui/codex_tab_glyph";
            }
        }

        // 每栏三枚印：约三分之一、三分之二、收齐。字谱和墨谱条目多，收齐给得更厚。
        public static CodexMile[] Miles(CodexTab tab)
        {
            int n = Of(tab).Count;
            int a = Mathf.Max(1, (n + 2) / 3);
            int b = Mathf.Max(a + 1, (n * 2 + 2) / 3);
            int inkA = tab == CodexTab.Pair ? 100 : 80;
            int inkB = tab == CodexTab.Pair ? 200 : 160;
            int inkC = tab == CodexTab.Pair ? 320 : tab == CodexTab.Enemy ? 320 : 280;
            return new[] { new CodexMile(a, inkA), new CodexMile(b, inkB), new CodexMile(n, inkC) };
        }

        public static IReadOnlyList<CodexEntry> Pairs
        {
            get
            {
                if (_pairs != null) return _pairs;
                int pairs = SignaturePairs.All.Length;
                int trios = SignatureTrios.All.Length;
                _pairs = new CodexEntry[pairs + trios];
                for (int i = 0; i < pairs; i++) _pairs[i] = new CodexEntry(CodexKind.Pair, i);
                for (int i = 0; i < trios; i++) _pairs[pairs + i] = new CodexEntry(CodexKind.Trio, i);
                return _pairs;
            }
        }

        static void AddCard(CardId id, HashSet<long> added)
        {
            if (id == CardId.None) return;
            CardDef def = CardCatalog.Get(id);
            var e = def.Wake == CardWake.WordPart
                ? new CodexEntry(CodexKind.Word, (int)def.Word)
                : new CodexEntry(CodexKind.Glyph, (int)id);
            long key = ((long)e.Kind << 32) | (uint)e.Index;
            if (added.Add(key)) _base.Add(e);
        }

        public static CardId[] PartsOf(WordId word)
        {
            switch (word)
            {
                case WordId.InstantKill: return new[] { CardId.Sec, CardId.Kill };
                case WordId.ArrowRain: return new[] { CardId.Myriad, CardId.Arrow };
                case WordId.Knockback: return new[] { CardId.Strike, CardId.Back };
                case WordId.Cleave: return new[] { CardId.Link, CardId.Slash };
                case WordId.Crush: return new[] { CardId.Qian, CardId.Jun };
                case WordId.Sweep: return new[] { CardId.Heng, CardId.Sao };
                case WordId.HeavenPunish: return new[] { CardId.Tian, CardId.Fa };
                default: return new CardId[0];
            }
        }

        public static string Title(CodexEntry e) => Title(e.Kind, e.Index);

        public static string Title(CodexKind kind, int index)
        {
            switch (kind)
            {
                case CodexKind.Glyph: return CardCatalog.Get((CardId)index).Name;
                case CodexKind.Word: return CardCatalog.WordName((WordId)index);
                case CodexKind.Enemy: return EnemyCatalog.Name((EnemyId)index);
                case CodexKind.Trio: return SignatureTrios.All[index].Name;
                default: return SignaturePairs.All[index].Name;
            }
        }

        // ---- 状态 ----

        // 已解锁关卡的牌池里出现过，就算「见过」：只露字，不露作用。
        public static bool[] SeenCards(MetaProgress meta)
        {
            var seen = new bool[CardCatalog.IdCount];
            for (int s = 0; s < GameConstants.StageCount; s++)
            {
                if (!meta.Unlocked(s)) break;
                StageDef st = StageCatalog.Get(s);
                if (st.Pool != null)
                    for (int i = 0; i < st.Pool.Length; i++) seen[(int)st.Pool[i]] = true;
            }
            return seen;
        }

        // 已解锁关卡出场表里出现过的怪，算「见过」：只露影子和名字。
        public static bool[] SeenEnemies(MetaProgress meta)
        {
            var seen = new bool[EnemyCatalog.IdCount];
            for (int s = 0; s < GameConstants.StageCount; s++)
            {
                if (!meta.Unlocked(s)) break;
                StageDef st = StageCatalog.Get(s);
                if (st.Waves == null) continue;
                for (int w = 0; w < st.Waves.Length; w++)
                {
                    SpawnSpec[] sp = st.Waves[w].Spawns;
                    for (int k = 0; k < sp.Length; k++)
                        seen[(int)sp[k].Id] = true;
                }
            }
            return seen;
        }

        public static CodexState StateOf(MetaProgress meta, CodexEntry e, bool[] seen)
        {
            if (meta.CodexKnows(e.Kind, e.Index)) return CodexState.Known;
            if (e.Kind == CodexKind.Pair || e.Kind == CodexKind.Trio) return CodexState.Unknown;
            if (e.Kind == CodexKind.Enemy)
                return seen != null && e.Index < seen.Length && seen[e.Index]
                    ? CodexState.Seen : CodexState.Unknown;
            if (e.Kind == CodexKind.Glyph) return seen[e.Index] ? CodexState.Seen : CodexState.Unknown;
            CardId[] parts = PartsOf((WordId)e.Index);
            for (int i = 0; i < parts.Length; i++)
                if (seen[(int)parts[i]]) return CodexState.Seen;
            return CodexState.Unknown;
        }

        // 秘卷的两个字都认得了，给一句暗示，不点破是哪两个。
        public static bool PairHinted(MetaProgress meta, int pair)
        {
            SignaturePair p = SignaturePairs.All[pair];
            return meta.CodexKnows(CodexKind.Glyph, (int)p.A) && KnowsCard(meta, p.B);
        }

        // 三字诀的三个字都认得了，给一句暗示，不点破是哪三个。
        public static bool TrioHinted(MetaProgress meta, int trio)
        {
            SignatureTrio t = SignatureTrios.All[trio];
            return KnowsCard(meta, t.A) && KnowsCard(meta, t.B) && KnowsCard(meta, t.C);
        }

        static bool KnowsCard(MetaProgress meta, CardId id)
        {
            CardDef def = CardCatalog.Get(id);
            return def.Wake == CardWake.WordPart
                ? meta.CodexKnows(CodexKind.Word, (int)def.Word)
                : meta.CodexKnows(CodexKind.Glyph, (int)id);
        }

        public static int CountKnown(MetaProgress meta, IReadOnlyList<CodexEntry> list)
        {
            int n = 0;
            for (int i = 0; i < list.Count; i++)
                if (meta.CodexKnows(list[i].Kind, list[i].Index)) n++;
            return n;
        }

        // ---- 文案 ----

        // 只告诉玩家生效频率。族别、常驻、蓄力这些是内部划分，不进界面。
        public static string WakeNote(CardId id)
        {
            CardDef def = CardCatalog.Get(id);
            if (id == CardId.Heavy)
                return $"每 {CardCatalog.ChargeNeed(id, 1)} 发经过才生效一次，2 星起每 {CardCatalog.ChargeNeed(id, 2)} 发";
            return def.Wake == CardWake.Charge
                ? $"每 {def.ChargeNeed} 发经过才生效一次"
                : "炮弹每次经过都生效";
        }

        public static string WakeNote(WordId word)
        {
            if (word == WordId.ArrowRain)
                return "每 6 发蓄满一次";
            return $"每 {CardCatalog.WordChargeNeed(word)} 发经过才生效一次";
        }

        public static string Lore(CardId id)
        {
            switch (id)
            {
                case CardId.Fire: return "炮弹穿过这一格就带上火，命中让敌人灼烧。火伤高、烧得短，不叠层。";
                case CardId.Ice: return "命中把敌人冻在原地，只冻被打中的那一个。水才是减速。";
                case CardId.Water: return "命中处溅开一圈水，圈里的敌人一起减速。比冰弱，但能打一片。";
                case CardId.Poison: return "命中上毒。毒伤低、持续久，同一个敌人可以叠好几层。";
                case CardId.Thunder: return "命中处炸开一圈电，把主目标和身边几个敌人一起晕住。";
                case CardId.Stun: return "这一列蓄满的那一发，命中把敌人晕住，单体控得久。";
                case CardId.Confuse: return "命中让敌人神志不清，扑过去咬身边的同伴，每口固定伤害。头目不吃迷惑，改为减速。";
                case CardId.Gold: return "给炮弹加一笔固定伤害。它最先算，后面的乘算都会把它一起放大。";
                case CardId.Heavy: return "这一列蓄满的那一发伤害成倍。";
                case CardId.Wood: return "把一部分伤害化作生机，攒满一点就给城墙补一格血。它本身不加伤害。";
                case CardId.Earth: return "命中把敌人往回推，落地后还会僵住一小会儿。";
                case CardId.Wind: return "命中把敌人吹到别的列去，打乱它们的队形。";
                case CardId.Split: return "炮弹穿过后一分为几，扇形散开。每一发的伤害会打折。";
                case CardId.Track: return "炮弹会拐弯去追敌人。";
                case CardId.Accel: return "炮弹穿过后飞得更快。";
                case CardId.Pierce: return "这一列蓄满的那一发能穿过敌人继续往前飞，每穿一个伤害略减。";
                case CardId.Explode: return "这一列蓄满的那一发命中时爆开，爆圈里的敌人都吃一部分伤害。";
                case CardId.Break: return "命中让敌人破防，之后挨的每一下都更痛，灼烧和中毒也算。3 星打中带盾的敌人，盾碎了这一发照样打进去。";
                case CardId.Gather: return "命中把身边一圈敌人往中间拉，攒成一团好让炸和斩一起吃。头目和推不动的拉不动。";
                case CardId.Rebound: return "炮弹飞到头（或穿透用完）会折回来往下再打一遍，回程伤害打折。";
                case CardId.Shadow: return "这一列每 4 发经过，紧跟着补一发影弹。影弹只带这一列的常驻字，不带蓄力字和词，也不会再套一发。";
                case CardId.Seal: return "打中后对方的光环、分裂、隐身和狂化停一会儿。甲还在，推不动的也还是推不动。头目被封的时间减半。";
                case CardId.Wealth: return "给炮弹添一笔加算伤害；击倒敌人时有几率迸出一枚弹跳金元宝，当场赏 2 金币并把身边的怪震晕。";
                case CardId.Guard: return "给炮弹带轻击退，更在本列防线底边立起金盾。敌人漏到底线时消耗一层金盾将其猛弹回中场并震晕。";
                case CardId.Mirror: return "炮弹过格镀上昆仑镜光。首次命中敌人时，向斜前方折射弹出一枚继承本列常驻词条的镜影分身弹，专克侧翼阵眼与双路敌群。";
                case CardId.Chain: return "命中牵出朱金墨链连成同命网，单伤与成词按比例传导。";
                default: return CardCatalog.Get(id).Desc;
            }
        }

        public static string StarLine(CardId id, int s)
        {
            GlyphDef g = GlyphTable.Get(id);
            switch (id)
            {
                case CardId.Fire:
                    return $"灼烧 {D(g.Power.At(s))}/秒，烧 {F(g.Time.At(s))} 秒"
                           + (GlyphTable.BurnPop(s) ? "；烧死时炸出火花" : "");
                case CardId.Ice:
                    return $"冻住 {F(g.Time.At(s))} 秒";
                case CardId.Water:
                    return $"半径 {F(g.Radius.At(s))} 内移速降到 {P(g.Power.At(s))}，{F(g.Time.At(s))} 秒";
                case CardId.Poison:
                    return $"每层 {D(g.Power.At(s))}/秒，毒 {F(g.Time.At(s))} 秒，最多 {g.Stacks.IntAt(s)} 层";
                case CardId.Thunder:
                    return $"晕 {F(g.Time.At(s))} 秒，半径 {F(g.Radius.At(s))}，连带 {g.Count.IntAt(s)} 个";
                case CardId.Stun:
                    return $"晕 {F(g.Time.At(s))} 秒";
                case CardId.Confuse:
                    return $"迷惑 {F(g.Time.At(s))} 秒，每口咬同伴 {D(GlyphTable.ConfuseBite(s))}；头目改为减速 {P(g.Power.At(s))}";
                case CardId.Gold:
                    return $"伤害 +{D(g.AddDamage.At(s))}（基础 {D(ShotMods.DefaultBase)}）";
                case CardId.Heavy:
                    return $"每 {CardCatalog.ChargeNeed(id, s)} 发一次，伤害 ×{F(g.MulDamage.At(s))}";
                case CardId.Wood:
                    return $"{P(g.Leech.At(s))} 伤害转生机，每波最多回 {g.LeechCap.IntAt(s)} 格血";
                case CardId.Earth:
                    return $"往回推 {F(g.Move.At(s))} 格，僵住 {F(g.Time.At(s))} 秒";
                case CardId.Wind:
                    return $"吹到 {g.Move.IntAt(s)} 列外" + (g.Time.At(s) > 0f ? $"；落地减速 {F(g.Time.At(s))} 秒" : "");
                case CardId.Split:
                    return $"分成 {g.Count.IntAt(s)} 发，每发伤害 ×{F(g.Decay.At(s))}";
                case CardId.Track:
                    return $"转向力 {F(g.Ballistic.At(s))}";
                case CardId.Accel:
                    return $"弹速 ×{F(g.Ballistic.At(s))}";
                case CardId.Pierce:
                    return $"穿透 {g.Count.IntAt(s)} 个，每穿一个伤害 ×{F(g.Decay.At(s))}";
                case CardId.Explode:
                    return $"爆圈半径 {F(g.Radius.At(s))}，圈内吃 {P(g.Decay.At(s))} 伤害";
                case CardId.Break:
                    return $"破防 {F(g.Time.At(s))} 秒，受到伤害 +{P(g.Power.At(s))}" + (s >= 3 ? "；打碎盾后继续结算" : "");
                case CardId.Gather:
                    return $"半径 {F(g.Radius.At(s))} 内往中间拉 {F(g.Move.At(s))} 格"
                           + (g.Time.At(s) > 0f ? $"；拉完定住 {F(g.Time.At(s))} 秒" : "");
                case CardId.Rebound:
                    return $"折返一次，回程伤害 ×{F(g.Rebound.At(s))}";
                case CardId.Shadow:
                    return $"每 4 发补一发，伤害 ×{F(g.Power.At(s))}";
                case CardId.Seal:
                    return $"封技能 {F(g.Time.At(s))} 秒，头目减半";
                case CardId.Wealth:
                    return $"伤害 +{D(g.AddDamage.At(s))}；击倒敌人 {P(g.Power.At(s))} 迸金元宝（+2 金币并震晕邻怪）";
                case CardId.Guard:
                    return $"每波立 {g.Count.IntAt(s)} 层底线金盾，弹回漏怪 2.2 格" + (s >= 3 ? "；弹回时震晕周围敌人" : "");
                case CardId.Mirror:
                    return $"首次命中斜折射 1 枚镜影弹，继承本发 {P(g.Power.At(s))} 伤害与常驻词条";
                case CardId.Chain:
                    return $"连 {g.Count.IntAt(s)} 敌 · {F(g.Time.At(s))} 秒 · 传导 {P(g.Power.At(s))} 伤";
                default:
                    return "";
            }
        }

        public static string WordLore(WordId word)
        {
            CardId[] p = PartsOf(word);
            string pair = p.Length == 2 ? $"「{CardCatalog.Get(p[0]).Name}」「{CardCatalog.Get(p[1]).Name}」放进同一列才成词。" : "";
            int need = CardCatalog.WordChargeNeed(word);
            switch (word)
            {
                case WordId.InstantKill: return pair + $"每 {need} 发蓄满一次，那一发命中时，血量低于斩杀线的敌人直接倒下。";
                case WordId.ArrowRain: return pair + "蓄满的那一发化成从底下往上射的满屏发光箭。每支箭打中一只就散，场上每只敌人挨一箭。单支从这一发普通炮弹的一半起，星级升高后逐步提到一整发。每 6 发蓄满一次。";
                case WordId.Knockback: return pair + $"每 {need} 发蓄满一次，那一发把敌人远远击退。";
                case WordId.Cleave: return pair + $"每 {need} 发蓄满一次，那一发命中后接连斩向身边的敌人。";
                case WordId.Crush: return pair + $"每 {need} 发蓄满一次，那一发按敌人眼下的血量再砸掉一截，越肉越疼；头目减半。";
                case WordId.Sweep: return pair + $"每 {need} 发蓄满一次，命中时劈开跨列弧月刀波，横扫同排成片敌人。";
                case WordId.HeavenPunish: return pair + $"每 {need} 发蓄满一次，在目标头顶劈落紫金天雷巨剑，先震碎一层护盾并造成高额雷击（附已损生命斩杀加成），随后向四周十字落雷溅射。";
                default: return pair;
            }
        }

        public static string WordStarLine(WordId word, int s)
        {
            WordDef w = GlyphTable.Word(word);
            switch (word)
            {
                case WordId.InstantKill: return $"普通敌人血量低于 {P(w.ExecuteHp.At(s))} 即斩；头目 {P(w.ExecuteBoss.At(s))}";
                case WordId.ArrowRain: return $"满屏箭雨，每支是这一发普通炮弹的 {P(w.Damage.At(s))}";
                case WordId.Knockback: return $"击退 {F(w.Move.At(s))} 格";
                case WordId.Cleave: return $"连斩 {w.Count.IntAt(s)} 次，每跳伤害 ×{F(w.Decay.At(s))}";
                case WordId.Crush: return $"追加目标当前血量的 {P(w.Damage.At(s))}；头目 {P(w.Damage.At(s) * 0.5f)}";
                case WordId.Sweep: return $"刀波横跨 {w.Count.IntAt(s)} 列，伤害 ×{F(w.Damage.At(s))}";
                case WordId.HeavenPunish: return $"巨剑伤害 ×{F(w.Damage.At(s))}，追加已损生命 {P(w.ExecuteHp.At(s))}（头目封顶 {P(w.ExecuteBoss.At(s))}）";
                default: return "";
            }
        }

        static string F(float v) => v.ToString(Mathf.Abs(v - Mathf.Round(v)) < 0.005f ? "0" : "0.##");
        static string P(float v) => Mathf.RoundToInt(v * 100f) + "%";
        // 伤害一律只到个位。
        static string D(float v) => Mathf.Max(1, Mathf.RoundToInt(v)).ToString();
    }
}
