using System;
using System.Collections.Generic;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// How the JsonEnumString and JsonEnumAlias attributes decide the way enums are written to and read from JSON, and that dictionary keys follow the enum rules.
	/// </summary>
	public class JsonEnumValueTest
	{
		public enum Color
		{
			Red,
			Green,
			Blue
		}

		[JsonEnumString]
		public enum Aliased
		{
			First,

			[JsonEnumAlias("second-value")]
			Second
		}

		public enum Small : byte
		{
			A,
			B
		}

		[Flags]
		public enum Permissions
		{
			None = 0,
			Read = 1,

			[JsonEnumAlias("can-write")]
			Write = 2
		}

		/// <summary>
		/// Enums are written as their number, unless marked with JsonEnumString: then they're written as their name, or their JsonEnumAlias.
		/// </summary>
		[TestCase(Color.Green, "1")]
		[TestCase((Color)42, "42")]
		[TestCase(Permissions.Read | Permissions.Write, "3")]
		[TestCase(Aliased.First, "\"First\"")]
		[TestCase(Aliased.Second, "\"second-value\"")]
		public void EnumIsWrittenAsDocumented(object value, string expectedJson)
		{
			Assert.AreEqual(expectedJson, JsonProcessor.Serialize(value));
			Assert.AreEqual(value, JsonProcessor.Deserialize(value.GetType(), expectedJson));
		}

		/// <summary>
		/// The JsonEnumAlias attribute is also honoured when reading, for single values and for combinations of flags.
		/// The general reading rules (undefined numbers, overflow, empty strings, non-flags combinations) are tested in EnumProcessorTest.
		/// </summary>
		[Test]
		public void AliasesAndNamesAreRead()
		{
			Assert.AreEqual(Aliased.Second, JsonProcessor.Deserialize<Aliased>("\"second-value\""));
			Assert.AreEqual(Aliased.First, JsonProcessor.Deserialize<Aliased>("\"First\""));
			Assert.AreEqual(Permissions.Read | Permissions.Write, JsonProcessor.Deserialize<Permissions>("\"Read, can-write\""));
		}

		[Test]
		public void DictionaryKeysFollowTheSameRules()
		{
			Assert.AreEqual(1, JsonProcessor.Deserialize<Dictionary<Color, int>>("{\"42\":1}")[(Color)42]);
			Assert.Throws<SerializationException>(() => JsonProcessor.Deserialize<Dictionary<Small, int>>("{\"300\":1}"));
			Assert.Throws<SerializationException>(() => JsonProcessor.Deserialize<Dictionary<Color, int>>("{\"Red, Green\":1}"));
		}
	}
}
