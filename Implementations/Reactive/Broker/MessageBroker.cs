using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Глобальный message bus: отдельный канал на каждый тип T.</summary>
    public static class MessageBroker
    {
        private static class Cache<T>
        {
            public static readonly Subject<T> Instance = new Subject<T>();
        }

        /// <summary>Публикует сообщение в канал T.</summary>
        /// <param name="message">Сообщение.</param>
        public static void Publish<T>(T message) => Cache<T>.Instance.Publish(message);

        /// <summary>Возвращает поток сообщений типа T для подписки.</summary>
        public static ISubscribable<T> Receive<T>() => Cache<T>.Instance;

        /// <summary>Очищает подписчиков канала T.</summary>
        public static void ClearAll<T>() => Cache<T>.Instance.Clear();
    }
}
