using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
	/// <summary>
	/// Tests the processors for Unity's primitive types directly, in both processing methods.
	/// The null components through JSON are covered by <see cref="JsonUnityTypeNullTest"/>.
	/// </summary>
	public class UnityPrimitiveProcessorTest
	{
		public class ProcessorCase
		{
			public string Name;
			public Func<ISequenceSerializationConfiguration, ILookupSerializationConfiguration, PrimitiveProcessingMethod, IUnityPrimitiveSwitchProcessor> CreateProcessor;
			public object Value;

			/// <summary>
			/// The components of the value, in the order of the sequence, and named by the keys of the lookup.
			/// </summary>
			public double[] Components;
			public string[] Keys;

			/// <summary>
			/// A Unity type of the same size, which the data must not be deserialized into.
			/// </summary>
			public Type OtherType;

			public override string ToString() => Name;
		}

		private static ProcessorCase Case<T>(Func<ISequenceSerializationConfiguration, ILookupSerializationConfiguration, PrimitiveProcessingMethod, IUnityPrimitiveSwitchProcessor> createProcessor, T value, double[] components, string[] keys, Type otherType)
		{
			return new ProcessorCase { Name = typeof(T).Name, CreateProcessor = createProcessor, Value = value, Components = components, Keys = keys, OtherType = otherType };
		}

		private static readonly string[] XY = { "x", "y" };
		private static readonly string[] XYZ = { "x", "y", "z" };
		private static readonly string[] XYZW = { "x", "y", "z", "w" };
		private static readonly string[] RGBA = { "r", "g", "b", "a" };

		private static IEnumerable<ProcessorCase> Cases => new[]
		{
			Case((s, l, m) => new Vector2Processor(s, l, m), new Vector2(1.5f, -2.25f), new[] { 1.5, -2.25 }, XY, typeof(Vector2Int)),
			Case((s, l, m) => new Vector2IntProcessor(s, l, m), new Vector2Int(3, -4), new[] { 3.0, -4.0 }, XY, typeof(Vector2)),
			Case((s, l, m) => new Vector3Processor(s, l, m), new Vector3(1.5f, -2.25f, 8f), new[] { 1.5, -2.25, 8.0 }, XYZ, typeof(Vector3Int)),
			Case((s, l, m) => new Vector3IntProcessor(s, l, m), new Vector3Int(3, -4, 5), new[] { 3.0, -4.0, 5.0 }, XYZ, typeof(Vector3)),
			Case((s, l, m) => new Vector4Processor(s, l, m), new Vector4(1.5f, -2.25f, 0.125f, 8f), new[] { 1.5, -2.25, 0.125, 8.0 }, XYZW, typeof(Quaternion)),
			Case((s, l, m) => new QuaternionProcessor(s, l, m), new Quaternion(0.125f, 0.25f, 0.5f, 0.75f), new[] { 0.125, 0.25, 0.5, 0.75 }, XYZW, typeof(Vector4)),
			Case((s, l, m) => new ColorProcessor(s, l, m), new Color(0.25f, 0.5f, 0.75f, 1f), new[] { 0.25, 0.5, 0.75, 1.0 }, RGBA, typeof(Color32)),
			Case((s, l, m) => new Color32Processor(s, l, m), new Color32(10, 20, 30, 255), new[] { 10.0, 20.0, 30.0, 255.0 }, RGBA, typeof(Color))
		};

		private static IEnumerable<PrimitiveProcessingMethod> Methods => new[] { PrimitiveProcessingMethod.Sequence, PrimitiveProcessingMethod.Lookup };

		private static IUnityPrimitiveSwitchProcessor Create(ProcessorCase testCase, PrimitiveProcessingMethod method)
		{
			return testCase.CreateProcessor(new JsonSequenceConfiguration(), new JsonLookupConfiguration(), method);
		}

		private static SerializationContext JsonContext => new SerializationContext(new JsonSerializationDefinition());

		/// <summary>
		/// The checks are public on the switch processors, but not part of an interface.
		/// </summary>
		private static bool CanSerialize(IUnityPrimitiveSwitchProcessor processor, object value, ISerializationDefinition definition)
		{
			return Invoke(processor, "CanSerialize", new[] { typeof(object), typeof(ISerializationDefinition) }, value, definition);
		}

		private static bool CanDeserialize(IUnityPrimitiveSwitchProcessor processor, Type targetType, object data, ISerializationDefinition definition)
		{
			return Invoke(processor, "CanDeserialize", new[] { typeof(Type), typeof(object), typeof(ISerializationDefinition) }, targetType, data, definition);
		}

		private static bool Invoke(IUnityPrimitiveSwitchProcessor processor, string methodName, Type[] parameterTypes, params object[] arguments)
		{
			try
			{
				return (bool)processor.GetType().GetMethod(methodName, parameterTypes).Invoke(processor, arguments);
			}
			catch (TargetInvocationException e)
			{
				ExceptionDispatchInfo.Capture(e.InnerException).Throw();
				throw;
			}
		}

		private static object Serialize(IUnityPrimitiveSwitchProcessor processor, object value)
		{
			return ((ISerializationProcessor)processor).SerializeValue(new JsonSerializationDefinition(), value);
		}

		private static bool TryDeserialize(IUnityPrimitiveSwitchProcessor processor, Type targetType, object data, out object result)
		{
			return ((IDeserializationProcessor)processor).TryDeserialize(targetType, data, JsonContext, out result);
		}

		/// <summary>
		/// The data as the JSON reader gives it: whole numbers as long, others as double.
		/// </summary>
		private static object ReaderValue(double component)
		{
			return (Math.Floor(component) == component) ? (object)(long)component : component;
		}

		private static List<object> SequenceData(ProcessorCase testCase)
		{
			return testCase.Components.Select(ReaderValue).ToList();
		}

		private static Dictionary<string, object> LookupData(ProcessorCase testCase)
		{
			Dictionary<string, object> data = new Dictionary<string, object>();
			for (int i = 0; i < testCase.Keys.Length; ++i)
			{
				data[testCase.Keys[i]] = ReaderValue(testCase.Components[i]);
			}

			return data;
		}

		private static object Data(ProcessorCase testCase, PrimitiveProcessingMethod method)
		{
			return (method == PrimitiveProcessingMethod.Sequence) ? SequenceData(testCase) : (object)LookupData(testCase);
		}

		[Test]
		public void ConstructorsRejectNull()
		{
			Assert.Throws<ArgumentNullException>(() => new Vector3SequenceProcessor(null));
			Assert.Throws<ArgumentNullException>(() => new Vector3LookupProcessor(null));
			Assert.Throws<ArgumentNullException>(() => new Vector3Processor(null, new Vector3LookupProcessor(new JsonLookupConfiguration()), PrimitiveProcessingMethod.Sequence));
			Assert.Throws<ArgumentNullException>(() => new Vector3Processor(new Vector3SequenceProcessor(new JsonSequenceConfiguration()), null, PrimitiveProcessingMethod.Sequence));
		}

		[Test]
		public void SequenceHoldsTheComponentsInOrder([ValueSource(nameof(Cases))] ProcessorCase testCase)
		{
			object serialized = Serialize(Create(testCase, PrimitiveProcessingMethod.Sequence), testCase.Value);

			Assert.IsInstanceOf<List<object>>(serialized);
			CollectionAssert.AreEqual(testCase.Components, ((IList)serialized).Cast<object>().Select(Convert.ToDouble));
		}

		[Test]
		public void LookupHoldsTheComponentsByName([ValueSource(nameof(Cases))] ProcessorCase testCase)
		{
			object serialized = Serialize(Create(testCase, PrimitiveProcessingMethod.Lookup), testCase.Value);

			Assert.IsInstanceOf<Dictionary<string, object>>(serialized);
			Dictionary<string, object> lookup = (Dictionary<string, object>)serialized;
			CollectionAssert.AreEquivalent(testCase.Keys, lookup.Keys);
			for (int i = 0; i < testCase.Keys.Length; ++i)
			{
				Assert.AreEqual(testCase.Components[i], Convert.ToDouble(lookup[testCase.Keys[i]]), $"Component '{testCase.Keys[i]}'");
			}
		}

		[Test]
		public void FixedSizeSequenceHoldsTheComponentsInOrder([ValueSource(nameof(Cases))] ProcessorCase testCase)
		{
			// E.g. the Photon WebRPC body definition, which creates arrays because Photon can't send lists. The sequence is filled by index rather than appended to.
			ISequenceSerializationConfiguration fixedSize = new SequenceSerializationConfiguration<JsonArrayAttribute, JsonIndexAttribute>(capacity => new object[capacity]);
			IUnityPrimitiveSwitchProcessor processor = testCase.CreateProcessor(fixedSize, new JsonLookupConfiguration(), PrimitiveProcessingMethod.Sequence);

			object serialized = Serialize(processor, testCase.Value);

			Assert.IsInstanceOf<object[]>(serialized);
			CollectionAssert.AreEqual(testCase.Components, ((IList)serialized).Cast<object>().Select(Convert.ToDouble));
			Assert.IsTrue(TryDeserialize(processor, testCase.Value.GetType(), serialized, out object result));
			Assert.AreEqual(testCase.Value, result);
		}

		[Test]
		public void RoundTrips([ValueSource(nameof(Cases))] ProcessorCase testCase, [ValueSource(nameof(Methods))] PrimitiveProcessingMethod method)
		{
			IUnityPrimitiveSwitchProcessor processor = Create(testCase, method);

			Assert.IsTrue(TryDeserialize(processor, testCase.Value.GetType(), Serialize(processor, testCase.Value), out object result));
			Assert.AreEqual(testCase.Value, result);
		}

		[Test]
		public void ReadsTheNumbersTheJsonReaderGives([ValueSource(nameof(Cases))] ProcessorCase testCase, [ValueSource(nameof(Methods))] PrimitiveProcessingMethod method)
		{
			Assert.IsTrue(TryDeserialize(Create(testCase, method), testCase.Value.GetType(), Data(testCase, method), out object result));
			Assert.AreEqual(testCase.Value, result);
		}

		[Test]
		public void OtherValuesAreNotAccepted([ValueSource(nameof(Cases))] ProcessorCase testCase, [ValueSource(nameof(Methods))] PrimitiveProcessingMethod method)
		{
			IUnityPrimitiveSwitchProcessor processor = Create(testCase, method);
			ISerializationDefinition definition = new JsonSerializationDefinition();

			Assert.IsTrue(CanSerialize(processor, testCase.Value, definition));
			Assert.IsFalse(CanSerialize(processor, null, definition));
			Assert.IsFalse(CanSerialize(processor, "text", definition));
			Assert.IsFalse(CanSerialize(processor, Activator.CreateInstance(testCase.OtherType), definition));
		}

		[Test]
		public void DataForAnotherTypeIsNotAccepted([ValueSource(nameof(Cases))] ProcessorCase testCase, [ValueSource(nameof(Methods))] PrimitiveProcessingMethod method)
		{
			IUnityPrimitiveSwitchProcessor processor = Create(testCase, method);
			Type nullableType = typeof(Nullable<>).MakeGenericType(testCase.Value.GetType());

			Assert.IsFalse(TryDeserialize(processor, testCase.OtherType, Data(testCase, method), out _), "The exact type is required, to avoid implicit conversions between Unity types.");
			Assert.IsFalse(TryDeserialize(processor, nullableType, Data(testCase, method), out _), "The serializer unwraps nullable types before the processor is asked.");
			Assert.IsFalse(TryDeserialize(processor, typeof(object), Data(testCase, method), out _));
		}

		[Test]
		public void SequenceOfAnotherSizeIsNotAccepted([ValueSource(nameof(Cases))] ProcessorCase testCase)
		{
			IUnityPrimitiveSwitchProcessor processor = Create(testCase, PrimitiveProcessingMethod.Sequence);
			List<object> shorter = SequenceData(testCase);
			shorter.RemoveAt(shorter.Count - 1);
			List<object> longer = SequenceData(testCase);
			longer.Add(1L);

			Assert.IsFalse(TryDeserialize(processor, testCase.Value.GetType(), shorter, out _));
			Assert.IsFalse(TryDeserialize(processor, testCase.Value.GetType(), longer, out _));
			Assert.IsFalse(TryDeserialize(processor, testCase.Value.GetType(), LookupData(testCase), out _), "A lookup isn't accepted in the sequence method.");
			Assert.IsFalse(TryDeserialize(processor, testCase.Value.GetType(), null, out _));
		}

		[Test]
		public void LookupWithoutAllKeysIsNotAccepted([ValueSource(nameof(Cases))] ProcessorCase testCase)
		{
			IUnityPrimitiveSwitchProcessor processor = Create(testCase, PrimitiveProcessingMethod.Lookup);
			Dictionary<string, object> missingKey = LookupData(testCase);
			missingKey.Remove(testCase.Keys[testCase.Keys.Length - 1]);
			Dictionary<string, object> extraKey = LookupData(testCase);
			extraKey["extra"] = 1L;

			Assert.IsFalse(TryDeserialize(processor, testCase.Value.GetType(), missingKey, out _));
			Assert.IsTrue(TryDeserialize(processor, testCase.Value.GetType(), extraKey, out object result), "Other keys are ignored.");
			Assert.AreEqual(testCase.Value, result);
			Assert.IsFalse(TryDeserialize(processor, testCase.Value.GetType(), SequenceData(testCase), out _), "A sequence isn't accepted in the lookup method.");
		}

		[Test]
		public void ProcessingMethodCanBeChanged([ValueSource(nameof(Cases))] ProcessorCase testCase)
		{
			IUnityPrimitiveSwitchProcessor processor = Create(testCase, PrimitiveProcessingMethod.Sequence);
			Assert.IsInstanceOf<IList>(Serialize(processor, testCase.Value));

			processor.ProcessingMethod = PrimitiveProcessingMethod.Lookup;
			Assert.IsInstanceOf<IDictionary>(Serialize(processor, testCase.Value));
		}

		[Test]
		public void UnknownProcessingMethodHandlesNothing([ValueSource(nameof(Cases))] ProcessorCase testCase)
		{
			IUnityPrimitiveSwitchProcessor processor = Create(testCase, (PrimitiveProcessingMethod)99);
			ISerializationDefinition definition = new JsonSerializationDefinition();

			Assert.IsFalse(((ISerializationProcessor)processor).TrySerialize(testCase.Value, JsonContext, out _));
			Assert.IsFalse(TryDeserialize(processor, testCase.Value.GetType(), SequenceData(testCase), out _));
			Assert.IsFalse(CanSerialize(processor, testCase.Value, definition));
			Assert.IsFalse(CanDeserialize(processor, testCase.Value.GetType(), SequenceData(testCase), definition));
		}

		[Test]
		public void ComponentThatIsNotANumberThrowsASerializationException([ValueSource(nameof(Cases))] ProcessorCase testCase, [ValueSource(nameof(Methods))] PrimitiveProcessingMethod method)
		{
			IUnityPrimitiveSwitchProcessor processor = Create(testCase, method);
			object data = Data(testCase, method);
			if (data is IList sequence)
			{
				sequence[0] = "abc";
			}
			else
			{
				((IDictionary)data)[testCase.Keys[0]] = "abc";
			}

			Assert.Throws<SerializationException>(() => TryDeserialize(processor, testCase.Value.GetType(), data, out _));
		}

		private static TestCaseData OutOfRange(Func<ISequenceSerializationConfiguration, ILookupSerializationConfiguration, PrimitiveProcessingMethod, IUnityPrimitiveSwitchProcessor> createProcessor, Type targetType, string name, params object[] components)
		{
			return new TestCaseData(createProcessor, targetType, components.ToList()).SetName($"{nameof(ComponentOutOfRangeThrowsASerializationException)}({targetType.Name}, {name})");
		}

		private static IEnumerable<TestCaseData> OutOfRangeComponents => new[]
		{
			OutOfRange((s, l, m) => new Vector2IntProcessor(s, l, m), typeof(Vector2Int), "above int", 1L << 40, 0L),
			OutOfRange((s, l, m) => new Vector3IntProcessor(s, l, m), typeof(Vector3Int), "below int", 0L, -(1L << 40), 0L),
			OutOfRange((s, l, m) => new Color32Processor(s, l, m), typeof(Color32), "above byte", 0L, 0L, 300L, 0L),
			OutOfRange((s, l, m) => new Color32Processor(s, l, m), typeof(Color32), "below byte", 0L, 0L, 0L, -1L)
		};

		[TestCaseSource(nameof(OutOfRangeComponents))]
		public void ComponentOutOfRangeThrowsASerializationException(Func<ISequenceSerializationConfiguration, ILookupSerializationConfiguration, PrimitiveProcessingMethod, IUnityPrimitiveSwitchProcessor> createProcessor, Type targetType, List<object> data)
		{
			IUnityPrimitiveSwitchProcessor processor = createProcessor(new JsonSequenceConfiguration(), new JsonLookupConfiguration(), PrimitiveProcessingMethod.Sequence);

			Assert.Throws<SerializationException>(() => TryDeserialize(processor, targetType, data, out _));
		}

		private static IEnumerable<ProcessorCase> IntegerCases => Cases.Where(c => (c.Value is Vector2Int) || (c.Value is Vector3Int) || (c.Value is Color32));

		[Test]
		public void IntegerComponentWithAFractionIsRejectedLikeAPlainMember([ValueSource(nameof(IntegerCases))] ProcessorCase testCase, [ValueSource(nameof(Methods))] PrimitiveProcessingMethod method, [Values(1.7, 2.5)] double fraction)
		{
			IUnityPrimitiveSwitchProcessor processor = Create(testCase, method);
			Type componentType = (testCase.Value is Color32) ? typeof(byte) : typeof(int);
			object data = Data(testCase, method);
			if (data is IList sequence)
			{
				sequence[0] = fraction;
			}
			else
			{
				((IDictionary)data)[testCase.Keys[0]] = fraction;
			}

			Assert.Throws<SerializationException>(() => Serializer.Deserialize(componentType, fraction, JsonContext), "A plain member rejects the fraction.");
			Assert.Throws<SerializationException>(() => TryDeserialize(processor, testCase.Value.GetType(), data, out _), "A component rejects it the same way, rather than rounding it.");
		}

		[Test]
		public void IntegerComponentWithAWholeFloatingPointNumberIsAccepted([ValueSource(nameof(IntegerCases))] ProcessorCase testCase, [ValueSource(nameof(Methods))] PrimitiveProcessingMethod method)
		{
			// Some readers give large whole numbers as doubles.
			object data = (method == PrimitiveProcessingMethod.Sequence) ?
				testCase.Components.Select(c => (object)c).ToList() :
				(object)testCase.Keys.Select((key, i) => (key, i)).ToDictionary(pair => pair.key, pair => (object)testCase.Components[pair.i]);

			Assert.IsTrue(TryDeserialize(Create(testCase, method), testCase.Value.GetType(), data, out object result));
			Assert.AreEqual(testCase.Value, result);
		}

		[Test]
		public void ComponentsAreConvertedToTheElementTypeOfATypedSequence()
		{
			ISequenceSerializationConfiguration configuration = new SequenceSerializationConfiguration<JsonArrayAttribute, JsonIndexAttribute>(capacity => new List<string>(capacity));
			Vector2SequenceProcessor processor = new Vector2SequenceProcessor(configuration);

			object serialized = processor.SerializeValue(new JsonSerializationDefinition(), new Vector2(1.5f, 2f));

			Assert.IsInstanceOf<List<string>>(serialized);
			CollectionAssert.AreEqual(new[] { "1.5", "2" }, (IList)serialized);
		}

		[Test]
		public void ComponentsAreConvertedToTheValueTypeOfATypedLookup()
		{
			ILookupSerializationConfiguration configuration = new LookupSerializationConfiguration<JsonObjectAttribute, JsonFieldAttribute>(capacity => new Dictionary<string, string>(capacity));
			Vector2LookupProcessor processor = new Vector2LookupProcessor(configuration);

			object serialized = processor.SerializeValue(new JsonSerializationDefinition(), new Vector2(1.5f, 2f));

			Assert.IsInstanceOf<Dictionary<string, string>>(serialized);
			Dictionary<string, string> lookup = (Dictionary<string, string>)serialized;
			Assert.AreEqual("1.5", lookup["x"]);
			Assert.AreEqual("2", lookup["y"]);
		}

		[Test]
		public void TypedStringLookupRoundTripsInACommaCulture()
		{
			ILookupSerializationConfiguration configuration = new LookupSerializationConfiguration<JsonObjectAttribute, JsonFieldAttribute>(capacity => new Dictionary<string, string>(capacity));
			Vector2LookupProcessor processor = new Vector2LookupProcessor(configuration);
			Vector2 value = new Vector2(1.5f, -2.25f);
			CultureInfo previous = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

				object serialized = processor.SerializeValue(new JsonSerializationDefinition(), value);
				Assert.AreEqual("1.5", ((Dictionary<string, string>)serialized)["x"]);
				Assert.AreEqual(value, processor.DeserializeValue(new JsonSerializationDefinition(), typeof(Vector2), serialized), "The components are read with the invariant culture, which they are written with.");
			}
			finally
			{
				CultureInfo.CurrentCulture = previous;
			}
		}
	}
}
