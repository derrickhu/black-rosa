using UnityEngine;

namespace InkLine
{
    public static class CardCatalog
    {
        static readonly CardDef[] All =
        {
            new CardDef(CardId.Fire, "火", "过格灼烧", InkShape.Flame),
            new CardDef(CardId.Ice, "冰", "过格冻住", InkShape.Diamond),
            new CardDef(CardId.Split, "分", "穿过后裂成多发", InkShape.Triangle),
            new CardDef(CardId.Track, "瞄", "拐弯并拖紫尾", InkShape.Arc),
            new CardDef(CardId.Accel, "速", "穿过后飞得更快", InkShape.Arrow),
            new CardDef(CardId.Pierce, "穿", "蓄满的那发能穿透", InkShape.Bar, CardWake.Charge, WordId.None, 2),
            new CardDef(CardId.Explode, "炸", "蓄满的那发命中爆炸", InkShape.Burst, CardWake.Charge, WordId.None, 2),
            new CardDef(CardId.Heavy, "重", "蓄满的那发变粗必暴", InkShape.Square, CardWake.Charge, WordId.None, 2),
            new CardDef(CardId.Stun, "晕", "蓄满的那发把敌人定住", InkShape.Ring, CardWake.Charge, WordId.None, 2),
            new CardDef(CardId.Sec, "秒", "和「杀」同列才醒", InkShape.Star, CardWake.WordPart, WordId.InstantKill, 4),
            new CardDef(CardId.Kill, "杀", "和「秒」同列才醒", InkShape.Star, CardWake.WordPart, WordId.InstantKill, 4),
            new CardDef(CardId.Myriad, "万", "和「箭」同列才醒", InkShape.Burst, CardWake.WordPart, WordId.ArrowRain, 6),
            new CardDef(CardId.Arrow, "箭", "和「万」同列才醒", InkShape.Bar, CardWake.WordPart, WordId.ArrowRain, 6),
            new CardDef(CardId.Strike, "击", "和「退」同列才醒", InkShape.Square, CardWake.WordPart, WordId.Knockback, 3),
            new CardDef(CardId.Back, "退", "和「击」同列才醒", InkShape.Square, CardWake.WordPart, WordId.Knockback, 3),
            new CardDef(CardId.Link, "连", "和「斩」同列才醒", InkShape.Arc, CardWake.WordPart, WordId.Cleave, 4),
            new CardDef(CardId.Slash, "斩", "和「连」同列才醒", InkShape.Bar, CardWake.WordPart, WordId.Cleave, 4),
            new CardDef(CardId.Gold, "金", "过格加伤，最先算", InkShape.Diamond),
            new CardDef(CardId.Wood, "木", "伤害转吸血，不加伤", InkShape.Arc),
            new CardDef(CardId.Water, "水", "命中处一圈减速", InkShape.Circle),
            new CardDef(CardId.Earth, "土", "把敌人往回推", InkShape.Square),
            new CardDef(CardId.Wind, "风", "把敌人吹到别列", InkShape.Arc),
            new CardDef(CardId.Thunder, "雷", "命中处一圈短晕", InkShape.Burst),
            new CardDef(CardId.Poison, "毒", "可叠层的长毒", InkShape.Triangle),
            new CardDef(CardId.Confuse, "惑", "让敌人打自己人", InkShape.Ring),
            new CardDef(CardId.Break, "破", "破防：挨打更痛", InkShape.Burst),
            new CardDef(CardId.Gather, "聚", "把身边的敌人拉成一团", InkShape.Circle),
            new CardDef(CardId.Rebound, "返", "飞到头折返再打一遍", InkShape.Arrow),
            new CardDef(CardId.Qian, "千", "和「钧」同列才醒", InkShape.Square, CardWake.WordPart, WordId.Crush, 4),
            new CardDef(CardId.Jun, "钧", "和「千」同列才醒", InkShape.Square, CardWake.WordPart, WordId.Crush, 4),
            new CardDef(CardId.Shadow, "影", "每 4 发补一发影弹", InkShape.Arc, CardWake.Charge, WordId.None, 4),
            new CardDef(CardId.Seal, "封", "打中后封住对方的技能", InkShape.Ring),
            new CardDef(CardId.Heng, "横", "和「扫」同列才醒", InkShape.Bar, CardWake.WordPart, WordId.Sweep, 3),
            new CardDef(CardId.Sao, "扫", "和「横」同列才醒", InkShape.Arc, CardWake.WordPart, WordId.Sweep, 3),
            new CardDef(CardId.Wealth, "财", "击杀迸元宝爆金震晕", InkShape.Diamond),
            new CardDef(CardId.Guard, "护", "底线立金盾弹回漏怪", InkShape.Square),
            new CardDef(CardId.Mirror, "镜", "命中斜向折射镜影弹", InkShape.Diamond),
            new CardDef(CardId.Tian, "天", "和「罚」同列才醒", InkShape.Bar, CardWake.WordPart, WordId.HeavenPunish, 4),
            new CardDef(CardId.Fa, "罚", "和「天」同列才醒", InkShape.Star, CardWake.WordPart, WordId.HeavenPunish, 4),
            new CardDef(CardId.Chain, "链", "命中牵墨链，连住身旁敌人一起挨打", InkShape.Ring)
        };

