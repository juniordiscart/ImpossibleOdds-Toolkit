using System;
using System.Collections.Generic;
using System.Linq;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// The JSON and XML processors let only two types of exceptions out while (de)serializing:
	/// a <see cref="SerializationException"/> when the data doesn't fit the objects, or the objects can't be processed,
	/// and the format's own exception when the text is invalid or the format can't represent something.
	/// </summary>
	public class ExceptionContractTest
	{
		public enum Fruit
		{
			Apple,
			Pear
		}

		[JsonObject, XmlObject]
		public class Box
		{
			[JsonField, XmlElement]
			public int Count;

			[JsonField, XmlElement]
			public Fruit Fruit;

			[JsonField, XmlElement]
			public Guid Id;

			[JsonField, XmlElement]
			public Dictionary<int, string> ByNumber;
		}

		[JsonObject, XmlObject]
		public class ThrowingWhenSerializing
		{
			[JsonField, XmlElement]
			public int A;

			[OnJsonSerializing, OnXmlSerializing]
			private void OnSerializing()
			{
				throw new InvalidOperationException("callback failure");
			}
		}

		[JsonObject, XmlObject]
		public class ThrowingWhenDeserialized
		{
			[JsonField, XmlElement]
			public int A;

			[OnJsonDeserialized, OnXmlDeserialized]
			private void OnDeserialized()
			{
				throw new InvalidOperationException("callback failure");
			}
		}

		[JsonObject, XmlObject]
		public class ThrowingProperty
		{
			[JsonField, XmlElement]
			public int A
			{
				get => throw new InvalidOperationException("getter failure");
				set => throw new InvalidOperationException("setter failure");
			}
		}

		[JsonObject, XmlObject]
		public class CancellingCallback
		{
			[JsonField, XmlElement]
			public int A;

			[OnJsonSerializing, OnXmlSerializing]
			private void OnSerializing()
			{
				throw new OperationCanceledException();
			}
		}

		[JsonObject, XmlObject]
		public class Text
		{
			[JsonField, XmlElement]
			public string Element;

			[JsonField, XmlAttribute]
			public string Attribute;
		}

		[XmlObject]
		public class InvalidElementName
		{
			[XmlElement("my key")]
			public int A = 1;
		}

		[XmlObject]
		public class InvalidAttributeName
		{
			[XmlAttribute("my key")]
			public int A = 1;
		}

		/// <summary>
		/// A processor of your own that fails on a Guid, with an exception that isn't one of this toolkit.
		/// </summary>
		private class FailingGuidProcessor : ISerializationProcessor, IDeserializationProcessor
		{
			public bool TrySerialize(object objectToSerialize, in SerializationContext context, out object result)
			{
				if (objectToSerialize is Guid)
				{
					throw new InvalidOperationException("processor failure");
				}

				result = null;
				return false;
			}

			public bool TryDeserialize(Type targetType, object dataToDeserialize, in SerializationContext context, out object result)
			{
				if (targetType == typeof(Guid))
				{
					throw new InvalidOperationException("processor failure");
				}

				result = null;
				return false;
			}
		}

		/// <summary>
		/// The JSON definition, with a processor of your own asked first.
		/// </summary>
		private class JsonDefinitionWithProcessor : ISerializationDefinition, ISerializationConfigurationProvider
		{
			private readonly JsonSerializationDefinition json = new JsonSerializationDefinition();

			public JsonDefinitionWithProcessor(IProcessor processor)
			{
				SerializationProcessors = new[] { (ISerializationProcessor)processor }.Concat(json.SerializationProcessors).ToArray();
				DeserializationProcessors = new[] { (IDeserializationProcessor)processor }.Concat(json.DeserializationProcessors).ToArray();
			}

			public IReadOnlyList<ISerializationProcessor> SerializationProcessors { get; }
			public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors { get; }
			public HashSet<Type> SupportedTypes => json.SupportedTypes;
			public ILookupSerializationConfiguration LookupConfiguration => json.LookupConfiguration;
			public ISequenceSerializationConfiguration SequenceConfiguration => json.SequenceConfiguration;
		}

		[Test]
		public void CallbackFailureIsReportedAsASerializationException()
		{
			AssertCallbackFailure(() => JsonProcessor.Serialize(new ThrowingWhenSerializing()));
			AssertCallbackFailure(() => JsonProcessor.Deserialize<ThrowingWhenDeserialized>("{\"A\":1}"));
			AssertCallbackFailure(() => XmlProcessor.Serialize(new ThrowingWhenSerializing()));
			AssertCallbackFailure(() => XmlProcessor.Deserialize<ThrowingWhenDeserialized>("<ThrowingWhenDeserialized><A>1</A></ThrowingWhenDeserialized>"));
		}

		[Test]
		public void PropertyFailureIsReportedAsASerializationException()
		{
			AssertPropertyFailure(() => JsonProcessor.Serialize(new ThrowingProperty()), "getter failure");
			AssertPropertyFailure(() => JsonProcessor.Deserialize<ThrowingProperty>("{\"A\":1}"), "setter failure");
			AssertPropertyFailure(() => XmlProcessor.Serialize(new ThrowingProperty()), "getter failure");
			AssertPropertyFailure(() => XmlProcessor.Deserialize<ThrowingProperty>("<ThrowingProperty><A>1</A></ThrowingProperty>"), "setter failure");
		}

		[Test]
		public void CancellationInACallbackIsKept()
		{
			Assert.Throws<OperationCanceledException>(() => JsonProcessor.Serialize(new CancellingCallback()));
			Assert.Throws<OperationCanceledException>(() => XmlProcessor.Serialize(new CancellingCallback()));
		}

		[TestCase("<Box>", TestName = "InvalidXmlThrowsTheToolkitXmlException(unclosed element)")]
		[TestCase("<Box><Count></Box>", TestName = "InvalidXmlThrowsTheToolkitXmlException(mismatched element)")]
		[TestCase("<Box>&nope;</Box>", TestName = "InvalidXmlThrowsTheToolkitXmlException(undefined entity)")]
		[TestCase("", TestName = "InvalidXmlThrowsTheToolkitXmlException(empty)")]
		public void InvalidXmlThrowsTheToolkitXmlException(string xml)
		{
			// Not the XmlException of System.Xml, which has the same name.
			XmlException exception = Assert.Throws<XmlException>(() => XmlProcessor.Deserialize<Box>(xml));
			Assert.IsInstanceOf<System.Xml.XmlException>(exception.InnerException);
			Assert.Throws<XmlException>(() => XmlProcessor.Deserialize(xml));
		}

		[Test]
		public void CharacterThatXmlCantHoldThrowsAnXmlException()
		{
			Assert.Throws<XmlException>(() => XmlProcessor.Serialize(new Text { Element = "a\u0001b" }));
			Assert.Throws<XmlException>(() => XmlProcessor.Serialize(new Text { Attribute = "a\u0001b" }));
			Assert.DoesNotThrow(() => JsonProcessor.Serialize(new Text { Element = "a\u0001b" }), "JSON escapes control characters.");
		}

		[Test]
		public void InvalidXmlNameThrowsAnXmlException()
		{
			// The name is built while processing the member: it's the same failure as reading it, not a problem with the object.
			Assert.Throws<XmlException>(() => XmlProcessor.Serialize(new InvalidElementName()));
			Assert.Throws<XmlException>(() => XmlProcessor.Serialize(new InvalidAttributeName()));
			Assert.Throws<XmlException>(() => XmlProcessor.Deserialize<InvalidElementName>("<InvalidElementName><A>1</A></InvalidElementName>"));
		}

		[Test]
		public void FailureOfYourOwnProcessorIsReportedAsASerializationException()
		{
			JsonOptions options = new JsonOptions { SerializationDefinition = new JsonDefinitionWithProcessor(new FailingGuidProcessor()) };

			AssertProcessorFailure(() => JsonProcessor.Serialize(new Box { Id = Guid.NewGuid() }, options));
			AssertProcessorFailure(() => JsonProcessor.Deserialize<Box>("{\"Id\":\"0f8fad5b-d9cb-469f-a165-70867728950e\"}", options));
			AssertProcessorFailure(() => JsonProcessor.Deserialize(new Box(), "{\"Id\":\"0f8fad5b-d9cb-469f-a165-70867728950e\"}", options));
		}

		private static IEnumerable<TestCaseData> DataThatDoesntFit()
		{
			yield return new TestCaseData("{\"Fruit\":\"Kiwi\"}", "<Box><Fruit>Kiwi</Fruit></Box>").SetName("DataThatDoesntFitThrowsASerializationException(unknown enum name)");
			yield return new TestCaseData("{\"Id\":\"x\"}", "<Box><Id>x</Id></Box>").SetName("DataThatDoesntFitThrowsASerializationException(invalid guid)");
			yield return new TestCaseData("{\"ByNumber\":{\"x\":\"a\"}}", "<Box><ByNumber><x>a</x></ByNumber></Box>").SetName("DataThatDoesntFitThrowsASerializationException(invalid dictionary key)");
			yield return new TestCaseData("{\"Count\":{}}", "<Box><Count><a /></Count></Box>").SetName("DataThatDoesntFitThrowsASerializationException(structure for a number)");
		}

		[TestCaseSource(nameof(DataThatDoesntFit))]
		public void DataThatDoesntFitThrowsASerializationException(string json, string xml)
		{
			Assert.Throws<SerializationException>(() => JsonProcessor.Deserialize<Box>(json));
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<Box>(xml));
		}

		[Test]
		public void NullArgumentsAreRejectedBeforeProcessing()
		{
			Assert.Throws<ArgumentNullException>(() => JsonProcessor.Deserialize<Box>((string)null));
			Assert.Throws<ArgumentNullException>(() => XmlProcessor.Deserialize<Box>((string)null));
		}

		private static void AssertCallbackFailure(TestDelegate action)
		{
			SerializationException exception = Assert.Throws<SerializationException>(action);
			Assert.IsInstanceOf<InvalidOperationException>(exception.InnerException, "The exception of the callback is kept, rather than a TargetInvocationException.");
			StringAssert.Contains("callback failure", exception.Message);
		}

		private static void AssertProcessorFailure(TestDelegate action)
		{
			SerializationException exception = Assert.Throws<SerializationException>(action);
			Assert.IsInstanceOf<InvalidOperationException>(exception.InnerException);
			StringAssert.Contains("processor failure", exception.Message);
		}

		private static void AssertPropertyFailure(TestDelegate action, string message)
		{
			SerializationException exception = Assert.Throws<SerializationException>(action);
			Assert.IsInstanceOf<InvalidOperationException>(exception.InnerException);
			StringAssert.Contains(message, exception.Message);
		}
	}
}
