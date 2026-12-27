# Системный python: вклеить Элис в отпечаток до выцветания: тон, мягкость и зерно берутся у самого снимка.
from PIL import Image, ImageFilter, ImageEnhance, ImageChops, ImageDraw
import random
random.seed(17)
p = Image.open('Assets/_Game/Resources/Notebook/Photo.png').convert('RGBA'); alpha = p.getchannel('A')
a = Image.open('Tools/Art/DirectorsCut/Review/alice_b.png').convert('RGBA'); k = 1.02
a = a.resize((int(500*k), int(700*k)), Image.LANCZOS)
g = a.convert('L').point(lambda v: int(max(0, min(255, (v-34)*1.12+14))))
tone = Image.merge('RGB', [g.point(lambda v, c=c, w=w: int(c+(w-c)*v/255)) for c, w in ((40, 232), (40, 222), (36, 200))])
layer = Image.new('RGBA', p.size, (0, 0, 0, 0)); body = tone.convert('RGBA'); body.putalpha(a.getchannel('A').point(lambda v: int(v*.93)))
layer.paste(body, (432-body.width//2, 14)); layer = layer.filter(ImageFilter.GaussianBlur(2.1))
hole = Image.new('L', p.size, 0); ImageDraw.Draw(hole).rectangle((44, 40, 622, 412), fill=255); hole = hole.filter(ImageFilter.GaussianBlur(3))
layer.putalpha(ImageChops.multiply(layer.getchannel('A'), hole))
# Пятно выцветания отступает, но не исчезает: справа снимок всё ещё светлее.
veil = Image.new('L', p.size, 0); ImageDraw.Draw(veil).ellipse((300, 30, 600, 470), fill=95); veil = ImageChops.multiply(veil.filter(ImageFilter.GaussianBlur(45)), hole)
base = p.convert('RGB'); dark = ImageEnhance.Brightness(base).enhance(.62)
out = Image.composite(dark, base, veil).convert('RGBA'); out.alpha_composite(layer)
grain = Image.effect_noise(p.size, 26).convert('L'); m = layer.getchannel('A').filter(ImageFilter.GaussianBlur(2))
rgb = out.convert('RGB'); noisy = ImageChops.overlay(rgb, Image.merge('RGB', [grain]*3)); out = Image.composite(noisy, rgb, m.point(lambda v: int(v*.75)))
out = out.convert('RGBA'); out.putalpha(alpha); out.save('Assets/_Game/Resources/Notebook/PhotoRestored.png')
W = Image.new('RGB', (1350, 490), (20, 20, 20)); W.paste(p, (0, 0), p); W.paste(out, (680, 0), out); W.save('Logs/Director/s2.jpg')
