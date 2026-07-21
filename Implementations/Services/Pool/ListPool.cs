using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Пул <see cref="List{T}"/> без аллокаций на горячем пути.</summary>
    public static class ListPool<T>
    {
        static readonly ConcurrentBag<List<T>> Bag = new();

        /// <summary>Берёт список из пула или создаёт новый.</summary>
        public static List<T> Rent() => Bag.TryTake(out var l) ? l : new List<T>();

        /// <summary>Clear + возврат в пул. Обязательно после Rent.</summary>
        /// <param name="l">Список, полученный через Rent.</param>
        public static void Return(List<T> l) { l.Clear(); Bag.Add(l); }
    }
}
