import random, math
from sanjeevani_build import FONTS, FRAME, LEAF, mountain, ridges, STARS
C=dict(ind='#2B2F77',dk='#171b4d',gold='#E8B63A',sf='#F2A33A',ver='#D9472B',pink='#E78AA5',grn='#3E8E5A',iv='#FFF6E2',aq='#CFEFE8')
CSS=FONTS+'''
.tile{fill:rgba(255,246,226,.10);stroke:rgba(232,182,58,.4);stroke-width:1.2}
.cap{position:absolute;left:0;right:0;text-align:center;font-size:11px;letter-spacing:2px;font-weight:700}
'''
# glyphs centred at 0,0, ~36px
def lotus(): return '<g>'+''.join(f'<ellipse cx="0" cy="-9" rx="5.5" ry="11" fill="#E78AA5" stroke="#fff" stroke-opacity=".6" transform="rotate({a})"/>' for a in(-60,-30,30,60,0))+'<circle r="4" fill="#FFE27A"/></g>'
def shell(): return '<g><path d="M0 13L-15 -3Q0 -18 15 -3Z" fill="#FFF6E2" stroke="#E8B63A" stroke-width="1.5"/><path d="M0 13L-8 -9M0 13L0 -12M0 13L8 -9" stroke="#d9b98a" stroke-width="1.2"/></g>'
def gem(c,c2): return f'<g><polygon points="0,-15 13,-3 0,15 -13,-3" fill="{c}" stroke="#fff" stroke-opacity=".7" stroke-width="1.3"/><polygon points="0,-15 13,-3 0,-3" fill="{c2}" opacity=".8"/><polygon points="0,-3 -13,-3 0,15" fill="#000" opacity=".15"/></g>'
def mari(): return '<g>'+''.join(f'<circle cx="{9*math.cos(i*math.pi/4):.1f}" cy="{9*math.sin(i*math.pi/4):.1f}" r="6" fill="#F2A33A" stroke="#D9472B" stroke-opacity=".5"/>' for i in range(8))+'<circle r="6" fill="#FFD36B"/></g>'
GL=[lotus,shell,lambda:gem('#3b6fe0','#8fb0ff'),lambda:gem('#d62b4b','#ff8da0'),mari]
def board(cols,rows,ts,x0,y0,seed=3,glyphs=GL,empty=(),extra='',scale=1.0):
    rnd=random.Random(seed); g=[[0]*cols for _ in range(rows)]
    for r in range(rows):
        for c in range(cols):
            while True:
                v=rnd.randrange(len(glyphs)); 
                if c>=2 and g[r][c-1]==v==g[r][c-2]: continue
                if r>=2 and g[r-1][c]==v==g[r-2][c]: continue
                break
            g[r][c]=v
    o=''
    for r in range(rows):
        for c in range(cols):
            cx=x0+c*ts+ts/2; cy=y0+r*ts+ts/2
            o+=f'<rect class="tile" x="{cx-ts/2+2}" y="{cy-ts/2+2}" width="{ts-4}" height="{ts-4}" rx="10"/>'
            if (r,c) in empty: continue
            o+=f'<g transform="translate({cx} {cy}) scale({scale})">{glyphs[g[r][c]]()}</g>'
    return o+extra
def page(inner,bg,frame=True):
    return f'<div class="p" style="background:{bg}">{inner}{FRAME if frame else ""}</div>'
def pill(x,y,w,txt,icon=''): return f'<div class="pill" style="left:{x}px;top:{y}px;width:{w}px">{icon}<span style="font-size:16px">{txt}</span></div>'
def topbar(level,moves,label='MOVES'):
    return pill(22,28,104,level)+f'<div class="a" style="left:0;right:0;top:18px;text-align:center"><div style="font-size:11px;letter-spacing:2px;font-weight:700;opacity:.85">{label}</div><div style="font-family:Yatra One;font-size:34px;line-height:1">{moves}</div></div><button class="pill" style="left:332px;top:28px;width:36px;padding:0;justify-content:center;color:#FFF6E2">II</button>'
def boosters(items,top=700):
    o=''
    for i,(n,k) in enumerate(items):
        x=34+i*108
        o+=f'<div class="a" style="left:{x}px;top:{top}px;width:96px;height:84px;border:2.5px solid #E8B63A;border-radius:18px;background:#2B2F77;text-align:center"><div style="font-family:Yatra One;font-size:15px;margin-top:14px">{n}</div><div style="font-size:12px;opacity:.9;margin-top:4px">x {k}</div></div>'
    return o
