# Бумаги и таблички. PIL, собственные рисунки и шрифты проекта.
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
import random, math, os
H=os.path.dirname(os.path.abspath(__file__)); O=H+"/Tex/"; NB=H+"/../../../Assets/_Game/Resources/Notebook/"; W="C:/Windows/Fonts/"
R=random.Random(15)
F=lambda n,s:ImageFont.truetype({"hand":NB+"badscript.ttf","quick":NB+"caveat.ttf","kid":NB+"neucha.ttf","type":W+"cour.ttf","typeb":W+"courbd.ttf","sign":W+"bahnschrift.ttf","serif":W+"georgiab.ttf"}[n],s)
def grain(im,amt=10,blot=16,seed=1):
    r=random.Random(seed); w,h=im.size
    n=Image.effect_noise((w,h),amt*3).convert("L"); m=Image.new("L",(max(2,w//90),max(2,h//90))); m.putdata([r.randint(0,255) for _ in range(m.width*m.height)]); m=m.resize((w,h),Image.BICUBIC)
    a=n.point(lambda v:int(255-amt+(v-128)*amt/64)); b=m.point(lambda v:int(255-blot*v/255)); k=ImageChops.multiply(a,b); return ImageChops.multiply(im,Image.merge("RGB",(k,k,k.point(lambda v:max(0,v-3)))))
def paper(w,h,c=(226,215,188),seed=1,folds=True):
    im=Image.new("RGB",(w,h),c); d=ImageDraw.Draw(im,"RGBA")
    if folds:
        for y in (h//3+R.randint(-6,6),2*h//3+R.randint(-6,6)): d.line((0,y,w,y+R.randint(-3,3)),fill=(120,105,80,46),width=3); d.line((0,y+3,w,y+3),fill=(255,250,232,60),width=2)
    e=Image.new("L",(w,h),0); ImageDraw.Draw(e).rectangle((w//40,w//40,w-w//40,h-w//40),fill=255); e=e.filter(ImageFilter.GaussianBlur(w//26)); im=Image.composite(im,Image.new("RGB",(w,h),tuple(int(v*.78) for v in c)),e); return grain(im,7,20,seed)
def ink(im,xy,s,f,c=(38,46,84),j=0,anchor=None,a=235):
    d=ImageDraw.Draw(im,"RGBA"); d.text((xy[0]+R.uniform(-j,j),xy[1]+R.uniform(-j,j)),s,font=f,fill=(*c,a),anchor=anchor)
def typed(im,xy,s,size=26,c=(44,40,38)):
    f=F("type",size); x,y=xy; d=ImageDraw.Draw(im,"RGBA"); a=f.getlength("0")
    for ch in s: d.text((x+R.uniform(-.5,.5),y+R.uniform(-1.1,1.1)),ch,font=f,fill=(*c,R.randint(165,235))); x+=a
def pencil(im,pts,c=(60,60,66),w=2,a=170):
    d=ImageDraw.Draw(im,"RGBA")
    for _ in range(2): d.line([(x+R.uniform(-1,1),y+R.uniform(-1,1)) for x,y in pts],fill=(*c,a),width=w,joint="curve")
def stamp(im,xy,lines,r,c=(140,52,60),ang=-12):
    s=Image.new("RGBA",(r*2+20,r*2+20)); d=ImageDraw.Draw(s); m=r+10; d.ellipse((10,10,r*2+10,r*2+10),outline=(*c,190),width=max(3,r//18)); d.ellipse((10+r//5,10+r//5,r*2+10-r//5,r*2+10-r//5),outline=(*c,150),width=2)
    f=F("sign",max(12,r//4))
    for i,l in enumerate(lines): d.text((m,m+(i-(len(lines)-1)/2)*r*.32),l,font=f,fill=(*c,200),anchor="mm")
    n=Image.effect_noise(s.size,120).point(lambda v:255 if v>92 else 90); s.putalpha(ImageChops.multiply(s.getchannel("A"),n)); s=s.rotate(ang,Image.BICUBIC); im.paste(s,(xy[0]-m,xy[1]-m),s)
def enamel(w,h,bg,fg,text,size,border=True,f="sign",sp=0,seed=2):
    im=Image.new("RGB",(w,h),bg); d=ImageDraw.Draw(im); ft=F(f,size)
    if border: d.rectangle((h*.07,h*.07,w-h*.07,h-h*.07),outline=fg,width=max(2,h//34))
    if sp: tot=sum(ft.getlength(c)+sp for c in text)-sp; x=(w-tot)/2; [d.text((x+sum(ft.getlength(k)+sp for k in text[:i]),h/2),c,font=ft,fill=fg,anchor="lm") for i,c in enumerate(text)]
    else: d.text((w/2,h/2),text,font=ft,fill=fg,anchor="mm")
    r=random.Random(seed); dd=ImageDraw.Draw(im,"RGBA")
    for _ in range(int(w*h/9000)):          # сколы эмали и потёки
        x,y=r.uniform(0,w),r.choice([r.uniform(0,h),r.uniform(0,h*.12),r.uniform(h*.86,h)]); q=r.uniform(1,h/26); dd.ellipse((x-q*1.7,y-q*1.7,x+q*1.7,y+q*1.7),fill=(92,52,32,120)); dd.ellipse((x-q,y-q,x+q,y+q),fill=(52,34,28,235)); dd.line((x,y,x+r.uniform(-1,1),y+r.uniform(0,h*.22)),fill=(110,66,40,70),width=max(1,int(q)))
    return grain(im,8,34,seed)
S=lambda im,n:im.save(O+"Decal_"+n+".png")
S(enamel(2048,196,(52,70,68),(214,210,190),"ВОДНАЯ СТАНЦИЯ",128,sp=26),"StationSign")
for n,t,w in(("DoorReports","ОТЧЁТЫ",512),("DoorArchive","АРХИВ",512),("DoorCanal","ЮЖНЫЙ КАНАЛ",744)): S(enamel(w,124,(214,210,196),(44,52,52),t,72,sp=5,seed=len(t)),n)
# --- ЧЕРНОВОЙ И ЧИСТОВОЙ ОТЧЁТ: одна сетка, 20 строк -------------------------------------------------
PEOPLE=[("Белов С., 41","авт. № 2"),("Белова Н., 38","авт. № 2"),("Гурин П., 60","авт. № 1"),("Демидов А., 33","авт. № 1"),("Демидова О., 9","авт. № 1"),("Ершова Т., 52","авт. № 2"),("Жилин К., 27","катер"),("Зотова М., 70","авт. № 3"),None,("Ильин Р., 45","катер"),("Карпов Л., 12","авт. № 3"),("Карпова Е., 36","авт. № 3"),("Линд Д., 13","авт. № 3"),None,("Маслов Г., 58","авт. № 1"),("Орлова В., 8","авт. № 2"),None,("Рыбин Ф., 31","катер"),("Савина Н., 13","авт. № 3"),("Тихонов Ю., 66","авт. № 1")]
LOST={8:("девочка, лет 10. Светлый плащ","юж. укрытие"),13:("мальчик, 8. Из нижней койки","юж. укрытие"),16:("почтальон. С фонарём","юж. укрытие")}
def grid(im,y0=196,step=42):
    d=ImageDraw.Draw(im,"RGBA")
    for i in range(21): d.line((54,y0+i*step,706,y0+i*step),fill=(70,84,120,80),width=1)
    for x in (54,112,496,706): d.line((x,y0,x,y0+20*step),fill=(70,84,120,90),width=2)
im=paper(760,1064,(222,212,186),3); typed(im,(60,54),"ВОДНАЯ СТАНЦИЯ. НОЧЬ, 14 ОКТ.",25); ink(im,(60,92),"черновик — кто куда ушёл",F("hand",36)); typed(im,(60,162),"№    КТО                  КУДА",21); grid(im)
for i in range(20):
    y=196+i*42; ink(im,(66,y+1),str(i+1),F("quick",35),(50,50,70),1); a,b=(LOST[i] if i in LOST else PEOPLE[i]); ink(im,(122,y-4+R.uniform(-2,2)),a,F("hand",26 if i in LOST else 28),(36,48,96) if i not in LOST else (30,40,90),1); ink(im,(506,y-3),b,F("hand",27),(36,48,96),1)
d=ImageDraw.Draw(im,"RGBA"); d.ellipse((560,20,720,180),outline=(110,80,44,60),width=9); S(im,"ReportRough")
im=paper(760,1064,(232,226,206),4); typed(im,(60,54),"СВОДКА ПО ЭВАКУАЦИИ. ИТОГОВАЯ",25); typed(im,(60,100),"в окружной архив, 1 экз.",21); typed(im,(60,162),"№    Ф.И.О., ВОЗРАСТ      ОТПРАВЛЕН",21); grid(im); k=0
for i in range(20):
    if PEOPLE[i] is None: continue
    y=196+k*42; k+=1; typed(im,(64,y+9),"%2d"%(i+1),22); typed(im,(122,y+9),PEOPLE[i][0],22); typed(im,(506,y+9),PEOPLE[i][1],22)
typed(im,(64,196+17*42+16),"Всего отправлено: 17",24); typed(im,(64,196+18*42+10),"Расхождений нет.",24); stamp(im,(600,980),["ОКРУЖНОЙ","АРХИВ","ВЕЙЛ · 40"],74); S(im,"ReportFinal")
# доска дежурств
im=paper(1200,424,(206,186,150),5,False); d=ImageDraw.Draw(im,"RGBA")
def pin(x,y): d.ellipse((x-7,y-7,x+7,y+7),fill=(150,48,40,255)); d.ellipse((x-4,y-5,x+1,y),fill=(230,150,140,200))
cards=[(40,40,300,340,"ДЕЖУРСТВА",["пн — Рыбин","вт — Савина ст.","ср — Рыбин","чт — Ершов","пт — я","сб — я","вс — я"]),(370,60,330,250,"УРОВЕНЬ",["18:00   +0,6","21:00   +1,4","00:00   +2,1","02:00   +2,5","дальше не видно"]),(730,34,220,300,"НА ЗАМЕТКУ",["лампа в архиве","мигает","","вентиль у окна","сначала ДВА","поворота"]),(980,90,190,250,"",["Купить хлеба.","Позвонить","Тоне."])]
for x,y,w,h,t,l in cards:
    p=paper(w,h,R.choice([(232,224,200),(222,214,186),(236,230,210)]),x,False); 
    if t: typed(p,(16,14),t,22)
    for i,s in enumerate(l): ink(p,(18,46+i*36),s,F("hand",25),(40,50,92),1)
    p=p.convert("RGBA").rotate(R.uniform(-2.4,2.4),Image.BICUBIC,expand=True); sh=Image.new("RGBA",p.size,(30,20,10,90)); im.paste(sh,(x+5,y+6),p.getchannel("A").point(lambda v:v//3)); im.paste(p,(x,y),p); d=ImageDraw.Draw(im,"RGBA"); pin(x+w//2,y+12)
S(im,"DutyBoard")
# рейка уровня
im=Image.new("RGB",(192,1546),(226,224,210)); d=ImageDraw.Draw(im); f=F("sign",44)
for i in range(31):
    y=1520-i*50; m=i%5==0; d.rectangle((0,y-3,96 if m else 50,y+3),fill=(40,44,44)); 
    if m: d.text((108,y),"%.1f"%(i*.1),font=f,fill=(40,44,44),anchor="lm")
for k in range(3): d.rectangle((0,1520-(k*10+5)*50-125,22,1520-(k*10+5)*50+125),fill=(150,44,36))
im=grain(im,8,40,9); d=ImageDraw.Draw(im,"RGBA"); y=1520-25*50; d.line((4,y,190,y-4),fill=(238,238,232,220),width=9)
for i,s in enumerate(["18","21","00","02"]): yy=1520-[6,14,21,25][i]*50; d.line((60,yy,150,yy+R.randint(-4,4)),fill=(240,240,236,200),width=6); ink(im,(104,yy+4),s,F("kid",44),(244,244,238),a=220)
S(im,"LevelPlate")
# карта трёх маршрутов
im=paper(1400,680,(196,204,186),6); d=ImageDraw.Draw(im,"RGBA")
def blob(cx,cy,rx,ry,n=44,a=.10,seed=1):
    r=random.Random(seed); ph=[r.uniform(0,6.28) for _ in range(4)]; return [(cx+rx*math.cos(t)*(1+a*sum(math.sin(t*(k+2)+ph[k])/(k+1.2) for k in range(4))),cy+ry*math.sin(t)*(1+a*sum(math.sin(t*(k+2)+ph[k])/(k+1.2) for k in range(4)))) for t in [i*2*math.pi/n for i in range(n)]]
for k in range(5): p=blob(820,360,430+k*26,215+k*20,60,.09,4); d.line(p+[p[0]],fill=(84,96,84,150-k*24),width=2)
lake=blob(820,360,410,200,60,.09,4); d.polygon(lake,fill=(108,146,156,150)); d.line(lake+[lake[0]],fill=(54,84,96,230),width=4)
for i in range(16): x,y=R.uniform(480,1150),R.uniform(210,510); d.line((x,y,x+R.uniform(20,46),y),fill=(70,104,118,110),width=2)
def route(p,c):
    for a,b in zip(p,p[1:]):
        L=math.hypot(b[0]-a[0],b[1]-a[1]); n=max(1,int(L/22))
        for i in range(n): t0,t1=i/n,(i+.58)/n; d.line((a[0]+(b[0]-a[0])*t0,a[1]+(b[1]-a[1])*t0,a[0]+(b[0]-a[0])*t1,a[1]+(b[1]-a[1])*t1),fill=(*c,235),width=7)
route([(1010,150),(860,120),(660,118),(480,170),(330,250),(210,330)],(60,84,120)); route([(1030,165),(1120,230),(1225,330),(1290,470),(1330,560)],(96,92,58)); route([(1040,180),(1080,290),(1105,400),(1090,500)],(156,52,42))
def spot(x,y,t,dx=16,dy=-34,c=(34,40,40)): d.rectangle((x-9,y-9,x+9,y+9),fill=(*c,255)); d.text((x+dx,y+dy),t,font=F("sign",29),fill=(*c,255))
spot(1020,150,"СТАНЦИЯ",18,-44); spot(210,330,"ПЛОЩАДЬ, АВТОБУСЫ",-120,18); spot(270,215,"ШКОЛА",-30,-44); spot(560,300,"ЛАГЕРЬ",-130,-14); spot(1330,560,"ВЕРХНЯЯ ДОРОГА",-250,22); spot(1090,508,"ЮЖНОЕ УКРЫТИЕ",20,-2,(140,44,36))
ink(im,(700,60),"1 — дамба",F("hand",31),(60,84,120)); ink(im,(1200,250),"2 — верхом",F("hand",31),(96,92,58)); ink(im,(905,330),"3 — каналом",F("hand",31),(156,52,42)); ink(im,(360,584),"дети пойдут третьим. Пешком, по камням.",F("hand",33),(44,54,100)); d.text((40,30),"ПУТИ ОТ СТАНЦИИ",font=F("sign",46),fill=(34,40,40,255)); d.rectangle((14,14,1386,666),outline=(34,40,40,200),width=3); S(im,"StationMap")
# схема канала: порядок намёком
im=paper(700,502,(214,210,190),7); d=ImageDraw.Draw(im,"RGBA"); typed(im,(34,26),"ЮЖНЫЙ КАНАЛ. ПОДЪЁМ РЕШЁТКИ",25)
d.line((60,250,640,250),fill=(50,60,70,255),width=5)
for x,n in((150,2),(330,1),(510,3)):
    d.line((x,250,x,170),fill=(50,60,70,255),width=4); d.ellipse((x-32,106,x+32,170),outline=(50,60,70,255),width=4)
    for i in range(n): c=x+(i-(n-1)/2)*18; d.ellipse((c-6,132,c+6,144),fill=(150,50,40,255))
for i in range(6): d.line((590+i*12,250,590+i*12,330),fill=(50,60,70,255),width=3)
ink(im,(40,340),"Давление держится, пока крутишь подряд.",F("hand",29)); ink(im,(40,382),"Порядок знают руки. Смотри, как делаю я.",F("hand",29)); ink(im,(40,430),"— дежурный",F("hand",27)); S(im,"CanalPlan")
# журнал дежурного
im=paper(880,600,(230,222,198),8,False); d=ImageDraw.Draw(im,"RGBA"); d.rectangle((432,0,448,600),fill=(90,74,52,70))
for i in range(14): d.line((30,60+i*38,420,60+i*38),fill=(80,96,130,70)); d.line((462,60+i*38,850,60+i*38),fill=(80,96,130,70))
for i,s in enumerate(["18:00  дождь, вода +0,6","19:30  первый автобус ушёл","20:10  второй. Крики на площади","21:00  +1,4. Подвал в воде","22:40  катер вернулся пустой","23:15  связь пропадает"]): ink(im,(36,26+i*76//2*1+i*0),s,F("hand",25),j=1)
for i,s in enumerate(["00:20  третий автобус.","Мальчик у окна всё кричал","чьё-то имя. Не записал.","","трое ушли на юг","трое ушли на юг","трое ушли на юг"]): ink(im,(470,26+i*38),s,F("hand",26),j=1)
d.ellipse((456,170,690,300),outline=(150,48,40,190),width=4); S(im,"LogBook")
# почта
rows=["Лесная, 1–14","Причал","Школа, учительская","Верхняя дорога","Дом Линд","До востребования","Возврат отправителю","При возвращении"]
order=[0,1,2,3,5,6,4,7]          # лотки 0–3 снизу, 4–7 сверху; 7 — нужный
im=Image.new("RGB",(1024,640),(226,214,184))
for n in range(8):
    p=paper(512,160,(228,216,186),20+n,False); d=ImageDraw.Draw(p); d.rectangle((10,10,502,150),outline=(120,96,60),width=4); s=rows[order[n]]; ink(p,(256,78),s,F("hand",54 if len(s)<14 else 45),(40,48,92),anchor="mm"); im.paste(p,((n%2)*512,(n//2)*160))
S(im,"PostLabels")
im=paper(600,840,(230,218,186),9); typed(im,(56,60),"ОБЪЯВЛЕНИЕ",44)
for i,s in enumerate(["С 14 октября почта","не выдаётся.","","Письма для тех, кто","уехал, не возвращать.","Держать до их","возвращения."]): typed(im,(56,170+i*52),s,30)
ink(im,(56,590),"Я подожду.",F("hand",52)); ink(im,(250,690),"М. Вест",F("hand",52)); stamp(im,(440,560),["ПОЧТА","ВЕЙЛ","14 · X"],82,(60,72,120),10); S(im,"PostNotice")
im=paper(552,744,(218,212,192),10); typed(im,(40,46),"ПРАВИЛА ВЫДАЧИ",34)
for i,s in enumerate(["1. Назовите имя.","2. Назовите улицу.","3. Распишитесь.","","Детям письма выдаём","без подписи."]): typed(im,(40,140+i*56),s,28)
ink(im,(40,540),"Элис, в очередь! :)",F("hand",42)); S(im,"PostRules")
im=Image.new("RGB",(370,84),(196,164,104)); d=ImageDraw.Draw(im); d.text((185,42),"ЛИНД",font=F("sign",56),fill=(60,44,26),anchor="mm"); S(grain(im,8,30,3),"PostLind")
# мыс: имена (прозрачный фон → кладём на полоску тем же тоном)
def strip(t,n,c=(36,48,104)):
    p=paper(1024,140,(228,218,190),n,False); ink(p,(40,64),t,F("hand",92),c,anchor="lm"); return p
for i,t in enumerate(["Элис Линд, 10 лет","Миккель Холм, 8 лет","Мара Вест, почтальон"]): S(strip(t,30+i),"Name%d"%i)
S(paper(1024,140,(228,218,190),29,False),"NameEmpty")
def bird(im,c,s,col=(40,60,120),w=5):
    x,y=c; q=lambda a,b:(x+a*s,y-b*s)
    for p in ([(-1,.55),(-.45,.28),(0,.05),(.4,.12),(.62,.02)],[(1,.72),(.55,.42),(.25,.1)],[(0,.05),(-.25,-.22),(-.62,-.55)],[(.05,.02),(-.05,-.28),(-.32,-.72)],[(.62,.02),(.74,-.05)]): pencil(im,[q(*a) for a in p],col,w,220)
im=paper(520,380,(232,224,200),12); bird(im,(250,170),130); ink(im,(150,290),"я тут. Э.",F("kid",54)); S(im,"BirdNote")
im=paper(520,640,(222,212,186),13); typed(im,(34,40),"СВОДКА, 02:40",30)
for i,s in enumerate(["Проверить южное","укрытие —","после рассвета."]): ink(im,(36,130+i*70),s,F("hand",52))
d=ImageDraw.Draw(im,"RGBA"); d.polygon([(0,640),(0,470),(90,500),(170,440),(260,520),(350,460),(430,540),(520,480),(520,640)],fill=(60,52,44,255)); S(im,"TornReport")
im=paper(620,440,(120,118,150),14); f=F("type",25)
for i,s in enumerate([" 8 Зотова М."," 9 Линд Э., 10","10 Ильин Р.","13 Линд Д., 13","14 Холм М., 8","17 Вест М., почта"]): typed(im,(50,50+i*56),s,34,(24,24,50) if i not in(1,4,5) else (16,14,60))
S(im,"Carbon")
im=paper(760,1000,(230,220,190),16); typed(im,(60,54),"ВЕРНУТЬСЯ И ПРОЧИТАТЬ",38); d=ImageDraw.Draw(im,"RGBA")
for i,s in enumerate(["Элис Линд, 10 лет","Миккель Холм, 8 лет","Мара Вест, почтальон"]): ink(im,(70,190+i*130),s,F("hand",60)); d.line((60,280+i*130,700,282+i*130),fill=(80,96,130,110),width=2)
ink(im,(70,640),"Южное укрытие. Ждали до рассвета.",F("hand",36)); ink(im,(70,700),"Не вычёркивать.",F("hand",44)); ink(im,(470,880),"Д. Линд",F("hand",52)); S(im,"SquareList")
im=paper(900,620,(238,232,214),17,False); im=im.crop((0,0,900,620)); S(im,"PhotoPaper")
print("decals", len(os.listdir(O)))
# вещи архива
im=paper(540,340,(226,216,188),21,False); d=ImageDraw.Draw(im,"RGBA"); d.rectangle((16,16,524,324),outline=(70,84,120,190),width=5); typed(im,(74,48),"ЖУРНАЛ ВЫДАЧИ",46); ink(im,(74,130),"почта. Вейл",F("hand",60)); ink(im,(250,222),"М. Вест",F("hand",64)); S(im,"Register")
for k in (9,14,17):
    im=grain(Image.new("RGB",(448,296),(176,156,112)),10,46,k); d=ImageDraw.Draw(im); f=F("sign",250)
    d.text((227,151),str(k),font=f,fill=(216,196,146),anchor="mm"); d.text((224,148),str(k),font=f,fill=(48,40,30),anchor="mm"); S(im,"Plate%d"%k)
print("keepsakes")
