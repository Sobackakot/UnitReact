# 03 · ReactiveProperty и ReactiveTrigger

Родительский документ: [README.md](README.md)

- **`ReactiveProperty<T>`** — значение + уведомления об изменении. Подписка
  **сразу** получает текущее значение; сеттер с тем же значением не стреляет.
- **`ReactiveTrigger`** — сигнал без данных (`Unit`). Значение не хранит;
  подписка **не** вызывается сразу.

Оба поддерживают Rx-extensions (`Where`, `Select`, `Skip`, …) и `SubscribeAsync`.

> В примерах ниже `My*`-имена и поля-заглушки — выдуманы ради примера;
> API UnitReact — реальный. После каждого примера — разбор по строкам.

---

## ReactiveProperty: полный цикл

```csharp
// 1. Создать
var prop = new ReactiveProperty<int>(100);

// 2. Читать / писать
int v = prop.Value;
prop.Value = 80;
int implicitCast = prop;             // implicit operator T

// 3. Подписаться — лямбда (вызовется СРАЗУ со значением 100)
using var sub = prop.Subscribe(val => Debug.Log(val));

// 3а. Подписаться методом-группой
using var sub2 = prop.Subscribe(OnValueChanged);
void OnValueChanged(int value) { /* … */ }

// 4. Отписаться
sub.Dispose();
// или всех сразу:
prop.Dispose();
```

**Разбор:**

1. `new ReactiveProperty<int>(100)` — создаётся с начальным значением; оно
   уже «актуально» для будущих подписчиков.
2. `prop.Value` — чтение текущего значения.
3. `prop.Value = 80` — запись: рассылает новое значение всем подписчикам.
4. `int implicitCast = prop;` — `implicit operator T`: property ведёт себя как
   само значение (удобно в выражениях и сравнениях).
5. Первый `Subscribe` вызовет обработчик **немедленно** со значением `100` —
   ключевое отличие от «событий»: подписчик сразу синхронизируется с состоянием.
6. Запись того же значения (`80 → 80`) ничего не рассылает — защита от спама.
7. `sub.Dispose()` — отписка одной конкретной подписки; `prop.Dispose()` —
   снятие **всех** подписчиков (владелец прекращает вещание).

С операторами и жизненным циклом:

```csharp
readonly CompositeDisposable _bag = new();

prop
    .Skip(1)                 // пропустить initial-значение
    .Where(v => v > 0)
    .Take(5)
    .Subscribe(OnValueChanged)
    .AddTo(_bag);

void OnDestroy() => _bag.Dispose();
```

**Разбор:**

1. `Skip(1)` — пропустить немедленный initial-вызов: реагировать только на
   реальные изменения после подписки.
2. `Where(v => v > 0)` — фильтр: в обработчик попадают не все значения.
3. `Take(5)` — после пятого значения подписка закроется **автоматически**.
4. `.AddTo(_bag)` — подписка попадает в `CompositeDisposable`; один
   `_bag.Dispose()` отпишет всё (подробно — [07](07-Extensions-Subscriptions.md)).

Async-подписка:

```csharp
prop.SubscribeAsync(async (val, ct) =>
{
    await UniTask.Delay(100, cancellationToken: ct);
}, destroyCancellationToken).AddTo(_bag);
```

**Разбор:**

1. `SubscribeAsync(async (val, ct) => …, token)` — обработчик асинхронный и
   получает `CancellationToken`.
2. `destroyCancellationToken` — токен времени жизни владельца (например,
   `MonoBehaviour`): при уничтожении «хвост» async-работы отменится.
3. `.AddTo(_bag)` — стандартная отписка.

## Шаблон из проекта: владелец состояния

```csharp
// Шаблон: владелец состояния. Наружу — read-only контракт,
// запись — через отдельный trigger-интерфейс (писатель отделён от читателя).
internal class MyToggle : IMyToggle, IMyToggleEvents, IMyToggleTrigger, IDisposable
{
    public MyToggle() => _isActive = new ReactiveProperty<bool>(false);

    protected readonly ReactiveProperty<bool> _isActive;

    // наружу — только read-only контракт:
    public IReadOnlyReactiveProperty<bool> IsActive => _isActive;

    // запись — через отдельный trigger-интерфейс:
    void IMyToggleTrigger.SetActive(bool isActive) => _isActive.Value = isActive;

    public void Dispose() => _isActive.Dispose();
}
```

**Разбор:**

1. Поле `_isActive` приватное (`protected readonly` для наследников владельца):
   никто не пишет значение напрямую.
2. `IsActive => _isActive` — наружу отдаётся `IReadOnlyReactiveProperty<bool>`:
   подписчики могут слушать, но не писать.
3. `IMyToggleTrigger.SetActive(...)` — явная реализация интерфейса-триггера:
   запись возможна только через контракт «писателя» (вызов через интерфейс,
   а не через класс).
4. `Dispose()` — владелец обязан снять всех подписчиков при своей смерти.

Потребитель подписывается так:

```csharp
_subscriptions = new CompositeDisposable();

toggle.IsActive
    .Subscribe(OnActiveChanged)     // метод-группа
    .AddTo(_subscriptions);         // отписка одной строкой в Dispose
```

