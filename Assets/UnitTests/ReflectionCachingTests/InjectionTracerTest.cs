using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ImpossibleOdds.DependencyInjection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests
{
	public class InjectionTracerTest
	{
		public interface IService
		{ }

		public class Service : IService
		{ }

		public class MissingService
		{ }

		[Injectable]
		public class Target
		{
			[Inject]
			public Service service;

			[Inject]
			public MissingService missing;

			[Inject("other")]
			public Service otherIdService;
		}

		[Injectable]
		public class ConstructorTarget
		{
			[Inject]
			public ConstructorTarget(Service service, MissingService missing)
			{
			}
		}

		[Injectable]
		public class InterfaceTarget
		{
			[Inject]
			public IService service;
		}

		private class RecordingTracer : IInjectionTracer
		{
			public readonly List<(object target, MemberInfo member, object value, BindingOrigin origin)> Injected = new List<(object, MemberInfo, object, BindingOrigin)>();
			public readonly List<(object target, MemberInfo member, InjectionSkipReason reason)> Skipped = new List<(object, MemberInfo, InjectionSkipReason)>();
			public readonly List<(object target, ParameterInfo parameter, object value, BindingOrigin origin)> ParametersInjected = new List<(object, ParameterInfo, object, BindingOrigin)>();
			public readonly List<(object target, ParameterInfo parameter)> ParametersDefaulted = new List<(object, ParameterInfo)>();
			public readonly List<string> Calls = new List<string>();

			public void OnInjectionStarted(object target, IReadOnlyDependencyContainer container, string injectionId)
			{
				Calls.Add("started");
			}

			public void OnInjectionCompleted(object target, IReadOnlyDependencyContainer container, string injectionId)
			{
				Calls.Add("completed");
			}

			public void OnMemberInjected(object target, MemberInfo member, object value, BindingOrigin origin)
			{
				Injected.Add((target, member, value, origin));
			}

			public void OnMemberSkipped(object target, MemberInfo member, IReadOnlyDependencyContainer container, InjectionSkipReason reason)
			{
				Skipped.Add((target, member, reason));
			}

			public void OnParameterInjected(object target, MethodBase method, ParameterInfo parameter, object value, BindingOrigin origin)
			{
				ParametersInjected.Add((target, parameter, value, origin));
			}

			public void OnParameterDefaulted(object target, MethodBase method, ParameterInfo parameter, IReadOnlyDependencyContainer container, object value)
			{
				ParametersDefaulted.Add((target, parameter));
			}
		}

		private RecordingTracer tracer;

		private static int CurrentLine([CallerLineNumber] int line = 0)
		{
			return line;
		}

		[SetUp]
		public void SetUp()
		{
			tracer = new RecordingTracer();
			DependencyInjector.Tracer = tracer;
		}

		[TearDown]
		public void TearDown()
		{
			DependencyInjector.Tracer = null;
		}

		[Test]
		public void InjectedMemberReportsValueContainerAndRegistrationSite()
		{
			Service service = new Service();
			DependencyContainer container = new DependencyContainer("Test container");
			container.Register(new InstanceBinding<Service>(service)); int registrationLine = CurrentLine();

			Target target = new Target();
			DependencyInjector.Inject(container, target);

			Assert.AreEqual(1, tracer.Injected.Count);
			var injected = tracer.Injected[0];
			Assert.AreSame(target, injected.target);
			Assert.AreEqual(nameof(Target.service), injected.member.Name);
			Assert.AreSame(service, injected.value);
			Assert.AreSame(container, injected.origin.Container);
			Assert.AreEqual("InjectionTracerTest.cs", injected.origin.Source.FileName);
			Assert.AreEqual(registrationLine, injected.origin.Source.LineNumber);
			CollectionAssert.AreEqual(new[] { "started", "completed" }, tracer.Calls);
		}

		[Test]
		public void SkippedMembersReportTheirReason()
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(new Service()));

			DependencyInjector.Inject(container, new Target());

			Assert.That(tracer.Skipped, Has.Exactly(1).Matches<(object, MemberInfo member, InjectionSkipReason reason)>(s => (s.member.Name == nameof(Target.missing)) && (s.reason == InjectionSkipReason.NoBinding)));
			Assert.That(tracer.Skipped, Has.Exactly(1).Matches<(object, MemberInfo member, InjectionSkipReason reason)>(s => (s.member.Name == nameof(Target.otherIdService)) && (s.reason == InjectionSkipReason.InjectionIdMismatch)));
		}

		[Test]
		public void RegistrationThroughTheInterfaceRecordsTheCaller()
		{
			IDependencyContainer container = new DependencyContainer();
			container.RegisterWithInterfaces(new InstanceBinding<Service>(new Service())); int registrationLine = CurrentLine();

			DependencyInjector.Inject(container, new InterfaceTarget());

			Assert.AreEqual(1, tracer.Injected.Count);
			Assert.AreEqual("InjectionTracerTest.cs", tracer.Injected[0].origin.Source.FileName);
			Assert.AreEqual(registrationLine, tracer.Injected[0].origin.Source.LineNumber);
		}

		[Test]
		public void BindingReplacedThroughTheDictionaryHasAnUnknownSource()
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(new Service()));
			container.Bindings[typeof(Service)] = new InstanceBinding<Service>(new Service());

			Assert.IsTrue(container.TryGetBindingOrigin(typeof(Service), out BindingOrigin origin));
			Assert.IsFalse(origin.Source.IsKnown);
			Assert.AreSame(container.Bindings[typeof(Service)], origin.Binding);
		}

		[Test]
		public void RemovedBindingHasNoOrigin()
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(new Service()));
			container.Remove<Service>();

			Assert.IsFalse(container.TryGetBindingOrigin(typeof(Service), out _));
		}

		[Test]
		public void CompositeContainerReportsTheChildThatSuppliedTheValue()
		{
			DependencyContainer empty = new DependencyContainer("Scene");
			DependencyContainer global = new DependencyContainer("Global");
			global.Register(new InstanceBinding<Service>(new Service()));
			CompositeDependencyContainer composite = new CompositeDependencyContainer(empty, global);

			DependencyInjector.Inject(composite, new Target());

			Assert.AreEqual(1, tracer.Injected.Count);
			Assert.AreSame(global, tracer.Injected[0].origin.Container);
			Assert.AreEqual("Composite(Scene, Global)", composite.Name);
		}

		[Test]
		public void ConstructorParametersAreReported()
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(new Service()));

			DependencyInjector.CreateAndInject<ConstructorTarget>(container);

			Assert.AreEqual(1, tracer.ParametersInjected.Count);
			Assert.IsNull(tracer.ParametersInjected[0].target);
			Assert.AreEqual("service", tracer.ParametersInjected[0].parameter.Name);
			Assert.AreSame(container, tracer.ParametersInjected[0].origin.Container);
			Assert.AreEqual(1, tracer.ParametersDefaulted.Count);
			Assert.AreEqual("missing", tracer.ParametersDefaulted[0].parameter.Name);
		}

		[Test]
		public void LogTracerWarnsAboutMissingBindings()
		{
			DependencyInjector.Tracer = new LogInjectionTracer();
			DependencyContainer container = new DependencyContainer("Test container");
			container.Register(new InstanceBinding<Service>(new Service()));

			LogAssert.Expect(LogType.Log, new Regex(@"^\[DI\] Target\.service \u2190 Service from 'Test container' \(InjectionTracerTest\.cs:\d+\)$"));
			LogAssert.Expect(LogType.Warning, new Regex(@"^\[DI\] Target\.missing skipped: no binding for MissingService in 'Test container'\.$"));
			DependencyInjector.Inject(container, new Target());
			LogAssert.NoUnexpectedReceived();
		}

		[Test]
		public void LogTracerCanShowOnlyProblemsOfFilteredTargets()
		{
			DependencyInjector.Tracer = new LogInjectionTracer()
			{
				LogInjected = false,
				TargetFilter = target => target is Target
			};

			DependencyContainer container = new DependencyContainer("Test container");
			container.Register(new InstanceBinding<Service>(new Service()));

			LogAssert.Expect(LogType.Warning, new Regex(@"^\[DI\] Target\.missing skipped: no binding for MissingService in 'Test container'\.$"));
			DependencyInjector.Inject(container, new Target());
			// Its interface member has no binding either, but the filter leaves it out.
			DependencyInjector.Inject(container, new InterfaceTarget());
			LogAssert.NoUnexpectedReceived();
		}
	}
}
