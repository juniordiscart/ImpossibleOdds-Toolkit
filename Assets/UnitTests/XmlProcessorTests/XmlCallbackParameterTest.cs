using System.Xml.Linq;
using ImpossibleOdds.Serialization.Processors;
using ImpossibleOdds.Xml;
using ImpossibleOdds.Xml.Processors;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Callback parameters receive the XML element or the processor based on their type. A parameter of type object receives the element.
	/// </summary>
	public class XmlCallbackParameterTest
	{
		[XmlObject]
		public class CallbackParameters
		{
			[XmlElement]
			public int Value;

			public XElement SerializedElement;
			public object DeserializedData;
			public object Processor;

			[OnXmlSerialized]
			private void OnSerialized(XElement element)
			{
				SerializedElement = element;
			}

			[OnXmlDeserialized]
			private void OnDeserialized(object data, IProcessor processor)
			{
				DeserializedData = data;
				Processor = processor;
			}
		}

		[Test]
		public void ParametersReceiveTheElementAndTheProcessor()
		{
			CallbackParameters source = new CallbackParameters { Value = 2 };
			XmlProcessor.Serialize(source);
			Assert.AreEqual("2", source.SerializedElement?.Element("Value")?.Value, "The element the object is serialized into.");

			CallbackParameters result = XmlProcessor.Deserialize<CallbackParameters>("<CallbackParameters><Value>3</Value></CallbackParameters>");
			Assert.IsInstanceOf<XElement>(result.DeserializedData);
			Assert.AreEqual("3", ((XElement)result.DeserializedData).Element("Value")?.Value, "The element the object is deserialized from.");
			Assert.IsInstanceOf<XmlCustomObjectProcessor>(result.Processor);
		}
	}
}
