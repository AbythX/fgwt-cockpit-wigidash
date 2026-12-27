import fs from 'node:fs';
const [,, dir, symbols, out] = process.argv;
const names = [...fs.readFileSync(symbols,'utf8').split("from 'lucide-react'")[0].matchAll(/^\s+([A-Z]\w*),/gm)].map(m=>m[1]);
const all = [...new Set([...names,'CircleDot','HeartPulse'])];
const kebab = n => n.replace(/([a-z])([A-Z0-9])/g,'$1-$2').toLowerCase();
const n = (a,k,d=0)=> k in a ? Number(a[k]) : d;
const conv = (tag,a)=>{ switch(tag){
 case 'path': return a.d;
 case 'line': return `M${a.x1} ${a.y1}L${a.x2} ${a.y2}`;
 case 'polyline': case 'polygon': { const p=a.points.trim().split(/[\s,]+/); let s=''; for(let i=0;i<p.length;i+=2) s+=(i?'L':'M')+p[i]+' '+p[i+1]; return s+(tag==='polygon'?'Z':''); }
 case 'circle': { const x=n(a,'cx'),y=n(a,'cy'),r=n(a,'r'); return `M${x-r} ${y}a${r} ${r} 0 1 0 ${2*r} 0a${r} ${r} 0 1 0 ${-2*r} 0Z`; }
 case 'rect': { const x=n(a,'x'),y=n(a,'y'),w=n(a,'width'),h=n(a,'height'),r=n(a,'rx',n(a,'ry')); return r?`M${x+r} ${y}h${w-2*r}a${r} ${r} 0 0 1 ${r} ${r}v${h-2*r}a${r} ${r} 0 0 1 ${-r} ${r}h${-(w-2*r)}a${r} ${r} 0 0 1 ${-r} ${-r}v${-(h-2*r)}a${r} ${r} 0 0 1 ${r} ${-r}Z`:`M${x} ${y}h${w}v${h}h${-w}Z`; }
 default: throw new Error('unsupported '+tag); } };
let body='';
for (const name of all) {
  const svg = fs.readFileSync(`${dir}/${kebab(name)}.svg`,'utf8').replace(/<svg[\s\S]*?>/,'').replace(/<!--.*?-->/g,'');
  const d=[...svg.matchAll(/<(\w+)\s([^>]*?)\/>/g)].map(m=>conv(m[1],Object.fromEntries([...m[2].matchAll(/([\w-]+)="([^"]*)"/g)].map(x=>[x[1],x[2]]))));
  if(!d.length) throw new Error('empty '+name);
  body+=`        { "${name}", new[] { ${d.map(x=>JSON.stringify(x)).join(', ')} } },\n`;
}
fs.writeFileSync(out,`// Generated from lucide-static 1.96.0 (ISC License, see THIRD-PARTY-NOTICES.md). Do not edit by hand.
namespace FgwtCockpit.Widget.Drawing;

/// <summary>The icons as SVG path data in a 24 x 24 box, by the names a layout uses.</summary>
internal static class IconData
{
    public static readonly Dictionary<string, string[]> Paths = new(StringComparer.Ordinal)
    {
${body}    };
}
`); console.log('icons',all.length);
