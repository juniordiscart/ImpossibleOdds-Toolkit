using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ImpossibleOdds.Json;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// The overloads of the JSON processor that write to a StringBuilder or TextWriter, or read from a TextReader, give the same result
	/// as those working with strings, pass on the options, and reject null arguments before anything is processed.
	/// The string overloads themselves are used by all other JSON tests.
	/// </summary>
	public class JsonProcessorOverloadTest
	{
		[JsonObject]
		public class Target
		{
			[JsonField]
			public int Id;

			[JsonField]
			public List<string> Names;
		}

		private const string Json = "{\"Id\":5,\"Names\":[\"a\",\"b\"]}";

		private static void AssertTarget(Target target)
		{
			Assert.AreEqual(5, target.Id);
			CollectionAssert.AreEqual(new[] { "a", "b" }, target.Names);
		}

		[Test]
		public void WritingToABuilderOrWriterGivesTheSameText()
		{
			// The slash isn't escaped, unlike by default, so that each overload is seen to pass on the options.
			Target source = new Target { Id = 5, Names = new List<string> { "a/b" } };
			JsonOptions options = new JsonOptions { EscapeSlashCharacter = false };
			const string expected = "{\"Id\":5,\"Names\":[\"a/b\"]}";

			Assert.AreEqual(expected, JsonProcessor.Serialize(source, options));

			StringBuilder builder = new StringBuilder();
			JsonProcessor.Serialize(source, builder, options);
			Assert.AreEqual(expected, builder.ToString());

			using StringWriter writer = new StringWriter();
			JsonProcessor.Serialize(source, writer, options);
			Assert.AreEqual(expected, writer.ToString());
		}

		[Test]
		public void ReadingFromAReaderGivesTheSameResult()
		{
			IDictionary data = (IDictionary)JsonProcessor.Deserialize(new StringReader(Json));
			Assert.AreEqual(5, data["Id"]);
			CollectionAssert.AreEqual(new[] { "a", "b" }, (IList)data["Names"]);

			AssertTarget(JsonProcessor.Deserialize<Target>(new StringReader(Json)));
			AssertTarget((Target)JsonProcessor.Deserialize(typeof(Target), new StringReader(Json)));

			Target target = new Target();
			JsonProcessor.Deserialize(target, new StringReader(Json));
			AssertTarget(target);
		}

		[Test]
		public void EveryReadOverloadPassesOnTheOptions()
		{
			// The list is nested one level deeper than the maximum depth allows.
			JsonOptions options = new JsonOptions { MaxDepth = 1 };
			const string nested = "{\"Names\":[]}";

			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(nested, options));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(new StringReader(nested), options));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize<Target>(nested, options));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize<Target>(new StringReader(nested), options));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(typeof(Target), nested, options));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(typeof(Target), new StringReader(nested), options));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(new Target(), nested, options));
			Assert.Throws<JsonException>(() => JsonProcessor.Deserialize(new Target(), new StringReader(nested), options));
		}

		[Test]
		public void NullArgumentsAreRejected()
		{
			Target target = new Target();

			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Serialize(target, (StringBuilder)null));
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Serialize(target, (TextWriter)null));

			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize((string)null));
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize((TextReader)null));
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize<Target>((string)null));
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize<Target>((TextReader)null));

			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize(typeof(Target), (string)null));
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize(typeof(Target), (TextReader)null));
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize((Type)null, Json));
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize((Type)null, new StringReader(Json)));

			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize(target, (string)null));
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize(target, (TextReader)null));
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize((object)null, Json));
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize((object)null, new StringReader(Json)));
		}
	}
}
