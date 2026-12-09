#!/usr/bin/env python3
"""静态核对八章 72 关的递进曲线和敌人美术齐不齐。

编译器管不了这些：格子开放会不会中途缩回去、字有没有发重、成词的两个字是不是同关给、
每关有没有新东西、章底 boss 血量是不是逐章上升。这些错了游戏照样跑，只是曲线是坏的，
所以只能靠读源码核。

    python3 docs/prompt/runtime/check_stages.py
"""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
SRC = os.path.join(REPO, "Assets", "Scripts")
ART = os.path.join(REPO, "Assets", "Resources", "Art")

fail = []


def read(*parts):
    with open(os.path.join(SRC, *parts), encoding="utf-8") as f:
        return f.read()


def check(ok, msg):
    print(("  ok   " if ok else "  FAIL ") + msg)
    if not ok:
        fail.append(msg)


core_src = read("Data", "StageCatalog.cs")
enemy_src = read("Data", "EnemyCatalog.cs")
ids_src = read("Data", "GameIds.cs")
sprite_src = read("View", "InkSprites.cs")
const_src = read("Core", "GameConstants.cs")

size = int(re.search(r"ChapterSize\s*=\s*(\d+)", const_src).group(1))
chapters = int(re.search(r"Chapters\s*=\s*(\d+)", const_src).group(1))
want = size * chapters
hp_c = [float(x) for x in re.findall(r"[\d.]+", re.search(r"ChapterHp\s*=\s*\{([^}]*)\}", core_src).group(1))]
slot_step = float(re.search(r"SlotHpStep\s*=\s*([\d.]+)f", core_src).group(1))
finale_mul = float(re.search(r"FinaleHp\s*=\s*([\d.]+)f", core_src).group(1))
dig_from = int(re.search(r"DigChapter\s*=\s*(\d+)", core_src).group(1))
dig_cells = int(re.search(r"DigDraftCells\s*=\s*(\d+)", core_src).group(1))


def hp_of(ch, slot):
    return hp_c[min(ch, len(hp_c) - 1)] * (1 + slot_step * slot) * (finale_mul if slot == size - 1 else 1)


# ---------- 逐关拆 ----------
rows = []
for ch in range(chapters):
    src = read("Data", f"StageChapter{ch + 1}.cs")
    starts = [m.start() for m in re.finditer(r"s\.Add\(P\(", src)]
    starts.append(len(src))
    for k in range(len(starts) - 1):
        b = src[starts[k]:starts[k + 1]]
        title = re.search(r'P\("([^"]+)"', b).group(1)
        m = re.search(r'P\("[^"]+",\s*G\(([^)]*)\)', b)
        mask = re.findall(r'"([^"]*)"', m.group(1)) if m else []
        give = re.search(r"\.Give\(([^)]*)\)", b)
        give = [x.strip() for x in give.group(1).split(",")] if give else []
        waves = len(re.findall(r"\bW\(", b)) + len(re.findall(r"\bBoss\(", b))
        main = re.search(r"\bBoss\((Boss\w+)", b)
        main = main.group(1) if main else None
        bosses = re.findall(r"\b(Boss[A-Z]\w+)\b", b)
        enemies = [e for e in re.findall(r"S\([\d.]+f,\s*(\w+)", b) if not e.startswith("Boss")]
        rows.append(dict(i=len(rows), ch=ch, slot=k, title=title, mask=mask, give=give,
                         waves=waves, main=main, bosses=bosses, enemies=enemies,
                         dig=".DigBoard()" in b))

print("关卡数")
check(len(rows) == want, f"{chapters} 章 × {size} 关 = {want}，实到 {len(rows)}")
rank_src = open(os.path.join(REPO, "cloudfunctions", "blackrosa-api", "lib", "rank.js"), encoding="utf-8").read()
rank_max = int(re.search(r"DEFAULT_MAX_CLEARED\s*=\s*(\d+)", rank_src).group(1))
check(rank_max == want, f"通关榜上限 {rank_max} 要等于关卡总数 {want}（rank.js DEFAULT_MAX_CLEARED）")
for ch in range(chapters):
    n = sum(1 for r in rows if r["ch"] == ch)
    if n != size:
        check(False, f"第 {ch + 1} 章 {n} 关")


def open_cells(r):
    return {(c, y) for y, line in enumerate(r["mask"]) for c, ch in enumerate(line) if ch == "X"}


def tag(r):
    return f"{r['ch'] + 1}-{r['slot'] + 1}"


# ---------- 格子 ----------
# 格子逐章慢开，每章有自己的格数区间和最高排数；格数要和单局抽牌数配套，
# 一局打完之前格子必须铺得满。第三排到第八章也只开一部分，留给以后加的章节。
# 章内不要求逐关变多，但相邻两关的形状必须不同，同样的字才会换一种摆法。
print("\n格子（逐章慢开，第三排留给以后的章节）")
bad_mask = [tag(r) for r in rows
            if not 1 <= len(r["mask"]) <= 3 or any(len(x) != 6 or set(x) - {"X", "."} for x in r["mask"])
            or "X" not in r["mask"][-1]]
check(not bad_mask, "形状都是 1~3 行 × 6 列、最上一排有格子" + ("" if not bad_mask else ": " + ", ".join(bad_mask)))
cell_range = {0: (2, 7), 1: (7, 9), 2: (9, 11), 3: (10, 12), 4: (11, 12), 5: (11, 13), 6: (12, 14), 7: (13, 15),
              8: (15, 18), 9: (16, 18), 10: (4, 4), 11: (5, 5), 12: (16, 18), 13: (16, 18), 14: (16, 18), 15: (16, 18),
              16: (16, 18), 17: (16, 18), 18: (16, 18)}
row_cap = {0: 2, 1: 2, 2: 2, 3: 2}
for ch in range(chapters):
    part = [r for r in rows if r["ch"] == ch]
    lo, hi = cell_range.get(ch, (1, 18))
    got = [len(open_cells(r)) for r in part]
    check(all(lo <= n <= hi for n in got), f"第 {ch + 1} 章格数在 {lo}~{hi}: {got}")
    cap = row_cap.get(ch, 3)
    tall = [tag(r) for r in part if len(r["mask"]) > cap]
    if tall:
        check(False, f"第 {ch + 1} 章最多开 {cap} 排: {tall}")
# 第二幕（第九章起）第三排全开，只核前八章。
third = max(sum(1 for c in r["mask"][2] if c == "X") for r in rows if len(r["mask"]) == 3 and r["ch"] < 8)
check(third <= 4, f"前八章第三排最多开 {third} 格（要 ≤4，三排全开留给第二幕）")
avg = [sum(len(open_cells(r)) for r in rows if r["ch"] == ch) / size for ch in range(chapters)]
back = [f"第 {k + 1} 章" for k in range(1, min(chapters, dig_from)) if avg[k] <= avg[k - 1]]
check(not back, "第十章为止章均格数逐章上升: " + " / ".join(f"{x:.1f}" for x in avg))
dug = [tag(r) for r in rows if (dig_from <= r["ch"] <= 11) != r["dig"]]
check(not dug, "第十一、十二章每关挖格子，其余章不挖" + ("" if not dug else ": " + ", ".join(dug)))
fat = [f"第 {ch + 1} 章 {avg[ch]:.1f}" for ch in range(dig_from, min(chapters, 12)) if avg[ch] >= 8]
check(not fat, "铲子章开局平均不到 8 格" + ("" if not fat else ": " + ", ".join(fat)))
same = [tag(rows[k]) for k in range(1, len(rows)) if rows[k]["mask"] == rows[k - 1]["mask"] and not rows[k]["bosses"]]
check(not same, "相邻两关形状不同（关底除外）" + ("" if not same else ": " + ", ".join(same)))

# ---------- 字 ----------
print("\n字")
card_body = re.search(r"enum CardId\s*\{(.*?)\}", ids_src, re.S).group(1)
all_cards = [x for x in re.findall(r"^\s*(\w+),?\s*$", card_body, re.M) if x != "None"]
given = [c for r in rows for c in r["give"]]
dup = sorted({c for c in given if given.count(c) > 1})
check(not dup, "每个字只发一次" + ("" if not dup else ": 重复 " + str(dup)))
missing = [c for c in all_cards if c not in given]
check(not missing, f"{len(all_cards)} 个字全部进池" + ("" if not missing else ": 缺 " + str(missing)))
pairs = [("Sec", "Kill"), ("Myriad", "Arrow"), ("Strike", "Back"), ("Link", "Slash"), ("Qian", "Jun"), ("Heng", "Sao"), ("Tian", "Fa")]
split = [f"{a}{b}" for a, b in pairs
         if any((a in r["give"]) != (b in r["give"]) for r in rows)]
check(not split, "成词的两个字同关给" + ("" if not split else ": " + str(split)))
multi = [f"{r['ch'] + 1}-{r['slot'] + 1}" for r in rows
         if len(r["give"]) > 2 or (len(r["give"]) == 2 and tuple(r["give"]) not in pairs)]
