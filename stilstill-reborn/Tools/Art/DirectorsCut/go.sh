#!/bin/bash
# go.sh <скрипт> <имя> <n>: Blender в фоне и контактный лист t1..tn
cd "$(dirname "$0")"
D:/blender/blender.exe -b --factory-startup --python $1 2>&1 | grep -v "Saved\|^Fra\|^$\|Blender" | tail -${4:-14}
python - "$2" "${3:-4}" <<'PY'
import sys
from PIL import Image
n=int(sys.argv[2]); a=[Image.open(f'Review/t{i+1}.png').convert('RGB') for i in range(n)]
w,h=a[0].size; c=1 if w>h*2 else 2 if n>1 else 1; r=(n+c-1)//c
im=Image.new('RGB',(w*c,h*r))
for i,x in enumerate(a): im.paste(x,((i%c)*w,(i//c)*h))
im.thumbnail((1500,1500)); im.save(f'Review/{sys.argv[1]}.jpg',quality=88)
PY
