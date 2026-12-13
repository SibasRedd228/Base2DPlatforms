# Time Attack 2D — проект курса

Скрипты уже лежат в открытом проекте `Base2DPlatforms-main`. Сцена собирается сама из спрайтов Kenney, которые уже есть в `Assets/Platformer Assets Base`.

## Что сделать сейчас

1. Дождись, пока Unity закончит компиляцию.
2. Если появится окно про перезапуск — закрой Unity и открой этот же проект снова.  
   В проекте был включён только новый Input System. Курс требует `Input.GetAxis` и `Input.GetButtonDown`, поэтому включены оба режима. Без перезапуска стрелки и прыжок не заработают.
3. Открой `Assets/Scenes/TimeAttack`, если после перезапуска открылась другая сцена.
4. Нажми Play.

Управление: A/D или стрелки, прыжок — пробел.

Если сцена не появилась: меню **Curso → Crear nivel Time Attack**.

## Скрипты

| Файл | Объект |
| --- | --- |
| `Assets/Scripts/PlayerController.cs` | Player |
| `Assets/Scripts/TimerManager.cs` | GameManager |
| `Assets/Scripts/Checkpoint.cs` | Checkpoint1 и Checkpoint2 |
| `Assets/Scripts/FinishPoint.cs` | Finish |
| `Assets/Scripts/CameraFollow.cs` | Main Camera |

`Assets/Scripts/Editor/TimeAttackLevelBuilder.cs` только создаёт сцену в редакторе. В игру он не попадает.

Комментарии в коде на испанском.

## Как устроена сцена

- **Player** — тег `Player`, слой Default. `Rigidbody2D` (Dynamic, Freeze Rotation) и `CapsuleCollider2D` без Is Trigger. Пустой дочерний объект `GroundCheck` стоит у ног.
- **Ground** — трава и земля. У каждой клетки `BoxCollider2D`, без Rigidbody, слой `Ground`, объект Static.
- **Checkpoint1 / Checkpoint2** — жёлтые кристаллы. `CircleCollider2D` с Is Trigger. Каждый даёт +15 секунд и потом выключает свой коллайдер.
- **Finish** — зелёный флаг. Свой скрипт, не чекпоинт: останавливает таймер и показывает победу.
- **GameManager** — `currentTime = 60`. Текст сверху, две скрытые панели.
- **Canvas** — таймер `Tiempo: …`, панели `Se acabó el tiempo` и `¡Nivel completado!`. Кнопка `Reintentar` вызывает `TimerManager.RestartLevel`. Сцена стоит в Build Settings, иначе перезагрузка не сработает.
- Камера ортографическая, Size 3.4, следует за игроком.

Падение ниже Y = -6 — тоже поражение.

## Значения на Player

| Поле | В сцене | Зачем |
| --- | --- | --- |
| Move Speed | 6.5 | Клетки Kenney по 0.7 единицы, так скорость читается |
| Jump Force | 13 | Прыжок около 2.4 единицы, хватает на мосты |
| Gravity Scale | 3.5 | Падение не зависает |
| Drag | 0.4 | Небольшой тормоз из задания |
| Ground Check Radius | 0.1 | Круг только у ног |
| Ground Layer | Ground | Иначе прыжок не видит пол |
| Fall Limit Y | -6 | Яма = поражение |
| Current Time | 60 | Старт таймера |
| Time Bonus | 15 | Награда чекпоинта |

В самом скрипте значения по умолчанию чуть другие (скорость 8, прыжок 14). На сцене они переопределены под этот набор спрайтов.

## Проверка

1. Игрок стоит на траве и прыгает только с земли.
2. Таймер сверху уменьшается с десятыми.
3. Кристалл даёт +15, текст на секунду зеленеет, кристалл сереет и второй раз не срабатывает.
4. Падение в яму открывает «Se acabó el tiempo». `Reintentar` начинает уровень заново.
5. Зелёный флаг открывает «¡Nivel completado!» и останавливает время.

## Если что-то не так

| Симптом | Что проверить |
| --- | --- |
| Ошибка про Input при Play | Unity не перезапускали после смены Input Handling |
| Нет прыжка | У Player в Ground Layer выбран только Ground. GroundCheck у ног |
| Кристалл молчит | На игроке тег Player. В сцене есть GameManager |
| Кнопка не перезагружает | `Assets/Scenes/TimeAttack` включена в File → Build Settings |
| Сцена чёрная | В сцене должен быть объект Global Light 2D |