check(not multi, "一关最多给一个字（成词对算一个）")
dry = [f"第 {ch + 1} 章" for ch in range(min(chapters, dig_from)) if not any(r["give"] for r in rows if r["ch"] == ch)]
check(not dry, "第十章为止每章都有新字或新词" + ("" if not dry else ": " + ", ".join(dry)))
extra = [f"{tag(r)} {r['give']}" for r in rows if dig_from <= r["ch"] <= 11 and r["give"]]
check(not extra, "铲子章不发新字" + ("" if not extra else ": " + ", ".join(extra)))

# ---------- 关底 ----------
print("\n关底")
order = ["BossDrum", "BossInkbag", "BossIron", "BossTwin", "BossWarden", "BossThunder", "BossMedic", "BossKing",
         "BossShade", "BossBell", "BossBell", "BossKing", "BossBell", "BossShade", "BossJudge", "BossAbyss",
         "BossMirror", "BossStar", "BossCelestial"]
finales = [r for r in rows if r["slot"] == size - 1]
check([r["main"] for r in finales] == order[:chapters],
      "章底按顺序是 " + " / ".join(o.replace("Boss", "") for o in order[:chapters]))
minis = [r for r in rows if r["slot"] == 4 and r["ch"] > 0]
mini_ok = []
for r in minis:
    expect = order[r["ch"] - 1]
    # 云海中段打影姬。上一章章底是墨王，基础血低于地宫小关底的钟魔，乘 4.3 追不上。
    if r["ch"] == 12:
        expect = "BossShade"
    mini_ok.append(r["main"] == expect)
check(all(mini_ok), "每章第 5 关重打上一章的章底")
early = [f"{r['ch'] + 1}-{r['slot'] + 1}" for r in rows[:size - 1] if r["bosses"]]
check(not early, "第一章前 8 关没有 boss")

base = {}
for m in re.finditer(r"case EnemyId\.(Boss\w+):[^\n]*\n\s*return new EnemyDef\(id,\s*([\d.]+)f,", enemy_src):
    base[m.group(1)] = float(m.group(2))
check(len(base) == len(set(order)), f"从 EnemyCatalog 抓到 {len(set(order))} 只 boss 的基础血: {len(base)}")


def boss_hp(r):
    total = 0.0
    for b in r["bosses"]:
        total += base.get(b, 0.0) * (2 if b == "BossTwin" and b == r["main"] else 1)
    return round(total * hp_of(r["ch"], r["slot"]))


fin_hp = [boss_hp(r) for r in finales]
drops = [f"第 {k + 1} 章" for k in range(1, len(fin_hp)) if fin_hp[k] <= fin_hp[k - 1]]
check(not drops, "章底 boss 总血逐章上升: " + " / ".join(map(str, fin_hp)))
mini_hp = [boss_hp(r) for r in minis]
drops = [f"第 {minis[k]['ch'] + 1} 章" for k in range(1, len(mini_hp)) if mini_hp[k] <= mini_hp[k - 1]]
check(not drops, "小关底 boss 总血逐章上升: " + " / ".join(map(str, mini_hp)))
soft = [f"第 {r['ch'] + 1} 章" for r in minis if boss_hp(r) > fin_hp[r["ch"]]]
check(not soft, "小关底比本章章底软")

# ---------- 敌人 ----------
print("\n敌人放开顺序")
plan = {
    0: {"Walker", "Chubby", "Tall", "Ball", "BigHead"},
    1: {"Swarm", "Crawler", "Belt", "Runner", "Strafer"},
    2: {"Shield", "Splitter", "Sprinter"},
    3: {"Mender", "Bulwark"},
    4: {"Elite"},
    5: {"Warden"},
    8: {"Shade"},
    9: {"Monk"},
    14: {"Drummer"},
    15: {"Imp"},
    16: {"RuneGuard"},
    17: {"StarStepper"},
}
first = {}
for r in rows:
    for e in r["enemies"]:
        first.setdefault(e, r)
for ch, names in plan.items():
    got = {e for e, r in first.items() if r["ch"] == ch}
    check(got == names, f"第 {ch + 1} 章新兵 {sorted(got)}" + ("" if got == names else f"，应为 {sorted(names)}"))
late = {e for e, r in first.items() if r["ch"] > 5 and r["ch"] not in plan}
check(not late, "第七、八章不引入新兵；第二幕每章一只")

# ---------- 新鲜感 ----------
print("\n每关都有新东西（新字 / 新兵 / 格子变化 / 关底）")
bland = []
prev_mask = None
for r in rows:
    new_enemy = any(first[e] is r for e in set(r["enemies"]))
    fresh = r["give"] or new_enemy or r["bosses"] or r["mask"] != prev_mask
    if not fresh:
        bland.append(f"{tag(r)} {r['title']}")
    prev_mask = r["mask"]
check(not bland, "没有平淡关" + ("" if not bland else ": " + ", ".join(bland)))
# 第一章 6 关里有 5 关单排：同一屏怪太多，玩家还没摸清字就被淹了。
ch1_pure = {"Walker", "Chubby", "Tall", "Ball", "BigHead"}
odd = sorted({e for r in rows if r["ch"] == 0 for e in r["enemies"]} - ch1_pure)
check(not odd, "第一章只出纯墨兵" + ("" if not odd else f": {odd}"))

waves = [r["waves"] for r in rows]
check(min(waves[2:]) >= 3, f"第三关起每关至少 3 波（最少 {min(waves[2:])}）")

# ---------- 美术 ----------
print("\n美术")
enum_body = re.search(r"enum EnemyId\s*\{(.*?)\}", ids_src, re.S).group(1)
all_ids = [x for x in re.findall(r"^\s*(\w+),?\s*$", enum_body, re.M)]
mapped = set(re.findall(r"case EnemyId\.(\w+): return \"", sprite_src))
missing = [e for e in all_ids if e not in mapped and e != "Walker"]
check(not missing, f"{len(all_ids)} 个 EnemyId 都接了图" + ("" if not missing else ": 缺 " + str(missing)))

files = dict(re.findall(r'case EnemyId\.(\w+): return "([^"]+)"', sprite_src))
# 活动换皮：EventCast 每只都要有 evt_ 前缀的图。
evt_src = read("Data", "StageEvent.cs")
cast = re.search(r"EventCast = \{([^}]*)\}", evt_src).group(1).replace(" ", "").split(",")
evt_miss = [c for c in cast if not os.path.exists(os.path.join(ART, "evt_" + (files.get(c) or "walker") + ".png"))]
check(not evt_miss, f"活动 {len(cast)} 只换皮都有图" + ("" if not evt_miss else ": 缺 " + str(evt_miss)))
files["Walker"] = "walker"
nopng = [f"{e}->{f}.png" for e, f in files.items() if not os.path.exists(os.path.join(ART, f + ".png"))]
check(not nopng, f"{len(files)} 张贴图都在盘上" + ("" if not nopng else ": 缺 " + str(nopng)))

unreadable = []
for f in files.values():
    mp = os.path.join(ART, f + ".png.meta")
    if os.path.exists(mp) and "isReadable: 1" not in open(mp, encoding="utf-8").read():
        unreadable.append(f)
check(not unreadable, "全部 isReadable: 1（Flash 要 GetPixels）"
      if not unreadable else f"关掉了可读: {unreadable}")

# ---------- 经济 ----------
# 照 StageCatalog.Price 重算一遍：掉落是怪自己的固定属性，按 Density 铺开后每只掉满，
# 章节系数 DropMul 和丰年/疾行倍率分两次套、每次保底 1；宝箱按掉率算期望。
# 抽牌费用由「开放格数 × 目标抽牌数」反推，墨价从 72 关首通总收入推。
print("\n经济（金币 / 改装 / 墨）")
drop_of = {m.group(1): (int(m.group(2)), float(m.group(3))) for m in re.finditer(
    r"case EnemyId\.(\w+):[^\n]*\n\s*return new EnemyDef\(id,\s*[\d.]+f,\s*[\d.]+f,\s*(\d+),\s*([\d.]+)f", enemy_src)}
drop_of.setdefault("Walker", (2, 0.28))
hp_base = {m.group(1): float(m.group(2)) for m in re.finditer(
    r"case EnemyId\.(\w+):[^\n]*\n\s*return new EnemyDef\(id,\s*([\d.]+)f,", enemy_src)}
hp_base.setdefault("Walker", 4.5)
drop_pow = float(re.search(r"DropMul\(float t\) => Mathf\.Pow\(.+,\s*([\d.]+)f\)", enemy_src).group(1))
wave_span = [float(x) for x in re.findall(
    r"[\d.]+", re.search(r"ChapterWaveSpan\s*=\s*\{([^}]*)\}", core_src).group(1))]
wave_pad = [float(x) for x in re.findall(
    r"[\d.]+", re.search(r"ChapterWavePad\s*=\s*\{([^}]*)\}", core_src).group(1))]
last_hold = float(re.search(r"LastWaveHold\s*=\s*([\d.]+)f", core_src).group(1))
late_hold = float(re.search(r"LateChapterHold\s*=\s*([\d.]+)f", core_src).group(1))
final_hold = float(re.search(r"FinalChapterHold\s*=\s*([\d.]+)f", core_src).group(1))
chapter_mid = [float(x) for x in re.findall(
    r"[\d.]+", re.search(r"ChapterMidBodies\s*=\s*\{([^}]*)\}", core_src).group(1))]
