# 01 · Subject — локальный диспетчер событий

Родительский документ: [README.md](README.md)

**Subject** — локальный канал событий «один издатель → конкретные слушатели».
Инстанс subject'а принадлежит владельцу (обычно создаётся DI или реестром),
наблюдатели подписываются через `ObserverContext` (см. [02-Observers.md](02-Observers.md)).
Rx-операторов у Subject нет — только прямая регистрация обработчиков.

Контейнером события может быть **любой `struct` или `class`**. Pooled-методы —
только `class : IPoolableEvent, new()`. Replay отсутствует.

> В примерах ниже `My*`-имена и поля-заглушки — выдуманы ради примера;
> API UnitReact — реальный. После каждого примера — разбор по строкам.

---

## Четыре класса Subject

| Класс | Режим | Метод вызова | Пул |
|---|---|---|---|
| `SyncEventSubject` | синхронный | `InvokeAction<T>(in T)` — **zero-alloc**, идеально для `struct` | нет |
| `PooledSyncEventSubject` | синхронный | `InvokePooledAction<T>(Action<T> setup)` | да, T : `IPoolableEvent` |
| `AsyncEventSubject` | асинхронный | `InvokeActionAsync<T>(T)` → `UniTask` | нет |
| `PooledAsyncEventSubject` | асинхронный | `InvokePooledActionAsync<T>(Action<T> setup)` | да |

Контракты (для DI и слабой связности): `ISyncEventSubject`, `IPooledSyncEventSubject`,
`IAsyncEventSubject`, `IPooledAsyncEventSubject`; базовые — `IEventSubjectCore`
(`Subscribe(Type, IObserver)` / `Unsubscribe(Type, IObserver)`) и `IActionSignatureRegistry`.

---

## Способ 1: свой класс-наследник subject'а

Класс-наследник + контракт — удобный шаблон: наружу торчит только контракт,
конкретный класс может быть `internal`.

```csharp
// Событие — struct (zero-alloc, без пула)
public readonly struct MyEvent
{
    public int TargetId;   // кому адресовано (нужно реестру субъектов)
    public int Value;      // полезная нагрузка
}

// Субъект на конкретный контейнер: 1 субъект = 1 владелец (изоляция).
// Если субъекту нужны свои данные — наследник их добавит;
// в примере они не используются, поэтому не включены.
internal sealed class MySubject : SyncEventSubject, IMyEvents { }
```

Издатель события работает **только через контракт** и не знает конкретного класса:

```csharp
internal sealed class MyPublisher
{
    private readonly IMySubjectRegistry _subjects;   // реестр субъектов (из DI)

    public void Publish(MyEvent e)
    {
        // реестр выдаёт субъект по id (создаёт при первом обращении)
        IMyEvents subject = _subjects.GetOrCreateSubject(e.TargetId);

        subject.InvokeAction(in e);   // публикация: struct по ссылке, без копий
    }
}
```

**Разбор примера «наследник + контракт»:**

1. `public readonly struct MyEvent` — событие-контейнер как `readonly struct`:
   передаётся по значению, аллокаций нет. Поля-заглушки: `TargetId` — адресат
   (его читает реестр), `Value` — полезная нагрузка (её читают обработчики).
2. `: SyncEventSubject, IMyEvents` — вся механика (подписки, вызов, Gate) уже
   внутри базового класса; от себя добавляем только контракт `IMyEvents`.
3. `internal sealed` — реализация не видна вне сборки и не предназначена для
   наследования; наружу торчит только контракт.
4. Пустое тело — переопределять ничего не нужно.

**Разбор примера «издатель через реестр»:**

1. `_subjects` — реестр субъектов, приходит через DI; хранит соответствие
   «владелец (id) → субъект».
2. `GetOrCreateSubject(e.TargetId)` — ленивое создание: субъект появится при
   первом обращении к владельцу. Гарантия «1 владелец = 1 субъект» живёт в реестре.
3. `subject.InvokeAction(in e)` — публикация: `in` передаёт struct по ссылке
   (0 копий, 0 аллокаций); все зарегистрированные обработчики вызываются сразу
   и синхронно.
4. Тип переменной — контракт `IMyEvents`, а не `MySubject`: издатель не знает
   реализацию (слабая связность).

## Способ 2: subject БЕЗ наследования (композиция + контракт)

`SyncEventSubject` — обычный класс: его можно просто держать полем и наружу
отдавать контракт. Наследование не обязательно:

