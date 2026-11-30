using System.Collections.Generic;
using static InkLine.EnemyId;
using static InkLine.CardId;

namespace InkLine
{
    // 第十七章 · 昆仑：新字「镜」、新秘卷「惊鸿镜」（镜+雷）、新兵「符卫」、章底首领「玄镜仙官」。
    // 极致省字节奏：整章仅开放「镜」一枚单字，专注打磨斜向折射与侧翼破镜阵眼的走位配合。
    public static partial class StageCatalog
    {
        static void Chapter17(List<Plan> s)
        {
            // 17-1 玉阶：给「镜」，符卫携金符盾护阵登场，斜折射镜影弹双路破盾震晕。
            s.Add(P("玉阶", G("XXXXXX", "XXXXXX", ".XXXX."),
                W(S(0.3f, RuneGuard, 2), S(2.8f, Runner, -1, 5), S(7.5f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 1), S(1.4f, RuneGuard, 4), S(5.2f, Strafer, -1, 5), S(9.2f, Sprinter, -1, 4)),
                W(S(0.3f, Drummer, 2), S(1.2f, RuneGuard, 3), S(5.2f, Imp, -1, 4), S(9.2f, Shade, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Bulwark, 4), S(5.2f, RuneGuard, -1, 2), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.4f, Elite, 4), S(5.2f, Monk, 2), S(9.2f, Imp, -1, 4)),
                W(S(0.3f, RuneGuard, -1, 3), S(4.0f, Warden, -1, 2), S(8.4f, Elite, -1, 3))
            ).Give(Mirror).Inkwell(2, 1).Crystal(0, 2));

            // 17-2 琼林：古碑预刻二星「雷」，引导凑出新秘卷「惊鸿镜」（镜 + 雷）电弧连晕。
            s.Add(P("琼林", G("XX.XXX", "XXXXXX", "XXX.XX"),
                W(S(0.3f, RuneGuard, 1), S(1.2f, RuneGuard, 4), S(4.8f, Swarm, -1, 6), S(8.8f, Runner, -1, 5)),
                W(S(0.3f, Sprinter, -1, 5), S(3.8f, Drummer, 2), S(8.2f, Shade, -1, 5)),
                W(S(0.3f, Bulwark, 2), S(1.2f, RuneGuard, 3), S(5.2f, Splitter, -1, 4), S(9.2f, Imp, -1, 4)),
                W(S(0.3f, Warden, 0), S(1.4f, Warden, 5), S(5.2f, RuneGuard, -1, 2), S(9.2f, Strafer, -1, 5)),
                W(S(0.3f, Elite, 2), S(1.4f, Monk, 3), S(5.2f, Mender, -1, 2), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, RuneGuard, -1, 3), S(4.2f, Drummer, -1, 2), S(8.5f, Elite, -1, 3))
            ).Stele(3, 1, Thunder, 2).Crystal(2, 0));

