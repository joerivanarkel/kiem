// Draws every plant (kind, stage, condition) as SVG. Run: node tools/art.mjs
import fs from 'node:fs';
const out=new URL('../src/Kiem.App/Resources/Images/',import.meta.url);
const R=(n,f)=>Array.from({length:n},(_,i)=>f(i));
const leaf=(x,y,l,a,c,d)=>`<g transform="translate(${x} ${y}) rotate(${a})"><path fill="${c}" d="M0 0C${l*.2} ${-l*.36} ${l*.75} ${-l*.32} ${l} 0C${l*.72} ${l*.26} ${l*.25} ${l*.26} 0 0Z"/><path fill="${d}" d="M0 0Q${l*.5} ${-l*.05} ${l} 0C${l*.72} ${l*.26} ${l*.25} ${l*.26} 0 0Z"/></g>`;
const H=[0,24,44,64,80];
const COL={sun:'#ffc52e',tulip:'#f0476a',lav:'#8a63d2',poppy:'#ff5a3c',fern:'#3f9a48'};
function head(k,w){const c=w?'#b08d5b':COL[k],d=w?'#94724a':{sun:'#f09a1a',tulip:'#c92a52',poppy:'#d93a22'}[k];
 if(k=='sun')return R(14,i=>`<ellipse cx="0" cy="-15" rx="4.6" ry="10" fill="${i%2?c:d}" transform="rotate(${i*360/14})"/>`).join('')+`<circle r="10" fill="#5b3420"/><circle r="6" cx="-1" cy="-1" fill="#7a4a2b"/>`;
 if(k=='tulip')return `<path fill="${d}" d="M-13-24Q-4-17 0-28Q4-17 13-24Q17 1 0 3Q-17 1-13-24Z"/><path fill="${c}" d="M0-27Q11-12 0 3Q-11-12 0-27Z"/>`;
 return `<circle cx="-9" cy="-7" r="12" fill="${d}"/><circle cx="9" cy="-7" r="12" fill="${d}"/><circle cy="-15" r="12" fill="${c}"/><circle cy="1" r="12" fill="${c}"/><circle cy="-6" r="5.5" fill="#33202b"/>`}
function plant(k,s,w){
 const g=w?'#a39a5a':'#4fa548',dk=w?'#857b45':'#2f7d3b',h=H[s];
 const mound=`<path d="M-17 1Q0-10 17 1Z" fill="#6b432c"/>`;
 if(!s)return '<g transform="scale(1.9)">'+mound+`<ellipse cy="-5" rx="5" ry="3.6" fill="#d9a865"/>`+'</g>';
 if(k=='fern'&&s>1){const n=[0,0,3,5,7][s],L=26+s*13;return mound+'<g transform="scale(.84)">'+R(n,i=>{const a=(i/(n-1)-.5)*(w?2.9:2.1),ex=Math.sin(a)*L,ey=-Math.cos(a)*L*(w?.55:1)+Math.abs(a)*(w?22:8),cx=ex*.25,cy=-L*.75*(w?.8:1);let p='';for(let t=.2;t<1;t+=.1){const u=1-t,x=2*u*t*cx+t*t*ex,y=2*u*t*cy+t*t*ey,q=9.5*Math.sin(Math.PI*Math.min(1,t*.8+.18));let tx=2*u*cx+2*t*(ex-cx),ty=2*u*cy+2*t*(ey-cy);const m=Math.hypot(tx,ty);tx/=m;ty/=m;p+=`M${(x-ty*q+tx*4).toFixed(1)} ${(y+tx*q+ty*4).toFixed(1)}L${x.toFixed(1)} ${y.toFixed(1)}L${(x+ty*q+tx*4).toFixed(1)} ${(y-tx*q+ty*4).toFixed(1)}`}
  return `<path d="M0 0Q${cx} ${cy} ${ex} ${ey}${p}" fill="none" stroke="${i%2?dk:g}" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"/>`}).join('')+'</g>'}
 if(k=='lav'&&s>1){const n=s==2?3:5;return R(n,i=>{const a=(i-(n-1)/2)*(w?26:13),hh=h*(1-Math.abs(i-(n-1)/2)*.09);return `<g transform="rotate(${a})"><path d="M0 0V${-hh}" stroke="${dk}" stroke-width="2.6"/>${leaf(0,-6,h*.36,-70,g,dk)}${s>2?R(s==3?4:7,j=>`<ellipse cy="${-hh+j*5-4}" rx="${3+Math.min(j,3)}" ry="3.6" fill="${w?'#8d8078':s==3?(j%2?'#5d9a55':'#9a86c9'):j%2?'#8a63d2':'#a884ea'}"/>`).join(''):''}</g>`}).join('')+mound}
 const stem=w?`M0 0C-2 ${-h*.7} 0 ${-h} ${h*.26} ${-h*.92}Q${h*.44} ${-h*.86} ${h*.42} ${-h*.62}`:`M0 0Q3 ${-h/2} 0 ${-h}`;
 const A=w?[38,142]:[-32,-148],l=[0,17,24,28,31][s];let o=`<path d="${stem}" fill="none" stroke="${dk}" stroke-width="${2.6+s*.4}" stroke-linecap="round"/>`;
 const ys=s==1?[h*(w?.8:1)]:s==2?[h*.35,h*(w?.7:.95)]:[h*.22,h*.52];
 ys.forEach((y,i)=>o+=leaf(0,-y,l*(1-i*.15),A[0],g,dk)+leaf(0,-y,l*(1-i*.15),A[1],g,dk));
 if(s>2){const t=w?`translate(${h*.42} ${-h*.62}) rotate(165)`:`translate(0 ${-h})`;o+=`<g transform="${t}">${s==3?`<ellipse cy="-7" rx="7" ry="10" fill="${w?'#b08d5b':COL[k]}"/><path d="M-8-4Q-6 4 0 4Q6 4 8-4Q3-7 0-1Q-3-7-8-4Z" fill="${dk}"/>`:head(k,w)}</g>`}
 return o+mound}