```csharp
public sealed class MyService
{
    // Субъект — приватное поле; наружу торчит только контракт
    private readonly SyncEventSubject _events = new SyncEventSubject();

    public ISyncEventSubject Events => _events;   // интегратор видит только контракт

    public void DoWork()
    {
        _events.InvokeAction(new MyEvent { Value = 1 }); // struct — без аллокаций
    }
}
```

Потребитель подписывается на контракт и не зависит от реализации:

```csharp
// Zenject: контракт → реализация
Container.Bind<ISyncEventSubject>().FromInstance(_myService.Events);

// Слушатель (подробно в 02-Observers.md):
sealed class MyObserver : SyncObserverContext
{
    public MyObserver(ISyncEventSubject events) : base(events, events) { }

    public void Bind()
    {
        Register<MyEvent>(OnMyEvent);   // регистрация обработчика
        SubscribeAll();                 // включить все регистрации
    }

    private void OnMyEvent(MyEvent e) { /* … */ }   // метод-группа
}
```

**Разбор примера «композиция»:**

1. `private readonly SyncEventSubject _events = new()` — субъект как обычное
   поле: жизненный цикл совпадает с владельцем, наследование не требуется.
2. `public ISyncEventSubject Events => _events` — наружу отдаётся контракт,
   а не конкретный класс: потребитель не получает доступ к «служебному» API базы.
3. `InvokeAction(new MyEvent { Value = 1 })` — событие создаётся «на месте»
   (struct копируется по значению — аллокации нет) и немедленно рассылается.
4. `Bind<ISyncEventSubject>().FromInstance(…)` — DI отдаёт контракт; слушатель
   в конструкторе принимает `ISyncEventSubject` и не знает про `MyService`.
5. `MyObserver` — минимальный наблюдатель: контракт в конструкторе, `Register`
   до `SubscribeAll`, обработчик — метод-группа (без замыканий).

## Способ 3: pooled-субъект (частые события-классы)

Если событие — `class` и публикуется очень часто, берите pooled-вариант:

```csharp
sealed class MyPooledEvent : IPoolableEvent
{
    public int Value;

    public void Release() => Value = 0;   // сброс ВСЕХ полей — обязателен
}

var subject = new PooledSyncEventSubject();

// публикация: контейнер берётся из пула, настраивается, рассылается, возвращается в пул
subject.InvokePooledAction<MyPooledEvent>(e => e.Value = 42);
```

**Разбор примера «pooled»:**

1. `MyPooledEvent : IPoolableEvent` — именно этот интерфейс делает класс
   «пуляемым»; `Release()` обязан обнулить **все** поля, иначе пул вернёт
   «грязный» объект следующему потребителю.
2. `InvokePooledAction<T>(setup)` — внутри по шагам: взять контейнер из пула →
   вызвать `setup` (заполнить поля) → разослать слушателям → вернуть в пул.
3. Лямбда-`setup` заполняет поля **до** рассылки — промежуточных аллокаций нет.
4. После публикации контейнер принадлежит пулу: читать поля — сразу,
   хранить ссылку — нельзя (следующий `Invoke` может переиспользовать её).

## Gate — защита от спама

Настраивается один раз на тип события:

```csharp
subject.ConfigureGate<MyEvent>(0.2f, skipIfRunning: true);
// повторные вызовы чаще 0.2 с / во время обработки — отсекаются
```

**Разбор:**

1. `ConfigureGate<T>(…)` — настройка на конкретный тип события; выполняется
   один раз (при создании субъекта), а не на каждую публикацию.
2. `0.2f` — события чаще, чем раз в 0.2 секунды, отбрасываются.
3. `skipIfRunning: true` — пока ещё работает обработчик предыдущего события `T`,
   новые подавляются (защита от «стека» одинаковых событий).
4. Gate — свойство субъекта: отсечённое событие не тратит время ни одного слушателя.

## Асинхронный Subject: полный цикл

Асинхронные события — это **отдельные классы** (`AsyncEventSubject` /
`PooledAsyncEventSubject`), а не режим того же инстанса. Публикация возвращает
`UniTask` и завершается, когда завершатся все async-обработчики — можно
дождаться результата:

