using System;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// The root element must have the name that serializing gives it, so that data meant for another type isn't read silently.
	/// </summary>
	public class XmlRootNameTest
	{
		[XmlObject]
		public class Box
		{
			[XmlElement]
			public int Count;
		}

		[XmlObject(RootName = "crate")]
		public class Crate
		{
			[XmlElement]
			public int Count;
		}

		[XmlObject, XmlType(typeof(Dog))]
		public class Animal
		{
			[XmlElement]
			public string Name;
		}

		[XmlObject]
		public class Dog : Animal
		{
			[XmlElement]
			public int Barks;
		}

		[Test]
		public void RootElementIsNamedAfterTheRootNameOrTheTypeName()
		{
			string boxXml = XmlProcessor.Serialize(new Box { Count = 5 });
			string crateXml = XmlProcessor.Serialize(new Crate { Count = 5 });

			Assert.AreEqual("Box", XDocument.Parse(boxXml).Root.Name.LocalName);
			Assert.AreEqual("crate", XDocument.Parse(crateXml).Root.Name.LocalName);
			Assert.AreEqual(5, XmlProcessor.Deserialize<Box>(boxXml).Count);
			Assert.AreEqual(5, XmlProcessor.Deserialize<Crate>(crateXml).Count);
		}

		[TestCase(typeof(Box), "<Other><Count>5</Count></Other>", "Box", TestName = "OtherRootNameThrowsASerializationException(unrelated name)")]
		[TestCase(typeof(Box), "<box><Count>5</Count></box>", "Box", TestName = "OtherRootNameThrowsASerializationException(different casing)")]
		[TestCase(typeof(Box), "<Player><Count>5</Count></Player>", "Box", TestName = "OtherRootNameThrowsASerializationException(other type with the same members)")]
		[TestCase(typeof(Box), "<crate><Count>5</Count></crate>", "Box", TestName = "OtherRootNameThrowsASerializationException(root name of another type)")]
		[TestCase(typeof(Crate), "<Crate><Count>5</Count></Crate>", "crate", TestName = "OtherRootNameThrowsASerializationException(type name when a root name is defined)")]
		public void OtherRootNameThrowsASerializationException(Type targetType, string xml, string expectedName)
		{
			SerializationException exception = Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize(targetType, xml));
			StringAssert.Contains($"'{expectedName}'", exception.Message);
		}

		[Test]
		public void EveryDeserializationPathChecksTheRootName()
		{
			const string Xml = "<Other><Count>5</Count></Other>";

			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize(typeof(Box), Xml));
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize(new Box(), Xml));
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<Box>(XDocument.Parse(Xml)));
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize(typeof(Box), XDocument.Parse(Xml)));
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize(new Box(), XDocument.Parse(Xml)));
		}

		[Test]
		public void AsynchronousDeserializationChecksTheRootName()
		{
			const string Xml = "<Other><Count>5</Count></Other>";

			// Waited on directly: awaiting here would resume on Unity's main thread, which the assertion blocks.
			Assert.Throws<SerializationException>(() => XmlProcessor.DeserializeAsync<Box>(Xml).GetAwaiter().GetResult());
			Assert.Throws<SerializationException>(() => XmlProcessor.DeserializeAsync(new Box(), Xml).GetAwaiter().GetResult());
		}

		[Test]
		public void TargetIsLeftUntouchedWhenTheRootNameDoesNotMatch()
		{
			Box box = new Box { Count = 1 };
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize(box, "<Other><Count>5</Count></Other>"));
			Assert.AreEqual(1, box.Count);
		}

		[Test]
		public void SubTypeDataIsReadThroughItsBaseType()
		{
			string xml = XmlProcessor.Serialize((Animal)new Dog { Name = "Rex", Barks = 3 });
			Assert.AreEqual("Dog", XDocument.Parse(xml).Root.Name.LocalName, "The root element is named after the type of the instance.");

			Dog dog = XmlProcessor.Deserialize<Animal>(xml) as Dog;
			Assert.IsNotNull(dog);
			Assert.AreEqual("Rex", dog.Name);
			Assert.AreEqual(3, dog.Barks);
		}

		[Test]
		public void SubTypeDataIsReadIntoAnExistingInstanceOfItsBaseType()
		{
			string xml = XmlProcessor.Serialize(new Dog { Name = "Rex", Barks = 3 });
			Animal animal = new Animal();
			XmlProcessor.Deserialize(animal, xml);
			Assert.AreEqual("Rex", animal.Name);
		}

		[Test]
		public void SubTypeNameWithoutTypeInformationIsRejected()
		{
			// Without the type information, the data is read as the base type, whose root name is expected.
			Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<Animal>("<Dog><Name>Rex</Name></Dog>"));
		}

		[Test]
		public void BaseTypeNameWithTypeInformationOfASubTypeIsRejected()
		{
			const string Xml = "<Animal xsi:type=\"Dog\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><Name>Rex</Name></Animal>";
			SerializationException exception = Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<Animal>(Xml));
			StringAssert.Contains("'Dog'", exception.Message);
		}

		[Test]
		public void EmptyDocumentStillReturnsTheDefaultValue()
		{
			Assert.IsNull(XmlProcessor.Deserialize<Box>(new XDocument()));
		}
	}
}
