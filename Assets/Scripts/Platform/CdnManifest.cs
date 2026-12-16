// 由 docs/prompt/runtime/cdn_build.py 生成，别手改。
using System.Collections.Generic;

namespace InkLine
{
    public static class CdnManifest
    {
        public const string BaseUrl = "https://726f-rosa-env-d7grf78r5dbd37323-1414200063.tcb.qcloud.la/black-rosa/StreamingAssets/";

        // 逻辑名 -> (云上相对路径, CdnArt 下的源文件)
        public static readonly Dictionary<string, (string url, string src)> Files =
            new Dictionary<string, (string, string)>
            {
                { "Audio/bgm_battle", ("Audio/bgm_battle_110e580f6542fd5eb9abc5d7320fc8fb.mp3", "Audio/bgm_battle.mp3") },
                { "Audio/bgm_daily", ("Audio/bgm_daily_7ed1b769ca1872e7e9d30a6766e8b4b7.mp3", "Audio/bgm_daily.mp3") },
                { "Audio/bgm_endless", ("Audio/bgm_endless_23762b406ce1c32cec8a6aa1ba09e58c.mp3", "Audio/bgm_endless.mp3") },
                { "Bg/battle_bg_1", ("Bg/battle_bg_1_184971bb69c3716cdd2ecd200a5fac00.jpg", "Bg/battle_bg_1.png") },
                { "Bg/battle_bg_10", ("Bg/battle_bg_10_3c2411f3ee276a01e6c25e5bb9aa820d.jpg", "Bg/battle_bg_10.png") },
                { "Bg/battle_bg_11", ("Bg/battle_bg_11_bf511483c141cb481cb4899ed618a334.jpg", "Bg/battle_bg_11.png") },
                { "Bg/battle_bg_12", ("Bg/battle_bg_12_418172be64a00f11ddf005c4adf2507b.jpg", "Bg/battle_bg_12.png") },
                { "Bg/battle_bg_13", ("Bg/battle_bg_13_35f43976fa6ec45cbc0d8d10139cc068.jpg", "Bg/battle_bg_13.png") },
                { "Bg/battle_bg_14", ("Bg/battle_bg_14_1f3b57ae15d281599ec51eb8677a4146.jpg", "Bg/battle_bg_14.png") },
                { "Bg/battle_bg_15", ("Bg/battle_bg_15_47c7ce63b5d9439aa730e8997ab1e5a4.jpg", "Bg/battle_bg_15.png") },
                { "Bg/battle_bg_16", ("Bg/battle_bg_16_698a0a41dc9041667a8f9e8d63cd5bdc.jpg", "Bg/battle_bg_16.png") },
                { "Bg/battle_bg_17", ("Bg/battle_bg_17_61447e0bb378060cd5b2098a8209bb2d.jpg", "Bg/battle_bg_17.png") },
                { "Bg/battle_bg_18", ("Bg/battle_bg_18_43d18cb7eb922e35067f2d0967dfab72.jpg", "Bg/battle_bg_18.png") },
                { "Bg/battle_bg_19", ("Bg/battle_bg_19_fe692e4bd8d7d0288dce03a0f4082a6a.jpg", "Bg/battle_bg_19.png") },
                { "Bg/battle_bg_2", ("Bg/battle_bg_2_e100de608c3b86b76a8f28686e8f9e80.jpg", "Bg/battle_bg_2.png") },
                { "Bg/battle_bg_20", ("Bg/battle_bg_20_cbca8a2c324d95dbde91b2071f893bee.jpg", "Bg/battle_bg_20.png") },
                { "Bg/battle_bg_21", ("Bg/battle_bg_21_174f2d9c3586327b7d41d3f267dffb2e.jpg", "Bg/battle_bg_21.png") },
                { "Bg/battle_bg_22", ("Bg/battle_bg_22_49648c78bbb20c4ad354b45ee0aaecdd.jpg", "Bg/battle_bg_22.png") },
                { "Bg/battle_bg_3", ("Bg/battle_bg_3_a8bda397b8e0c6f198b886c1b462a54a.jpg", "Bg/battle_bg_3.png") },
                { "Bg/battle_bg_4", ("Bg/battle_bg_4_dae7ca5c1fcc006db91f250d72049b4d.jpg", "Bg/battle_bg_4.png") },
                { "Bg/battle_bg_5", ("Bg/battle_bg_5_622b052f41e75bbc9c8dc26d943e911e.jpg", "Bg/battle_bg_5.png") },
                { "Bg/battle_bg_6", ("Bg/battle_bg_6_a578ffc59bcc4c6b50aca3b0d48fc27d.jpg", "Bg/battle_bg_6.png") },
                { "Bg/battle_bg_7", ("Bg/battle_bg_7_6c0cb190bc7b8a9b08ec57aff855d305.jpg", "Bg/battle_bg_7.png") },
                { "Bg/battle_bg_8", ("Bg/battle_bg_8_b8a48b8a0f08e6faf79581586933af4d.jpg", "Bg/battle_bg_8.png") },
                { "Bg/battle_bg_9", ("Bg/battle_bg_9_78d29d0fb209b5431369314195f12ea2.jpg", "Bg/battle_bg_9.png") },
                { "Bg/battle_bg_endless", ("Bg/battle_bg_endless_95b471b5a87bc9496c60cc3414eb4f1c.jpg", "Bg/battle_bg_endless.png") },
                { "Bg/battle_bg_endless_dark", ("Bg/battle_bg_endless_dark_870f3383a4da6249ff96d7e7a64cbc9b.jpg", "Bg/battle_bg_endless_dark.png") },
                { "Bg/battle_bg_event", ("Bg/battle_bg_event_4d1936d0dbb8135f3ffd6dd5b719d51f.jpg", "Bg/battle_bg_event.png") },
                { "Ui/chapter_1", ("Ui/chapter_1_adfd2e87979423feb14ed7ce2c08ff65.png", "Ui/chapter_1.png") },
                { "Ui/chapter_10", ("Ui/chapter_10_59683fad81a584794344160e32ed117d.png", "Ui/chapter_10.png") },
                { "Ui/chapter_2", ("Ui/chapter_2_78aa3b9400f20e3fd798b6dd2b532b40.png", "Ui/chapter_2.png") },
                { "Ui/chapter_3", ("Ui/chapter_3_a5e31c71a5508125e8e26cc07aba8dc2.png", "Ui/chapter_3.png") },
                { "Ui/chapter_4", ("Ui/chapter_4_56baea2300f255b5f6f62db054ab2998.png", "Ui/chapter_4.png") },
                { "Ui/chapter_5", ("Ui/chapter_5_079322e7d2b4fa6982d2e17c26804c75.png", "Ui/chapter_5.png") },
                { "Ui/chapter_6", ("Ui/chapter_6_1720d0fee98e82cecb068c4005f5676f.png", "Ui/chapter_6.png") },
                { "Ui/chapter_7", ("Ui/chapter_7_fc264cb96a746d2b9e325fcb835aea4e.png", "Ui/chapter_7.png") },
                { "Ui/chapter_8", ("Ui/chapter_8_ba704b49e18d5b1a6b3f44684ac6021a.png", "Ui/chapter_8.png") },
                { "Ui/chapter_9", ("Ui/chapter_9_594a0f1e9de869a0cc84edac04a3e640.png", "Ui/chapter_9.png") },
                { "Ui/dungeon_daily", ("Ui/dungeon_daily_98d49547e4c63a07a05789f9d69e8a3c.png", "Ui/dungeon_daily.png") },
                { "Ui/dungeon_endless", ("Ui/dungeon_endless_cc4194f50b82b00a39c109de67f4ad60.png", "Ui/dungeon_endless.png") },
                { "Ui/dungeon_frenzy", ("Ui/dungeon_frenzy_990b7728af80f906595561ac50454572.png", "Ui/dungeon_frenzy.png") },
            };
    }
}