chapter_open = [float(x) for x in re.findall(
    r"[\d.]+", re.search(r"ChapterOpenBodies\s*=\s*\{([^}]*)\}", core_src).group(1))]
ramp_open = float(re.search(r"RampOpen\s*=\s*([\d.]+)f", core_src).group(1))
ramp_late = float(re.search(r"RampLate\s*=\s*([\d.]+)f", core_src).group(1))
ramp_peak = float(re.search(r"RampPeak\s*=\s*([\d.]+)f", core_src).group(1))
ramp_boss = float(re.search(r"RampBossWave\s*=\s*([\d.]+)f", core_src).group(1))
chapter_bodies = [float(x) for x in re.findall(
    r"[\d.]+", re.search(r"ChapterBodies\s*=\s*\{([^}]*)\}", core_src).group(1))]
chapter_press = [float(x) for x in re.findall(
    r"[\d.]+", re.search(r"ChapterPress\s*=\s*\{([^}]*)\}", core_src).group(1))]
press_w1_share = float(re.search(r"PressWave1Share\s*=\s*([\d.]+)f", core_src).group(1))
press_w2_share = float(re.search(r"PressWave2Share\s*=\s*([\d.]+)f", core_src).group(1))
press_mid_share = float(re.search(r"PressMidShare\s*=\s*([\d.]+)f", core_src).group(1))
first_ease = [float(x) for x in re.findall(
    r"[\d.]+", re.search(r"FirstChapterEase\s*=\s*\{([^}]*)\}", core_src).group(1))]
chapter_ink = [float(x) for x in re.findall(
    r"[\d.]+", re.search(r"ChapterInk\s*=\s*\{([^}]*)\}", core_src).group(1))]
picks_per_cell = float(re.search(r" DraftPicksPerCell\s*=\s*([\d.]+)f", core_src).group(1))
first_picks_per_cell = float(re.search(r"FirstChapterPicksPerCell\s*=\s*([\d.]+)f", core_src).group(1))
second_picks_per_cell = float(re.search(r"SecondChapterPicksPerCell\s*=\s*([\d.]+)f", core_src).group(1))
budget_share = float(re.search(r"DraftBudgetShare\s*=\s*([\d.]+)f", core_src).group(1))
first_share = float(re.search(r"DraftFirstShare\s*=\s*([\d.]+)f", core_src).group(1))
first_share_by_ch = [float(x) for x in re.findall(
    r"[\d.]+", re.search(r"DraftFirstShareByChapter\s*=\s*\{([^}]*)\}", core_src).group(1))]
step_lift = float(re.search(r"DraftStepLift\s*=\s*([\d.]+)f", core_src).group(1))
first_chapter_step = int(re.search(r"DraftFirstChapterStep\s*=\s*(\d+)", core_src).group(1))


def drop(v, mul):
    return 0 if v <= 0 else max(1, round(v * mul))
dens_body = re.search(r"static int Density\(EnemyId id\)(.*?)\n        \}", enemy_src, re.S).group(1)
density = {}
pending = []
for line in dens_body.splitlines():
    c = re.search(r"case EnemyId\.(\w+):", line)
    if c:
        pending.append(c.group(1))
    r_ = re.search(r"return (\d+);", line)
    if r_ and pending:
        for e in pending:
            density[e] = int(r_.group(1))
        pending = []
chest_chance = float(re.search(r"ChestChance\s*=\s*([\d.]+)f", core_src).group(1))
chest_gold_share = float(re.search(r"ChestGoldShare\s*=\s*([\d.]+)f", core_src).group(1))
first_cost = int(re.search(r"FirstDraftCost\s*=\s*(\d+)", const_src).group(1))
start_gold = 6


def call_args(src, at):
    """从 '名字(' 的左括号开始，配对括号取出整段实参。"""
    depth, i = 0, at
    while i < len(src):
        if src[i] == "(":
            depth += 1
        elif src[i] == ")":
            depth -= 1
            if depth == 0:
                return src[at + 1:i], i + 1
        i += 1
    return "", len(src)


def waves_of(r):
    """逐波拆，并复刻 StageCatalog.Pace/Tile 和 RampCounts。

    平铺会把出场表整体后移一轮再追加一遍。RampCounts 再按每波密度把总血摊到各波，
    最后一波最密。
    怪量和波长都要跟着算，不然经济和时长对不上。
    """
    src = read("Data", f"StageChapter{r['ch'] + 1}.cs")
    starts = [m.start() for m in re.finditer(r"s\.Add\(P\(", src)] + [len(src)]
    b = src[starts[r["slot"]]:starts[r["slot"] + 1]]
    span = wave_span[min(r["ch"], len(wave_span) - 1)]

    out, i = [], 0
    while True:
        m = re.compile(r"\b(W|Boss)\(").search(b, i)
        if not m:
            break
        body, i = call_args(b, m.end() - 1)
        specs = [(float(t), e, int(n) if n else 1) for t, e, _, n in
                 re.findall(r"S\(([\d.]+)f,\s*(\w+)(?:,\s*(-?\d+))?(?:,\s*(\d+))?\)", body)]
        if m.group(1) == "Boss":
            boss = re.match(r"\s*(Boss\w+)", body).group(1)
            n_boss = 2 if boss == "BossTwin" else 1
            last = max([t for t, _, _ in specs], default=0.0)
            ev = [(0.3, boss, n_boss)] + [(t, e, n) for t, e, n in specs]
            out.append(dict(boss=True, dur=max(20.0, last + 10.0), specs=ev))
            continue
        if not specs:
            continue
        last = max(t for t, _, _ in specs)
        step_t = last + 1.5
        rounds = max(1, round(span / step_t)) if step_t > 0.1 else 1
        end = last + (rounds - 1) * step_t
        tiled = [(t + r * step_t, e, n) for r in range(rounds) for t, e, n in specs]
        out.append(dict(boss=False, dur=max(span, end + 5.5), specs=tiled))
    if r["ch"] >= 2 and out:
        pad = wave_pad[min(r["ch"], len(wave_pad) - 1)]
        for w in out:
            w["dur"] += pad
    if r["ch"] >= 1 and out:
        out[-1]["dur"] += last_hold
        if r["ch"] >= 6:
            out[-1]["dur"] += late_hold
        if r["ch"] >= 7:
            out[-1]["dur"] += final_hold
    body_mul = chapter_bodies[min(r["ch"], len(chapter_bodies) - 1)]
    if r["ch"] == 0 and r["slot"] < len(first_ease):
        body_mul *= first_ease[r["slot"]]
    waves = ramp_bodies(out, body_mul)
    waves = thicken_late_open(thicken_middle(waves, r["ch"]), r["ch"])
    return press_counts(waves, r["ch"])


def share(total, weight, floor):
    """复刻 StageCatalog.Share：按权重摊整数、每份不低于保底，零头按小数部分补。"""
    import math
    n = len(weight)
    out = [0] * n
    exact = [0.0] * n
    w_sum = sum(max(0.0, w) for w in weight)
    if w_sum <= 0:
        return out
    got = 0
    for i in range(n):
        if weight[i] <= 0:
            continue
        exact[i] = total * weight[i] / w_sum
        out[i] = max(floor[i], math.floor(exact[i]))
        got += out[i]
    diff = total - got
    if diff > 0:
        order = sorted((i for i in range(n) if weight[i] > 0), key=lambda i: (exact[i] - out[i], i), reverse=True)
        k = 0
        while diff > 0:
            out[order[k]] += 1
            diff -= 1
            k = (k + 1) % len(order)
    while diff < 0:
        best = max((i for i in range(n) if weight[i] > 0 and out[i] > floor[i]),
                   key=lambda i: out[i] - exact[i], default=None)
        if best is None:
            break
        out[best] -= 1
        diff += 1
    return out


def thicken_middle(waves, chapter):
    """复刻 RampCounts 末尾：第一波按 ChapterOpenBodies 收一截，中间几波按 ChapterMidBodies 加厚。"""
    if chapter < 2 or len(waves) < 4:
        return waves
    mid = chapter_mid[min(chapter, len(chapter_mid) - 1)]
    open_cut = chapter_open[min(chapter, len(chapter_open) - 1)]
    if open_cut < 0.99:
        waves[0]["specs"] = [
            (t, e, n if boss else max(1, round(n * open_cut)), boss)
            for t, e, n, boss in waves[0]["specs"]
        ]
    if mid > 1.01:
        for w in waves[1:-1]:
            w["specs"] = [
                (t, e, n if boss else max(n, round(n * mid)), boss)
                for t, e, n, boss in w["specs"]
            ]
    return waves


def thicken_late_open(waves, chapter):
    """复刻开局补厚。第四、五章前三波低于每秒 0.5 只的补到这个密度；第六章起一只补成一对。"""
    if len(waves) < 2:
        return waves
    if chapter in (3, 4):
        for w in waves[:min(3, len(waves) - 1)]:
            if w["boss"]:
                continue
            idx = [i for i, s in enumerate(w["specs"]) if not s[3] and s[2] > 0]
            have = sum(w["specs"][i][2] for i in idx)
            want = round(w["dur"] * 0.5)
            if not idx or want <= have:
                continue
            got = share(want, [w["specs"][i][2] for i in idx], [1] * len(idx))
            specs = list(w["specs"])
            for i, g in zip(idx, got):
                t, e, _, boss = specs[i]
                specs[i] = (t, e, g, boss)
            w["specs"] = specs
        return waves
    if chapter < 5:
        return waves
    for w in waves[:min(3, len(waves) - 1)]:
        if w["boss"]:
            continue
        w["specs"] = [(t, e, n if boss or n != 1 else 2, boss) for t, e, n, boss in w["specs"]]
    return waves


