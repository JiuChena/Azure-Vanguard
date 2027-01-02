"""步枪兵独立配置，缺失行按列名补齐，保留其余单位。"""
import openpyxl
from SeedCH0167 import root, character, effects, save

unit = "EN_Solider_AR_0001"


def update(path, rows, extra=()):
    book = openpyxl.load_workbook(path)
    sheet = book.active
    fields = {cell.value: cell.column for cell in sheet[1]}
    for name, typ, desc in extra:
        if name in fields:
            continue
        column = sheet.max_column + 1
        for i, text in enumerate((name,typ,desc),1):
            sheet.cell(i,column,text)
        fields[name] = column
    positions = {cell.value: cell.row for cell in sheet["A"][3:]}
    for key, data in rows.items():
        line = positions.get(key,sheet.max_row+1)
        sheet.cell(line,1).value = key
        for name,value in data.items():
            sheet.cell(line,fields[name]).value = value
    save(book,path)


update(root / "Unit/Enemy/Excel/EnemyTable.xlsx", {
    unit: dict(skillEId=90102,skillQId=90103,talentSkillId=90104,maxEnergy=30,
               effectIds="9010101,9010201,9010301,9010401",bulletSpread=.06,atkInterval=2)
}, [("skillEId","int","小技能"),("skillQId","int","大招"),("talentSkillId","int","天赋"),
    ("maxEnergy","int","能量上限"),("effectIds","string","战前加载的效果")])


def skill(name,kind,cd,cost,gain,desc,note):
    return dict(name=name,type=kind,maxLevel=1,cooldown=cd,energyCost=cost,energyGain=gain,
                requiresTarget=kind!="talent",desc=desc,icon="NormalAttack",
                **{"#descZh":note,"#migrationNote":None})


update(character / "CharacterSkillTable.xlsx", {
    90101:skill("Rifle Burst","normal",0,0,5,"Fires three rounds. Each hit deals {effect:9010101.multiplier:percent} ATK plus {effect:9010101.flatDamage} damage.","三连发，每发造成55%攻击力加8点伤害，命中回复5能量。"),
    90102:skill("Focused Fire","e",8,0,15,"Aimed burst of three rounds, each dealing {effect:9010201.multiplier:percent} ATK plus {effect:9010201.flatDamage} damage.","瞄准三连发，每发造成85%攻击力加10点伤害，施放回复15能量。"),
    90103:skill("Suppressive Fire","burst",12,30,0,"Fires two bursts of three rounds. Each hit deals {effect:9010301.multiplier:percent} ATK plus {effect:9010301.flatDamage} damage.","消耗30能量，两轮各三发，每发造成70%攻击力加10点伤害。"),
    90104:skill("Dig In","talent",0,0,0,"Gains {effect:9010401.defBonus:percent} DEF on first contact.","首次遭遇阻挡时获得20%防御。")
})


def effect(name,key,desc,note,permanent=False):
    return dict(name=name,ownerId=unit,scriptKey="Effects/"+unit+"/"+key,
                lifetimeType="Permanent" if permanent else "Instant",duration=0,
                reapplyPolicy="Ignore",maxStacks=1,tickInterval=0,showInUI=False,desc=desc,
                **{"#descZh":note,"#migrationNote":None})


update(effects / "EffectsTable.xlsx", {
    9010101:effect("Rifle Burst","Round","Deals normal damage on impact.","步枪普攻单发命中伤害。"),
    9010201:effect("Focused Fire","SkillRound","Deals aimed shot damage on impact.","强化点射单发伤害。"),
    9010301:effect("Suppressive Fire","SkillRound","Deals suppression damage on impact.","压制射击单发伤害。"),
    9010401:effect("Dig In","DigIn","Increases DEF until removed.","首次遭遇阻挡后提升20%防御。",True)
})
params = {}
for eid,values in [(9010101,dict(multiplier=.55,flatDamage=8)),(9010201,dict(multiplier=.85,flatDamage=10)),
                   (9010301,dict(multiplier=.70,flatDamage=10)),(9010401,dict(defBonus=.2))]:
    for key,value in values.items():
        params[f"{eid}.{key}"] = dict(effectId=eid,key=key,values=str(value))
update(effects / "EffectParameterTable.xlsx",params)
