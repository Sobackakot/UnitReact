# 07 · Extensions, операторы и подписки

Родительский документ: [README.md](README.md)

Все источники событий UnitReact поддерживают Rx-style extensions **кроме
Subject/Observer** (у них только `Register`/`SubscribeAll`/`UnsubscribeAll`).
Этот файл — полный список операторов, lifecycle-примитивов и моста к чужим событиям.

> В примерах ниже `My*`-имена — выдуманы ради примера; API UnitReact — реальный.
> После каждого примера — разбор по строкам.

---

## Список операторов (на любом `ISubscribable<T>`)

| Оператор | Назначение |
|---|---|
| `Where(predicate)` | фильтр |
| `Select(projection)` | проекция (`SelectObservable`) |
| `DistinctUntilChanged()` | без подряд идущих повторов |
| `DistinctUntilChanged(keySelector)` | сравнение по вычисленному ключу |
| `Skip(n)` | пропустить первые n (обычно initial-значение) |
| `Take(n)` | первые n, потом авто-отписка (`TakeSubscription`) |
| `Gate(sec, skipIfRunning)` | анти-спам на уровне цепочки (`GateObservable`) |
| `SubscribeAsync(async (T, ct) => …, token)` | асинхронный обработчик |
| `AddTo(CompositeDisposable)` | подписку в «сумку» для массовой отписки |
| `Subscribe(() => …)` на `ISubscribable<Unit>` | триггер как `Action` без аргумента |

Реализации операторов — внутренние (`Implementations/Reactive/Operators/`),
наружу торчат только extensions (`ReactiveSyncExtensions`, `ReactiveAsyncExtensions`).

## Цепочка целиком

```csharp
MessageBroker.Receive<MyMessage>()
    .Select(m => m.Value)
    .DistinctUntilChanged(v => v)
    .Where(v => v > 0)
    .Take(3)
    .SubscribeAsync(async (v, ct) => await HandleAsync(v, ct), ct)
    .AddTo(_bag);
```

**Разбор по цепочке:**

1. `MessageBroker.Receive<MyMessage>()` — источник (работает и с Property,
   Trigger, `FastEventHubRx.Receive`, EventBinding — цепочка одинаковая).
2. `Select(m => m.Value)` — проекция: дальше цепочка оперирует значением.
3. `DistinctUntilChanged(v => v)` — пропуск повторов значения подряд.
4. `Where(v => v > 0)` — фильтр.
5. `Take(3)` — после трёх значений подписка закроется сама.
6. `SubscribeAsync(async (v, ct) => …, ct)` — асинхронная обработка с токеном.
7. `AddTo(_bag)` — подписка в «сумку»: отписка одним `Dispose`.

## CompositeDisposable — «сумка» подписок

```csharp
readonly CompositeDisposable _bag = new();

prop.Subscribe(OnValueChanged).AddTo(_bag);
hub.Receive<MyEvent>().Subscribe(OnEvent).AddTo(_bag);
broker.Receive<MyMessage>().Subscribe(OnMessage).AddTo(_bag);

void Dispose() => _bag.Dispose();   // отпишет всё разом
```

**Разбор:**

1. `_bag` — поле-владелец: все подписки класса сходятся в одну точку.
2. Каждый `Subscribe(...)` возвращает подписку; `AddTo(_bag)` регистрирует её
   в сумке.
3. `_bag.Dispose()` — отпишет всё разом; вызывается в `Dispose` владельца
   (`MonoBehaviour.OnDestroy`, сервисе с `IDisposable` и т.п.).

Шаблон из проекта — подписка на read-only состояние:

```csharp
// Пример: bag как единственный владелец отписок
_subscriptions = new CompositeDisposable();
prop.Subscribe(OnActiveChanged).AddTo(_subscriptions);
// Dispose() → _subscriptions.Dispose()
```

**Разбор:** `prop` — `IReadOnlyReactiveProperty` чужого владельца; подписка
немедленно получит текущее значение; `OnActiveChanged` — метод-группа (без
замыканий); `_subscriptions` — bag этого класса, освобождается в его `Dispose`.

И перепривязка при смене владельца:

```csharp
_bindings.Dispose();                          // отписать от старой сущности
BindDataToWidget(entity.Model.Data, widget);  // привязать к новой
```

**Разбор:** классический паттерн «смены владельца подписок»: сначала
`Dispose()` старой сумки (все её подписки сняты), затем заново биндим на
нового владельца. Не нужно помнить каждую подписку по отдельности.

## EventBinding — мост к чужому C# event

```csharp
// где-то объявлен обычный C#-event:
public event Action<float> OnHeal;

using var sub = EventBinding.FromEvent<float>(
        add:    h => OnHeal += h,     // как подписаться
        remove: h => OnHeal -= h)     // как отписаться
    .Where(v => v > 0)
    .Take(10)
    .Subscribe(OnHealReceived);

OnHeal?.Invoke(15f);   // исходный event
// sub.Dispose() — снимет handler с event
```

**Разбор:**

1. `FromEvent<float>(add, remove)` — оборачивает чужой C#-event: два акцессора
   говорят, как подписаться и как отписаться; тип-параметр — тип аргумента.
2. Дальше — обычная Rx-цепочка (`Where`, `Take`, `Subscribe`).
3. `sub.Dispose()` — снимет наш handler с чужого event (вызовется `remove`).
4. `OnHeal?.Invoke(15f)` — вызывает не UnitReact, а исходный код; EventBinding
   только слушает.

С `CompositeDisposable`:

```csharp
EventBinding.FromEvent<float>(
        h => control.OnValueChanged += h,
        h => control.OnValueChanged -= h)
    .Subscribe(OnValueChanged)
    .AddTo(_subscriptions);
```

**Разбор:** тот же мост, но подписка живёт в bag класса — `using` не нужен;
очистка централизована.

## Альтернатива для Observer: SubscribeExternal

Если подписка нужна внутри `SyncObserverContext` (чтобы очищалась через
`UnsubscribeAll()`), используйте его `SubscribeExternal` — см. [02-Observers.md](02-Observers.md).
`EventBinding` — когда ObserverContext не задействован.

## Шпаргалка отписки (все способы)

```csharp
// 1) using
using var d = source.Subscribe(...);

// 2) Dispose
var d = source.Subscribe(...);
d.Dispose();

// 3) сумка
source.Subscribe(...).AddTo(_bag);
_bag.Dispose();

// 4) Observer-контекст
SubscribeAll();
UnsubscribeAll();     // включая external-подписки

// 5) нуклеотдача брокера
MessageBroker.ClearAll<T>();

// 6) владелец состояния
prop.Dispose();
trigger.Clear();
```

## Правила

1. У каждой подписки есть владелец отписки: `using`, `bag` или `UnsubscribeAll` — «плавающих» подписок не оставлять.
2. Операторы — на `ISubscribable<T>`-источниках (Property, Trigger, Broker, HubRx, EventBinding); Subject/Observer — без Rx.
3. `DistinctUntilChanged(key)` — по умолчанию для UI-подписок.
4. Тяжёлую обработку — в `SubscribeAsync` с токеном, а не в sync-обработчике.
