import assert from "node:assert/strict";
import fs from "node:fs/promises";
import {createHash} from "node:crypto";
import {FileBlob, SpreadsheetFile, Workbook} from "@oai/artifact-tool";

// 在工程根目录运行。默认在 Temp 中预览，确认后加 --apply 更新工作簿。
// 仅处理下列正式页，保留已有字段、归档页和手写技能说明。
const files=[
  "Assets/Module/Battle/Excel/StageTable.xlsx",
  "Assets/Module/Battle/Excel/WaveTables.xlsx",
  "Assets/Module/Effects/Excel/EffectParameterTable.xlsx",
  "Assets/Module/Effects/Excel/EffectsTable.xlsx",
  "Assets/Module/Unit/Character/Excel/BreakthroughTable.xlsx",
  "Assets/Module/Unit/Character/Excel/CharacterLevelTable.xlsx",
  "Assets/Module/Unit/Character/Excel/CharacterSkillLevelTable.xlsx",
  "Assets/Module/Unit/Character/Excel/CharacterSkillTable.xlsx",
  "Assets/Module/Unit/Character/Excel/CharacterTable.xlsx",
  "Assets/Module/Unit/Enemy/Excel/EnemyLevelTable.xlsx",
  "Assets/Module/Unit/Enemy/Excel/EnemyTable.xlsx",
  "Assets/Module/Unit/Trinket/Excel/TrinketTables.xlsx",
  "Assets/Module/Unit/Weapon/Excel/WeaponLevelTable.xlsx",
  "Assets/Module/Unit/Weapon/Excel/WeaponTable.xlsx"
];
const out="Temp/TableNotes_01a20338";
const load=async path=>SpreadsheetFile.importXlsx(await FileBlob.load(path));
const hash=async p=>createHash("sha256").update(await fs.readFile(p)).digest("hex");
const fmt=v=>String(+Number(v).toFixed(4));
const pct=v=>fmt(100*v)+"%";
const statNames={atk:"攻击力",hp:"生命上限",def:"防御力",atk_pct:"攻击力",hp_pct:"生命上限",def_pct:"防御力",crit_rate:"暴击率",crit_dmg:"暴击伤害",energy_recharge:"能量恢复效率",dmg_bonus:"伤害加成",crit:"暴击率",critdmg:"暴击伤害"};
const stat=(key,value)=>{
  assert.ok(statNames[key],key);
  return statNames[key]+"+"+(["atk","def","hp"].includes(key)?fmt(value):pct(value));
};
const role={CH0221:"夏（乐队）",CH0209:"花子（泳装）"};
const kinds={Badge:"徽章",Bag:"背包",Charm:"护符",Hairpin:"发夹",Hat:"帽子",Necklace:"项链",Shoes:"鞋子",Gloves:"手套",Watch:"手表"};
const itemBook=await load("Assets/Module/Items/Excel/ItemTable.xlsx");
const items=new Map(itemBook.worksheets.getItemAt(0).getUsedRange().values.slice(3).map(([id,name])=>[id,name]));
function costs(s){
 return s.split(",").map(t=>{const [id,n]=t.split(":");assert.ok(items.has(id),id);return items.get(id)+"×"+n;}).join("、");
}

