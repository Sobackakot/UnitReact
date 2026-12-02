# UnityReact — шпаргалка (перемещена)

Актуальная документация — в папке [`Docs/`](Docs/README.md):

| Документ | Содержание |
|---|---|
| [Docs/README.md](Docs/README.md) | Мастер-таблица всех видов событий: когда использовать, +/−, главные классы и методы |
| [Docs/01-Subjects.md](Docs/01-Subjects.md) | Subject: наследование / композиция, публикация struct и pooled, DI через контракты |
| [Docs/02-Observers.md](Docs/02-Observers.md) | ObserverContext: подписка на Subject, глобальный Hub, чужой C#-event; отписка |
| [Docs/03-ReactiveProperty-Trigger.md](Docs/03-ReactiveProperty-Trigger.md) | Состояние и триггеры, шаблоны из проекта |
| [Docs/04-FastEventHub.md](Docs/04-FastEventHub.md) | Глобальная шина: Sync / Async / Rx, pooled, Gate |
| [Docs/05-MessageBroker.md](Docs/05-MessageBroker.md) | Глобальная простая шина |
| [Docs/06-EventPool.md](Docs/06-EventPool.md) | Пул событий: `IPoolableEvent`, `EventPool<T>` — на примере атомарных транзакций |
| [Docs/07-Extensions-Subscriptions.md](Docs/07-Extensions-Subscriptions.md) | Rx-операторы, `AddTo`, `CompositeDisposable`, `EventBinding` |

Название «UnitReact» в коде и namespace (`Lucky38.UnitReact.Core`) сохранено.
Внутренние заметки по компонентам — `Read_Me_Saport/` (txt).