def press_counts(waves, chapter):
    """复刻 PressCounts：第五章起前两波少加，中间几波吃满，最后一波保收尾比例。boss 只数不动。"""
    press = chapter_press[min(chapter, len(chapter_press) - 1)]
    if press <= 1.001 or not waves:
        return waves
    extra = press - 1.0
    n_w = len(waves)
    for w, wave in enumerate(waves):
        if w == 0:
            mul = 1.0 + extra * press_w1_share
        elif w == 1 and n_w >= 4:
            mul = 1.0 + extra * press_w2_share
        elif w < n_w - 1:
            mul = 1.0 + extra * press_mid_share
        else:
            mul = press
        idx = [i for i, s in enumerate(wave["specs"]) if not s[3] and s[2] > 0]
        have = sum(wave["specs"][i][2] for i in idx)
        want = max(have, round(have * mul)) if have else 0
        if not idx or want == have:
            continue
        got = share(want, [wave["specs"][i][2] for i in idx], [1] * len(idx))
        specs = list(wave["specs"])
        for i, g in zip(idx, got):
            t, e, _, boss = specs[i]
            specs[i] = (t, e, g, boss)
        wave["specs"] = specs
    return waves


def ramp_bodies(waves, body_mul=1.0, open_lvl=None, ease_waves=0, ease=1.0, peak=None):
    """复刻 StageCatalog.RampCounts：整关杂兵总血按「波长 × 该波密度」分到每波，
    再按该波平均血换成只数，波内按出场表比例分。关底本人不动。"""
    n_w = len(waves)
    raws, floors, wave_raw, wave_hp, wave_floor, boss_wave = [], [], [], [], [], []
    hp_sum = 0.0
    for w in waves:
        raw, fl = [], []
        wr = wh = 0.0
        wf = 0
        bw = False
        for _t, e, n in w["specs"]:
            count = n * density.get(e, 1)
            if e.startswith("Boss"):
                raw.append(0.0)
                fl.append(0)
                bw = True
                continue
            raw.append(float(count))
            fl.append(1 if count >= 1 else 0)
            wr += count
            wh += count * hp_base.get(e, 4.5)
            wf += fl[-1]
        raws.append(raw)
        floors.append(fl)
        wave_raw.append(wr)
        wave_hp.append(wh)
        wave_floor.append(wf)
        boss_wave.append(bw)
        hp_sum += wh
    last = n_w - 1
    pre = sum(max(0.01, waves[w]["dur"]) for w in range(last))
    weight, cursor = [], 0.0
    for w in range(n_w):
        dur = max(0.01, waves[w]["dur"])
        if w == last and n_w > 1:
            lvl = ramp_boss if boss_wave[w] else (ramp_peak if peak is None else peak)
        else:
            u = min(1.0, max(0.0, (cursor + dur * 0.5) / pre)) if pre > 0.01 else 0.5
            opened = ramp_open if open_lvl is None else open_lvl
            lvl = opened + (ramp_late - opened) * u
            if w < ease_waves:
                lvl *= ease
        weight.append(dur * lvl if wave_raw[w] > 0 else 0.0)
        cursor += dur
    w_sum = sum(weight)
    goal = hp_sum * body_mul
    bodies = [goal * weight[w] / w_sum / (wave_hp[w] / wave_raw[w]) if weight[w] > 0 and w_sum > 0 else 0.0
              for w in range(n_w)]
    per_wave = share(max(1, round(sum(bodies))), bodies, wave_floor)
    out, cursor = [], 0.0
    for w in range(n_w):
        counts = share(per_wave[w], raws[w], floors[w])
        specs = []
        for k, (t, e, n) in enumerate(waves[w]["specs"]):
            boss = e.startswith("Boss")
            specs.append((cursor + t, e, n * density.get(e, 1) if boss else counts[k], boss))
        out.append(dict(boss=waves[w]["boss"], dur=waves[w]["dur"], specs=specs))
        cursor += waves[w]["dur"]
    return out


def econ(r):
    t = hp_of(r["ch"], r["slot"])
    dmul = max(0.1, t) ** drop_pow
    waves = waves_of(r)
    dur_total = sum(w["dur"] for w in waves)
    gold = kills = 0
    ink = hp_total = 0.0
    last_start = dur_total - waves[-1]["dur"]
    hp_last = 0.0
    paid = []   # (到账时刻, 金币)：出场后约 4 秒打死，同一拨里每只再晚 0.6 秒
    for wi, w in enumerate(waves):
        for t_abs, e, count, boss in w["specs"]:
            g, ink_one = drop_of.get(e, (2, 1))
            gold += count * drop(g, dmul)
            ink += count * ink_one * dmul * chapter_ink[min(r["ch"], len(chapter_ink) - 1)]
            hp = count * hp_base.get(e, 4.5) * t
            hp_total += hp
            if wi == len(waves) - 1:
                hp_last += hp
            paid += [(t_abs + 4 + 0.6 * k, drop(g, dmul)) for k in range(count)]
            if boss:
                continue
            kills += count
    cg = max(3, round(gold * 0.05))
    ci = max(2, round(ink * 0.15))
    chests = kills * chest_chance + (1 if r["bosses"] else 0)
    purse_all = gold + round(chests * chest_gold_share * cg)

    open_n = dig_cells if r["dig"] else max(1, len(open_cells(r)))
    if r["ch"] == 0:
        n_want = max(open_n + 1, round(open_n * first_picks_per_cell))
    elif r["ch"] == 1:
        n_want = max(open_n + 2, round(open_n * second_picks_per_cell))
    else:
        n_want = min(max(round(open_n * picks_per_cell), open_n + 2), open_n * 3)
    budget = (purse_all + start_gold) * budget_share
    floor = first_cost + r["ch"] * first_chapter_step
    used_share = first_share_by_ch[min(r["ch"], len(first_share_by_ch) - 1)]
    first_d = max(floor, round(budget / n_want * used_share))
    fitted = 2 * (budget - n_want * first_d) / (n_want * (n_want - 1)) if n_want > 1 else 0.0
    step = max(1.0, fitted * step_lift if fitted > 0 else 1.0)
    # 数一数这局的钱实际买得起几次抽牌。
    n_d, spent = 0, 0.0
    while spent + round(first_d + n_d * step) <= budget:
        spent += round(first_d + n_d * step)
        n_d += 1
    ink_all = ink + chests * (1 - chest_gold_share) * ci
    # 按到账时刻一路买抽牌，记下第 open_n 抽（棋盘铺满）落在哪一秒。
    paid.sort()
    wallet, bought, fill = float(start_gold), 0, None
    for at, g in paid:
        wallet += g
        while bought < n_d and wallet >= round(first_d + bought * step):
            wallet -= round(first_d + bought * step)
            bought += 1
            if bought == open_n:
                fill = at
    # 最后一波每秒的血 ÷ 前面几波每秒的血。关底波另算，boss 本人就是压力。
    last_dur = waves[-1]["dur"]
    pre_rate = (hp_total - hp_last) / max(1.0, last_start)
    peak = (hp_last / last_dur) / pre_rate if pre_rate > 0 and len(waves) > 1 else 0.0
    return dict(gold=gold, purse=purse_all, first=first_d, step=step, drafts=n_d, ink=ink_all,
                chests=chests, open=open_n, want=n_want, hp=hp_total, dur=dur_total,
                kills=kills, fill=fill, last_start=last_start, peak=peak, boss_end=waves[-1]["boss"])


eco = [econ(r) for r in rows]
# 抽牌起价现在是由「钱袋 ÷ 目标抽牌数」反推的，不再是一条自己写死的曲线，
# 所以只看它别掉到下限以下、且后期确实比前期贵，逐关的小起伏是内容差异，正常。
ch_first = [sum(e["first"] for e, r in zip(eco, rows) if r["ch"] == ch) / size for ch in range(chapters)]
check(min(e["first"] for e in eco) >= first_cost, f"抽牌起价都不低于下限 {first_cost}")
check(ch_first[-1] > ch_first[0] * 2, "抽牌起价末章明显高于首章: "
      + " / ".join(f"{x:.1f}" for x in ch_first))
ink_total = round(sum(e["ink"] for e in eco))

# 节奏：前面几波发育，最后一波压上来。最后一波的密度每关都要差不多，
# 忽高忽低就会出现「这关打不过、那关没挑战」。关底波 boss 本人就是压力，不算在内。
peaks = [(tag(r), e["peak"], r["ch"]) for e, r in zip(eco, rows) if not e["boss_end"]]
# 第四章起开局补厚了，收尾相对没那么陡。前三章仍要 1.4 倍，
# 第四、五章 1.3 倍，第六章起只要收尾不低于前面的平均。
def peak_floor(ch):
    if ch >= 5:
        return 1.0
    if ch >= 3:
        return 1.3
    return 1.4


