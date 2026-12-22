# Takedown, check and checkmate sounds. Synthesised, no samples. Run: python gen_takedown_snd.py OUT_DIR
# Every takedown has its impact at 0.10 s, so the game starts the file 0.10 s before the hit.
import re,sys,os
src=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'gen_snd.py')).read().split("out=sys.argv[1]")[0]
exec(src); ONLY=[]
out=sys.argv[1]; H=.10
def rs(s): global rng; rng=np.random.default_rng(s)
def low(x,hi): return filt(x,20,hi)
def fade(x,k): return x*np.exp(-np.arange(len(x))/SR*k)
# what the attacker brings
def att(a):
    if a=='fire': return [(0,sweep(.16,300,1400)*np.linspace(0,1,int(SR*.16))**1.5,.45),(H,thud(140,50,.35,12),.8),(H,nz(.4,250,2200)*env(.4,.005,10),.6)]
    if a=='earth': return [(H,thud(105,34,.7,7),1.15),(H,nz(.3,70,900)*env(.3,.003,13),.8)]
    if a=='lightning': return [(H,nz(.08,900,11000)*np.exp(-T(.08)*50),1.1),(H,thud(240,60,.3,14),.75)]
    if a=='ice': return [(H,nz(.05,1500,6000)*np.exp(-T(.05)*80),.5),(H,thud(180,80,.25,16),.6),(0,sweep(.12,4200,2600)*np.linspace(0,1,int(SR*.12)),.18)]
    if a=='shadow': return [(0,sweep(.14,220,900)*np.linspace(0,1,int(SR*.14))**2,.4),(H,thud(85,36,.6,7),.95)]
# how the victim goes
def vic(v):
    if v=='fire': return [(H+.02,sweep(.5,1500,240)*np.exp(-T(.5)*5),.5),(H+.05,crackle(.45,40,900,5000),.3)]
    if v=='earth': return [(H+.03,crackle(.7,34,350,2400),.75),(H+.06,nz(.6,90,500)*env(.6,.02,6),.35)]
    if v=='lightning': return [(H,low(bell(392,.6,7,((1,1),(1.51,.6),(2.31,.4))),2400),.4),(H+.04,filt(np.sign(np.sin(2*np.pi*96*T(.25)))*np.exp(-T(.25)*16),200,1800),.12)]
    if v=='ice': return [(H,crackle(.35,70,1800,6000)*1,.45),(H+.02,low(bell(988,.5,9,((1,1),(2.76,.2))),3500),.16),(H+.09,low(bell(740,.5,8,((1,1),(2.76,.15))),3000),.12)]
    if v=='shadow': return [(H,sweep(.7,700,170,2.4)*np.exp(-T(.7)*3.6),.5),(H,low(bell(207.6,.8,4.5,((1,1),(1.19,.6),(2.38,.2))),1600),.3)]