def meter(x,y,w,pct,label=''):
    return f'<div class="a" style="left:{x}px;top:{y}px;width:{w}px;height:14px;border-radius:7px;background:rgba(255,246,226,.2);border:1.5px solid #E8B63A"><div style="width:{pct}%;height:100%;border-radius:6px;background:linear-gradient(90deg,#4aa3a0,#E8B63A)"></div></div><div class="a" style="left:{x}px;top:{y-16}px;font-size:11px;font-weight:700;letter-spacing:1.5px">{label}</div>'
BGI='linear-gradient(#171b4d,#2B2F77 60%,#1d2a63)'
def scene(y):
    return f'''<svg class="a" style="left:22px;top:{y}px" width="346" height="112" viewBox="0 0 346 112"><defs><clipPath id="cl"><rect width="346" height="112" rx="16"/></clipPath><linearGradient id="sk" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3b3f9a"/><stop offset="1" stop-color="#F2A33A"/></linearGradient></defs><g clip-path="url(#cl)"><rect width="346" height="112" fill="url(#sk)"/>
<path d="M140 80L160 30L173 8L186 30L208 80Z" fill="#E8B63A" stroke="#B8860B"/><path d="M148 66H200M152 52H196M157 40H190" stroke="#D9472B" stroke-width="5"/>
<path d="M10 62C60 44 90 78 140 62S200 46 240 64S310 50 340 60" fill="none" stroke="#3E8E5A" stroke-width="8" stroke-linecap="round"/><path d="M6 80C60 70 120 90 346 78V112H0Z" fill="#CFEFE8" opacity=".9"/><path d="M0 92C50 82 110 100 170 90S290 82 346 94V112H0Z" fill="#4aa3a0"/>
<g fill="#F2A33A"><circle cx="40" cy="58" r="5"/><circle cx="70" cy="64" r="5"/><circle cx="100" cy="68" r="5"/></g><g fill="#D9472B"><circle cx="250" cy="58" r="5"/><circle cx="280" cy="62" r="5"/><circle cx="310" cy="56" r="5"/></g></g><rect x="1" y="1" width="344" height="110" rx="16" fill="none" stroke="#E8B63A" stroke-width="2"/></svg>'''
def boardframe(x,y,w,h): return f'<div class="a" style="left:{x}px;top:{y}px;width:{w}px;height:{h}px;border:3px solid #E8B63A;border-radius:20px;background:rgba(23,27,77,.55)"></div>'
# ---------- Manthan Match
def mm_play():
    goal='<div class="a" style="left:22px;right:22px;top:84px;height:52px;background:#FFF6E2;border:2px solid #E8B63A;border-radius:14px;color:#2B2F77;display:flex;align-items:center;justify-content:space-between;padding:0 16px"><div><div style="font-size:10px;letter-spacing:1.5px;font-weight:700">GOAL</div><div style="font-weight:700;font-size:15px">Raise 3 Ratnas</div></div><div style="display:flex;gap:8px">'+''.join(f'<div style="width:28px;height:34px;border-radius:14px 14px 6px 6px;border:2px dashed #2B2F77;{"background:#E8B63A;border-style:solid" if i==0 else ""}"></div>' for i in range(3))+'</div></div>'
    hint=f'<g transform="translate(0 0)"><rect x="{34+2*46+2}" y="{310+3*46+2}" width="88" height="42" rx="12" fill="none" stroke="#FFE27A" stroke-width="3" stroke-dasharray="6 4"/></g>'
    svg=f'<svg class="a" style="left:0;top:0" width="390" height="844">{board(7,8,46,34,310,seed=3,extra=hint)}</svg>'
    return page(topbar('Level 12',24)+goal+meter(22,172,346,38,'CHURN')+scene(190)[:0]+scene(188)+boardframe(28,304,334,380)+svg+boosters([('Conch',2),('Bloom',1),('Coil',3)],708),BGI)
