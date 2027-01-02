"""以 CH0209 为样板新增一套独立配置。只补缺行，保留后续手调。"""
import re
from copy import copy
from pathlib import Path
import openpyxl
from openpyxl.styles import Border, Side

root = Path("Assets/Module")
character = root / "Unit/Character/Excel"
effects = root / "Effects/Excel"


def save(book, path):
    edge = Side(style="thin", color="FF808080")
    sheet = book.active
    for column in sheet.columns:
        width = 8
        for cell in column:
            text = str(cell.value or "")
            width = max(width, *(len(line) + sum(ord(c) > 127 for c in line)
                                 for line in text.split("\n")))
            align = copy(cell.alignment)
            align.horizontal = "left"
            align.wrap_text = True
            cell.alignment = align
            cell.border = Border(left=edge, right=edge, top=edge, bottom=edge)
        sheet.column_dimensions[column[0].column_letter].width = min(64, width + 2)
    for row in sheet.rows:
        sheet.row_dimensions[row[0].row].height = None
    book.save(path)


def translated(value):
    if type(value) is int and re.fullmatch("209[0-9]{2}([0-9]{2})?", str(value)):
        return int("167" + str(value)[3:])
    if not isinstance(value, str):
        return value
    for src, dst in [("CH0209","CH0167"), ("2090","1670"), ("Hanako[Swimsuit]","Reisa"),
                     ("花子（泳装）","玲纱"), ("花子[泳装]","玲纱"), ("Water Burst","Triple Shot"),
                     ("Catch This!","Mark the Spot"), ("Summer Downpour","Star Barrage"),
                     ("Ready to Splash","Rising Star"), ("Water Gauge","Star Gauge"),
                     ("Soaked","Marked"), ("water shot","pellet"), ("splash","blast"),
                     ("pool","field"), ("水池","标记区"), ("水柱","弹幕"), ("水量","星能"),
                     ("水弹","弹丸"), ("Volley-7 Rifle","Starlight Shotgun"),
                     ("Rapid-fire training rifle tuned for suppression. (placeholder)","A shotgun tuned for short bursts."),
                     ("训练步枪","霰弹枪"), ("Triple Shot","Double Tap")]:
        value = value.replace(src, dst)
    return value


def seed(path):
    book = openpyxl.load_workbook(path)
    sheet = book.active
    keys = {cell.value for cell in sheet["A"][3:]}
    changed = False
    for row in list(sheet.rows)[3:]:
        key = row[0].value
        if key != "CH0209" and not str(key).startswith("2090"):
            continue
        if translated(key) in keys:
            continue
        values = []
        for header, cell in zip(sheet[1], row):
            # 技能图沿用样板的已登记地址，避免空图。
            values.append(cell.value if header.value in ("icon", "hudIcon") else translated(cell.value))
        sheet.append(values)
        for src, dst in zip(row, sheet[sheet.max_row]):
            dst._style = copy(src._style)
        changed = True
    if changed:
        save(book, path)


def shotgun():
    for path in [character / "CharacterSkillTable.xlsx", effects / "EffectsTable.xlsx",
                 effects / "EffectParameterTable.xlsx"]:
        book = openpyxl.load_workbook(path)
        ws = book.active
        fields = {cell.value: cell.column for cell in ws[1]}
        dirty = False
        for row in list(ws.rows)[3:]:
            key = row[0].value
            if key in (16701,1670101) and ws.cell(row[0].row,fields["name"]).value in ("Triple Shot","Double Tap"):
                ws.cell(row[0].row,fields["name"]).value = "Double Tap"
                if key == 16701:
                    ws.cell(row[0].row,fields["desc"]).value = "Fires twice. Each shot deals {effect:1670101.multiplier:percent} ATK plus {effect:1670101.flatDamage} damage."
                ws.cell(row[0].row,fields["#descZh"]).value = "每轮两枪，每枪造成150%至258%攻击力加75至345点伤害。"
                dirty = True
            elif str(key).startswith("1670101."):
                from decimal import Decimal
                cell = ws.cell(row[0].row,fields["values"])
                src = next(r[fields["values"]-1].value for r in ws.rows if r[0].value==key.replace("1670","2090"))
                if cell.value == src:
                    cell.value = ",".join(str(round(Decimal(v)*Decimal("1.5"),4)) for v in src.split(","))
                    dirty = True
        if dirty:
            save(book,path)


if __name__ == "__main__":
    for path in [character / "CharacterTable.xlsx", character / "CharacterSkillTable.xlsx",
                 character / "BreakthroughTable.xlsx", root / "Unit/Weapon/Excel/WeaponTable.xlsx",
                 effects / "EffectsTable.xlsx", effects / "EffectParameterTable.xlsx"]:
        seed(path)
    shotgun()
    growth = character / "Growth/CH0167_BaseStatsTable.xlsx"
    if not growth.exists():
        book = openpyxl.load_workbook(character / "Growth/CH0209_BaseStatsTable.xlsx")
        book.active.title = growth.stem
        for row in book.active.rows:
            for cell in row:
                if isinstance(cell.value, str):
                    cell.value = translated(cell.value)
        save(book, growth)