def hiss(d,a,b,k): return sweep(d,a,b,2)*np.exp(-T(d)*k)
P={ # the detail that belongs to this pairing alone
('fire','fire'):lambda:[(H+.16,nz(.6,60,900)*env(.6,.03,6),1.0),(H,sweep(.16,1800,200)*np.linspace(0,1,int(SR*.16)),.4)],
('fire','earth'):lambda:[(H+.05,nz(.6,60,260)*np.abs(np.sin(2*np.pi*9*T(.6)))*np.exp(-T(.6)*4),.7)],
('fire','lightning'):lambda:[(H,low(np.sin(2*np.pi*(420*T(.7)-240*T(.7)**2))*np.exp(-T(.7)*4),1500),.35)],
('fire','ice'):lambda:[(H+.02,hiss(1.0,3600,1500,3.2),.75)],
('fire','shadow'):lambda:[(H+.05,crackle(.7,70,700,3200),.4),(H,hiss(.6,500,1500,4),.3)],
('earth','fire'):lambda:[(H+.05,nz(.8,60,420)*env(.8,.05,4),.6),(H+.2,hiss(.4,900,400,6),.2)],
('earth','earth'):lambda:[(H+.16,thud(80,40,.3,14),.6),(H+.29,thud(95,48,.25,16),.45),(H+.4,thud(120,60,.2,18),.3)],
('earth','lightning'):lambda:[(H+.05,filt(np.sin(2*np.pi*60*T(.5))+.5*np.sign(np.sin(2*np.pi*60*T(.5))),40,700)*np.exp(-T(.5)*6),.4),(H+.42,thud(150,70,.3,12),.5)],
('earth','ice'):lambda:[(H,crackle(.8,80,1200,5000),.6),(H+.22,crackle(.4,30,1500,4500),.25)],
('earth','shadow'):lambda:[(0,nz(.3,90,700)*np.linspace(0,1,int(SR*.3)),.35),(H+.22,thud(90,30,.6,7),.8)],
('lightning','fire'):lambda:[(H+.05,sweep(.9,250,1100)*np.sin(np.pi*T(.9)/.9)*(1+.5*np.sin(2*np.pi*11*T(.9))),.6)],
('lightning','earth'):lambda:[(H,nz(.06,300,3000)*np.exp(-T(.06)*60),.9),(H+.34,thud(110,50,.35,11),.7),(H+.41,thud(120,55,.3,12),.55)],
('lightning','lightning'):lambda:[(H+i*.07,nz(.05,700,6000)*np.exp(-T(.05)*70),.55-.1*i) for i in range(1,5)],
('lightning','ice'):lambda:[(H+.03+i*.045,low(bell(f,.45,9,((1,1),(2.76,.12))),3800),.12) for i,f in enumerate((784,988,1175,1319,1568))],
('lightning','shadow'):lambda:[(H+.05,low(bell(622,.7,5,((1,1),(2,.3))),2200)[::1],.25),(H,sweep(.35,2500,500)*np.exp(-T(.35)*7),.3)],
('ice','fire'):lambda:[(H,hiss(.7,2600,900,5),.6),(H+.12,crackle(.4,30,1200,4000),.3)],
('ice','earth'):lambda:[(H-.08,crackle(.2,60,1500,4500)[::-1],.4),(H+.02,nz(.12,200,1800)*np.exp(-T(.12)*30),.7)],
('ice','lightning'):lambda:[(H,low(np.sin(2*np.pi*(900*T(.3)-1100*T(.3)**2))*np.exp(-T(.3)*9),2500),.2),(H+.38,crackle(.4,60,1500,5000),.45),(H+.38,thud(160,80,.2,16),.4)],
('ice','ice'):lambda:[(H+.05,hiss(.9,3000,1800,4),.18),(H+.1,low(bell(587,.8,5,((1,1),(2.76,.1))),2600),.14)],
('ice','shadow'):lambda:[(H,low(np.sin(2*np.pi*(150*T(.7)-60*T(.7)**2))*np.exp(-T(.7)*4),600),.5),(H+.08,crackle(.5,24,900,3000),.35)],
('shadow','fire'):lambda:[(H,sweep(.45,1300,120)*np.linspace(1,.2,int(SR*.45)),.6),(H+.42,thud(70,34,.35,9),.6)],
('shadow','earth'):lambda:[(H,nz(.75,60,480)*np.abs(filt(rng.standard_normal(int(SR*.75)),4,18))*18*np.exp(-T(.75)*2),.55)],
('shadow','lightning'):lambda:[(H,low(np.sin(2*np.pi*np.cumsum(260*np.exp(-T(.7)*3.4))/SR)*np.exp(-T(.7)*2.5),900),.5),(H+.5,nz(.03,900,4000)*np.exp(-T(.03)*90),.25)],
('shadow','ice'):lambda:[(0,crackle(.25,50,700,2500)[::-1],.4),(H+.2,crackle(.35,50,1000,3800),.4),(H+.2,thud(110,50,.25,14),.5)],
('shadow','shadow'):lambda:[(0,low(bell(311,.5,3.2)[::-1],2000)*np.linspace(0,1,int(SR*.5)),.35),(H+.42,low(bell(155.6,1.0,3.4,((1,1),(1.5,.5),(2.02,.3))),1400),.55)]}
for i,a in enumerate(EL:=('fire','earth','lightning','ice','shadow')):
    for j,v in enumerate(EL):
        rs(100+i*10+j); dry=mix(1.35,att(a)+vic(v)+P[(a,v)]())
        save(f'{out}/take_{a}_{v}.wav',verb(dry,.7,.13,160,3600),.8)
# check: two rising brass-like notes over a heartbeat
rs(300)
def horn(f,d,k=3.2): t=T(d); x=sum(np.sin(2*np.pi*f*h*t+.02*np.sin(2*np.pi*5*t)*h)/h**1.25 for h in range(1,9)); return low(x,1700)*np.minimum(t/.03,1)*np.exp(-np.maximum(t-.12,0)*k)
save(out+'/check.wav',verb(mix(1.6,[(0,thud(90,42,.35,10),.9),(.02,horn(146.8,.45),.38),(.02,horn(174.6,.45),.22),(.24,thud(90,42,.4,9),1.0),(.26,horn(207.7,1.0,2.6),.4),(.26,horn(155.6,1.0,2.6),.3)]),1.2,.25,150,2600),.75)
# checkmate: rising dread to 1.10 s, one huge blow, then a wide falling chord with bells
rs(301); n=1.1
ris=sweep(n,120,900)*np.linspace(0,1,int(SR*n))**2.2; t=T(n); hb=[(x,thud(80,40,.3,12),.35+.2*i) for i,x in enumerate((0,.3,.56,.78,.95))]
def pad(f,d): t=T(d); return sum(np.sin(2*np.pi*f*r*t+i)*a for i,(r,a) in enumerate(((1,1),(1.003,.8),(2,.35),(3.01,.12))))*np.minimum(t/.12,1)*np.exp(-t*.95)
ch=[(n+.02,low(pad(f,2.9),1900),g) for f,g in((73.4,.5),(110,.32),(146.8,.3),(220,.2),(293.7,.12),(440,.05))]
save(out+'/checkmate.wav',verb(mix(4.2,[(0,ris,.6)]+hb+[(n,thud(120,28,1.5,3.2),1.6),(n,nz(.9,50,1600)*env(.9,.004,5.5),.9),(n+.05,crackle(.9,40,400,2600),.35)]+ch+[(n+.12,low(bell(220,2.4,1.8),2400),.24),(n+.75,low(bell(174.6,2.2,1.9),2200),.2)]),1.9,.35,120,3200),.9)
# a king laid down after resigning
rs(302); save(out+'/king_fall.wav',verb(mix(1.4,[(0,nz(.35,120,900)*np.linspace(0,1,int(SR*.35))**2,.25),(.42,thud(130,52,.4,10),1),(.42,nz(.2,150,1500)*env(.2,.003,18),.5),(.62,thud(150,70,.2,16),.35),(.73,thud(160,75,.15,20),.2)]),.8,.16,120,2600),.7)
