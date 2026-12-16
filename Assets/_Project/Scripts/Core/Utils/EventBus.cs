using System;
using System.Collections.Generic;

namespace WheelOfVertigo.Core.Utils
{
    /// <summary>
    /// Delivers events by their type, so the code that raises an event and the code that handles it never reference
    /// each other. Events are structs, so publishing one allocates nothing.
    /// </summary>
    public sealed class EventBus
    {
        #region Fields

        // One multicast delegate per event type: an Action<TEvent> holding every handler of that type.
        private readonly Dictionary<Type, Delegate> _handlers = new Dictionary<Type, Delegate>();

        #endregion

        #region Public Methods

        /// <summary>
        /// Calls <paramref name="handler"/> for every <typeparamref name="TEvent"/> published until the returned
        /// subscription is disposed. Keeping the subscriptions in one list and disposing them together means there is
        /// no separate list of unsubscribes to keep in step.
        /// </summary>
        public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            _handlers.TryGetValue(typeof(TEvent), out Delegate handlers);
            _handlers[typeof(TEvent)] = Delegate.Combine(handlers, handler);
            return new Subscription<TEvent>(this, handler);
        }

        public void Publish<TEvent>(TEvent e) where TEvent : struct
        {
            // A delegate never changes once made; subscribing or unsubscribing builds a new one. So a handler that
            // unsubscribes during this call doesn't stop the others in this call from running.
            if (_handlers.TryGetValue(typeof(TEvent), out Delegate handlers))
            {
                ((Action<TEvent>)handlers).Invoke(e);
            }
        }

        #endregion

        #region Private Methods

        private void Unsubscribe<TEvent>(Action<TEvent> handler)
        {
            if (!_handlers.TryGetValue(typeof(TEvent), out Delegate handlers))
            {
                return;
            }

            Delegate remaining = Delegate.Remove(handlers, handler);
            if (remaining == null)
            {
                _handlers.Remove(typeof(TEvent));
            }
            else
            {
                _handlers[typeof(TEvent)] = remaining;
            }
        }

        #endregion

        #region Nested Types

        private sealed class Subscription<TEvent> : IDisposable where TEvent : struct
        {
            #region Fields

            private EventBus _bus;
            private Action<TEvent> _handler;

            #endregion

            #region Constructors

            public Subscription(EventBus bus, Action<TEvent> handler)
            {
                _bus = bus;
                _handler = handler;
            }

            #endregion

            #region Public Methods

            // Disposing twice is harmless: the second call finds nothing left to remove.
            public void Dispose()
            {
                if (_bus == null)
                {
                    return;
                }

                _bus.Unsubscribe(_handler);
                _bus = null;
                _handler = null;
            }

            #endregion
        }

        #endregion
    }
}
