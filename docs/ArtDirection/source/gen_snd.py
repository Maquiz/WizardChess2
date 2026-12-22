# Synthesised move sounds, one per element. 44.1 kHz mono 16-bit. Original, no samples used.
import numpy as np,wave,sys,os
SR=44100; rng=np.random.default_rng(11)
T=lambda d:np.arange(int(SR*d))/SR
def filt(x,lo,hi):
    F=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/SR); g=1/(1+(lo/np.maximum(f,1e-3))**4)/(1+(f/hi)**4); return np.fft.irfft(F*g,len(x))
def nz(d,lo,hi): x=filt(rng.standard_normal(int(SR*d)),lo,hi); return x/(np.abs(x).max()+1e-9)
def sweep(d,lo0,lo1,bw=1.6):   # moving band noise
    n=int(SR*d); o=np.zeros(n+4096); w=np.hanning(2048)
    for i in range(0,n,1024):
        f=lo0*(lo1/lo0)**(i/n); o[i:i+2048]+=filt(rng.standard_normal(2048),f,f*bw)*w
    o=o[:n]; return o/(np.abs(o).max()+1e-9)
def env(d,a,k): t=T(d); return np.minimum(t/a,1)*np.exp(-np.maximum(t-a,0)*k)
def mix(L,parts):
    o=np.zeros(int(SR*L))
    for at,x,g in parts: i=int(at*SR); x=x[:len(o)-i]; o[i:i+len(x)]+=x*g
    return o
def thud(f0,f1,d,k): t=T(d); return np.sin(2*np.pi*(f1*t+(f0-f1)*(1-np.exp(-t*28))/28))*np.exp(-t*k)
def bell(f,d,k,ps=((1,1),(2.76,.5),(5.4,.28),(8.93,.13))): t=T(d); return sum(a*np.sin(2*np.pi*f*r*t)*np.exp(-t*k*(1+.5*r)) for r,a in ps)
def verb(x,d=.9,g=.22,lo=250,hi=6000):
    ir=nz(d,lo,hi)*np.exp(-T(d)*6); n=len(x)+len(ir); w=np.fft.irfft(np.fft.rfft(x,n)*np.fft.rfft(ir,n),n)[:len(x)]; return x+g*w/(np.abs(w).max()+1e-9)*np.abs(x).max()
ONLY=sys.argv[2:]   # name the sounds to write; others are left alone
def save(name,x,peak):
    if ONLY and os.path.basename(name)[:-4] not in ONLY: return
    x=np.tanh(x/np.abs(x).max()*1.35); n=int(.05*SR); x[-n:]*=np.linspace(1,0,n); x=x/np.abs(x).max()*peak
    with wave.open(name,'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x*32767).astype('<i2').tobytes())
    rms=np.sqrt((x**2).mean()); print(os.path.basename(name),f'{len(x)/SR:.2f}s rms {20*np.log10(rms):.1f} dB')
def crackle(d,rate,lo,hi):
    o=np.zeros(int(SR*d))
    for t in rng.uniform(0,d-.02,int(rate*d)): k=int(t*SR); q=nz(.012,lo,hi)*np.exp(-T(.012)*400); o[k:k+len(q)]+=q*rng.uniform(.2,1)*(1-t/d)
    return o
out=sys.argv[1]
# fire: ignite whoosh 0-.42, landing at .42, crackle tail
up=sweep(.46,260,1500)*np.sin(np.pi*np.minimum(T(.46)/.46,1))**1.4
save(out+'/fire.wav',verb(mix(1.5,[(0,up,.9),(.02,nz(.5,60,240)*env(.5,.16,5),.8),(.42,thud(150,52,.4,11),1),(.42,nz(.5,300,2600)*env(.5,.005,11),.55),(.44,crackle(1.0,55,1500,9000),.6)]),.6,.12),.85)
# ice: glide hiss 0-.55, crystal stop at .55
sl=sweep(.62,5200,3000,1.9)*np.sin(np.pi*T(.62)/.62)**.7*(1+.35*np.sin(2*np.pi*31*T(.62)))
ch=[(.55+i*.05,bell(f,.8,6.5,((1,1),(2.76,.16),(5.4,.04)))*np.minimum(T(.8)/.012,1),a) for i,(f,a) in enumerate(((784,.3),(1175,.2),(1568,.11)))]
save(out+'/ice.wav',verb(mix(1.9,[(0,sl,.5),(0,nz(.6,180,500)*np.sin(np.pi*T(.6)/.6),.16),(.55,nz(.06,1800,6000)*np.exp(-T(.06)*70),.2)]+ch+[(.6,crackle(.3,16,2500,7000),.08)]),.8,.16,500,4500),.345)
# earth: grind lift 0-.4, slam at .62, pebbles + leaves
gr=nz(.4,90,900)*np.abs(filt(rng.standard_normal(int(SR*.4)),3,26)); gr/=np.abs(gr).max(); gr*=np.sin(np.pi*T(.4)/.4)
save(out+'/earth.wav',verb(mix(1.9,[(0,gr,.55),(.62,thud(110,34,.9,5.5),1.25),(.62,nz(.35,80,1100)*env(.35,.003,13),.9),(.68,nz(.7,120,480)*env(.7,.03,6),.35),(.72,crackle(.7,26,700,3200),.75),(.7,nz(.9,3000,8000)*env(.9,.15,5)*(.4+.6*np.abs(np.sin(2*np.pi*7*T(.9)))),.13)]),.7,.15,120,3000),.92)
# lightning: charge 0-.2, crack at .2, buzz tail
t=T(.22); cg=np.sign(np.sin(2*np.pi*(120*t+900*t**2*2)))*.5+np.sin(2*np.pi*(700*t+5200*t**2)); cg*=(t/.22)**2
b=T(.5); bz=np.sign(np.sin(2*np.pi*118*b))*(rng.random(len(b))>.35)*np.exp(-b*20); bz=filt(bz,250,2600)
save(out+'/lightning.wav',verb(mix(1.4,[(0,cg,.32),(.2,nz(.09,900,15000)*np.exp(-T(.09)*48),1.5),(.215,nz(.05,2500,16000)*np.exp(-T(.05)*70),.9),(.2,thud(260,60,.35,13),.9),(.22,bz,.12),(.25,nz(.6,60,320)*env(.6,.03,8),.26),(.28,crackle(.25,16,2500,8000),.08)]),.5,.1,200,3500),.78)
# shadow: sink breath 0-.35, travel hush, rise at .6 with dark bell
n=int(SR*.85); br=sweep(.85,900,260,2.2)*np.sin(np.pi*np.arange(n)/n)**1.2*(1+.5*np.sin(2*np.pi*5.5*T(.85))); q=T(1.5)
dr=sum(np.sin(2*np.pi*f*q+3*np.sin(2*np.pi*.7*q+i)) for i,f in enumerate((55,82.5,110.7)))/3*np.sin(np.pi*np.minimum(q/1.5,1))**.8
rv=bell(311.1,.55,3.2)[::-1]*np.linspace(0,1,int(SR*.55))**1.5
save(out+'/shadow.wav',verb(mix(2.1,[(0,br,.55),(0,dr,.6),(.08,rv,.4),(.63,bell(233.1,1.3,2.6,((1,1),(1.19,.6),(2.38,.35),(3.56,.2))),.5),(.66,bell(932.3,1,3.4),.12),(.63,thud(90,40,.4,9),.5)]),1.6,.45,200,4500),.75)
