---
type: playtest
chapter: 4
tags: [chapter-04, camp, unity, qa]
---
# Г04 — Лагерь в Unity (Проверки)

[[Г04 — День исчезновения|Глава]] · [[Г04 — Лагерь в Unity (Спецификация)|Спецификация]] · [[Чек-лист прохождения — Лагерь и сарай|Ручной проход]]

## С чего начать

В Unity открой `Assets/Scenes/Chapter01_Veil.unity`. Из сохранения школы с `schoolCheckpoint == "camp"` Даниэль появляется у начала тропы. Иди к лампе под навесом. В лагере сначала можно осмотреть любое из трёх мест. На каждом удерживай E при активном Q до конца жеста, затем оставь Q включённым до конца сцены. Свистульку под скамьёй подними отдельно, отпустив Q.

На стенде A/D перемещают выбор, E берёт карточку, кладёт её или меняет причину. Пробел проигрывает фразу. X разделяет пару, Tab открывает блокнот. На кнопке сопоставления держи Q + E. В режиме Toggle включи Q и удерживай E.

> [!example]- Решение для тестировщика
> Столовая → причал → костёр. В автобус по отметкам → остальных ведут в укрытие. Целый рисунок, разрыв, хвост. При BAC и CBA в лоток уходит пара. При CAB третья карточка B уже на месте.

У причала поверни кольцо, дождись подъёма досок. Таймер перехода начинается после подъёма. У шкафчика верни ручку через Q. Забери кассету и схему. На дороге дождись вопроса Норы, нажми E заново. У окна станции доступна копия журнала, если нет флага получения оригинала.

## Пешком от школы до станции · CampWalk

**Повторный проход в Game View прошёл.** Из временного сохранения у открытой калитки школы Даниэль дошёл до приёмного окна станции и забрал копию журнала. По пути взял свистульку у костра, вернулся к стенду, поднял настил, забрал схему и кассету в сарае и ответил Норе по E.

Проверка `RebornChecks.CampWalk` подаёт команды на виртуальную клавиатуру и поворачивает камеру. Между точками нет перестановок игрока и перезагрузок. Дистанция по траектории 482,6 м, самый большой измеренный шаг 0,117 м за кадр. Прошло 509,1 с игрового времени с остановками для проверки и снимков. В редакторе использован фиксированный шаг 1/15 с. Это не замер темпа первого прохождения человеком.

### Q6 · целая рыба, разрыв, хвост

На широком экране при повороте каждой линии повторно учитывалось смещение интерфейса. Теперь весь рисунок строится внутри карточки. Подписи показывают, какие карточки уже на стенде. Проверен ошибочный порядок BAC. Пара «Столовая + Причал» вернулась с выбранной причиной. Затем игрок поставил её в начало и завершил ACB.

| До | После |
|---|---|
| ![[Assets/Camp/Walk/before-05-ready.png\|410]] | ![[Assets/Camp/Walk/after-05-ready.png\|410]] |

![[Assets/Camp/Walk/after-04-retry.png|840]]

### Q7 · кольцо и настил

После подъёма кольца держи Q до стыковки всех четырёх секций. Затем можно выключить Q и идти обычным шагом. В этом проходе от кадра готовности до отметки на твёрдом полу прошло 10,1 с, включая снимок и остановку у сарая. Окно перехода осталось прежним, 12 с.

![[Assets/Camp/Walk/after-06a-raising.png|840]]

| До | После |
|---|---|
| ![[Assets/Camp/Walk/before-06-span.png\|410]] | ![[Assets/Camp/Walk/after-06-span.png\|410]] |

### Субтитры

При ускоренном воспроизведении сцены таймер временных реплик отставал от игры. После исправления «У меня была сестра» прозвучало по сценарию на 2,4 с, «Да» появилось на 5,9 с. Проверка подтвердила флаг `SchoolClarity`, отсутствие старого текста в конце тропы и у настила. Сведение голоса и фона оценивается отдельно на слух.

Кадры 1920 × 888 сохранены в Game View через `ScreenCapture.CaptureScreenshot`. Ниже остаётся предыдущий прогон с отдельными проверками контактов и кадрами камеры без интерфейса.

## Прогон 25.12.2026

Unity 6000.7.0f1. Редактор работал в отдельной копии проекта. Файлы перенесены в основной проект и сверены по SHA-256. В сцене сохранились все 14 838 исходных идентификаторов Unity. Объект `@Camp` остался без изменений, корень `04_Camp` один. Вызов через `-batchmode -executeMethod RebornChecks.<метод>`. В Play Mode используется временный слот.

| Метод | Флаг -quit | Код выхода |
|---|---|---|
| BuildCamp | да | 0 |
| CampPlay | нет | 0 |
| Camp | да | 0 |
| Core | да | 0 |
| Play | нет | 0 |
| School | да | 0 |
| VeilPlay | нет | 0 |
| Notebook | да | 0 |
| SchoolPlay | нет | 0 |

