using System;
using System.Collections;
using System.Collections.Generic;
using ImpossibleOdds.DependencyInjection;
using NUnit.Framework;

namespace Tests
{
	public class DependencyInjectorTest
	{
		public class TestService
		{ }

		public class StaticService
		{ }

		public class UnboundService
		{ }

		[Injectable]
		public class InjectionOrderTarget
		{
			public readonly List<string> order = new List<string>();
			public TestService methodArgument;

			[Inject]
			private TestService field = null;

			private TestService property;

			public TestService Field => field;

			[Inject]
			public TestService Property
			{
				get => property;
				set
				{
					order.Add((field != null) ? "property after field" : "property before field");
					property = value;
				}
			}

			[Inject]
			private void Init(TestService service)
			{
				order.Add(((field != null) && (property != null)) ? "method last" : "method too early");
				methodArgument = service;
			}
		}

		[Injectable]
		public class InjectionBase
		{
			public readonly List<string> initCalls = new List<string>();

			[Inject]
			private TestService basePrivateField = null;

			public TestService BasePrivateField => basePrivateField;

			[Inject]
			public virtual void Init(TestService service)
			{
				initCalls.Add("base");
			}
		}

		[Injectable]
		public class InjectionDerived : InjectionBase
		{
			// Not marked itself: the injection attribute is inherited from the base definition.
			public override void Init(TestService service)
			{
				initCalls.Add("derived");
			}
		}

		[Injectable]
		public class PropertyBase
		{
			[Inject]
			public virtual TestService Service { get; set; }
		}

		[Injectable]
		public class GetterOnlyOverride : PropertyBase
		{
			public int getCount;

			// Only overrides the getter: the setter of the base declaration still exists.
			public override TestService Service
			{
				get
				{
					++getCount;
					return base.Service;
				}
			}
		}

		[Injectable]
		public class UnboundTarget
		{
			[Inject]
			public UnboundService field;

			[Inject]
			public UnboundService Property { get; set; }
		}

		[Injectable]
		public class ConstructorTarget
		{
			public readonly string constructorUsed;

			[Inject]
			public TestService unnamedField;

			[Inject("ui")]
			public TestService uiField;

			public ConstructorTarget()
			{
				constructorUsed = "default";
			}

			[Inject]
			public ConstructorTarget(TestService service)
			{
				constructorUsed = "unnamed";
			}

			[Inject("ui")]
			public ConstructorTarget(TestService service, TestService other)
			{
				constructorUsed = "ui";
			}
		}

		public class NotInjectableGeneric<T>
		{
			[Inject]
			public TestService field;
		}

		[Injectable]
		public class InjectableGeneric<T>
		{
			[Inject]
			public TestService field;
		}

		[Injectable]
		public class StaticBase
		{
			public static TestService baseField;
			public static int baseInitCount;

			[Inject]
			private static StaticService BaseField
			{
				set => baseField = value != null ? new TestService() : null;
			}

			[Inject]
			private static void BaseInit(StaticService service)
			{
				baseInitCount++;
			}
		}

		[Injectable]
		public class StaticDerived : StaticBase
		{
			public static int derivedInitCount;

			[Inject]
			private static void DerivedInit(StaticService service)
			{
				derivedInitCount++;
			}
		}

		[Injectable]
		public class StaticOpenGeneric<T>
		{
			[Inject]
			public static StaticService field;
		}

		[Injectable]
		public class MultipleAttributesTarget
		{
			[Inject, Inject("ui")]
			public TestService field;

			[Inject("ui"), Inject("hud")]
			public TestService namedField;

			[Inject("ui", "hud")]
			public TestService sharedNamesField;
		}

		[Injectable]
		public class InjectableCollection : IEnumerable
		{
			[Inject]
			public TestService field;

			public readonly List<MultipleAttributesTarget> elements = new List<MultipleAttributesTarget>() { new MultipleAttributesTarget() };

			public IEnumerator GetEnumerator()
			{
				return elements.GetEnumerator();
			}
		}

		[Injectable]
		public class InjectableComponent : UnityEngine.MonoBehaviour
		{
			[Inject]
			public TestService unnamedField;

			[Inject("ui")]
			public TestService uiField;
		}

		[Test]
		public void AddComponentAndInjectWithoutIdInjectsUnnamedMembers()
		{
			TestService service = new TestService();
			UnityEngine.GameObject gameObject = new UnityEngine.GameObject();
			try
			{
				InjectableComponent component = gameObject.AddComponentAndInject<InjectableComponent>(CreateContainer(service));
				Assert.AreSame(service, component.unnamedField);
				Assert.IsNull(component.uiField);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(gameObject);
			}
		}

