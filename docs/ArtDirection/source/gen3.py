import sys,json,contextlib,io
S=sys.argv[1]
with contextlib.redirect_stdout(io.StringIO()): exec(open(S+'/gen2.py').read().split("if __name__")[0])
BL=dict(clash='81ecd49c3bcea7fc20d0f3ae27566297',match='c7a7971bab42bd5f0d9bacd4e95223ef',lineup='e9d7713e8fb4f4f61d5b5675d4063411')
HF="'Cinzel Decorative', serif"; BF="'Alegreya Sans', sans-serif"
def pg(title,img,alt,inner,h=675):
    return f'''<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>{title}</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Cinzel+Decorative:wght@700;900&amp;family=Alegreya+Sans:wght@500;700;800&amp;display=swap">
<style>body{{margin:0}}</style>
</helmet>
<div style="position: relative; width: 1200px; height: {h}px; overflow: hidden; background: #07040f; color: #fff6e6; font-family: {BF}">
<img src="/_blob/{BL[img]}" alt="{alt}" style="position: absolute; left: 0; top: 0; width: 1200px; height: 675px">
{inner}
</div>
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{{"$preview":{{"width":1200,"height":{h}}}}}'>
class Component extends DCLogic {{ renderVals() {{ return {{}}; }} }}
</script>
</body>
</html>
'''
MT={'fire':('#3a1108','#120505','#ff7a2a','#ffd9a8'),'ice':('#1c5f96','#0b2a55','#8fe6ff','#eafaff'),'dark':('#1d1430','#0c0818','#8d78b8','#f1eaff')}
def bt(t,m,e,w=292,h=44,x=''):
    a,b,l,c=MT[m]; g=f'box-shadow: 0 0 18px {l}88, inset 0 0 14px {l}66; ' if m!='dark' else ''
    return f'<button style="width: {w}px; height: {h}px; box-sizing: border-box; border: 2px solid {l}; border-radius: 6px; background: linear-gradient({a}, {b}); {g}color: {c}; font-family: {BF}; font-size: 20px; font-weight: 700; display: flex; align-items: center; gap: 12px; padding: 0 20px; cursor: pointer; {x}">{gl(e,22,l if m!="dark" else {"fire":"#ff8a3d","earth":"#8be06a","lightning":"#ffd84a","ice":"#8fe6ff","shadow":"#c08bff"}[e])}{t}</button>'
