using System.Collections.Generic;
using static InkLine.EnemyId;
using static InkLine.CardId;

namespace InkLine
{
    // 第十八章 · 星河（零新字纯盘面革新章）：
    // 不增加任何新单字，推出活棋盘「星璇共鸣格」（成对双列同步齐射星璇幻弹）与旧字三字诀「破军星陨」（金+破+重），
    // 新兵「踏星卫」半血瞬步换列，章底首领「司命星君」召落坠星靶标。
    public static partial class StageCatalog
    {
        static void Chapter18(List<Plan> s)
        {
            // 18-1 星渡：踏星卫初登场，左右成对星璇共鸣格（1列与4列）双路齐射封锁瞬步！
            s.Add(P("星渡", G("XXXXXX", "XXXXXX", ".XXXX."),
                W(S(0.3f, StarStepper, -1, 4), S(3.4f, Runner, -1, 5), S(7.8f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 2), S(1.4f, StarStepper, -1, 4), S(5.5f, Strafer, -1, 5), S(9.2f, Sprinter, -1, 4)),
                W(S(0.3f, Drummer, 1), S(1.4f, Monk, 4), S(5.2f, StarStepper, -1, 4), S(9.2f, Shade, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Bulwark, 4), S(5.2f, Imp, -1, 4), S(9.2f, StarStepper, -1, 4)),
                W(S(0.3f, Elite, 2), S(1.4f, Elite, 3), S(5.2f, RuneGuard, -1, 2), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, StarStepper, -1, 5), S(4.0f, Warden, -1, 2), S(8.4f, Elite, -1, 3))
            ).Nexus(1, 1, 4, 1).Crystal(0, 2));