odd = [f"{k}({p:.2f})" for k, p, ch in peaks if not peak_floor(ch) <= p <= 2.4]
check(not odd, "最后一波每秒的血高于前面几波（前三章 ≥1.4，第四五章 ≥1.3，第六章起 ≥1.0，上限 2.4）"
      + ("" if not odd else ": " + ", ".join(odd)))
print(f"  最后一波 / 前面几波（每秒血）: {min(p for _, p, _ in peaks):.2f} ~ {max(p for _, p, _ in peaks):.2f}")
# 头三关另打了折。中后段每格十来只是有意为之：怪够多，钱才够把格子铺满。
crowd = [f"{tag(r)}({e['kills']}/{e['open']})" for e, r in zip(eco, rows)
         if r["ch"] == 0 and e["kills"] > e["open"] * 13]
check(not crowd, "第一章每格不超过 13 只杂兵" + ("" if not crowd else ": " + ", ".join(crowd)))
print("  第一章杂兵 / 格数: " + "  ".join(f"{e['kills']}/{e['open']}" for e, r in zip(eco, rows) if r["ch"] == 0))

# 单局成长：一局的钱要够把开放格子铺满，第三章起还要够把大半格子顶到二三星。
# 铺不满，玩家一局里就永远看不到盘面长成型，也就没有「变强」那一下。
thin = [f"{r['ch'] + 1}-{r['slot'] + 1}({e['drafts']}<{e['open']})"
        for e, r in zip(eco, rows) if e["drafts"] < e["open"]]
check(not thin, "每关的钱都够铺满棋盘" + ("" if not thin else ": " + ", ".join(thin)))
# 而且要在关快结束之前铺满：格子还空着关就过了，玩家会觉得「还没玩完就结束了」。
def fill_note(e):
    return "没满" if e["fill"] is None else f"{e['fill'] / e['dur']:.0%}"


late_fill = [f"{tag(r)}({fill_note(e)})" for e, r in zip(eco, rows)
             if e["fill"] is None or e["fill"] > e["dur"] * 0.8]
check(not late_fill, "每关在 80% 时间之前铺满棋盘" + ("" if not late_fill else ": " + ", ".join(late_fill)))
fills = [e["fill"] / e["dur"] for e in eco if e["fill"] is not None]
print(f"  铺满时刻 / 整关时长: {min(fills):.0%} ~ {max(fills):.0%}，平均 {sum(fills) / len(fills):.0%}")
off = [f"{r['ch'] + 1}-{r['slot'] + 1}({e['drafts']}/{e['open']})"
       for e, r in zip(eco, rows) if r["ch"] >= 2 and not 1.8 <= e["drafts"] / e["open"] <= 2.4]
check(not off, "第三章起单局抽牌数落在开放格数的 1.8~2.4 倍" + ("" if not off else ": " + ", ".join(off)))
ch_draft = [sum(e["drafts"] for e, r in zip(eco, rows) if r["ch"] == ch) / size for ch in range(chapters)]
print("  单局抽牌（章均）: " + " / ".join(f"{x:.1f}" for x in ch_draft))

# 章间收入跨度：掉落跟着怪走之后整关收入是波次表加出来的和，没有公式兜底，
# 手写波次很容易把经济带漂，所以这里盯住它逐章上升、总跨度不失控。
ch_ink = [sum(e["ink"] for e, r in zip(eco, rows) if r["ch"] == ch) for ch in range(chapters)]
# 留 5% 容差：相邻两章差个一两个百分点是编队差异，差出一成以上才是内容缺口。
back = [f"第 {k + 1} 章" for k in range(1, chapters) if ch_ink[k] < ch_ink[k - 1] * 0.95]
check(not back, "章墨收入逐章不明显下滑: " + " / ".join(f"{x:.0f}" for x in ch_ink)
      + ("" if not back else "  回退于 " + ", ".join(back)))
ink_span = ch_ink[-1] / max(1, ch_ink[0])
check(8.0 <= ink_span <= 15.0,
      f"末章 / 首章墨收入 = {ink_span:.2f}（要 8~15：末章一局约长两倍半也难得多，"
      f"收益该高出一截，但高过 15 倍前期就白刷了）")

# 战力裕度：需 DPS 是「整关总血 ÷ 波次总时长」，满配 DPS 按当时能买到的锻造等级算。
# 单位任意，看的是比值的走势 —— 裕度应当逐章缓降，不能像原来那样从 5.6 塌到 2.9。
def forged_at(cleared):
    mul = 1.0
    emit = 2
    interval = 1.0
    for m in re.finditer(r'Name = "([^"]+)", Stat[^\n]*Amount = ([\d.]+)f[^\n]*\n[^\n]*\n\s*'
                         r'Cost = new\[\] \{[^}]*\},\s*Gate = new\[\] \{([^}]*)\}', forge_src):
        name, amount = m.group(1), float(m.group(2))
        lv = sum(1 for g in re.findall(r"\d+", m.group(3)) if int(g) <= cleared)
        if name == "伤害":
            mul = 1 + amount * 0.01 * lv
        elif name == "炮台数":
            emit = min(2 + int(amount) * lv, max_emitters)
        elif name == "射速":
            interval = max(0.2, 1 - amount * 0.01 * lv)
    # 暴击是赤焰皮肤的专属词条，不是人人都有，裕度按通用词条算。
    return emit / interval * mul


forge_src = read("Data", "ForgeCatalog.cs")
max_emitters = int(re.search(r"MaxEmitters\s*=\s*(\d+)", const_src).group(1))
head = []
for ch in range(chapters):
    part = [e for e, r in zip(eco, rows) if r["ch"] == ch]
    need = sum(e["hp"] for e in part) / max(1.0, sum(e["dur"] for e in part))
    # 盘面火力：铺满的格子各算一份，多出来的抽牌拿去升星，一星约顶半格。
    # 前两章每局抽得多了、怪也跟着厚了，只看锻造会误判成前期太紧。
    board = sum(min(e["drafts"], e["open"]) + 0.5 * max(0, e["drafts"] - e["open"]) for e in part) / len(part)
    head.append(forged_at(ch * size) * board / need)
# 前两章盘小、锻造还没起来，裕度天然偏低；但它们不能比第三章还松，否则前期就是白给。
# 第二章起格子还在逐章开，前面盘小、后面靠升级补，裕度允许缓降；
# 解锁新炮台那几章会有台阶式的回弹，所以不要求严格单调，只盯住曲线别塌。
print("  战力裕度（含盘面）: " + " / ".join(f"{x:.2f}" for x in head))
check(max(head[0], head[1]) < head[2],
      f"前两章裕度 {head[0]:.2f} / {head[1]:.2f} 低于第三章 {head[2]:.2f}（前期不能比中期还松）")
tail = head[1:]
check(min(tail) / max(tail) >= 0.5,
      f"第二章起裕度最低 / 最高 = {min(tail) / max(tail):.2f}（要 ≥0.50）")
slump = tail[-1] / tail[0]
check(slump >= 0.5, f"末章裕度 / 第二章裕度 = {slump:.2f}（要 ≥0.50，低于此说明后期战力跟不上血量）")

# 后期补强：只乘在出怪上（StageCatalog.ChapterLateHp），上面的「需 DPS」还是按关卡表算的，这里再除一遍。
# 线上存档：不到满改装就三星全通、打穿无尽 —— 原曲线第十章裕度是第二章的两倍。
# 所以也要卡上限：第五章起不能比第三四章松太多。
stage_src = read("Data", "StageCatalog.cs")
late_hp = [float(x) for x in re.search(r"ChapterLateHp = \{([^}]*)\}", stage_src).group(1).replace("f", "").split(",")]
late_hp = [late_hp[min(ch, len(late_hp) - 1)] for ch in range(chapters)]
head = [h / l for h, l in zip(head, late_hp)]
print("  后期怪血补强: " + " / ".join(f"{x:.2f}" for x in late_hp))
print("  战力裕度（补强后）: " + " / ".join(f"{x:.2f}" for x in head))
mid = (head[2] + head[3]) / 2
loose = max(head[4:]) / mid
check(loose <= 1.3, f"第五章起裕度最高 / 第三四章均值 = {loose:.2f}（要 ≤1.30，后期不能越打越松）")
check(all(l >= 1.0 for l in late_hp) and all(l == 1.0 for l in late_hp[:4]), "后期补强不降血、前四章不动")