```csharp
// 1. Субъект (наследование или композиция — как у sync)
var subject = new AsyncEventSubject();

// 2. Gate (опционально, отдельный метод для async)
subject.ConfigureAsyncGate<MyEvent>(0.2f, skipIfRunning: true);

// 3. Наблюдатель — AsyncObserverContext + RegisterAsync
sealed class MyAsyncObserver : AsyncObserverContext, IDisposable
{
    public MyAsyncObserver(IAsyncEventSubject subject) : base(subject, subject) { }

    public void Bind()
    {
        RegisterAsync<MyEvent>(OnMyEvent);   // async-обработчик
        SubscribeAll();
    }

    // лямбда-вариант: RegisterAsync<MyEvent>(async (e, ct) => { … });
    private async UniTask OnMyEvent(MyEvent e, CancellationToken ct)
    {
        await UniTask.Delay(100, cancellationToken: ct);   // например, запрос данных
        Handle(e);
    }

    public void Dispose() => UnsubscribeAll();
}

// 4. Вызов — await дождётся ВСЕХ обработчиков
await subject.InvokeActionAsync(new MyEvent { Value = 1 });

// 5. Отписка
observer.UnsubscribeAll();
```

Pooled-вариант (событие — `class : IPoolableEvent`):

```csharp
var pooledAsync = new PooledAsyncEventSubject();

await pooledAsync.InvokePooledActionAsync<MyPooledEvent>(e => e.Value = 42);
```

**Разбор примера «async-субъект»:**

1. `new AsyncEventSubject()` — отдельный класс: sync- и async-режим одного типа
   события смешивать нельзя, режим выбирается при создании субъекта.
2. `ConfigureAsyncGate<…>` — async-вариант Gate (у него собственный механизм,
   т.к. обработчики асинхронные).
3. `MyAsyncObserver : AsyncObserverContext` — для async-субъекта нужен
   async-наблюдатель; конструктор тот же: `base(subject, subject)`.
4. `RegisterAsync<MyEvent>(OnMyEvent)` — обработчик возвращает `UniTask` и
   получает `CancellationToken`: токен отменяет «хвост» работы при отписке.
5. Комментарий внутри — тот же обработчик лямбдой, одной строкой.
6. `await subject.InvokeActionAsync(new MyEvent { … })` — публикация асинхронная:
   `await` завершится, когда завершатся все async-обработчики. Издатель может
   дождаться обработки (sync-вариант так не умеет).
7. `Dispose() => UnsubscribeAll()` — отписка наблюдателя (правило проекта).

**Разбор pooled-варианта:** то же, что sync-pooled, но рассылка асинхронная и
`await`-уемая; событие — `class : IPoolableEvent`, после рассылки контейнер
возвращается в пул.

Когда брать async-subject: обработчику нужен `await` (запрос, анимация,
загрузка) или издателю важно дождаться завершения обработки. Если обработка
мгновенная — берите sync (дешевле).

---

## Полный мини-цикл (создать → подписать → вызвать → отписать)

```csharp
// 1. Событие (struct — без пула)
public readonly struct MyEvent { public int Value; }

// 2. Субъект
var subject = new SyncEventSubject();

// 3. Наблюдатель (см. 02-Observers.md)
var observer = new MyObserver(subject);
observer.Bind();                       // Register + SubscribeAll

// 4. Вызов
subject.InvokeAction(new MyEvent { Value = 1 });

// 5. Отписка
observer.UnsubscribeAll();             // все регистрации наблюдателя
```

**Разбор мини-цикла:**

1. Шаги 1–5 — минимальный полный цикл. В реальном коде субъект живёт у владельца,
   наблюдатель приходит из DI, а «вызов» происходит из бизнес-логики.
2. Шаг 3 (`Bind`) — это `Register` + `SubscribeAll`: регистрации можно копить,
   включать одной операцией.
3. Шаг 4 — синхронный вызов: к моменту возврата из `InvokeAction` все
   обработчики уже отработали.
4. Шаг 5 обязателен, если наблюдатель должен перестать получать события;
   повторная подписка — снова `Bind()`.

## Правила

1. Подписка слушателей на subject — **только** через `ObserverContext.Register* + SubscribeAll`;
   Rx-`Subscribe` на subject не существует.
2. `struct`-события → `InvokeAction(in T)` (zero-alloc); pooled `class : IPoolableEvent` → `InvokePooledAction<T>`.
3. Наружу exposing только контракт (`ISyncEventSubject`), не конкретный класс.
4. Новое событие = 1 тип-контейнер = 1 файл; для `class`-событий с пулом — `Release()` сбрасывает все поля
   (см. [06-EventPool.md](06-EventPool.md)).
5. Sync и Async — разные классы субъекта (`SyncEventSubject` ≠ `AsyncEventSubject`);
   один инстанс нельзя «переключить». Async-публикация возвращает `UniTask` и
   завершается после всех обработчиков.
