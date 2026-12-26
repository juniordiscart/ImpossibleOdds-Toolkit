using ImpossibleOdds.DependencyInjection;
using NUnit.Framework;

namespace Tests
{
	public class DependencyInjectionCacheTest
	{
		public class TestService
		{ }

		[Injectable]
		public class InjectionBase
		{
			public int initCount;
			public TestService initArgument;

			[Inject]
			private TestService basePrivateField = null;

			[Inject]
			public TestService Property { get; set; }

			public TestService BasePrivateField => basePrivateField;

			[Inject]
			public virtual void Init(TestService service)
			{
				initCount++;
				initArgument = service;
			}
		}

		[Injectable]
		public class InjectionDerived : InjectionBase
		{
			public override void Init(TestService service)
			{
				initCount++;
				initArgument = service;
			}
		}

		private static DependencyContainer CreateContainer(TestService service)
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<TestService>(service));
			return container;
		}

		[Test]
		public void InjectsFieldsPropertiesAndMethodsAcrossTypeChain()
		{
			TestService service = new TestService();
			InjectionBase target = new InjectionBase();
			DependencyInjector.Inject(CreateContainer(service), target);

			Assert.AreSame(service, target.BasePrivateField);
			Assert.AreSame(service, target.Property);
			Assert.AreSame(service, target.initArgument);
			Assert.AreEqual(1, target.initCount);
		}

		[Test]
		public void OverriddenInjectionMethodIsInvokedOnce()
		{
			TestService service = new TestService();
			InjectionDerived target = new InjectionDerived();
			DependencyInjector.Inject(CreateContainer(service), target);

			Assert.AreSame(service, target.BasePrivateField);
			Assert.AreSame(service, target.Property);
			Assert.AreEqual(1, target.initCount);
		}
	}
}
