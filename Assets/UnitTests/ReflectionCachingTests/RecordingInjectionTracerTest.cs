using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ImpossibleOdds.DependencyInjection;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
	public class RecordingInjectionTracerTest
	{
		public class Service
		{ }

		public class MissingService
		{ }

		[Injectable]
		public class Inner
		{
			[Inject]
			public Service service;
		}

		[Injectable]
		public class Outer
		{
			[Inject]
			public Inner inner;

			[Inject]
			public MissingService missing;

			[Inject("other")]
			public Service otherIdService;
		}

		[Injectable]
		public class Throwing
		{
			[Inject]
			public Service Service
			{
				set => throw new InvalidOperationException("Setter failed.");
			}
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
		public class UnityValueTarget
		{
			[Inject]
			public ScriptableObject asset;
		}

		private RecordingInjectionTracer recorder;

		[SetUp]
		public void SetUp()
		{
			recorder = new RecordingInjectionTracer();
			DependencyInjector.Tracer = recorder;
		}

		[TearDown]
		public void TearDown()
		{
			DependencyInjector.Tracer = null;
		}

		private static DependencyContainer CreateNestingContainer()
		{
			DependencyContainer container = new DependencyContainer("Test");
			container.Register(new InstanceBinding<Service>(new Service()));
			container.Register(new GeneratorBinding<Inner>(() => DependencyInjector.CreateAndInject<Inner>(container)));
			return container;
		}

		[Test]
		public void RecordsAreGroupedPerInjectedObject()
		{
			DependencyContainer container = CreateNestingContainer();
			Outer outer = new Outer();
			DependencyInjector.Inject(container, outer);

			InjectionRecord[] records = recorder.GetRecords();
			InjectionRecord outerStart = records.Single(r => (r.Kind == InjectionRecordKind.InjectionStarted) && (r.TargetType == typeof(Outer)));
			Assert.AreEqual(outerStart.Sequence, outerStart.GroupId);
			Assert.AreEqual(0, outerStart.ParentGroupId);
			Assert.AreSame(outer, outerStart.Target);
			Assert.AreEqual("Test", outerStart.ContainerName);

			InjectionRecord innerInjected = records.Single(r => (r.Kind == InjectionRecordKind.MemberInjected) && (r.Member.Name == nameof(Outer.inner)));
			Assert.AreEqual(outerStart.GroupId, innerInjected.GroupId);
			Assert.AreEqual(typeof(Inner), innerInjected.RequiredType);
			Assert.AreEqual(typeof(GeneratorBinding<Inner>), innerInjected.BindingType);
			Assert.IsTrue(innerInjected.Source.IsKnown);

			InjectionRecord missing = records.Single(r => r.Kind == InjectionRecordKind.MemberSkipped);
			Assert.AreEqual(nameof(Outer.missing), missing.Member.Name);
			Assert.AreEqual(InjectionSkipReason.NoBinding, missing.SkipReason);
			Assert.IsTrue(missing.IsProblem);
			Assert.AreEqual(outerStart.GroupId, missing.GroupId);
		}

		[Test]
		public void InjectionStartedByABindingIsNestedInTheOuterInjection()
		{
			DependencyInjector.Inject(CreateNestingContainer(), new Outer());

			InjectionRecord[] records = recorder.GetRecords();
			InjectionRecord outerStart = records.Single(r => (r.Kind == InjectionRecordKind.InjectionStarted) && (r.TargetType == typeof(Outer)));
			InjectionRecord innerStart = records.Single(r => (r.Kind == InjectionRecordKind.InjectionStarted) && (r.TargetType == typeof(Inner)));
			Assert.AreEqual(outerStart.GroupId, innerStart.ParentGroupId);

			InjectionRecord serviceInjected = records.Single(r => (r.Kind == InjectionRecordKind.MemberInjected) && (r.Member.Name == nameof(Inner.service)));
			Assert.AreEqual(innerStart.GroupId, serviceInjected.GroupId);
		}

		[Test]
		public void InjectionIdMismatchesAreOnlyRecordedWhenAskedFor()
		{
			DependencyInjector.Inject(CreateNestingContainer(), new Outer());
			Assert.IsFalse(recorder.GetRecords().Any(r => r.SkipReason == InjectionSkipReason.InjectionIdMismatch && r.Kind == InjectionRecordKind.MemberSkipped));

			recorder.Clear();
			recorder.RecordInjectionIdMismatches = true;
			DependencyInjector.Inject(CreateNestingContainer(), new Outer());
			Assert.AreEqual(1, recorder.GetRecords().Count(r => (r.Kind == InjectionRecordKind.MemberSkipped) && (r.SkipReason == InjectionSkipReason.InjectionIdMismatch)));
		}

		[Test]
		public void ConstructorParametersHaveNoGroupAtTheTopLevel()
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(new Service()));
			DependencyInjector.CreateAndInject<ConstructorTarget>(container);

			InjectionRecord injected = recorder.GetRecords().Single(r => r.Kind == InjectionRecordKind.ParameterInjected);
			Assert.AreEqual(0, injected.GroupId);
			Assert.AreEqual(typeof(ConstructorTarget), injected.TargetType);
			Assert.AreEqual("new ConstructorTarget(service)", injected.MemberLabel);

			InjectionRecord defaulted = recorder.GetRecords().Single(r => r.Kind == InjectionRecordKind.ParameterDefaulted);
			Assert.AreEqual("missing", defaulted.Parameter.Name);
			Assert.IsFalse(defaulted.ParameterHasDefaultValue);
			Assert.IsTrue(defaulted.IsProblem);
		}

		[Test]
		public void NestingStaysBalancedWhenAMemberThrows()
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(new Service()));

			Assert.Throws<TargetInvocationException>(() => DependencyInjector.Inject(container, new Throwing()));
			DependencyInjector.Inject(container, new Inner());

			InjectionRecord innerStart = recorder.GetRecords().Single(r => (r.Kind == InjectionRecordKind.InjectionStarted) && (r.TargetType == typeof(Inner)));
			Assert.AreEqual(0, innerStart.ParentGroupId);
		}

		[Test]
		public void OldestRecordsAreDroppedWhenTheBufferIsFull()
		{
			recorder = new RecordingInjectionTracer(5);
			DependencyInjector.Tracer = recorder;
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(new Service()));

			// Each injection of Inner makes 2 records: the start and the injected member.
			for (int i = 0; i < 4; ++i)
			{
				DependencyInjector.Inject(container, new Inner());
			}

			InjectionRecord[] records = recorder.GetRecords();
			Assert.AreEqual(5, records.Length);
			Assert.AreEqual(5, recorder.Count);
			CollectionAssert.AreEqual(new long[] { 4, 5, 6, 7, 8 }, records.Select(r => r.Sequence).ToArray());
		}

		[Test]
		public void VersionChangesOnRecordAndClear()
		{
			int version = recorder.Version;
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(new Service()));
			DependencyInjector.Inject(container, new Inner());
			Assert.AreNotEqual(version, recorder.Version);

			version = recorder.Version;
			recorder.Clear();
			Assert.AreNotEqual(version, recorder.Version);
			Assert.AreEqual(0, recorder.Count);
			Assert.IsEmpty(recorder.GetRecords());
		}

		[Test]
		public void TargetFilterLimitsWhatIsRecorded()
		{
			recorder.TargetFilter = target => target is Inner;
			DependencyInjector.Inject(CreateNestingContainer(), new Outer());

			InjectionRecord[] records = recorder.GetRecords();
			Assert.IsTrue(records.All(r => r.TargetType == typeof(Inner)));
			Assert.AreEqual(0, records.Single(r => r.Kind == InjectionRecordKind.InjectionStarted).ParentGroupId);
		}

		[Test]
		public void GetRecordsForReturnsOnlyThatObject()
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<Service>(new Service()));
			Inner first = new Inner();
			DependencyInjector.Inject(container, first);
			DependencyInjector.Inject(container, new Inner());

			List<InjectionRecord> records = recorder.GetRecordsFor(first);
			Assert.AreEqual(2, records.Count);
			Assert.IsTrue(records.All(r => ReferenceEquals(r.Target, first)));
		}

		[Test]
		public void UnityValuesAreKeptWeaklyAndOthersOnlyDescribed()
		{
			ScriptableObject asset = ScriptableObject.CreateInstance<ScriptableObject>();
			try
			{
				asset.name = "Settings";
				DependencyContainer container = new DependencyContainer();
				container.Register(new InstanceBinding<ScriptableObject>(asset));
				container.Register(new InstanceBinding<Service>(new Service()));
				DependencyInjector.Inject(container, new UnityValueTarget());
				DependencyInjector.Inject(container, new Inner());

				InjectionRecord[] injected = recorder.GetRecords().Where(r => r.Kind == InjectionRecordKind.MemberInjected).ToArray();
				Assert.AreSame(asset, injected[0].UnityValue);
				Assert.AreEqual("ScriptableObject 'Settings'", injected[0].ValueLabel);
				Assert.IsNull(injected[1].UnityValue);
				Assert.AreEqual("Service", injected[1].ValueLabel);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(asset);
			}
		}

		[Test]
		public void CompositeTracerPassesEventsToAllTracers()
		{
			RecordingInjectionTracer second = new RecordingInjectionTracer();
			DependencyInjector.Tracer = new CompositeInjectionTracer(recorder, second);
			DependencyInjector.Inject(CreateNestingContainer(), new Outer());

			Assert.Greater(recorder.Count, 0);
			Assert.AreEqual(recorder.Count, second.Count);

			// Both keep their own nesting.
			InjectionRecord innerStart = second.GetRecords().Single(r => (r.Kind == InjectionRecordKind.InjectionStarted) && (r.TargetType == typeof(Inner)));
			InjectionRecord outerStart = second.GetRecords().Single(r => (r.Kind == InjectionRecordKind.InjectionStarted) && (r.TargetType == typeof(Outer)));
			Assert.AreEqual(outerStart.GroupId, innerStart.ParentGroupId);
		}
	}
}
