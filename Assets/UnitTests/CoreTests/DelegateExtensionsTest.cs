using System;
using System.Linq;
using ImpossibleOdds;
using NUnit.Framework;

namespace Tests
{
	public class DelegateExtensionsTest
	{
		public delegate void CustomHandler(int value);

		public class PublisherBase
		{
			private Action basePrivateField;

			public event Action BaseEvent;

			public Action BaseEventValue => BaseEvent;

			public Action BasePrivateField
			{
				get => basePrivateField;
				set => basePrivateField = value;
			}
		}

		public class Publisher : PublisherBase
		{
			public readonly Action readonlyField;

			public event Action Event;
			public event CustomHandler CustomEvent;
			public static event Action StaticEvent;

			public Action Property { get; set; }

			public Action EventValue => Event;
			public CustomHandler CustomEventValue => CustomEvent;
			public static Action StaticEventValue => StaticEvent;

			public Publisher()
			{ }

			public Publisher(Action readonlyValue)
			{
				readonlyField = readonlyValue;
			}

			public static void ResetStatics()
			{
				StaticEvent = null;
			}
		}

		public class StaticPublisherBase
		{
			public static event Action BaseStaticEvent;

			public static Action BaseStaticEventValue => BaseStaticEvent;

			public static void ResetBaseStatics()
			{
				BaseStaticEvent = null;
			}
		}

		public class StaticPublisherDerived : StaticPublisherBase
		{
			public static event Action DerivedStaticEvent;

			public static Action DerivedStaticEventValue => DerivedStaticEvent;

			public static void ResetDerivedStatics()
			{
				DerivedStaticEvent = null;
			}
		}

		public class GenericPublisher<T>
		{
			public static event Action GenericStaticEvent;

			public static Action GenericStaticEventValue => GenericStaticEvent;

			public static void ResetStatics()
			{
				GenericStaticEvent = null;
			}
		}

		public class SubscriberBase
		{
			public void BaseHandler()
			{ }

			public static void BaseStaticHandler()
			{ }
		}

		public class Subscriber : SubscriberBase
		{
			public void Handler()
			{ }

			public void CustomHandlerMethod(int value)
			{ }

			public static void StaticHandler()
			{ }

			public void SubscribeLambdaCapturingThis(Publisher publisher)
			{
				publisher.Event += () => Handler();
			}

			public void SubscribeLambdaCapturingLocal(Publisher publisher)
			{
				Subscriber self = this;
				publisher.Event += () => self.Handler();
			}

			public void SubscribeLambdaCapturingLocalAndThis(Publisher publisher)
			{
				int value = 1;
				publisher.Event += () => CustomHandlerMethod(value);
			}

			public void SubscribeLambdaCapturingNothing(Publisher publisher)
			{
				publisher.Event += () => StaticHandler();
			}

			public void SubscribeAnonymousMethod(Publisher publisher)
			{
				publisher.Event += delegate { Handler(); };
			}

			public void SubscribeLocalFunction(Publisher publisher)
			{
				void Local()
				{
					Handler();
				}

				publisher.Event += Local;
			}

			public static void SubscribeStaticLambda(Publisher publisher)
			{
				publisher.Event += () => StaticHandler();
			}
		}

		[SetUp]
		[TearDown]
		public void ResetStatics()
		{
			Publisher.ResetStatics();
			StaticPublisherBase.ResetBaseStatics();
			StaticPublisherDerived.ResetDerivedStatics();
			GenericPublisher<int>.ResetStatics();
		}

		[Test]
		public void InstanceSource_InstanceTarget_RemovesNamedMethods()
		{
			Publisher publisher = new Publisher();
			Subscriber subscriber = new Subscriber();
			Subscriber other = new Subscriber();

			publisher.Event += subscriber.Handler;
			publisher.Event += other.Handler;
			publisher.Event += subscriber.Handler;
			publisher.CustomEvent += subscriber.CustomHandlerMethod;
			publisher.Property = subscriber.Handler;

			publisher.PurgeDelegatesOf(subscriber);

			Assert.That(Targets(publisher.EventValue), Is.EqualTo(new object[] { other }));
			Assert.IsNull(publisher.CustomEventValue);
			Assert.IsNull(publisher.Property);
		}

