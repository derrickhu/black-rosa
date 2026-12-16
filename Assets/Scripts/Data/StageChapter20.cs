using System.Collections.Generic;
using static InkLine.EnemyId;
using static InkLine.CardId;

namespace InkLine
{
    // 第二十章 · 墨海（第四幕·太初文境起章，零新字）：
    // 引入活棋盘「潮汐格」（6s 涨潮双倍蓄力 + 微击退 / 4s 落潮伤害 ×1.35）、
    // 纯旧字秘卷「水镜」「招财影」与三字诀「镇海千钧」，新常规怪「潮傀」与关底首领「归墟龙君」！
    public static partial class StageCatalog
    {
        static void Chapter20(List<Plan> s)
        {
            // 20-1 潮头：潮汐格教学关 + 潮傀首发，借双中路涨潮轻推破除潮傀潜浪态。
            s.Add(P("潮头", G("XXXXXX", "XXXXXX", ".XXXX."),
                W(S(0.3f, TideWalker, 2), S(1.4f, TideWalker, 3), S(5.2f, Runner, -1, 5), S(9.2f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 1), S(1.4f, RuneGuard, 4), S(5.2f, Shade, -1, 5), S(9.2f, TideWalker, -1, 3)),
                W(S(0.3f, Bulwark, 2), S(1.3f, Monk, 3), S(5.2f, TideWalker, -1, 3), S(9.2f, Imp, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.2f, RuneGuard, -1, 2), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, TideWalker, -1, 4), S(9.2f, Shade, -1, 5)),
                W(S(0.3f, TideWalker, -1, 4), S(4.2f, RuneGuard, -1, 3), S(8.6f, Elite, -1, 3))
            ).Tide(2, 1, 3, 1).Crystal(0, 2));

