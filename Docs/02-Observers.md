# 02 · Observer — подписчик событий (SyncObserverContext / AsyncObserverContext)

Родительский документ: [README.md](README.md)

**ObserverContext** — сторона-слушатель пары Subject/Observer. Один наследник
`SyncObserverContext` (или `AsyncObserverContext`) может слушать сколько угодно
типов событий; подписки собираются через `Register*` и включаются `SubscribeAll()`.

Подписки хранятся слабыми ссылками (`WeakObserverLink`) — субъект не держит
наблюдателя жёстко, но явный `UnsubscribeAll()` остаётся стандартной практикой.

> В примерах ниже `My*`-имена — выдуманы ради примера; API UnitReact — реальный.
> После каждого примера — разбор по строкам.

---

## Базовый цикл (sync, локальный Subject)

```csharp
using Lucky38.UnitReact.Core;
using Zenject;

// Шаблон: конструктор принимает контракт subject'а → Register* в Initialize →
// SubscribeAll() → UnsubscribeAll() в Dispose (Zenject IInitializable/IDisposable).
internal sealed class MyObserver : SyncObserverContext, IInitializable, IDisposable
{
    private readonly IMyView _view;   // пример: наблюдатель что-то делает с вью

    // ВАЖНО: base(subject, subject) — первый аргумент «откуда подписываться»,
    // второй «откуда приходят события». На практике передают один и тот же subject.
    public MyObserver(IMyEvents subject, IMyView view)
        : base(subject, subject)
    {
        _view = view;
    }

    public void Initialize()
    {
        Register<MyEventA>(_view.OnEventA);   // метод-группа
        Register<MyEventB>(_view.OnEventB);   // наблюдатель может слушать много типов
        SubscribeAll();                       // включить подписки
    }

    public void Dispose()
    {
        UnsubscribeAll();                     // отписаться от всего
    }
}
```

**Разбор:**

1. `: SyncObserverContext, IInitializable, IDisposable` — наблюдатель — обычный
   DI-сервис: Zenject вызовет `Initialize()` после сборки и `Dispose()` при смерти.
2. `base(subject, subject)` — у базового класса два параметра: «источник
   подписки» и «источник событий»; на практике это один и тот же subject,
   переданный через контракт `IMyEvents`.
3. `Register<MyEventA>(_view.OnEventA)` — регистрация **до** включения подписок;
   метод-группа — без замыканий и аллокации лямбды.
4. Два `Register*` подряд — один наблюдатель слушает сколько угодно типов событий.
5. `SubscribeAll()` — включает все накопленные регистрации одной операцией.
6. `Dispose() → UnsubscribeAll()` — снимает всё, включая external-подписки;
   обязательный шаг (правило ревью проекта).

Вариант подписки лямбдой (фильтрация — вручную, у Observer нет Rx-операторов):

```csharp
public void Initialize()
{
    Register<MyEvent>(e =>              // лямбда
    {
        if (e.Value <= 0) return;       // фильтр вручную
        Handle(e);
    });
    SubscribeAll();
}
```

**Разбор:** лямбда — быстрый вариант «в одну строку», но создаёт делегат/замыкание;
фильтр пишется в теле, потому что Rx-операторы (`Where`) на Observer не работают.

## Подписка через реестр субъектов

Когда субъектов много (по одному на контейнер), наблюдатель получает нужный
из реестра — конструктор строится цепочкой:

```csharp
internal sealed class MyViewObserver : SyncObserverContext, IInitializable
{
    public MyViewObserver(
        MyConfig config,
        IMySubjectRegistry registry,
        /* зависимости вью */)
        : this(registry.GetOrCreateSubject(config.ContainerId), /* … */) { }

    private MyViewObserver(IMyEvents subject, /* … */)
        : base(subject, subject)   // тот же паттерн base(subject, subject)
    { /* … */ }

    public void Initialize()
    {
        Register<MyEventA>(OnEventA);
        Register<MyEventB>(OnEventB);
        SubscribeAll();
    }
}
```

**Разбор:**

1. Публичный конструктор принимает конфиг и реестр и сразу строит цепочку
   `: this(…)` на приватный конструктор — типичный Zenject-приём.
2. `GetOrCreateSubject(config.ContainerId)` — реестр гарантирует «1 контейнер =
   1 субъект»: все наблюдатели одного владельца сидят на одном субъекте.
3. Приватный конструктор передаёт готовый субъект в `base(subject, subject)`.
4. Обработчики — методы класса (`OnEventA`), включение — `SubscribeAll()` в `Initialize`.
5. Издатель и слушатель встречаются только на контракте — биндинг «контракт →
   реализация» делает DI/реестр.

## Глобальный вариант: Observer БЕЗ subject'а (на FastEventHub)

Если в конструктор не передать subject, наблюдатель подключается к **глобальному
роутеру** (`GlobalEventRouter`) и слушает шину `FastEventHub`:

```csharp
internal sealed class MyGlobalObserver : SyncObserverContext   // base() не вызываем — глобальный роутер
{
    public void Bind()
    {
        Register<MyEvent>(e => Handle(e));
        SubscribeAll();          // → HubSyncCache
    }

    public void Unbind() => UnsubscribeAll();
}

// публикация из любого места:
FastEventHubSync.Publish(new MyEvent { Value = 25 });
```

**Разбор:**

1. Конструктор не вызывает `base(subject, subject)` — контекст по умолчанию
   подключается к глобальному роутеру (`GlobalEventRouter`).
2. `SubscribeAll()` направляет подписки в кеш глобальной шины (`HubSyncCache`),
   а не в локальный субъект.
