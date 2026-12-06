using System;
using NUnit.Framework;
using RealmWardens.Core.Events;

namespace RealmWardens.Tests
{
    public class EventBusTests
    {
        private readonly struct Ping
        {
            public readonly int Value;
            public Ping(int value) => Value = value;
        }

        private readonly struct Other { }

        [Test]
        public void Publish_DeliversToSubscribersOfThatTypeOnly()
        {
            var bus = new EventBus();
            int sum = 0, other = 0;
            bus.Subscribe<Ping>(p => sum += p.Value);
            bus.Subscribe<Other>(_ => other++);

            bus.Publish(new Ping(3));
            bus.Publish(new Ping(4));

            Assert.AreEqual(7, sum);
            Assert.AreEqual(0, other);
        }

        [Test]
        public void Unsubscribe_StopsDelivery()
        {
            var bus = new EventBus();
            int calls = 0;
            Action<Ping> h = _ => calls++;
            bus.Subscribe(h);
            bus.Publish(new Ping());
            bus.Unsubscribe(h);
            bus.Publish(new Ping());

            Assert.AreEqual(1, calls);
            Assert.AreEqual(0, bus.SubscriberCount<Ping>());
        }

        [Test]
        public void Publish_WithNoSubscribers_DoesNothing()
        {
            Assert.DoesNotThrow(() => new EventBus().Publish(new Ping(1)));
        }

        [Test]
        public void UnsubscribeDuringPublish_RemovedHandlerDoesNotRun()
        {
            var bus = new EventBus();
            int secondCalls = 0;
            Action<Ping> second = _ => secondCalls++;
            bus.Subscribe<Ping>(_ => bus.Unsubscribe(second));
            bus.Subscribe(second);

            bus.Publish(new Ping());

            Assert.AreEqual(0, secondCalls);
            Assert.AreEqual(1, bus.SubscriberCount<Ping>());
        }

        [Test]
        public void SubscribeDuringPublish_NewHandlerRunsNextTime()
        {
            var bus = new EventBus();
            int lateCalls = 0;
            bool added = false;
            bus.Subscribe<Ping>(_ =>
            {
                if (added) return;
                added = true;
                bus.Subscribe<Ping>(__ => lateCalls++);
            });

            bus.Publish(new Ping());
            Assert.AreEqual(0, lateCalls);
            bus.Publish(new Ping());
            Assert.AreEqual(1, lateCalls);
        }

        [Test]
        public void HandlerException_WithErrorHandler_OtherHandlersStillRun()
        {
            var bus = new EventBus();
            int errors = 0, after = 0;
            bus.ErrorHandler = _ => errors++;
            bus.Subscribe<Ping>(_ => throw new InvalidOperationException());
            bus.Subscribe<Ping>(_ => after++);

            bus.Publish(new Ping());

            Assert.AreEqual(1, errors);
            Assert.AreEqual(1, after);
        }

        [Test]
        public void HandlerException_WithoutErrorHandler_RethrowsAfterAllHandlers()
        {
            var bus = new EventBus();
            int after = 0;
            bus.Subscribe<Ping>(_ => throw new InvalidOperationException("boom"));
            bus.Subscribe<Ping>(_ => after++);

            Assert.Throws<InvalidOperationException>(() => bus.Publish(new Ping()));
            Assert.AreEqual(1, after);
        }
    }
}