		[Test]
		public void InstanceSource_PreservesOrderOfRemainingHandlers()
		{
			Publisher publisher = new Publisher();
			Subscriber subscriber = new Subscriber();
			Subscriber first = new Subscriber();
			Subscriber second = new Subscriber();

			publisher.Event += subscriber.Handler;
			publisher.Event += first.Handler;
			publisher.Event += subscriber.Handler;
			publisher.Event += second.Handler;
			publisher.Event += subscriber.Handler;

			publisher.PurgeDelegatesOf(subscriber);

			Assert.That(Targets(publisher.EventValue), Is.EqualTo(new object[] { first, second }));
		}

		[Test]
		public void InstanceSource_WalksTypeHierarchy()
		{
			Publisher publisher = new Publisher();
			Subscriber subscriber = new Subscriber();

			publisher.BaseEvent += subscriber.Handler;
			publisher.BasePrivateField = subscriber.Handler;

			publisher.PurgeDelegatesOf(subscriber);

			Assert.IsNull(publisher.BaseEventValue);
			Assert.IsNull(publisher.BasePrivateField);
		}

		[Test]
		public void InstanceTarget_MethodDeclaredOnTargetBaseType_IsRemoved()
		{
			Publisher publisher = new Publisher();
			Subscriber subscriber = new Subscriber();

			publisher.Event += subscriber.BaseHandler;

			publisher.PurgeDelegatesOf(subscriber);

			Assert.IsNull(publisher.EventValue);
		}

		[Test]
		public void InstanceSource_LeavesStaticFieldsUntouched()
		{
			Publisher publisher = new Publisher();
			Subscriber subscriber = new Subscriber();

			Publisher.StaticEvent += subscriber.Handler;

			publisher.PurgeDelegatesOf(subscriber);

			Assert.That(Targets(Publisher.StaticEventValue), Is.EqualTo(new object[] { subscriber }));
		}

		[Test]
		public void InstanceSource_StaticTarget_RemovesOnlyMethodsDeclaredOnThatType()
		{
			Publisher publisher = new Publisher();
			Subscriber subscriber = new Subscriber();

			publisher.Event += Subscriber.StaticHandler;
			publisher.Event += SubscriberBase.BaseStaticHandler;
			publisher.Event += subscriber.Handler;

			publisher.PurgeDelegatesOf(typeof(Subscriber));

			Assert.That(MethodNames(publisher.EventValue), Is.EqualTo(new[] { nameof(SubscriberBase.BaseStaticHandler), nameof(Subscriber.Handler) }));

			publisher.PurgeDelegatesOf(typeof(SubscriberBase));

			Assert.That(MethodNames(publisher.EventValue), Is.EqualTo(new[] { nameof(Subscriber.Handler) }));
		}

		[Test]
		public void StaticSource_InstanceTarget_RemovesNamedMethods()
		{
			Subscriber subscriber = new Subscriber();
			Subscriber other = new Subscriber();

			StaticPublisherDerived.DerivedStaticEvent += subscriber.Handler;
			StaticPublisherDerived.DerivedStaticEvent += other.Handler;

			typeof(StaticPublisherDerived).PurgeDelegatesOf(subscriber);

			Assert.That(Targets(StaticPublisherDerived.DerivedStaticEventValue), Is.EqualTo(new object[] { other }));
		}

		[Test]
		public void StaticSource_StaticTarget_RemovesNamedMethods()
		{
			Subscriber subscriber = new Subscriber();

			StaticPublisherDerived.DerivedStaticEvent += Subscriber.StaticHandler;
			StaticPublisherDerived.DerivedStaticEvent += subscriber.Handler;

			typeof(StaticPublisherDerived).PurgeDelegatesOf(typeof(Subscriber));

			Assert.That(Targets(StaticPublisherDerived.DerivedStaticEventValue), Is.EqualTo(new object[] { subscriber }));
		}

