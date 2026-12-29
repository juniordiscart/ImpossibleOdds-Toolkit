using ImpossibleOdds.DependencyInjection;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Tests how containers and bindings decide what gets injected.
	/// </summary>
	public class DependencyContainerTest
	{
		public interface IService
		{ }

		public class Service : IService
		{ }

		public class OtherService
		{ }

		[Injectable]
		public class Target
		{
			[Inject]
			public Service concrete;

			[Inject]
			public IService byInterface;
		}

		[Injectable]
		public class TwoServicesTarget
		{
			[Inject]
			public Service first;

			[Inject]
			public Service second;

			[Inject]
			public OtherService other;
		}

		[Test]
		public void RegisteringABindingUnderAnIncompatibleTypeThrows()
		{
			DependencyContainer container = new DependencyContainer();
			Assert.Throws<DependencyInjectionException>(() => container.Register<OtherService>(new InstanceBinding<Service>(new Service())));
			Assert.Throws<DependencyInjectionException>(() => container.Register(typeof(Service), new InstanceBinding<IService>(new Service())));
			Assert.IsFalse(container.BindingExists<OtherService>());
			Assert.IsFalse(container.BindingExists<Service>());
		}

		[Test]
		public void RegisteringATypeAgainReplacesItsBinding()
		{
			Service replacement = new Service();
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(new Service()));
			container.Register(new InstanceBinding<Service>(replacement));

			Target target = new Target();
			DependencyInjector.Inject(container, target);
			Assert.AreSame(replacement, target.concrete);
		}

		[Test]
		public void OnlyTheExactRegisteredTypesAreInjected()
		{
			Service service = new Service();
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(service));

			Target concreteOnly = new Target();
			DependencyInjector.Inject(container, concreteOnly);
			Assert.AreSame(service, concreteOnly.concrete);
			Assert.IsNull(concreteOnly.byInterface, "A binding registered under its implementation type isn't found for its interface.");

			container.RegisterWithInterfaces(new InstanceBinding<Service>(service));
			Target withInterfaces = new Target();
			DependencyInjector.Inject(container, withInterfaces);
			Assert.AreSame(service, withInterfaces.concrete);
			Assert.AreSame(service, withInterfaces.byInterface);
		}

		[Test]
		public void CompositeContainerSearchesItsContainersInTheOrderTheyWereAdded()
		{
			Service playerService = new Service();
			OtherService globalOther = new OtherService();
			DependencyContainer player = new DependencyContainer("Player");
			player.Register(new InstanceBinding<Service>(playerService));
			DependencyContainer global = new DependencyContainer("Global");
			global.Register(new InstanceBinding<Service>(new Service()));
			global.Register(new InstanceBinding<OtherService>(globalOther));

			CompositeDependencyContainer composite = new CompositeDependencyContainer(player);
			composite.AddContainer(global);

			TwoServicesTarget target = new TwoServicesTarget();
			DependencyInjector.Inject(composite, target);
			Assert.AreSame(playerService, target.first, "The first container with a binding wins.");
			Assert.AreSame(globalOther, target.other, "Containers further down are searched for what the first one lacks.");
		}

		[Test]
		public void GeneratorBindingSuppliesANewValueForEachMemberAndInstanceBindingTheSameOne()
		{
			DependencyContainer generating = new DependencyContainer();
			generating.Register(new GeneratorBinding<Service>(() => new Service()));
			TwoServicesTarget generated = new TwoServicesTarget();
			DependencyInjector.Inject(generating, generated);
			Assert.IsNotNull(generated.first);
			Assert.IsNotNull(generated.second);
			Assert.AreNotSame(generated.first, generated.second);

			Service shared = new Service();
			DependencyContainer sharing = new DependencyContainer();
			sharing.Register(new InstanceBinding<Service>(shared));
			TwoServicesTarget instance = new TwoServicesTarget();
			DependencyInjector.Inject(sharing, instance);
			Assert.AreSame(shared, instance.first);
			Assert.AreSame(shared, instance.second);
		}
	}
}
