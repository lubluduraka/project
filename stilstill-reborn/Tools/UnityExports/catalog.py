"""Сводка и поисковый каталог имён, без изменения моделей и импорта в Assets."""
import csv
import json
from pathlib import Path
import re
from collections import Counter

INDEX = Path(__file__).resolve().parents[2] / 'UnityExports.local'
RULES = [
    ('Технические сетки',r'^ucx|collider|collision|convexhull|trigger|navmesh|occluder'),
    ('Сборные сетки',r'^combined_mesh|^vbsp_'),
    ('Кадры анимации',r'^(flap|soar|idle).*snap'),
    ('Декали и эффекты',r'decal|particle|smoke|flare|splash|fog|firefx'),
    ('Растительность',r'beech|spruce|forest|grass|branch|leaf|leaves|bush|sapling|fl[o]wer|fern|shrub|(?:^|_)(?:fir|oak|pine|tree|birch|ivy)'),
    ('Освещение',r'lamp|lightbulb|flashlight|lantern|chandelier|streetlight|ceilinglight|spotlight'),
    ('Мебель',r'furniture|bookshelf|chair|sofa|couch|bench|shelf|shelves|desk|table|cupboard|closet|cabinet|dresser|wardrobe|mattress|pillow|stool|locker|^bed'),
    ('Двери и окна',r'window|door|curtain|blinds|shutter'),
    ('Транспорт',r'wheel|truck|tire|tyre|vehicle|bumper|sedan|bicycle|trailer|motorcycle|(?:^|_)(car|bus)(?:_|$)'),
    ('Улица и дороги',r'road|asphalt|pavement|sidewalk|fence|signpost|parking|highway|curb|guardrail|bridge|gate|street|hydrant|pole|gasstation'),
    ('Постройки',r'wall|house|floor|roof|ceiling|stair|porch|railing|building|basement|pillar|facade|garage|chimney|barn|cabin|modular'),
    ('Инструменты',r'hammer|sickle|shovel|wrench|saw|drill|tool|knife|screw|plier|ladder|axe'),
    ('Техника',r'television|radio|phone|monitor|computer|keyboard|printer|fridge|oven|microwave|camera|speaker|toaster|washer|battery'),
    ('Тара и хозяйство',r'bucket|bottle|barrel|crate|basket|trash|garbage|container|dumpster|paintcan|box|carton|tarp|pallet|palette|junkpile|sack|bag'),
    ('Быт и интерьер',r'book|paper|clock|carpet|mirror|picture|poster|frame|towel|toilet|sink|bath|shower|soap|vase|plate|bowl|mug|cup|kettle|glass'),
    ('Ландшафт',r'rock|stone|boulder|cliff|gravel|terrain|ground|pebble|water'),
]


def category(path):
    if '/terrain/' in path:
        return 'Тайлы рельефа'
    for group, pattern in RULES:
        if re.search(pattern, Path(path).stem, re.I):
            return group
    return 'Без категории'


def build():
    paths = json.loads((INDEX/'models.json').read_bytes())
    rows = sorted((category(p), Path(p).stem, p) for p in paths)
    with (INDEX/'catalog.csv').open('w', encoding='utf-8-sig', newline='') as f:
        writer = csv.writer(f, delimiter=';')
        writer.writerow(['Категория по имени','Название','Путь в архиве'])
        for group, name, path in rows:
            writer.writerow([group, "'"+name if name.startswith(('=', '+', '-', '@')) else name, path])
    print(len(rows), Counter(group for group, _, _ in rows))


if __name__ == '__main__':
    build()
