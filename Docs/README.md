# UnitReact — документация

> Набор готовых шаблонов реактивного программирования для Unity.
> Не фреймворк и не внешняя зависимость — код поставляется вместе с проектом.
> Namespace: `Lucky38.UnitReact.Core` · Сборка: `UnitReact`

Этот файл — **мастер-таблица**: все виды событий, когда что использовать,
плюсы/минусы и главные классы с методами. Подробные примеры (создать →
подписаться → вызвать → отписаться, всеми способами) — в отдельных файлах.

**О соглашении в примерах:** имена с префиксом `My*` (`MyEvent`, `MySubject`,
`MyObserver`, `MyPooledEvent`, `MyService`) и поля-заглушки (`Value`, `TargetId`)
— придуманы ради примера. Всё остальное в коде (`ReactiveProperty`,
`InvokeAction`, `Register`, `SubscribeAll`, `FastEventHubSync.Publish`,
`EventPool<T>`…) — реальный API UnitReact.

---

## Мастер-таблица: все виды событий

| # | Инструмент | Нужен инстанс? | Область | Данные события | Пул | Rx-extensions | Отписка |
|---|---|---|---|---|---|---|---|
| 1 | **Subject / Observer** (`SyncEventSubject` / `AsyncEventSubject`) | **да** | локальный (DI) | `struct` / `class` | опционален (`Pooled*`) | ❌ только `Register`/`SubscribeAll` | `UnsubscribeAll()` |
| 2 | **PooledSubject** (`PooledSyncEventSubject` / `PooledAsyncEventSubject`) | да | локальный (DI) | только `class : IPoolableEvent` | ✅ zero-alloc | ❌ | `UnsubscribeAll()` |
| 3 | **FastEventHub** (`FastEventHubSync` / `Async` / `Rx`) | нет (статический) | **глобальный** | `struct` / `class` (+ pooled `class`) | опционален | ✅ через `FastEventHubRx.Receive` | `Dispose()` подписки |
| 4 | **MessageBroker** | нет (статический) | **глобальный** | любой `struct` / `class` | ❌ | ✅ | `Dispose()` |
| 5 | **ReactiveProperty\<T\>** | да | локальный | состояние `T` (хранится) | ❌ | ✅ | `Dispose()` |
| 6 | **ReactiveTrigger** | да | локальный | нет (`Unit`) | ❌ | ✅ | `Dispose()` / `Clear()` |
| 7 | **EventBinding** | да (обёртка) | адаптер | любой T | ❌ | ✅ | `Dispose()` |

## Когда что использовать (+ / −)

| Инструмент | Использовать когда | Плюсы | Минусы |
|---|---|---|---|
| **Subject / Observer** | Локальный канал «издатель → конкретные слушатели» внутри DI-цепочки: субъект на контейнер, наблюдатели подписываются через конструктор | Явный жизненный цикл; изоляция (1 субъект = 1 владелец); Gate от спама; слабые ссылки на подписки | Нет Rx-операторов; подписка только через `ObserverContext` |
| **FastEventHub** | Глобальные события без прокладки зависимостей: инпут, боевые события, тики | Не нужен DI-провод; высокая производительность; pooled-режим; Rx через `FastEventHubRx` | Глобальное состояние; один тип события = одна сигнатура (sync/async смешивать нельзя) |
| **MessageBroker** | Глобальные «медленные» уведомления: смена состояния игры, сообщения UI | Максимально простая шина на любой тип | Без пула; для high-perf потоков не предназначен |
| **ReactiveProperty** | Значение + уведомления: HP, золото, флаги, `IsActive` | Подписка сразу получает текущее значение; повторный сеттер того же значения не стреляет | Не для «разовых» событий без состояния |
| **ReactiveTrigger** | Сигнал без данных: клик, импульс «перерисовать» | Не хранит значение; Gate от дабл-кликов (`WithGate`) | Нет полезной нагрузки |
| **EventBinding** | Подписка на чужой C# `event` / Unity-событие в Rx-стиле | Мост к любому внешнему API | Зависит от чужого жизненного цикла |

**Общее правило отписки:** `using var sub = …`, `sub.Dispose()`, `sub.AddTo(CompositeDisposable)`,
а для Observer — `SubscribeAll()` / `UnsubscribeAll()`.

## Главные классы и контракты (кратко)

| Тип | Классы / контракты | Ключевые методы |
|---|---|---|
| Subject (sync) | `SyncEventSubject`, контракт `ISyncEventSubject : IEventSubjectCore, IActionSignatureRegistry` | `InvokeAction<T>(in T)`, `ConfigureGate<T>(sec, skipIfRunning)` |
| Subject (async) | `AsyncEventSubject`, контракт `IAsyncEventSubject` | `InvokeActionAsync<T>(T)`, `ConfigureAsyncGate<T>(…)` |
| Pooled subject | `PooledSyncEventSubject` / `PooledAsyncEventSubject`, `IPooledSyncEventSubject` / `IPooledAsyncEventSubject` | `InvokePooledAction<T>(Action<T> setup)`, `InvokePooledActionAsync<T>(…)` — T : `IPoolableEvent, new()` |
| Observer (sync) | `SyncObserverContext : ObserverContextBase` | `Register<T>(Action<T>)`, `SubscribeAll()`, `UnsubscribeAll()`, `SubscribeExternal<...>()` |
| Observer (async) | `AsyncObserverContext : ObserverContextBase` | `RegisterAsync<T>(Func<T, CancellationToken, UniTask>)`, `SubscribeAll()`, `UnsubscribeAll()` |
| Hub | `FastEventHubSync`, `FastEventHubAsync`, `FastEventHubRx`, `FastEventHub` (реестр сигнатур) | `Publish(evt)`, `Publish<T>(setup)`, `PublishAsync(evt)`, `Receive<T>()`, `Subscribe<T>(handler)`, `ConfigureGate<T>(…)`, `RegisterSignature(evtType, sigType)` |
| Broker | `MessageBroker` | `Publish(msg)`, `Receive<T>()`, `ClearAll<T>()` |
| Property | `ReactiveProperty<T>`, контракт `IReadOnlyReactiveProperty<T>` | `Value`, `Subscribe(Action<T>)`, `Dispose()` |
| Trigger | `ReactiveTrigger`, контракт `IReadOnlyReactiveTrigger` | `Invoke()`, `Subscribe(Action)`, `WithGate(sec, skipIfRunning)`, `Clear()` |
| Адаптер | `EventBinding` | `FromEvent<T>(add, remove)` |
| Подписки | `CompositeDisposable`, `Subscription` | `AddTo(bag)` (extension), `Dispose()` |
| Пул | `EventPool<T>`, контракт `IPoolableEvent` | `EventPool<T>.Get()`, `EventPool<T>.Release(item)`, `Release()` — сброс всех полей |
| Операторы | extensions в `ReactiveSyncExtensions` / `ReactiveAsyncExtensions` | `Where`, `Select`, `Skip`, `Take`, `DistinctUntilChanged`, `Gate`, `SubscribeAsync` |

