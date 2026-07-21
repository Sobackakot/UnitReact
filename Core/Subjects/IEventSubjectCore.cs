using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Базовый контракт Subject: подписка / отписка наблюдателей.</summary>
    public interface IEventSubjectCore
    {
        /// <summary>Подписывает наблюдателя на тип события.</summary>
        /// <param name="eventType">Тип события.</param>
        /// <param name="observer">Наблюдатель.</param>
        void Subscribe(Type eventType, IObserver observer);

        /// <summary>Отписывает наблюдателя от типа события.</summary>
        /// <param name="eventType">Тип события.</param>
        /// <param name="observer">Наблюдатель.</param>
        void Unsubscribe(Type eventType, IObserver observer);
    }
}
