namespace Lucky38.UnitReact.Core
{
    /// <summary>Синхронный Subject: мгновенная доставка события наблюдателям.</summary>
    public interface ISyncEventSubject : IEventSubjectCore, IActionSignatureRegistry
    {
        /// <summary>Вызывает все sync-обработчики для <typeparamref name="TContainer"/>.</summary>
        /// <param name="container">Экземпляр события.</param>
        void InvokeAction<TContainer>(TContainer container) where TContainer : class;
    }
}