// 参数表每行一个命名参数。--parameters 只处理这一本，旧版按等级分行的工作簿先合并。
const meaning={
 "2210101.flatDamage":"夏普攻每发额外造成@点固定伤害。",
 "2210101.multiplier":"夏普攻每发按攻击力的%计算伤害，另加固定伤害。",
 "2210201.rounds":"夏每完成@轮普攻，触发一次治疗强化。",
 "2210201.healing":"夏的治疗量提高%。",
 "2210301.interval":"夏的大招立即治疗一次，之后每@秒治疗一次。",
 "2210303.radius":"夏的大招每次治疗自身及周围@米内的友军。",
 "2210303.healRatio":"夏的大招每次为每名目标恢复相当于夏攻击力%的生命。",
 "2210401.chance":"夏造成伤害时，有%的概率降低目标攻击力。",
 "2210401.lockout":"夏的天赋触发减攻后，@秒内不能再次触发。",
 "2211101.base":"夏没有节奏层数时，天赋使目标攻击力降低%。",
 "2211101.step":"夏每多1层节奏，减攻幅度增加~个百分点。满层按上限值计算。",
 "2211101.max":"夏达到4层节奏时，天赋使目标攻击力降低%。",
 "2090101.flatDamage":"花子普攻每发水弹额外造成@点固定伤害。",
 "2090101.multiplier":"花子每发水弹按攻击力的%计算伤害，另加固定伤害。",
 "2090201.multiplier":"花子的小技能对溅射范围内的每个敌人造成一次攻击力%的伤害。",
 "2090202.defDown":"敌人在花子的水池内时，防御力降低%。离开后解除。",
 "2090202.radius":"花子在最近敌人脚下生成水池，半径@米。",
 "2090301.atkBonus":"花子每蓄满1槽水，攻击力额外提高%。重复触发只刷新时间。",
 "2090302.multiplier":"花子大招6段全中共造成攻击力%的伤害，每段为总量的六分之一。",
 "2090401.atkBonus":"花子的天赋使自身攻击力提高%。",
 "2090401.critBonus":"花子的天赋使自身暴击伤害加成提高~个百分点。",
 "2090401.waterGain":"其他友军每释放一次大招，花子补充一整槽水量的%，最多存2槽。",
 "9010101.multiplier":"敌人近战命中时按攻击力的%计算伤害，另加固定伤害。",
 "9010101.flatDamage":"敌人近战每次命中额外造成@点固定伤害。"
};
function parameter(r,i){
 const sentence=meaning[r.paramId];
 assert.equal(r.paramId,r.effectId+"."+r.key);
 assert.ok(sentence,r.paramId);
 const [,left,mark,right]=sentence.match(/^(.*?)([%@~])(.*)$/);
 const nums=String(r.values).split(",");
 assert.ok(nums.every(n=>n.trim()&&Number.isFinite(Number(n))));
 const scale=mark==="@"?1:100, unit=mark==="%"?"%":"";
 const display=n=>fmt(Number(n)*scale)+unit;
 const text=nums.length===1?"各级共用｜"+left+display(nums[0])+right:
   "1～"+nums.length+"级｜"+left+display(nums[0])+"～"+display(nums.at(-1))+right;
 const cell="D"+i;
 const count='LEN('+cell+')-LEN(SUBSTITUTE('+cell+'&",",",",""))';
 const first='LEFT('+cell+',FIND(",",'+cell+'&",")-1)';
 const last='TRIM(RIGHT(SUBSTITUTE(","&'+cell+',",",REPT(" ",LEN('+cell+'))),LEN('+cell+')))';
 const number=x=>'ROUND('+x+'*'+scale+',4)&"'+unit+'"';
 const formula='=IF('+count+'=0,"各级共用","1～"&('+count+'+1)&"级")&"｜'+left+'"&'+number(first)
   +'&IF('+count+'=0,"","～"&'+number(last)+')&"'+right+'"';
 return {label:text,formula};
}

