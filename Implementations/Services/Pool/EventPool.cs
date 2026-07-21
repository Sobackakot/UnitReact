using System.Collections.Concurrent;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Пул экземпляров <typeparamref name="TContainer"/> (<see cref="IPoolableEvent"/>).</summary>
    public static class EventPool<TContainer> where TContainer : class, IPoolableEvent, new()
    {
        static readonly ConcurrentBag<TContainer> Bag = new();

        /// <summary>Берёт экземпляр из пула или создаёт новый.</summary>
        public static TContainer Get() => Bag.TryTake(out var e) ? e : new TContainer();

        /// <summary>Вызывает <see cref="IPoolableEvent.Release"/> и возвращает в пул.</summary>
        /// <param name="e">Экземпляр события.</param>
        public static void Release(TContainer e) { e.Release(); Bag.Add(e); }
    }
}