# 字卡：第五章起怪血按「这章大致该有几级」抬一点，只补七成，升级的人摸得到变强。
# 没升级的人裕度会掉一截，掉多少要看得见；前四章必须完全不动。
study_src = read("Data", "StudyCatalog.cs")
study_per = float(re.search(r"PerLevel\s*=\s*([\d.]+)f", study_src).group(1))
study_share = float(re.search(r"HpShare\s*=\s*([\d.]+)f", study_src).group(1))
study_exp = [int(x) for x in re.findall(r"\d+", re.search(r"Expected\s*=\s*\{([^}]*)\}", study_src).group(1))]
study_hp = [1 + study_per * study_exp[min(ch, len(study_exp) - 1)] * study_share for ch in range(chapters)]
study_pow = [1 + study_per * study_exp[min(ch, len(study_exp) - 1)] for ch in range(chapters)]
print("  字卡预期等级: " + " / ".join(str(study_exp[min(ch, len(study_exp) - 1)]) for ch in range(chapters)))
print("  字卡怪血倍率: " + " / ".join(f"{x:.3f}" for x in study_hp))
print("  裕度（升到预期）: " + " / ".join(f"{h * p / s:.2f}" for h, p, s in zip(head, study_pow, study_hp)))
print("  裕度（一级没升）: " + " / ".join(f"{h / s:.2f}" for h, s in zip(head, study_hp)))
check(all(study_exp[ch] == 0 for ch in range(min(4, len(study_exp)))), "字卡预期等级前四章必须是 0（前四章难度不动）")
check(all(study_exp[i] <= study_exp[i + 1] for i in range(len(study_exp) - 1)), "字卡预期等级要逐章不降")
check(max(study_hp) <= 1.2, f"字卡怪血倍率最高 {max(study_hp):.3f}（要 ≤1.2，不升级也得能打）")
study_costs = [int(x) for x in re.findall(r"\d+", re.search(r"Cost\s*=\s*\{([^}]*)\}", study_src).group(1))]
study_full = sum(study_costs)
foil_m = re.search(r"float n = (\d+)\s*\+\s*\(Mathf\.Min\(s\.Chapter,\s*(\d+)\)\s*-\s*4\)", study_src)
foil_base = int(foil_m.group(1))
foil_cap = int(foil_m.group(2))
foil_main = sum(round((foil_base + (min(r["ch"], foil_cap) - 4)) * (2.0 if r["slot"] == size - 1 else 1.5 if r["bosses"] else 1.0))
                for r in rows if r["ch"] >= 4)
check(0.6 * study_full <= foil_main <= 1.45 * study_full,
      f"金箔首通主线 {foil_main} / 单张满级 {study_full} = {foil_main / study_full:.2f}（要 0.6~1.45，稀缺资源）")
item_src = read("Data", "ItemCatalog.cs")
chest_src = read("Data", "ChestCatalog.cs")
forge_cost = sum(int(x) for grp in re.findall(r"Cost = new\[\] \{([^}]*)\}", forge_src) for x in re.findall(r"\d+", grp))
# 道具：解锁只要卡，2~5 级花墨，复刻 ItemCatalog.NextPrice。
# 6 级起是通关后的墨坑（按 5 级价的固定倍数），不进首通比，否则买满永远超线。
max_lv = int(re.search(r"MaxLevel = (\d+)", item_src).group(1))
ink_base = int(re.search(r"InkBase = (\d+)", item_src).group(1))
ink_grow = float(re.search(r"InkGrow\s*=\s*([\d.]+)f", item_src).group(1))
ink_curve = int(re.search(r"InkCurve = (\d+)", item_src).group(1))
ink_mul = [float(x) for x in re.search(r"InkMul = \{([^}]*)\}", item_src).group(1).replace("f", "").split(",")]
ink_tail = [float(x) for x in re.search(r"InkTail = \{([^}]*)\}", item_src).group(1).replace("f", "").split(",")]
q_of = {"Green": 0, "Blue": 1, "Purple": 2}
quals = [q_of[q] for q in re.findall(r"Quality = ItemQuality\.(\w+), Cooldown", item_src)]
check(len(quals) == 10, f"道具 10 件，读到 {len(quals)} 件")
check(max_lv == ink_curve + len(ink_tail), f"道具满级 {max_lv} = 曲线 {ink_curve} + 后段 {len(ink_tail)} 级")


def item_price(q, level):
    step = ink_base * ink_mul[q]
    raw = (step * (1 + ink_grow * (level - 1)) if level < ink_curve
           else step * (1 + ink_grow * 3) * ink_tail[level - ink_curve])
    return round(raw / 5) * 5


item_cost = sum(item_price(q, lv) for q in quals for lv in range(1, ink_curve))
item_tail = sum(item_price(q, lv) for q in quals for lv in range(ink_curve, max_lv))
for q, name in enumerate(("普通", "高级", "稀有")):
    prices = [item_price(q, lv) for lv in range(1, max_lv)]
    check(prices == sorted(prices) and len(prices) == len(set(prices)),
          f"道具{name}升级价逐级上涨: {' / '.join(str(p) for p in prices)}")
    check(prices[ink_curve - 1] >= prices[ink_curve - 2] * 1.4,
          f"道具{name} 5→6 级 {prices[ink_curve - 1]} 至少是 4→5 级 {prices[ink_curve - 2]} 的 1.4 倍")
check(2 <= item_tail / item_cost <= 4,
      f"道具 6～满级墨价 {item_tail} / 1～5 级 {item_cost} = {item_tail / item_cost:.2f}（要 2～4，后三级比前五级贵，但不按早期余墨定价）")
card_body = re.search(r"CardNeed =\s*\{(.*?)\};", item_src, re.S).group(1)
card_rows = [[int(n) for n in re.findall(r"\d+", row)]
             for row in re.findall(r"new\[\] \{([^}]*)\}", card_body)]
check(len(card_rows) == 3 and all(len(row) == max_lv for row in card_rows),
      f"道具卡表 3 行、每行 {max_lv} 级")
for q, name in enumerate(("普通", "高级", "稀有")):
    row = card_rows[q]
    check(row == sorted(row) and len(row) == len(set(row)),
          f"道具{name}卡数逐级上涨: {' / '.join(str(n) for n in row)}")
    check(row[ink_curve] > row[ink_curve - 1],
          f"道具{name} 5→6 级要 {row[ink_curve]} 张，多于 4→5 级的 {row[ink_curve - 1]} 张")
for idx in range(max_lv):
    triple = [card_rows[q][idx] for q in range(3)]
    check(triple[0] >= triple[1] >= triple[2],
          f"升到 {idx + 1} 级的卡 普通 ≥ 高级 ≥ 稀有: {' / '.join(str(n) for n in triple)}")
for idx in range(ink_curve, max_lv):
    triple = [card_rows[q][idx] for q in range(3)]
    check(triple[0] > triple[1] > triple[2],
          f"升到 {idx + 1} 级的卡 普通 > 高级 > 稀有: {' / '.join(str(n) for n in triple)}")
skin_cost = sum(int(x) for x in re.findall(r"Name = \"[^\"]+\",[^\n]*Price = (\d+)", item_src))
sink = forge_cost + item_cost + skin_cost
# 胜利宝箱：普通关按轮换表发，boss 关金箱，章底首通皇家箱。首通一遍拿到的箱子墨算额外收入。
tiers = re.findall(r"Tier = ChestTier\.(\w+),[^\n]*\n\s*InkMin = (\d+), InkMax = (\d+)", chest_src)
chest_ink_of = {t: (int(a) + int(b)) / 2 for t, a, b in tiers}
cycle = re.findall(r"ChestTier\.(\w+)", re.search(r"Cycle =\s*\{([^}]*)\}", chest_src).group(1))
chest_ink, n_cycle, got = 0.0, 0, {}
for r in rows:
    if r["slot"] == size - 1:
        t = "Royal"
    elif r["bosses"]:
        t = "Gold"
    else:
        t = cycle[n_cycle % len(cycle)]
        n_cycle += 1
    got[t] = got.get(t, 0) + 1
    chest_ink += chest_ink_of[t]
chest_ink = round(chest_ink)
income = ink_total + chest_ink
# 买满的节奏：总价约为首通收入的 2.4~3.4 倍。九件时大约 3 倍；第十件回旋镖是紫，买满再多大约一成。
# 宝箱墨是额外收入，算进分母；超线就该降箱子里的墨，而不是砍通关墨。
ratio = sink / max(1, income)
check(2.4 <= ratio <= 4.4, f"墨价 / 首通墨收入 = {sink} / ({ink_total} + 宝箱 {chest_ink}) = {ratio:.2f}")
# 线上存档：结算页双倍墨几乎人人看，首通一遍的实际进账约是表上的 1.5~1.6 倍。
# 改装（90 关内开放的级）要比「首通 + 每关都看双倍」略贵或持平，买满得去打精英、重刷。
forge_open = 0
for m in re.finditer(r'Cost = new\[\] \{([^}]*)\},\s*Gate = new\[\] \{([^}]*)\}', forge_src):
    cost = [int(x) for x in re.findall(r"\d+", m.group(1))]
    gate = [int(x) for x in re.findall(r"\d+", m.group(2))]
    forge_open += sum(c for c, g in zip(cost, gate) if g <= chapters * size)
doubled = ink_total * 2 + chest_ink
check(0.9 <= forge_open / doubled <= 1.3,
      f"改装（{chapters * size} 关内开放的级）/ 首通墨收入（每关都看双倍）= {forge_open} / {doubled} = {forge_open / doubled:.2f}（要 0.9~1.3）")
chest_share = chest_ink / max(1, income)
check(chest_share <= 0.2, f"宝箱墨占首通墨收入 {chest_share:.0%}（要 ≤20%，箱子是添头，主收入还是打怪）")
print(f"  墨价明细：锻造 {forge_cost}  道具1～5级 {item_cost}  道具6～满级 {item_tail}  皮肤 {skin_cost}")
print("  首通宝箱: " + "  ".join(f"{k} {v}" for k, v in got.items()))
# 钻石：首通全关 + 新手礼包 + 一轮签到，够开几次箱、补几次体力。
const_dia = {k: int(v) for k, v in re.findall(r"(Diamond(?:Stage|Boss|Finale)|GiftDiamond)\s*=\s*(\d+)", const_src)}
check_dia = sum(int(x) for x in re.search(r"CheckDiamonds = \{([^}]*)\}", const_src).group(1).split(","))
dia = const_dia["GiftDiamond"] + sum(const_dia["DiamondFinale"] if r["slot"] == size - 1
                                     else const_dia["DiamondBoss"] if r["bosses"] else const_dia["DiamondStage"]
                                     for r in rows)
