using System;
using System.Collections.Generic;

namespace RealmWardens.Core.Events
{
    /// <summary>
    /// Type-based publish/subscribe bus. Prefer readonly structs as event types
    /// so publishing does not allocate.
    /// Safe to subscribe/unsubscribe from inside a handler: handlers added during
    /// a publish run from the next publish; handlers removed during a publish do not run.
    /// </summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, object> _lists = new Dictionary<Type, object>();

        /// <summary>
        /// Called when a handler throws. If null, the exception is rethrown after
        /// the remaining handlers have run.
        /// </summary>
        public Action<Exception> ErrorHandler { get; set; }

        public void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            GetList<T>(create: true).Add(handler);
        }

        public void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            GetList<T>(create: false)?.Remove(handler);
        }

        public void Publish<T>(T evt)
        {
            var list = GetList<T>(create: false);
            if (list == null) return;
            var error = list.Invoke(evt, ErrorHandler);
            if (error != null) throw error;
        }

        public int SubscriberCount<T>()
        {
            return GetList<T>(create: false)?.Count ?? 0;
        }

        public void Clear()
        {
            _lists.Clear();
        }

        private HandlerList<T> GetList<T>(bool create)
        {
            if (_lists.TryGetValue(typeof(T), out var obj)) return (HandlerList<T>)obj;
            if (!create) return null;
            var list = new HandlerList<T>();
            _lists[typeof(T)] = list;
            return list;
        }

        private sealed class HandlerList<T>
        {
            private readonly List<Action<T>> _handlers = new List<Action<T>>();
            private int _publishDepth;
            private bool _needsCompact;

            public int Count
            {
                get
                {
                    int n = 0;
                    for (int i = 0; i < _handlers.Count; i++)
                        if (_handlers[i] != null) n++;
                    return n;
                }
            }

            public void Add(Action<T> handler) => _handlers.Add(handler);

            public void Remove(Action<T> handler)
            {
                int index = _handlers.IndexOf(handler);
                if (index < 0) return;
                if (_publishDepth > 0)
                {
                    _handlers[index] = null;
                    _needsCompact = true;
                }
                else
                {
                    _handlers.RemoveAt(index);
                }
            }

            public Exception Invoke(T evt, Action<Exception> errorHandler)
            {
                Exception firstUnhandled = null;
                int count = _handlers.Count; // handlers added during publish wait for next time
                _publishDepth++;
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        var h = _handlers[i];
                        if (h == null) continue;
                        try
                        {
                            h(evt);
                        }
                        catch (Exception ex)
                        {
                            if (errorHandler != null) errorHandler(ex);
                            else if (firstUnhandled == null) firstUnhandled = ex;
                        }
                    }
                }
                finally
                {
                    _publishDepth--;
                    if (_publishDepth == 0 && _needsCompact)
                    {
                        _handlers.RemoveAll(h => h == null);
                        _needsCompact = false;
                    }
                }
                return firstUnhandled;
            }
        }
    }
}
