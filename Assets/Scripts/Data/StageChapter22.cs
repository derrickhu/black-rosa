using System.Collections.Generic;
using static InkLine.EnemyId;
using static InkLine.CardId;

namespace InkLine
{
    // 第二十二章 · 太初（第四幕巅峰收官，零新字）：
    // 全活棋盘大合奏（潮汐 + 篆炉 + 星璇 + 灵砚 + 墨晶 + 古碑）、压轴纯旧字三字诀「镜花诛心」、
    // 新常规怪「太初墨偶」与终极首领「太初书祖」，首通 22-9 解锁第 8 道具槽（2×4 满槽圆梦）！
    public static partial class StageCatalog
    {
        static void Chapter22(List<Plan> s)
        {
            // 22-1 鸿蒙口：太初墨偶首发教学，前半段甲 2 免定身、半血褪甲狂草冲锋检验拆甲与控线！
            s.Add(P("鸿蒙口", G("XXXXXX", "XXXXXX", ".XXXX."),
                W(S(0.3f, OriginGolem, 2), S(1.6f, TideWalker, 3), S(5.5f, Runner, -1, 5), S(9.2f, Swarm, -1, 6)),
                W(S(0.3f, ScrollKeeper, 1), S(1.4f, OriginGolem, 4), S(5.2f, Shade, -1, 5), S(9.2f, TideWalker, -1, 3)),
                W(S(0.3f, OriginGolem, 2), S(1.4f, ScrollKeeper, 3), S(5.2f, Imp, -1, 5), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, OriginGolem, 4), S(5.2f, RuneGuard, -1, 2), S(9.2f, TideWalker, -1, 3)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, OriginGolem, -1, 2), S(9.2f, ScrollKeeper, -1, 2)),
                W(S(0.3f, OriginGolem, -1, 2), S(4.2f, ScrollKeeper, -1, 3), S(8.6f, Elite, -1, 3))
            ).Furnace(2, 1).Tide(3, 1).Crystal(0, 2));

