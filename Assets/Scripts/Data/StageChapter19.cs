using System.Collections.Generic;
using static InkLine.EnemyId;
using static InkLine.CardId;

namespace InkLine
{
    // 第十九章 · 天阙（压轴终章）：
    // 开放唯一终章成词「天罚」（天 + 罚）及三字诀「九霄神雷」（天 + 罚 + 雷），
    // 全明星精英怪群汇聚灵砚、墨晶、古碑与星璇共鸣棋盘，19-9 迎战终极首领「昊天墨圣」，通关解锁第 7 道具槽！
    public static partial class StageCatalog
    {
        static void Chapter19(List<Plan> s)
        {
            // 19-1 南天门：给终章成词「天」「罚」，紫金天雷巨剑劈碎符卫金盾并十字落雷清场！
            s.Add(P("南天门", G("XXXXXX", "XXXXXX", ".XXXX."),
                W(S(0.3f, RuneGuard, 2), S(1.4f, StarStepper, -1, 4), S(5.5f, Runner, -1, 5), S(9.2f, Swarm, -1, 6)),
                W(S(0.3f, Bulwark, 1), S(1.4f, Bulwark, 4), S(5.2f, Imp, -1, 4), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Drummer, 2), S(1.2f, Monk, 3), S(5.2f, StarStepper, -1, 4), S(9.2f, Shade, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.2f, RuneGuard, -1, 2), S(9.2f, Strafer, -1, 5)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, Mender, -1, 2), S(9.2f, StarStepper, -1, 5)),
                W(S(0.3f, RuneGuard, -1, 3), S(4.2f, Warden, -1, 2), S(8.6f, Elite, -1, 3))
            ).Give(Tian, Fa).Inkwell(2, 1).Crystal(0, 2));

