FONTS='''
@font-face{font-family:'Mukta';font-weight:400;src:url(mukta-400-normal.ttf.woff2)}
@font-face{font-family:'Mukta';font-weight:600;src:url(mukta-600-normal.ttf.woff2)}
@font-face{font-family:'Mukta';font-weight:700;src:url(mukta-700-normal.ttf.woff2)}
@font-face{font-family:'Yatra One';font-weight:400;src:url(yatraone-400-normal.ttf.woff2)}
body{margin:0;font-family:'Mukta',sans-serif}h1,h2,button{margin:0}
.p{position:relative;width:390px;height:844px;overflow:hidden;box-sizing:border-box;font-family:'Mukta',sans-serif;color:#FFF6E2}
.a{position:absolute}
.btn{position:absolute;border-radius:999px;border:2.5px solid #E8B63A;font-family:'Yatra One';text-align:center;box-sizing:border-box}
.pri{background:#F2A33A;color:#2B2F77}.sec{background:#2B2F77;color:#FFF6E2;font-family:'Mukta';font-weight:700}
.pill{position:absolute;border:2px solid #E8B63A;border-radius:999px;background:rgba(23,27,77,.75);font-weight:700;box-sizing:border-box;display:flex;align-items:center;gap:6px;padding:0 12px;height:36px}
'''
FRAME='''<svg class="a" style="left:0;top:0" width="390" height="844" aria-hidden="true"><rect x="8" y="8" width="374" height="828" rx="26" fill="none" stroke="#E8B63A" stroke-width="2.5"/><rect x="14" y="14" width="362" height="816" rx="21" fill="none" stroke="#E8B63A" stroke-width="1" opacity=".7"/>
<g fill="#E8B63A"><circle cx="22" cy="22" r="3"/><circle cx="368" cy="22" r="3"/><circle cx="22" cy="822" r="3"/><circle cx="368" cy="822" r="3"/></g></svg>'''
LEAF='<svg width="20" height="20" viewBox="0 0 20 20"><path d="M3 17C3 8 8 3 17 3C17 12 12 17 3 17Z" fill="#3E8E5A" stroke="#E8B63A" stroke-width="1.2"/><path d="M4 16L13 7" stroke="#CFEFE8" stroke-width="1.2"/></svg>'
def mountain(x,y,s=1):
    return f'''<g transform="translate({x} {y}) scale({s})"><ellipse cx="0" cy="-34" rx="64" ry="48" fill="#9BE8A0" opacity=".25"/>
<path d="M-48 0L-30 -36L-14 -26L6 -62L26 -34L38 -42L50 0Z" fill="#3E8E5A" stroke="#E8B63A" stroke-width="2"/>
<path d="M-30 -36L-22 -20L-14 -26M6 -62L12 -36L26 -34" fill="none" stroke="#2c6b43" stroke-width="2"/>
<g fill="#FFE27A"><circle cx="-26" cy="-10" r="3.5"/><circle cx="-8" cy="-18" r="3.5"/><circle cx="12" cy="-14" r="3.5"/><circle cx="30" cy="-12" r="3.5"/><circle cx="2" cy="-44" r="3.5"/></g></g>'''
def hanuman(x,y,s=1,rot=-8):
    return f'''<g transform="translate({x} {y}) rotate({rot}) scale({s})">
<path d="M-34 0C-72 -6 -84 -40 -62 -58" fill="none" stroke="#C98A4B" stroke-width="6" stroke-linecap="round"/>
<path d="M-18 6L-56 18M-16 8L-50 34" stroke="#D99A5B" stroke-width="9" stroke-linecap="round"/>
<ellipse cx="0" cy="0" rx="32" ry="14" fill="#D99A5B"/><ellipse cx="-16" cy="4" rx="15" ry="13" fill="#D9472B"/><path d="M-30 2Q-16 10 -2 4" stroke="#E8B63A" stroke-width="3" fill="none"/>
<path d="M12 -6L32 -52" stroke="#D99A5B" stroke-width="9" stroke-linecap="round"/><circle cx="32" cy="-54" r="7" fill="#C98A4B"/>
<path d="M14 -2L46 -12" stroke="#D99A5B" stroke-width="8" stroke-linecap="round"/>
<circle cx="34" cy="-8" r="12" fill="#D99A5B"/><path d="M24 -16L28 -30L34 -22L40 -30L44 -16Z" fill="#E8B63A" stroke="#B8860B" stroke-width="1"/><circle cx="39" cy="-10" r="1.8" fill="#2B2F77"/><circle cx="14" cy="-6" r="4" fill="#E8B63A"/>
</g>'''
def ridges(top,h=844):
    return f'''<svg class="a" style="left:0;top:{top}px" width="390" height="{h-top}" viewBox="0 {top} 390 {h-top}" preserveAspectRatio="none">
<path d="M0 {top+30}L60 {top-20}L110 {top+10}L180 {top-40}L250 {top+8}L320 {top-26}L390 {top+14}V{h}H0Z" fill="#7a5aa0" opacity=".6"/>
<path d="M0 {top+70}L70 {top+20}L140 {top+60}L220 {top+10}L300 {top+56}L390 {top+30}V{h}H0Z" fill="#4a3f8a"/>
<path d="M0 {top+110}L90 {top+70}L170 {top+104}L260 {top+66}L390 {top+100}V{h}H0Z" fill="#2B2F77"/></svg>'''
STARS=''.join(f'<circle cx="{x}" cy="{y}" r="{r}"/>' for x,y,r in [(40,120,1.5),(90,200,1),(150,90,1.2),(210,160,1),(270,100,1.6),(330,190,1),(360,80,1.2),(60,300,1),(300,280,1.3),(120,260,1),(240,330,1)])
def sky(c): return f'background:linear-gradient({c})'
SKY_N='#171b4d,#2B2F77 35%,#6b4c9c 65%,#E78AA5 85%,#F2A33A'
def title():
    return f'''<div class="p" style="{sky(SKY_N)}">
<svg class="a" style="left:0;top:0" width="390" height="844"><g fill="#FFF6E2" opacity=".8">{STARS}</g></svg>
<svg class="a" style="left:25px;top:60px" width="340" height="340" viewBox="0 0 340 340"><g stroke="#E8B63A" stroke-width="3" opacity=".9">{''.join(f'<line x1="170" y1="170" x2="{170+160*__import__("math").cos(i*0.2618):.1f}" y2="{170+160*__import__("math").sin(i*0.2618):.1f}"/>' for i in range(24))}</g>
<circle cx="170" cy="170" r="118" fill="#F2A33A" stroke="#E8B63A" stroke-width="4"/><circle cx="170" cy="170" r="100" fill="#FFD98A"/>
{mountain(150,150,1.1)}{hanuman(205,205,.8,-6)}</svg>
{ridges(430)}
<h1 class="a" style="left:0;right:0;top:420px;text-align:center;font-family:'Yatra One';font-size:42px;white-space:nowrap;color:#E8B63A;line-height:1;text-shadow:0 2px 0 #7a3d10">Sanjeevani Dash</h1>
<div class="a" style="left:0;right:0;top:476px;text-align:center;font-size:22px;color:#FFF6E2">संजीवनी</div>
<div class="a" style="left:0;right:0;top:520px;text-align:center;font-size:15px">Beat the dawn. Grow the garden.</div>
<button class="btn pri" style="left:55px;top:590px;width:280px;height:64px;font-size:28px">Play</button>
<button class="btn sec" style="left:85px;top:672px;width:220px;height:48px;font-size:17px">My garden · 0 of 4</button>
<div class="a" style="left:0;right:0;top:786px;text-align:center;font-size:12px;opacity:.9">Inspired by the Ramayana</div>{FRAME}</div>'''
def play():
    clouds=lambda x,y,s:f'<g transform="translate({x} {y}) scale({s})" fill="#3a2a70"><ellipse cx="0" cy="0" rx="40" ry="18"/><ellipse cx="-26" cy="8" rx="26" ry="14"/><ellipse cx="28" cy="8" rx="28" ry="14"/><path d="M4 18L-4 34L6 32L-2 48" stroke="#FFE27A" stroke-width="3" fill="none"/></g>'
    herbs=''.join(f'<g transform="translate({x} {y})"><circle r="13" fill="#FFE27A" opacity=".3"/><circle r="6" fill="#FFE27A" stroke="#E8B63A" stroke-width="1.5"/></g>' for x,y in [(190,520),(230,490),(270,474),(310,480),(350,500)])
    birds=''.join(f'<path d="M{x} {y}q6 -8 12 0q6 -8 12 0" stroke="#171b4d" stroke-width="2.5" fill="none" stroke-linecap="round"/>' for x,y in [(300,340),(330,360),(310,382)])
    return f'''<div class="p" style="{sky(SKY_N)}">
<svg class="a" style="left:0;top:0" width="390" height="844"><g fill="#FFF6E2" opacity=".8">{STARS}</g>{clouds(300,250,1.2)}{clouds(70,630,1)}{birds}{herbs}
{hanuman(120,470,1.15,-10)}{mountain(158,404,1.25)}</svg>
{ridges(650)}
<div class="pill" style="left:22px;top:30px;width:92px">{LEAF}<span style="font-size:18px">48</span></div>
<div class="a" style="left:0;right:0;top:20px;text-align:center"><div style="font-size:11px;letter-spacing:2px;font-weight:700;opacity:.85">DISTANCE</div><div style="font-family:'Yatra One';font-size:34px;line-height:1">1,240 m</div></div>
<button class="pill" style="left:332px;top:30px;width:36px;padding:0;justify-content:center;color:#FFF6E2;font-size:14px">II</button>
<div class="a" style="left:22px;right:22px;top:92px;font-size:11px;font-weight:700;letter-spacing:1px;display:flex;justify-content:space-between"><span>NIGHT</span><span>DAWN</span></div>
<div class="a" style="left:22px;right:22px;top:112px;height:12px;border-radius:6px;background:rgba(255,246,226,.2);border:1.5px solid #E8B63A"><div style="width:38%;height:100%;border-radius:5px;background:linear-gradient(90deg,#6b4c9c,#F2A33A)"></div></div>
<div class="a" style="left:40px;right:40px;top:700px;background:#FFF6E2;color:#2B2F77;border:2px solid #E8B63A;border-radius:16px;padding:10px 14px;text-align:center;font-weight:600;font-size:15px;line-height:1.25">Hold to climb. Let go to glide.<br>Collect herbs and beat the sunrise.</div>
<svg class="a" style="left:0;top:0" width="390" height="844"><circle cx="195" cy="780" r="30" fill="none" stroke="#FFF6E2" stroke-width="3" opacity=".8"/><circle cx="195" cy="780" r="14" fill="#FFF6E2" opacity=".5"/></svg>
{FRAME}</div>'''
def summary():
    rows=[('Distance','1,240 m'),('Herbs collected','36'),('Longest glide','18 s'),('Storm hits','2')]
    r=''.join(f'<div style="display:flex;justify-content:space-between;font-size:17px;padding:3px 0"><span>{a}</span><b>{b}</b></div>' for a,b in rows)
    return f'''<div class="p" style="{sky('#2B2F77,#6b4c9c 40%,#E78AA5 70%,#F2A33A')}">
<svg class="a" style="left:0;top:0" width="390" height="844"><circle cx="195" cy="150" r="90" fill="#FFD98A" opacity=".35"/><circle cx="195" cy="150" r="62" fill="#FFE9A8" stroke="#E8B63A" stroke-width="3"/>{mountain(195,190,.9)}</svg>
{ridges(300)}
<h1 class="a" style="left:0;right:0;top:250px;text-align:center;font-family:'Yatra One';font-size:38px;color:#FFF6E2;line-height:1;text-shadow:0 2px 0 #7a3d10">Dawn has come</h1>
<div class="a" style="left:0;right:0;top:300px;text-align:center;font-size:15px">The mountain travelled a long way tonight.</div>
<div class="a" style="left:30px;right:30px;top:345px;background:#FFF6E2;color:#2B2F77;border-radius:20px;border:2.5px solid #E8B63A;padding:14px 20px"><div style="display:flex;justify-content:space-between;align-items:center;border-bottom:1.5px solid #E8B63A;padding-bottom:8px;margin-bottom:4px"><span style="font-weight:700;font-size:17px">Herbs banked</span><span style="font-family:'Yatra One';font-size:34px">+36</span></div>{r}</div>
<div class="a" style="left:30px;right:30px;top:636px;background:rgba(23,27,77,.8);border:2px solid #E8B63A;border-radius:16px;padding:12px 16px;font-size:14px;line-height:1.3"><div style="font-size:11px;font-weight:700;letter-spacing:1.5px;opacity:.85">READY TO PLANT</div><b style="font-size:17px">Mritasanjivani</b><br>Your terrace herb is ready in the garden.</div>
<button class="btn pri" style="left:50px;top:726px;width:290px;height:54px;font-size:24px">Plant herbs</button>
<button class="btn sec" style="left:90px;top:786px;width:210px;height:40px;font-size:17px">Fly again</button>{FRAME}</div>'''
def garden():
    terr=[('Mritasanjivani',150,300,230,'done'),('Vishalyakarani',112,385,266,'done'),('Sandhanakarani',78,470,300,'sel'),('Suvarnakarani',44,555,334,'lock')]
    t=''
    for name,x,y,w,st in terr:
        fill={'done':'#8fd18c','sel':'#B9E4A4','lock':'#9a9ab8'}[st]
        stroke='#E8B63A' if st=='sel' else '#3E8E5A'
        dash='stroke-dasharray="8 6"' if st!='done' else ''
        t+=f'<ellipse cx="195" cy="{y}" rx="{w/2+20}" ry="34" fill="{fill}" stroke="{stroke}" stroke-width="3" {dash}/>'
        if st=='done': t+=''.join(f'<circle cx="{195+dx}" cy="{y+dy}" r="6" fill="{c}"/>' for dx,dy,c in [(-50,-4,'#E78AA5'),(-20,8,'#FFE27A'),(14,-8,'#E78AA5'),(48,4,'#FFE27A'),(76,-6,'#E78AA5')])
    return f'''<div class="p" style="{sky('#1B1F55,#2B2F77 18%,#CFEFE8 19%,#9BD9A8 60%,#3E8E5A')}">
<div class="a" style="left:0;right:0;top:0;height:120px;background:#2B2F77"></div>
<div class="pill" style="left:22px;top:30px;width:40px;padding:0;justify-content:center;font-size:20px">‹</div>
<h1 class="a" style="left:70px;right:110px;top:30px;text-align:center;font-family:'Yatra One';font-size:26px;color:#E8B63A;line-height:36px">Herb garden</h1>
<div class="pill" style="left:290px;top:30px;width:80px">{LEAF}<span style="font-size:16px">132</span></div>
<div class="a" style="left:0;right:0;top:78px;text-align:center;font-size:12px">2 of 4 terraces planted</div>
<div class="a" style="left:60px;right:60px;top:98px;height:8px;border-radius:4px;background:rgba(255,246,226,.25)"><div style="width:50%;height:100%;border-radius:4px;background:#E8B63A"></div></div>
<svg class="a" style="left:0;top:0" width="390" height="844"><path d="M195 126L372 330L18 330Z" fill="#7a5aa0"/><path d="M195 126L236 178L195 168L154 178Z" fill="#FFF6E2" opacity=".9"/>{t}</svg>
<div class="a" style="left:0;right:0;top:268px;text-align:center;font-size:12px;font-weight:700;color:#2B2F77;opacity:0">.</div>
<div class="a" style="left:14px;right:14px;top:600px;bottom:14px;background:#2B2F77;border:2.5px solid #E8B63A;border-radius:24px;padding:16px 18px">
<div style="display:flex;justify-content:space-between;align-items:center"><span style="font-family:'Yatra One';font-size:24px">Sandhanakarani</span><span style="background:#FFF6E2;color:#2B2F77;border-radius:999px;font-size:11px;font-weight:700;padding:3px 10px;letter-spacing:1px">TERRACE 3</span></div>
<div style="font-size:14px;margin:4px 0 12px">Joins what is broken: the night lasts a little longer.</div>
<div style="display:flex;gap:12px"><div style="flex:1;border:2px solid #E8B63A;border-radius:14px;padding:8px;font-weight:700;font-size:14px;text-align:center;background:#3a3f95">Lotus beds</div><div style="flex:1;border:2px solid #E8B63A;border-radius:14px;padding:8px;font-weight:700;font-size:14px;text-align:center">Stone steps</div></div></div>
<button class="btn pri" style="left:34px;top:742px;width:322px;height:54px;font-size:22px">Plant · 90 Herbs</button>{FRAME}</div>'''
screens=[title(),play(),summary(),garden()]
cells=''.join(f'<div style="flex:none;width:390px;height:844px;border-radius:28px;overflow:hidden;box-shadow:0 8px 28px rgba(30,24,60,.35)">{s}</div>' for s in screens)
open('dash.html','w').write(f'<!doctype html><meta charset=utf-8><style>{FONTS}</style><body style="background:#EFE6D2"><div style="display:flex;gap:36px;padding:48px;width:max-content">{cells}</div>')