            // 22-2 镜花渊：潮汐列预刻「秒+杀」，配「镜」觉醒压轴纯旧字三字诀「镜花诛心」折射连环斩杀！
            s.Add(P("镜花渊", G("XXX.XX", "XXXXXX", "X.XXXX"),
                W(S(0.3f, OriginGolem, 1), S(1.5f, StarStepper, -1, 4), S(5.2f, TideWalker, -1, 3), S(9.2f, Swarm, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.4f, OriginGolem, 4), S(5.2f, Imp, -1, 5), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, OriginGolem, 2), S(1.2f, TideWalker, 3), S(5.2f, StarStepper, -1, 5), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, OriginGolem, -1, 2), S(9.2f, TideWalker, -1, 4)),
                W(S(0.3f, RuneGuard, 1), S(1.4f, OriginGolem, 4), S(5.2f, Mender, -1, 2), S(9.2f, StarStepper, -1, 5)),
                W(S(0.3f, OriginGolem, -1, 2), S(4.2f, TideWalker, -1, 4), S(8.6f, Elite, -1, 3))
            ).Stele(2, 2, Sec, 2).Stele(2, 1, Kill, 2).Tide(2, 0).Crystal(3, 0));

            // 22-3 乾坤阵：外星璇 + 中双篆炉对称美学关，自由发挥九霄神雷 / 锁心破 / 镜花诛心。
            s.Add(P("乾坤阵", G("X.XXXX", "XXXXXX", "XXXX.X"),
                W(S(0.3f, OriginGolem, 1), S(1.2f, ScrollKeeper, 4), S(5.0f, RuneGuard, 2), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, Drummer, 2), S(1.2f, OriginGolem, 3), S(5.2f, Sprinter, -1, 5), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.4f, ScrollKeeper, 4), S(5.2f, OriginGolem, -1, 2), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, RuneGuard, 2), S(1.4f, RuneGuard, 3), S(5.2f, Elite, -1, 3), S(9.2f, OriginGolem, -1, 2)),
                W(S(0.3f, ScrollKeeper, 0), S(1.4f, Mender, 5), S(5.2f, Warden, -1, 2), S(9.2f, RuneGuard, -1, 3)),
                W(S(0.3f, OriginGolem, -1, 2), S(4.2f, ScrollKeeper, -1, 3), S(8.6f, Elite, -1, 3))
            ).Furnace(1, 1, 4, 1).Nexus(0, 1, 5, 1));

            // 22-4 笔冢：经典双灵砚双矿畅爽关，速成双 ★4 主核碾压太初墨偶与污墨童群。
            s.Add(P("笔冢", G("XXXXXX", ".XXXX.", "XXXXXX"),
                W(S(0.3f, OriginGolem, -1, 2), S(3.5f, Imp, -1, 5), S(7.8f, Runner, -1, 6)),
                W(S(0.3f, Drummer, 1), S(1.0f, Drummer, 4), S(5.0f, Shade, -1, 6), S(9.2f, Swarm, -1, 6)),
                W(S(0.3f, OriginGolem, 2), S(1.2f, Monk, 3), S(5.2f, Imp, -1, 5), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Warden, 0), S(1.4f, Warden, 5), S(5.2f, OriginGolem, -1, 2), S(9.2f, Bulwark, -1, 3)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, Monk, -1, 2), S(9.2f, OriginGolem, -1, 3)),
                W(S(0.3f, Monk, -1, 2), S(4.2f, OriginGolem, -1, 2), S(8.6f, Elite, -1, 3))
            ).Inkwell(2, 1).Inkwell(3, 1).Crystal(0, 1).Crystal(5, 1));

            // 22-5 万卷台（小关底）：重战第 21 章章底「万卷阁主」，潮汐 + 双篆炉速拆护法古卷！
            s.Add(P("万卷台", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, OriginGolem, -1, 2), S(3.6f, ScrollKeeper, 2), S(7.8f, Swarm, -1, 6)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, OriginGolem, 3), S(8.5f, Shade, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.5f, Elite, 4), S(5.5f, ScrollKeeper, -1, 2), S(9.5f, OriginGolem, -1, 2)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, TideWalker, -1, 4), S(9.5f, RuneGuard, -1, 2)),
                Boss(BossLibrarian, S(4.8f, OriginGolem, 1), S(9.8f, ScrollKeeper, 4), S(14.5f, OriginGolem, 2), S(19.5f, ScrollKeeper, 3), S(24f, Shade, -1, 5))
            ).Tide(1, 1, 4, 1).Furnace(2, 1, 3, 1));

            // 22-6 无极径：第四幕三新兵同屏大考，古碑「护」稳兜半血褪甲狂草墨偶！
            s.Add(P("无极径", G("XXX..X", "XXXXXX", "XXXXXX"),
                W(S(0.3f, OriginGolem, 1), S(1.4f, TideWalker, 4), S(5.0f, StarStepper, -1, 4), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, ScrollKeeper, 1), S(1.2f, OriginGolem, 4), S(5.0f, Imp, -1, 5), S(9.0f, Strafer, -1, 5)),
                W(S(0.3f, TideWalker, 2), S(1.4f, ScrollKeeper, 3), S(5.2f, StarStepper, -1, 5), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, OriginGolem, 0), S(1.4f, OriginGolem, 5), S(5.2f, Imp, -1, 5), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, TideWalker, -1, 4), S(9.2f, ScrollKeeper, -1, 2)),
                W(S(0.3f, StarStepper, -1, 5), S(4.2f, OriginGolem, -1, 3), S(8.6f, Imp, -1, 5)),
                W(S(0.3f, OriginGolem, 1), S(1.5f, ScrollKeeper, 4), S(5.5f, TideWalker, -1, 4), S(9.5f, Elite, -1, 3))
            ).Tide(1, 1).Furnace(2, 1).Stele(1, 0, Guard, 2).Crystal(3, 0));

            // 22-7 太虚廊：鼓吏催动狂草墨偶冲线，星璇 + 潮汐 + 篆炉三轨防线压迫拉满！
            s.Add(P("太虚廊", G("XXXX.X", "XXXXXX", "X.XXXX"),
                W(S(0.3f, Drummer, 1), S(1.0f, Drummer, 4), S(4.8f, OriginGolem, -1, 2), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 2), S(1.4f, ScrollKeeper, 3), S(5.2f, Imp, -1, 5), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, OriginGolem, 2), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, OriginGolem, 1), S(1.4f, OriginGolem, 4), S(5.2f, Drummer, 2), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, RuneGuard, 0, 2), S(1.0f, ScrollKeeper, 5, 2), S(5.0f, OriginGolem, -1, 3), S(9.2f, Mender, -1, 2)),
                W(S(0.3f, Warden, -1, 2), S(4.2f, RuneGuard, -1, 3), S(8.6f, Elite, -1, 3)),
                W(S(0.3f, Drummer, 2), S(1.2f, OriginGolem, -1, 3), S(5.2f, ScrollKeeper, -1, 3), S(9.2f, Elite, -1, 3))
            ).Nexus(1, 1, 4, 1).Tide(2, 1).Furnace(3, 1).Crystal(4, 0));

            // 22-8 文脉心：四地形终极门前总演武，全兵种精锐尽出。
            s.Add(P("文脉心", G("XX.XXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, OriginGolem, 1), S(1.0f, ScrollKeeper, 4), S(4.8f, TideWalker, -1, 4), S(9.5f, Swarm, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, RuneGuard, -1, 2), S(10.0f, Shade, -1, 6)),
                W(S(0.3f, OriginGolem, 2), S(1.2f, Mender, 3), S(5.5f, TideWalker, -1, 4), S(10.0f, Runner, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.5f, Elite, 5), S(5.5f, RuneGuard, 2), S(6.4f, ScrollKeeper, 3), S(10.5f, OriginGolem, -1, 2)),
                W(S(0.3f, TideWalker, -1, 5), S(4.2f, ScrollKeeper, -1, 3), S(9.5f, Warden, -1, 2)),
                W(S(0.3f, OriginGolem, -1, 3), S(4.2f, RuneGuard, -1, 3), S(8.8f, Elite, -1, 3)),
                W(S(0.3f, Warden, 2), S(1.0f, Mender, 3), S(4.5f, OriginGolem, -1, 3), S(8.5f, TideWalker, -1, 4))
            ).Inkwell(2, 1).Furnace(3, 1).Tide(1, 1, 4, 1).Crystal(2, 0));

            // 22-9 太初（第四幕巅峰决战）：太初书祖携归墟龙君临世！破三阶太初砚印触发全炮太初狂暴连射，首通解锁第 8 道具槽！
            s.Add(P("太初", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, OriginGolem, -1, 3), S(3.5f, RuneGuard, -1, 3), S(7.5f, Mender, -1, 2), S(11.0f, Runner, -1, 6)),
                W(S(0.3f, Shade, -1, 6), S(3.8f, TideWalker, -1, 4), S(10.2f, ScrollKeeper, -1, 2)),
                W(S(0.3f, Drummer, -1, 2), S(4.0f, Sprinter, -1, 6), S(10.2f, OriginGolem, -1, 3)),
                W(S(0.3f, ScrollKeeper, -1, 2), S(4.2f, RuneGuard, -1, 3), S(11.0f, StarStepper, -1, 5)),
                W(S(0.3f, Elite, 1), S(2.0f, Elite, 4), S(6.5f, OriginGolem, 2), S(11.8f, TideWalker, -1, 4)),
                W(S(0.3f, StarStepper, -1, 5), S(4.5f, Drummer, -1, 2), S(10.5f, Bulwark, -1, 3)),
                W(S(0.3f, Elite, 1), S(2.0f, Elite, 4), S(6.5f, OriginGolem, 2), S(8.5f, ScrollKeeper, 3), S(12.2f, TideWalker, -1, 5)),
                W(S(0.3f, OriginGolem, 1), S(1.5f, OriginGolem, 4), S(5.5f, Warden, 2), S(11.5f, Warden, 3)),
                Boss(BossOrigin, S(2.0f, OriginGolem, -1, 2), S(9.5f, BossLeviathan, 1), S(17.5f, ScrollKeeper, 4), S(24.5f, OriginGolem, -1, 2))
            ).Tide(0, 1, 5, 1).Nexus(1, 1, 4, 1).Furnace(2, 1).Inkwell(3, 1).Stele(2, 0, Chain, 2).Stele(3, 0, Mirror, 2));
        }
    }
}
