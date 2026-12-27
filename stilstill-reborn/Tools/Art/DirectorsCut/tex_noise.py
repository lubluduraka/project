# Бесшовные фактуры: бетон, линолеум, крашеный металл. Запуск питоном Blender (в нём есть numpy).
import bpy, numpy as np, os
O=os.path.dirname(os.path.abspath(__file__))+"/Tex/"; N=512; rng=np.random.default_rng(7)
def noise(beta,lo=1,hi=256,ax=(1,1)):
    f=np.fft.fftn(rng.standard_normal((N,N))); k=np.fft.fftfreq(N)*N; kx,ky=np.meshgrid(k*ax[0],k*ax[1]); r=np.hypot(kx,ky); r[0,0]=1
    a=np.where((r>=lo)&(r<=hi),r**-beta,0); a[0,0]=0; v=np.real(np.fft.ifftn(f*a)); return v/v.std()
def save(name,rgb):
    im=bpy.data.images.new(name,N,N); px=np.ones((N,N,4),np.float32); px[...,:3]=np.clip(rgb,0,1); im.pixels.foreach_set(px.ravel()); im.filepath_raw=O+name+".png"; im.file_format="PNG"; im.save()
g=lambda v:np.repeat(v[...,None],3,2)
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
# бетон: пятна, поры, след щита раз в 0.8 м
b=.78+.045*noise(1.4,2,20)+.028*noise(.8,10,120)+.02*noise(0,60,256); pores=ss(2.35,2.9,noise(.4,20,140)); b-=.26*pores; b+=.10*np.roll(pores,1,0)
yy=np.arange(N)[:,None]; seam=np.minimum(yy%256,256-yy%256); b*=1-.13*np.exp(-(seam/1.4)**2); b*=1+.035*np.sign(((yy//256)%2)-.5)
save("Concrete",g(b)*np.array([1,1,.985]))
# линолеум шашкой: повтор 0.8 м, плитка 0.4
xx=np.arange(N)[None,:]; c=((xx//256+yy//256)%2); t=np.where(c==1,.90,.70)+.035*noise(1.2,2,30)+.03*noise(.2,40,256); j=np.minimum(np.minimum(xx%256,256-xx%256),np.minimum(yy%256,256-yy%256))
t*=1-.34*np.exp(-(j/1.6)**2); scr=ss(2.2,2.8,noise(.3,20,200,(1,.12))); t-=.10*scr; save("Lino",g(t)*np.array([1,.985,.95]))
# крашеный металл: сколы с ржавым краем
n=noise(1.05,3,90)+.35*noise(.2,40,200); chip=ss(2.35,2.55,n); halo=ss(1.7,2.4,n)*(1-chip); p=.86+.03*noise(1.2,2,24)+.02*noise(0,80,256); run=ss(1.0,2.4,noise(.9,3,60,(1,.10)))
col=g(p)*(1-.30*run[...,None]*np.array([.4,.8,1.]))
col=col*(1-halo[...,None]*np.array([.12,.42,.62])); rust=np.array([.46,.25,.15])*(1+.22*noise(.6,8,128))[...,None]; col=col*(1-chip[...,None])+rust*chip[...,None]; save("Painted",col)
print("tex ok")
