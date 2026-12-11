using System;
using System.Collections.Generic;
namespace Lucky38.UnitReact.Core
{ 
    /// <summary>База Subject (weak-подписки). Используйте Sync/AsyncEventSubject.</summary>
    internal abstract class EventSubjectBase : IEventSubjectCore
    {
        private readonly Dictionary<Type, List<WeakObserverLink>> observers = new();

        /// <summary>Подписывает наблюдателя на тип события.</summary>
        public virtual void Subscribe(Type eventType, IObserver observer)
        {
            TryAddObserver(eventType, observer);
        }

        public bool TryAddObserver(Type eventType, IObserver observer)
        {
            if (!observers.TryGetValue(eventType, out var list))
                observers[eventType] = list = new List<WeakObserverLink>();

            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (list[i].IsDead)
                    list.RemoveAt(i);
                else if (list[i].TryGetTarget(out var o) && ReferenceEquals(o, observer))
                    return false;
            }

            list.Add(new WeakObserverLink(observer));
            return true;
        }

        /// <summary>Отписывает наблюдателя от типа события.</summary>
        public virtual void Unsubscribe(Type eventType, IObserver observer)
        {
            if (!observers.TryGetValue(eventType, out var list)) return;
            list.RemoveAll(l => l.IsDead || (l.TryGetTarget(out var o) && ReferenceEquals(o, observer)));
            if (list.Count == 0) observers.Remove(eventType);
        }

        public List<SyncObserverContext> SnapshotSyncObserver(Type t)
        {
            var result = ListPool<SyncObserverContext>.Rent();
            if (!observers.TryGetValue(t, out var list)) return result;
             
            for (int i = 0; i < list.Count;)
            {
                if (!list[i].TryGetTarget(out var o))
                {
                    list.RemoveAt(i);
                    continue;
                }

                if (o is SyncObserverContext syncObserver)
                    result.Add(syncObserver);

                i++;
            }

            if (list.Count == 0) observers.Remove(t);
            return result;
        }

        public List<AsyncObserverContext> SnapshotAsyncObserver(Type t)
        {
            var result = ListPool<AsyncObserverContext>.Rent();
            if (!observers.TryGetValue(t, out var list)) return result;

            for (int i = 0; i < list.Count;)
            {
                if (!list[i].TryGetTarget(out var o))
                {
                    list.RemoveAt(i);
                    continue;
                }

                if (o is AsyncObserverContext asyncObserver)
                    result.Add(asyncObserver);

                i++;
            }

            if (list.Count == 0) observers.Remove(t);
            return result;
        }
    }
}
