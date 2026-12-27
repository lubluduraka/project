# Колокольчик: удар берётся из живой записи шестерни, корпус звенит собственными негармоничными модами.
import os; H=os.path.dirname(os.path.abspath(__file__)); src=open(H+"/audio.py",encoding="utf-8").read().split("# насосы")[0]
exec(compile(src,H+"/audio.py","exec"),globals())
os.makedirs(P+"Post",exist_ok=True)
n=int(2.6*SR); t=np.arange(n)/SR; hit=band(gear[2],1200,9000); i=int(np.abs(hit).argmax()); hit=hit[max(0,i-60):i+int(.018*SR)]; hit=hit*np.linspace(1,0,len(hit))**2
body=np.zeros(n)
for f,g,d in((1874,1,.62),(1881,.7,.55),(3790,.55,.33),(3811,.4,.30),(5620,.32,.2),(7440,.18,.13),(9890,.1,.08)): body+=g*np.sin(2*np.pi*f*t+rng.uniform(0,6))*np.exp(-t/d)
m=1<<int(np.ceil(np.log2(n+len(hit)))); ring=np.fft.irfft(np.fft.rfft(hit,m)*np.fft.rfft(body,m),m)[:n]; ring=ring/np.abs(ring).max()
out=np.zeros(n)
for at,g in((0,.9),(.21,.5),(.47,.72),(.74,.34),(1.06,.42),(1.5,.18)): put(out,ring,at,g)
out=fade(norm(out,.5),.001,.3); d=(np.clip(out,-1,1)*32767).astype("<i2"); w=wave.open(P+"Post/Bell.wav","wb"); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes()); w.close(); print("bell ok")