def mm_cascade():
    emp=[(3,r) for r in range(2)]
    emp=[(r,c) for r in(3,) for c in range(1,6)]+[(4,2),(4,3),(4,4)]
    burst='<g fill="#FFE27A">'+''.join(f'<circle cx="{195+r*math.cos(a):.0f}" cy="{500+r*math.sin(a)*0.7:.0f}" r="{rr}"/>' for a,r,rr in [(i*0.5,30+(i%3)*22,3+(i%2)*2) for i in range(13)])+'</g>'
    spec=f'<g transform="translate({34+3*46+23} {310+6*46+23})"><circle r="19" fill="#2B2F77" stroke="#E8B63A" stroke-width="3"/><path d="M-10 6C-10 -10 10 -10 10 2C10 12 -4 10 -2 2" fill="none" stroke="#3E8E5A" stroke-width="5" stroke-linecap="round"/></g>'
    text='<rect x="50" y="424" width="290" height="96" rx="22" fill="#171b4d" opacity=".82" stroke="#E8B63A" stroke-width="2"/><text x="195" y="476" text-anchor="middle" font-family="Yatra One" font-size="44" fill="#FFE27A" stroke="#7a3d10" stroke-width="1.5" transform="rotate(-4 195 476)">Marvellous!</text><text x="195" y="508" text-anchor="middle" font-size="18" font-weight="700" fill="#FFF6E2">Combo x4 · +240</text>'
    svg=f'<svg class="a" style="left:0;top:0" width="390" height="844">{board(7,8,46,34,310,seed=5,empty=emp)}{burst}{spec}{text}</svg>'
    goal='<div class="a" style="left:22px;right:22px;top:84px;height:52px;background:#FFF6E2;border:2px solid #E8B63A;border-radius:14px;color:#2B2F77;display:flex;align-items:center;justify-content:space-between;padding:0 16px"><div><div style="font-size:10px;letter-spacing:1.5px;font-weight:700">GOAL</div><div style="font-weight:700;font-size:15px">Raise 3 Ratnas</div></div><div style="display:flex;gap:8px">'+''.join(f'<div style="width:28px;height:34px;border-radius:14px 14px 6px 6px;border:2px {"solid" if i<2 else "dashed"} #2B2F77;{"background:#E8B63A" if i<2 else ""}"></div>' for i in range(3))+'</div></div>'
    return page(topbar('Level 12',21)+goal+meter(22,172,346,92,'CHURN')+scene(188)+boardframe(28,304,334,380)+svg+boosters([('Conch',2),('Bloom',1),('Coil',3)],708),BGI)
def mm_win():
    stars=''.join(f'<polygon transform="translate({100+i*95} 150) scale({1.6 if i==1 else 1.2})" points="0,-20 6,-6 20,-6 9,3 13,18 0,9 -13,18 -9,3 -20,-6 -6,-6" fill="#E8B63A" stroke="#B8860B" stroke-width="2"/>' for i in range(3))
    card='<div class="a" style="left:40px;right:40px;top:296px;height:204px;background:#FFF6E2;border:3px solid #E8B63A;border-radius:22px;color:#2B2F77;padding:18px 20px"><div style="font-size:11px;letter-spacing:2px;font-weight:700;color:#B83A22">A RATNA RISES</div><div style="display:flex;gap:16px;margin-top:8px"><div style="width:96px;height:130px;border-radius:48px 48px 12px 12px;background:#3E8E5A;border:3px solid #E8B63A;display:flex;align-items:center;justify-content:center"><svg width="70" height="70" viewBox="-35 -35 70 70"><ellipse rx="26" ry="20" fill="#fff"/><circle cx="-14" cy="-10" r="3" fill="#2B2F77"/><circle cx="14" cy="-10" r="3" fill="#2B2F77"/><ellipse cy="8" rx="10" ry="6" fill="#E78AA5"/><path d="M-22 -18L-30 -34M22 -18L30 -34" stroke="#E8B63A" stroke-width="5" stroke-linecap="round"/></svg></div><div><div style="font-family:Yatra One;font-size:26px">Kamadhenu</div><div style="font-size:14px;margin-top:6px;line-height:1.3">Golden lotus tiles give more Nectar in every level.</div><div style="margin-top:10px;background:#2B2F77;color:#FFF6E2;border-radius:999px;padding:4px 12px;font-size:11px;font-weight:700;display:inline-block">NEW IN YOUR COLLECTION</div></div></div></div>'
    return page(f'<svg class="a" style="left:0;top:0" width="390" height="844"><circle cx="195" cy="150" r="130" fill="#FFD98A" opacity=".18"/>{stars}</svg><h1 class="a" style="left:0;right:0;top:206px;text-align:center;font-family:Yatra One;font-size:36px;color:#FFF6E2">Level 12 complete</h1><div class="a" style="left:0;right:0;top:256px;text-align:center;font-size:15px">24 moves left became 240 bonus Nectar</div>{card}<div class="a" style="left:40px;right:40px;top:558px;text-align:center;display:flex;justify-content:center;align-items:center;gap:10px;font-family:Yatra One;font-size:34px">{LEAF.replace("20","30")}+360</div><button class="btn pri" style="left:50px;top:650px;width:290px;height:60px;font-size:24px">Next level</button><button class="btn sec" style="left:90px;top:728px;width:210px;height:44px;font-size:17px">Visit garden</button>',"linear-gradient(#2B2F77,#6b4c9c 55%,#E78AA5)")
