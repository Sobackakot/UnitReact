using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Subject с проверкой сигнатур делегатов.</summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class ValidatedSubject : EventSubjectBase, IActionSignatureRegistry
    {
        protected readonly Dictionary<Type, Type> signatures = new();

        /// <summary>Регистрирует ожидаемую сигнатуру для типа события.</summary>
        public void RegisterSignature(Type eventType, Type delegateType)
        {
            if (signatures.TryGetValue(eventType, out var existing) && existing != delegateType)
                throw new InvalidOperationException($"Signature mismatch for {eventType.Name}");

            signatures[eventType] = delegateType;
        }

        /// <summary>Проверяет сигнатуру при Invoke; при первом вызове регистрирует её.</summary>
        public void Validate(Type eventType, Type delegateType)
        {
            if (!signatures.TryGetValue(eventType, out var expected))
            {
                signatures[eventType] = delegateType;
            }
            else if (expected != delegateType)
            {
                throw new InvalidOperationException(
                    $"Invoke signature mismatch for {eventType.Name}. Expected {expected}, got {delegateType}");
            }
        }
    }
}
