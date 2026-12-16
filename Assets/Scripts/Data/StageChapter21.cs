using System.Collections.Generic;
using static InkLine.EnemyId;
using static InkLine.CardId;

namespace InkLine
{
    // 第二十一章 · 藏经（第四幕唯一新单字「链」首发）：
    // 引入新单字「链」（同命连环传导）、活棋盘「篆炉格」（每 6 发横向借取左右邻格之字淬火 ×1.20）、
    // 新秘卷「金壁回澜」「锁心破」与三字诀「连环绝斩」，新常规怪「经灵」与关底首领「万卷阁主」！
    public static partial class StageCatalog
    {
        static void Chapter21(List<Plan> s)
        {
            // 21-1 藏书阶：唯一新单字「链」首发（.Give(Chain)）+ 经灵首发，以墨链同命反制经灵分伤链！
            s.Add(P("藏书阶", G("XXXXXX", "XXXXXX", ".XXXX."),
                W(S(0.3f, ScrollKeeper, 2), S(1.4f, TideWalker, 3), S(5.2f, Runner, -1, 5), S(9.2f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 1), S(1.4f, ScrollKeeper, 4), S(5.2f, Shade, -1, 5), S(9.2f, TideWalker, -1, 3)),
                W(S(0.3f, Bulwark, 2), S(1.3f, ScrollKeeper, 3), S(5.2f, Imp, -1, 5), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.2f, ScrollKeeper, -1, 2), S(9.2f, RuneGuard, -1, 2)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, ScrollKeeper, -1, 2), S(9.2f, Shade, -1, 5)),
                W(S(0.3f, ScrollKeeper, -1, 3), S(4.2f, TideWalker, -1, 4), S(8.6f, Elite, -1, 3))
            ).Give(Chain).Inkwell(2, 1).Crystal(0, 2));

