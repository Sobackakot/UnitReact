namespace Lucky38.UnitReact.Core
{
    /// <summary>Клон события для replay-истории (непуловые типы).</summary>
    public interface ICloneableEvent<T> where T : class
    {
        /// <summary>Возвращает копию для буфера истории.</summary>
        T Clone();
    }
}
