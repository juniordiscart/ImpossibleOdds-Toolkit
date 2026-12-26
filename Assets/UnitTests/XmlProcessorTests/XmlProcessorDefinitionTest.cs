using System;
using System.Collections.Generic;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using ImpossibleOdds.Xml;
using ImpossibleOdds.Xml.Processors;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
	/// <summary>
	/// The XML processors don't hold a definition: they work with the one they are given,
	/// which is expected to be an XML definition. Any other definition is not accepted.
	/// </summary>
	public class XmlProcessorDefinitionTest
	{
		public enum Choice
		{
			A,
			B
		}

		[XmlObject]
		public class Owner
		{
			[XmlElement]
			public int Value;
		}

		public class DefinitionCase
		{
			public string Name;
			public object Processor;
			public object Value;
			public Type TargetType;
			public object Data;

			/// <summary>
			/// An existing instance to apply the data onto, for processors that can do so.
			/// </summary>
			public object Target;

			public Func<ISerializationDefinition, bool> CanSerialize;
			public Func<ISerializationDefinition, bool> CanDeserialize;

			public override string ToString() => Name;
		}

		private static DefinitionCase Case<TProcessor>(string name, TProcessor processor, object value, Type targetType, object data, object target,
			Func<TProcessor, ISerializationDefinition, bool> canSerialize, Func<TProcessor, ISerializationDefinition, bool> canDeserialize)
		{
			return new DefinitionCase
			{
				Name = name,
				Processor = processor,
				Value = value,
				TargetType = targetType,
				Data = data,
				Target = target,
				CanSerialize = definition => canSerialize(processor, definition),
				CanDeserialize = definition => canDeserialize(processor, definition)
			};
		}

		private static XElement Vector3Attributes()
		{
			XElement element = new XElement("V3");
			element.SetAttributeValue("x", 1f);
			element.SetAttributeValue("y", 2f);
			element.SetAttributeValue("z", 3f);
			return element;
		}

		private static XElement Vector3Elements()
		{
			return new XElement("V3", new XElement("x", 1f), new XElement("y", 2f), new XElement("z", 3f));
		}

		private static IEnumerable<DefinitionCase> Cases()
		{
			List<int> list = new List<int> { 1, 2 };
			XElement listData = new XElement("ListElement");
			yield return Case(nameof(XmlSequenceProcessor), new XmlSequenceProcessor(), list, typeof(List<int>), listData, new List<int>(),
				(p, d) => p.CanSerialize(list, d), (p, d) => p.CanDeserialize(typeof(List<int>), listData, d));

			Dictionary<string, int> lookup = new Dictionary<string, int> { { "a", 1 } };
			XElement lookupData = new XElement("LookupElement");
			yield return Case(nameof(XmlLookupProcessor), new XmlLookupProcessor(), lookup, typeof(Dictionary<string, int>), lookupData, new Dictionary<string, int>(),
				(p, d) => p.CanSerialize(lookup, d), (p, d) => p.CanDeserialize(typeof(Dictionary<string, int>), lookupData, d));

			yield return Case(nameof(XmlEnumProcessor), new XmlEnumProcessor(), Choice.B, typeof(Choice), "B", null,
				(p, d) => p.CanSerialize(Choice.B, d), (p, d) => p.CanDeserialize(typeof(Choice), "B", d));

			Owner owner = new Owner { Value = 1 };
			XElement ownerData = new XElement("Owner");
			yield return Case(nameof(XmlCustomObjectProcessor), new XmlCustomObjectProcessor(new XmlTypeResolutionFeature()), owner, typeof(Owner), ownerData, new Owner(),
				// Through the base type: on the processor's own type, this call would bind to its overload that applies data onto an existing target.
				(p, d) => p.CanSerialize(owner, d), (p, d) => ((AbstractCustomObjectProcessor)p).CanDeserialize(typeof(Owner), ownerData, d));

			Vector3 vector = new Vector3(1f, 2f, 3f);
			XElement attributes = Vector3Attributes();
			XElement elements = Vector3Elements();
			yield return Case($"{nameof(XmlVector3Processor)}({XmlPrimitiveProcessingMethod.Attributes})", new XmlVector3Processor(XmlPrimitiveProcessingMethod.Attributes), vector, typeof(Vector3), attributes, null,
				(p, d) => p.CanSerialize(vector, d), (p, d) => p.CanDeserialize(typeof(Vector3), attributes, d));
			yield return Case($"{nameof(XmlVector3Processor)}({XmlPrimitiveProcessingMethod.Elements})", new XmlVector3Processor(XmlPrimitiveProcessingMethod.Elements), vector, typeof(Vector3), elements, null,
				(p, d) => p.CanSerialize(vector, d), (p, d) => p.CanDeserialize(typeof(Vector3), elements, d));
			yield return Case(nameof(XmlVector3AttributesProcessor), new XmlVector3AttributesProcessor(), vector, typeof(Vector3), attributes, null,
				(p, d) => p.CanSerialize(vector, d), (p, d) => p.CanDeserialize(typeof(Vector3), attributes, d));
			yield return Case(nameof(XmlVector3ElementsProcessor), new XmlVector3ElementsProcessor(), vector, typeof(Vector3), elements, null,
				(p, d) => p.CanSerialize(vector, d), (p, d) => p.CanDeserialize(typeof(Vector3), elements, d));
		}

		/// <summary>
		/// The attribute definition is used by the XML processors themselves, but isn't an XML definition.
		/// </summary>
		private static ISerializationDefinition NonXmlDefinition()
		{
			ISerializationDefinition definition = new XmlSerializationDefinition().AttributeSerializationDefinition;
			Assert.IsNotInstanceOf<IXmlSerializationDefinition>(definition);
			return definition;
		}

		[Test]
		public void AcceptsAnXmlDefinition([ValueSource(nameof(Cases))] DefinitionCase testCase)
		{
			XmlSerializationDefinition definition = new XmlSerializationDefinition();
			Assert.IsTrue(testCase.CanSerialize(definition), "The value is expected to be accepted for serialization.");
			Assert.IsTrue(testCase.CanDeserialize(definition), "The data is expected to be accepted for deserialization.");
		}

		[Test]
		public void ChecksRejectADefinitionThatIsNotAnXmlDefinition([ValueSource(nameof(Cases))] DefinitionCase testCase)
		{
			ISerializationDefinition definition = NonXmlDefinition();
			Assert.IsFalse(testCase.CanSerialize(definition), "The value is not expected to be accepted for serialization.");
			Assert.IsFalse(testCase.CanDeserialize(definition), "The data is not expected to be accepted for deserialization.");
		}

		[Test]
		public void ChecksRequireADefinition([ValueSource(nameof(Cases))] DefinitionCase testCase)
		{
			Assert.Throws<ArgumentNullException>(() => testCase.CanSerialize(null));
			Assert.Throws<ArgumentNullException>(() => testCase.CanDeserialize(null));
		}

		[Test]
		public void DoesNotProcessForADefinitionThatIsNotAnXmlDefinition([ValueSource(nameof(Cases))] DefinitionCase testCase)
		{
			SerializationContext context = new SerializationContext(NonXmlDefinition());

			Assert.IsFalse(((ISerializationProcessor)testCase.Processor).TrySerialize(testCase.Value, context, out _), "The value is not expected to be serialized.");
			Assert.IsFalse(((IDeserializationProcessor)testCase.Processor).TryDeserialize(testCase.TargetType, testCase.Data, context, out _), "The data is not expected to be deserialized.");

			if (testCase.Processor is IDeserializationToTargetProcessor toTargetProcessor)
			{
				Assert.IsFalse(toTargetProcessor.TryDeserialize(testCase.Target, testCase.Data, context), "The data is not expected to be applied onto the target.");
			}
		}

		[Test]
		public void CDataProcessorWorksWithTheCDataDefinition()
		{
			// The CDATA definition isn't an XML definition, and is the one this processor works with.
			ISerializationDefinition definition = new XmlSerializationDefinition().CDataSerializationDefinition;
			XmlCDataProcessor processor = new XmlCDataProcessor();

			Assert.IsTrue(processor.CanSerialize("text", definition));
			Assert.IsTrue(processor.CanDeserialize(typeof(string), "text", definition));
			Assert.Throws<ArgumentNullException>(() => processor.CanSerialize("text", null));
			Assert.Throws<ArgumentNullException>(() => processor.CanDeserialize(typeof(string), "text", null));
		}
	}
}