		[Test]
		public void AddComponentAndInjectWithIdInjectsNamedMembers()
		{
			TestService service = new TestService();
			UnityEngine.GameObject gameObject = new UnityEngine.GameObject();
			try
			{
				InjectableComponent component = gameObject.AddComponentAndInject<InjectableComponent>(CreateContainer(service), "ui");
				Assert.AreSame(service, component.uiField);
				Assert.IsNull(component.unnamedField);

				// An invalid identifier is rejected before a component is added. Whitespace is as invalid as for the injector itself.
				Assert.Throws<ArgumentException>(() => gameObject.AddComponentAndInject<InjectableComponent>(CreateContainer(service), string.Empty));
				Assert.Throws<ArgumentException>(() => gameObject.AddComponentAndInject<InjectableComponent>(CreateContainer(service), "  "));
				Assert.AreEqual(1, gameObject.GetComponents<InjectableComponent>().Length);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(gameObject);
			}
		}

		[TestCase(false)]
		[TestCase(true)]
		public void GameObjectInjectionIncludesChildrenOnlyWhenAsked(bool includeChildren)
		{
			TestService service = new TestService();
			UnityEngine.GameObject parent = new UnityEngine.GameObject();
			UnityEngine.GameObject child = new UnityEngine.GameObject();
			try
			{
				child.transform.SetParent(parent.transform);
				InjectableComponent parentComponent = parent.AddComponent<InjectableComponent>();
				InjectableComponent childComponent = child.AddComponent<InjectableComponent>();

				parent.Inject(CreateContainer(service), includeChildren);

				Assert.AreSame(service, parentComponent.unnamedField);
				if (includeChildren)
				{
					Assert.AreSame(service, childComponent.unnamedField);
				}
				else
				{
					Assert.IsNull(childComponent.unnamedField);
				}
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(parent);
			}
		}

		[Test]
		public void FieldsThenPropertiesThenMethodsAreInjected()
		{
			TestService service = new TestService();
			InjectionOrderTarget target = new InjectionOrderTarget();
			DependencyInjector.Inject(CreateContainer(service), target);

			Assert.AreSame(service, target.Field, "Private fields are injected.");
			Assert.AreSame(service, target.Property);
			Assert.AreSame(service, target.methodArgument);
			CollectionAssert.AreEqual(new[] { "property after field", "method last" }, target.order);
		}

		[Test]
		public void InheritedMembersAreInjectedAndAnOverriddenMethodOnlyOnce()
		{
			TestService service = new TestService();
			InjectionDerived target = new InjectionDerived();
			DependencyInjector.Inject(CreateContainer(service), target);

			Assert.AreSame(service, target.BasePrivateField, "A private field of the base type is injected.");
			CollectionAssert.AreEqual(new[] { "derived" }, target.initCalls, "Only the override is invoked, once.");
		}

		[Test]
		public void AnOverrideWithOnlyAGetterIsInjectedThroughTheBaseSetter()
		{
			TestService service = new TestService();
			GetterOnlyOverride target = new GetterOnlyOverride();
			DependencyInjector.Inject(CreateContainer(service), target);

			Assert.AreSame(service, target.Service);
			Assert.AreEqual(1, target.getCount, "The value is read through the override.");
		}

		[Test]
		public void UnboundFieldsAndPropertiesAreLeftUntouched()
		{
			UnboundService preset = new UnboundService();
			UnboundTarget target = new UnboundTarget() { field = preset, Property = preset };
			DependencyInjector.Inject(CreateContainer(new TestService()), target);

			Assert.AreSame(preset, target.field);
			Assert.AreSame(preset, target.Property);
		}

		[Test]
		public void InstanceInjectionLeavesStaticMembersAlone()
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<StaticService>(new StaticService()));
			DependencyInjector.Inject(container, new StaticDerived());

