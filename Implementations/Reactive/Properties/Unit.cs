namespace Lucky38.UnitReact.Core
{
    /// <summary>Пустое значение для сигналов без данных (триггеры, <see cref="ISubscribable{T}"/>).</summary>
    public struct Unit
    {
        /// <summary>Единственный экземпляр.</summary>
        public static readonly Unit Default = new Unit();
    }
}
