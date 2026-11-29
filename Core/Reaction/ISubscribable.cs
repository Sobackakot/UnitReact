using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Источник, на который можно подписаться (struct/class).</summary>
    public interface ISubscribable<out T>
    {
        /// <summary>Подписка. Dispose — отписка.</summary>
        /// <param name="action">Колбэк при значении / событии.</param>
        IDisposable Subscribe(Action<T> action);
    }
}
