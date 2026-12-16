using System;
using System.Collections.Generic;
using UnityEngine;

namespace InkLine
{
    public readonly struct SpawnSpec
    {
        public readonly float Time;
        public readonly EnemyId Id;
        public readonly int Column;
        public readonly int Count;

        public SpawnSpec(float time, EnemyId id, int column = -1, int count = 1)
        {
            Time = time;
            Id = id;
            Column = column;
            Count = count;
        }
    }

    public sealed class WaveDef
    {
        public readonly float Duration;
        public readonly SpawnSpec[] Spawns;

        public WaveDef(float duration, params SpawnSpec[] spawns)
        {
            Duration = duration;
            Spawns = spawns;
        }
    }

    public sealed class StageDef
    {
        public int Index;
        public int Chapter;
        public int Slot;
        public string Title;
        public string Name;

        // 格子形状。一行一个字符串，从第一排往上；'X' 开、'.' 关，左到右对应第 0~5 列。
        // 每关手写，不要求比上一关多 —— 位置换一换，同样的字就得换一种摆法。
        public string[] Mask;

        public CardId[] Pool;
        public WaveDef[] Waves;
        // 和 Waves 一一对应的实际出怪只数：已经乘过密度和章节折扣，并按每波的密度（最后一波最密）摊过。
        // 战斗刷怪和 Price 都读它，避免两处各算一遍。
        public int[][] Bodies;
        public bool TeachDraft;
        public bool TeachStar;
        // 这一关新给的字。抽牌时加权，保证第一次就抽得到。
        public CardId[] Fresh;
        public float Hp = 1f;
        public bool Finale;
        public bool Mini;
        public int StaminaCost = GameConstants.StaminaPerStage;
        // 活动关的档位，主线关是 -1。活动关不掉墨、不出墨箱，每波按钱袋给利息。
        public int EventTier = -1;
        public bool Event => EventTier >= 0;
        // 无尽模式。血量逐波往上走，WaveHp 和 Waves 一一对应，乘在 Hp 上；主线和活动关是 null。
        public bool Endless;
        public float[] WaveHp;

        public float HpAt(int wave) =>
            WaveHp != null && wave >= 0 && wave < WaveHp.Length ? Hp * WaveHp[wave] : Hp;

        // 金币掉落的逐波倍率，只有无尽填。为 null 时金币和墨一样按 EnemyCatalog.DropMul 走。
        public float[] WaveGold;

        public float GoldAt(int wave) =>
            WaveGold != null && wave >= 0 && wave < WaveGold.Length
                ? WaveGold[wave] : EnemyCatalog.DropMul(HpAt(wave));

        // 下面几张逐波表只有闯波类（无尽、每日残局）填，null 都当「没有」。
        // 移速倍率；魔气护体的整数百分比；魔化莲池盖上多少（0~1）；第一排以外该开几格。
        public float[] WaveSpeed;
        public int[] WaveWard;
        public float[] WaveDark;
        public int[] WaveCells;

        static int Clip(int wave, int len) => Mathf.Clamp(wave, 0, len - 1);

        public float SpeedAt(int wave) =>
            WaveSpeed != null && WaveSpeed.Length > 0 ? WaveSpeed[Clip(wave, WaveSpeed.Length)] : 1f;

        public int WardPercentAt(int wave) =>
            WaveWard != null && WaveWard.Length > 0 ? WaveWard[Clip(wave, WaveWard.Length)] : 0;

        public float DarkAt(int wave) =>
            WaveDark != null && WaveDark.Length > 0 ? WaveDark[Clip(wave, WaveDark.Length)] : 0f;

        // 这一波（从 0 数）进场时喊「魔气入侵」，-1 不喊。
        public int DarkShout = -1;

        // 每日残局：全服同一套波次、同一个开局盘面。不上榜。
        public bool Daily;
        public int DailyDay;
        public PresetGlyph[] Preset;
        // 今天停用、不进字池的字，只拿来给开局页写明。
        public CardId[] Banned;

        // 精英：已三星的关再打一遍，血更厚、一部分怪带魔化词缀。
        public bool Hard;
        // 杂兵带魔化词缀的概率；关底在精英里一律魔化。
        public float DemonChance;

        // 本局词缀。无尽按周换，每日残局按天换；主线是 null。
        public StageRule Rule;
        // 十一、十二章：开局只留 Mask 里那几格，其余靠改装里的铲子挖。
        public bool Dig;
        // 百鬼狂潮：限时爽刷割草模式，开局满盘 + 灵砚四星格 + 压轴不倒金翁喷金箔。
        public bool Frenzy;
        // 无尽破阵直通：开局跳过的波数（0 表示从第 1 波起打）及折算补发的灵墨、金币与已抽牌次数。
        public int StartWave;
        public int StartInk;
        public int StartGoldBonus;
        public int StartDraftCount;
        // 活棋盘地形格（灵砚四星格 / 墨晶宝矿格 / 古碑格），null 表示全普通格。
        public CellTerrain[,] Terrain;

        public CellTerrain TerrainAt(int col, int row) =>
            Terrain != null && col >= 0 && col < Terrain.GetLength(0) && row >= 0 && row < Terrain.GetLength(1)
                ? Terrain[col, row]
                : CellTerrain.None;

        // 战场底图，空着按章节取。
        public string Backdrop;

        // 这一关的钱袋，全部在 Build 里按波次表算好。
        // KillGold 是击杀赏金总和；GoldPurse 再加上黄箱的期望值，改装定价按它走。
        public int KillGold;
        public int GoldPurse;
        // 整关打完大约掉多少墨。掉落跟着怪走，这里只是把波次表加了一遍当统计用
        // ——宝箱定价、结算页和校验脚本读它，它不再反过来决定每只怪掉多少。
        public int InkBudget;
        public int ChestGold;
        public int ChestInk;
        public int DraftFirst = GameConstants.FirstDraftCost;
        // 小数。由 Price 按目标抽牌数反推，凑整会让曲线一下差出好几次抽牌。
        public float DraftStep = GameConstants.DraftCostStep;
        // 第 n 次抽牌再加 DraftCurve·n²。只有无尽用，主线是 0。
        public float DraftCurve;