hh=f'margin: 0; font-family: {HF}; font-weight: 900; '
items=[('Play match','fire','fire'),('Play vs AI','dark','lightning'),('Play online','ice','ice'),('Manage decks','dark','earth'),('Examine pieces','dark','shadow'),('How to play','dark','lightning'),('Settings','dark','ice'),('Quit','dark','fire')]
menu=f'''<div style="position: absolute; left: 0; top: 0; width: 620px; height: 675px; background: linear-gradient(90deg, #07040fee, #07040fb0 55%, #07040f00)"></div>
<div style="position: absolute; left: 64px; top: 40px; width: 480px; display: flex; flex-direction: column">
<h1 style="{hh}font-size: 68px; line-height: 1; color: #ffe9b8; text-shadow: 0 0 10px #ff7a2a, 0 0 34px #ff4a10">Wizard<br><span style="color: #e2f7ff; text-shadow: 0 0 10px #4fbfff, 0 0 34px #1f7fff">Chess</span></h1>
<p style="margin: 10px 0 14px; font-size: 21px; font-weight: 500">Choose your elements</p>
<div style="display: flex; flex-direction: column; gap: 9px">{''.join(bt(*i) for i in items)}</div></div>'''
pan='background: #0d0819e8; border: 2px solid #ff7a2a; border-right-color: #8fe6ff; border-bottom-color: #8fe6ff; border-radius: 8px; box-shadow: 0 0 24px #000000aa; '
rows=''.join(f'<div style="display: flex; gap: 8px"><span style="flex: 1; color: #ffd9a8">{a}</span><span style="flex: 1; color: #bfeaff">{b}</span></div>' for a,b in(('Pawn E4','Pawn E5'),('Pawn G4','Ice at B5'),('Queen D3','Pawn G5'),('Fire at G5','Rook A8')))
match=f'''<div style="position: absolute; left: 24px; top: 22px; padding: 12px 24px; {pan}"><h2 style="{hh}font-size: 26px; line-height: 1.1; color: #ffe9b8">White to move</h2><p style="margin: 3px 0 0; font-size: 16px">Turn 5, Fire against Ice</p></div>
{bt("Pause","dark","shadow",128,44,"position: absolute; right: 24px; top: 22px; ")}
<div style="position: absolute; right: 24px; top: 84px; width: 286px; box-sizing: border-box; padding: 18px 20px; {pan}display: flex; flex-direction: column; gap: 9px; font-size: 16px; line-height: 1.3"><div style="display: flex; align-items: center; gap: 10px">{gl("fire",30,"#ff8a3d")}<h2 style="{hh}font-size: 24px; line-height: 1.1; color: #ffe9b8">Fire Queen</h2></div><p style="margin: 0"><b>Royal Inferno</b><br>Passive. Immune to fire squares.</p><p style="margin: 0"><b>Meteor Strike</b><br>Active. Burns an area of the board.</p>{bt("Cast &nbsp;Q","fire","fire",242,46)}</div>
<div style="position: absolute; right: 24px; bottom: 26px; width: 286px; box-sizing: border-box; padding: 16px 20px; {pan}font-size: 16px; line-height: 1.45"><h2 style="{hh}font-size: 21px; padding-bottom: 4px; color: #ffe9b8">Match log</h2>{rows}</div>'''
L=[('earth','Earth','Mossy stone, living grass, green runes in the cracks','#8be06a'),('fire','Fire','Charred lava rock with flames behind it and above its head','#ff8a3d'),('shadow','Shadow','Black glass, violet light and a little smoke','#c08bff'),('lightning','Lightning','Polished silver with sharp lemon-yellow arcs','#eaff5a'),('ice','Ice','Translucent blue ice, cracks and frost inside','#8fe6ff')]
line=f'<div style="position: absolute; left: 0; top: 675px; width: 1200px; height: 125px; box-sizing: border-box; padding: 16px 24px; display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 20px">'+''.join(f'<div><div style="display: flex; align-items: center; gap: 8px">{gl(e,24,c)}<h2 style="{hh}font-size: 21px; color: {c}">{n}</h2></div><p style="margin: 6px 0 0; font-size: 16px; line-height: 1.3">{t}</p></div>' for e,n,t,c in L)+'</div>'
F3={'EpicMenu':pg('Elemental 3D title menu','clash','A burning lava king faces a translucent ice knight under lightning',menu),'EpicMatch':pg('Elemental 3D match','match','A fire army and an ice army on a half lava, half ice board',match),'EpicElements':pg('The five element materials','lineup','Earth rook, fire king, shadow bishop, lightning queen and ice knight',line,800)}
for n,t in F3.items():
    open(f'{S}/r3/project/{n}.dc.html','w',encoding='utf-8',newline='\n').write(t)
    for k,b in BL.items(): t=t.replace('/_blob/'+b,f'file:///{S}/bl/{k}_t.jpg')
    open(f'{S}/r3/pv/{n}.html','w',encoding='utf-8').write(t)
j=json.load(open(S+'/styles/project/canvas.json',encoding='utf-8'))
j['pages']=[{'id':'flat','name':'First sketches'},{'id':'epic','name':'Elemental 3D'}]; j['launch']={'view':'canvas','page':'epic'}
for n,x,y,h,t in(('EpicMenu',0,0,675,'Title menu'),('EpicMatch',1280,0,675,'Match'),('EpicElements',0,795,800,'The five elements')):
    j['boards'][n+'.dc.html']=dict(x=x,y=y,w=1200,h=h,title=t,page='epic'); j['order'].append(n+'.dc.html')
json.dump(j,open(S+'/r3/project/canvas.json','w',encoding='utf-8'),indent=1)
