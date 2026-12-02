# 04 · FastEventHub — глобальная шина событий

Родительский документ: [README.md](README.md)

**FastEventHub** — статическая глобальная шина «публикуй из любого места —
слушай из любого места», без DI-проводки. Рабочие классы: `FastEventHubSync`
(синхронная публикация), `FastEventHubAsync` (асинхронная), `FastEventHubRx`
(Rx-подписка). Отдельный класс `FastEventHub` вручную не используется — он
хранит реестр сигнатур.

Данные: любой `struct`/`class` **без пула**; pooled-режим (опционально) —
только `class : IPoolableEvent, new()`.

⚠️ **Один тип события = одна сигнатура.** `Publish` (sync) и `PublishAsync` (async)
на один и тот же `T` — конфликт; выберите режим на старте.

> В примерах ниже `My*`-имена — выдуманы ради примера; API UnitReact — реальный.
> После каждого примера — разбор по строкам.

---

## Sync: публикация и Rx-подписка

```csharp
// Событие-struct (без пула)
public struct MyEvent { public int Value; }

// Pooled-событие (class)
public sealed class MyPooledEvent : IPoolableEvent
{
    public int Value;
    public void Release() => Value = 0;   // сброс обязателен
}

// (опционально) Gate на тип — один раз
FastEventHubSync.ConfigureGate<MyEvent>(0.1f, skipIfRunning: true);

// Подписка — через FastEventHubRx, с операторами
using var sub = FastEventHubRx.Receive<MyEvent>()
    .Where(e => e.Value > 0)
    .Subscribe(e => Handle(e.Value));     // лямбда
// или методом-группой: .Subscribe(OnEvent)

// Вызов без пула (struct/class)
FastEventHubSync.Publish(new MyEvent { Value = 25 });

// Вызов pooled (class : IPoolableEvent)
FastEventHubSync.Publish<MyPooledEvent>(e => e.Value = 25);
FastEventHubSync.Publish<MyPooledEvent>();          // без setup

// Отписка
sub.Dispose();
```

**Разбор:**

1. `MyEvent` (struct) и `MyPooledEvent` (class : `IPoolableEvent`) — два типа
   контейнеров: struct — zero-alloc без пула; class — переиспользуемый из пула
   (подробно — [06](06-EventPool.md)).
2. `ConfigureGate<MyEvent>(…)` — глобальный анти-спам на тип; вызывается один
   раз (обычно при старте), а не на каждую публикацию.
3. `FastEventHubRx.Receive<MyEvent>()` — Rx-подписка: возвращает
   `ISubscribable<T>`, дальше — обычные операторы (`Where`…).
4. `FastEventHubSync.Publish(new MyEvent { … })` — синхронная рассылка всем
   текущим подписчикам этого типа, из любого места кода, без DI.
5. `Publish<MyPooledEvent>(setup)` — pooled-вариант: контейнер из пула →
   `setup` → рассылка → возврат в пул. Перегрузка без `setup` — «пустое» событие.
6. `sub.Dispose()` — подписку на глобальную шину нужно снимать явно (шина
   живёт вечно, сама ничего не почистит).

## Async: PublishAsync

**Вариант A — прямая подписка (одна строка):**

```csharp
using var sub = FastEventHubAsync.Subscribe<MyEvent>(async (e, ct) =>
{
    await UniTask.Delay(50, cancellationToken: ct);
    Handle(e.Value);
});

FastEventHubAsync.ConfigureGate<MyEvent>(0.1f, skipIfRunning: true);

await FastEventHubAsync.PublishAsync(new MyEvent { Value = 25 });
await FastEventHubAsync.PublishAsync<MyPooledEvent>(e => e.Value = 25);
```

**Вариант B — через `AsyncObserverContext` (DI/жизненный цикл):**
см. «Глобальный вариант» в [02-Observers.md](02-Observers.md) — наблюдатель
с дефолтным конструктором подписывается в глобальный кеш (`HubAsyncCache`).

Rx-цепочка тоже умеет async:

```csharp
using var sub = FastEventHubRx.Receive<MyEvent>()
    .Where(e => e.Value > 0)
    .SubscribeAsync(async (e, ct) => await HandleAsync(e.Value, ct), ct)
    .AddTo(_bag);
```

