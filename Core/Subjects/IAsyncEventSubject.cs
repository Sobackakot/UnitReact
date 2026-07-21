using Cysharp.Threading.Tasks;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Асинхронный Subject: доставка через UniTask.</summary>
    public interface IAsyncEventSubject : IEventSubjectCore, IActionSignatureRegistry
    {
        /// <summary>Вызывает все async-обработчики для <typeparamref name="TContainer"/>.</summary>
        /// <param name="container">Экземпляр события.</param>
        UniTask InvokeActionAsync<TContainer>(TContainer container) where TContainer : class;
    }
}
