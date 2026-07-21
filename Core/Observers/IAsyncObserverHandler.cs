using Cysharp.Threading.Tasks;
using System.Threading;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Асинхронная реакция на событие (вызывается Subject'ом).</summary>
    public interface IAsyncObserverHandler : IObserver
    {
        /// <summary>Асинхронно обрабатывает событие <typeparamref name="TContainer"/>.</summary>
        /// <param name="evt">Экземпляр события.</param>
        /// <param name="token">Токен отмены (gate / lifecycle).</param>
        UniTask ReactAsync<TContainer>(TContainer evt, CancellationToken token) where TContainer : class;
    }
}
