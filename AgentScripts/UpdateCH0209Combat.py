"""按主键更新泳装花子的战斗数据。从项目根执行，随后运行 ExcelTableExporter。"""
from pathlib import Path
from decimal import Decimal, ROUND_HALF_UP
import openpyxl

character = Path("Assets/Module/Unit/Character/Excel")
effects = Path("Assets/Module/Effects/Excel")

# 历史迁移脚本只支持旧版逐级表，必须在改写任何工作簿之前检查。
source = openpyxl.load_workbook(effects / "EffectParameterTable.xlsx", read_only=True)
legacy = source.worksheets[0]["D1"].value == "level"
source.close()
if not legacy:
    raise SystemExit("This migration requires the legacy per-level parameter table.")


def update(path, rows):
    book = openpyxl.load_workbook(path)
    sheet = book.worksheets[0]
    keys = {c.value: c.row for c in sheet["A"][3:]}
    fields = {c.value: c.column for c in sheet[1]}
    for key, values in rows.items():
        for name, value in values.items():
            sheet.cell(keys[key], fields[name]).value = value
    book.save(path)


update(character / "CharacterTable.xlsx", {
    "CH0209": dict(profession="dealer", archetype="DPS", range=6.5, bulletSpread=0.1)
})

# 保留当前项目每级 5% 的线性成长，将坦克模板调整为中排输出。
def grow(base, level):
    return float((Decimal(base) * (100 + 5 * (level - 1)) / 100).quantize(Decimal("0.1"), ROUND_HALF_UP))


update(character / "Growth/CH0209_BaseStatsTable.xlsx", {
    lv: dict(hp=grow(950, lv), atk=grow(145, lv), **{"def": grow(38, lv)}) for lv in range(1, 81)
})

update(character / "CharacterSkillTable.xlsx", {
    20901: dict(name="Water Burst", desc="Fires 3 shots. Each deals {effect:2090101.multiplier:percent} ATK plus {effect:2090101.flatDamage} damage on hit."),
    20902: dict(name="Catch This!", cooldown=30, requiresTarget=True,
                desc="Deals {effect:2090201.multiplier:percent} ATK damage around the target. Enemies inside the pool lose {effect:2090202.defDown:percent} DEF. The pool lasts {effect:2090202.duration}s."),
    20903: dict(name="Summer Downpour", cooldown=12, energyCost=40, requiresTarget=True,
                desc="Deals {effect:2090302.multiplier:percent} ATK damage over 6 hits in a 60-degree cone. Spends 1 full Water Gauge to reset cooldown if available. Each cast costs {skill:energyCost} Energy."),
    20904: dict(name="Ready to Splash", desc="Gains {effect:2090401.atkBonus:percent} ATK and {effect:2090401.critBonus:percent} Crit DMG. Each other ally's EX fills {effect:2090401.waterGain:percent} of a Water Gauge (max 2). Filling a gauge grants {effect:2090301.atkBonus:percent} ATK for {effect:2090301.duration}s.", **{"#migrationNote": None})
})

def effect(name, desc, **values):
    return dict(name=name, desc=desc, **{"#migrationNote": None}, **values)


update(effects / "EffectsTable.xlsx", {
    2090101: effect("Water Burst", "Deals damage for one water shot."),
    2090201: effect("Catch This!", "Deals damage once to each enemy caught in the splash."),
    2090202: effect("Soaked", "Reduces DEF while inside the pool.", duration=20, tickInterval=0.2),
    2090301: effect("Full Gauge", "Increases ATK after filling a Water Gauge.", lifetimeType="Timed", duration=20, reapplyPolicy="Refresh", showInUI=True, icon="CH0209_EX"),
    2090302: effect("Summer Downpour", "Deals one of six hits in a cone."),
    2090401: effect("Ready to Splash", "Increases ATK and Crit DMG. Other allies' EX skills charge the Water Gauge.", tickInterval=0)
})

# 保持行位置稳定，重命名后的键同样允许重复执行。
path = effects / "EffectParameterTable.xlsx"
book = openpyxl.load_workbook(path)
sheet = book.worksheets[0]
for row in sheet.iter_rows(min_row=4):
    _, eid, key, lv = [c.value for c in row[:4]]
    if eid == 2090201:
        value = [1.18, 1.24, 1.30, 1.54, 1.60, 1.66, 1.90, 1.96, 2.01, 2.25][lv-1]
    elif eid == 2090202:
        key = "defDown"
        value = [.109, .114, .12, .141, .147, .152, .174, .18, .185, .207][lv-1]
    elif eid == 2090301:
        key, value = "atkBonus", .201
    elif eid == 2090302:
        value = [3.37, 3.60, 3.88, 4.22, 4.56, 4.89, 5.14, 5.40, 5.91, 6.42][lv-1]
    elif eid == 2090401 and key in ("defPercent", "atkBonus", "hpThreshold", "critBonus"):
        key, value = ("atkBonus" if key in ("defPercent", "atkBonus") else "critBonus"), .112
    else:
        continue
    row[0].value = f"{eid}.{key}.{lv}"
    row[2].value, row[4].value, row[5].value = key, value, "CH0209 combat tuning"

keys = {c.value for c in sheet["A"]}
for eid, key, value in [(2090401, "waterGain", .4), (2090202, "radius", 3)]:
    pk = f"{eid}.{key}.0"
    if pk not in keys:
        sheet.append([pk, eid, key, 0, value, "CH0209 combat tuning"])
book.save(path)