// 迁移只合并连续等级，兼顾原有单精度读数和数据来源。
function compact(source){
 assert.equal(source.worksheets.items.length,1);
 const sheet=source.worksheets.getItemAt(0);
 const rows=sheet.getUsedRange().values;
 if(rows[0][3]==="values")return source;
 assert.deepEqual(rows[0],["paramId","effectId","key","level","value","#descZh","#source"]);
 const groups=new Map();
 for(const [old,id,key,level,value,,origin] of rows.slice(3)){
   const pk=id+"."+key;
   assert.equal(old,pk+"."+level);
   assert.ok(Number.isFinite(value)&&Number.isInteger(level)&&level>=0,old);
   if(!groups.has(pk))groups.set(pk,{id,key,origin,levels:new Map()});
   const group=groups.get(pk);
   assert.equal(origin,group.origin);
   assert.ok(!group.levels.has(level),old);
   const n=Math.fround(value);
   let digits=1;
   while(Math.fround(Number(n.toPrecision(digits)))!==n)digits++;
   group.levels.set(level,String(Number(n.toPrecision(digits))));
 }
 const data=[["paramId","effectId","key","values","#descZh","#source"],
   ["string","int","string","string","string","string"],Array(6).fill("")];
 for(const [pk,{id,key,levels,origin}] of groups){
   const values=Array.from({length:levels.size},(_,j)=>levels.get(levels.size===1?0:j+1));
   assert.ok(values.every(v=>v!==undefined),pk);
   if(pk==="2090301.atkBonus"){
     assert.equal(new Set(values).size,1);
     values.length=1;
   }
   data.push([pk,id,key,values.join(","),"",origin]);
 }
 const order=[...new Set(data.slice(3).map(row=>Math.floor(row[1]/10000)))];
 const sorted=data.slice(3).sort((a,b)=>order.indexOf(Math.floor(a[1]/10000))-order.indexOf(Math.floor(b[1]/10000))||a[1]-b[1]);
 const book=Workbook.create();
 const tab=book.worksheets.add(sheet.name);
 tab.getRange("D4:D"+data.length).setNumberFormat("@");
 tab.getRange("A1:F"+data.length).values=[...data.slice(0,3),...sorted];
 tab.getRange("A1:F1").format.fill="#233746";
 tab.getRange("A1:F1").format.font={bold:true,color:"#FFFFFF"};
 tab.getRange("A2:F2").format.fill="#E4EBF0";
 tab.getRange("A3:F3").format.fill="#F2F5F7";
 return book;
}
const headers={
 EffectParameterTable:["参数主键，格式为效果ID.参数名","所属效果ID","脚本读取的参数名","单值共用，多值从1级起用英文逗号分隔。比例填小数。","中文效果说明（随数值更新，不导出）","原始数据来源，不导出"],
 CharacterSkillLevelTable:["目标等级，1为解锁天赋，2至10为技能升级","消耗材料及数量，按物品ID填写"],
 CharacterSkillTable:["技能ID","技能名","技能类型（普攻、小技能、大招、天赋）","等级上限","冷却时间（秒）","每次释放消耗的能量","基础回能值，普攻按命中计算","施放前是否需要目标","中文描述（不导出）。成长数值按1级至满级列出。","游戏内英文说明模板，引用技能字段和效果参数","技能图标","旧数据迁移说明，不导出"],
 EffectsTable:["效果ID，同一单位内唯一","效果名称","对应的 Lua 模块路径","所属角色ID，通用效果留空","生效方式（瞬时、限时、常驻）","持续时间（秒），非限时效果填0","重复施加（忽略、刷新、叠层并刷新）","叠层上限，不可叠加时填1","检查间隔（秒），0表示关闭周期检查","是否在面板显示状态图标","面板图标地址，空则使用默认图标","中文描述（不导出）。成长数值按1级至满级列出。","游戏内英文效果说明","旧数据迁移说明，不导出","战斗状态栏图标地址，空则不显示"]
};
function note(sheet,r,i){
 switch(sheet){
 case "EffectParameterTable":return parameter(r,i);
 case "CharacterSkillLevelTable":return (r.id===1?"解锁天赋":"技能升至"+r.id+"级")+"需"+costs(r.costItems)+"。";
 case "CharacterLevelTable":return r.expToNext? "升至"+(r.level+1)+"级需"+r.expToNext+"点经验和"+costs(r.costItems)+"。":"已满级，无需升级材料。";
 case "BreakthroughTable":return [1,2,3,4,5].map(n=>{
   const bonus=r["bonus"+n];
   const extra=bonus?bonus.split(";").map(b=>{const [k,v]=b.split(":");assert.ok(statNames[k]);return statNames[k]+"+"+v;}).join("、"):"无额外加成";
   return n+"阶上限"+r["cap"+n]+"级，"+extra+"。\n"+costs(r["cost"+n]);
 }).join("\n");
 case "CharacterTable":return role[r.id]+"，"+({Heal:"治疗辅助",DPS:"主力输出"})[r.archetype]+"。部署需"+r.cost+"点费用，能量上限"+r.maxEnergy+"，普攻射程"+r.range+"米。";
 case "EnemyLevelTable":return "敌人"+r.level+"级时，生命、攻击和防御分别按1级数值的"+pct(r.multiplier)+"计算，向下取整。";
 case "EnemyTable":return (r.isBoss?.trim()?"首领":"普通敌人")+"，突击步枪兵。1级生命"+r.hp+"，攻击"+r.atk+"，防御"+r.def+"。\n抵达守点扣除"+r.guardPointDamage+"点守点生命，击杀回能"+r.energyOnKill+"点。";
 case "WeaponLevelTable":return "武器"+r.level+"级时，基础属性和主属性为1级的"+pct(r.multiplier)+"。基础属性向下取整。";
 case "WeaponTable":{
   const special={crit_empower:"暴击后5秒内伤害提高"+pct(r.specialEffectValue),burst_pierce:"每射击3次，第3发额外造成"+pct(r.specialEffectValue)+"伤害"};
   assert.ok(special[r.specialEffectKey]);
   return role[r.unitId]+"的"+(r.unitId==="CH0221"?"制式手枪":"速射训练步枪")+"。1级"+stat(r.baseStatType,r.baseStatValue)+"，"+stat(r.mainStatType,r.mainStatValue)+"。\n特殊效果（占位文案）\n"+special[r.specialEffectKey]+"。";
 }
 case "TrinketTable":{
   const sub=[1,2,3].map(n=>stat(r["subStat"+n+"Type"],r["subStat"+n+"Value"]));
   return kinds[r.category]+"，品质"+r.quality+"。主属性为"+stat(r.mainStatType,r.mainStatValue)+"。\n副属性为"+sub.join("、")+"。"+(r.ensembleId?"属于合奏"+r.ensembleId.split("_")[1]+"。":"");
 }
 case "EnsembleTable":return "装备同一合奏且类别不同的3件饰品后，"+r.bonus.split(";").map(b=>stat(...b.split(":"))).join("、")+"。";
 case "StageTable":return "按守点剩余生命比例评级。"+r.rankThresholds.split(":").map((v,i)=>"SABC"[i]+"级至少"+v+"%").join("，")+"。\n低于"+r.rankThresholds.split(":")[3]+"%但守点仍存活，通关无评级。守点生命归零则失败。";
 default:{
   assert.ok(sheet.startsWith("Wave_"));
   const w=Number(r.waveId.slice(1));
   const cond=w===1?"开战":r.startCondition==="clear"?"场上敌人清空":"上一波出兵完毕";
   const events=r.timeNode.split(/[;；]/).map(t=>{
     const [,time,level,n]=t.match(/^(\d+)\[EN_Solider_AR_0001@(\d+):(\d+)\]$/);
     return "第"+time+"秒派出"+n+"名"+level+"级步枪兵";
   });
   return "第"+w+"波，"+cond+"后开始计时。\n"+r.enemyCreatePointId+"沿"+r.routeId+"，"+events.join("，")+"。";
 }
 }
}

