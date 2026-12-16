using UnityEngine;

namespace InkLine
{
    // 招牌两两。每对只做两件事：换体槽那一张图，加一条小加成。
    // 结算骨架一行都不动，所以三合、四合照样按五槽叠色兜底。
    public struct SignaturePair
    {
        public CardId A;
        public CardId B;
        public string Name;
        public ShotFx Form;
        public string Note;
    }

    public static class SignaturePairs
    {
        public static readonly SignaturePair[] All =
        {
            new SignaturePair { A = CardId.Fire, B = CardId.Ice, Name = "霜火",
                Form = ShotFx.FormFrostFire, Note = "灼烧 DPS +25%" },
            new SignaturePair { A = CardId.Fire, B = CardId.Thunder, Name = "焦雷",
                Form = ShotFx.FormScorchBolt, Note = "晕结束时补一次灼烧 DPS ×2 的伤害" },
            new SignaturePair { A = CardId.Ice, B = CardId.Thunder, Name = "霰雷",
                Form = ShotFx.FormHailBolt, Note = "对冻结目标施晕改为碎冰，本次伤害 +40%" },
            new SignaturePair { A = CardId.Fire, B = CardId.Poison, Name = "燎毒",
                Form = ShotFx.FormBlightFire, Note = "毒层数上限 +1" },
            new SignaturePair { A = CardId.Water, B = CardId.Thunder, Name = "导电",
                Form = ShotFx.FormConduct, Note = "雷连带数 +1，范围 +30%" },
            new SignaturePair { A = CardId.Gold, B = CardId.Fire, Name = "熔金",
                Form = ShotFx.FormMoltenGold, Note = "灼烧改为按目标最大生命 1%/s 追加" },
            new SignaturePair { A = CardId.Gold, B = CardId.Heavy, Name = "镇金",
                Form = ShotFx.FormWardGold, Note = "加算部分也吃重的乘算" },
            new SignaturePair { A = CardId.Wood, B = CardId.Poison, Name = "蚀生",
                Form = ShotFx.FormRotLife, Note = "毒造成的伤害 100% 计入吸血池" },
            new SignaturePair { A = CardId.Earth, B = CardId.Heavy, Name = "夯土",
                Form = ShotFx.FormRamEarth, Note = "上推距离 +50%" },
            new SignaturePair { A = CardId.Wind, B = CardId.Ice, Name = "寒风",
                Form = ShotFx.FormColdWind, Note = "横移后附带缓" },
            new SignaturePair { A = CardId.Explode, B = CardId.Fire, Name = "烈爆",
                Form = ShotFx.FormBlaze, Note = "爆圈内留 2 秒火地，走进来的也烧，DPS 50%" },
            new SignaturePair { A = CardId.Slash, B = CardId.Thunder, Name = "雷决",
                Form = ShotFx.FormThunderCut, Note = "斩杀阈值 +8%" },
            // 第二幕。图鉴按下标记位，只能往后接。
            new SignaturePair { A = CardId.Break, B = CardId.Heavy, Name = "崩山",
                Form = ShotFx.FormCrumble, Note = "打在已破防的目标上无视甲" },
            new SignaturePair { A = CardId.Gather, B = CardId.Explode, Name = "坍缩",
                Form = ShotFx.FormCollapse, Note = "爆圈半径 +30%" },
            new SignaturePair { A = CardId.Wind, B = CardId.Gather, Name = "旋风",
                Form = ShotFx.FormWhirl, Note = "聚过来的整团一起贴到命中点那一列" },
            new SignaturePair { A = CardId.Rebound, B = CardId.Pierce, Name = "回锋",
                Form = ShotFx.FormRiposte, Note = "折返时多穿一个，回程不衰减" },
            new SignaturePair { A = CardId.Shadow, B = CardId.Fire, Name = "鬼火",
                Form = ShotFx.FormGhostFire, Note = "影弹的灼烧按满额算" },
            new SignaturePair { A = CardId.Seal, B = CardId.Confuse, Name = "失魂",
                Form = ShotFx.FormSoul, Note = "迷惑时间 +50%，这段里技能也封着" },
            // 第十七章：昆仑玄镜秘卷。
            new SignaturePair { A = CardId.Mirror, B = CardId.Thunder, Name = "惊鸿镜",
                Form = ShotFx.FormShockMirror, Note = "镜影折射弹必带雷暴短晕，电弧连带数 +1" },
            // 第二十～二十一章（第四幕）：盘活水 / 财 / 影 / 护 / 链的新秘卷。
            new SignaturePair { A = CardId.Water, B = CardId.Mirror, Name = "水镜",
                Form = ShotFx.FormWaterMirror, Note = "镜影折射处爆一圈强减速水纹，并向邻列多折射 1 枚水镜分弹" },
            new SignaturePair { A = CardId.Wealth, B = CardId.Shadow, Name = "招财影",
                Form = ShotFx.FormWealthShadow, Note = "影弹命中或击杀必掉小元宝，半数几率触发爆金震晕" },
            new SignaturePair { A = CardId.Guard, B = CardId.Rebound, Name = "金壁回澜",
                Form = ShotFx.FormGuardRebound, Note = "底线金盾弹回漏怪时沿本列回射满额折返弹，每波金盾次数 +1" },
            new SignaturePair { A = CardId.Chain, B = CardId.Break, Name = "锁心破",
                Form = ShotFx.FormChainBreak, Note = "同链目标吃到破防时整条墨链同步满额破防，传导比例 +10%" }
        };

