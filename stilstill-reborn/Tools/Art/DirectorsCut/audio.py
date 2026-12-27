# Звуки станции и набережной. Только переработка живых записей проекта: ни одного генератора тона.
import aud, numpy as np, wave, os
P=os.path.abspath(os.path.dirname(os.path.abspath(__file__))+"/../../../Assets/_Game/Resources")+"/"; SR=44100; rng=np.random.default_rng(3)
def load(n):
    for e in (".wav",".ogg"):
        if os.path.exists(P+n+e):
            s=aud.Sound(P+n+e); r=s.specs[0]; d=s.data().astype(np.float64).mean(1)
            return np.interp(np.arange(0,len(d),r/SR),np.arange(len(d)),d) if r!=SR else d
    raise Exception(n)
def pitch(x,k): return np.interp(np.arange(0,len(x)-1,k),np.arange(len(x)),x)
def band(x,lo,hi):
    f=np.fft.rfft(x); q=np.fft.rfftfreq(len(x),1/SR); g=1/(1+(np.maximum(lo,1)/np.maximum(q,1))**6)/(1+(q/hi)**6); return np.fft.irfft(f*g,len(x))
def put(b,x,t,g=1):
    i=int(t*SR); n=min(len(x),len(b)-i)
    if n>0: b[i:i+n]+=x[:n]*g
def norm(x,p=.8): return x/np.abs(x).max()*p
def fade(x,a=.01,b=.05):
    n,m=int(a*SR),int(b*SR); x=x.copy(); x[:n]*=np.linspace(0,1,n); x[-m:]*=np.linspace(1,0,m); return x
def loop(x,c=1.0):
    n=int(c*SR); w=np.sqrt(np.linspace(0,1,n)); y=x[:-n].copy(); y[:n]=x[:n]*w+x[-n:]*w[::-1]; return y
def save(n,x):
    d=(np.clip(x,-1,1)*32767).astype("<i2"); w=wave.open(P+"Stage/"+n+".wav","wb"); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes()); w.close()
thud=norm(load("Chapter01/FloorThud")); stream=norm(load("Chapter01/Stream")); gear=[norm(load("Chapter01/"+g)) for g in("Gear","Gear2","Gear3","Gear4")]; wood=norm(load("Chapter01/Wood")); wall=norm(load("Chapter01/Wall")); weather=norm(load("Chapter01/Weather")); stone=[norm(load(f"Footsteps/Stone/{i}")) for i in range(6)]; water=[norm(load(f"Footsteps/Water/{i}")) for i in range(5)]; gravel=[norm(load(f"Footsteps/Gravel/{i}")) for i in range(5)]
# насосы: гул воды в трубе, мягкий удар поршня, лязг клапана
L=int(17*SR); b=band(pitch(stream,.42)[:L],50,420)*1.0; t=np.arange(L)/SR; b*=.62+.38*np.clip(np.sin(2*np.pi*t/1.0),0,1)**2
for k in range(17): put(b,band(pitch(thud,.62),30,260),k*1.0+.02,.55*rng.uniform(.9,1.1)); put(b,band(pitch(gear[k%4],.55),120,1500),k*1.0+.52,.10*rng.uniform(.7,1.2))
save("Pumps",norm(loop(b),.55))
# струя давления
x=weather[SR*3:SR*6]; h=band(x,900,7000)*np.exp(-np.arange(len(x))/SR*1.5); put(h,band(pitch(stream[SR*4:SR*8],1.7),500,6000)*np.exp(-np.arange(int(4*SR/1.7)-0)/SR*1.1)[:len(pitch(stream[SR*4:SR*8],1.7))] if False else h*0,0); save("Hiss",norm(fade(h,.02,.4),.6))
# решётка: рывки цепи, скрип, тяжёлый упор
b=np.zeros(int(6.4*SR))
for k in range(26): put(b,band(pitch(gear[k%4],rng.uniform(.42,.6)),80,3800),.15+k*.195+rng.uniform(-.02,.02),rng.uniform(.4,.7))
for k in range(4): put(b,band(pitch(wood,rng.uniform(.38,.52)),60,1800),.3+k*1.25,.35)
put(b,band(pitch(stream,.35)[:len(b)],40,300),0,.35); put(b,pitch(thud,.5),5.25,1.0); save("Grate",norm(fade(b,.05,.4),.85))
# камень поднимается из воды
b=np.zeros(int(1.9*SR)); put(b,band(pitch(water[1],.6),60,3000),0,.6); put(b,band(pitch(gravel[2],.5),60,2600),.12,.55); put(b,band(pitch(thud,.72),30,900),.30,1.0); put(b,band(pitch(stone[1],.55),60,3500),.33,.8); put(b,band(pitch(water[3],.8),200,5000),.5,.4); save("Stone",norm(fade(b,.01,.3),.85))
# капля в пустом коридоре
for i in range(3): d=water[i][:int(.16*SR)]; d=band(pitch(d,1.5+.25*i),700,6000)*np.exp(-np.arange(int(len(d)/(1.5+.25*i)))[:len(pitch(d,1.5+.25*i))]/SR*38) if False else band(pitch(d,1.5+.25*i),700,6000); d*=np.exp(-np.arange(len(d))/SR*42); save(f"Drip{i}",norm(fade(d,.002,.02),.5))
# тихая вода у камней: длинный цикл
b=band(pitch(stream,.6)[:int(21*SR)],90,900); t=np.arange(len(b))/SR; b*=.35+.65*(.5+.5*np.sin(2*np.pi*t/5.2+1.3*np.sin(t*.7)))**2
for k in range(9): put(b,band(pitch(water[k%5],rng.uniform(.5,.75)),150,2400),1+k*2.1+rng.uniform(-.6,.6),.10)
save("Shore",norm(loop(b,1.5),.5))
# бумага и карандаш: длинный росчерк
p=norm(load("Notebook/Pencil")); b=np.zeros(int(1.5*SR))
for k in range(4): put(b,pitch(p,rng.uniform(.9,1.15)),k*.27,rng.uniform(.7,1))
save("Writing",norm(fade(b,.01,.1),.7)); put(b,0*b,0); print("audio ok")
