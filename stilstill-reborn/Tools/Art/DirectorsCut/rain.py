"""Short, non-musical surface responses from the game's CC0 weather recording.
Run in background in Blender (same NumPy environment as audio.py). No network.
"""
from pathlib import Path
import wave
import numpy as np

root = Path(__file__).resolve().parents[3] / 'Assets/_Game/Resources/Chapter01'
rng = np.random.default_rng(108)
with wave.open(str(root/'Weather.wav'), 'rb') as src:
    rate = src.getframerate()
    field = np.frombuffer(src.readframes(src.getnframes()), '<i2').astype(float).reshape(-1,2).mean(axis=1)

# Three small showers per material, spaced by the game rather than an audio loop.
# Triples: centre of a broad resonance, its bandwidth and its decay in seconds.
for name, response in {
    'Pane': [(1290,318,.038),(2720,510,.026),(4900,1100,.009)],
    'Tin': [(445,90,.091),(816,130,.08),(2160,310,.057),(5700,1600,.023)],
    'Boards': [(196,110,.066),(355,180,.046),(722,415,.023)],
    'Soil': [(350,420,.042),(1820,2100,.023),(6700,3400,.012)]
}.items():
    for i in range(3):
        n = int(rate*rng.uniform(.39,.75))
        out = np.zeros(n)
        for hit in range(3+i*2):
            at = int(rng.uniform(0,.61)*n) if hit else int(.006*rate)
            count = min(n-at, int(.25*rate)); t=np.arange(count)/rate
            base = rng.integers(len(field)-count)
            F = np.fft.rfft(field[base:base+count]); f = np.fft.rfftfreq(count,1/rate)
            y = np.zeros(count)
            for hz,spread,decay in response:
                pulse = np.fft.irfft(F*np.exp(-((f-hz*rng.uniform(.9,1.1))/spread)**2),count)
                y += pulse * np.exp(-t/decay)
            edge=np.minimum(t/.0014,1)*np.minimum((t[-1]-t)/.014,1)
            out[at:at+count]+=edge*y*rng.uniform(.37,1)
        out = .68*out/np.max(np.abs(out))
        assert np.isfinite(out).all() and np.max(np.abs(out)) < .7
        with wave.open(str(root/f'Rain{name}{i}.wav'),'wb') as dst:
            dst.setparams((1,2,rate,0,'NONE','not compressed'))
            dst.writeframes((out*32767).astype('<i2').tobytes())
        print(name,i,round(n/rate,2),round(10*np.log10(np.mean(out*out)),1),'dB RMS')
