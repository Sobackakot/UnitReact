using System;

namespace Lucky38.UnitReact.Core
{
    public static class ReactiveSyncExtensions
    {
        public static ISubscribable<T> Where<T>(this ISubscribable<T> source, Func<T, bool> predicate)
        {
            return new WhereObservable<T>(source, predicate);
        }

        public static ISubscribable<T> Take<T>(this ISubscribable<T> source, int count)
            => new TakeObservable<T>(source, count);

        public static ISubscribable<T> Skip<T>(this ISubscribable<T> source, int count)
        {
            return new SkipObservable<T>(source, count);
        }

        public static ISubscribable<T> Gate<T>(this ISubscribable<T> source, float cooldownSeconds, bool skipIfRunning = true)
        {
            return new GateObservable<T>(source, cooldownSeconds, skipIfRunning);
        }

        public static IDisposable Subscribe(this ISubscribable<Unit> source, Action action)
        {
            return source.Subscribe(_ => action());
        }

        public static void AddTo(this IDisposable disposable, CompositeDisposable manager)
            => manager.Add(disposable);
    }
}