const width=s=>Array.from(String(s??"")).reduce((n,c)=>n+(c.charCodeAt(0)>127?2:1),0);
function layout(tab,rows,index){
 const area=tab.getRangeByIndexes(0,0,rows.length,rows[0].length);
 const style=area.format;
 style.horizontalAlignment="left";
 style.verticalAlignment="center";
 style.wrapText=true;
 style.borders={preset:"all",style:"thin",color:"#B2BDC6"};
 style.autofitColumns();
 const widths=rows[0].map((_,j)=>{
   const max=Math.max(...rows.map(r=>Math.max(...String(r[j]??"").split("\n").map(width))));
   return Math.min(j===index?72:58,Math.max(10,max+4));
 });
 widths.forEach((size,j)=>{tab.getRangeByIndexes(0,j,rows.length,1).format.columnWidth=size;});
 style.autofitRows();
 rows.forEach((r,i)=>{
   const lines=Math.max(1,...r.map((v,j)=>String(v??"").split("\n").reduce((k,s)=>k+Math.max(1,Math.ceil(width(s)*1.09/(widths[j]-1))),0)));
   tab.getRangeByIndexes(i,0,1,r.length).format.rowHeight=lines*18+5;
 });
 if(!tab.name.startsWith("#")){
   tab.freezePanes.freezeRows(3);
   if(tab.name==="BreakthroughTable")tab.freezePanes.freezeColumns(1);
 }
}
function update(tab){
 const title=tab.name;
 const rows=tab.getUsedRange().values.map(r=>r.slice());
 if(title.startsWith("#")){layout(tab,rows,-1);return {rows};}
 const n=rows.length, labels=rows[0];
 if(headers[title]){
   rows[2]=headers[title].slice();
   if(title==="CharacterSkillLevelTable"&&labels.includes("#descZh"))
     rows[2].splice(labels.indexOf("#descZh"),0,"");
   assert.equal(rows[2].length,labels.length);
 }
 if(title==="EnemyTable"){
   rows[2][3]="1级生命，按敌人等级表的倍率成长";
   rows[2][19]="首领标记。留空为普通敌人，非空均为首领，填写 false 也会被识别为首领。";
 }
 if(title==="BreakthroughTable")for(let k=1;k<=5;k++)rows[2][3*k]="第"+k+"阶加成表达式，留空表示无加成";
 if(title.startsWith("Wave_"))rows[2][6]="留空表示上波出兵后计时，clear 表示清场后计时";
 if(title==="StageTable")rows[2][2]="关卡对应的波次页签名";
 tab.getRangeByIndexes(2,0,1,labels.length).values=[rows[2]];
 if(title==="CharacterSkillTable"&&process.argv.includes("--soaked")){
   const i=rows.findIndex(row=>row[0]===20902);
   assert.ok(i>=3);
   const col=labels.indexOf("#descZh");
   assert.equal(labels[col+1],"desc");
   const desc=[
     "在最近的敌人脚下留下固定水池，半径3米，持续20秒。\n落地时造成一次攻击力118%～225%的范围伤害。\n池内敌人防御力降低10.9%～20.7%，离开后解除。",
     "Creates a stationary pool with a {effect:2090202.radius} m radius at the nearest enemy for {effect:2090202.duration}s. The splash deals {effect:2090201.multiplier:percent} ATK damage once. Enemies lose {effect:2090202.defDown:percent} DEF only while inside."
   ];
   rows[i].splice(col,2,...desc);
   tab.getRangeByIndexes(i,col,1,2).values=[desc];
 }
 if(["EffectsTable","CharacterSkillTable"].includes(title)){
   layout(tab,rows,labels.indexOf("#descZh"));return {rows};
 }
 let index=labels.indexOf("#descZh");
 const add=index<0;
 if(add)index=labels.includes("desc")?labels.indexOf("desc"):labels.length;
 const notes=rows.slice(3).map((row,k)=>{
   const value=note(title,Object.fromEntries(labels.map((key,j)=>[key,row[j]])),k+4);
   const result=typeof value==="string"?{label:value}:value;
   assert.ok(result.label&&!/undefined|NaN|\[object/.test(result.label),title+" "+row[0]);
   return result;
 });
 if(add&&index===labels.length)
   tab.getRangeByIndexes(0,index,n,1).copyFrom(tab.getRangeByIndexes(0,index-1,n,1),"all");
 if(add)for(let j=labels.length-1;j>=index;j--){
   tab.getRangeByIndexes(0,j+1,n,1).copyFrom(tab.getRangeByIndexes(0,j,n,1),"all");
 }
 const caption=title==="EffectParameterTable"?headers[title][index]:"中文说明（不导出）";
 const values=["#descZh","string",caption,...notes.map(x=>x.label)];
 rows.forEach((r,i)=>r.splice(index,add?0:1,values[i]));
 const block=tab.getRangeByIndexes(0,index,n,1);
 block.setNumberFormat("General");
 block.values=values.map(t=>[t]);
 const formulas=notes.map(t=>[t.formula]);
 if(formulas[0][0])tab.getRangeByIndexes(3,index,n-3,1).formulas=formulas;
 if(title==="EnemyTable")tab.getRange("D4:F4").setNumberFormat("0.0");
 layout(tab,rows,index);
 return {rows,index,formulas};
}

await fs.mkdir(out,{recursive:true});
const ready=[];
for(const file of files){
 const isParameter=file.endsWith("/EffectParameterTable.xlsx");
 if(process.argv.includes("--soaked")&&!file.endsWith("/CharacterSkillTable.xlsx"))continue;
 if(process.argv.includes("--parameters")&&!isParameter)continue;
 const sha=await hash(file);
 const source=await load(file);
 const book=isParameter?compact(source):source;
 const expected=book.worksheets.items.map(update);
 book.recalculate();
 const dest=out+"/"+file.split("/").at(-1);
 const xlsx=await SpreadsheetFile.exportXlsx(book);
 await xlsx.save(dest);
 const check=await load(dest);
 for(const [i,tab] of check.worksheets.items.entries()){
   const {rows,index,formulas}=expected[i];
   const actual=tab.getUsedRange().values;
   assert.equal(actual.length,rows.length);
   for(let k=0;k<rows.length;k++)for(let j=0;j<rows[k].length;j++){
     assert.equal(actual[k][j],rows[k][j],tab.name+" "+(k+1)+","+j+" "+actual[k][j]+" != "+rows[k][j]);
   }
   if(tab.name==="EffectParameterTable"){
     assert.deepEqual(tab.getRangeByIndexes(3,index,rows.length-3,1).formulas,formulas);
     console.log((await check.inspect({kind:"table",sheetId:tab.name,range:"C4:E5",tableMaxRows:2,tableMaxCols:3,maxChars:320})).ndjson);
   }
   if(!tab.name.startsWith("#")&&(!tab.name.startsWith("Wave_")||tab.name.endsWith("0006"))){
     const start=index??rows[0].indexOf("#descZh");
     const left=String.fromCharCode(65+Math.max(0,start-1)),right=String.fromCharCode(65+start);
     const view=await check.render({sheetName:tab.name,range:left+"1:"+right+Math.min(6,rows.length),scale:1,format:"png"});
     await fs.writeFile(out+"/"+tab.name+".png",new Uint8Array(await view.arrayBuffer()));
   }
   if(tab.name==="EffectParameterTable"){
     const sample=rows.findIndex(row=>row[0]==="2090302.multiplier")+1;
     if(sample){
       const cell=tab.getRange("D"+sample);
       cell.values=[["4.5,5,6.42"]];check.recalculate();
       assert.ok(tab.getRange("E"+sample).values[0][0].includes("450%～642%"));
       cell.values=[["4.5"]];check.recalculate();
       assert.ok(tab.getRange("E"+sample).values[0][0].startsWith("各级共用｜"));
     }
   }
 }
 ready.push({dest,file,sha});
 console.log("OK",file);
}
if(process.argv.includes("--apply")){
 for(const {file,sha} of ready)assert.equal(await hash(file),sha,file+" 源文件已变化");
 for(const {file,dest} of ready)await fs.copyFile(dest,file);
}
