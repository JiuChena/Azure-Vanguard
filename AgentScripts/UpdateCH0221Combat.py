"""按主键迁移乐队夏的技能。项目根执行后运行 ExcelTableExporter。"""
from pathlib import Path
from copy import copy
import openpyxl

character = Path("Assets/Module/Unit/Character/Excel")
effects = Path("Assets/Module/Effects/Excel")

# 历史迁移脚本只支持旧版逐级表，必须在改写任何工作簿之前检查。
source = openpyxl.load_workbook(effects / "EffectParameterTable.xlsx", read_only=True)
legacy = source.worksheets[0]["D1"].value == "level"
source.close()
if not legacy:
    raise SystemExit("This migration requires the legacy per-level parameter table.")


def update(path, rows, obsolete=()):
    book = openpyxl.load_workbook(path)
    sheet = book.worksheets[0]
    keys = {c.value: c.row for c in sheet["A"][3:]}
    fields = {c.value: c.column for c in sheet[1]}
    for key, values in rows.items():
        for name, value in values.items():
            sheet.cell(keys[key], fields[name]).value = value
    for index in sorted((keys[k] for k in obsolete if k in keys), reverse=True):
        sheet.delete_rows(index)
    book.save(path)


update(character / "CharacterTable.xlsx", {
    "CH0221": dict(profession="healer", archetype="Heal", range=6.5,
                   tags="Healer,Buffer,Indoor[Feeling_0],Outdoor[Feeling_3],Street[Feeling_3]",
                   effectIds="2210101,2210201,2210202,2210203,2210301,2210303,2210401,2211101")
})

update(character / "CharacterSkillTable.xlsx", {
    22101: dict(name="Sweet Stroke", desc="Fires 3 shots, each dealing {effect:2210101.multiplier:percent} ATK plus {effect:2210101.flatDamage} damage. Includes +1 m range and 11.2% faster bursts."),
    22102: dict(name="Planning and Management", cooldown=0, energyGain=0,
                desc="Every {effect:2210201.rounds} bursts, increases healing by {effect:2210201.healing:percent} for {effect:2210201.duration}s.", **{"#migrationNote": None}),
    22103: dict(name="Grand Resonance", cooldown=25,
                desc="Heals allies within {effect:2210303.radius} m for {effect:2210303.healRatio:percent} ATK now and every {effect:2210301.interval}s for {effect:2210301.duration}s. Grants 2 Sugar Rush stacks for {effect:2210202.duration}s. Costs {skill:energyCost} Energy."),
    22104: dict(name="Guided by Rock", desc="Every 6 Sugar Rush gained grants 1 Rhythm Up (max 4). Hits have a {effect:2210401.chance:percent} chance to reduce enemy ATK by {effect:2211101.base:percent} to {effect:2211101.max:percent} for {effect:2211101.duration}s, based on Rhythm Up. Cooldown: {effect:2210401.lockout}s.")
})


def effect(name, desc, icon, lifetime, duration=0, stacks=1, tick=0):
    return dict(name=name, desc=desc, lifetimeType=lifetime, duration=duration, tickInterval=tick,
                showInUI=bool(icon), icon=icon, hudIcon=None, maxStacks=stacks,
                reapplyPolicy="StackAndRefresh" if stacks > 1 else ("Refresh" if duration else "Ignore"),
                **{"#migrationNote": None})


update(effects / "EffectsTable.xlsx", {
    2210101: effect("Sweet Stroke", "Deals damage for one shot.", None, "Instant"),
    2210201: effect("Planning and Management", "Increases healing.", "CH0221_Skill", "Timed", 30),
    2210202: effect("Sugar Rush", "Counts toward Rhythm Up.", "CH0221_EX", "Timed", 25, 2),
    2210203: effect("Rhythm Up", "Strengthens Guided by Rock.", "CH0221_Talent", "Permanent", stacks=4),
    2210301: effect("Grand Resonance", "Periodically heals nearby allies.", "CH0221_EX", "Timed", 24, tick=.1),
    2210303: effect("Healing Pulse", "Heals allies in range.", None, "Instant"),
    2210401: effect("Guided by Rock", "Attacks may lower enemy ATK.", "CH0221_Talent", "Permanent"),
    2211101: effect("Off Beat", "Reduces ATK based on Rhythm Up.", "CH0221_Talent", "Timed", 20)
}, (2210200, 2210204, 2210400))

# 用项目十级技能曲线保留原作治疗倍率的首尾值。
path = effects / "EffectParameterTable.xlsx"
book = openpyxl.load_workbook(path)
sheet = book.worksheets[0]
indices = [c.row for c in sheet["B"][3:] if str(c.value).startswith("221") and c.value != 2210101]
start = min(indices)
style = [copy(c._style) for c in sheet[start]]
for i in reversed(indices):
    sheet.delete_rows(i)
rows = []


def param(eid, key, value):
    for lv, num in (enumerate(value, 1) if isinstance(value, list) else [(0, value)]):
        rows.append([f"{eid}.{key}.{lv}", eid, key, lv, num, "CH0221 combat tuning"])


param(2210201, "rounds", 15)
param(2210201, "healing", [.185, .195, .204, .241, .25, .26, .297, .306, .315, .353])
param(2210301, "interval", 2)
param(2210303, "radius", 5)
param(2210303, "healRatio", [.132, .142, .152, .165, .178, .192, .202, .212, .232, .252])
param(2210401, "chance", .2)
param(2210401, "lockout", 5)
param(2211101, "base", .026)
param(2211101, "step", .013)
param(2211101, "max", .079)
sheet.insert_rows(start, len(rows))
for r, values in enumerate(rows, start):
    for col, value in enumerate(values, 1):
        sheet.cell(r, col, value)._style = copy(style[col - 1])
book.save(path)
