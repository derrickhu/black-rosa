namespace InkLine
{
    // 三字诀。和秘卷一样是隐藏配方，只是要同一列凑满三个字。
    // 词占两格，第三格再放那个单字也算。三个字照常生效，诀只多加一条。
    public struct SignatureTrio
    {
        public CardId A;
        public CardId B;
        public CardId C;
        public string Name;
        public ShotFx Form;
        public string Note;
    }

    public static class SignatureTrios
    {
        // 图鉴按下标记位，只能往后接。每条三字诀必须声明唯一 Form 并配齐专属 4 帧硬边弹体与 PairFxView 多段演出。
        public static readonly SignatureTrio[] All =
        {
            new SignatureTrio
            {
                A = CardId.Fire, B = CardId.Wind, C = CardId.Rebound, Name = "风火轮",
                Form = ShotFx.FormFireWheel,
                Note = "折返卷出火轮，回程烧地，风再吹远一列"
            },
            new SignatureTrio
            {
                A = CardId.Myriad, B = CardId.Arrow, C = CardId.Pierce, Name = "穿云箭",
                Form = ShotFx.FormCloudArrow,
                Note = "万箭打中一只不散，继续射穿上面那只"
            },
            new SignatureTrio
            {
                A = CardId.Ice, B = CardId.Earth, C = CardId.Gather, Name = "定海针",
                Form = ShotFx.FormNeedle,
                Note = "聚过来的敌人被钉住，移速降到四成，持续 2 秒"
            },
            new SignatureTrio
            {
                A = CardId.Split, B = CardId.Rebound, C = CardId.Track, Name = "万剑归宗",
                Form = ShotFx.FormBladeStorm,
                Note = "裂弹折返化剑，齐聚场上血最高的目标，回程不打折"
            },
            new SignatureTrio
            {
                A = CardId.Heng, B = CardId.Sao, C = CardId.Heavy, Name = "断岳横江",
                Form = ShotFx.FormHeavySweep,
                Note = "横扫刀波加宽并震退整排敌人，落地定身半秒"
            },
            new SignatureTrio
            {
                A = CardId.Gold, B = CardId.Break, C = CardId.Heavy, Name = "破军星陨",
                Form = ShotFx.FormStarMeteor,
                Note = "重击蓄满化作破军金星，震爆周围一圈敌人并挂满破防"
            },
            new SignatureTrio
            {
                A = CardId.Tian, B = CardId.Fa, C = CardId.Thunder, Name = "九霄神雷",
                Form = ShotFx.FormNineThunder,
                Note = "天罚巨剑落点残留 2.5 秒紫电雷池，持续电击并麻痹敌军"
            }
        };

        public static bool Lit(ShotMods m, int index)
        {
            SignatureTrio t = All[index];
            return m.Has(t.A) && m.Has(t.B) && m.Has(t.C);
        }

        // 风火轮、定海针、万剑归宗的字都是常驻，炮弹爬完这一列就收集齐了。
        // 穿云箭里的「穿」、断岳横江里的「重」是蓄力字，触发时直接按格子或本发是否带齐判。
        public static void Apply(ShotMods m)
        {
            if (m.Has(CardId.Fire) && m.Has(CardId.Wind) && m.Has(CardId.Rebound))
                m.FireWheel = true;
            if (m.Has(CardId.Ice) && m.Has(CardId.Earth) && m.Has(CardId.Gather))
                m.Pin = true;
            if (m.Has(CardId.Split) && m.Has(CardId.Rebound) && m.Has(CardId.Track))
                m.BladeStorm = true;
            if (m.Has(CardId.Heng) && m.Has(CardId.Sao) && m.Has(CardId.Heavy))
                m.HeavySweep = true;
            if (m.Has(CardId.Gold) && m.Has(CardId.Break) && m.Has(CardId.Heavy))
                m.StarMeteor = true;
            if (m.Has(CardId.Tian) && m.Has(CardId.Fa) && m.Has(CardId.Thunder))
                m.NineThunder = true;
        }
    }
}