### Что проверено

- Сборщик нашёл границу школы и отдельный `@Camp`. Пол под ногами проверен лучом. В Play Mode Даниэль дошёл от старого сохранения до стенда без переноса.
- Структурный тест перебрал 54 комбинации и нашёл одно решение. В игре проверены шесть порядков обхода и 12 вариантов подбора M. Между отдельными контактами тест переставляет игрока, затем использует сенсор и ввод с клавиатуры.
- Проверены отмена A в Hold, прохождение A в Toggle, решение стенда с клавиатуры, F5/F9 в лагере и на дороге, восстановление незаконченной кассеты, ручной ответ после Tab и загрузки.
- Пройден настил в обе стороны. Проверены пауза с блокнотом и шесть возвратов на берег. Удалось выйти к станции с 0/6 находок и вернуться через калитку. Осмотр 6/6 не изменил сюжетные флаги. Копия журнала не выставила `QMailRecovered`.
- На ранних прогонах исправлены порог высадки у сарая и неверные ожидания теста для CAB и возврата после решения стенда.

### Что проверить вручную

Геометрия и анимация пока черновые. Точки контакта для B и C сдвинуты к скамье и свае, посадка настила находится на высоте 1,70 м. Нужен проход от школы до станции с обычной камерой, проверка читаемости карточек, касания рукой и переходов света. Не все действия проверены в обоих режимах Q. Английский перевод блокнота и целей неполный.

В `Resources/CampAudio/ru` лежат 58 WAV, включая монтажные фрагменты. Проверен старт голоса у стенда. В CMP-10 к паузе перед ответом Элис привязаны `StepWood1` и `Coat`. Сверить на слух уровни, стыки, произношение имён и голос дежурного. Тринадцать реплик Даниэля пока идут текстом. Это L19–L24, варианты с L09, L12, L17 и четыре дорожных комментария. В Г05 остаётся подключить обе версии журнала к Q8. Обе задачи Г03 по звуку и дополнительным диалогам открыты.

## Камера в Play Mode

Кадры 1440 × 810. Снято через `Camera.main.Render`, без экранных подсказок и интерфейса стенда.

### Тропа к лагерю

![[Assets/Camp/01-Trail.png|840]]

### Стенд под навесом

![[Assets/Camp/02-Board.png|840]]

### A · Столовая

![[Assets/Camp/03-Dining.png|840]]

### C · Причал

![[Assets/Camp/04-Pier.png|840]]

### B · У костра

![[Assets/Camp/05-Fire.png|840]]

### Настил Q7

![[Assets/Camp/06-Span.png|840]]

### Лодочный сарай

![[Assets/Camp/07-Shed.png|840]]

### Калитка 9 со стороны дороги

![[Assets/Camp/08-Gate.png|840]]

## Выдержка из лога