			Assert.IsNull(StaticBase.baseField);
			Assert.AreEqual(0, StaticBase.baseInitCount);
			Assert.AreEqual(0, StaticDerived.derivedInitCount);
		}

		[Injectable]
		public class DefaultParameterTarget
		{
			public readonly TestService constructorService;
			public readonly int constructorNumber;

			public TestService methodService;
			public int methodNumber;
			public string methodName;
			public StaticService methodOther;
			public float methodUnbound;

			[Inject]
			public DefaultParameterTarget(TestService service, int number = 7)
			{
				constructorService = service;
				constructorNumber = number;
			}

			[Inject]
			public void Init(TestService service, float unbound, int number = 5, string name = "default", StaticService other = null)
			{
				methodService = service;
				methodUnbound = unbound;
				methodNumber = number;
				methodName = name;
				methodOther = other;
			}
		}

		[Injectable]
		public class NoParameterlessConstructor
		{
			public NoParameterlessConstructor(int number)
			{ }
		}

		public class PrivateParameterlessConstructor
		{
			private PrivateParameterlessConstructor()
			{ }
		}

		public struct ValueTarget
		{
			public int number;
		}

		[Test]
		public void UnboundParametersUseTheirDefaultValues()
		{
			TestService service = new TestService();
			DefaultParameterTarget target = DependencyInjector.CreateAndInject<DefaultParameterTarget>(CreateContainer(service));

			Assert.AreSame(service, target.constructorService);
			Assert.AreEqual(7, target.constructorNumber);

			Assert.AreSame(service, target.methodService);
			Assert.AreEqual(0f, target.methodUnbound);
			Assert.AreEqual(5, target.methodNumber);
			Assert.AreEqual("default", target.methodName);
			Assert.IsNull(target.methodOther);
		}

		[Test]
		public void BoundParametersTakePrecedenceOverDefaultValues()
		{
			TestService service = new TestService();
			DependencyContainer container = CreateContainer(service);
			container.Register(new InstanceBinding<int>(42));
			container.Register(new InstanceBinding<string>("bound"));

			DefaultParameterTarget target = DependencyInjector.CreateAndInject<DefaultParameterTarget>(container);
			Assert.AreEqual(42, target.constructorNumber);
			Assert.AreEqual(42, target.methodNumber);
			Assert.AreEqual("bound", target.methodName);
		}

		[Test]
		public void CreateAndInjectThrowsWithoutAccessibleConstructor()
		{
			DependencyContainer container = CreateContainer(new TestService());
			Assert.Throws<DependencyInjectionException>(() => DependencyInjector.CreateAndInject<NoParameterlessConstructor>(container));
			Assert.Throws<DependencyInjectionException>(() => DependencyInjector.CreateAndInject<PrivateParameterlessConstructor>(container));

			// Value types can always be created.
			Assert.AreEqual(0, DependencyInjector.CreateAndInject<ValueTarget>(container).number);
		}

		[Test]
		public void StaticInjectionValidatesTheInjectionId()
		{
			DependencyContainer container = new DependencyContainer();
			Assert.Throws<ArgumentNullException>(() => DependencyInjector.InjectStatic(container, null, typeof(StaticBase)));
			Assert.Throws<ArgumentException>(() => DependencyInjector.InjectStatic(container, " ", typeof(StaticBase)));
			Assert.Throws<ArgumentException>(() => DependencyInjector.InjectStaticAll(container, string.Empty));
			Assert.Throws<ArgumentNullException>(() => DependencyInjector.InjectStaticAll(container, null));
			Assert.AreEqual(0, StaticBase.baseInitCount, "Nothing is injected when the identifier is rejected.");
		}

		private static DependencyContainer CreateContainer(TestService service)
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<TestService>(service));
			return container;
		}

		[SetUp]
		public void SetUp()
		{
			StaticBase.baseField = null;
			StaticBase.baseInitCount = 0;
			StaticDerived.derivedInitCount = 0;
			StaticOpenGeneric<int>.field = null;
		}

		[Test]
		public void CreateAndInjectWithoutIdUsesUnnamedMembers()
		{
			TestService service = new TestService();
			ConstructorTarget target = DependencyInjector.CreateAndInject<ConstructorTarget>(CreateContainer(service));

			Assert.AreEqual("unnamed", target.constructorUsed);
			Assert.AreSame(service, target.unnamedField);
			Assert.IsNull(target.uiField);
		}

		[Test]
		public void CreateAndInjectUsesTheInjectionId()
		{
			TestService service = new TestService();
			ConstructorTarget target = DependencyInjector.CreateAndInject<ConstructorTarget>(CreateContainer(service), "ui");

			Assert.AreEqual("ui", target.constructorUsed);
			Assert.AreSame(service, target.uiField);
			Assert.IsNull(target.unnamedField);

			object untyped = DependencyInjector.CreateAndInject(typeof(ConstructorTarget), CreateContainer(service), "ui");
			Assert.AreEqual("ui", ((ConstructorTarget)untyped).constructorUsed);
		}

		[Test]
		public void CreateAndInjectFallsBackToTheDefaultConstructor()
		{
			ConstructorTarget target = DependencyInjector.CreateAndInject<ConstructorTarget>(CreateContainer(new TestService()), "other");
			Assert.AreEqual("default", target.constructorUsed);
		}

		[Test]
		public void OnlyInjectableTypesAreInjected()
		{
			TestService service = new TestService();
			DependencyContainer container = CreateContainer(service);

			// A constructed generic type is never returned when scanning assemblies, so it must be checked on its own.
			NotInjectableGeneric<int> notInjectable = new NotInjectableGeneric<int>();
			DependencyInjector.Inject(container, notInjectable);
			Assert.IsNull(notInjectable.field);

			InjectableGeneric<int> injectable = new InjectableGeneric<int>();
			DependencyInjector.Inject(container, injectable);
			Assert.AreSame(service, injectable.field);
		}

		[Test]
		public void InjectStaticAllInjectsEachStaticMemberOnce()
		{
			int generated = 0;
			DependencyContainer container = new DependencyContainer();
			container.Register(new GeneratorBinding<StaticService>(() =>
			{
				generated++;
				return new StaticService();
			}));

			// Also visits the open generic StaticOpenGeneric<T>, which is skipped rather than throwing.
			DependencyInjector.InjectStaticAll(container);

			Assert.IsNotNull(StaticBase.baseField);
			Assert.AreEqual(1, StaticBase.baseInitCount, "The static method of the base type is invoked once, not again for the derived type.");
			Assert.AreEqual(1, StaticDerived.derivedInitCount);
			Assert.AreEqual(3, generated, "One instance each for the static property and the two static methods.");
		}

		[Test]
		public void InjectStaticInjectsTheGivenType()
		{
			DependencyContainer container = new DependencyContainer();
			container.Register(new InstanceBinding<StaticService>(new StaticService()));

			DependencyInjector.InjectStatic(container, typeof(StaticDerived));
			Assert.AreEqual(1, StaticDerived.derivedInitCount);
			Assert.AreEqual(1, StaticBase.baseInitCount, "Injecting a type explicitly includes the static members it inherits.");

			StaticService service = new StaticService();
			container = new DependencyContainer();
			container.Register(new InstanceBinding<StaticService>(service));
			DependencyInjector.InjectStatic(container, typeof(StaticOpenGeneric<int>));
			Assert.AreSame(service, StaticOpenGeneric<int>.field);
		}

		[Test]
		public void InjectStaticRejectsOpenGenericTypes()
		{
			DependencyContainer container = new DependencyContainer();
			Assert.Throws<ArgumentException>(() => DependencyInjector.InjectStatic(container, typeof(StaticOpenGeneric<>)));
			Assert.Throws<ArgumentException>(() => DependencyInjector.InjectStatic(container, "ui", typeof(StaticOpenGeneric<>)));
			Assert.Throws<ArgumentException>(() => DependencyInjector.Inject(container, typeof(StaticOpenGeneric<>)));
		}

		[Test]
		public void InjectionNamesOfOneOrSeveralAttributesAreCombined()
		{
			TestService service = new TestService();
			DependencyContainer container = CreateContainer(service);

			MultipleAttributesTarget unnamed = new MultipleAttributesTarget();
			DependencyInjector.Inject(container, unnamed);
			Assert.AreSame(service, unnamed.field);
			Assert.IsNull(unnamed.namedField);
			Assert.IsNull(unnamed.sharedNamesField);

			MultipleAttributesTarget ui = new MultipleAttributesTarget();
			DependencyInjector.Inject(container, "ui", ui);
			Assert.AreSame(service, ui.field);
			Assert.AreSame(service, ui.namedField);
			Assert.AreSame(service, ui.sharedNamesField);

			MultipleAttributesTarget hud = new MultipleAttributesTarget();
			DependencyInjector.Inject(container, "hud", hud);
			Assert.IsNull(hud.field);
			Assert.AreSame(service, hud.namedField);
			Assert.AreSame(service, hud.sharedNamesField);
		}

		[Test]
		public void InjectTreatsAnEnumerableTargetAsOneObject()
		{
			TestService service = new TestService();
			InjectableCollection collection = new InjectableCollection();
			DependencyInjector.Inject(CreateContainer(service), collection);

			Assert.AreSame(service, collection.field);
			Assert.IsNull(collection.elements[0].field);
		}

		[Test]
		public void InjectAllInjectsTheElements()
		{
			TestService service = new TestService();
			DependencyContainer container = CreateContainer(service);

			InjectableCollection collection = new InjectableCollection();
			DependencyInjector.InjectAll(container, collection);
			Assert.IsNull(collection.field);
			Assert.AreSame(service, collection.elements[0].field);

			MultipleAttributesTarget first = new MultipleAttributesTarget();
			MultipleAttributesTarget second = new MultipleAttributesTarget();
			DependencyInjector.InjectAll(container, first, null, second);
			Assert.AreSame(service, first.field);
			Assert.AreSame(service, second.field);

			MultipleAttributesTarget named = new MultipleAttributesTarget();
			DependencyInjector.InjectAll(container, "hud", new List<object>() { named });
			Assert.AreSame(service, named.namedField);

			MultipleAttributesTarget namedParams = new MultipleAttributesTarget();
			DependencyInjector.InjectAll(container, "hud", namedParams, null);
			Assert.AreSame(service, namedParams.namedField);
		}
	}
}