        public int DraftCostAt(int n) => Mathf.RoundToInt(DraftFirst + n * DraftStep + n * n * DraftCurve);

        public int OpenRows => Mask.Length;

        public bool CellOpen(int col, int row)
        {
            if (row < 0 || row >= Mask.Length || col < 0 || col >= Mask[row].Length) return false;
            return Mask[row][col] == 'X';
        }

        public int OpenCount
        {
            get
            {
                int n = 0;
                for (int r = 0; r < GameConstants.Rows; r++)
                for (int c = 0; c < GameConstants.Columns; c++)
                    if (CellOpen(c, r)) n++;
                return n;
            }
        }

        // 最后一波里有 boss 才算有关底。
        public bool HasBoss => Waves != null && Waves.Length > 0 && BossWave(Waves.Length - 1);

        public bool BossWave(int wave)
        {
            if (Waves == null || wave < 0 || wave >= Waves.Length) return false;
            SpawnSpec[] list = Waves[wave].Spawns;
            for (int i = 0; i < list.Length; i++)
                if (EnemyIds.IsBoss(list[i].Id)) return true;
            return false;
        }

        // 浅拷贝：波次表、字池这些数组和原关共用，拷贝出来只改标量。
        public StageDef Clone() => (StageDef)MemberwiseClone();
    }

    public static partial class StageCatalog
    {
        public static readonly string[] ChapterNames =
        {
            "草地", "土路", "石院", "沙漠", "森林", "河滩", "雪原", "火山", "竹林", "古寺", "墨窟", "地宫", "云海", "冥河", "魔城", "墨渊", "昆仑", "星河", "天阙", "墨海", "藏经", "太初"
        };

        public static string ChapterLabel(int chapter) => "第" + GameConstants.ChapterName(chapter) + "章";

        // 十三章云海、十四章冥河、十五章魔城、十六章墨渊各有自己的底图。
        public static string BattleBackdrop(int chapter) =>
            "Bg/battle_bg_" + (Mathf.Clamp(chapter, 0, GameConstants.Chapters - 1) + 1);

        // 章底数。章内每关再加 5%，章底额外 ×1.15。
        // 格子逐章慢开、第三排留给以后的章节，前几章盘面小，血量跟着压低；后面靠星级、词条和道具补上差距。
        // 第二幕（九、十章）第三排整排开满，火力上一个台阶，血量跟着抬。
        // 十一、十二章开局格子少。出怪血按字卡升到 9、10 级来定，升满的人比第十章略紧，没升的人明显吃力。
        // 十三～十六章多出来的血在 ChapterLateHp，不进掉落。
        static readonly float[] ChapterHp = { 1.15f, 1.3f, 1.52f, 1.76f, 1.85f, 2.2f, 2.5f, 2.8f, 3.1f, 3.5f, 3.75f, 4.0f, 4.3f, 4.6f, 4.95f, 5.35f, 5.55f, 5.75f, 5.95f, 6.15f, 6.35f, 6.55f };
        const float SlotHpStep = 0.05f;
        const float FinaleHp = 1.15f;

        public static float HpOf(int chapter, int slot, bool finale)
        {
            float c = ChapterHp[Mathf.Clamp(chapter, 0, ChapterHp.Length - 1)];
            return c * (1f + SlotHpStep * slot) * (finale ? FinaleHp : 1f);
        }

        // 怪的移速章节系数。前两章格子少、字少，怪慢一点玩家才来得及看清字在干什么。
        static readonly float[] ChapterSpeed = { 0.75f, 0.85f, 0.92f, 1f, 1f, 1.04f, 1.07f, 1.1f, 1.12f, 1.14f, 1.16f, 1.18f, 1.20f, 1.22f, 1.24f, 1.26f, 1.27f, 1.28f, 1.29f, 1.30f, 1.31f, 1.32f };

        public static float SpeedOf(int chapter) =>
            ChapterSpeed[Mathf.Clamp(chapter, 0, ChapterSpeed.Length - 1)];

        // 每只怪掉墨的章节系数，把每章首通的墨收入钉在锻造和道具定价对应的那条线上。
        // 前两章一局的怪多、局也长，系数反而要压低；改波次或只数之后跑 check_stages 重新对一遍。
        // 第五章起只数按 ChapterPress 加过。这里把掉墨系数按同一比例收回，多出来的怪不加首通墨。
        // 金币不走这个系数，改装价会跟着只数变贵。
        static readonly float[] ChapterInk = { 1.62f, 0.85f, 1.14f, 1.26f, 1.283f, 0.877f, 0.818f, 0.730f, 0.475f, 0.531f, 0.482f, 0.428f, 0.272f, 0.274f, 0.271f, 0.212f, 0.226f, 0.183f, 0.182f, 0.201f, 0.205f, 0.229f };

        public static float InkOf(int chapter) =>
            ChapterInk[Mathf.Clamp(chapter, 0, ChapterInk.Length - 1)];

        // 后期怪血补强。前四章不动。第五章起逐章抬，每一只怪出生时都乘，前面几波和最后一波一起涨。
        // 只乘在出怪那一下，掉落、关卡定价、boss 表都还按 ChapterHp 算，所以血变厚不多掉墨、不多掉金。
        // 精英吃主线这一份再乘 HardHp。
        // 第十二章出怪血是 4.0×2.30。十三～十九章纳入道具、皮肤与印章期望倍率后稳步抬升斜率。
        static readonly float[] ChapterLateHp = { 1f, 1f, 1f, 1f, 1.12f, 1.24f, 1.36f, 1.50f, 1.66f, 1.84f, 2.06f, 2.30f, 4.4f, 5.6f, 6.8f, 8.2f, 9.8f, 11.4f, 13.2f, 15.2f, 17.4f, 19.8f };

        public static float LateHpOf(StageDef s)
        {
            if (s == null || s.Endless || s.Daily || s.Event || s.Frenzy) return 1f;
            return ChapterLateHp[Mathf.Clamp(s.Chapter, 0, ChapterLateHp.Length - 1)];
        }

        static StageDef[] _all;

        public static IReadOnlyList<StageDef> All
        {
            get
            {
                if (_all == null) _all = Build();
                return _all;
            }
        }

