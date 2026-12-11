using System;
using System.Threading;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Асинхронный cooldown: пауза и токен отмены на время рассылки.</summary>
    internal interface IAsyncEventGate : IDisposable
    {
        /// <summary>Пытается занять gate и выдаёт токен текущей рассылки. false — вызов отбрасывается.</summary>
        bool TryEnter(out CancellationToken token);

        /// <summary>Освобождает gate после завершения обработчиков.</summary>
        void Exit();
    }
}