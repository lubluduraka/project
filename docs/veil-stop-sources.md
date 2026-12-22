# Вейл — материалы остановки

Исходные карты цвета Poly Haven (CC0), 1K JPG. Производные в `stilstill-reborn/Assets/_Game/Data/Chapter01/Stop` уменьшены до 512×512 и тонированы под освещение главы.

- Wall — [Dark Wooden Planks](https://polyhaven.com/a/dark_wooden_planks), поворот на 90°.
- Seat — [Brown Planks 04](https://polyhaven.com/a/brown_planks_04).
- Slab, загрязнение авторского расписания — [Cracked Concrete 02](https://polyhaven.com/a/cracked_concrete_02).
- Iron — [Rusty Metal 02](https://polyhaven.com/a/rusty_metal_02).
- Track — [Gravel Road](https://polyhaven.com/a/gravel_road) и [Brown Mud Rocks 01](https://polyhaven.com/a/brown_mud_rocks_01), 35:65.
- Verge — [Brown Mud Leaves 01](https://polyhaven.com/a/brown_mud_leaves_01).

Время рейсов на расписании — декоративный текст, не механика. Построение остановки — `Chapter01Builder.DressStop`. Микрорельеф вычисляется в `VeilMatte` по яркости, не по отдельным картам нормалей. Маска дороги в варианте `VEIL_APPROACH` следует первому изгибу `Lane`.