		[Test]
		public void StaticSource_OnlyConsidersFieldsDeclaredOnThatType()
		{
			Subscriber subscriber = new Subscriber();

			StaticPublisherBase.BaseStaticEvent += subscriber.Handler;

			typeof(StaticPublisherDerived).PurgeDelegatesOf(subscriber);

			Assert.That(Targets(StaticPublisherBase.BaseStaticEventValue), Is.EqualTo(new object[] { subscriber }));

			typeof(StaticPublisherBase).PurgeDelegatesOf(subscriber);

			Assert.IsNull(StaticPublisherBase.BaseStaticEventValue);
		}

		[Test]
		public void StaticSource_ClosedGenericType_IsPurged()
		{
			Subscriber subscriber = new Subscriber();

			GenericPublisher<int>.GenericStaticEvent += subscriber.Handler;

			typeof(GenericPublisher<int>).PurgeDelegatesOf(subscriber);

			Assert.IsNull(GenericPublisher<int>.GenericStaticEventValue);
		}

		[Test]
		public void StaticSource_OpenGenericType_Throws()
		{
			Assert.Throws<ArgumentException>(() => typeof(GenericPublisher<>).PurgeDelegatesOf(new Subscriber()));
		}

		[Test]
		public void CompilerGeneratedHandlers_AreNeverRemoved()
		{
			Publisher publisher = new Publisher();
			Subscriber subscriber = new Subscriber();

			subscriber.SubscribeLambdaCapturingThis(publisher);
			subscriber.SubscribeLambdaCapturingLocal(publisher);
			subscriber.SubscribeLambdaCapturingLocalAndThis(publisher);
			subscriber.SubscribeLambdaCapturingNothing(publisher);
			subscriber.SubscribeAnonymousMethod(publisher);
			subscriber.SubscribeLocalFunction(publisher);
			Subscriber.SubscribeStaticLambda(publisher);
			publisher.Event += subscriber.Handler;

			// Sanity check: some of these are bound directly to the subscriber, so only the exclusion of compiler-generated methods keeps them.
			Assert.That(Targets(publisher.EventValue).Count(t => ReferenceEquals(t, subscriber)), Is.GreaterThanOrEqualTo(3));

			publisher.PurgeDelegatesOf(subscriber);
			publisher.PurgeDelegatesOf(typeof(Subscriber));

			Assert.That(publisher.EventValue.GetInvocationList(), Has.Length.EqualTo(7));
			Assert.That(MethodNames(publisher.EventValue), Has.No.Member(nameof(Subscriber.Handler)));
		}

		[Test]
		public void ReadonlyFields_AreSkipped()
		{
			Subscriber subscriber = new Subscriber();
			Publisher publisher = new Publisher(subscriber.Handler);

			publisher.PurgeDelegatesOf(subscriber);

			Assert.That(Targets(publisher.readonlyField), Is.EqualTo(new object[] { subscriber }));
		}

		[Test]
		public void FieldWithoutMatches_IsNotReassigned()
		{
			Publisher publisher = new Publisher();
			Subscriber subscriber = new Subscriber();
			Subscriber other = new Subscriber();

			publisher.Event += other.Handler;
			publisher.Event += Subscriber.StaticHandler;
			Action before = publisher.EventValue;

			publisher.PurgeDelegatesOf(subscriber);

			Assert.AreSame(before, publisher.EventValue);
		}

		[Test]
		public void NullArguments_Throw()
		{
			Assert.Throws<ArgumentNullException>(() => ((object)null).PurgeDelegatesOf(new Subscriber()));
			Assert.Throws<ArgumentNullException>(() => new Publisher().PurgeDelegatesOf(null));
		}

		private static object[] Targets(Delegate del)
		{
			return (del != null) ? del.GetInvocationList().Select(d => d.Target).ToArray() : new object[0];
		}

		private static string[] MethodNames(Delegate del)
		{
			return (del != null) ? del.GetInvocationList().Select(d => d.Method.Name).ToArray() : new string[0];
		}
	}
}
