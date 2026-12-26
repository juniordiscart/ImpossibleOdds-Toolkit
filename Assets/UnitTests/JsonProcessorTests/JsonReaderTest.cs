using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Text;
using ImpossibleOdds.Json;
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

		// Integers: digits only. They must keep their exact value.
		[TestCase("0", "0")]
		[TestCase("-0", "0")]
		[TestCase("7", "7")]
		[TestCase("-7", "-7")]
		[TestCase("2147483647", "2147483647")]
		[TestCase("-2147483648", "-2147483648")]
		[TestCase("2147483648", "2147483648")]
		[TestCase("9223372036854775807", "9223372036854775807")]
		[TestCase("-9223372036854775808", "-9223372036854775808")]
		[TestCase("9223372036854775808", "9223372036854775808")]
		[TestCase("18446744073709551615", "18446744073709551615")]
		public void ReadsIntegersExactly(string json, string expected)
		{
			Assert.AreEqual($"[{expected}]", Read($"[{json}]"));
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
		public void ReadsModeratelyDeepNesting()
		{
			const int depth = 200;
			string json = new string('[', depth) + new string(']', depth);
			Assert.AreEqual(json, Read(json));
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
		public void RejectsExtremelyDeepDataWithoutCrashing()
		{
			// Without a limit, this overflows the stack, which can't be caught and stops the application.
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(new string('[', 100000)));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(string.Concat(Enumerable.Repeat("[{\"\":", 50000))));
		}

		[Test]
		public void MaximumDepthIsConfigurable()
		{
			JsonOptions options = new JsonOptions { MaxDepth = 3 };
			Assert.AreEqual("[[[]]]", Describe(JsonProcessor.Deserialize("[[[]]]", options)));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize("[[[[]]]]", options));
			Assert.Throws<ArgumentOutOfRangeException>(() => new JsonOptions { MaxDepth = 0 });
		}

		[Test]
		public void ReadsLargeDocuments()
		{
			StringBuilder json = new StringBuilder("[");
			for (int i = 0; i < 10000; ++i)
			{
				json.Append(i > 0 ? "," : string.Empty).Append("{\"id\":").Append(i).Append(",\"name\":\"item ").Append(i).Append("\"}");
			}

			json.Append("]");
			IList result = (IList)JsonProcessor.Deserialize(json.ToString());
			Assert.AreEqual(10000, result.Count);
			Assert.AreEqual("{\"id\":9999,\"name\":\"item 9999\"}", Describe(result[9999]));
		}

		// Malformed JSON that is currently read without an error, but loses or misreads data.
		[TestCase("[1 true]", TestName = "RejectsMissingComma(array, literal)")]
		[TestCase("[1 2]", TestName = "RejectsMissingComma(array, numbers)")]
		[TestCase("[3[4]]", TestName = "RejectsMissingComma(array, nested array)")]
		[TestCase("[\"a\" \"b\"]", TestName = "RejectsMissingComma(array, strings)")]
		[TestCase("{\"a\":1 \"b\":2}", TestName = "RejectsMissingComma(object)")]
		[TestCase("{\"a\":\"a\" 123}", TestName = "RejectsGarbageAfterValue(object)")]
		[TestCase("[1:2]", TestName = "RejectsColonInArray(numbers)")]
		[TestCase("[\"\": 1]", TestName = "RejectsColonInArray(string)")]
		[TestCase("{\"a\" 1}", TestName = "RejectsMissingColon")]
		[TestCase("{\"a\" x : 1}", TestName = "RejectsGarbageBeforeColon")]
		[TestCase("{\"a\":1, x \"b\":2}", TestName = "RejectsGarbageBeforeKey")]
		[TestCase("[{\"a\":1,},\"x\"]", TestName = "RejectsTrailingCommaInObject")]
		[TestCase("[1 000.0]", TestName = "RejectsNumberWithSpace")]
		[TestCase("[0x42]", TestName = "RejectsHexNumber")]
		[TestCase("[-1x]", TestName = "RejectsNumberWithGarbage(integer)")]
		[TestCase("[1.2a-3]", TestName = "RejectsNumberWithGarbage(fraction)")]
		[TestCase("[-123.123foo]", TestName = "RejectsNumberWithGarbage(word)")]
		[TestCase("[truex]", TestName = "RejectsLiteralWithGarbage")]
		[TestCase("{1:1}", TestName = "RejectsNonStringKey(number)")]
		[TestCase("{null:null}", TestName = "RejectsNonStringKey(null)")]
		[TestCase("{'a':0}", TestName = "RejectsNonStringKey(single quotes)")]
		[TestCase("{key: 'value'}", TestName = "RejectsNonStringKey(bare word)")]
		[TestCase("[", TestName = "RejectsTruncated(open array)")]
		[TestCase("{", TestName = "RejectsTruncated(open object)")]
		[TestCase("[1,", TestName = "RejectsTruncated(array after comma)")]
		[TestCase("[\"a\",\n4\n,1,", TestName = "RejectsTruncated(array after items)")]
		[TestCase("[1", TestName = "RejectsTruncated(array after value)")]
		[TestCase("{\"a\":1", TestName = "RejectsTruncated(object after value)")]
		[TestCase("{\"a\":1,", TestName = "RejectsTruncated(object after comma)")]
		[TestCase("{\"a\":", TestName = "RejectsTruncated(object after colon)")]
		[TestCase("{\"a\"", TestName = "RejectsTruncated(object after key)")]
		[TestCase("\"abc", TestName = "RejectsTruncated(string)")]
		[TestCase("tru", TestName = "RejectsTruncated(literal)")]
		[TestCase("-", TestName = "RejectsInvalidNumber(minus)")]
		[TestCase("01", TestName = "RejectsInvalidNumber(leading zero)")]
		[TestCase("1.", TestName = "RejectsInvalidNumber(no fraction digits)")]
		[TestCase(".5", TestName = "RejectsInvalidNumber(no integer digits)")]
		[TestCase("+1", TestName = "RejectsInvalidNumber(plus)")]
		[TestCase("1e", TestName = "RejectsInvalidNumber(no exponent digits)")]
		[TestCase("[,1]", TestName = "RejectsLeadingComma")]
		[TestCase("[1,,2]", TestName = "RejectsDoubleComma")]
		[TestCase("{\"a\":}", TestName = "RejectsMissingValue")]
		[TestCase("\"\\uqqqq\"", TestName = "RejectsInvalidEscape(unicode letters)")]
		[TestCase("\"\\u00A\"", TestName = "RejectsInvalidEscape(unicode too short)")]
		[TestCase("\"\\UA66D\"", TestName = "RejectsInvalidEscape(capital U)")]
		public void RejectsMalformedJson(string json)
		{
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(json));
		}

		// Extensions to JSON that lose no data, but aren't valid JSON either. The reader is strict, so these are rejected too.
		[TestCase("", TestName = "RejectsExtension(empty input)")]
		[TestCase(" \t\r\n", TestName = "RejectsExtension(only whitespace)")]
		[TestCase("[1]x", TestName = "RejectsExtension(content after the value)")]
		[TestCase("[1]]", TestName = "RejectsExtension(extra closing bracket)")]
		[TestCase("{}}", TestName = "RejectsExtension(extra closing brace)")]
		[TestCase("[][]", TestName = "RejectsExtension(two values)")]
		[TestCase("1 2", TestName = "RejectsExtension(two numbers)")]
		[TestCase("{\"a\":\"b\"}/**/", TestName = "RejectsExtension(block comment)")]
		[TestCase("{\"a\":\"b\"}//", TestName = "RejectsExtension(line comment)")]
		[TestCase("[1,]", TestName = "RejectsExtension(trailing comma in array)")]
		[TestCase("{\"a\":1,}", TestName = "RejectsExtension(trailing comma in object)")]
		[TestCase("{\"a\":\"b\",,\"c\":\"d\"}", TestName = "RejectsExtension(double comma in object)")]
		[TestCase("[\"a\u0000a\"]", TestName = "RejectsExtension(raw control character in string)")]
		[TestCase("[\"new\nline\"]", TestName = "RejectsExtension(raw newline in string)")]
		[TestCase("[\"\t\"]", TestName = "RejectsExtension(raw tab in string)")]
		[TestCase("[\"\\a\"]", TestName = "RejectsExtension(escape a)")]
		[TestCase("[\"\\x41\"]", TestName = "RejectsExtension(escape x)")]
		[TestCase("[\"\\'\"]", TestName = "RejectsExtension(escape single quote)")]
		[TestCase("[\"\\0\"]", TestName = "RejectsExtension(escape zero)")]
		[TestCase("[\u000B1]", TestName = "RejectsExtension(vertical tab as whitespace)")]
		[TestCase("[\u000C]", TestName = "RejectsExtension(form feed as whitespace)")]
		[TestCase("[\u00A01]", TestName = "RejectsExtension(no-break space as whitespace)")]
		[TestCase("\uFEFF[]", TestName = "RejectsExtension(byte order mark in the text)")]
		[TestCase("[NaN]", TestName = "RejectsExtension(NaN)")]
		[TestCase("[Infinity]", TestName = "RejectsExtension(Infinity)")]
		public void RejectsExtensionsToJson(string json)
		{
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(json));
		}

		[TestCase("[1e400]", TestName = "RejectsOutOfRangeNumber(positive)")]
		[TestCase("[-1e400]", TestName = "RejectsOutOfRangeNumber(negative)")]
		public void RejectsNumbersOutsideTheDoubleRange(string json)
		{
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(json));
		}

		[Test]
		public void ReadsIntegersBeyondUlongAsDoubles()
		{
			object value = ((IList)JsonProcessor.Deserialize("[18446744073709551616]"))[0];
			Assert.IsInstanceOf<double>(value);
			Assert.AreEqual(18446744073709551616.0, (double)value);
		}

		[Test]
		public void RejectsDuplicateKeys()
		{
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize("{\"a\":1,\"a\":2}"));
		}
	}
}