def mm_map():
    pts=[(110,700),(250,650),(140,590),(260,530),(130,470),(250,410),(150,350),(260,290),(180,230)]
    path='M'+' L'.join(f'{x},{y}' for x,y in pts)
    nodes=''
    for i,(x,y) in enumerate(pts):
        n=6+i; cur=n==12 or i==6
        cur=(i==6); done=i<6
        fill='#E8B63A' if done else ('#F2A33A' if cur else '#4a4f9a')
        r=26 if cur else 20
        nodes+=f'<g transform="translate({x} {y})">{"<circle r=\"38\" fill=\"#FFE27A\" opacity=\".3\"/>" if cur else ""}<circle r="{r}" fill="{fill}" stroke="#FFF6E2" stroke-width="3"/><text y="6" text-anchor="middle" font-family="Yatra One" font-size="{18 if cur else 15}" fill="{'#FFF6E2' if not (done or cur) else '#2B2F77'}">{n if not (i==3 or i==7) else n}</text></g>'
    ratna=lambda x,y:f'<g transform="translate({x} {y})"><rect x="-18" y="-18" width="36" height="36" rx="10" fill="#FFF6E2" stroke="#E8B63A" stroke-width="2.5"/>{lotus().replace("<g>","<g transform=\"scale(.8)\">",1)}</g>'
    svg=f'<svg class="a" style="left:0;top:0" width="390" height="844"><defs><linearGradient id="o" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2B2F77"/><stop offset=".5" stop-color="#4aa3a0"/><stop offset="1" stop-color="#CFEFE8"/></linearGradient></defs><rect width="390" height="844" fill="url(#o)"/><path d="{path}" fill="none" stroke="#FFF6E2" stroke-width="12" stroke-linecap="round" stroke-linejoin="round" opacity=".5"/><path d="{path}" fill="none" stroke="#E8B63A" stroke-width="4" stroke-dasharray="2 12" stroke-linecap="round"/>{nodes}{ratna(60,520)}{ratna(330,470)}{mountain(195,196,.7)}<g opacity=".9"><path d="M0 760Q50 740 100 760T200 760T300 760T390 760V844H0Z" fill="#fff" opacity=".35"/></g></svg>'
    nav='<div class="a" style="left:14px;right:14px;bottom:14px;height:76px;background:#2B2F77;border:2.5px solid #E8B63A;border-radius:24px;display:flex;justify-content:space-around;align-items:center;font-weight:700;font-size:13px"><div style="text-align:center;color:#E8B63A">Map</div><div style="text-align:center">Garden</div><div style="text-align:center">Ratnas</div><div style="text-align:center">Shop</div></div>'
    return page(svg+pill(22,28,104,'1,240',LEAF)+'<div class="a" style="left:0;right:0;top:74px;text-align:center;font-family:Yatra One;font-size:26px;color:#FFF6E2;text-shadow:0 2px 0 #2B2F77">Journey to Amrit</div>'+nav,'#2B2F77')
