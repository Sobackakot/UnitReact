# 06 · EventPool — пул событий (IPoolableEvent)

Родительский документ: [README.md](README.md)

**EventPool** — пул для **class**-событий, реализующих `IPoolableEvent`.
Нужен там, где события создаются сотни раз в секунду: вместо аллокации —
переиспользование контейнера. `struct`-события в пуле не нуждаются —
они и так zero-alloc (`InvokeAction(in T)`, `Publish(new T())` — копирование по значению).

Контракт:

```csharp
public interface IPoolableEvent
{
    void Release();   // сброс ВСЕХ полей — обязателен
}
```

> В примерах ниже `My*`-имена — выдуманы ради примера; API UnitReact — реальный.
> После каждого примера — разбор по строкам.

---

## Жизненный цикл pooled-события

```mermaid
flowchart LR
    GET["EventPool&lt;T&gt;.Get()"] --> INIT["Init(...) — заполнить поля"]
    INIT --> USE["работа с событием"]
    USE --> REL["Release() — обнулить все поля"]
    REL --> POOL["возврат в пул"]
    POOL --> GET
```

## API

| Метод | Назначение |
|---|---|
| `EventPool<T>.Get()` | взять контейнер из пула (или создать) |
| `EventPool<T>.Release(T item)` | вернуть в пул (обычно вызывает `Release()` контейнера) |
| `item.Release()` | собственно сброс полей контейнера |
| `ListPool<T>` | пул списков (для временных коллекций) |

## Шаблон: переиспользуемый контейнер (Init вместо конструктора)

```csharp
// Пример: объект под пул. Для демонстрации оставлены только используемые поля.
public sealed class MyEvent : IPoolableEvent
{
    private object _target;     // то, с чем работает обработчик
    private int _value;
    private bool _processed;

    // Init вместо конструктора: объект переиспользуется из пула
    public MyEvent Init(object target, int value)
    {
        _target = target;
        _value = value;
        _processed = false;     // Init тоже сбрасывает состояние!
        return this;
    }

    // … полезная работа с _target / _value …

    public void ReturnToPool() => EventPool<MyEvent>.Release(this);

    public void Release()
    {
        _target = null;         // обнулить ссылки и ВСЕ поля
        _value = 0;
        _processed = false;
    }
}
```

**Разбор:**

1. `: IPoolableEvent` — «пропуск в пул»; без этого интерфейса `EventPool<T>`
   тип не примет.
2. `Init(...)` вместо конструктора: объект из пула уже создан — состояние
   задаётся повторным наполнением полей. **Init обязан сбрасывать всё**, включая
   флаги (`_processed = false`) — иначе объект вернётся с прошлым состоянием.
3. Строка «полезная работа» — место, где контейнер заполняется/обрабатывается;
   к пулу она отношения не имеет, поэтому в примере опущена.
4. `ReturnToPool() => EventPool<MyEvent>.Release(this)` — возвращает объект в
   пул; тот вызывает наш `Release()`.
5. `Release()` — обнуляет **ссылки и значения**: следующий потребитель получит
   «чистый» объект. Забытое поле = утечка данных между событиями.

Использование:

```csharp
var evt = EventPool<MyEvent>.Get().Init(target, 42);
// … обработка evt …
evt.ReturnToPool();
```

**Разбор:**

1. `Get()` — при первом вызове создаст объект, дальше берёт из пула: в
   установившемся режиме — 0 аллокаций.
2. `Init(target, 42)` — наполнение и возврат `this` (удобно цепочкой).
3. После `ReturnToPool()` ссылку `evt` нельзя использовать — она принадлежит пулу.

## Шаблон: простой pooled-контейнер (публичные поля)

Минимальный вариант — публичные поля и полный `Release()`:

```csharp
public sealed class MyPooledEvent : IPoolableEvent
{
    public int Value;

    public void Release() => Value = 0;
}
```

**Разбор:**

1. Публичные поля — норма для маленьких событий: их заполняет setup-лямбда
   публикатора, читают обработчики.
2. `Release()` — однострочный сброс; главное — не забыть ни одно поле.

Если у события есть идентификаторы или ссылки — они тоже сбрасываются в
`Release()`: пул вернёт «грязный» контейнер, если хоть одно поле забыто.

## Субъекты и Hub с пулом

```csharp
// Локальный pooled-субъект (sync)
var subject = new PooledSyncEventSubject();
subject.InvokePooledAction<MyPooledEvent>(e => e.Value = 42);

// Локальный pooled-субъект (async)
var asyncSubject = new PooledAsyncEventSubject();
await asyncSubject.InvokePooledActionAsync<MyPooledEvent>(e => e.Value = 42);

// Глобальный Hub, pooled-режим
FastEventHubSync.Publish<MyPooledEvent>(e => e.Value = 42);
await FastEventHubAsync.PublishAsync<MyPooledEvent>(e => e.Value = 42);
```

**Разбор:**

1. Четыре способа «пул + вызов»: локальный sync-субъект, локальный async-субъект,
   глобальный sync-Hub, глобальный async-Hub — механика пула во всех одна.
2. Везде: контейнер из пула → setup-лямбда заполняет поля → рассылка → возврат
   в пул; async-варианты дополнительно возвращают `UniTask` (можно дождаться).
3. Кто вызовет — тот и не должен хранить ссылку после вызова.

## Правила

1. `IPoolableEvent` — только для `class`; `struct` события пулом не оборачивают.
2. `Release()` обязан сбрасывать **все** поля (иначе пул вернёт «грязный» контейнер).
3. После публикации/`ReturnToPool` **не кэшировать ссылку** на контейнер.
4. `Init(...)` должен полностью переустанавливать состояние (включая флаги вроде `_processed`).
5. Пулы — через `EventPool<T>`/`ListPool`; одноразовые `Stack<T>`-пулы не писать.
