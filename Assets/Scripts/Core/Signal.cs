using System;

namespace OverlayHeroes.Core
{
    public readonly struct Unit
    {
        public static readonly Unit Value = new Unit();
    }

    public sealed class Signal<T>
    {
        private event Action<T> listeners;

        public IDisposable Subscribe(Action<T> listener)
        {
            listeners += listener;
            return new Subscription(this, listener);
        }

        public void Publish(T value) => listeners?.Invoke(value);

        public void PublishSafely(T value, Action<Exception> onError)
        {
            if (listeners == null)
                return;
            foreach (Action<T> listener in listeners.GetInvocationList())
            {
                try { listener(value); }
                catch (Exception exception) { onError(exception); }
            }
        }

        private sealed class Subscription : IDisposable
        {
            private Signal<T> owner;
            private Action<T> listener;

            public Subscription(Signal<T> owner, Action<T> listener)
            {
                this.owner = owner;
                this.listener = listener;
            }

            public void Dispose()
            {
                if (owner == null)
                    return;

                owner.listeners -= listener;
                owner = null;
                listener = null;
            }
        }
    }
}