# ---------- Rangoli
def rg_play():
    cols=['#F2A33A','#E78AA5','#FFF6E2','#3b6fe0','#3E8E5A']
    def petal(c):
        return lambda:'<g>'+''.join(f'<ellipse cx="0" cy="-8" rx="5" ry="9" fill="{c}" stroke="#fff" stroke-opacity=".5" transform="rotate({a})"/>' for a in range(0,360,45))+'<circle r="4" fill="#FFE27A"/></g>'
    gl=[petal(c) for c in cols]
    man=''
    cx,cy=195,215
    rings=[(26,8,'#F2A33A',1),(52,12,'#E78AA5',1),(78,16,'#FFF6E2',1),(104,20,'#3b6fe0',0),]
    for r,n,c,done in rings:
        for i in range(n):
            a=i*2*math.pi/n
            man+=f'<circle cx="{cx+r*math.cos(a):.1f}" cy="{cy+r*math.sin(a):.1f}" r="{6 if r<100 else 5}" fill="{c if done or i<n//3 else "none"}" stroke="{c}" stroke-width="1.5" opacity="{1 if done or i<n//3 else .5}"/>'
    man+=f'<circle cx="{cx}" cy="{cy}" r="12" fill="#FFE27A" stroke="#D9472B" stroke-width="2"/>'
    svg=f'<svg class="a" style="left:0;top:0" width="390" height="844"><circle cx="{cx}" cy="{cy}" r="118" fill="rgba(255,246,226,.08)" stroke="#E8B63A" stroke-width="2"/>{man}{board(7,7,46,34,350,seed=9,glyphs=gl)}</svg>'
    return page(topbar('Level 7',28)+'<div class="a" style="left:0;right:0;top:76px;text-align:center;font-size:12px;font-weight:700;letter-spacing:2px">DIWALI COURTYARD · 46% FILLED</div>'+boardframe(28,344,334,334)+svg+boosters([('Diya',2),('Broom',1),('Swirl',3)]),'linear-gradient(#3a1030,#6b1f4a 60%,#3a1030)')
# ---------- Setu
def setu_play():
    ts=36; x0=33; y0=120; R=11; Cn=9
    stones=[(5,1),(5,2),(6,2),(4,2),(4,3),(3,3)]
    water=''
    for r in range(R):
        for c in range(Cn):
            x=x0+c*ts; y=y0+r*ts
            if c==0: fill='#d9b98a'
            elif c==Cn-1: fill='#E8B63A'
            else: fill='#3b8fb5' if (r+c)%2 else '#4aa3c8'
            water+=f'<rect x="{x}" y="{y}" width="{ts}" height="{ts}" fill="{fill}" stroke="rgba(255,255,255,.18)"/>'
            if 0<c<Cn-1: water+=f'<path d="M{x+8} {y+20}q5 -6 10 0t10 0" stroke="#fff" stroke-opacity=".45" fill="none" stroke-width="1.5"/>'
    for r,c in stones:
        x=x0+(c)*ts;y=y0+r*ts
        water+=f'<rect x="{x+2}" y="{y+2}" width="{ts-4}" height="{ts-4}" rx="7" fill="#9a8570" stroke="#5e4c3b" stroke-width="2"/><path d="M{x+8} {y+14}h10M{x+16} {y+26}h10" stroke="#b9a58f" stroke-width="2"/>'
    # tide row marker
    water+=f'<rect x="{x0+ts}" y="{y0+8*ts}" width="{ts*7}" height="{ts}" fill="#fff" opacity=".2"/><text x="{x0+ts*4.5}" y="{y0+8*ts+23}" text-anchor="middle" font-size="12" font-weight="700" fill="#fff">TIDE RISES HERE</text>'
    # ghost piece
    ghost=''.join(f'<rect x="{x0+c*ts+2}" y="{y0+r*ts+2}" width="{ts-4}" height="{ts-4}" rx="7" fill="#E8B63A" opacity=".55" stroke="#fff" stroke-width="2" stroke-dasharray="4 3"/>' for r,c in [(2,3),(2,4),(3,4),(3,5)])
    temple=f'<g transform="translate({x0+8*ts+18} {y0+3*ts})"><path d="M-12 18L0 -10L12 18Z" fill="#B8860B"/><rect x="-10" y="18" width="20" height="8" fill="#7a5a10"/></g>'
    def piece(x,shape):
        o=f'<div class="a" style="left:{x}px;top:566px;width:104px;height:120px;border:2.5px solid #E8B63A;border-radius:18px;background:#2B2F77"></div>'
        s=''.join(f'<rect x="{x+22+c*20}" y="{588+r*20}" width="18" height="18" rx="4" fill="#9a8570" stroke="#5e4c3b" stroke-width="1.5"/>' for r,c in shape)
        return o,s
    shapes=[[(0,0),(0,1),(1,1),(1,2)],[(0,0),(1,0),(2,0),(2,1)],[(0,0),(0,1),(1,0),(1,1)]]
    cards='';ss=''
    for i,sh in enumerate(shapes):
        a,b=piece(26+i*118,sh);cards+=a;ss+=b
    svg=f'<svg class="a" style="left:0;top:0" width="390" height="844">{water}{ghost}{temple}{ss}</svg>'
    top=topbar('Level 9',9,'TURNS')
    bot='<div class="a" style="left:34px;top:712px;width:150px;height:60px;border:2.5px solid #E8B63A;border-radius:18px;background:#2B2F77;display:flex;align-items:center;justify-content:center;font-weight:700;font-size:15px">Squirrel · 1</div><div class="a" style="left:206px;top:712px;width:150px;height:60px;border:2.5px solid #E8B63A;border-radius:18px;background:#2B2F77;display:flex;align-items:center;justify-content:center;font-weight:700;font-size:15px">Undo</div>'
    return page(top+cards+svg+bot,'linear-gradient(#171b4d,#2B2F77)')
