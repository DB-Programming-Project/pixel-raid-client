const fs=require('fs');
const src=fs.readFileSync('../../../last-raid-client.zip-main/skillTable.ts','utf8');
const grab=(name)=>{const i=src.indexOf('const '+name);const s=src.indexOf('[',src.indexOf('=',i));let d=0,j=s;for(;j<src.length;j++){if(src[j]=='[')d++;else if(src[j]==']'){d--;if(!d)break;}}return src.slice(s,j+1);};
const clean=t=>t.replace(/ as const/g,'');
const SPECS=eval(clean(grab('SPECS')));const EVO=eval(clean(grab('EVO_SPECS')));
const ms=fs.readFileSync('../../../last-raid-client.zip-main/monsterTable.ts','utf8');
const MON_DIST={ arrow: 104, magic: 94, lord: 102, wave: 0, ritual: 0, bomb: 98, spear: 78, slash: 48, shield: 52, heavy: 60, assassin: 70, slam: 62 };
const kinds=['slash','shield','arrow','magic','spear','bomb','ritual','heavy','assassin','lord'];
const meleeReach=k=>MON_DIST[k]+4;
const D=(n,o)=>Object.assign({n,kind:kinds[n-1]},o);
const a=ms.indexOf('export const MONSTERS');const s=ms.indexOf('[',ms.indexOf('=',a));let d=0,j=s;for(;j<ms.length;j++){if(ms[j]=='[')d++;else if(ms[j]==']'){d--;if(!d)break;}}
const MONSTERS=eval(clean(ms.slice(s,j+1)).replace(/\/\/[^\n]*/g,''));
fs.writeFileSync('tables.json',JSON.stringify({SPECS,EVO,MONSTERS},null,0));
console.log(SPECS.length,EVO.length,MONSTERS.length);