        // 给按 CardId 索引的数组用，加字时跟着枚举一起长。
        public const int IdCount = (int)CardId.Chain + 1;

        public static CardDef Get(CardId id)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].Id == id) return All[i];
            return All[0];
        }

        public static Color Accent(CardId id) => InkTheme.Accent(id);

        public static CardId Partner(CardId id)
        {
            switch (id)
            {
                case CardId.Sec: return CardId.Kill;
                case CardId.Kill: return CardId.Sec;
                case CardId.Myriad: return CardId.Arrow;
                case CardId.Arrow: return CardId.Myriad;
                case CardId.Strike: return CardId.Back;
                case CardId.Back: return CardId.Strike;
                case CardId.Link: return CardId.Slash;
                case CardId.Slash: return CardId.Link;
                case CardId.Qian: return CardId.Jun;
                case CardId.Jun: return CardId.Qian;
                case CardId.Heng: return CardId.Sao;
                case CardId.Sao: return CardId.Heng;
                case CardId.Tian: return CardId.Fa;
                case CardId.Fa: return CardId.Tian;
                default: return CardId.None;
            }
        }

        public static string WordName(WordId word)
        {
            switch (word)
            {
                case WordId.InstantKill: return "秒杀";
                case WordId.ArrowRain: return "万箭";
                case WordId.Knockback: return "击退";
                case WordId.Cleave: return "连斩";
                case WordId.Crush: return "千钧";
                case WordId.Sweep: return "横扫";
                case WordId.HeavenPunish: return "天罚";
                default: return "";
            }
        }

        // 蓄力字每几发生效一次。「重」按星降：1 星 3 发、2 星起 2 发，
        // 升一星就看得见进度条变短，玩家借它理解「蓄满才放」。其他字不分星。
        public static int ChargeNeed(CardId id, int star)
        {
            if (id == CardId.Heavy) return star >= 2 ? 2 : 3;
            return Get(id).ChargeNeed;
        }

        // 以下数值一律读 GlyphTable，这里只留调用点习惯的名字。
        // 万箭固定每 6 发。以前三星会缩到 4 发，满屏齐射太密，升星不再减这次数。
        public static int WordChargeNeed(WordId word, int gateStar = 1)
        {
            if (word == WordId.ArrowRain) return 6;
            return GlyphTable.Word(word).Charge;
        }

        public static int SplitCount(int star) => GlyphTable.Get(CardId.Split).Count.IntAt(star);
        public static float BurnDps(int star) => GlyphTable.Get(CardId.Fire).Power.At(star);
        public static float SlowFactor(int star) => GlyphTable.Get(CardId.Water).Power.At(star);
        public static float Homing(int star) => GlyphTable.Get(CardId.Track).Ballistic.At(star);
        public static int Pierce(int star) => GlyphTable.Get(CardId.Pierce).Count.IntAt(star);
        public static float ExplodeRadius(int star) => GlyphTable.Get(CardId.Explode).Radius.At(star);
        public static float AccelMul(int star) => GlyphTable.Get(CardId.Accel).Ballistic.At(star);
        public static float SizeMul(int star) => GlyphTable.Get(CardId.Heavy).Size.At(star);
        public static float HeavyMul(int star) => GlyphTable.Get(CardId.Heavy).MulDamage.At(star);
        public static bool BurnPop(int star) => GlyphTable.BurnPop(star);
        public static float StunTime(int star) => GlyphTable.Get(CardId.Stun).Time.At(star);
        public static float ExecuteBoss(int star) => GlyphTable.Word(WordId.InstantKill).ExecuteBoss.At(star);
        public static int ArrowCount(int star) => GlyphTable.Word(WordId.ArrowRain).Count.IntAt(star);
        public static float ArrowDamage(int star) => GlyphTable.Word(WordId.ArrowRain).Damage.At(star);
        public static float Knock(int star) => GlyphTable.Word(WordId.Knockback).Move.At(star);
        public static int CleaveJumps(int star) => GlyphTable.Word(WordId.Cleave).Count.IntAt(star);

        // 词的种数，给按 WordId 索引的数组用。
        public const int WordCount = (int)WordId.HeavenPunish + 1;
    }
}
