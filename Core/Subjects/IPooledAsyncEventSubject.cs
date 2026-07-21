using Cysharp.Threading.Tasks;
using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Асинхронный Subject с пулом событий (<see cref="IPoolableEvent"/>).</summary>
    public interface IPooledAsyncEventSubject : IAsyncEventSubject
    {
        /// <summary>Пул → fill → async-вызов → возврат в пул.</summary>
        /// <param name="fill">Заполнение полей события перед вызовом.</param>
        UniTask InvokePooledActionAsync<TContainer>(Action<TContainer> fill)
            where TContainer : class, IPoolableEvent, new();
    }
}