        public static StageDef Get(int index) => All[Mathf.Clamp(index, 0, GameConstants.StageCount - 1)];

        public static bool IsFinale(int index) => index % GameConstants.ChapterSize == GameConstants.ChapterSize - 1;

        // 这一关第一次出现的字：前面所有关的字池里都没有过的。
        public static List<CardId> NewCards(int stage)
        {
            var list = new List<CardId>();
            if (stage < 0 || stage >= GameConstants.StageCount) return list;
            var seen = new HashSet<CardId>();
            for (int i = 0; i < stage; i++) Collect(Get(i), seen);
            var here = new HashSet<CardId>();
            Collect(Get(stage), here);
            foreach (CardId id in here)
                if (!seen.Contains(id)) list.Add(id);
            list.Sort();
            return list;
        }

        static void Collect(StageDef s, HashSet<CardId> into)
        {
            if (s.Pool != null)
                for (int i = 0; i < s.Pool.Length; i++) into.Add(s.Pool[i]);
        }

        // ---------- 写关卡用的小工具 ----------

        sealed class Plan
        {
            public string Title;
            public string[] Mask;
            public CardId[] Gives = new CardId[0];
            public WaveDef[] Waves;
            public bool TeachDraft;
            public bool TeachStar;
            public bool Dig;
            public CellTerrain[,] Terrain;
            public List<PresetGlyph> Presets;

            void EnsureTerrain()
            {
                if (Terrain == null) Terrain = new CellTerrain[GameConstants.Columns, GameConstants.Rows];
            }

            public Plan Give(params CardId[] ids) { Gives = ids; return this; }
            public Plan Teach(bool draft, bool star) { TeachDraft = draft; TeachStar = star; return this; }
            public Plan DigBoard() { Dig = true; return this; }

            // 灵砚格：传入成对的 (col, row)，落在此格的字星级 +1（可突破 ★4 极意）。
            public Plan Inkwell(params int[] colRows)
            {
                EnsureTerrain();
                for (int i = 0; i + 1 < colRows.Length; i += 2)
                {
                    int c = colRows[i], r = colRows[i + 1];
                    if (c >= 0 && c < GameConstants.Columns && r >= 0 && r < GameConstants.Rows)
                        Terrain[c, r] = CellTerrain.Inkwell;
                }
                return this;
            }

            // 墨晶宝矿格：传入成对的 (col, row)，炮弹经过该列顺手敲碎爆金币 + 免费落 ★2 字。
            public Plan Crystal(params int[] colRows)
            {
                EnsureTerrain();
                for (int i = 0; i + 1 < colRows.Length; i += 2)
                {
                    int c = colRows[i], r = colRows[i + 1];
                    if (c >= 0 && c < GameConstants.Columns && r >= 0 && r < GameConstants.Rows)
                        Terrain[c, r] = CellTerrain.Crystal;
                }
                return this;
            }

            // 古碑格：开局预刻一枚字，可喂同字升星，不能被异字覆盖。
            public Plan Stele(int col, int row, CardId id, int star = 2)
            {
                EnsureTerrain();
                if (col >= 0 && col < GameConstants.Columns && row >= 0 && row < GameConstants.Rows)
                {
                    Terrain[col, row] = CellTerrain.Stele;
                    if (Presets == null) Presets = new List<PresetGlyph>();
                    Presets.Add(new PresetGlyph(col, row, id, star));
                }
                return this;
            }

            // 星璇共鸣格：传入成对的 (col, row)，本列炮弹穿过时激发配对星璇格同步齐射一发星璇幻弹。
            public Plan Nexus(params int[] colRows)
            {
                EnsureTerrain();
                for (int i = 0; i + 1 < colRows.Length; i += 2)
                {
                    int c = colRows[i], r = colRows[i + 1];
                    if (c >= 0 && c < GameConstants.Columns && r >= 0 && r < GameConstants.Rows)
                        Terrain[c, r] = CellTerrain.Nexus;
                }
                return this;
            }

            // 潮汐格：传入成对的 (col, row)，涨潮 6s 蓄力双倍并附微击退，落潮 4s 伤害 ×1.35。
            public Plan Tide(params int[] colRows)
            {
                EnsureTerrain();
                for (int i = 0; i + 1 < colRows.Length; i += 2)
                {
                    int c = colRows[i], r = colRows[i + 1];
                    if (c >= 0 && c < GameConstants.Columns && r >= 0 && r < GameConstants.Rows)
                        Terrain[c, r] = CellTerrain.Tide;
                }
                return this;
            }

            // 篆炉格：传入成对的 (col, row)，每 6 发炮弹横向借取左右邻格之字共鸣淬火（伤害 ×1.20，可跨列触发秘卷/三字诀）。
            public Plan Furnace(params int[] colRows)
            {
                EnsureTerrain();
                for (int i = 0; i + 1 < colRows.Length; i += 2)
                {
                    int c = colRows[i], r = colRows[i + 1];
                    if (c >= 0 && c < GameConstants.Columns && r >= 0 && r < GameConstants.Rows)
                        Terrain[c, r] = CellTerrain.Furnace;
                }
                return this;
            }
        }

        static Plan P(string title, string[] shape, params WaveDef[] waves) =>
            new Plan { Title = title, Mask = shape, Waves = waves };

        // 格子形状，从第一排往上写。
        static string[] G(params string[] rows) => rows;

        static SpawnSpec S(float t, EnemyId id, int col = -1, int n = 1) => new SpawnSpec(t, id, col, n);

        // 波长按最后一只出场时间往后留一段，省得每波手算。
        static WaveDef W(params SpawnSpec[] s)
        {
            float last = 0f;
            for (int i = 0; i < s.Length; i++) last = Mathf.Max(last, s[i].Time);
            return new WaveDef(Mathf.Max(8f, last + 5.5f), s);
        }

        // 关底波。双首天生成对，分两列进场；其余 boss 站中间。
        // 这一波不靠时间收尾，boss 不死不算过。
        static WaveDef Boss(EnemyId boss, params SpawnSpec[] escort)
        {
            var list = new List<SpawnSpec>();
            if (boss == EnemyId.BossTwin)
            {
                list.Add(new SpawnSpec(0.3f, boss, 1));
                list.Add(new SpawnSpec(0.3f, boss, 4));
            }
            else list.Add(new SpawnSpec(0.3f, boss, 3));
            list.AddRange(escort);
            float last = 0f;
            for (int i = 0; i < escort.Length; i++) last = Mathf.Max(last, escort[i].Time);
            return new WaveDef(Mathf.Max(20f, last + 10f), list.ToArray());
        }