```text
Unity 6000.7.0f1 · Chapter01_Veil · изолированная копия
Выдержки из логов Unity. Полные логи release-<метод>.log лежат рядом.
Коды завершения получены от процессов Unity. Аргументы взяты из логов.

[release-BuildCamp.log] exit 0
-batchmode -quit -executeMethod RebornChecks.BuildCamp
[Licensing::Module] Error: Access token is unavailable; failed to update
d3d12: failed to query info queue interface (0x80004002).
CAMP seam Center: (139.00, 2.40, 91.00), Extents: (0.18, 7.00, 6.00) @Camp (0.00, 4.40, 0.00)
CAMP BUILD PASS

[release-CampPlay.log] exit 0
-batchmode -executeMethod RebornChecks.CampPlay
[Licensing::Module] Error: Access token is unavailable; failed to update
d3d12: failed to query info queue interface (0x80004002).
CAMP SCENE PASS / 54 combinations, 1 solution, pairs retained, 19 points, static floors, RU voices
COURTS LOOP PASS 68,90015
BROKEN BRIDGE PASS
WEST BANK PASS
VEIL SCENE PASS
CAMP old checkpoint + boundary PASS
CAMP shot 01-Trail
CAMP shot 02-Board
CAMP walk from legacy save to noticeboard PASS
CAMP list audio PASS samples=1024
CAMP shot 03-Dining
CAMP A Hold cancellation and Toggle PASS
CAMP shot 04-Pier
CAMP F5/F9 pier (233.80, 1.78, 138.00)  0
CAMP shot 05-Fire
CAMP F5/F9 camp_board (221.00, 1.78, 156.00)  0
CAMP F5/F9 camp_solved (221.00, 1.78, 156.00) memory 0
CAMP Q6 PASS: manual ACB + KU, restored memory
CAMP shot 06-Span
CAMP shot 07-Shed
CAMP F5/F9 boathouse (249.50, 1.78, 138.00)  0
CAMP F5/F9 boathouse (249.50, 1.78, 138.00)  0
CAMP F5/F9 boathouse (249.50, 1.78, 138.00) tape 2
CAMP F5/F9 station_road (263.00, 1.78, 171.00)  0
CAMP shot 08-Gate
CAMP F5/F9 camp_solved (221.00, 1.78, 156.00)  0
CAMP lore 6/6 PASS, copy of mail register, notebook
CAMP reverse and 6 rescue paths PASS
CAMP discovery PASS all 6 orders, 12 M pickup cases
CAMP PLAY PASS 0/6, Q7, Tab, F9, tape, manual E, gate 9 and return to 6
REBORN PLAY PASS

[release-Camp.log] exit 0
-batchmode -quit -executeMethod RebornChecks.Camp
[Licensing::Module] Error: Access token is unavailable; failed to update
d3d12: failed to query info queue interface (0x80004002).
CAMP SCENE PASS / 54 combinations, 1 solution, pairs retained, 19 points, static floors, RU voices
Curl error 23: Failure writing output to destination, passed 13 returned 0

[release-Core.log] exit 0
-batchmode -quit -executeMethod RebornChecks.Core
[Licensing::Module] Error: Access token is unavailable; failed to update
d3d12: failed to query info queue interface (0x80004002).
REBORN CORE PASS

[release-Play.log] exit 0
-batchmode -executeMethod RebornChecks.Play
[Licensing::Module] Error: Access token is unavailable; failed to update
d3d12: failed to query info queue interface (0x80004002).
REBORN PLAY PASS

[release-School.log] exit 0
-batchmode -quit -executeMethod RebornChecks.School
[Licensing::Module] Error: Access token is unavailable; failed to update
d3d12: failed to query info queue interface (0x80004002).
SCHOOL SCENE PASS: 67 grounded, enclosed court, 14+1 desks

[release-VeilPlay.log] exit 0
-batchmode -executeMethod RebornChecks.VeilPlay
[Licensing::Module] Error: Access token is unavailable; failed to update
d3d12: failed to query info queue interface (0x80004002).
COURTS LOOP PASS 68,90015
BROKEN BRIDGE PASS
WEST BANK PASS
VEIL SCENE PASS
COURTS PLAY PASS
SCHOOL AUDIO house directions PASS
VEIL LORE PASS L01
VEIL LORE PASS L02
VEIL LORE PASS L03
VEIL LORE PASS L04
VEIL LORE PASS L05
VEIL LORE PASS L06
WATER BRIDGE PLAY PASS (32.02, 0.17, 29.06)
VEIL PLAY PASS
REBORN PLAY PASS

[release-Notebook.log] exit 0
-batchmode -quit -executeMethod RebornChecks.Notebook
[Licensing::Module] Error: Access token is unavailable; failed to update
d3d12: failed to query info queue interface (0x80004002).
NOTEBOOK PASS

[release-SchoolPlay.log] exit 0
-batchmode -executeMethod RebornChecks.SchoolPlay
[Licensing::Module] Error: Access token is unavailable; failed to update
d3d12: failed to query info queue interface (0x80004002).
SCHOOL SCENE PASS: 67 grounded, enclosed court, 14+1 desks
COURTS LOOP PASS 68,90015
BROKEN BRIDGE PASS
WEST BANK PASS
VEIL SCENE PASS
SCHOOL AUDIO 11 decoded clips PASS
SCHOOL AUDIO hill PASS, playing=True, samples=3072
SCHOOL AUDIO Alice PASS, samples=17448
SCHOOL reload PASS: classroom (64.16, 4.72, 49.75)
SCHOOL reload PASS: west (25.71, -0.03, 29.00)
SCHOOL return before register PASS
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL radio checkpoints PASS
SCHOOL reload PASS: gate (71.00, 4.48, 62.30)
SCHOOL AUDIO radio, pause, F9, clarity PASS
SCHOOL reload PASS: camp (134.00, 1.78, 91.00)
SCHOOL continuous PASS 548,0566 m, no optional lore, both ways
SCHOOL reload PASS: square (4.00, 0.12, 38.00)
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL L13-18 and saves PASS
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL cancellation, early route, toggle PASS
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS TDBC
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS DTBC
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS DBTC
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL order PASS DBCT
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS TDCB
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS DTCB
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS DCTB
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS DCBT
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS TBDC
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS BTDC
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS BDTC
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS BDCT
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS TBCD
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS BTCD
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS BCTD
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL order PASS BCDT
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS TCDB
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS CTDB
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS CDTB
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL reload PASS: staff (77.18, 4.72, 51.47)
SCHOOL order PASS CDBT
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS TCBD
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS CTBD
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS CBTD
SCHOOL reload PASS: hall (71.00, 4.72, 42.00)
SCHOOL order PASS CBDT
REBORN PLAY PASS
```