# ---------- Puja Triple
def puja_play():
    rnd=random.Random(11)
    diya='<g><path d="M-15 0Q0 18 15 0Z" fill="#D9472B" stroke="#7a2a10" stroke-width="1.5"/><path d="M0 -2Q-7 -12 0 -20Q7 -12 0 -2Z" fill="#FFE27A" stroke="#F2A33A"/></g>'
    bell='<g><path d="M-12 10Q-12 -12 0 -12Q12 -12 12 10Z" fill="#E8B63A" stroke="#B8860B" stroke-width="1.5"/><circle cy="13" r="3.5" fill="#B8860B"/></g>'
    coco='<g><circle r="13" fill="#8a5a2b" stroke="#5a3a18" stroke-width="1.5"/><circle cx="-4" cy="-3" r="2" fill="#2a1a08"/><circle cx="4" cy="-3" r="2" fill="#2a1a08"/></g>'
    laddu='<g><circle r="12" fill="#F2A33A" stroke="#D9772A" stroke-width="1.5"/><g fill="#FFD98A"><circle cx="-4" cy="-4" r="1.6"/><circle cx="4" cy="-1" r="1.6"/><circle cx="-2" cy="5" r="1.6"/></g></g>'
    items=[diya,mari(),bell,coco,laddu]
    pile=''
    for i in range(42):
        t=rnd.randrange(5); x=60+rnd.random()*270; y=140+rnd.random()*390
        pile+=f'<g transform="translate({x:.0f} {y:.0f}) rotate({rnd.randrange(-30,30)}) scale({1.15+rnd.random()*.2})" opacity="1">{items[t]}</g>'
    tray=''
    slots=[mari(),diya,None,None,None,None,None]
    for i in range(7):
        x=34+i*46
        tray+=f'<rect x="{x}" y="590" width="42" height="52" rx="10" fill="#FFF6E2" opacity=".15" stroke="#E8B63A" stroke-width="2"/>'
        if slots[i]: tray+=f'<g transform="translate({x+21} {616}) scale(1.05)">{slots[i]}</g>'
    svg=f'<svg class="a" style="left:0;top:0" width="390" height="844"><rect x="24" y="112" width="342" height="440" rx="30" fill="#5a2a12" stroke="#E8B63A" stroke-width="3"/><circle cx="195" cy="332" r="150" fill="#7a3d1c" opacity=".6"/>{pile}{tray}</svg>'
    top=pill(22,28,104,'Level 31')+'<div class="a" style="left:0;right:0;top:20px;text-align:center"><div style="font-size:11px;letter-spacing:2px;font-weight:700">TIME</div><div style="font-family:Yatra One;font-size:32px;line-height:1">1:24</div></div><button class="pill" style="left:332px;top:28px;width:36px;padding:0;justify-content:center;color:#FFF6E2">II</button>'
    return page(top+'<div class="a" style="left:0;right:0;top:76px;text-align:center;font-size:12px;font-weight:700;letter-spacing:2px">GANESH CHATURTHI STALL · 3 OF 8 THALIS</div>'+svg+boosters([('Shuffle',2),('Undo',3),('Freeze',1)],676),BGI)
