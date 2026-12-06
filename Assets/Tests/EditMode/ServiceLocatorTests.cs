using System;
using NUnit.Framework;
using RealmWardens.Core.Services;

namespace RealmWardens.Tests
{
    public class ServiceLocatorTests
    {
        private interface IFoo { }
        private sealed class Foo : IFoo { }

        [Test]
        public void RegisterAndGet_ReturnsSameInstance()
        {
            var locator = new ServiceLocator();
            var foo = new Foo();
            locator.Register<IFoo>(foo);
            Assert.AreSame(foo, locator.Get<IFoo>());
        }

        [Test]
        public void Get_Unregistered_Throws()
        {
            Assert.Throws<InvalidOperationException>(() => new ServiceLocator().Get<IFoo>());
        }

        [Test]
        public void Register_Twice_Throws_ButReplaceWorks()
        {
            var locator = new ServiceLocator();
            locator.Register<IFoo>(new Foo());
            Assert.Throws<InvalidOperationException>(() => locator.Register<IFoo>(new Foo()));

            var second = new Foo();
            locator.Replace<IFoo>(second);
            Assert.AreSame(second, locator.Get<IFoo>());
        }

        [Test]
        public void TryGet_And_Unregister()
        {
            var locator = new ServiceLocator();
            Assert.IsFalse(locator.TryGet<IFoo>(out _));
            locator.Register<IFoo>(new Foo());
            Assert.IsTrue(locator.TryGet<IFoo>(out var found));
            Assert.IsNotNull(found);
            Assert.IsTrue(locator.Unregister<IFoo>());
            Assert.IsFalse(locator.IsRegistered<IFoo>());
        }

        [Test]
        public void ResetGlobal_GivesEmptyLocator()
        {
            ServiceLocator.Global.Replace<IFoo>(new Foo());
            ServiceLocator.ResetGlobal();
            Assert.IsFalse(ServiceLocator.Global.IsRegistered<IFoo>());
        }
    }
}
