using System;
using System.Collections.Generic;
using NUnit.Framework;
using WheelOfVertigo.Core.Utils;

namespace WheelOfVertigo.Tests
{
    public class EventBusTests
    {
        #region Fields

        private EventBus _bus;
        private List<string> _calls;

        #endregion

        #region Public Methods

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _calls = new List<string>();
        }

        [Test]
        public void Publish_ReachesEverySubscriberWithTheEvent()
        {
            _bus.Subscribe<ScoredEvent>(e => _calls.Add("first " + e.Points));
            _bus.Subscribe<ScoredEvent>(e => _calls.Add("second " + e.Points));

            _bus.Publish(new ScoredEvent { Points = 5 });

            CollectionAssert.AreEqual(new[] { "first 5", "second 5" }, _calls);
        }

        [Test]
        public void Publish_OnlyReachesSubscribersOfThatEventType()
        {
            _bus.Subscribe<ScoredEvent>(_ => _calls.Add("scored"));
            _bus.Subscribe<OtherEvent>(_ => _calls.Add("other"));

            _bus.Publish(new OtherEvent());

            CollectionAssert.AreEqual(new[] { "other" }, _calls);
        }

        [Test]
        public void Publish_WithoutSubscribersDoesNothing()
        {
            Assert.DoesNotThrow(() => _bus.Publish(new ScoredEvent()));
        }

        [Test]
        public void DisposedSubscription_StopsReceivingWhileTheOthersStillDo()
        {
            IDisposable first = _bus.Subscribe<ScoredEvent>(_ => _calls.Add("first"));
            _bus.Subscribe<ScoredEvent>(_ => _calls.Add("second"));

            first.Dispose();
            _bus.Publish(new ScoredEvent());

            CollectionAssert.AreEqual(new[] { "second" }, _calls);
        }

        [Test]
        public void DisposingASubscriptionTwice_RemovesTheHandlerOnlyOnce()
        {
            Action<ScoredEvent> handler = _ => _calls.Add("handler");
            IDisposable first = _bus.Subscribe(handler);
            _bus.Subscribe(handler);

            first.Dispose();
            first.Dispose();
            _bus.Publish(new ScoredEvent());

            CollectionAssert.AreEqual(new[] { "handler" }, _calls, "the second subscription of the same handler is still there");
        }

        [Test]
        public void HandlerThatUnsubscribesDuringPublish_DoesNotStopTheOthers()
        {
            IDisposable first = null;
            first = _bus.Subscribe<ScoredEvent>(_ =>
            {
                _calls.Add("first");
                first.Dispose();
            });
            _bus.Subscribe<ScoredEvent>(_ => _calls.Add("second"));

            _bus.Publish(new ScoredEvent());
            _bus.Publish(new ScoredEvent());

            CollectionAssert.AreEqual(new[] { "first", "second", "second" }, _calls);
        }

        [Test]
        public void Subscribe_RejectsANullHandler()
        {
            Assert.Throws<ArgumentNullException>(() => _bus.Subscribe<ScoredEvent>(null));
        }

        #endregion

        #region Nested Types

        private struct ScoredEvent
        {
            public int Points;
        }

        private struct OtherEvent
        {
        }

        #endregion
    }
}