# ---------- Naga Link
def naga_play():
    ts=52; x0=39; y0=164; cols=6; rows=8
    cs=['#E78AA5','#F2A33A','#3E8E5A','#3b6fe0','#D9472B','#FFF6E2']
    def motif(i):
        c=cs[i]
        shapes=[f'<circle r="9" fill="{c}"/><circle r="4" fill="#2B2F77"/>',f'<path d="M0 -12L11 10H-11Z" fill="{c}"/>',f'<rect x="-9" y="-9" width="18" height="18" rx="4" fill="{c}" transform="rotate(45)"/>',f'<path d="M-12 0Q0 -16 12 0Q0 16 -12 0Z" fill="{c}"/><circle r="3.5" fill="#2B2F77"/>',f'<path d="M0 -12L3 -3L12 -3L5 3L8 12L0 6L-8 12L-5 3L-12 -3L-3 -3Z" fill="{c}"/>',f'<circle r="10" fill="none" stroke="{c}" stroke-width="4"/><circle r="3" fill="{c}"/>']
        return shapes[i]
    rnd=random.Random(21); g=[[rnd.randrange(6) for _ in range(cols)] for _ in range(rows)]
    empty={(2,1),(2,2),(2,3),(3,3),(4,3),(4,4),(1,3)}
    g[1][1]=1; g[4][4]=1  # chosen pair? both motif1
    pair=[(1,1),(4,5)]; g[4][5]=1
    empty.discard((4,4))
    o=''
    for r in range(rows):
        for c in range(cols):
            if (r,c) in empty: continue
            cx=x0+c*ts+ts/2; cy=y0+r*ts+ts/2
            sel=(r,c) in pair
            o+=f'<rect x="{cx-ts/2+3}" y="{cy-ts/2+3}" width="{ts-6}" height="{ts-6}" rx="12" fill="{"#FFF6E2" if sel else "rgba(255,246,226,.14)"}" stroke="{"#E8B63A" if sel else "rgba(232,182,58,.5)"}" stroke-width="{3 if sel else 1.5}"/><g transform="translate({cx} {cy})">{motif(g[r][c])}</g>'
    p=lambda r,c:(x0+c*ts+ts/2,y0+r*ts+ts/2)
    a=p(1,1);b=p(4,5);m1=p(1,3);m2=p(4,3)
    path=f'M{a[0]} {a[1]}L{p(1,3)[0]} {p(1,3)[1]}L{p(3,3)[0]} {p(3,3)[1]}L{p(3,4)[0]} {p(3,4)[1]}L{b[0]} {b[1]}'
    path=f'M{a[0]} {a[1]}L{p(2,1)[0]} {p(2,1)[1]}L{p(2,5)[0]} {p(2,5)[1]}L{b[0]} {b[1]}'
    empty|={(2,4),(2,5),(3,5)}
    snake='<path d="M-20 200C100 120 160 300 260 220S400 120 420 260" fill="none" stroke="#4aa3a0" stroke-width="34" opacity=".35" stroke-linecap="round"/><path d="M-20 200C100 120 160 300 260 220S400 120 420 260" fill="none" stroke="#CFEFE8" stroke-width="3" stroke-dasharray="1 12" stroke-linecap="round" opacity=".8"/>'
    o=''
    for r in range(rows):
        for c in range(cols):
            if (r,c) in empty: continue
            cx=x0+c*ts+ts/2; cy=y0+r*ts+ts/2; sel=(r,c) in pair
            o+=f'<rect x="{cx-ts/2+3}" y="{cy-ts/2+3}" width="{ts-6}" height="{ts-6}" rx="12" fill="{"#FFF6E2" if sel else "rgba(255,246,226,.14)"}" stroke="{"#E8B63A" if sel else "rgba(232,182,58,.5)"}" stroke-width="{3 if sel else 1.5}"/><g transform="translate({cx} {cy})">{motif(g[r][c])}</g>'
    svg=f'<svg class="a" style="left:0;top:0" width="390" height="844">{snake}{o}<path d="{path}" fill="none" stroke="#FFE27A" stroke-width="8" stroke-linecap="round" stroke-linejoin="round" opacity=".35"/><path d="{path}" fill="none" stroke="#FFE27A" stroke-width="3.5" stroke-linecap="round" stroke-linejoin="round"/></svg>'
    top=topbar('Level 15','01:12','TIME')
    return page(top+'<div class="a" style="left:0;right:0;top:80px;text-align:center;font-size:12px;font-weight:700;letter-spacing:2px">PAINTING 3 · 58% REVEALED</div>'+meter(22,122,346,58)+svg+boosters([('Hint',2),('Shuffle',2),('Bomb',1)],700),'linear-gradient(#0f3a4a,#1d5a6a 55%,#0f3a4a)')