## Карта «кто с кем»

| Подписка | Вызов события |
|---|---|
| `ReactiveProperty.Subscribe` | `prop.Value = x` |
| `ReactiveTrigger.Subscribe` | `trigger.Invoke()` |
| `MessageBroker.Receive<T>().Subscribe` | `MessageBroker.Publish(msg)` |
| `FastEventHubRx.Receive<T>().Subscribe` | `FastEventHubSync.Publish(evt)` |
| `AsyncObserverContext.RegisterAsync` + `SubscribeAll` (глобально) | `FastEventHubAsync.PublishAsync(evt)` |
| `SyncObserverContext.Register` + `SubscribeAll` (локально) | `subject.InvokeAction(evt)` / `InvokePooledAction<T>(setup)` |
| `AsyncObserverContext.RegisterAsync` + `SubscribeAll` (локально) | `subject.InvokeActionAsync(evt)` |
| `EventBinding.FromEvent(...).Subscribe` | исходный `event?.Invoke(...)` |

## Асинхронные события: что поддерживает

| Инструмент | Async-механика | Пример |
|---|---|---|
| Subject | `AsyncEventSubject` / `PooledAsyncEventSubject` + `InvokeActionAsync` / `InvokePooledActionAsync`; подписка — `RegisterAsync` в `AsyncObserverContext` | [01](01-Subjects.md), [02](02-Observers.md) |
| FastEventHub | `FastEventHubAsync.PublishAsync` / `Subscribe<T>(async …)`; Rx-цепочка `.SubscribeAsync(…)` | [04](04-FastEventHub.md) |
| MessageBroker | `Receive<T>().SubscribeAsync(async (msg, ct) => …, token)` | [05](05-MessageBroker.md) |
| ReactiveProperty | `SubscribeAsync(async (val, ct) => …, token)` | [03](03-ReactiveProperty-Trigger.md) |
| ReactiveTrigger | `SubscribeAsync(async (_, ct) => …, token)` | [03](03-ReactiveProperty-Trigger.md) |
| EventBinding | `FromEvent(…).SubscribeAsync(…)` | [07](07-Extensions-Subscriptions.md) |
| Observer (любой источник) | `RegisterAsync<T>(async (e, ct) => …)` + `SubscribeAll()` | [02](02-Observers.md) |

Правила: у Subject sync/async — **разные классы** (один инстанс не «переключается»);
у FastEventHub один тип события = одна сигнатура — `Publish` и `PublishAsync`
на один `T` смешивать нельзя.

## Структура документации

| Файл | Содержание |
|---|---|
| [01-Subjects.md](01-Subjects.md) | Локальные субъекты: создание (наследование и без), публикация struct/pooled, DI через контракты, Gate |
| [02-Observers.md](02-Observers.md) | `SyncObserverContext` / `AsyncObserverContext`: подписка на локальный Subject, на глобальный Hub, на чужой C#-event; отписка |
| [03-ReactiveProperty-Trigger.md](03-ReactiveProperty-Trigger.md) | Состояние и триггеры: шаблоны из проекта (toggle-состояние, статы → HUD) |
| [04-FastEventHub.md](04-FastEventHub.md) | Глобальная шина: sync/async/Rx, pooled и struct, Gate |
| [05-MessageBroker.md](05-MessageBroker.md) | Глобальная простая шина |
| [06-EventPool.md](06-EventPool.md) | Пул событий: `IPoolableEvent`, `EventPool<T>` — на примере атомарных транзакций |
| [07-Extensions-Subscriptions.md](07-Extensions-Subscriptions.md) | Rx-операторы, `AddTo`, `CompositeDisposable`, `EventBinding` |

> Внутренние заметки по компонентам лежат в `Read_Me_Saport/` (txt-справочники) —
> этот комплект Docs их заменяет для практического использования.

## Шаблон выбора за 10 секунд

1. Есть конкретный владелец события и конкретные слушатели (DI) → **Subject/Observer**.
2. Событие «в-any-место» без проводки зависимостей → **FastEventHub** (перфоманс) или **MessageBroker** (просто).
3. Это не событие, а **значение**, которое меняется → **ReactiveProperty**; сигнал без данных → **ReactiveTrigger**.
4. Нужно подписаться на чужой C# `event` → **EventBinding**.
5. Событие публикуется очень часто (каждый кадр/каждый хит) → struct без пула или **pooled `class : IPoolableEvent`**.
