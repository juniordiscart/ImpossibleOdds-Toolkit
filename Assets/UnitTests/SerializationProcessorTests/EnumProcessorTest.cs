using System;
using System.Collections.Generic;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Enums are written as their underlying value, or as their name or alias when the alias feature is set and the enum prefers a string.
	/// They are read from names, aliases and numbers. Every value that is written can be read back, but data that doesn't fit the enum throws.
	/// </summary>
	public class EnumProcessorTest
	{
		public enum Position : byte
		{
			None,
			First,
			Second
		}

		public enum Plain
		{
			Easy = 1,
			Normal = 2,
			Hard = 3
		}

		[JsonEnumString]
		public enum Named
		{
			First,

			[JsonEnumAlias("second-value")]
			Second
		}

		[Flags, JsonEnumString]
		public enum Modifiers
		{
			None = 0,

			[JsonEnumAlias("Mod1")]
			Modifier1 = 1 << 0,

			[JsonEnumAlias("Mod2")]
			Modifier2 = 1 << 1,

			Modifier3 = 1 << 2,

			[JsonEnumAlias("All")]
			AllModifiersActive = Modifier1 | Modifier2 | Modifier3
		}

		private static EnumProcessor CreateProcessor(bool aliases)
		{
			return new EnumProcessor
			{
				AliasFeature = aliases ? new EnumAliasFeature<JsonEnumStringAttribute, JsonEnumAliasAttribute>() : null
			};
		}

		/// <summary>
		/// The underlying value of an enum is processed further, so the definition needs the processors for it.
		/// </summary>
		private static TestSerializationDefinition CreateDefinition(params Type[] supportedTypes)
		{
			TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>(supportedTypes));
			definition.SetProcessors(new IProcessor[] { new ExactMatchProcessor(), new PrimitiveTypeProcessor() });
			return definition;
		}

		private static object Serialize(bool aliases, object value, params Type[] supportedTypes)
		{
			return CreateProcessor(aliases).SerializeValue(CreateDefinition(supportedTypes), value);
		}

		private static object Deserialize(bool aliases, Type targetType, object data)
		{
			return CreateProcessor(aliases).DeserializeValue(CreateDefinition(typeof(string), typeof(int)), targetType, data);
		}

		private static void AssertThrows(bool aliases, Type targetType, object data, string message = null)
		{
			EnumProcessor processor = CreateProcessor(aliases);
			SerializationContext context = new SerializationContext(CreateDefinition(typeof(string), typeof(int)));
			Assert.Throws<SerializationException>(() => processor.TryDeserialize(targetType, data, context, out _), message ?? $"'{data}' into {targetType.Name}, aliases: {aliases}");
		}

		#region Serialization
		[Test]
		public void UnderlyingValueIsWritten([Values(false, true)] bool aliases)
		{
			// An enum without the string marking is written as a number, also with the alias feature.
			Assert.AreEqual(3, Serialize(aliases, Plain.Hard, typeof(int), typeof(string)));
			Assert.AreEqual((byte)2, Serialize(aliases, Position.Second, typeof(byte), typeof(int)));
		}

		[Test]
		public void UnderlyingValueIsConvertedToASupportedType()
		{
			Assert.AreEqual(2, Serialize(false, Position.Second, typeof(int)), "A byte widens to an int.");
			Assert.AreEqual("2", Serialize(false, Position.Second, typeof(string)), "Without a numeric type, it is written as a number in text.");
		}

		[Test]
		public void UnderlyingValueThatCantBeWrittenThrows()
		{
			EnumProcessor processor = CreateProcessor(false);

			Assert.Throws<SerializationException>(() => processor.TrySerialize(Plain.Hard, new SerializationContext(CreateDefinition(typeof(byte))), out _), "An int can't be written as a byte without losing values.");
		}

		[Test]
		public void NameOrAliasIsWrittenWithTheAliasFeature()
		{
			Assert.AreEqual("First", Serialize(true, Named.First, typeof(string), typeof(int)));
			Assert.AreEqual("second-value", Serialize(true, Named.Second, typeof(string), typeof(int)));
			Assert.AreEqual("All", Serialize(true, Modifiers.AllModifiersActive, typeof(string), typeof(int)));
		}

		[Test]
		public void CombinationOfFlagsIsWrittenWithTheirAliases()
		{
			Assert.AreEqual("Mod1, Modifier3", Serialize(true, Modifiers.Modifier1 | Modifiers.Modifier3, typeof(string), typeof(int)));
		}

		[Test]
		public void StringMarkingIsIgnoredWithoutTheAliasFeatureOrStringSupport()
		{
			Assert.AreEqual(1, Serialize(false, Named.Second, typeof(string), typeof(int)));
			Assert.AreEqual(1, Serialize(true, Named.Second, typeof(int)));
		}

		[Test]
		public void UndefinedValuesRoundTrip([Values(false, true)] bool aliases)
		{
			Assert.AreEqual((Plain)42, Deserialize(aliases, typeof(Plain), Serialize(aliases, (Plain)42, typeof(int), typeof(string))));
			Assert.AreEqual((Named)42, Deserialize(aliases, typeof(Named), Serialize(aliases, (Named)42, typeof(int), typeof(string))));
		}
		#endregion

		#region Deserialization
		[Test]
		public void NamesAreRead([Values(false, true)] bool aliases)
		{
			Assert.AreEqual(Plain.Easy, Deserialize(aliases, typeof(Plain), "Easy"));
			Assert.AreEqual(Named.Second, Deserialize(aliases, typeof(Named), "Second"), "The original name is still read when it has an alias.");
		}

		[Test]
		public void AliasesAreReadWithTheAliasFeature()
		{
			Assert.AreEqual(Named.Second, Deserialize(true, typeof(Named), "second-value"));
			Assert.AreEqual(Modifiers.AllModifiersActive, Deserialize(true, typeof(Modifiers), "All"));
			AssertThrows(false, typeof(Named), "second-value");
		}

		[Test]
		public void NamesAreCaseSensitive([Values(false, true)] bool aliases)
		{
			AssertThrows(aliases, typeof(Plain), "easy");
			AssertThrows(aliases, typeof(Named), "second");
		}

		[Test]
		public void AliasesAreCaseSensitive()
		{
			AssertThrows(true, typeof(Named), "SECOND-VALUE");
		}

		[TestCase(1, Plain.Easy)]
		[TestCase(42L, (Plain)42)]
		[TestCase(-1, (Plain)(-1))]
		[TestCase("3", Plain.Hard)]
		[TestCase("42", (Plain)42)]
		public void NumbersAreReadEvenWhenUndefined(object data, Plain expected)
		{
			Assert.AreEqual(expected, Deserialize(false, typeof(Plain), data));
			Assert.AreEqual(expected, Deserialize(true, typeof(Plain), data));
		}

		[Test]
		public void NumberAtTheEdgeOfTheUnderlyingTypeIsRead()
		{
			Assert.AreEqual((Position)255, Deserialize(false, typeof(Position), 255));
			Assert.AreEqual((Position)255, Deserialize(false, typeof(Position), "255"));
		}

		[TestCase(300)]
		[TestCase(-1)]
		[TestCase(300L)]
		[TestCase("300")]
		[TestCase("-1")]
		public void NumberThatDoesntFitTheUnderlyingTypeThrows(object data)
		{
			// Rather than cutting it off, e.g. 300 into 44.
			AssertThrows(false, typeof(Position), data);
			AssertThrows(true, typeof(Position), data);
		}

		[Test]
		public void EmptyStringThrows([Values(false, true)] bool aliases)
		{
			AssertThrows(aliases, typeof(Plain), string.Empty);
			AssertThrows(aliases, typeof(Named), string.Empty);
		}

		[TestCase("Easy, Hard")]
		[TestCase("Easy,Hard")]
		[TestCase("1, 2")]
		public void CombinationOfNonFlagsValuesThrows(string data)
		{
			AssertThrows(false, typeof(Plain), data);
			AssertThrows(true, typeof(Plain), data);
		}

		[Test]
		public void CombinationOfFlagsIsRead()
		{
			Assert.AreEqual(Modifiers.Modifier1 | Modifiers.Modifier2, Deserialize(false, typeof(Modifiers), "Modifier1, Modifier2"));
			Assert.AreEqual(Modifiers.Modifier1 | Modifiers.Modifier2, Deserialize(true, typeof(Modifiers), "Mod1, Modifier2"));
			Assert.AreEqual(Modifiers.AllModifiersActive, Deserialize(true, typeof(Modifiers), "Mod1, Mod2, Modifier3"));
			Assert.AreEqual((Modifiers)64, Deserialize(false, typeof(Modifiers), 64));
		}

		[Test]
		public void UnknownNameInACombinationThrows()
		{
			AssertThrows(false, typeof(Modifiers), "Mod1, Mod2", "Aliases aren't known without the alias feature.");
			AssertThrows(true, typeof(Modifiers), "Mod1, Mod3");
		}

		[Test]
		public void DataThatIsntANameOrAWholeNumberIsNotAccepted()
		{
			EnumProcessor processor = CreateProcessor(true);
			SerializationContext context = new SerializationContext(CreateDefinition(typeof(string), typeof(int)));

			Assert.IsFalse(processor.TryDeserialize(typeof(Plain), 1.5, context, out _));
			Assert.IsFalse(processor.TryDeserialize(typeof(Plain), 1f, context, out _), "A floating point number isn't an integral type, even when whole.");
			Assert.IsFalse(processor.TryDeserialize(typeof(Plain), 'A', context, out _), "A char holds a character, not a number, so it isn't read as the character's code.");
			Assert.IsFalse(processor.TryDeserialize(typeof(Plain), null, context, out _), "Null is left to the null value processor.");
			Assert.IsFalse(processor.TryDeserialize(typeof(int), 1, context, out _), "Only enum targets are accepted.");
		}

		[Test]
		public void CharIntoAnEnumThrowsASerializationException()
		{
			// Through the serializer, no processor accepts it.
			SerializationContext context = new SerializationContext(new JsonSerializationDefinition());
			Assert.Throws<SerializationException>(() => Serializer.Deserialize(typeof(Plain), 'A', context));
			Assert.Throws<SerializationException>(() => Serializer.Deserialize(typeof(Plain), '\u0001', context));
		}
		#endregion

		[Test]
		public void AnInvalidFormatIsRejectedWithTheValue()
		{
			EnumProcessor processor = new EnumProcessor();

			ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() => processor.Format = "Q");
			Assert.AreEqual("value", exception.ParamName);
			Assert.AreEqual("Q", exception.ActualValue);
			Assert.AreEqual("G", processor.Format, "The format is left unchanged.");
		}
	}
}
