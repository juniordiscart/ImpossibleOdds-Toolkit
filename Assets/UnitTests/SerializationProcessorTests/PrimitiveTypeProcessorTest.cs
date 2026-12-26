using System;
using System.Collections.Generic;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// A primitive type that the definition doesn't support is converted to one that it does, without losing any value.
	/// </summary>
	public class PrimitiveTypeProcessorTest
	{
		private static readonly PrimitiveTypeProcessor Processor = new PrimitiveTypeProcessor();

		private static TestSerializationDefinition CreateDefinition(params Type[] supportedTypes)
		{
			return new TestSerializationDefinition(new HashSet<Type>(supportedTypes));
		}

		/// <summary>
		/// The minimum and maximum of every primitive type, and a value in between.
		/// </summary>
		private static IEnumerable<TestCaseData> ExtremeValues()
		{
			object[] values =
			{
				false, true,
				byte.MinValue, (byte)42, byte.MaxValue,
				sbyte.MinValue, (sbyte)-1, sbyte.MaxValue,
				char.MinValue, 'A', char.MaxValue,
				ushort.MinValue, (ushort)42, ushort.MaxValue,
				short.MinValue, (short)-1, short.MaxValue,
				uint.MinValue, 42U, uint.MaxValue,
				int.MinValue, -1, int.MaxValue,
				ulong.MinValue, 9007199254740993UL, ulong.MaxValue,
				long.MinValue, 9007199254740993L, long.MaxValue,
				float.MinValue, 0.1f, 16777217f, float.MaxValue, float.Epsilon,
				double.MinValue, 0.1, 1.0 / 3.0, double.MaxValue, double.Epsilon
			};

			foreach (object value in values)
			{
				// Characters are named by their code point, as some of them can't be shown.
				string description = (value is char c) ? $"U+{(int)c:X4}" : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
				yield return new TestCaseData(value).SetName($"{value.GetType().Name}({description})");
			}
		}

		/// <summary>
		/// The supported types of the XML definitions.
		/// </summary>
		private static readonly Type[] XmlTypes = { typeof(byte), typeof(short), typeof(int), typeof(long), typeof(double), typeof(bool), typeof(string), typeof(char) };

		/// <summary>
		/// The supported types of the HTTP definitions.
		/// </summary>
		private static readonly Type[] HttpTypes = { typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(bool), typeof(string) };

		private static void AssertRoundTrips(ISerializationDefinition definition, object value)
		{
			object serialized = Processor.SerializeValue(definition, value);
			Assert.IsTrue(definition.SupportedTypes.Contains(serialized.GetType()), $"Converted to {serialized.GetType().Name}, which isn't supported.");

			object deserialized = Processor.DeserializeValue(definition, value.GetType(), serialized);
			Assert.AreEqual(value.GetType(), deserialized.GetType());
			Assert.AreEqual(value, deserialized, $"Converted to {serialized.GetType().Name} {serialized}.");
		}

		[TestCaseSource(nameof(ExtremeValues))]
		public void RoundTripsWithTheXmlTypes(object value)
		{
			AssertRoundTrips(CreateDefinition(XmlTypes), value);
		}

		[TestCaseSource(nameof(ExtremeValues))]
		public void RoundTripsWithTheHttpTypes(object value)
		{
			AssertRoundTrips(CreateDefinition(HttpTypes), value);
		}

		[TestCaseSource(nameof(ExtremeValues))]
		public void RoundTripsWithOnlyStrings(object value)
		{
			AssertRoundTrips(CreateDefinition(typeof(string)), value);
		}

		[Test]
		public void SupportedTypesAreKept()
		{
			ISerializationDefinition definition = CreateDefinition(typeof(sbyte), typeof(float));
			Assert.AreEqual(typeof(sbyte), Processor.SerializeValue(definition, (sbyte)-1).GetType());
			Assert.AreEqual(typeof(float), Processor.SerializeValue(definition, 0.1f).GetType());
		}

		// Each type is converted to the smallest supported type that holds all of its values.
		[TestCase(typeof(sbyte), typeof(short))]
		[TestCase(typeof(byte), typeof(short))]
		[TestCase(typeof(char), typeof(int))]
		[TestCase(typeof(ushort), typeof(int))]
		[TestCase(typeof(short), typeof(short))]
		[TestCase(typeof(uint), typeof(long))]
		[TestCase(typeof(int), typeof(int))]
		[TestCase(typeof(float), typeof(double))]
		public void ConvertsToAWiderType(Type sourceType, Type expectedType)
		{
			ISerializationDefinition definition = CreateDefinition(typeof(short), typeof(int), typeof(long), typeof(double));
			object value = Convert.ChangeType(1, sourceType);
			Assert.AreEqual(expectedType, Processor.SerializeValue(definition, value).GetType());
		}

		[Test]
		public void TheTargetTypeDoesNotDependOnTheValue()
		{
			ISerializationDefinition definition = CreateDefinition(typeof(char), typeof(short), typeof(int), typeof(long));
			Assert.AreEqual(typeof(short), Processor.SerializeValue(definition, sbyte.MinValue).GetType());
			Assert.AreEqual(typeof(short), Processor.SerializeValue(definition, (sbyte)1).GetType());
			Assert.AreEqual(typeof(short), Processor.SerializeValue(definition, sbyte.MaxValue).GetType());
		}

		[Test]
		public void FloatIsNotUsedForIntegersItCantHoldExactly()
		{
			// A float holds integers exactly up to 2^24, so it can hold 16-bit types, but not 32-bit ones.
			ISerializationDefinition definition = CreateDefinition(typeof(float), typeof(string));
			Assert.AreEqual(typeof(float), Processor.SerializeValue(definition, (short)-1).GetType());
			Assert.AreEqual(typeof(string), Processor.SerializeValue(definition, 16777217).GetType());
		}

		[Test]
		public void DoubleIsNotUsedForIntegersItCantHoldExactly()
		{
			// A double holds integers exactly up to 2^53, so it can hold 32-bit types, but not 64-bit ones.
			ISerializationDefinition definition = CreateDefinition(typeof(double), typeof(string));
			Assert.AreEqual(typeof(double), Processor.SerializeValue(definition, uint.MaxValue).GetType());
			Assert.AreEqual("9007199254740993", Processor.SerializeValue(definition, 9007199254740993L));
			Assert.AreEqual("18446744073709551615", Processor.SerializeValue(definition, ulong.MaxValue));
		}

		[Test]
		public void StringsDontDependOnTheCurrentCulture()
		{
			System.Globalization.CultureInfo previous = System.Globalization.CultureInfo.CurrentCulture;
			try
			{
				System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
				ISerializationDefinition definition = CreateDefinition(typeof(string));
				Assert.AreEqual("0.1", Processor.SerializeValue(definition, 0.1));
				Assert.AreEqual("-1.5", Processor.SerializeValue(definition, -1.5f));
				Assert.AreEqual("1000000", Processor.SerializeValue(definition, 1000000));
			}
			finally
			{
				System.Globalization.CultureInfo.CurrentCulture = previous;
			}
		}

		[Test]
		public void ThrowsRatherThanLosingAValue()
		{
			// No supported type holds all values of the source type, and strings aren't supported either.
			Assert.Throws<SerializationException>(() => Processor.SerializeValue(CreateDefinition(typeof(int)), 1L));
			Assert.Throws<SerializationException>(() => Processor.SerializeValue(CreateDefinition(typeof(float)), 1));
			Assert.Throws<SerializationException>(() => Processor.SerializeValue(CreateDefinition(typeof(double)), 1UL));
			Assert.Throws<SerializationException>(() => Processor.SerializeValue(CreateDefinition(typeof(short)), (ushort)1));
		}

		[Test]
		public void BooleansAreConvertedToNumbers()
		{
			ISerializationDefinition definition = CreateDefinition(typeof(int));
			Assert.AreEqual(1, Processor.SerializeValue(definition, true));
			Assert.AreEqual(0, Processor.SerializeValue(definition, false));
			Assert.AreEqual(true, Processor.DeserializeValue(definition, typeof(bool), 1));
			Assert.AreEqual(false, Processor.DeserializeValue(definition, typeof(bool), 0));
		}
	}
}