const svg=(n,w,h,vb,b)=>fs.writeFileSync(new URL(n+'.svg',out),`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="${vb}">${b}</svg>\n`);
for(const [f,k] of Object.entries({fern:'fern',lavender:'lav',tulip:'tulip',sunflower:'sun',poppy:'poppy'}))for(let s=0;s<5;s++)for(const w of s?[0,1]:[0])svg(`plant_${f}_${s}${w?'_wilted':''}`,92,114,'-46 -112 92 114',plant(k,s,w));
const scene=(n,sky,hill,d)=>svg(n,720,340,'0 0 360 170',`<defs><linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${sky[0]}"/><stop offset="1" stop-color="${sky[1]}"/></linearGradient></defs><rect width="360" height="170" fill="url(#g)"/>${d}<path d="M0 118Q100 82 200 112T360 98V170H0Z" fill="${hill}"/><path d="M0 150H360V170H0Z" fill="#3d2519"/>`);
scene('scene_day',['#bfe4ee','#f1f6cd'],'#a5d294','<circle cx="306" cy="34" r="18" fill="#ffd45e"/>');
scene('scene_night',['#0f2740','#2d4f5b'],'#1d4a35','<circle cx="306" cy="34" r="14" fill="#f4efcf"/>'+[[40,24],[96,44],[150,18],[215,56],[260,24]].map(p=>`<circle cx="${p[0]}" cy="${p[1]}" r="1.6" fill="#ffffff"/>`).join(''));
const ic=(n,b)=>svg(n,24,24,'0 0 24 24',b);
ic('tab_today','<path d="M12 20C8 20 4.500 17 4.500 11C8.500 11.300 12 14 12 20Z" fill="#000"/><path d="M12 20C11 12 14 6.500 20.500 5C21 12.500 18 19 12 20Z" fill="#000"/>');
ic('tab_stats','<path d="M4 12h4v8H4zM10 5h4v15h-4zM16 9h4v11h-4z" fill="#000"/>');
ic('tab_settings','<path d="M4 7H20M4 12H20M4 17H20" stroke="#000" stroke-width="2" stroke-linecap="round" fill="none"/><circle cx="9" cy="7" r="2.800" fill="#000"/><circle cx="16" cy="12" r="2.800" fill="#000"/><circle cx="7" cy="17" r="2.800" fill="#000"/>');