            // 17-3 冰涧：两侧灵砚夹击，符卫与墨僧双盾并进，先拆符盾震晕整排。
            s.Add(P("冰涧", G("X.XXXX", "XXXXXX", "XXXX.X"),
                W(S(0.3f, RuneGuard, 2), S(1.2f, Monk, 3), S(4.8f, Imp, -1, 4), S(8.8f, Swarm, -1, 6)),
                W(S(0.3f, Bulwark, 1), S(1.4f, Bulwark, 4), S(5.2f, RuneGuard, -1, 2), S(9.2f, Shade, -1, 5)),
                W(S(0.3f, Drummer, 1), S(1.2f, Drummer, 4), S(5.2f, Sprinter, -1, 5), S(9.2f, Runner, -1, 6)),
                W(S(0.3f, Warden, 2), S(1.4f, RuneGuard, 3), S(5.2f, Elite, -1, 3), S(9.2f, Imp, -1, 4)),
                W(S(0.3f, Monk, 1), S(1.2f, Mender, 4), S(5.2f, Splitter, -1, 4), S(9.2f, Strafer, -1, 5)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, RuneGuard, -1, 3), S(8.6f, Warden, -1, 2))
            ).Inkwell(1, 1).Inkwell(4, 1).Crystal(1, 0));

            // 17-4 瑶池：古碑预刻二星「镜」，配合双墨晶宝矿速铺折射火力网。
            s.Add(P("瑶池", G("XXXXXX", ".XXXX.", "XXXXXX"),
                W(S(0.3f, Shade, -1, 6), S(3.6f, RuneGuard, -1, 2), S(8.0f, Runner, -1, 6)),
                W(S(0.3f, Imp, -1, 5), S(3.8f, Drummer, 2), S(8.2f, Swarm, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.4f, Warden, 4), S(5.2f, RuneGuard, 2), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, Monk, 3), S(9.2f, Bulwark, -1, 2)),
                W(S(0.3f, RuneGuard, 1), S(1.2f, RuneGuard, 4), S(5.0f, Imp, -1, 5), S(9.2f, Shade, -1, 5)),
                W(S(0.3f, Monk, -1, 2), S(4.2f, Elite, -1, 3), S(8.5f, Warden, -1, 2))
            ).Stele(2, 1, Mirror, 2).Crystal(0, 1).Crystal(5, 1));

            // 17-5 渊影（小关底）：重战魔尊，成词与惊鸿镜连击轰破渊墨护壁。
            s.Add(P("渊影", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, RuneGuard, -1, 2), S(3.6f, Imp, -1, 4), S(7.8f, Swarm, -1, 6)),
                W(S(0.3f, Bulwark, -1, 2), S(4.2f, Drummer, 2), S(8.5f, Shade, -1, 6)),
                W(S(0.3f, Elite, 1), S(1.5f, Elite, 4), S(5.5f, RuneGuard, -1, 2), S(9.5f, Runner, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, Monk, -1, 2), S(9.5f, Sprinter, -1, 5)),
                Boss(BossAbyss, S(4.8f, RuneGuard, 1), S(9.8f, Drummer, 4), S(14.5f, Imp, -1, 4), S(19.5f, Warden, 2), S(24f, Shade, -1, 5))
            ).Inkwell(2, 1).Inkwell(3, 1));

            // 17-6 寒松：七波攻防，古碑预刻二星「封」，禁绝符卫护阵与污墨童亡语。
            s.Add(P("寒松", G("XXX..X", "XXXXXX", "XXXXXX"),
                W(S(0.3f, RuneGuard, 2), S(1.2f, Imp, -1, 4), S(4.8f, Swarm, -1, 6), S(8.8f, Strafer, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Splitter, -1, 4), S(6.0f, Runner, -1, 6)),
                W(S(0.3f, Drummer, 1), S(1.2f, Monk, 4), S(5.0f, Shade, -1, 6), S(9.2f, RuneGuard, 3)),
                W(S(0.3f, Bulwark, 2), S(1.2f, Bulwark, 3), S(5.2f, Imp, -1, 5), S(9.2f, Elite, -1, 3)),
                W(S(0.3f, RuneGuard, -1, 3), S(4.0f, Sprinter, -1, 5), S(8.8f, Warden, -1, 2)),
                W(S(0.3f, Mender, -1, 2), S(4.2f, Imp, -1, 5), S(8.5f, Shade, -1, 5)),
                W(S(0.3f, Elite, 1), S(1.5f, Elite, 4), S(5.5f, RuneGuard, -1, 3), S(9.5f, Monk, -1, 2))
            ).Stele(1, 1, Seal, 2).Crystal(3, 0).Crystal(4, 0));

            // 17-7 云栈：快攻走廊，鼓吏擂鼓催动惊风与符卫抢滩，底线「护」与「横扫」稳守。
            s.Add(P("云栈", G("XXXX.X", "XXXXXX", "X.XXXX"),
                W(S(0.3f, Drummer, 2), S(1.0f, Sprinter, -1, 5), S(5.0f, Runner, -1, 6), S(9.0f, Swarm, -1, 6)),
                W(S(0.3f, RuneGuard, 1), S(1.2f, RuneGuard, 4), S(5.0f, Imp, -1, 5), S(9.2f, Shade, -1, 5)),
                W(S(0.3f, Elite, 0), S(1.4f, Elite, 5), S(5.2f, Monk, 2), S(9.2f, Strafer, -1, 5)),
                W(S(0.3f, Bulwark, 1), S(1.4f, Warden, 4), S(5.2f, Drummer, -1, 2), S(9.2f, Splitter, -1, 4)),
                W(S(0.3f, Imp, 0, 3), S(1.0f, Imp, 5, 3), S(5.0f, RuneGuard, -1, 3), S(9.2f, Sprinter, -1, 5)),
                W(S(0.3f, Warden, -1, 2), S(4.2f, Mender, -1, 2), S(8.6f, Elite, -1, 3)),
                W(S(0.3f, RuneGuard, 2), S(1.2f, Drummer, 3), S(5.0f, Warden, -1, 2), S(9.0f, Shade, -1, 6))
            ).Stele(2, 0, Guard, 2).Inkwell(3, 1).Crystal(4, 0));

            // 17-8 悬圃：昆仑山门检阅，双灵砚加持四星「镜」满屏斜向弹幕。
            s.Add(P("悬圃", G("XX.XXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, RuneGuard, 1), S(1.0f, RuneGuard, 4), S(4.8f, Drummer, 2), S(9.5f, Swarm, -1, 6)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.5f, Imp, -1, 5), S(10.0f, Shade, -1, 6)),
                W(S(0.3f, Bulwark, 2), S(1.2f, Monk, 3), S(5.5f, RuneGuard, -1, 3), S(10.0f, Runner, -1, 6)),
                W(S(0.3f, Elite, 0), S(1.5f, Elite, 5), S(5.5f, Mender, 2), S(10.2f, Splitter, -1, 4)),
                W(S(0.3f, Shade, -1, 6), S(4.2f, Drummer, -1, 2), S(9.2f, Warden, -1, 2)),
                W(S(0.3f, Bulwark, -1, 3), S(4.2f, RuneGuard, -1, 3), S(8.8f, Elite, -1, 3)),
                W(S(0.3f, Warden, 2), S(1.0f, Monk, 3), S(4.5f, Imp, -1, 5), S(8.5f, RuneGuard, -1, 2))
            ).Crystal(2, 0).Inkwell(1, 1).Inkwell(4, 1));

            // 17-9 昆仑（章底）：玄镜仙官立起玄冰宝镜，滑炮或借「镜」折射击碎破镜阵眼反噬重创！
            s.Add(P("昆仑", G("XXXXXX", "XXXXXX", "XXXXXX"),
                W(S(0.3f, RuneGuard, -1, 3), S(3.6f, Sprinter, -1, 5), S(7.5f, Mender, -1, 2), S(11.0f, Runner, -1, 6)),
                W(S(0.3f, Shade, -1, 6), S(3.8f, Imp, -1, 5), S(10.2f, Monk, -1, 2)),
                W(S(0.3f, Drummer, -1, 2), S(4.0f, RuneGuard, -1, 3), S(10.2f, Strafer, -1, 5)),
                W(S(0.3f, Warden, 1), S(1.5f, Warden, 4), S(5.8f, Shade, -1, 6), S(11.0f, Imp, -1, 5)),
                W(S(0.3f, Elite, 1), S(2.0f, Elite, 4), S(6.5f, Monk, 2), S(11.5f, RuneGuard, -1, 3)),
                W(S(0.3f, Sprinter, -1, 5), S(4.5f, Drummer, -1, 2), S(10.2f, Splitter, -1, 4)),
                W(S(0.3f, Bulwark, 1), S(1.6f, Bulwark, 4), S(6.0f, Mender, 2), S(11.5f, Imp, -1, 5)),
                W(S(0.3f, Warden, 2), S(1.5f, Warden, 3), S(5.5f, RuneGuard, -1, 3), S(11.0f, Elite, -1, 2)),
                Boss(BossMirror, S(2.0f, RuneGuard, -1, 2), S(9.0f, BossJudge, 1), S(17.0f, Warden, 4), S(24.0f, Drummer, -1, 2))
            ).Inkwell(2, 1).Inkwell(3, 1).Stele(1, 0, Mirror, 2).Stele(4, 0, Thunder, 2));
        }
    }
}