# ---------- Reels
def reels_play():
    tree='<g transform="translate(195 206)"><ellipse cx="0" cy="70" rx="90" ry="14" fill="#2c6b43" opacity=".6"/><path d="M-14 74C-8 40 -10 10 -22 -10L-8 -4C-4 -20 4 -20 8 -4L22 -10C10 10 8 40 14 74Z" fill="#8a5a2b" stroke="#5a3a18" stroke-width="2"/><circle cx="0" cy="-40" r="56" fill="#3E8E5A" stroke="#2c6b43" stroke-width="3"/><circle cx="-50" cy="-14" r="34" fill="#4aa066" stroke="#2c6b43" stroke-width="3"/><circle cx="50" cy="-14" r="34" fill="#4aa066" stroke="#2c6b43" stroke-width="3"/>'+''.join(f'<circle cx="{x}" cy="{y}" r="7" fill="#FFE27A" stroke="#E8B63A" stroke-width="2"/>' for x,y in [(-20,-60),(18,-50),(-56,-16),(56,-10),(0,-20),(30,-70),(-34,-34)])+'<circle cx="0" cy="-40" r="92" fill="#FFE27A" opacity=".12"/></g>'
    syms=[lambda:'<circle r="16" fill="#FFE27A" stroke="#E8B63A" stroke-width="3"/><path d="M0 -16Q6 -24 12 -22" stroke="#3E8E5A" stroke-width="3" fill="none"/>',lotus,lambda:gem('#3b6fe0','#8fb0ff'),mari,shell,lambda:gem('#d62b4b','#ff8da0')]
    rnd=random.Random(4); grid=[[rnd.randrange(6) for _ in range(3)] for _ in range(3)]
    grid[1]=[0,0,0]
    o=''
    for r in range(3):
        for c in range(3):
            cx=69+c*84+42+0; cy=330+r*84+42
            hi=r==1
            o+=f'<rect x="{cx-38}" y="{cy-38}" width="76" height="76" rx="14" fill="{"rgba(255,226,122,.22)" if hi else "rgba(255,246,226,.12)"}" stroke="{"#FFE27A" if hi else "rgba(232,182,58,.5)"}" stroke-width="{3 if hi else 1.5}"/><g transform="translate({cx} {cy}) scale(1.4)">{syms[grid[r][c]]()}</g>'
    bar='<rect x="45" y="608" width="300" height="16" rx="8" fill="rgba(255,246,226,.2)" stroke="#E8B63A" stroke-width="2"/><rect x="170" y="608" width="60" height="16" rx="8" fill="#3E8E5A"/><polygon points="196,640 208,640 202,626" fill="#FFE27A"/><rect x="198" y="604" width="8" height="24" rx="4" fill="#FFF6E2"/>'
    svg=f'<svg class="a" style="left:0;top:0" width="390" height="844">{tree}<rect x="58" y="320" width="274" height="266" rx="22" fill="none" stroke="#E8B63A" stroke-width="4"/>{o}{bar}</svg>'
    top=pill(22,28,150,'Water 120',LEAF)+'<div class="a" style="left:0;right:0;top:34px;text-align:center;font-family:Yatra One;font-size:20px;text-align:right;padding-right:26px">Stage 2 of 5</div>'+meter(22,84,346,40,'TREE GROWTH')
    return page(top+svg+'<div class="a" style="left:0;right:0;top:648px;text-align:center;font-size:13px;font-weight:600">Stop each reel inside the green zone</div><button class="btn pri" style="left:80px;top:690px;width:230px;height:64px;font-size:28px">STOP</button><div class="a" style="left:0;right:0;top:768px;text-align:center;font-size:12px;opacity:.9">Free to play. No prizes, no cash value.</div>','linear-gradient(#1B1F55,#2B2F77 50%,#1d4a3a)')
def strip(name,screens,labels):
    cells=''.join(f'<div style="flex:none"><div style="width:390px;height:844px;border-radius:28px;overflow:hidden;box-shadow:0 8px 28px rgba(30,24,60,.35)">{s}</div><div style="text-align:center;font:700 18px Mukta;color:#2B2F77;margin-top:14px">{l}</div></div>' for s,l in zip(screens,labels))
    open(name+'.html','w').write(f'<!doctype html><meta charset=utf-8><style>{CSS}</style><body style="background:#EFE6D2"><div style="display:flex;gap:36px;padding:48px;width:max-content">{cells}</div>')
strip('mm',[mm_map(),mm_play(),mm_cascade(),mm_win()],['Journey map','Gameplay','Cascade combo','Level complete'])
strip('others',[rg_play(),setu_play(),puja_play(),naga_play(),reels_play()],['2. Rangoli Bloom','3. Setu Builders','4. Puja Thali Triple','5. Naga Link','6. Kalpavriksha Reels'])
