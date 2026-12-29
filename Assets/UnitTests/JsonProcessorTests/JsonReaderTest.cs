using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Reading JSON text into plain data, following RFC 8259.
	/// The results are described with a format of their own, so that these tests don't depend on the JSON writer.
	/// </summary>
	public class JsonReaderTest
	{
		/// <summary>
		/// Describes parsed data: integers as digits, floating-point numbers with a 'd' suffix, strings in quotes with
		/// non-printable characters as \uXXXX, and arrays and objects in brackets and braces.
		/// </summary>
		private static string Describe(object value)
		{
			switch (value)
			{
				case null:
					return "null";
				case bool b:
					return b ? "true" : "false";
				case string s:
					return "\"" + string.Concat(s.Select(c => ((c < 32) || (c > 126) || (c == '"') || (c == '\\')) ? $"\\u{(int)c:X4}" : c.ToString())) + "\"";
				case double d:
					return d.ToString("R", CultureInfo.InvariantCulture) + "d";
				case float f:
					return "FLOAT(" + f.ToString("R", CultureInfo.InvariantCulture) + ")";
				case sbyte or byte or short or ushort or int or uint or long or ulong:
					return Convert.ToString(value, CultureInfo.InvariantCulture);
				case IDictionary dictionary:
					return "{" + string.Join(",", dictionary.Keys.Cast<object>().Select(k => Describe(k) + ":" + Describe(dictionary[k]))) + "}";
				case IList list:
					return "[" + string.Join(",", list.Cast<object>().Select(Describe)) + "]";
				default:
					return $"UNEXPECTED({value.GetType().Name}:{value})";
			}
		}

		private static string Read(string json)
		{
			return Describe(JsonProcessor.Deserialize(json));
		}

		// Literals and top-level values.
		[TestCase("null", "null")]
		[TestCase("true", "true")]
		[TestCase("false", "false")]
		[TestCase("\"\"", "\"\"")]
		[TestCase("\"abc\"", "\"abc\"")]
		[TestCase("0", "0")]
		[TestCase(" \t\r\n42 \t\r\n", "42")]
		[TestCase("[]", "[]")]
		[TestCase("{}", "{}")]
		[TestCase("[null,true,false]", "[null,true,false]")]
		public void ReadsLiteralsAndTopLevelValues(string json, string expected)
		{
			Assert.AreEqual(expected, Read(json));
		}

		private static IEnumerable<TestCaseData> IntegerCases()
		{
			yield return new TestCaseData("0", 0);
			yield return new TestCaseData("-0", 0);
			yield return new TestCaseData("7", 7);
			yield return new TestCaseData("-7", -7);
			yield return new TestCaseData("2147483647", int.MaxValue);
			yield return new TestCaseData("-2147483648", int.MinValue);
			yield return new TestCaseData("2147483648", 2147483648L);
			yield return new TestCaseData("-2147483649", -2147483649L);
			yield return new TestCaseData("9223372036854775807", long.MaxValue);
			yield return new TestCaseData("-9223372036854775808", long.MinValue);
			yield return new TestCaseData("9223372036854775808", 9223372036854775808UL);
			yield return new TestCaseData("18446744073709551615", ulong.MaxValue);

			// Too large for any integer type: a double is the only type left that holds them.
			yield return new TestCaseData("18446744073709551616", 18446744073709551616.0);
			yield return new TestCaseData("-9223372036854775809", -9223372036854775809.0);
			yield return new TestCaseData("-18446744073709551615", -18446744073709551615.0);
			yield return new TestCaseData("18446744073709551620", 18446744073709551620.0);
			yield return new TestCaseData("100000000000000000000000000", 1e26);
		}

		/// <summary>
		/// Whole numbers become an int, long or ulong, whichever is the smallest to hold them, and keep their exact value.
		/// </summary>
		[TestCaseSource(nameof(IntegerCases))]
		public void ReadsIntegersAsTheSmallestTypeThatHoldsThem(string json, object expected)
		{
			object value = ((IList)JsonProcessor.Deserialize($"[{json}]"))[0];
			Assert.AreEqual(expected.GetType(), value?.GetType(), $"{json} should be read as a {expected.GetType().Name}.");
			Assert.AreEqual(expected, value);
		}

		// Numbers with a fraction or exponent are floating-point, and must be read at double precision.
		[TestCase("0.1", 0.1)]
		[TestCase("-0.1", -0.1)]
		[TestCase("0.30000000000000004", 0.30000000000000004)]
		[TestCase("123.456789", 123.456789)]
		[TestCase("3.141592653589793", 3.141592653589793)]
		[TestCase("1e2", 100.0)]
		[TestCase("1E2", 100.0)]
		[TestCase("1e+2", 100.0)]
		[TestCase("1e-2", 0.01)]
		[TestCase("1.5E-3", 0.0015)]
		[TestCase("-1e-78", -1e-78)]
		[TestCase("1E22", 1e22)]
		[TestCase("1.7976931348623157e308", double.MaxValue)]
		[TestCase("-1.7976931348623157e308", double.MinValue)]
		[TestCase("4.9406564584124654E-324", double.Epsilon)]
		[TestCase("0.0", 0.0)]
		public void ReadsFloatingPointAtDoublePrecision(string json, double expected)
		{
			object value = ((IList)JsonProcessor.Deserialize($"[{json}]"))[0];
			Assert.IsInstanceOf<double>(value, $"{json} should be read as a double, but was {value?.GetType().Name}.");
			Assert.AreEqual(expected, (double)value);
		}

		// Strings and escape sequences.
		[TestCase(@"""a\""b""", "\"a\\u0022b\"")]
		[TestCase(@"""a\\b""", "\"a\\u005Cb\"")]
		[TestCase(@"""a\/b""", "\"a/b\"")]
		[TestCase(@"""\b\f\n\r\t""", "\"\\u0008\\u000C\\u000A\\u000D\\u0009\"")]
		[TestCase(@"""\u0041\u00e9\u00E9""", "\"A\\u00E9\\u00E9\"")]
		[TestCase(@"""\u0000\u001f""", "\"\\u0000\\u001F\"")]
		[TestCase(@"""\uD83D\uDE00""", "\"\\uD83D\\uDE00\"")]
		[TestCase(@"""\\""", "\"\\u005C\"")]
		[TestCase(@"""\\\\""", "\"\\u005C\\u005C\"")]
		[TestCase(@"""a\\""", "\"a\\u005C\"")]
		[TestCase(@"""\""""", "\"\\u0022\"")]
		[TestCase(@"""\\\""""", "\"\\u005C\\u0022\"")]
		[TestCase("\"caf\u00e9 \u65e5\u672c \U0001F600\"", "\"caf\\u00E9 \\u65E5\\u672C \\uD83D\\uDE00\"")]
		[TestCase("\"\u2028\u2029\u007f\"", "\"\\u2028\\u2029\\u007F\"")]
		[TestCase("\"[{,:}]\"", "\"[{,:}]\"")]
		public void ReadsStringsAndEscapes(string json, string expected)
		{
			Assert.AreEqual(expected, Read(json));
		}

		// Arrays and objects, with all forms of whitespace JSON allows.
		[TestCase("[1,2,3]", "[1,2,3]")]
		[TestCase("[ 1 , 2 ]", "[1,2]")]
		[TestCase(" \t\r\n[ \t\r\n1 \t\r\n, \t\r\n2 \t\r\n] \t\r\n", "[1,2]")]
		[TestCase("[[],[[]],{}]", "[[],[[]],{}]")]
		[TestCase("[\"a\",[\"b\",[\"c\"]]]", "[\"a\",[\"b\",[\"c\"]]]")]
		[TestCase("{\"a\":1}", "{\"a\":1}")]
		[TestCase(" \t\r\n{ \t\r\n\"a\" \t\r\n: \t\r\n1 \t\r\n, \t\r\n\"b\" \t\r\n: \t\r\n[] \t\r\n} \t\r\n", "{\"a\":1,\"b\":[]}")]
		[TestCase("{\"\":0}", "{\"\":0}")]
		[TestCase("{\"a\":{\"b\":{\"c\":null}}}", "{\"a\":{\"b\":{\"c\":null}}}")]
		[TestCase("{\"a,b\":\"}\",\"c:d\":\"]\"}", "{\"a,b\":\"}\",\"c:d\":\"]\"}")]
		[TestCase("{\"a\\\"b\":1,\"c\\\\\":2}", "{\"a\\u0022b\":1,\"c\\u005C\":2}")]
		[TestCase("[{\"a\":[1,{\"b\":2}]},3]", "[{\"a\":[1,{\"b\":2}]},3]")]
		public void ReadsArraysAndObjects(string json, string expected)
		{
			Assert.AreEqual(expected, Read(json));
		}

		[Test]
		public void ReadsUpToTheMaximumDepth()
		{
			string json = new string('[', JsonOptions.DefaultMaxDepth) + new string(']', JsonOptions.DefaultMaxDepth);
			Assert.AreEqual(json, Read(json));
		}

		[Test]
		public void RejectsDataDeeperThanTheMaximumDepth()
		{
			int depth = JsonOptions.DefaultMaxDepth + 1;
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(new string('[', depth) + new string(']', depth)));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(string.Concat(Enumerable.Repeat("{\"a\":", depth)) + "1" + new string('}', depth)));
		}

		[Test]
		public void MaximumDepthIsConfigurable()
		{
			JsonOptions options = new JsonOptions { MaxDepth = 3 };
			Assert.AreEqual("[[[]]]", Describe(JsonProcessor.Deserialize("[[[]]]", options)));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize("[[[[]]]]", options));
			Assert.Throws<ArgumentOutOfRangeException>(() => new JsonOptions { MaxDepth = 0 });
		}

		// Malformed JSON that the vendored JSONTestSuite (see JsonTestSuiteTest) doesn't contain in this form.
		[TestCase("[1 2]", TestName = "RejectsMissingComma(array, numbers)")]
		[TestCase("[\"a\" \"b\"]", TestName = "RejectsMissingComma(array, strings)")]
		[TestCase("{\"a\":1 \"b\":2}", TestName = "RejectsMissingComma(object)")]
		[TestCase("{\"a\" 1}", TestName = "RejectsMissingColon")]
		[TestCase("{\"a\" x : 1}", TestName = "RejectsGarbageBeforeColon")]
		[TestCase("{\"a\":1, x \"b\":2}", TestName = "RejectsGarbageBeforeKey")]
		[TestCase("[{\"a\":1,},\"x\"]", TestName = "RejectsTrailingCommaInObject")]
		[TestCase("[truex]", TestName = "RejectsLiteralWithGarbage")]
		[TestCase("{null:null}", TestName = "RejectsNonStringKey(null)")]
		[TestCase("{\"a\":1", TestName = "RejectsTruncated(object after value)")]
		[TestCase("{\"a\":1,", TestName = "RejectsTruncated(object after comma)")]
		[TestCase("\"abc", TestName = "RejectsTruncated(string)")]
		[TestCase("01", TestName = "RejectsInvalidNumber(leading zero)")]
		[TestCase(".5", TestName = "RejectsInvalidNumber(no integer digits)")]
		[TestCase("1e", TestName = "RejectsInvalidNumber(no exponent digits)")]
		[TestCase("{\"a\":}", TestName = "RejectsMissingValue")]
		public void RejectsMalformedJson(string json)
		{
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(json));
		}

		// Extensions to JSON that lose no data, but aren't valid JSON either, and that the vendored JSONTestSuite doesn't contain in this form.
		// The reader is strict, so these are rejected too.
		[TestCase(" \t\r\n", TestName = "RejectsExtension(only whitespace)")]
		[TestCase("1 2", TestName = "RejectsExtension(two numbers)")]
		[TestCase("[\"\\x41\"]", TestName = "RejectsExtension(escape x)")]
		[TestCase("[\"\\'\"]", TestName = "RejectsExtension(escape single quote)")]
		[TestCase("[\"\\0\"]", TestName = "RejectsExtension(escape zero)")]
		[TestCase("[\u000B1]", TestName = "RejectsExtension(vertical tab as whitespace)")]
		[TestCase("[\u00A01]", TestName = "RejectsExtension(no-break space as whitespace)")]
		[TestCase("\uFEFF[]", TestName = "RejectsExtension(byte order mark in the text)")]
		public void RejectsExtensionsToJson(string json)
		{
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(json));
		}

		/// <summary>
		/// Valid JSON numbers, but outside the range of a double: a format limit, rather than a value silently becoming infinite.
		/// </summary>
		[TestCase("[1e400]", TestName = "RejectsOutOfRangeNumber(positive)")]
		[TestCase("[-1e400]", TestName = "RejectsOutOfRangeNumber(negative)")]
		public void RejectsNumbersOutsideTheDoubleRange(string json)
		{
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(json));
		}

		[Test]
		public void ReadsObjectsAsDictionariesAndArraysAsLists()
		{
			object result = JsonProcessor.Deserialize("{\"a\":[{}]}");

			Assert.IsInstanceOf<Dictionary<string, object>>(result);
			object array = ((IDictionary)result)["a"];
			Assert.IsInstanceOf<List<object>>(array);
			Assert.IsInstanceOf<Dictionary<string, object>>(((IList)array)[0]);
		}

		[Test]
		public void ReadsObjectsAndArraysWithTheConfigurationsOfTheDefinition()
		{
			JsonOptions options = new JsonOptions { SerializationDefinition = new DefinitionWithOwnConfigurations() };
			object result = JsonProcessor.Deserialize("{\"b\":[1,{}],\"a\":true}", options);

			Assert.IsInstanceOf<SortedList<string, object>>(result);
			CollectionAssert.AreEqual(new[] { "a", "b" }, ((IDictionary)result).Keys, "The lookup of the definition, which sorts its keys, is used.");

			IList array = (IList)((IDictionary)result)["b"];
			Assert.IsInstanceOf<ArrayList>(array);
			Assert.IsInstanceOf<SortedList<string, object>>(array[1]);
		}

		/// <summary>
		/// The JSON definition, with lookup and sequence configurations that create other data structures than the JSON ones.
		/// </summary>
		private class DefinitionWithOwnConfigurations : ISerializationDefinition, ISerializationConfigurationProvider
		{
			private readonly JsonSerializationDefinition inner = new JsonSerializationDefinition();

			public IReadOnlyList<ISerializationProcessor> SerializationProcessors => inner.SerializationProcessors;
			public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors => inner.DeserializationProcessors;
			public HashSet<Type> SupportedTypes => inner.SupportedTypes;

			public ILookupSerializationConfiguration LookupConfiguration { get; } =
				new LookupSerializationConfiguration<JsonObjectAttribute, JsonFieldAttribute>(capacity => new SortedList<string, object>(capacity));

			public ISequenceSerializationConfiguration SequenceConfiguration { get; } =
				new SequenceSerializationConfiguration<JsonArrayAttribute, JsonIndexAttribute>(capacity => new ArrayList(capacity));
		}
	}
}