**Разбор:** подписка немедленно получит текущее состояние — UI
синхронизируется без ручного «первого обновления»; `.AddTo(_subscriptions)`
централизует отписку в `Dispose` владельца.

## Шаблон из проекта: данные → виджеты UI

```csharp
// Контракт модели — read-only наружу
IReadOnlyReactiveProperty<MyData> Data { get; }

// Привязка виджетов к данным; перепривязка при смене сфокусированной сущности
private void BindDataToWidget(IReadOnlyReactiveProperty<MyData> data, IMyWidget widget)
{
    data
        .Select(d => d.Stats.TryGetValue(widget.Kind, out var stat) ? stat : default)
        .DistinctUntilChanged(stat => (stat.Current, stat.Max))   // не дёргать UI попусту
        .Subscribe(stat => widget.UpdateView(stat.Current, stat.Max))
        .AddTo(_bindings);                                        // жизненный цикл привязки
}

private void OnFocusChanged(IMyAggregate entity)
{
    _bindings.Dispose();   // отписать всё от СТАРОЙ сущности одной операцией
    // …
    foreach (var widget in _widgets)
        BindDataToWidget(entity.Model.Data, widget);   // привязать к новой
}
```

**Разбор:**

1. `Select(d => d.Stats…)` — из «большого» объекта данных извлекаем только
   нужный стат: виджет не знает о всей структуре данных.
2. `DistinctUntilChanged(stat => (stat.Current, stat.Max))` — сравнение по
   кортежу значений: подписчик сработает, только если реально поменялись
   `Current`/`Max` (а не при каждом апдейте данных — их бывает много).
3. `Subscribe(stat => widget.UpdateView(…))` — лямбда-подписка (можно
   методом-группой).
4. `.AddTo(_bindings)` — все привязки текущей сущности в одной «сумке».
5. `OnFocusChanged`: `_bindings.Dispose()` — массовая отписка от старого
   владельца, затем заново `BindDataToWidget` для нового. Так делается
   «перепривязка» без ручного отслеживания каждой подписки.

---

## ReactiveTrigger: полный цикл

```csharp
// 1. Создать (опционально с Gate от дабл-кликов)
var trigger = new ReactiveTrigger()
    .WithGate(cooldownSeconds: 0.2f, skipIfRunning: true);

// 2. Подписаться — Action без аргумента (Unit), лямбда…
using var sub = trigger.Subscribe(() => DoSomething());
// …или с параметром-Unit…
using var sub2 = trigger.Subscribe(_ => DoSomething());
// …или методом-группой без аргумента
using var sub3 = trigger.Subscribe(DoSomething);

// 3. Вызвать
trigger.Invoke();

// 4. Отписаться
sub.Dispose();
trigger.Clear();     // всех подписчиков
trigger.Dispose();   // = Clear
```

**Разбор:**

1. `WithGate(0.2f, skipIfRunning: true)` — встроенный анти-спам: повторные
   `Invoke()` чаще 0.2 с подавляются (например, дабл-клик).
2. Три варианта подписки — одно и то же: параметр `Unit` можно игнорировать;
   `Subscribe(DoSomething)` — метод-группа без аргументов.
3. `Invoke()` — сигнал «в воздух»: значения нет; подписка **не** срабатывает
   при подключении (нет current-значения).
4. `Clear()` — снять всех подписчиков; `Dispose()` — то же самое (полная зачистка).

Async-подписка (триггер тоже умеет):

```csharp
using var subAsync = trigger.SubscribeAsync(async (_, ct) =>
{
    await DoSomethingAsync(ct);
}, destroyCancellationToken).AddTo(_bag);
```

**Разбор:** та же механика, что у Property: асинхронный обработчик с токеном,
`.AddTo(_bag)` для отписки. `_` — параметр `Unit` не используется.

Отличие от Property: **подписка не срабатывает сразу** (нет текущего значения)
и **нет данных** — только факт «событие случилось».

Типичное применение — сигналы интерфейсов-триггеров (семейства `I*Trigger`:
смены фокуса, перерисовки), где важен сам факт события, а не payload.

---

## Шпаргалка API

| Тип | Создание | Запись/вызов | Подписка | Отписка |
|---|---|---|---|---|
| `ReactiveProperty<T>` | `new ReactiveProperty<T>(initial)` | `prop.Value = x` | `Subscribe(Action<T>)`, `SubscribeAsync(...)` | `sub.Dispose()`, `prop.Dispose()` |
| `ReactiveTrigger` | `new ReactiveTrigger()` (+`.WithGate(...)`) | `trigger.Invoke()` | `Subscribe(Action)`, `Subscribe(_ => …)` | `sub.Dispose()`, `trigger.Clear()` / `Dispose()` |

## Правила

1. Наружу — только `IReadOnlyReactiveProperty<T>` / `IReadOnlyReactiveTrigger`;
   запись — отдельный trigger/mutator-интерфейс.
2. `Skip(1)` — если initial-значение в подписке не нужно.
3. `DistinctUntilChanged(key)` — для «дорогих» подписчиков (UI).
4. Владелец property обязан вызвать `Dispose()` (обычно в `Dispose` владельца).
