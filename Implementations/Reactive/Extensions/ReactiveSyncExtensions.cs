using System;
using System.Collections.Generic;

namespace Lucky38.UnitReact.Core
{
    /// <summary>Синхронные операторы и хелперы для <see cref="ISubscribable{T}"/>.</summary>
    public static class ReactiveSyncExtensions
    {
        /// <summary>Преобразует каждый элемент потока в новую форму.</summary>
        public static ISubscribable<TResult> Select<TSource, TResult>(this ISubscribable<TSource> source, Func<TSource, TResult> selector)
        {
            return new SelectObservable<TSource, TResult>(source, selector);
        }

        /// <summary>Пропускает значение только если оно отличается от предыдущего.</summary>
        public static ISubscribable<T> DistinctUntilChanged<T>(this ISubscribable<T> source, IEqualityComparer<T> comparer = null)
        { 
            return new DistinctUntilChangedObservable<T, T>(source, x => x, comparer);
        }

        /// <summary>Пропускает значение только если вычисленный ключ отличается от ключа предыдущего значения.</summary>
        public static ISubscribable<T> DistinctUntilChanged<T, TKey>(this ISubscribable<T> source, Func<T, TKey> keySelector, IEqualityComparer<TKey> comparer = null)
        {
            return new DistinctUntilChangedObservable<T, TKey>(source, keySelector, comparer);
        }
        /// <summary>Пропускает значения, не прошедшие <paramref name="predicate"/>.</summary>
        public static ISubscribable<T> Where<T>(this ISubscribable<T> source, Func<T, bool> predicate)
        {
            return new WhereObservable<T>(source, predicate);
        }

        /// <summary>Берёт первые <paramref name="count"/> значений, затем отписывается.</summary>
        public static ISubscribable<T> Take<T>(this ISubscribable<T> source, int count)
            => new TakeObservable<T>(source, count);

        /// <summary>Пропускает первые <paramref name="count"/> значений.</summary>
        public static ISubscribable<T> Skip<T>(this ISubscribable<T> source, int count)
        {
            return new SkipObservable<T>(source, count);
        }

        /// <summary>Ограничивает частоту событий (cooldown).</summary>
        /// <param name="cooldownSeconds">Пауза между пропусками.</param>
        /// <param name="skipIfRunning">true — отбрасывать события во время cooldown.</param>
        public static ISubscribable<T> Gate<T>(this ISubscribable<T> source, float cooldownSeconds, bool skipIfRunning = true)
        {
            return new GateObservable<T>(source, cooldownSeconds, skipIfRunning);
        }

        /// <summary>Подписка на <see cref="Unit"/> без аргумента в колбэке.</summary>
        public static IDisposable Subscribe(this ISubscribable<Unit> source, Action action)
        {
            return source.Subscribe(_ => action());
        }

        /// <summary>Добавляет подписку в <see cref="CompositeDisposable"/>.</summary>
        public static void AddTo(this IDisposable disposable, CompositeDisposable manager)
            => manager.Add(disposable);
    }
}