        // 每章非关底波的目标时长。一局要够走完「铺满棋盘 → 升星 → 顶住最后一波」这条弧，
        // 前两章也不能太短，否则格子还空着关就过了。以后加章只往这张表后面加一个数。
        static readonly float[] ChapterWaveSpan = { 16f, 17f, 19f, 20f, 22f, 22f, 23f, 23f, 24f, 24f, 26f, 26f, 26f, 26f, 26f, 26f, 26f, 26f, 26f, 26f, 26f, 26f };
        // 第三章起每波再留的秒数。平铺经常已经比目标时长更长，只抬目标时长补不上，
        // 所以直接加在每波收尾上。格子从这里铺开，一波要打得更久。
        static readonly float[] ChapterWavePad = { 0f, 0f, 4f, 4f, 5f, 5f, 6f, 6f, 6f, 7f, 8f, 8f, 8f, 8f, 8f, 8f, 8f, 8f, 8f, 8f, 8f, 8f };
        // 最后一波多留的几秒。改装变贵后，铺满棋盘的那一抽常常落在最后一波里，
        // 多留一段，钱到了关卡还没被判结束。
        const float LastWaveHold = 28f;
        // 第七章起最后一波再多留。铺满常常落在这一波里，多出来的时间不加在前面，钱的节奏不动。
        const float LateChapterHold = 4f;
        // 第八章格子最大，铺满那一抽会顶到关底。再留几秒，不改前面几章的节奏。
        const float FinalChapterHold = 8f;

        // 把作者写的出场表按它自己的跨度平铺到目标时长。72 关手工加波次不现实，
        // 也不利于扩章；平铺出来的后半段和前半段是同一套编队，节奏不会走样。
        static WaveDef[] Pace(WaveDef[] waves, int chapter)
        {
            float span = ChapterWaveSpan[Mathf.Clamp(chapter, 0, ChapterWaveSpan.Length - 1)];
            var outp = new WaveDef[waves.Length];
            for (int i = 0; i < waves.Length; i++)
            {
                WaveDef tiled = Tile(waves[i], span);
                if (chapter >= 2)
                {
                    float pad = ChapterWavePad[Mathf.Clamp(chapter, 0, ChapterWavePad.Length - 1)];
                    if (pad > 0f) tiled = new WaveDef(tiled.Duration + pad, tiled.Spawns);
                }
                if (chapter >= 1 && i == waves.Length - 1)
                {
                    float extra = chapter >= 6 ? LateChapterHold : 0f;
                    if (chapter >= 7) extra += FinalChapterHold;
                    tiled = new WaveDef(tiled.Duration + LastWaveHold + extra, tiled.Spawns);
                }
                outp[i] = tiled;
            }
            return outp;
        }

        static WaveDef Tile(WaveDef w, float span)
        {
            SpawnSpec[] s = w.Spawns;
            if (s.Length == 0) return w;
            // 关底波不动：它不靠时间收尾，boss 不死不算过，铺第二遍就是刷两个 boss。
            for (int i = 0; i < s.Length; i++)
                if (EnemyIds.IsBoss(s[i].Id)) return w;

            float last = 0f;
            for (int i = 0; i < s.Length; i++) last = Mathf.Max(last, s[i].Time);
            float step = last + 1.5f;   // 一轮的跨度，留一点呼吸再接下一轮
            int rounds = step > 0.1f ? Mathf.Max(1, Mathf.RoundToInt(span / step)) : 1;
            if (rounds <= 1) return new WaveDef(Mathf.Max(span, last + 5.5f), s);

            var list = new List<SpawnSpec>(s.Length * rounds);
            for (int r = 0; r < rounds; r++)
            for (int i = 0; i < s.Length; i++)
            {
                SpawnSpec sp = s[i];
                list.Add(new SpawnSpec(sp.Time + r * step, sp.Id, sp.Column, sp.Count));
            }
            float end = last + (rounds - 1) * step;
            return new WaveDef(Mathf.Max(span, end + 5.5f), list.ToArray());
        }

        // 每秒出怪的相对密度。前面几波从 RampOpen 平缓爬到 RampLate：开局就有成群的怪可打、有钱可抽，
        // 最后一波之前格子能铺满、还能顶上几颗星。最后一波固定抬到 RampPeak，
        // 压迫感每关一样，不再随出场表忽多忽少。关底波 boss 本人就是压力，护送只给 RampBossWave。
        // 校验脚本按这几个名字读，改曲线只改这里。
        const float RampOpen = 0.75f;
        const float RampLate = 1.15f;
        const float RampPeak = 2f;
        const float RampBossWave = 0.9f;