            // 21-2 炼字炉：篆炉格 + 秘卷「锁心破」双教学，中间篆炉每 6 发横向借左右「链+破」触发全链易伤！
            s.Add(P("炼字炉", G("XX.XXX", "XXXXXX", "XXX.XX"),
                W(S(0.3f, ScrollKeeper, -1, 2), S(3.8f, Bulwark, 2), S(8.2f, Swarm, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.4f, ScrollKeeper, 4), S(5.2f, StarStepper, -1, 4), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Bulwark, 2), S(1.2f, Bulwark, 3), S(5.2f, ScrollKeeper, -1, 2), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, StarStepper, -1, 5), S(9.2f, Warden, -1, 2)),
                W(S(0.3f, RuneGuard, 1), S(1.4f, ScrollKeeper, 4), S(5.2f, Bulwark, -1, 2), S(9.2f, Imp, -1, 5)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, ScrollKeeper, -1, 3), S(8.6f, Elite, -1, 3))
            ).Furnace(2, 1).Stele(1, 1, Chain, 2).Stele(3, 1, Break, 2).Crystal(2, 0));

            // 21-3 残卷廊：古碑预刻「连+斩」，补「链」觉醒三字诀「连环绝斩」铺网弹跳收割双生与污墨童群！
            s.Add(P("残卷廊", G("X.XXXX", "XXXXXX", "XXXX.X"),
                W(S(0.3f, ScrollKeeper, 1), S(1.2f, TideWalker, 4), S(5.0f, Splitter, -1, 4), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, Imp, -1, 6), S(3.8f, ScrollKeeper, 2), S(8.5f, Runner, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.4f, ScrollKeeper, 4), S(5.2f, Splitter, -1, 4), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, TideWalker, 2), S(1.4f, TideWalker, 3), S(5.2f, Elite, -1, 3), S(9.2f, Imp, -1, 5)),
                W(S(0.3f, ScrollKeeper, 0), S(1.4f, Mender, 5), S(5.2f, Splitter, -1, 4), S(9.2f, TideWalker, -1, 4)),
                W(S(0.3f, Splitter, -1, 4), S(4.2f, ScrollKeeper, -1, 3), S(8.6f, Elite, -1, 3))
            ).Stele(2, 2, Link, 2).Stele(2, 1, Slash, 2).Furnace(3, 1));

            // 21-4 回澜阁：纯旧字新秘卷「金壁回澜」引导，底线金盾弹回快攻冲线并反射满额折返弹！
            s.Add(P("回澜阁", G("XXXXXX", ".XXXX.", "XXXXXX"),
                W(S(0.3f, Sprinter, -1, 6), S(3.5f, StarStepper, -1, 5), S(7.8f, Runner, -1, 6)),
                W(S(0.3f, Drummer, 1), S(1.0f, Drummer, 4), S(5.0f, Shade, -1, 6), S(9.2f, ScrollKeeper, -1, 2)),
                W(S(0.3f, StarStepper, -1, 5), S(3.8f, ScrollKeeper, 3), S(8.2f, Sprinter, -1, 6)),
                W(S(0.3f, Warden, 0), S(1.4f, Warden, 5), S(5.2f, Drummer, 2), S(9.2f, TideWalker, -1, 4)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, StarStepper, -1, 5), S(9.2f, ScrollKeeper, -1, 2)),
                W(S(0.3f, Drummer, -1, 2), S(4.2f, Sprinter, -1, 6), S(8.6f, Elite, -1, 3))
            ).Stele(1, 0, Guard, 2).Stele(4, 0, Rebound, 2).Crystal(0, 1).Crystal(5, 1));

            // 21-5 龙渊碑（小关底）：重战第 20 章章底「归墟龙君」，用墨链把龙君与潮汐龙珠连在一起双倍灌伤！
            s.Add(P("龙渊碑", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, ScrollKeeper, -1, 2), S(3.6f, TideWalker, -1, 4), S(7.8f, Swarm, -1, 6)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, ScrollKeeper, 3), S(8.5f, Shade, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.5f, Elite, 4), S(5.5f, TideWalker, -1, 4), S(9.5f, Imp, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, ScrollKeeper, -1, 2), S(9.5f, RuneGuard, -1, 2)),
                Boss(BossLeviathan, S(4.8f, ScrollKeeper, 1), S(9.8f, TideWalker, -1, 4), S(14.5f, ScrollKeeper, 4), S(19.5f, Warden, 2), S(24f, Shade, -1, 5))
            ).Furnace(2, 1, 3, 1).Tide(1, 1, 4, 1));

            // 21-6 竹简阵：双篆炉十字构筑，专破经灵 + 墨僧 + 补墨铁三角回复盾阵。
            s.Add(P("竹简阵", G("XXX..X", "XXXXXX", "XXXXXX"),
                W(S(0.3f, ScrollKeeper, 1), S(1.4f, Monk, 4), S(5.0f, RuneGuard, 2), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, Bulwark, 1), S(1.2f, Mender, 4), S(5.0f, ScrollKeeper, 2), S(9.0f, Strafer, -1, 5)),
                W(S(0.3f, RuneGuard, 2), S(1.4f, Monk, 3), S(5.2f, Bulwark, -1, 3), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, ScrollKeeper, 0), S(1.4f, ScrollKeeper, 5), S(5.2f, Mender, -1, 2), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, RuneGuard, -1, 3), S(9.2f, Imp, -1, 5)),
                W(S(0.3f, Monk, -1, 2), S(4.2f, ScrollKeeper, -1, 3), S(8.6f, Bulwark, -1, 3)),
                W(S(0.3f, Warden, 1), S(1.5f, Mender, 4), S(5.5f, RuneGuard, -1, 3), S(9.5f, Elite, -1, 3))
            ).Furnace(1, 1, 4, 1).Inkwell(2, 1).Crystal(3, 0));

            // 21-7 明烛台：星璇 + 篆炉混搭，高机动跨列怪潮测试金壁回澜与跨列连环绝斩。
            s.Add(P("明烛台", G("XXXX.X", "XXXXXX", "X.XXXX"),
                W(S(0.3f, Drummer, 1), S(1.0f, Drummer, 4), S(4.8f, StarStepper, -1, 5), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, TideWalker, 2), S(1.4f, ScrollKeeper, 3), S(5.2f, Imp, -1, 5), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, StarStepper, -1, 5), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Bulwark, 1), S(1.4f, ScrollKeeper, 4), S(5.2f, TideWalker, -1, 4), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, StarStepper, 0, 3), S(1.0f, StarStepper, 5, 3), S(5.0f, ScrollKeeper, -1, 3), S(9.2f, Mender, -1, 2)),
                W(S(0.3f, Warden, -1, 2), S(4.2f, Drummer, -1, 2), S(8.6f, Elite, -1, 3)),
                W(S(0.3f, ScrollKeeper, 2), S(1.2f, TideWalker, -1, 5), S(5.2f, StarStepper, -1, 5), S(9.2f, Elite, -1, 3))
            ).Furnace(2, 1).Nexus(0, 1, 5, 1).Stele(3, 1, Seal, 2).Crystal(4, 0));

            // 21-8 金匮门：双灵砚夹篆炉爆发关，左右灵砚顶起 ★4 极意喂给中列篆炉横借打满极限核弹！
            s.Add(P("金匮门", G("XX.XXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, RuneGuard, 1), S(1.0f, ScrollKeeper, 4), S(4.8f, TideWalker, -1, 4), S(9.5f, Swarm, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, ScrollKeeper, -1, 2), S(10.0f, Shade, -1, 6)),
                W(S(0.3f, Bulwark, 2), S(1.2f, Mender, 3), S(5.5f, TideWalker, -1, 4), S(10.0f, Runner, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.5f, Elite, 5), S(5.5f, RuneGuard, 2), S(6.4f, ScrollKeeper, 3), S(10.5f, StarStepper, -1, 5)),
                W(S(0.3f, TideWalker, -1, 5), S(4.2f, ScrollKeeper, -1, 3), S(9.5f, Warden, -1, 2)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, RuneGuard, -1, 3), S(8.8f, Elite, -1, 3)),
                W(S(0.3f, Warden, 2), S(1.0f, ScrollKeeper, 3), S(4.5f, TideWalker, -1, 5), S(8.5f, Elite, -1, 3))
            ).Furnace(2, 1).Inkwell(1, 1).Inkwell(3, 1).Crystal(2, 0));

            // 21-9 藏经（章底决战）：万卷阁主携昊天墨圣护驾！轰碎护法古卷白嫖飞入的 ★2 字牌逆转全场！
            s.Add(P("藏经", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, ScrollKeeper, -1, 3), S(3.5f, RuneGuard, -1, 3), S(7.5f, Mender, -1, 2), S(11.0f, Runner, -1, 6)),
                W(S(0.3f, Shade, -1, 6), S(3.8f, TideWalker, -1, 4), S(10.2f, Monk, -1, 2)),
                W(S(0.3f, Drummer, -1, 2), S(4.0f, Sprinter, -1, 6), S(10.2f, ScrollKeeper, -1, 3)),
                W(S(0.3f, Monk, -1, 2), S(4.2f, RuneGuard, -1, 3), S(11.0f, StarStepper, -1, 5)),
                W(S(0.3f, Elite, 1), S(2.0f, Elite, 4), S(6.5f, ScrollKeeper, 2), S(11.8f, Imp, -1, 5)),
                W(S(0.3f, StarStepper, -1, 5), S(4.5f, Drummer, -1, 2), S(10.5f, Bulwark, -1, 3)),
                W(S(0.3f, Elite, 1), S(2.0f, Elite, 4), S(6.5f, RuneGuard, 2), S(8.5f, ScrollKeeper, 3), S(12.2f, TideWalker, -1, 5)),
                W(S(0.3f, Bulwark, 1), S(1.5f, Bulwark, 4), S(5.5f, Warden, 2), S(11.5f, Warden, 3)),
                Boss(BossLibrarian, S(2.0f, ScrollKeeper, -1, 2), S(9.5f, BossCelestial, 1), S(17.5f, RuneGuard, 4), S(24.5f, ScrollKeeper, -1, 3))
            ).Furnace(2, 1, 3, 1).Inkwell(1, 1).Inkwell(4, 1).Stele(0, 0, Chain, 2).Stele(5, 0, Break, 2));
        }
    }
}