3. Публикация — статическая `FastEventHubSync.Publish`: ни DI, ни ссылок на
   издателя не нужно.
4. Режим удобен для «фоновых» слушателей; для изолированных каналов — локальный subject.

## Асинхронный наблюдатель

```csharp
internal sealed class MyAsyncObserver : AsyncObserverContext, IInitializable, IDisposable
{
    public MyAsyncObserver(IAsyncEventSubject subject) : base(subject, subject) { }

    public void Initialize()
    {
        // лямбда-вариант:
        RegisterAsync<MyEvent>(async (e, ct) =>
        {
            await UniTask.Delay(100, cancellationToken: ct);
            Handle(e);
        });

        // вариант методом-группой:
        // RegisterAsync<MyEvent>(OnMyEvent);
        // private async UniTask OnMyEvent(MyEvent e, CancellationToken ct) { … }

        SubscribeAll();
    }

    public void Dispose() => UnsubscribeAll();
}

// вызов на асинхронном subject (await дождётся всех обработчиков):
await subject.InvokeActionAsync(new MyEvent { Value = 2 });

// если subject — PooledAsyncEventSubject (событие — class : IPoolableEvent):
// await pooledSubject.InvokePooledActionAsync<MyPooledEvent>(e => e.Value = 2);
```

**Разбор:**

1. База — `AsyncObserverContext`: жизненный цикл тот же (`RegisterAsync` →
   `SubscribeAll` → `UnsubscribeAll`), но обработчики возвращают `UniTask`.
2. Лямбда принимает `(событие, CancellationToken)`: токен отменяет «хвост»
   обработки при отписке/уничтожении наблюдателя.
3. Метод-группа — метод с сигнатурой `UniTask OnMyEvent(MyEvent, CancellationToken)`.
4. `await subject.InvokeActionAsync(…)` — публикация завершается после всех
   async-обработчиков.
5. Последняя закомментированная строка — вызов на `PooledAsyncEventSubject`:
   контейнер берётся из пула, `setup` заполняет, после рассылки возвращается в пул.

## Подписка на чужой C# event (без Subject вообще)

`SubscribeExternal` — мост к обычным C#-событиям; снимается тем же `UnsubscribeAll()`:

```csharp
public void Initialize()
{
    SubscribeExternal<Action<float>>(
        add:    h => control.OnValueChanged += h,    // как подписаться
        remove: h => control.OnValueChanged -= h,    // как отписаться
        handler: OnValueChanged);                    // наш обработчик
    SubscribeAll();
}

private void OnValueChanged(float value) { /* … */ }
```

**Разбор:**

1. Первый аргумент — тип делегата чужого события (`Action<float>`).
2. `add` / `remove` — акцессоры: как подписаться и как отписаться на чужом объекте.
3. `handler` — наш метод; вызовется при каждом срабатывании чужого события.
4. Подписка включается `SubscribeAll()` и снимается `UnsubscribeAll()` — как и
   все остальные: одна точка очистки.
5. Так подключаются Unity-события и API сторонних библиотек без обёрток.

## Наблюдатель без наследования (композиция контекста)

Наследоваться не обязательно — контекст можно держать полем (удобно, когда класс
уже имеет базу или это `MonoBehaviour`-зависимая логика):

```csharp
public sealed class MyPresenter : IDisposable
{
    private readonly SyncObserverContext _context;   // композиция вместо наследования

    public MyPresenter(ISyncEventSubject subject)
    {
        _context = new MyContextAdapter(subject);
    }

    public void Bind()
    {
        _context.Register<MyEvent>(OnMyEvent);
        _context.SubscribeAll();
    }

    public void Dispose() => _context.UnsubscribeAll();

    private void OnMyEvent(MyEvent e) { /* … */ }

    // Минимальный адаптер: единственная задача — передать subject в base(...)
    private sealed class MyContextAdapter : SyncObserverContext
    {
        public MyContextAdapter(ISyncEventSubject subject) : base(subject, subject) { }
    }
}
```

**Разбор:**

1. `MyPresenter` не наследует `SyncObserverContext` (например, у него уже есть
   другая база) — контекст держится приватным полем.
2. `MyContextAdapter` — минимальный наследник: единственная задача — пробросить
   subject в `base(subject, subject)`.
3. Наружу — тот же контракт жизненного цикла: `Bind()` / `Dispose()`, как у наследников.
4. Выбор «наследование vs композиция» зависит от базы класса; механика подписок
   одинаковая.

В проекте преобладает вариант «наследование + `IInitializable`/`IDisposable`» —
берите его за основу.

---

## Шпаргалка API ObserverContext

| Метод | Что делает |
|---|---|
| `Register<T>(Action<T> handler)` | зарегистрировать sync-обработчик события `T` (struct/class) |
| `RegisterAsync<T>(Func<T, CancellationToken, UniTask>)` | асинхронный обработчик |
| `SubscribeAll()` | включить все зарегистрированные подписки (+ external) |
| `UnsubscribeAll()` | отключить всё |
| `SubscribeExternal<TDelegate>(add, remove, handler)` | подписка на чужой C#-event |

## Правила

1. `Register*` до `SubscribeAll()`; после `UnsubscribeAll()` повторная подписка — снова `Register*` + `SubscribeAll()`.
2. Фильтрация/преобразование — внутри обработчика (Rx-операторов у Subject/Observer нет).
3. Один наблюдатель может слушать много типов и несколько источников (по одному контексту на источник).
4. В Dispose-пути всегда `UnsubscribeAll()` — правило проекта (checklist ревью).