**Разбор (async):**

1. `FastEventHubAsync.Subscribe<MyEvent>(async (e, ct) => …)` — прямая
   async-подписка одной строкой; `ct` отменяет «хвост» обработки.
2. `ConfigureGate` — у async-шины собственный гейт-менеджер.
3. `await PublishAsync(...)` — рассылка завершается после завершения всех
   async-обработчиков; pooled-перегрузка `PublishAsync<T>(setup)` — как в sync.
4. Вариант B — когда подписку нужно встроить в DI-жизненный цикл наблюдателя.
5. Rx-вариант: тот же `Receive`, но обработка через `SubscribeAsync` — удобно,
   когда в цепочке уже есть операторы; `.AddTo(_bag)` — отписка.

## Регистрация сигнатуры (редко нужно вручная)

```csharp
FastEventHub.RegisterSignature(typeof(MyEvent), typeof(Action<MyEvent>));
// или
FastEventHub.RegisterSignature(typeof(MyEvent), typeof(Func<MyEvent, CancellationToken, UniTask>));
```

**Разбор:**

1. Сигнатура — «какой делегат слушает этот тип события»: sync (`Action<T>`)
   или async (`Func<T, CancellationToken, UniTask>`).
2. Обычно регистрируется автоматически первым `Register`/`Receive`.
3. Вручную — когда нужно зафиксировать режим заранее: тогда конфликт
   «Publish + PublishAsync на один тип» поймается сразу, а не в рантайме.

---

## Шаблон из проекта: инпут Presentation → команда Application

**Публикация жеста из UI-слоя** (преимущественно `struct`-события):

```csharp
// Presentation: жест мыши → шина
FastEventHubSync.Publish(new MyGestureEvent { /* … */ });
```

Слушатель — диспетчер, превращающий жест в команду:

```csharp
// Application: слушаем шину и шлём команду
using var sub = FastEventHubRx.Receive<MyGestureEvent>()
    .Subscribe(OnGesture)           // метод-группа
    .AddTo(_subscriptions);         // CompositeDisposable
```

**Разбор шаблона:**

1. UI-слой знает только «жест случился» и публикует struct-событие — он не
   знает, кто и как его обработает.
2. Диспетчер (Application) подписан на шину и переводит жест в команду —
   логика маршрута живёт в одном месте.
3. Presentation не ссылается на Application — изоляция слоёв достигается
   именно шиной (везде только `My*`-событие и статический Hub).
4. Подписка диспетчера — через `AddTo(_subscriptions)`, снимается в его `Dispose`.

## Когда брать Hub, а не Subject

| Ситуация | Выбор |
|---|---|
| Публикатор и слушатель в разных слоях, DI-проводки нет и не хочется | **Hub** |
| Один владелец-контейнер и конкретные слушатели | **Subject** (изоляция по инстансу) |
| Событие очень частое + нужен Rx-фильтр | **Hub** (`FastEventHubRx`) |
| Нужна обработка с `await` | `FastEventHubAsync` или Rx `SubscribeAsync` |

## Шпаргалка API

| Метод | Где | Назначение |
|---|---|---|
| `Publish(evt)` | `FastEventHubSync` | синхронная рассылка (struct/class) |
| `Publish<T>(setup)` | `FastEventHubSync` | pooled-публикация (T : `IPoolableEvent`) |
| `PublishAsync(evt)` / `PublishAsync<T>(setup)` | `FastEventHubAsync` | асинхронная рассылка |
| `Receive<T>()` | `FastEventHubRx` | Rx-подписка (Where/Select/…) |
| `Subscribe<T>(handler)` | `FastEventHubAsync` | прямая async-подписка |
| `ConfigureGate<T>(sec, skipIfRunning)` | Sync/Async | анти-спам на тип |
| `RegisterSignature(evtType, sigType)` | `FastEventHub` | явная регистрация сигнатуры |

## Правила

1. Sync- и async-режим на один тип события не смешивать.
2. Pooled-контейнер после публикации уходит в пул — не кэшировать ссылку.
3. Подписки обязательно отписывать (`Dispose`/`AddTo`) — глобальная шина живёт вечно.
4. Gate настраивать один раз на тип (в статическом инициализаторе или при старте сцены).