        // 每章杂兵只数。钱跟着怪走，抽牌价由钱袋反推。
        // 第三章起和波长一起抬：第五、六章原来还打着折，这里补回到和其他章差不多。
        static readonly float[] ChapterBodies = { 1f, 1f, 1.22f, 1.18f, 1.10f, 1.08f, 1.12f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f, 1.06f };
        // 第三章起，最后一波的密度不动。第一波少刷一点，中间几波加厚。
        // 格子变多的关靠中段的怪把变贵的改装买满，开局那一波凑不满。
        static readonly float[] ChapterMidBodies = { 1f, 1f, 1.15f, 1.18f, 1.22f, 1.12f, 1.22f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f, 1.30f };
        // 第一波少刷一点。开局金币来得慢，改装不会进关就弹；少掉的怪补在中间几波。
        // 第六章起不再砍第一波：后面按血摊，镇守和精英一拨常常只剩一只。
        static readonly float[] ChapterOpenBodies = { 1f, 1f, 0.72f, 0.70f, 0.68f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        // 第一章头三关：新手引导、刚学升星、刚学冰火，怪再少一截。
        static readonly float[] FirstChapterEase = { 0.6f, 0.75f, 0.9f };

        // 整关杂兵总血（出场表 × 密度 × 章节折扣）先按「波长 × 该波密度」分到每一波，
        // 再按这一波兵种的平均血换成只数，波内按出场表的只数比例分到每一拨。
        // 按血分而不是按只数分：最后一波全是墨粒和全是胖墨，压力才一样大。
        // 关底本人不参与：双首还是两只，墨王还是一只。
        // crowd、rampOpen 只给活动关用。crowd 按档位抬或压整关怪量；
        // rampOpen 把第一波的密度从主线的 0.75 再压低，后面才爬上来。
        static int[][] RampCounts(WaveDef[] waves, int chapter, int slot, float crowd = 1f, float rampOpen = -1f,
            int easeWaves = 0, float ease = 1f, float peak = -1f)
        {
            int nW = waves.Length;
            float bodyMul = ChapterBodies[Mathf.Clamp(chapter, 0, ChapterBodies.Length - 1)] * crowd;
            if (chapter == 0 && slot < FirstChapterEase.Length) bodyMul *= FirstChapterEase[slot];
            var raw = new float[nW][];
            var floor = new int[nW][];
            var bossAt = new bool[nW][];
            var waveRaw = new float[nW];
            var waveHp = new float[nW];
            var waveFloor = new int[nW];
            var bossWave = new bool[nW];
            float hpSum = 0f;
            for (int w = 0; w < nW; w++)
            {
                SpawnSpec[] list = waves[w].Spawns;
                raw[w] = new float[list.Length];
                floor[w] = new int[list.Length];
                bossAt[w] = new bool[list.Length];
                for (int k = 0; k < list.Length; k++)
                {
                    int count = list[k].Count * EnemyCatalog.Density(list[k].Id);
                    if (EnemyIds.IsBoss(list[k].Id))
                    {
                        bossAt[w][k] = true;
                        bossWave[w] = true;
                        continue;
                    }
                    raw[w][k] = count;
                    floor[w][k] = count >= 1 ? 1 : 0;
                    float hp = count * EnemyCatalog.Base(list[k].Id).Hp;
                    waveRaw[w] += count;
                    waveHp[w] += hp;
                    waveFloor[w] += floor[w][k];
                    hpSum += hp;
                }
            }

            int last = nW - 1;
            float pre = 0f;
            for (int w = 0; w < last; w++) pre += Mathf.Max(0.01f, waves[w].Duration);
            var weight = new float[nW];
            float wSum = 0f;
            float cursor = 0f;
            for (int w = 0; w < nW; w++)
            {
                float dur = Mathf.Max(0.01f, waves[w].Duration);
                float lvl;
                if (w == last && nW > 1) lvl = bossWave[w] ? RampBossWave : (peak >= 0f ? peak : RampPeak);
                else
                {
                    float u = pre > 0.01f ? Mathf.Clamp01((cursor + dur * 0.5f) / pre) : 0.5f;
                    float open = rampOpen >= 0f ? rampOpen : RampOpen;
                    lvl = open + (RampLate - open) * u;
                    if (w < easeWaves) lvl *= ease;
                }
                weight[w] = waveRaw[w] > 0f ? dur * lvl : 0f;
                wSum += weight[w];
                cursor += dur;
            }

            // 每波的目标血 ÷ 这一波每只的平均血 = 这一波该刷几只。
            float hpGoal = hpSum * bodyMul;
            var bodies = new float[nW];
            float bodySum = 0f;
            for (int w = 0; w < nW; w++)
            {
                if (weight[w] <= 0f || wSum <= 0f) continue;
                bodies[w] = hpGoal * weight[w] / wSum / (waveHp[w] / waveRaw[w]);
                bodySum += bodies[w];
            }
            int total = Mathf.Max(1, Mathf.RoundToInt(bodySum));
            int[] perWave = Share(total, bodies, waveFloor);
            var grid = new int[nW][];
            for (int w = 0; w < nW; w++)
            {
                grid[w] = Share(perWave[w], raw[w], floor[w]);
                SpawnSpec[] list = waves[w].Spawns;
                for (int k = 0; k < list.Length; k++)
                    if (bossAt[w][k]) grid[w][k] = list[k].Count * EnemyCatalog.Density(list[k].Id);
            }
            // 活动关自己有密度，不在这里加。主线从第三章起，中间几波多给怪：
            // 钱多出来的部分落在开局之后，起价可以抬高，开局那一波却不会马上凑够。
            if (rampOpen < 0f && chapter >= 2 && nW >= 4)
            {
                float mid = ChapterMidBodies[Mathf.Clamp(chapter, 0, ChapterMidBodies.Length - 1)];
                float openCut = ChapterOpenBodies[Mathf.Clamp(chapter, 0, ChapterOpenBodies.Length - 1)];
                if (openCut < 0.99f)
                    for (int k = 0; k < grid[0].Length; k++)
                        if (!bossAt[0][k] && grid[0][k] > 0)
                            grid[0][k] = Mathf.Max(1, Mathf.RoundToInt(grid[0][k] * openCut));
                if (mid > 1.01f)
                    for (int w = 1; w < nW - 1; w++)
                        for (int k = 0; k < grid[w].Length; k++)
                            if (!bossAt[w][k] && grid[w][k] > 0)
                                grid[w][k] = Mathf.Max(grid[w][k], Mathf.RoundToInt(grid[w][k] * mid));
            }
            // 第四、五章前三波里低于每秒 0.5 只的，补到这个密度。比第六章的成对轻一档，
            // 已经够密的不动，最后一波和关底波不动。
            if (rampOpen < 0f && chapter >= 3 && chapter <= 4 && nW >= 2)
            {
                const float EarlyRate = 0.5f;
                int lim = Mathf.Min(3, nW - 1);
                for (int w = 0; w < lim; w++)
                {
                    if (bossWave[w]) continue;
                    var wt = new float[grid[w].Length];
                    var fl = new int[grid[w].Length];
                    int have = 0;
                    for (int k = 0; k < grid[w].Length; k++)
                    {
                        if (bossAt[w][k] || grid[w][k] <= 0) continue;
                        wt[k] = grid[w][k];
                        fl[k] = 1;
                        have += grid[w][k];
                    }
                    int want = Mathf.RoundToInt(waves[w].Duration * EarlyRate);
                    if (want <= have) continue;
                    int[] scaled = Share(want, wt, fl);
                    for (int k = 0; k < grid[w].Length; k++)
                        if (wt[k] > 0f) grid[w][k] = scaled[k];
                }
            }
            // 第六章起前三波里只剩一只的那一拨补成一对。镇守、精英按血摊完就是这样，
            // 不补的话开局半分钟场上只有一只。已经成群的不动，最后一波和关底波不动。
            if (rampOpen < 0f && chapter >= 5 && nW >= 2)
            {
                int lim = Mathf.Min(3, nW - 1);
                for (int w = 0; w < lim; w++)
                {
                    if (bossWave[w]) continue;
                    for (int k = 0; k < grid[w].Length; k++)
                        if (!bossAt[w][k] && grid[w][k] == 1)
                            grid[w][k] = 2;
                }
            }
            // 活动关自己有密度和拍子，这里再乘会把一局撑过时长上限。
            if (rampOpen < 0f) PressCounts(grid, bossAt, chapter);
            return grid;
        }

        // 第五章起逐章多刷杂兵。前两波只加一小截（开局还没抽牌，避免一上来就压死），
        // 第三波到倒数第二波吃满加成，最后一波保持原来的收尾比例，不单堆在关底。
        // boss 本人不加只数。金币随只数涨，改装价在 Price 里按钱袋重算，所以每次改装更贵。
        // 掉墨系数从第五章起按这个比例收回，多出来的怪不加首通墨。
        static readonly float[] ChapterPress = { 1f, 1f, 1f, 1f, 1.08f, 1.16f, 1.24f, 1.32f, 1.40f, 1.48f, 1.56f, 1.64f, 1.72f, 1.80f, 1.90f, 2.00f, 2.02f, 2.04f, 2.06f, 2.08f, 2.10f, 2.12f };
        const float PressWave1Share = 0.30f;
        const float PressWave2Share = 0.65f;
        const float PressMidShare = 1.15f;

        static void PressCounts(int[][] grid, bool[][] bossAt, int chapter)
        {
            float press = ChapterPress[Mathf.Clamp(chapter, 0, ChapterPress.Length - 1)];
            if (press <= 1.001f || grid.Length == 0) return;
            float extra = press - 1f;
            int nW = grid.Length;
            for (int w = 0; w < nW; w++)
            {
                float mul = w == 0 ? 1f + extra * PressWave1Share
                    : w == 1 && nW >= 4 ? 1f + extra * PressWave2Share
                    : w < nW - 1 ? 1f + extra * PressMidShare
                    : press;
                int have = 0;
                var weight = new float[grid[w].Length];
                var floor = new int[grid[w].Length];
                for (int k = 0; k < grid[w].Length; k++)
                {
                    if (bossAt[w][k] || grid[w][k] <= 0) continue;
                    weight[k] = grid[w][k];
                    floor[k] = 1;
                    have += grid[w][k];
                }
                if (have <= 0) continue;
                int want = Mathf.Max(have, Mathf.RoundToInt(have * mul));
                if (want == have) continue;
                int[] scaled = Share(want, weight, floor);
                for (int k = 0; k < grid[w].Length; k++)
                    if (weight[k] > 0f) grid[w][k] = scaled[k];
            }
        }

        // 按权重把 total 摊成整数，每份不低于 floor；权重为 0 的那份恒为 0。
        // 先按比例取整，零头按小数部分从大到小补；保底撑爆了总数时，从超出比例最多的那份往回扣。
        static int[] Share(int total, float[] weight, int[] floor)
        {
            int n = weight.Length;
            var outp = new int[n];
            var exact = new float[n];
            float wSum = 0f;
            for (int i = 0; i < n; i++) wSum += Mathf.Max(0f, weight[i]);
            if (wSum <= 0f) return outp;
            int got = 0;
            for (int i = 0; i < n; i++)
            {
                if (weight[i] <= 0f) continue;
                exact[i] = total * weight[i] / wSum;
                outp[i] = Mathf.Max(floor[i], Mathf.FloorToInt(exact[i]));
                got += outp[i];
            }
            int diff = total - got;
            if (diff > 0)
            {
                var order = new List<int>();
                for (int i = 0; i < n; i++)
                    if (weight[i] > 0f) order.Add(i);
                order.Sort((a, b) =>
                {
                    int c = (exact[b] - outp[b]).CompareTo(exact[a] - outp[a]);
                    return c != 0 ? c : b.CompareTo(a);
                });
                for (int k = 0; diff > 0; k = (k + 1) % order.Count)
                {
                    outp[order[k]]++;
                    diff--;
                }
            }
            while (diff < 0)
            {
                int best = -1;
                float over = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    if (weight[i] <= 0f || outp[i] <= floor[i]) continue;
                    float o = outp[i] - exact[i];
                    if (o > over) { over = o; best = i; }
                }
                if (best < 0) break;
                outp[best]--;
                diff++;
            }
            return outp;
        }

