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
        public string Note;
    }

    public static class SignatureTrios
    {
        // 图鉴按下标记位，只能往后接。
        public static readonly SignatureTrio[] All =
        {
            new SignatureTrio
            {
                A = CardId.Fire, B = CardId.Wind, C = CardId.Rebound, Name = "风火轮",
                Note = "折返卷出火轮，回程烧地，风再吹远一列"
            },
            new SignatureTrio
            {
                A = CardId.Myriad, B = CardId.Arrow, C = CardId.Pierce, Name = "穿云箭",
                Note = "万箭打中一只不散，继续射穿上面那只"
            },
            new SignatureTrio
            {
                A = CardId.Ice, B = CardId.Earth, C = CardId.Gather, Name = "定海针",
                Note = "聚过来的敌人被钉住，移速降到四成，持续 2 秒"
            },
            new SignatureTrio
            {
                A = CardId.Split, B = CardId.Rebound, C = CardId.Track, Name = "万剑归宗",
                Note = "裂弹折返化剑，齐聚场上血最高的目标，回程不打折"
            },
            new SignatureTrio
            {
                A = CardId.Heng, B = CardId.Sao, C = CardId.Heavy, Name = "断岳横江",
                Note = "横扫刀波加宽并震退整排敌人，落地定身半秒"
            },
            new SignatureTrio
            {
                A = CardId.Gold, B = CardId.Break, C = CardId.Heavy, Name = "破军星陨",
                Note = "重击蓄满化作破军金星，震爆周围一圈敌人并挂满破防"
            },
            new SignatureTrio
            {
                A = CardId.Tian, B = CardId.Fa, C = CardId.Thunder, Name = "九霄神雷",
                Note = "天罚巨剑落点残留 2.5 秒紫电雷池，持续电击并麻痹敌军"
            },
            new SignatureTrio
            {
                A = CardId.Qian, B = CardId.Jun, C = CardId.Gather, Name = "镇海千钧",
                Note = "千钧轰落前先将周身敌群向心聚拢，对整团结算千钧削血并震退"
            },
            new SignatureTrio
            {
                A = CardId.Link, B = CardId.Slash, C = CardId.Chain, Name = "连环绝斩",
                Note = "连斩每跳自动将受击敌群连成墨链网，末跳斩杀整链残血杂兵"
            },
            new SignatureTrio
            {
                A = CardId.Sec, B = CardId.Kill, C = CardId.Mirror, Name = "镜花诛心",
                Note = "秒杀弹折射两枚继承斩杀线的镜影弹，每斩杀 1 敌本列蓄力 +1"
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
            if (m.Has(CardId.Qian) && m.Has(CardId.Jun) && m.Has(CardId.Gather))
                m.SeaCrush = true;
            if (m.Has(CardId.Link) && m.Has(CardId.Slash) && m.Has(CardId.Chain))
                m.ChainCleave = true;
            if (m.Has(CardId.Sec) && m.Has(CardId.Kill) && m.Has(CardId.Mirror))
                m.MirrorExecute = true;
        }
    }
}