print(f"  钻石：首通全关 + 礼包 {dia}，一轮签到 {check_dia}")
check(dia >= 150, f"首通全关 + 礼包的钻石 {dia} 至少够开几只金箱（要 ≥150）")

# 炮台升级门槛：逐级不降、不超总关数、露面那一关就能买第一级，最后一级留到后几章。
stage_total = chapters * size
for m in re.finditer(r'Name = "([^"]+)", Stat[^\n]*\n[^\n]*Reveal = (\d+)[^\n]*\n\s*Cost = new\[\] \{([^}]*)\},\s*Gate = new\[\] \{([^}]*)\}', forge_src):
    name, reveal = m.group(1), int(m.group(2))
    cost = [int(x) for x in re.findall(r"\d+", m.group(3))]
    gate = [int(x) for x in re.findall(r"\d+", m.group(4))]
    # 写了 LockNote 的线可以先挂上以后章节的门槛，玩家看到的是「后续章节开放」。
    # 第一幕的线按第一幕 72 关看「最后一级留到后几章」，不因为加章就判失败。
    future = "LockNote" in m.group(0)
    ok = (len(cost) == len(gate) and gate == sorted(gate) and cost == sorted(cost)
          and (gate[-1] <= stage_total or future) and gate[0] == reveal
          and gate[-1] >= min(stage_total, 72) * 0.55)
    check(ok, f"炮台 {name}：门槛 {gate}  墨价 {cost}")
for ch in range(chapters):
    part = [(e, r) for e, r in zip(eco, rows) if r["ch"] == ch]
    print(f"  第 {ch + 1} 章  金币 " + " ".join(f"{e['purse']:>4}" for e, _ in part)
          + "  抽牌 " + " ".join(f"{e['drafts']:>2}" for e, _ in part)
          + f"  时长 {sum(e['dur'] for e, _ in part) / size:>5.0f}s"
          + f"  墨 {round(sum(e['ink'] for e, _ in part))}")

# ---------- 活动关 ----------
# 只数走 RampCounts，最后一波另乘 EventPeak。同一拍散到各列，不排成一列小队。
print("\n活动关")
evt_tiers = [(float(hp), float(cr), int(sp)) for hp, cr, sp in re.findall(
    r"Hp = ([\d.]+)f,\s*Crowd = ([\d.]+)f,\s*SpeedChapter = (\d+)", read("Data", "EventCatalog.cs"))]
evt_open = float(re.search(r"EventRampOpen = ([\d.]+)f", evt_src).group(1))
evt_ease_waves = int(re.search(r"EventEaseWaves = (\d+)", evt_src).group(1))
evt_ease = float(re.search(r"EventEase = ([\d.]+)f", evt_src).group(1))
evt_open_waves = int(re.search(r"EventOpenWaves = (\d+)", evt_src).group(1))
evt_open_batch = int(re.search(r"EventOpenBatch = (\d+)", evt_src).group(1))
evt_batch = int(re.search(r"EventBatch = (\d+)", evt_src).group(1))
evt_beat = float(re.search(r"EventBeat = ([\d.]+)f", evt_src).group(1))
evt_late_waves = int(re.search(r"EventLateWaves = (\d+)", evt_src).group(1))
evt_late_lanes = int(re.search(r"EventLateLanes = (\d+)", evt_src).group(1))
evt_finale_lanes = int(re.search(r"EventFinaleLanes = (\d+)", evt_src).group(1))
evt_peak = float(re.search(r"EventPeak = ([\d.]+)f", evt_src).group(1))
evt_cases = re.split(r"case \d+:|default:", re.search(r"EventWaves\(int tier\)\s*\{(.*)\n        \}", evt_src, re.S).group(1))
evt_cases = [c for c in evt_cases if "W(" in c]
evt_want = [6, 8, 10]
check(len(evt_cases) == 3 and len(evt_tiers) == 3, "活动三档的出场表、血量和怪量倍率都在")
check(evt_open_batch == 4 and evt_batch == 5 and 3.6 <= evt_beat <= 4.6
      and evt_open_waves == 2 and evt_late_waves == 2 and evt_late_lanes == 2 and evt_finale_lanes == 3,
      f"活动前 {evt_open_waves} 拍 {evt_open_batch} 只，之后每拍 {evt_batch} 只 / {evt_beat:.1f}s，"
      f"倒数第二波每拍 {evt_batch * evt_late_lanes} 只，最后一波每拍 {evt_batch * evt_finale_lanes} 只，散到各列")


