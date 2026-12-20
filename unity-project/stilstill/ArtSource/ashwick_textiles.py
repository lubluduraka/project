"""Paint the evening prop textures locally, using Pillow. No source images required."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFilter,ImageChops,ImageFont
from math import sin,cos,pi,exp
import random
root=Path(__file__).resolve().parents[1]/'Assets/_Game/Art/Textures/Evidence'
rng=random.Random(137)
def store(im,name):im.convert('RGB').save(root/('T_Evening'+name+'.png'))
def noise(w,h,strength):
 return Image.frombytes('L',(w,h),bytes(max(0,min(255,int(rng.gauss(128,strength)))) for i in range(w*h)))
def grain(im,n):
 layer=noise(*im.size,n);return ImageChops.add(im,Image.merge('RGB',(layer,layer,layer)),offset=-128)
# Seamless interlocked loops with one shaded strand running under the next.
yarn=Image.new('L',(512,512),129);d=ImageDraw.Draw(yarn)
for i in range(-1,17):
 for j in range(-1,17):
  for side in (-1,1):
   x=32*i+16;y=32*j
   for width,tint,dx in [(16,149,0),(13,191,0),(8,231,-1),(3,247,-2)]:
    d.line([(x+dx+side*(1+12*t+1.5*sin(t*pi)),y+36-31*t) for t in (k/12 for k in range(13))],fill=tint,width=width)
store(grain(yarn.filter(ImageFilter.GaussianBlur(1.6)).convert('RGB'),11),'Knit')
linen=Image.new('L',(256,256));linen.putdata([int(210+18*cos((x+y)*pi/8)+14*sin(pi*x/2)*cos(pi*y/2)+7*cos(pi*y/4)) for y in range(256) for x in range(256)])
store(grain(linen.convert('RGB'),13),'Twill')
# Russet peel: mottled earth, tiny lenticels, shallow growth eyes.
im=Image.new('RGB',(512,512),(216,173,118))
for n in (16,45,105):
 patch=noise(n,n,6).resize(im.size,Image.Resampling.BICUBIC);im=ImageChops.add(im,patch.convert('RGB'),offset=-128)
d=ImageDraw.Draw(im,'RGBA')
for i in range(1000):
 x,y=rng.randrange(512),rng.randrange(512);r=rng.choice([1,1,1,2,3]);d.ellipse((x-r,y-r,x+r,y+r),fill=(83,39,12,rng.randrange(18,78)))
for i in range(20):
 x,y=rng.randrange(512),rng.randrange(512);d.ellipse((x-8,y-6,x+8,y+5),fill=(117,65,21,65));d.arc((x-6,y-4,x+5,y+4),15,166,fill=(255,219,140,164),width=2);d.ellipse((x-3,y-2,x+3,y+1),fill=(72,35,12,148))
store(grain(im,7),'Russet')
# Worn navy bookcloth; the lighthouse from the chart repeats on an ex libris seal.
w,h=1120,1440;ink='#e2b46d';pale='#ffe3a1';deep='#102331';teal='#377579'
im=Image.new('RGB',(w,h),'#153447');d=ImageDraw.Draw(im)
def line(points,color=ink,width=4):d.line(points,fill=color,width=width,joint='curve')
def ring(x,y,r,color=ink,width=4):d.ellipse((x-r,y-r,x+r,y+r),outline=color,width=width)
def title(x,y,txt,size,color=pale):
 font=ImageFont.truetype('C:/Windows/Fonts/georgiab.ttf',size);d.text((x,y),txt,fill=color,font=font,anchor='mm')
for a,b in [(40,8),(55,2),(90,4),(97,2)]:d.rounded_rectangle((a,a,w-a,h-a),radius=22,outline=ink,width=b)
for x in (94,w-94):
 for y in (94,h-94):
  for r in (12,25,38):ring(x,y,r,ink,4)
for s in (-1,1):
 for i in range(64):
  y=135+i*18;line([(560+s*487,y),(560+s*495,y+9),(560+s*487,y+18)],teal,3)
 for i in range(15):
  x=560+s*(74+i*23);line([(x,323),(x+s*14,328)],ink,3)
for i in range(25):
 y=154+i*48
 for s in (-1,1):line([(560+430*s,y),(560+419*s,y+10),(560+430*s,y+20)],teal,3)
title(560,234,'A S H W I C K',89)
d.polygon([(560+sin(i*pi/4)*(26 if i%2==0 else 8),322+cos(i*pi/4)*(26 if i%2==0 else 8)) for i in range(8)],fill=ink)
cx,cy=560,721
for r,stroke in ((323,3),(310,9),(286,3),(254,2)):ring(cx,cy,r,ink,stroke)
for i in range(120):
 a=i*pi/60;line([(cx+r*cos(a),cy+r*sin(a)) for r in (288,300 if i%5==0 else 295)],ink,3)
for i in range(28):
 a=i*pi/14;line([(cx+r*cos(a),cy+r*sin(a)) for r in (110,244)],teal,3)
for i in range(6):
 y=807+23*i;span=(246**2-(y-cy)**2)**.5;line([(x,y+6*sin(x*.049+i*.75)) for x in range(int(cx-span),int(cx+span))],ink,5)
for s in (-1,1):
 d.polygon([(cx+48*s,600),(cx+221*s,630),(cx+221*s,680),(cx+48*s,625)],fill='#ba9056')
 for k in range(4):line([(cx+70*s,643+k*7),(cx+193*s,698+k*9)],teal,3)
d.polygon([(473,821),(508,653),(610,653),(646,821)],fill=ink);d.polygon([(489,769),(499,720),(622,682),(632,731)],fill=deep)
d.rectangle((482,638,638,658),fill=pale);d.rectangle((511,573,609,636),fill=deep,outline=ink,width=8);ring(560,606,15,pale,11);d.polygon([(479,570),(560,514),(641,570)],fill=ink);line([(560,484),(560,526)],ink,8)
for i in (-1,0,1):
 x=560+i*187;y=1172+abs(i)*17;line([(x-26,y-27),(x,y-58),(x+26,y-27)],pale,5);d.rounded_rectangle((x-36,y-29,x+36,y+47),7,outline=ink,width=6);d.ellipse((x-12,y-11,x+12,y+27),fill=pale);line([(x-42,y+50),(x+42,y+50)],pale,6)
for x in (466,654):line([(x-33,1187),(x+33,1187)],ink,4)
line([(231,1284),(889,1284)],ink,3)
for _ in range(27000):
 x,y=rng.randrange(w),rng.randrange(h)
 if min(x,y,w-x,h-y)<rng.expovariate(.019):d.point((x,y),fill=ink)
store(grain(im,10),'Binding')
label=Image.new('RGB',(416,378),'#d29755');d=ImageDraw.Draw(label)
d.rounded_rectangle((12,12,402,364),16,fill='#812f1f',outline=deep,width=9);d.rectangle((30,30,385,346),outline=ink,width=3)
title(208,79,'ASHWICK',51);ring(208,201,81,pale,7);ring(208,153,16,pale,7);line([(208,167),(208,265)],pale,12);line([(164,180),(252,180)],pale,9);line([(149,214),(174,245),(208,261),(242,245),(267,214)],pale,11);title(208,315,'•   4 0   •',28)
store(grain(label,9),'Matches')
# The knife and the lantern carry the same stamped star. Scratches run lengthwise.
im=Image.new('RGB',(1024,256));d=ImageDraw.Draw(im)
for y in range(256):
 c=round(131+54*y/255+43*exp(-((y-39)/18)**2)+rng.gauss(0,4));line([(0,y),(1024,y)],(c,c+9,c+16),1)
for i in range(360):
 x=rng.randrange(1024);y=rng.randrange(256);v=rng.randrange(138,222);line([(x,y),(x+rng.randrange(14,230),y+rng.choice([-1,1,2]))],(v,v+6,v+11),1)
ring(172,162,41,'#68757e',4)
d.polygon([(172+sin(i*pi/8)*(35 if i%2==0 else 10),162+cos(i*pi/8)*(35 if i%2==0 else 10)) for i in range(16)],fill='#5c6873')
store(im,'Honed')