        static StageDef[] Build()
        {
            var plans = new List<Plan>();
            Chapter1(plans);
            Chapter2(plans);
            Chapter3(plans);
            Chapter4(plans);
            Chapter5(plans);
            Chapter6(plans);
            Chapter7(plans);
            Chapter8(plans);
            Chapter9(plans);
            Chapter10(plans);
            Chapter11(plans);
            Chapter12(plans);
            Chapter13(plans);
            Chapter14(plans);
            Chapter15(plans);
            Chapter16(plans);
            Chapter17(plans);
            Chapter18(plans);
            Chapter19(plans);
            Chapter20(plans);
            Chapter21(plans);
            Chapter22(plans);

            var have = new List<CardId>();
            var s = new StageDef[GameConstants.StageCount];
            for (int i = 0; i < s.Length; i++)
            {
                Plan p = plans[Mathf.Min(i, plans.Count - 1)];
                for (int k = 0; k < p.Gives.Length; k++)
                    if (!have.Contains(p.Gives[k])) have.Add(p.Gives[k]);
                int ch = i / GameConstants.ChapterSize;
                int slot = i % GameConstants.ChapterSize;
                bool finale = slot == GameConstants.ChapterSize - 1;
                s[i] = new StageDef
                {
                    Index = i,
                    Chapter = ch,
                    Slot = slot,
                    Title = p.Title,
                    Name = ChapterLabel(ch) + " · " + p.Title,
                    Mask = p.Mask,
                    Pool = ch >= Act2Chapter ? CappedPool(ch, have, p.Gives) : have.ToArray(),
                    Fresh = p.Gives,
                    Waves = Pace(p.Waves, ch),
                    TeachDraft = p.TeachDraft,
                    TeachStar = p.TeachStar,
                    Dig = p.Dig,
                    Terrain = p.Terrain,
                    Preset = p.Presets != null ? p.Presets.ToArray() : null,
                    Backdrop = p.Dig ? BattleBackdrop(ch) : null,
                    Hp = HpOf(ch, slot, finale),
                    Finale = finale,
                    Mini = slot == 4 && ch > 0,
                    StaminaCost = GameConstants.StaminaPerStage
                };
                s[i].Bodies = RampCounts(s[i].Waves, ch, slot);
                Price(s[i]);
            }
            return s;
        }