            // 18-2 璇玑：古碑预刻「金」与「破」，引导凑出旧字新三字诀「破军星陨」（金 + 破 + 重）！
            s.Add(P("璇玑", G("XX.XXX", "XXXXXX", "XXX.XX"),
                W(S(0.3f, Bulwark, 2), S(1.0f, Bulwark, 3), S(4.8f, StarStepper, -1, 4), S(8.8f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 1), S(1.4f, RuneGuard, 4), S(5.2f, Drummer, 2), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.4f, Monk, 4), S(5.2f, StarStepper, -1, 4), S(9.2f, Shade, -1, 5)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, Bulwark, -1, 2), S(9.2f, Imp, -1, 4)),
                W(S(0.3f, StarStepper, -1, 5), S(4.2f, Mender, -1, 2), S(8.8f, Splitter, -1, 4)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, Warden, -1, 2), S(8.6f, Elite, -1, 3))
            ).Stele(2, 2, Gold, 2).Stele(2, 1, Break, 2).Crystal(2, 0));

            // 18-3 银汉：外侧双星璇共鸣格（0列与5列）横跨全场，边列守备永不漏掉踏星卫。
            s.Add(P("银汉", G("X.XXXX", "XXXXXX", "XXXX.X"),
                W(S(0.3f, StarStepper, 0, 3), S(1.0f, StarStepper, 5, 3), S(5.0f, Runner, -1, 6), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, Drummer, 2), S(1.2f, RuneGuard, 3), S(5.2f, Shade, -1, 6), S(9.2f, Imp, -1, 4)),
                W(S(0.3f, Warden, 1), S(1.4f, Warden, 4), S(5.2f, StarStepper, -1, 5), S(9.2f, Strafer, -1, 5)),
                W(S(0.3f, Bulwark, 2), S(1.4f, Monk, 3), S(5.2f, Elite, -1, 3), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, RuneGuard, 0), S(1.2f, RuneGuard, 5), S(5.2f, StarStepper, -1, 5), S(9.2f, Mender, -1, 2)),
                W(S(0.3f, StarStepper, -1, 5), S(4.2f, Drummer, -1, 2), S(8.6f, Warden, -1, 2))
            ).Nexus(0, 1, 5, 1).Inkwell(2, 1).Crystal(1, 0));

            // 18-4 紫微：中枢双灵砚配双星璇，四星词条借星璇共鸣化作双倍弹幕风暴。
            s.Add(P("紫微", G("XXXXXX", ".XXXX.", "XXXXXX"),
                W(S(0.3f, Shade, -1, 6), S(3.6f, StarStepper, -1, 4), S(8.0f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 1), S(1.4f, RuneGuard, 4), S(5.2f, Imp, -1, 4), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Monk, 2), S(1.2f, Drummer, 3), S(5.2f, StarStepper, -1, 5), S(9.2f, Splitter, -1, 4)),
                W(S(0.3f, Warden, 1), S(1.4f, Warden, 4), S(5.2f, Bulwark, -1, 3), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, StarStepper, -1, 5), S(9.2f, Shade, -1, 5)),
                W(S(0.3f, RuneGuard, -1, 3), S(4.2f, Elite, -1, 3), S(8.6f, Warden, -1, 2))
            ).Nexus(1, 2, 4, 2).Inkwell(2, 1).Inkwell(3, 1).Crystal(0, 1));

            // 18-5 镜台（小关底）：重战玄镜仙官，利用左右星璇共鸣无需挪炮即可远程轰碎侧翼破镜阵眼！
            s.Add(P("镜台", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, StarStepper, -1, 4), S(3.6f, RuneGuard, 2), S(7.8f, Swarm, -1, 6)),
                W(S(0.3f, Bulwark, -1, 2), S(4.2f, Monk, 3), S(8.5f, Shade, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.5f, Elite, 4), S(5.5f, StarStepper, -1, 5), S(9.5f, Runner, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, Drummer, -1, 2), S(9.5f, Imp, -1, 4)),
                Boss(BossMirror, S(4.8f, StarStepper, -1, 4), S(9.8f, RuneGuard, 1), S(14.5f, Monk, 4), S(19.5f, Warden, 2), S(24f, Shade, -1, 5))
            ).Nexus(0, 1, 5, 1).Inkwell(2, 1).Inkwell(3, 1));

            // 18-6 织女：斜对角星璇桥接，古碑预刻二星「封」，锁死踏星卫瞬步与符卫护阵。
            s.Add(P("织女", G("XXX..X", "XXXXXX", "XXXXXX"),
                W(S(0.3f, StarStepper, -1, 5), S(3.6f, Imp, -1, 4), S(8.0f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 1), S(1.2f, RuneGuard, 4), S(5.0f, Drummer, 2), S(9.2f, Strafer, -1, 5)),
                W(S(0.3f, Warden, 2), S(1.4f, Monk, 3), S(5.2f, StarStepper, -1, 5), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Bulwark, 0), S(1.4f, Bulwark, 5), S(5.2f, Splitter, -1, 4), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, StarStepper, -1, 5), S(9.2f, Imp, -1, 5)),
                W(S(0.3f, Mender, -1, 2), S(4.2f, RuneGuard, -1, 3), S(8.6f, Sprinter, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, Drummer, -1, 2), S(9.5f, Elite, -1, 3))
            ).Nexus(1, 0, 4, 2).Stele(2, 1, Seal, 2).Crystal(3, 0));

            // 18-7 天枢：三枚星璇连环共鸣，破晶开格后火力轮转席卷六列。
            s.Add(P("天枢", G("XXXX.X", "XXXXXX", "X.XXXX"),
                W(S(0.3f, Drummer, 2), S(1.0f, StarStepper, -1, 5), S(5.0f, Swarm, -1, 6), S(9.0f, Bulwark, -1, 2)),
                W(S(0.3f, RuneGuard, 1), S(1.4f, Warden, 4), S(5.5f, Runner, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.0f, Shade, -1, 6), S(9.2f, Monk, 3)),
                W(S(0.3f, StarStepper, 0, 3), S(1.0f, StarStepper, 5, 3), S(5.2f, Imp, -1, 5), S(9.2f, Warden, 2)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, Drummer, -1, 2), S(8.8f, Sprinter, -1, 5)),
                W(S(0.3f, Mender, -1, 2), S(4.2f, RuneGuard, -1, 3), S(8.5f, Splitter, -1, 4)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, StarStepper, -1, 5), S(9.5f, Elite, -1, 3))
            ).Nexus(0, 1, 2, 1, 5, 1).Inkwell(3, 1).Crystal(4, 0));

            // 18-8 北辰：司命殿前精英阵列，踏星卫、符卫、镇守与墨尊轮番冲击。
            s.Add(P("北辰", G("XX.XXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, StarStepper, -1, 5), S(3.8f, RuneGuard, -1, 2), S(8.5f, Swarm, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, Drummer, -1, 2), S(10.0f, Shade, -1, 6)),
                W(S(0.3f, Bulwark, 2), S(1.2f, Monk, 3), S(5.5f, StarStepper, -1, 5), S(10.0f, Imp, -1, 5)),
                W(S(0.3f, Elite, 0), S(1.5f, Elite, 5), S(5.5f, Mender, 2), S(10.2f, Runner, -1, 6)),
                W(S(0.3f, RuneGuard, 1), S(1.2f, RuneGuard, 4), S(5.2f, StarStepper, -1, 5), S(9.5f, Warden, -1, 2)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, Drummer, -1, 2), S(8.8f, Elite, -1, 3)),
                W(S(0.3f, Warden, 2), S(1.0f, Monk, 3), S(4.5f, StarStepper, -1, 5), S(8.5f, RuneGuard, -1, 2))
            ).Nexus(1, 1, 4, 1).Inkwell(3, 1).Crystal(2, 0));

            // 18-9 星河（章底）：司命星君携魔尊降临，双星璇共鸣助你跨列射碎坠星、反噬星君爆金！
            s.Add(P("星河", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, StarStepper, -1, 5), S(3.6f, RuneGuard, -1, 2), S(7.5f, Mender, -1, 2), S(11.0f, Runner, -1, 6)),
                W(S(0.3f, Shade, -1, 6), S(3.8f, Imp, -1, 5), S(10.2f, Monk, -1, 2)),
                W(S(0.3f, Drummer, -1, 2), S(4.0f, StarStepper, -1, 6), S(10.2f, Sprinter, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.8f, RuneGuard, -1, 3), S(11.0f, Shade, -1, 6)),
                W(S(0.3f, Elite, 1), S(2.0f, Elite, 4), S(6.5f, Monk, 2), S(11.5f, StarStepper, -1, 5)),
                W(S(0.3f, Bulwark, 1), S(1.6f, Bulwark, 4), S(6.0f, Drummer, 2), S(11.5f, Imp, -1, 5)),
                W(S(0.3f, StarStepper, -1, 6), S(4.5f, Mender, -1, 2), S(10.5f, Elite, -1, 3)),
                W(S(0.3f, Warden, 2), S(1.5f, Warden, 3), S(5.5f, RuneGuard, -1, 3), S(11.0f, Bulwark, -1, 2)),
                Boss(BossStar, S(2.0f, StarStepper, -1, 4), S(9.5f, BossAbyss, 4), S(17.5f, RuneGuard, -1, 2), S(24.5f, Drummer, -1, 2))
            ).Nexus(1, 1, 4, 1).Inkwell(2, 1).Inkwell(3, 1).Stele(0, 0, Mirror, 2).Stele(5, 0, Gold, 2));
        }
    }
}
