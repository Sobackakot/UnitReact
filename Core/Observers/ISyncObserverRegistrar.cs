using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Регистрация синхронных обработчиков событий.</summary>
    public interface ISyncObserverRegistrar : IObserver
    {
        /// <summary>Регистрирует обработчик для <typeparamref name="TContainer"/>. После всех Register вызовите SubscribeAll.</summary>
        /// <param name="handler">Действие при публикации события.</param>
        void Register<TContainer>(Action<TContainer> handler) where TContainer : class;
    }
}
