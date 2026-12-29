using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ImpossibleOdds.Json;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Writing plain data to JSON text. The output is checked against the exact text RFC 8259 requires,
	/// or read back by a small reference reader, so that these tests don't depend on the JSON reader.
	/// </summary>
	public class JsonWriterTest
	{
		/// <summary>
		/// Reads a single JSON string token strictly, following RFC 8259.
		/// </summary>
		private static string ReadReferenceString(string json)
		{
			Assert.IsTrue(json.Length >= 2 && json[0] == '"' && json[json.Length - 1] == '"', $"Not a JSON string: {json}");
			StringBuilder result = new StringBuilder();
			for (int i = 1; i < json.Length - 1; ++i)
			{
				char c = json[i];
				Assert.IsFalse(c < 0x20, $"Unescaped control character U+{(int)c:X4} in the output.");
				Assert.AreNotEqual('"', c, "Unescaped quote in the output.");
				if (c != '\\')
				{
					result.Append(c);
					continue;
				}

				char e = json[++i];
				switch (e)
				{
					case '"':
					case '\\':
					case '/':
						result.Append(e);
						break;
					case 'b':
						result.Append('\b');
						break;
					case 'f':
						result.Append('\f');
						break;
					case 'n':
						result.Append('\n');
						break;
					case 'r':
						result.Append('\r');
						break;
					case 't':
						result.Append('\t');
						break;
					case 'u':
						result.Append((char)int.Parse(json.Substring(i + 1, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
						i += 4;
						break;
					default:
						Assert.Fail($"Invalid escape sequence \\{e} in the output.");
						break;
				}
			}

			return result.ToString();
		}

		private static string Write(object value)
		{
			return JsonProcessor.Serialize(value);
		}

		[Test]
		public void EveryCharacterRoundTripsThroughAStringToken()
		{
			// All UTF-16 code units, except lone surrogates which are tested separately.
			string all = new string(Enumerable.Range(0, 0x10000).Where(c => (c < 0xD800) || (c > 0xDFFF)).Select(c => (char)c).ToArray());
			Assert.AreEqual(all, ReadReferenceString(Write(all)));
		}

		[TestCase('\u0000', "\"\\u0000\"")]
		[TestCase('\u0001', "\"\\u0001\"")]
		[TestCase('\u000B', "\"\\u000B\"")]
		[TestCase('\u000E', "\"\\u000E\"")]
		[TestCase('\u0012', "\"\\u0012\"")]
		[TestCase('\u001F', "\"\\u001F\"")]
		[TestCase('\b', "\"\\b\"")]
		[TestCase('\f', "\"\\f\"")]
		[TestCase('\n', "\"\\n\"")]
		[TestCase('\r', "\"\\r\"")]
		[TestCase('\t', "\"\\t\"")]
		[TestCase('"', "\"\\\"\"")]
		[TestCase('\\', "\"\\\\\"")]
		public void EscapesControlCharactersWithHexCodes(char c, string expected)
		{
			Assert.AreEqual(expected, Write(c.ToString()));
		}

		[Test]
		public void EscapesLoneSurrogates()
		{
			// Lone surrogates can't be encoded as UTF-8, so they must be written as escapes.
			Assert.AreEqual("\"a\\uD800b\\uDFFF\"", Write("a\uD800b\uDFFF"));
			Assert.AreEqual("\"\uD83D\uDE00\"", Write("\uD83D\uDE00"));
		}

		[Test]
		public void SlashEscapingFollowsTheOption()
		{
			Assert.AreEqual("\"a\\/b\"", Write("a/b"), "The slash is escaped by default.");
			Assert.AreEqual("\"a\\/b\"", JsonProcessor.Serialize("a/b", new JsonOptions { EscapeSlashCharacter = true }));
			Assert.AreEqual("\"a/b\"", JsonProcessor.Serialize("a/b", new JsonOptions { EscapeSlashCharacter = false }));
		}

		[TestCase(0.1)]
		[TestCase(0.30000000000000004)]
		[TestCase(1.0 / 3.0)]
		[TestCase(2.0 / 3.0)]
		[TestCase(123.456789)]
		[TestCase(1e22)]
		[TestCase(1e-7)]
		[TestCase(5e-324)]
		[TestCase(double.MaxValue)]
		[TestCase(double.MinValue)]
		[TestCase(-0.1)]
		public void DoublesAreWrittenWithAllTheirDigits(double value)
		{
			string json = Write(new List<double> { value });
			string number = json.Substring(1, json.Length - 2);
			Assert.AreEqual(value, double.Parse(number, CultureInfo.InvariantCulture), $"Written as {number}.");
		}

		[TestCase(0.1f)]
		[TestCase(1.1f)]
		[TestCase(16777215f)]
		[TestCase(1.0000001f)]
		[TestCase(3.4028235e38f)]
		[TestCase(1.401298e-45f)]
		[TestCase(-123.456f)]
		public void FloatsAreWrittenWithAllTheirDigits(float value)
		{
			string json = Write(new List<float> { value });
			string number = json.Substring(1, json.Length - 2);
			Assert.AreEqual(value, float.Parse(number, CultureInfo.InvariantCulture), $"Written as {number}.");
		}

		/// <summary>
		/// Not just enough digits to read back the same value, but the fewest that do, e.g. a float isn't written with the digits of its double value.
		/// </summary>
		[TestCase(0.1, "0.1")]
		[TestCase(-2.5, "-2.5")]
		[TestCase(100.0, "100")]
		[TestCase(0.30000000000000004, "0.30000000000000004")]
		[TestCase(0.1f, "0.1")]
		[TestCase(1.1f, "1.1")]
		[TestCase(-123.456f, "-123.456")]
		[TestCase(16777215f, "16777215")]
		public void FloatingPointNumbersAreWrittenWithTheFewestDigits(object value, string expected)
		{
			Assert.AreEqual($"[{expected}]", Write(new List<object> { value }));
		}

		[TestCase(double.NaN)]
		[TestCase(double.PositiveInfinity)]
		[TestCase(double.NegativeInfinity)]
		public void NonFiniteDoublesCantBeWritten(double value)
		{
			Assert.Throws<JsonException>(() => Write(new List<double> { value }));
		}

		[TestCase(float.NaN)]
		[TestCase(float.PositiveInfinity)]
		[TestCase(float.NegativeInfinity)]
		public void NonFiniteFloatsCantBeWritten(float value)
		{
			Assert.Throws<JsonException>(() => Write(new List<float> { value }));
		}

		[Test]
		public void NumbersAreWrittenCultureInvariant()
		{
			CultureInfo previous = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = new CultureInfo("de-DE");
				Assert.AreEqual("[1.5,-2.25,1000000]", Write(new List<object> { 1.5, -2.25f, 1000000 }));
			}
			finally
			{
				CultureInfo.CurrentCulture = previous;
			}
		}

		private static List<object> Nest(int depth)
		{
			List<object> root = new List<object>();
			List<object> current = root;
			for (int i = 1; i < depth; ++i)
			{
				List<object> child = new List<object>();
				current.Add(child);
				current = child;
			}

			return root;
		}

		[Test]
		public void WritesUpToTheMaximumDepth()
		{
			string expected = new string('[', JsonOptions.DefaultMaxDepth) + new string(']', JsonOptions.DefaultMaxDepth);
			Assert.AreEqual(expected, Write(Nest(JsonOptions.DefaultMaxDepth)));
		}

		[Test]
		public void RejectsDataDeeperThanTheMaximumDepth()
		{
			Assert.Throws<JsonException>(() => Write(Nest(JsonOptions.DefaultMaxDepth + 1)));
			Assert.Throws<JsonException>(() => Write(Nest(100000)));
			Assert.AreEqual("[[]]", JsonProcessor.Serialize(Nest(2), new JsonOptions { MaxDepth = 2 }));
			Assert.Throws<JsonException>(() => JsonProcessor.Serialize(Nest(3), new JsonOptions { MaxDepth = 2 }));
		}

		[Test]
		public void WritesCompactStructures()
		{
			Dictionary<string, object> value = new Dictionary<string, object>
			{
				{ "a", new List<object> { 1, "x", null, true, false } },
				{ "b", new Dictionary<string, object>() },
				{ "c", new List<object>() },
				{ "d\"e", new Dictionary<string, object> { { "f", new List<object> { new List<object>() } } } }
			};

			Assert.AreEqual("{\"a\":[1,\"x\",null,true,false],\"b\":{},\"c\":[],\"d\\\"e\":{\"f\":[[]]}}", Write(value));
		}

		[Test]
		public void PrettyPrintingPutsEachValueOnAnIndentedLine()
		{
			Dictionary<string, object> value = new Dictionary<string, object>
			{
				{ "a", new List<object> { 1, "x" } },
				{ "b", new Dictionary<string, object> { { "c", true } } }
			};

			string nl = Environment.NewLine;
			string expected =
				"{" + nl +
				"\t\"a\": [" + nl +
				"\t\t1," + nl +
				"\t\t\"x\"" + nl +
				"\t]," + nl +
				"\t\"b\": {" + nl +
				"\t\t\"c\": true" + nl +
				"\t}" + nl +
				"}";

			Assert.AreEqual(expected, JsonProcessor.Serialize(value, new JsonOptions { CompactOutput = false }));
		}
	}
}
