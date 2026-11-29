# SyncEventSubject

**Namespace:** `Lucky38.UnitReact.Core`  
**Интерфейс:** `ISyncEventSubject`

## Зачем

Локальный синхронный диспетчер. Подписка только через `SyncObserverContext`.

Контейнер события — любой `struct`/`class`. `InvokeAction` принимает `in TContainer`.

## Как применить

```csharp
// DI: bind SyncEventSubject / ISyncEventSubject
var subject = new SyncEventSubject();

// вызов
subject.InvokeAction(new MyEvt { ... });
```

Observer:

```csharp
class MyObs : SyncObserverContext, IInitializable
{
    public MyObs(ISyncEventSubject subject) : base(subject, subject) { }

    public void Initialize()
    {
        Register<MyEvt>(OnMyEvt);
        SubscribeAll();
    }

    void OnMyEvt(MyEvt e) { /* ... */ }
}
```

## Отписка

`UnsubscribeAll()` у observer.

## Методы

| Метод | Описание | Файл |
|-------|----------|------|
| `InvokeAction<T>` | Доставить событие sync-наблюдателям | [Methods/InvokeAction.txt](Methods/InvokeAction.txt) |
| `ConfigureGate<T>` | Gate (анти-спам) | [Methods/ConfigureGate.txt](Methods/ConfigureGate.txt) |

Обзор: [Gate.txt](../Gate.txt).  
Для пула вызова — [PooledSyncEventSubject](../PooledSyncEventSubject/PooledSyncEventSubject.txt).