            // 19-2 雷池：古碑预刻二星「雷」，同列凑齐「天 + 罚 + 雷」觉醒三字诀「九霄神雷」留紫电雷池！
            s.Add(P("雷池", G("XX.XXX", "XXXXXX", "XXX.XX"),
                W(S(0.3f, StarStepper, -1, 4), S(3.6f, RuneGuard, 2), S(8.0f, Swarm, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.4f, Monk, 4), S(5.2f, Imp, -1, 5), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Drummer, 2), S(1.2f, Bulwark, 3), S(5.2f, Splitter, -1, 4), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, StarStepper, -1, 5), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, RuneGuard, 1), S(1.4f, RuneGuard, 4), S(5.2f, Mender, -1, 2), S(9.2f, Warden, -1, 2)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, StarStepper, -1, 5), S(8.6f, Elite, -1, 3))
            ).Stele(3, 0, Thunder, 2).Inkwell(3, 1).Crystal(2, 0));

            // 19-3 金阙：星璇共鸣配灵砚，天罚雷剑与惊鸿镜双路交织。
            s.Add(P("金阙", G("X.XXXX", "XXXXXX", "XXXX.X"),
                W(S(0.3f, RuneGuard, 1), S(1.2f, RuneGuard, 4), S(5.0f, StarStepper, -1, 4), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, Drummer, 2), S(1.2f, Drummer, 3), S(5.2f, Sprinter, -1, 5), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.4f, Monk, 4), S(5.2f, Shade, -1, 6), S(9.2f, Imp, -1, 5)),
                W(S(0.3f, Bulwark, 2), S(1.4f, Bulwark, 3), S(5.2f, Elite, -1, 3), S(9.2f, StarStepper, -1, 5)),
                W(S(0.3f, Monk, 0), S(1.4f, Mender, 5), S(5.2f, RuneGuard, -1, 3), S(9.2f, Strafer, -1, 5)),
                W(S(0.3f, Warden, -1, 2), S(4.2f, StarStepper, -1, 5), S(8.6f, Elite, -1, 3))
            ).Nexus(1, 1, 4, 1).Inkwell(2, 1).Crystal(1, 0));

            // 19-4 瑶台：双墨晶宝矿助阵，古碑预刻二星「护」稳守快攻狂潮。
            s.Add(P("瑶台", G("XXXXXX", ".XXXX.", "XXXXXX"),
                W(S(0.3f, StarStepper, -1, 5), S(3.5f, Imp, -1, 5), S(7.8f, Runner, -1, 6)),
                W(S(0.3f, Drummer, 1), S(1.0f, Drummer, 4), S(5.0f, Shade, -1, 6), S(9.2f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 2), S(1.2f, Monk, 3), S(5.2f, StarStepper, -1, 5), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Warden, 0), S(1.4f, Warden, 5), S(5.2f, Splitter, -1, 4), S(9.2f, Bulwark, -1, 3)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, Imp, -1, 5), S(9.2f, RuneGuard, -1, 3)),
                W(S(0.3f, Monk, -1, 2), S(4.2f, StarStepper, -1, 5), S(8.6f, Elite, -1, 3))
            ).Stele(2, 0, Guard, 2).Crystal(0, 1).Crystal(5, 1).Inkwell(3, 1));

            // 19-5 司命殿（小关底）：重战司命星君，天罚十字落雷连人带坠星一并劈碎！
            s.Add(P("司命殿", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, StarStepper, -1, 5), S(3.6f, RuneGuard, 2), S(7.8f, Swarm, -1, 6)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, Monk, 3), S(8.5f, Shade, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.5f, Elite, 4), S(5.5f, Imp, -1, 5), S(9.5f, Runner, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, Drummer, -1, 2), S(9.5f, StarStepper, -1, 5)),
                Boss(BossStar, S(4.8f, RuneGuard, 1), S(9.8f, StarStepper, -1, 4), S(14.5f, Monk, 4), S(19.5f, Warden, 2), S(24f, Shade, -1, 5))
            ).Nexus(1, 1, 4, 1).Inkwell(2, 1).Inkwell(3, 1));

            // 19-6 紫霄：七波天兵压境，古碑预刻二星「天」，快速成型天罚主炮列。
            s.Add(P("紫霄", G("XXX..X", "XXXXXX", "XXXXXX"),
                W(S(0.3f, StarStepper, -1, 5), S(3.8f, Imp, -1, 5), S(8.5f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 1), S(1.2f, RuneGuard, 4), S(5.0f, Drummer, 2), S(9.0f, Strafer, -1, 5)),
                W(S(0.3f, Warden, 2), S(1.4f, Monk, 3), S(5.2f, StarStepper, -1, 5), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Bulwark, 0), S(1.4f, Bulwark, 5), S(5.2f, Splitter, -1, 4), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, StarStepper, -1, 5), S(9.2f, Imp, -1, 5)),
                W(S(0.3f, Mender, -1, 2), S(4.2f, RuneGuard, -1, 3), S(8.6f, Sprinter, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, Bulwark, -1, 2), S(9.5f, Elite, -1, 3))
            ).Stele(2, 1, Tian, 2).Crystal(3, 0).Crystal(4, 0));

            // 19-7 凌霄阶：星璇双桥配灵砚，破军星陨与九霄神雷同场轰鸣。
            s.Add(P("凌霄阶", G("XXXX.X", "XXXXXX", "X.XXXX"),
                W(S(0.3f, Drummer, 1), S(1.0f, Drummer, 4), S(4.8f, StarStepper, -1, 5), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 2), S(1.4f, Monk, 3), S(5.2f, Imp, -1, 5), S(9.2f, Shade, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, Warden, 2), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Bulwark, 1), S(1.4f, Bulwark, 4), S(5.2f, StarStepper, -1, 5), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Imp, 0, 3), S(1.0f, Imp, 5, 3), S(5.0f, RuneGuard, -1, 3), S(9.2f, Mender, -1, 2)),
                W(S(0.3f, Warden, -1, 2), S(4.2f, Monk, -1, 2), S(8.6f, Elite, -1, 3)),
                W(S(0.3f, RuneGuard, 2), S(1.2f, StarStepper, -1, 5), S(5.2f, Warden, -1, 2), S(9.2f, Bulwark, -1, 3))
            ).Nexus(0, 1, 5, 1).Inkwell(2, 1).Inkwell(3, 1).Crystal(4, 0));

            // 19-8 混沌池：终章门前总决战，全兵种精锐尽出。
            s.Add(P("混沌池", G("XX.XXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, RuneGuard, 1), S(1.0f, Monk, 4), S(4.8f, StarStepper, -1, 5), S(9.5f, Swarm, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, Drummer, -1, 2), S(10.0f, Shade, -1, 6)),
                W(S(0.3f, Bulwark, 2), S(1.2f, Mender, 3), S(5.5f, Imp, -1, 5), S(10.0f, Runner, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.5f, Elite, 5), S(5.5f, RuneGuard, 2), S(6.4f, Drummer, 3), S(10.5f, StarStepper, -1, 5)),
                W(S(0.3f, Shade, -1, 6), S(4.2f, Imp, -1, 5), S(9.5f, Warden, -1, 2)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, RuneGuard, -1, 3), S(8.8f, Elite, -1, 3)),
                W(S(0.3f, Warden, 2), S(1.0f, Monk, 3), S(4.5f, StarStepper, -1, 5), S(8.5f, Bulwark, -1, 3))
            ).Nexus(1, 1, 4, 1).Inkwell(3, 1).Crystal(2, 0));

            // 19-9 天阙（终极决战）：昊天墨圣携玄镜仙官临世！轰碎三枚天劫星印破劫反噬并触发全炮狂暴连射！
            s.Add(P("天阙", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, StarStepper, -1, 5), S(3.5f, RuneGuard, -1, 3), S(7.5f, Mender, -1, 2), S(11.0f, Runner, -1, 6)),
                W(S(0.3f, Shade, -1, 6), S(3.8f, Imp, -1, 5), S(10.2f, Monk, -1, 2)),
                W(S(0.3f, Drummer, -1, 2), S(4.0f, Sprinter, -1, 6), S(10.2f, StarStepper, -1, 5)),
                W(S(0.3f, Monk, -1, 2), S(4.2f, RuneGuard, -1, 3), S(11.0f, Shade, -1, 6)),
                W(S(0.3f, Elite, 1), S(2.0f, Elite, 4), S(6.5f, Mender, 2), S(11.8f, Imp, -1, 5)),
                W(S(0.3f, StarStepper, -1, 6), S(4.5f, Drummer, -1, 2), S(10.5f, Bulwark, -1, 3)),
                W(S(0.3f, Elite, 1), S(2.0f, Elite, 4), S(6.5f, RuneGuard, 2), S(8.5f, Monk, 3), S(12.2f, StarStepper, -1, 5)),
                W(S(0.3f, Bulwark, 1), S(1.5f, Bulwark, 4), S(5.5f, Warden, 2), S(11.5f, Warden, 3)),
                Boss(BossCelestial, S(2.0f, RuneGuard, -1, 2), S(9.5f, BossMirror, 1), S(17.5f, Warden, 4), S(24.5f, StarStepper, -1, 4))
            ).Nexus(1, 1, 4, 1).Inkwell(2, 1).Inkwell(3, 1).Stele(0, 0, Guard, 2).Stele(5, 0, Seal, 2));
        }
    }
}
