using System;
using System.Collections.Generic;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	/// <summary>
	/// Objects created by the serializers run their parameterless constructor, public or not, so that their
	/// field initializers provide the values missing in the data. Types without one are created uninitialized.
	/// </summary>
	public class InstanceCreationTest
	{
		[JsonObject, XmlObject]
		public class WithDefaults
		{
			public static int ConstructorCalls;

			[JsonField, XmlElement]
			public float Delay = 2f;

			[JsonField, XmlElement]
			public string Name = "unnamed";

			[JsonField, XmlListElement]
			public List<int> Values = new List<int> { 1, 2, 3 };

			public WithDefaults()
			{
				++ConstructorCalls;
			}
		}

		[JsonObject, XmlObject]
		public class WithPrivateConstructor
		{
			[JsonField, XmlElement]
			public int Count = 7;

			private WithPrivateConstructor()
			{ }
		}

		[JsonObject, XmlObject]
		public class WithoutParameterlessConstructor
		{
			[JsonField, XmlElement]
			public int Count = 7;

			[JsonField, XmlElement]
			public string Label = "label";

			public WithoutParameterlessConstructor(int count)
			{
				Count = count;
			}
		}

		[JsonObject, XmlObject]
		public class ThrowingConstructor
		{
			public ThrowingConstructor()
			{
				throw new InvalidOperationException("Constructor failure.");
			}
		}

		[JsonObject, XmlObject]
		public class Container
		{
			[JsonField, XmlListElement]
			public List<WithDefaults> Items;
		}

		[SetUp]
		public void SetUp()
		{
			WithDefaults.ConstructorCalls = 0;
		}

		[Test]
		public void Json_MissingValuesKeepTheirFieldInitializers()
		{
			WithDefaults result = JsonProcessor.Deserialize<WithDefaults>("{ \"Name\": \"set\" }");

			Assert.AreEqual(2f, result.Delay);
			Assert.AreEqual("set", result.Name);
			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, result.Values);
		}

		[Test]
		public void Xml_MissingValuesKeepTheirFieldInitializers()
		{
			WithDefaults result = XmlProcessor.Deserialize<WithDefaults>("<WithDefaults><Name>set</Name></WithDefaults>");

			Assert.AreEqual(2f, result.Delay);
			Assert.AreEqual("set", result.Name);
			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, result.Values);
		}

		[Test]
		public void Json_ValuesInTheDataReplaceTheDefaults()
		{
			WithDefaults result = JsonProcessor.Deserialize<WithDefaults>("{ \"Delay\": 0.5, \"Values\": [9] }");

			Assert.AreEqual(0.5f, result.Delay);
			CollectionAssert.AreEqual(new[] { 9 }, result.Values);
		}

		[Test]
		public void Xml_ValuesInTheDataReplaceTheDefaults()
		{
			WithDefaults result = XmlProcessor.Deserialize<WithDefaults>("<WithDefaults><Delay>0.5</Delay><Values><Entry>9</Entry></Values></WithDefaults>");

			Assert.AreEqual(0.5f, result.Delay);
			CollectionAssert.AreEqual(new[] { 9 }, result.Values);
		}

		[Test]
		public void Json_NonPublicConstructorIsUsed()
		{
			Assert.AreEqual(7, JsonProcessor.Deserialize<WithPrivateConstructor>("{}").Count);
		}

		[Test]
		public void Xml_NonPublicConstructorIsUsed()
		{
			Assert.AreEqual(7, XmlProcessor.Deserialize<WithPrivateConstructor>("<WithPrivateConstructor />").Count);
		}

		[Test]
		public void Json_TypeWithoutParameterlessConstructorIsCreatedUninitialized()
		{
			WithoutParameterlessConstructor result = JsonProcessor.Deserialize<WithoutParameterlessConstructor>("{ \"Count\": 3 }");

			Assert.AreEqual(3, result.Count);
			Assert.IsNull(result.Label);
		}

		[Test]
		public void Xml_TypeWithoutParameterlessConstructorIsCreatedUninitialized()
		{
			WithoutParameterlessConstructor result = XmlProcessor.Deserialize<WithoutParameterlessConstructor>("<WithoutParameterlessConstructor><Count>3</Count></WithoutParameterlessConstructor>");

			Assert.AreEqual(3, result.Count);
			Assert.IsNull(result.Label);
		}

		[Test]
		public void Json_ConstructorRunsOncePerCreatedObject()
		{
			Container result = JsonProcessor.Deserialize<Container>("{ \"Items\": [ {}, {}, {} ] }");

			Assert.AreEqual(3, result.Items.Count);
			Assert.AreEqual(3, WithDefaults.ConstructorCalls);
		}

		[Test]
		public void Xml_ConstructorRunsOncePerCreatedObject()
		{
			Container result = XmlProcessor.Deserialize<Container>("<Container><Items><Entry /><Entry /><Entry /></Items></Container>");

			Assert.AreEqual(3, result.Items.Count);
			Assert.AreEqual(3, WithDefaults.ConstructorCalls);
		}

		[Test]
		public void Json_DeserializingIntoAnExistingObjectDoesNotRunTheConstructor()
		{
			WithDefaults target = new WithDefaults();
			WithDefaults.ConstructorCalls = 0;
			JsonProcessor.Deserialize(target, "{ \"Delay\": 4 }");

			Assert.AreEqual(4f, target.Delay);
			Assert.AreEqual(0, WithDefaults.ConstructorCalls);
		}

		[Test]
		public void Json_ThrowingConstructor_ThrowsSerializationExceptionWithTheOriginalAsInner()
		{
			SerializationException e = Assert.Throws<SerializationException>(() => JsonProcessor.Deserialize<ThrowingConstructor>("{}"));
			Assert.IsInstanceOf<InvalidOperationException>(e.InnerException);
		}

		[Test]
		public void Xml_ThrowingConstructor_ThrowsSerializationExceptionWithTheOriginalAsInner()
		{
			SerializationException e = Assert.Throws<SerializationException>(() => XmlProcessor.Deserialize<ThrowingConstructor>("<ThrowingConstructor />"));
			Assert.IsInstanceOf<InvalidOperationException>(e.InnerException);
		}

		[Test]
		public void CreateInstance_UsesTheParameterlessConstructor()
		{
			WithDefaults result = (WithDefaults)SerializationUtilities.CreateInstance(typeof(WithDefaults));

			Assert.AreEqual(2f, result.Delay);
			Assert.AreEqual(1, WithDefaults.ConstructorCalls);
		}
	}
}
