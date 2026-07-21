using System;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Кэш последнего значения по типу события (дедуп).</summary>
    internal interface IValueCache<TValue>
    {
        /// <summary>true, если значение изменилось (кэш обновляется).</summary>
        bool HasChanged(Type eventType, TValue newValue);

        /// <summary>Текущее закэшированное значение или default.</summary>
        TValue Get(Type eventType);

        /// <summary>Сбрасывает кэш для типа события.</summary>
        void Clear(Type eventType);
    }
}