def event_pack(n, lanes, batch):
    """复刻 EventStream 的摊拍：返回 (拍数, 每拍每列只数)。尾巴不够一拍就并回去。"""
    cap = batch * lanes
    beats = max(1, -(-n // cap))
    if beats > 1 and n - (beats - 1) * cap < lanes:
        beats -= 1
    base, extra = divmod(n, beats)
    lanes_out = []
    for b in range(beats):
        need = base + (1 if b < extra else 0)
        lane_base, lane_extra = divmod(need, lanes)
        lanes_out.append([lane_base + (1 if lane < lane_extra else 0) for lane in range(lanes)])
    return beats, lanes_out


evt_rates = []
evt_purses = []
for i, body in enumerate(evt_cases[:3]):
    t_hp, t_crowd, _sp = evt_tiers[i]
    waves = []
    for wb in re.split(r"\bW\(", body)[1:]:
        specs = [(float(t), e, int(n) if n else 1) for t, e, _, n in
                 re.findall(r"S\(([\d.]+)f,\s*(\w+)(?:,\s*(-?\d+))?(?:,\s*(\d+))?\)", wb)]
        last = max(t for t, _, _ in specs)
        waves.append(dict(boss=False, dur=max(8.0, last + 5.5), specs=specs))
    ramp = ramp_bodies(waves, t_crowd, evt_open, evt_ease_waves, evt_ease, evt_peak)
    early_cols = late_cols = 0
    early_min = 99
    for w, wave in enumerate(ramp):
        n = sum(count for _, _, count, _ in wave["specs"])
        lanes = evt_finale_lanes if w == len(ramp) - 1 else (
            evt_late_lanes if w >= len(ramp) - evt_late_waves else 1)
        batch = evt_open_batch if w < evt_open_waves else evt_batch
        beats, packed = event_pack(n, lanes, batch)
        wave["dur"] = max(evt_beat, beats * evt_beat)
        sizes = [sum(row) for row in packed]
        if lanes == 1:
            early_cols = max(early_cols, 1)
            early_min = min(early_min, min(sizes))
        else:
            late_cols = evt_late_lanes
        wave["sizes"] = sizes
    t = t_hp
    dmul = max(0.1, t) ** drop_pow
    gold = kills = 0
    hp_all = hp_last = 0.0
    per_wave = []
    for wi, w in enumerate(ramp):
        n_w = 0
        for _t, e, count, _b in w["specs"]:
            gold += count * drop(drop_of.get(e, (2, 1))[0], dmul)
            hp = count * hp_base.get(e, 4.5) * t
            hp_all += hp
            if wi == len(ramp) - 1:
                hp_last += hp
            n_w += count
        kills += n_w
        per_wave.append(n_w)
    purse = gold + round(kills * chest_chance * max(3, round(gold * 0.05)))
    dur = sum(w["dur"] for w in ramp)
    pre = dur - ramp[-1]["dur"]
    peak = (hp_last / ramp[-1]["dur"]) / ((hp_all - hp_last) / pre)
    evt_rates.append(hp_all / dur)
    evt_purses.append(purse)
    check(len(ramp) == evt_want[i], f"活动第 {i + 1} 档 {len(ramp)} 波（要 {evt_want[i]}）")
    check(90 <= dur <= 360, f"活动第 {i + 1} 档一局 {dur:.0f} 秒（要 90~360）")
    check(early_min >= 3, f"活动第 {i + 1} 档前期一拍最少 {early_min} 只（要 ≥3）")
    check(1.5 <= peak <= 4.2, f"活动第 {i + 1} 档最后一波每秒血是前面的 {peak:.2f} 倍（要 1.5~4.2）")
    sizes = " ".join(",".join(str(x) for x in w["sizes"]) for w in ramp)
    print(f"  第 {i + 1} 档  每波 {per_wave}  节拍 {evt_beat:.1f}s  共 {kills} 只  {dur:.0f}s  钱袋 {purse}")
    print(f"    每拍 {sizes}")
check(evt_rates[0] < evt_rates[1] < evt_rates[2] and evt_purses[0] < evt_purses[1] < evt_purses[2],
      "活动三档每秒血量和钱袋逐档上升")

# ---------- 秘卷与三字诀品质门禁（严禁缩水） ----------
# 每条二字秘卷 / 三字诀必须：
#   1. 在 SignaturePairs / SignatureTrios 中声明唯一 ShotFx Form；
#   2. 拥有专属 >=4 帧硬边卡通序列帧（*_shot_00..03.png 或 FlatBody 4 帧），严禁在 GlowShot.Art 中借用旧招/Boss 贴图；
#   3. CodexPanel 按 Form 动态查表，禁止硬编码索引截断导致图标串成定海针；
#   4. 每条三字诀及二幕起秘卷必须接入 PairFxView 专属多段演出与 AudioBus.PairTrigger；
#   5. 每条三字诀标记均须纳入 ResolveAbyssVortex 破渊壁白名单。
print("\n秘卷与三字诀品质门禁")
VFX_DIR = os.path.join(REPO, "Assets", "Resources", "Art", "Vfx")
pairs_src = read("Data", "SignaturePairs.cs")
trios_src = read("Data", "SignatureTrios.cs")
glow_src = read("View", "GlowShot.cs")
vfx_src = read("View", "InkVfx.cs")
codex_src = read("UI", "CodexPanel.cs")
pairfx_src = read("View", "PairFxView.cs")
audio_src = read("Core", "AudioBus.cs")
finale_src = read("Battle", "BattleWorld.Finale.cs")
importer_src = open(os.path.join(REPO, "Assets", "Editor", "InkArtImporter.cs"), encoding="utf-8").read()

pair_entries = re.findall(r'Name\s*=\s*"([^"]+)"[^}]*?Form\s*=\s*ShotFx\.(\w+)', pairs_src, re.S)
trio_entries = re.findall(r'Name\s*=\s*"([^"]+)"[^}]*?Form\s*=\s*ShotFx\.(\w+)', trios_src, re.S)
trio_total = len(re.findall(r"new SignatureTrio\b", trios_src))
pair_total = len(re.findall(r"new SignaturePair\b", pairs_src))
check(len(trio_entries) == trio_total and trio_total >= 7,
      f"三字诀全部 {len(trio_entries)}/{trio_total} 条均声明了专属 ShotFx.Form")
check(len(pair_entries) == pair_total and pair_total >= 19,
      f"二字秘卷全部 {len(pair_entries)}/{pair_total} 条均声明了专属 ShotFx.Form")

all_forms = [f for _, f in pair_entries] + [f for _, f in trio_entries]
dup_forms = sorted({f for f in all_forms if all_forms.count(f) > 1})
check(not dup_forms, "全部秘卷/三字诀 ShotFx.Form 唯一无复用" if not dup_forms else f"存在重复 Form: {dup_forms}")

# 解析 GlowShot.FormKey 和 InkVfx.Flat 映射
form_keys = dict(re.findall(r'case ShotFx\.(\w+):\s*return\s*"([^"]+)";', glow_src))
flat_map = {}
for m in re.finditer(r'case ShotFx\.(\w+):\s*body\s*=\s*(?:Pair|Ramp|One)\("([^"]+)"', vfx_src):
    flat_map[m.group(1)] = m.group(2)
for m in re.finditer(r'case ShotFx\.(\w+):[^\n]*\n\s*body\s*=\s*new FlatBody\s*\{[^}]*Frames\s*=\s*"([^"]+)"', vfx_src, re.S):
    flat_map[m.group(1)] = m.group(2)

# 严禁 GlowShot.Art 把任意秘卷/三字诀 key 偷换重定向到旧图或 Boss 贴图
art_body = re.search(r"public static Sprite Art\(string name\)(.*?)\n        \}", glow_src, re.S).group(1)
bad_aliases = []
for name, form in pair_entries + trio_entries:
    key = form_keys.get(form)
    if key and re.search(rf'"{re.escape(key)}_shot"', art_body):
        bad_aliases.append(f"{name}({key}_shot)")
check(not bad_aliases, "GlowShot.Art 未借用/偷换任何秘卷或三字诀弹体图"
      if not bad_aliases else f"禁止借用旧图/Boss图: {bad_aliases}")

# 检查每条秘卷与三字诀的 4 帧硬边序列帧是否在盘上齐备
frame_gaps = []
for kind, entries in (("秘卷", pair_entries), ("三字诀", trio_entries)):
    for name, form in entries:
        if form == "FormCloudArrow":
            prefix = "cloud_arrow"
        elif form in flat_map:
            prefix = flat_map[form]
        elif form in form_keys:
            prefix = form_keys[form] + "_shot"
        else:
            frame_gaps.append(f"{kind}:{name}(缺 FormKey/Flat 映射)")
            continue
        frames = [i for i in range(4) if os.path.exists(os.path.join(VFX_DIR, f"{prefix}_{i:02d}.png"))]
        if len(frames) < 4:
            frame_gaps.append(f"{kind}:{name}({prefix}_00..03 仅有 {len(frames)} 帧)")
check(not frame_gaps, f"全部 {len(pair_entries)} 秘卷 + {len(trio_entries)} 三字诀均具备 ≥4 帧专属硬边序列帧"
      if not frame_gaps else f"缺专属 4 帧序列: {frame_gaps}")

# 检查 CodexPanel 动态按 SignatureTrios.All[trio].Form 取图，杜绝硬编码落入定海针
trio_frames_body = re.search(r"public static Sprite\[\] TrioFrames\(int trio\)(.*?)\n        \}", codex_src, re.S).group(1)
check("SignatureTrios.All[trio].Form" in trio_frames_body and "trio == 0 ?" not in trio_frames_body,
      "CodexPanel.TrioFrames 按 SignatureTrios.All[trio].Form 动态取图（无硬编码兜底）")

check('path.Contains("_shot_")' in importer_src and 'path.EndsWith("_shot.png")' in importer_src,
      "InkArtImporter 将全部 *_shot.png 与 *_shot_NN.png 锁为无压缩 flatVfx")

# 检查每条三字诀及二幕起秘卷均有专属 PairFxView 演出与 AudioBus.PairTrigger
play_body = re.search(r"public static void Play\(PairFx fx\)(.*?)\n        \}", pairfx_src, re.S).group(1)
audio_pair_body = re.search(r"public static void PairTrigger\(int kind, float size\)(.*?)\n        \}", audio_src, re.S).group(1)
form_to_pairfx = {
    "FormFireWheel": "FireWheel",
    "FormCloudArrow": "Cloud",
    "FormNeedle": "Needle",
    "FormBladeStorm": "BladeStorm",
    "FormHeavySweep": "HeavySweep",
    "FormStarMeteor": "StarMeteor",
    "FormNineThunder": "NineThunder",
    "FormCrumble": "Crumble",
    "FormCollapse": "Collapse",
    "FormWhirl": "Whirl",
    "FormRiposte": "Riposte",
    "FormGhostFire": "Ghost",
    "FormSoul": "Soul",
    "FormShockMirror": "ShockMirror",
}
pairfx_miss = []
audio_miss = []
# 所有三字诀 + 第二幕起（ThunderCut 之后的全部秘卷）均必须有专属 PairFxView 演出与音效
act2_pairs = [e for i, e in enumerate(pair_entries) if i >= 12]
for kind, entries in (("三字诀", trio_entries), ("二幕+秘卷", act2_pairs)):
    for name, form in entries:
        fx_const = form_to_pairfx.get(form, form.replace("Form", "", 1))
        if f"case PairFx.{fx_const}:" not in play_body:
            pairfx_miss.append(f"{kind}:{name}(PairFx.{fx_const})")
        if f"case PairFx.{fx_const}:" not in audio_pair_body:
            audio_miss.append(f"{kind}:{name}(PairFx.{fx_const})")
check(not pairfx_miss, f"全部 {len(trio_entries)} 三字诀与 {len(act2_pairs)} 二幕+秘卷均接入 PairFxView 专属多段爆发"
      if not pairfx_miss else f"PairFxView 漏接演出: {pairfx_miss}")
check(not audio_miss, "全部三字诀与二幕+秘卷均接入 AudioBus.PairTrigger 专属音效"
      if not audio_miss else f"AudioBus.PairTrigger 漏接音效: {audio_miss}")

# 检查全部三字诀标记均已纳入 ResolveAbyssVortex 破渊壁名单
trio_flags = re.findall(r"m\.(\w+)\s*=\s*true;", trios_src)
abyss_body = re.search(r"float ResolveAbyssVortex\([^)]*\)(.*?)\n        \}", finale_src, re.S).group(1)
abyss_miss = [fl for fl in trio_flags if f"m.{fl}" not in abyss_body]
check(not abyss_miss, f"全部 {len(trio_flags)} 个三字诀标记均纳入 ResolveAbyssVortex 破渊壁"
      if not abyss_miss else f"ResolveAbyssVortex 漏配三字诀: {abyss_miss}")

# ---------- 明细表 ----------
print("\n明细")
print("  关     名字    格子                    格数  血倍   波  新字            关底")
for r in rows:
    shape = "/".join(r["mask"])
    boss = "+".join(b.replace("Boss", "") for b in r["bosses"])
    print(f"  {tag(r)}   {r['title']:<5} {shape:<22} {len(open_cells(r)):>3}  {hp_of(r['ch'], r['slot']):>5.2f}  "
          f"{r['waves']:>2}  {','.join(r['give']):<14}  {boss}")

print()
if fail:
    print(f"有 {len(fail)} 项没过")
    sys.exit(1)
print("全部通过")