            // 20-2 水镜湾：古碑预刻二星「水」，同列配「镜」觉醒秘卷「水镜」减速双折射封锁踏星与潜浪。
            s.Add(P("水镜湾", G("XX.XXX", "XXXXXX", "XXX.XX"),
                W(S(0.3f, TideWalker, -1, 3), S(3.8f, StarStepper, -1, 4), S(8.2f, Swarm, -1, 6)),
                W(S(0.3f, Monk, 1), S(1.4f, Warden, 4), S(5.2f, Imp, -1, 5), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, TideWalker, 2), S(1.2f, Bulwark, 3), S(5.2f, StarStepper, -1, 4), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, Imp, -1, 5), S(9.2f, TideWalker, -1, 4)),
                W(S(0.3f, RuneGuard, 1), S(1.4f, Monk, 4), S(5.2f, Mender, -1, 2), S(9.2f, Warden, -1, 2)),
                W(S(0.3f, StarStepper, -1, 5), S(4.2f, TideWalker, -1, 4), S(8.6f, Elite, -1, 3))
            ).Stele(2, 1, Water, 2).Tide(3, 1).Crystal(2, 0));

            // 20-3 千钧礁：潮汐列预刻「千+聚」，补「钧」觉醒三字诀「镇海千钧」每 3 发聚怪削血！
            s.Add(P("千钧礁", G("X.XXXX", "XXXXXX", "XXXX.X"),
                W(S(0.3f, TideWalker, 1), S(1.2f, TideWalker, 4), S(5.0f, Bulwark, 2), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, Drummer, 2), S(1.2f, Drummer, 3), S(5.2f, Sprinter, -1, 5), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.4f, Bulwark, 4), S(5.2f, TideWalker, -1, 4), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Bulwark, 2), S(1.4f, Bulwark, 3), S(5.2f, Elite, -1, 3), S(9.2f, Imp, -1, 5)),
                W(S(0.3f, Monk, 0), S(1.4f, Mender, 5), S(5.2f, TideWalker, -1, 4), S(9.2f, Warden, -1, 2)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, TideWalker, -1, 4), S(8.6f, Elite, -1, 3))
            ).Stele(2, 2, Qian, 2).Stele(2, 1, Gather, 2).Tide(2, 0));

            // 20-4 金鳞滩：预刻二星「财」搭「影」觉醒「招财影」+ 双墨晶宝矿，元宝震晕速成满星盘面。
            s.Add(P("金鳞滩", G("XXXXXX", ".XXXX.", "XXXXXX"),
                W(S(0.3f, TideWalker, -1, 4), S(3.5f, Imp, -1, 5), S(7.8f, Runner, -1, 6)),
                W(S(0.3f, Splitter, 1), S(1.0f, Splitter, 4), S(5.0f, Shade, -1, 6), S(9.2f, Swarm, -1, 6)),
                W(S(0.3f, TideWalker, 2), S(1.2f, Monk, 3), S(5.2f, Imp, -1, 5), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Warden, 0), S(1.4f, Warden, 5), S(5.2f, Splitter, -1, 4), S(9.2f, Bulwark, -1, 3)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, Shade, -1, 6), S(9.2f, TideWalker, -1, 4)),
                W(S(0.3f, Splitter, -1, 4), S(4.2f, TideWalker, -1, 4), S(8.6f, Elite, -1, 3))
            ).Stele(1, 1, Wealth, 2).Crystal(0, 1).Crystal(5, 1).Inkwell(4, 1));

            // 20-5 天劫滩（小关底）：重战第 19 章章底「昊天墨圣」，双潮汐双灵砚狂轰击碎三枚天劫星印！
            s.Add(P("天劫滩", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, TideWalker, -1, 4), S(3.6f, RuneGuard, 2), S(7.8f, Swarm, -1, 6)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, Monk, 3), S(8.5f, Shade, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.5f, Elite, 4), S(5.5f, Imp, -1, 5), S(9.5f, TideWalker, -1, 4)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, RuneGuard, -1, 2), S(9.5f, StarStepper, -1, 5)),
                Boss(BossCelestial, S(4.8f, TideWalker, 1), S(9.8f, RuneGuard, 4), S(14.5f, StarStepper, -1, 4), S(19.5f, Warden, 2), S(24f, Shade, -1, 5))
            ).Tide(1, 1, 4, 1).Inkwell(2, 1).Inkwell(3, 1));

            // 20-6 暗流：边路潮汐蓄力、内路星璇跨列补枪，检验防漏线与涨落潮节奏切换。
            s.Add(P("暗流", G("XXX..X", "XXXXXX", "XXXXXX"),
                W(S(0.3f, StarStepper, -1, 5), S(3.8f, TideWalker, -1, 4), S(8.5f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 1), S(1.2f, RuneGuard, 4), S(5.0f, Monk, 2), S(9.0f, Strafer, -1, 5)),
                W(S(0.3f, Warden, 2), S(1.4f, TideWalker, 3), S(5.2f, StarStepper, -1, 5), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Bulwark, 0), S(1.4f, Bulwark, 5), S(5.2f, Splitter, -1, 4), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, TideWalker, -1, 4), S(9.2f, Imp, -1, 5)),
                W(S(0.3f, Monk, -1, 2), S(4.2f, RuneGuard, -1, 3), S(8.6f, StarStepper, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, TideWalker, -1, 4), S(9.5f, Elite, -1, 3))
            ).Tide(0, 1, 5, 1).Nexus(1, 1, 4, 1).Crystal(3, 0));

            // 20-7 惊涛：鼓吏催动潮傀潜浪冲锋，古碑「封」配合水镜/镇海千钧稳住阵脚。
            s.Add(P("惊涛", G("XXXX.X", "XXXXXX", "X.XXXX"),
                W(S(0.3f, Drummer, 1), S(1.0f, Drummer, 4), S(4.8f, TideWalker, -1, 4), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, Sprinter, -1, 6), S(3.8f, Imp, -1, 5), S(8.5f, Shade, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, TideWalker, -1, 4), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Bulwark, 1), S(1.4f, Bulwark, 4), S(5.2f, Drummer, 2), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Imp, 0, 3), S(1.0f, Imp, 5, 3), S(5.0f, TideWalker, -1, 4), S(9.2f, Mender, -1, 2)),
                W(S(0.3f, Warden, -1, 2), S(4.2f, Monk, -1, 2), S(8.6f, Elite, -1, 3)),
                W(S(0.3f, Drummer, 2), S(1.2f, TideWalker, -1, 5), S(5.2f, Warden, -1, 2), S(9.2f, Elite, -1, 3))
            ).Tide(2, 1).Inkwell(3, 1).Stele(1, 0, Seal, 2).Crystal(4, 0));

            // 20-8 归墟口：三潮汐格并排爆发窗口，检验落潮期承接与成词排布。
            s.Add(P("归墟口", G("XX.XXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, RuneGuard, 1), S(1.0f, TideWalker, 4), S(4.8f, StarStepper, -1, 5), S(9.5f, Swarm, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, TideWalker, -1, 4), S(10.0f, Shade, -1, 6)),
                W(S(0.3f, Bulwark, 2), S(1.2f, Mender, 3), S(5.5f, Imp, -1, 5), S(10.0f, Runner, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.5f, Elite, 5), S(5.5f, RuneGuard, 2), S(6.4f, Drummer, 3), S(10.5f, TideWalker, -1, 4)),
                W(S(0.3f, Shade, -1, 6), S(4.2f, TideWalker, -1, 4), S(9.5f, Warden, -1, 2)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, RuneGuard, -1, 3), S(8.8f, Elite, -1, 3)),
                W(S(0.3f, Warden, 2), S(1.0f, Mender, 3), S(4.5f, TideWalker, -1, 5), S(8.5f, Bulwark, -1, 3))
            ).Tide(1, 1, 3, 1, 4, 1).Inkwell(2, 1).Crystal(2, 0));

            // 20-9 墨海（章底决战）：归墟龙君携司命星君护驾！双星璇 + 水镜跨列速碎双潮汐龙珠触发全盘强制涨潮！
            s.Add(P("墨海", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, TideWalker, -1, 4), S(3.5f, RuneGuard, -1, 3), S(7.5f, Mender, -1, 2), S(11.0f, Runner, -1, 6)),
                W(S(0.3f, Shade, -1, 6), S(3.8f, Imp, -1, 5), S(10.2f, Monk, -1, 2)),
                W(S(0.3f, Drummer, -1, 2), S(4.0f, Sprinter, -1, 6), S(10.2f, TideWalker, -1, 4)),
                W(S(0.3f, Monk, -1, 2), S(4.2f, RuneGuard, -1, 3), S(11.0f, StarStepper, -1, 5)),
                W(S(0.3f, Elite, 1), S(2.0f, Elite, 4), S(6.5f, Mender, 2), S(11.8f, TideWalker, -1, 4)),
                W(S(0.3f, StarStepper, -1, 5), S(4.5f, Drummer, -1, 2), S(10.5f, Bulwark, -1, 3)),
                W(S(0.3f, Elite, 1), S(2.0f, Elite, 4), S(6.5f, RuneGuard, 2), S(8.5f, Monk, 3), S(12.2f, TideWalker, -1, 5)),
                W(S(0.3f, Bulwark, 1), S(1.5f, Bulwark, 4), S(5.5f, Warden, 2), S(11.5f, Warden, 3)),
                Boss(BossLeviathan, S(2.0f, TideWalker, -1, 3), S(9.5f, BossStar, 1), S(17.5f, RuneGuard, 4), S(24.5f, TideWalker, -1, 3))
            ).Tide(1, 1, 4, 1).Nexus(0, 1, 5, 1).Inkwell(2, 1).Stele(3, 0, Mirror, 2));
        }
    }
}