        // 第二幕起字池封顶：六个底字 + 本章的主题字，约 16 张。
        // 一直往池里堆，到第十章就是 30 张，三选一里想要的那张几乎抽不到。
        public const int Act2Chapter = 8;
        public static readonly CardId[] Act2Base =
        {
            CardId.Split, CardId.Fire, CardId.Ice, CardId.Pierce, CardId.Explode, CardId.Heavy
        };
        static readonly CardId[][] Act2Theme =
        {
            new[] { CardId.Break, CardId.Qian, CardId.Jun, CardId.Wind, CardId.Poison, CardId.Track,
                CardId.Accel, CardId.Sec, CardId.Kill, CardId.Gold },
            new[] { CardId.Gather, CardId.Rebound, CardId.Thunder, CardId.Water, CardId.Stun, CardId.Earth,
                CardId.Myriad, CardId.Arrow, CardId.Wood, CardId.Confuse },
            // 十一、十二章沿用古寺的主题字，不另开一套。
            new[] { CardId.Gather, CardId.Rebound, CardId.Thunder, CardId.Water, CardId.Stun, CardId.Earth,
                CardId.Myriad, CardId.Arrow, CardId.Wood, CardId.Confuse },
            new[] { CardId.Gather, CardId.Rebound, CardId.Thunder, CardId.Water, CardId.Stun, CardId.Earth,
                CardId.Myriad, CardId.Arrow, CardId.Wood, CardId.Confuse },
            // 云海：影、穿、万箭、火、风、返，穿云箭和风火轮、鬼火放得进同一关。
            new[] { CardId.Shadow, CardId.Pierce, CardId.Fire, CardId.Wind, CardId.Rebound,
                CardId.Myriad, CardId.Arrow, CardId.Break, CardId.Gold, CardId.Thunder },
            // 冥河：封、惑、冰、土、聚，定海针和失魂放得进同一关。
            new[] { CardId.Seal, CardId.Confuse, CardId.Ice, CardId.Earth, CardId.Gather,
                CardId.Thunder, CardId.Poison, CardId.Water, CardId.Break, CardId.Wood },
            // 魔城：横扫、财、返、瞄，断岳横江与万剑归宗同台开刷。
            new[] { CardId.Heng, CardId.Sao, CardId.Wealth, CardId.Rebound, CardId.Track,
                CardId.Gold, CardId.Thunder, CardId.Break, CardId.Gather, CardId.Seal },
            // 墨渊终章：护、横扫、千钧、万剑归宗全明星汇聚，迎战魔尊。
            new[] { CardId.Guard, CardId.Heng, CardId.Sao, CardId.Wealth, CardId.Rebound,
                CardId.Track, CardId.Qian, CardId.Jun, CardId.Seal, CardId.Gather },
            // 昆仑：镜、惊鸿镜、断岳横江、万剑归宗，斜向折射专拆符卫与玄镜阵眼。
            new[] { CardId.Mirror, CardId.Thunder, CardId.Rebound, CardId.Track, CardId.Heng,
                CardId.Sao, CardId.Guard, CardId.Wealth, CardId.Seal, CardId.Break },
            // 星河（零新字）：破军星陨（金+破+重）、惊鸿镜、千钧、风火轮与星璇共鸣盘面联动。
            new[] { CardId.Gold, CardId.Break, CardId.Mirror, CardId.Thunder, CardId.Wind,
                CardId.Rebound, CardId.Track, CardId.Seal, CardId.Qian, CardId.Jun },
            // 天阙终章：天罚、九霄神雷、惊鸿镜、破军星陨、断岳横江巅峰集结，迎战昊天墨圣。
            new[] { CardId.Tian, CardId.Fa, CardId.Thunder, CardId.Mirror, CardId.Gold,
                CardId.Break, CardId.Guard, CardId.Heng, CardId.Sao, CardId.Seal },
            // 墨海（零新字）：潮汐格 + 水镜、招财影、镇海千钧，破潮傀潜浪。
            new[] { CardId.Water, CardId.Mirror, CardId.Wealth, CardId.Shadow, CardId.Qian,
                CardId.Jun, CardId.Gather, CardId.Rebound, CardId.Thunder, CardId.Seal },
            // 藏经（唯一新字「链」）：篆炉格横向借字 + 金壁回澜、锁心破、连环绝斩，反制经灵分伤链。
            new[] { CardId.Chain, CardId.Break, CardId.Guard, CardId.Rebound, CardId.Link,
                CardId.Slash, CardId.Seal, CardId.Gold, CardId.Mirror, CardId.Thunder },
            // 太初（零新字）：全活棋盘大合奏 + 镜花诛心、九霄神雷、锁心破决战太初书祖。
            new[] { CardId.Sec, CardId.Kill, CardId.Mirror, CardId.Chain, CardId.Break,
                CardId.Tian, CardId.Fa, CardId.Thunder, CardId.Guard, CardId.Gold }
        };

