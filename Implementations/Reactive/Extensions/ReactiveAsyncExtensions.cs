using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Async-подписка через UniTask.</summary>
    public static class ReactiveAsyncExtensions
    {
        /// <summary>Подписка с async-колбэком. Исключения логируются; отмена игнорируется.</summary>
        /// <param name="asyncAction">Async-обработчик.</param>
        /// <param name="token">Токен отмены (например destroyCancellationToken).</param>
        public static IDisposable SubscribeAsync<T>(
            this ISubscribable<T> source,
            Func<T, CancellationToken, UniTask> asyncAction,
            CancellationToken token = default)
        {
            return source.Subscribe(data =>
            {
                UniTask.Void(async () =>
                {
                    try
                    {
                        await asyncAction(data, token);
                    }
                    catch (OperationCanceledException)
                    {
                    }
                    catch (Exception e)
                    {
                        UnityEngine.Debug.LogException(e);
                    }
                });
            });
        }
    }
}
