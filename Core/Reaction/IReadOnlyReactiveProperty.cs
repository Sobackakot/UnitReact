using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Только чтение реактивного свойства: Value + подписка, без сеттера.</summary>
    public interface IReadOnlyReactiveProperty<out T> : ISubscribable<T>, IDisposable
    {
        /// <summary>Текущее значение.</summary>
        T Value { get; }
    }
}
