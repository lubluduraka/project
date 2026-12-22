"""Локальная копия готового экспорта. Не запускает скрипты Unreal и не меняет Assets."""
import argparse
import filecmp
import json
from pathlib import Path, PureWindowsPath
import shutil
import sys

TOOLS = Path(__file__).resolve().parent
PROJECT = TOOLS.parents[1]
EXPORT = PROJECT / 'UnityExports'
INDEX = PROJECT / 'UnityExports.local'


def check_path(path):
    if path.is_symlink() or path.is_junction():
        raise ValueError(f'Ссылка вместо обычного файла или каталога: {path}')


def mirror(source, target, verify):
    source = source.resolve(strict=True)
    if not source.is_dir() or source == target or source in target.parents or target in source.parents:
        raise ValueError('Нужны два отдельных каталога')
    copied = total = size = 0
    for folder, dirs, names in source.walk(on_error=fail):
        dest = target / folder.relative_to(source)
        check_path(dest)
        if not verify:
            dest.mkdir(exist_ok=True)
        if not dest.is_dir():
            raise FileNotFoundError(dest)
        for name in dirs:
            check_path(folder / name)
        for name in names:
            src, dst = folder / name, dest / name
            check_path(src)
            check_path(dst)
            if not dst.exists() and not verify:
                with src.open('rb') as reader, dst.open('xb') as writer:
                    shutil.copyfileobj(reader, writer)
                copied += 1
            if not dst.is_file() or not filecmp.cmp(src, dst, shallow=False):
                raise ValueError(f'Отсутствует или изменён файл: {dst}. Автозамена выключена.')
            total += 1
            size += src.stat().st_size
    print(f'Проверено: {total}; добавлено: {copied}; байт: {size}')


def fail(error):
    raise error


def index():
    check_path(INDEX)
    INDEX.mkdir(exist_ok=True)
    data = json.loads((EXPORT / 'manifest.json').read_bytes())
    missing = {}
    for key, entry in data['meshes'].items():
        path = EXPORT / 'meshes' / PureWindowsPath(entry['glb']).name
        if not path.is_file():
            raise FileNotFoundError(path)
        entry['glb'] = path.relative_to(PROJECT).as_posix()
    for guid, original in data['textures'].items():
        local = EXPORT / 'textures' / PureWindowsPath(original).name
        if local.is_file():
            data['textures'][guid] = local.relative_to(PROJECT).as_posix()
        else:
            missing[guid] = original
            data['textures'][guid] = None
    models = sorted(p.relative_to(PROJECT).as_posix() for p in EXPORT.rglob('*.glb'))
    for name, value in [('manifest', data), ('missing-textures', missing), ('models', models)]:
        output = INDEX / (name + '.json')
        check_path(output)
        output.write_text(json.dumps(value, ensure_ascii=False, indent=1), encoding='utf-8')
    print(f'GLB: {len(models)}; записей сеток: {len(data["meshes"])}; текстур вне копии: {len(missing)}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path, help='Папка экспорта с manifest.json')
    parser.add_argument('--verify', action='store_true', help='Только побайтовое сравнение')
    args = parser.parse_args()
    try:
        if not (args.source / 'manifest.json').is_file():
            raise ValueError('В исходном каталоге нет manifest.json')
        mirror(args.source, EXPORT, args.verify)
        if not args.verify:
            index()
    except (OSError, ValueError, KeyError) as error:
        sys.exit(str(error))
