namespace Lucky38.UnitReact.Core
{
    /// <summary>Событие из пула: обязан уметь сбрасывать состояние при возврате.</summary>
    public interface IPoolableEvent
    {
        /// <summary>Сброс полей перед возвратом в <see cref="EventPool{TContainer}"/>.</summary>
        void Release();
    }

    /// <summary>Маркер непулового события (внутренний).</summary>
    internal interface IStandardEvent { }
}