        public static bool Lit(ShotMods m, int index)
        {
            SignaturePair p = All[index];
            return m.Star(p.A) > 0 && m.Star(p.B) > 0;
        }

        static bool Lit(ShotMods m, CardId a, CardId b) => m.Star(a) > 0 && m.Star(b) > 0;

        // 在第一次命中前跑一次。只改已经收集好的数值，不新增结算步骤，
        // 所以三合、四合仍然按五槽叠色 + 普通结算兜底。
        public static void Tune(ShotMods m)
        {
            if (m.Tuned) return;
            m.Tuned = true;

            // 三种火色按这个顺序后写覆盖前写：熔金 > 燎毒 > 霜火。
            if (Lit(m, CardId.Fire, CardId.Ice))                    // 霜火
            {
                m.ScaleStatus(StatusKind.Burn, 1.25f);
                m.BurnLook = BurnLooks.Frost;
            }
            if (Lit(m, CardId.Fire, CardId.Thunder))                // 焦雷
                m.Shock = m.StatusPower(StatusKind.Burn) * 2f;
            if (Lit(m, CardId.Ice, CardId.Thunder))                 // 霰雷
                m.Shatter = true;
            if (Lit(m, CardId.Fire, CardId.Poison))                 // 燎毒
            {
                m.BumpStacks(StatusKind.Poison, 1);
                m.BurnLook = BurnLooks.Blight;
            }
            if (Lit(m, CardId.Water, CardId.Thunder))               // 导电
            {
                m.WidenStatus(StatusKind.Stun, 1, 1.3f);
                m.Conduct = true;
            }
            if (Lit(m, CardId.Gold, CardId.Fire))                   // 熔金
            {
                m.BurnByMaxHp = true;
                m.BurnLook = BurnLooks.Molten;
            }
            if (Lit(m, CardId.Gold, CardId.Heavy))                  // 镇金
                m.GoldRidesMul = true;
            if (Lit(m, CardId.Wood, CardId.Poison))                 // 蚀生
                m.PoisonLeech = Mathf.Max(1f, m.LeechCap);
            if (Lit(m, CardId.Earth, CardId.Heavy))                 // 夯土
            {
                m.PushColumn *= 1.5f;
                m.RamEarth = true;
            }
            if (Lit(m, CardId.Wind, CardId.Ice))                    // 寒风
            {
                m.AddStatus(new StatusHit { Kind = StatusKind.Slow, Power = 0.7f, Time = 1.2f });
                m.ColdWind = true;
            }
            if (Lit(m, CardId.Explode, CardId.Fire))                // 烈爆
                m.BlazeGround = true;
            if (Lit(m, CardId.Slash, CardId.Thunder))               // 雷决
            {
                m.ExecuteHp += 0.08f;
                m.ExecuteBoss = Mathf.Min(0.25f, m.ExecuteBoss + 0.05f);
                m.ThunderCut = true;
            }
            if (Lit(m, CardId.Break, CardId.Heavy))                 // 崩山
                m.Crumble = true;
            if (Lit(m, CardId.Gather, CardId.Explode))              // 坍缩
            {
                m.ExplodeR *= 1.3f;
                m.Collapse = true;
            }
            if (Lit(m, CardId.Wind, CardId.Gather))                 // 旋风
                m.Whirl = true;
            if (Lit(m, CardId.Rebound, CardId.Pierce))              // 回锋
                m.Riposte = true;
            if (Lit(m, CardId.Shadow, CardId.Fire))                 // 鬼火
                m.GhostFire = true;
            if (Lit(m, CardId.Seal, CardId.Confuse))                // 失魂
            {
                m.ScaleTime(StatusKind.Confuse, 1.5f);
                float t = m.StatusTime(StatusKind.Confuse);
                if (t > 0f) m.AddStatus(new StatusHit { Kind = StatusKind.Seal, Time = t });
            }
            if (Lit(m, CardId.Mirror, CardId.Thunder))              // 惊鸿镜
            {
                m.ShockMirror = true;
                m.WidenStatus(StatusKind.Stun, 1, 1.15f);
            }
            if (Lit(m, CardId.Water, CardId.Mirror))                // 水镜
                m.WaterMirror = true;
            if (Lit(m, CardId.Wealth, CardId.Shadow))               // 招财影
                m.WealthShadow = true;
            if (Lit(m, CardId.Guard, CardId.Rebound))               // 金壁回澜
                m.GuardRebound = true;
            if (Lit(m, CardId.Chain, CardId.Break))                 // 锁心破
                m.ChainBreak = true;
            SignatureTrios.Apply(m);
        }
    }
}