        static CardId[] CappedPool(int ch, List<CardId> have, CardId[] fresh)
        {
            var pool = new List<CardId>();
            void Add(CardId id)
            {
                if (have.Contains(id) && !pool.Contains(id)) pool.Add(id);
            }
            for (int i = 0; i < Act2Base.Length; i++) Add(Act2Base[i]);
            CardId[] theme = Act2Theme[Mathf.Clamp(ch - Act2Chapter, 0, Act2Theme.Length - 1)];
            for (int i = 0; i < theme.Length; i++) Add(theme[i]);
            for (int i = 0; i < fresh.Length; i++) Add(fresh[i]);
            return pool.ToArray();
        }

        // 宝箱：普通怪的掉落率、黄箱占比。BattleWorld 掉箱和这里算期望用的是同一组数。
        public const float ChestChance = 0.08f;
        public const float ChestGoldShare = 0.7f;
        // 十一章起整章都用铲子。开局格数故意少，抽牌仍按挖开之后的盘面来定价，
        // 不然几格就把钱花完，铲子和字都买不起。
        public const int DigChapter = 10;
        public const int DigDraftCells = 12;
        public const float DigShovelChance = 0.5f;

        // 一局的目标抽牌数：先把开放格子铺满，再把大半格子顶到二三星。
        // 抽牌费用由它反推，所以以后加章、改棋盘大小都自动对得上，不用手调。
        // 格子收紧之后每格多给几抽，一局的总抽牌数和以前差不多，火力从铺宽换成了叠星。
        const float DraftPicksPerCell = 2f;
        // 前两章一局短，按 2 算会五六秒弹一次三选一；铺满之外只多给一两抽，教升星够用。
        const float FirstChapterPicksPerCell = 1.8f;
        const float SecondChapterPicksPerCell = 1.8f;
        // 道具不花金币，钱几乎全给抽牌；留一成半给抽到中意那张之前的试错，不把定价压到刚好买满。
        const float DraftBudgetShare = 0.85f;
        // 起价占平均价的比例。再低的话，开局那一波就够付第一次改装。
        // 步长按剩下的钱拟合后再抬一截，所以每一次都比上一次贵，后面抬得更明显。
        const float DraftFirstShare = 0.68f;
        // 第五章起钱袋变厚。起价仍占平均价的 68% 时，铺满棋盘会滑进最后一波。
        // 份额按章收：第五到八章、十一章、十二章的起价仍高于旧曲线，后面的步长更陡。
        // 第九、十章头一两次比旧价略低，否则铺满会拖过整关八成时间；铺满那一段的平均价仍明显更高。
        static readonly float[] DraftFirstShareByChapter =
            { 0.68f, 0.68f, 0.68f, 0.68f, 0.64f, 0.68f, 0.56f, 0.48f, 0.32f, 0.30f, 0.46f, 0.52f, 0.12f, 0.11f, 0.04f, 0.06f, 0.05f, 0.03f, 0.03f, 0.03f, 0.03f, 0.03f };
        const float DraftStepLift = 1.18f;
        // 同一章里有的关特别容易出钱、有的关起价会被平均价压得很低。按章设一个地板，避免那种关打几下就弹改装。
        const int DraftFirstChapterStep = 1;

        // 掉落跟着怪走，这里只是把整关加一遍当统计用：校验脚本、抽牌定价和结算页读它。
        // 算法和 BattleWorld.Spawn + Make 必须一致 —— 只数用 RampCounts 摊过的 Bodies，
        // 每只掉满自己那份，章节系数保底 1。
        static void Price(StageDef s, float share = DraftBudgetShare)
        {
            int gold = 0, kills = 0;
            float ink = 0f;
            for (int w = 0; w < s.Waves.Length; w++)
            {
                float drop = EnemyCatalog.DropMul(s.HpAt(w));
                float inkMul = drop * InkOf(s.Chapter);
                SpawnSpec[] list = s.Waves[w].Spawns;
                for (int k = 0; k < list.Length; k++)
                {
                    SpawnSpec sp = list[k];
                    bool boss = EnemyIds.IsBoss(sp.Id);
                    int count = s.Bodies != null ? s.Bodies[w][k]
                        : sp.Count * EnemyCatalog.Density(sp.Id);
                    EnemyDef d = EnemyCatalog.Base(sp.Id);
                    gold += count * EnemyCatalog.Drop(d.Gold, s.GoldAt(w));
                    ink += count * d.Ink * inkMul;
                    if (!boss) kills += count;
                }
            }
            s.KillGold = Mathf.Max(1, gold);
            s.InkBudget = Mathf.Max(1, Mathf.RoundToInt(ink));
            s.ChestGold = Mathf.Max(3, Mathf.RoundToInt(s.KillGold * 0.05f));
            s.ChestInk = Mathf.Max(2, Mathf.RoundToInt(s.InkBudget * 0.15f));
            float chests = kills * ChestChance + (s.HasBoss ? 1f : 0f);
            s.GoldPurse = s.KillGold + Mathf.RoundToInt(chests * ChestGoldShare * s.ChestGold);

            int open = s.Dig ? DigDraftCells : Mathf.Max(1, s.OpenCount);
            int n;
            if (s.Chapter == 0) n = Mathf.Max(open + 1, Mathf.RoundToInt(open * FirstChapterPicksPerCell));
            else if (s.Chapter == 1) n = Mathf.Max(open + 2, Mathf.RoundToInt(open * SecondChapterPicksPerCell));
            else n = Mathf.Clamp(Mathf.RoundToInt(open * DraftPicksPerCell), open + 2, open * 3);
            float budget = (s.GoldPurse + ForgeStats.Default.StartGold) * share;
            // 起价高于开局金币，打过一阵才买得起第一次。步长至少 1，每次都比上次贵。
            float avg = budget / Mathf.Max(1, n);
            int floor = GameConstants.FirstDraftCost + s.Chapter * DraftFirstChapterStep;
            float firstShare = DraftFirstShareByChapter[Mathf.Clamp(s.Chapter, 0, DraftFirstShareByChapter.Length - 1)];
            s.DraftFirst = Mathf.Max(floor, Mathf.RoundToInt(avg * firstShare));
            float fitted = n > 1 ? 2f * (budget - n * s.DraftFirst) / (n * (n - 1f)) : 0f;
            s.DraftStep = Mathf.Max(1f, fitted > 0f ? fitted * DraftStepLift : 1f);
        }
    }
}
