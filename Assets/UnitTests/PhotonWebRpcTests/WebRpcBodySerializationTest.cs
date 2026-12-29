using System.Collections;
using System.Collections.Generic;
using System.Net;
using ImpossibleOdds.Photon.WebRpc;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;
using UnityEngine;

namespace Tests.Photon
{
	/// <summary>
	/// Tests the WebRPC body definition: member keys, null members, anonymous objects, IP values, type information,
	/// and sequences written in a form Photon can send.
	/// </summary>
	public class WebRpcBodySerializationTest
	{
		[WebRpcObject]
		public class Body
		{
			[WebRpcField("Optional")]
			public string Optional;
			[WebRpcField("Required"), WebRpcRequired]
			public string Required;
			[WebRpcField("Extra")]
			public object Extra;
			[WebRpcField("Address")]
			public IPAddress Address;
			[WebRpcField("EndPoint")]
			public IPEndPoint EndPoint;
		}

		[WebRpcObject]
		public class NullRulesBody
		{
			[WebRpcField("Included", NullValueHandling = NullValueHandling.Include)]
			public string Included;
			[WebRpcField("Ignored", NullValueHandling = NullValueHandling.Ignore)]
			public string Ignored;
			[WebRpcField("Plain")]
			public string Plain;
			[WebRpcField("Count")]
			public int Count;
		}

		[WebRpcObject]
		public class NullCheckedBody
		{
			[WebRpcField("Name"), WebRpcRequired(NullCheck = true)]
			public string Name;
		}

		[WebRpcObject]
		public class KeyRulesBody
		{
			[WebRpcField]
			public int Unnamed;

			[WebRpcField("custom")]
			public string Named;

			[WebRpcField]
			public string Property { get; set; }

			[WebRpcField("prop")]
			public int NamedProperty { get; set; }
		}

		[WebRpcType(typeof(Cat), Value = "cat")]
		[WebRpcObject]
		public class Animal
		{
			[WebRpcField("name")]
			public string Name;
		}

		[WebRpcObject]
		public class Cat : Animal
		{ }

		[WebRpcArray]
		public class Entry
		{
			[WebRpcIndex(0)]
			public int Score;
		}

		[WebRpcObject]
		public class SequenceBody
		{
			[WebRpcField("list")]
			public List<int> List = new List<int> { 1, 2 };
			[WebRpcField("entry")]
			public Entry Entry = new Entry { Score = 7 };
			[WebRpcField("position")]
			public Vector3 Position = new Vector3(1f, 2f, 3f);
		}

		private static SerializationContext Context => new SerializationContext(new WebRpcBodySerializationDefinition());

		private static SerializationContext IgnoringContext => new SerializationContext(new WebRpcBodySerializationDefinition { NullValueHandling = NullValueHandling.Ignore });

		[Test]
		public void NullMembersAreWrittenByDefault()
		{
			IDictionary result = (IDictionary)Serializer.Serialize(new Body(), Context);

			Assert.AreEqual(5, result.Count);
			Assert.IsTrue(result.Contains("Optional"));
			Assert.IsNull(result["Optional"]);
		}

		[Test]
		public void NullMembersAreLeftOutWhenIgnoredUnlessRequired()
		{
			IDictionary result = (IDictionary)Serializer.Serialize(new Body(), new SerializationContext(new WebRpcBodySerializationDefinition { NullValueHandling = NullValueHandling.Ignore }));

			Assert.AreEqual(1, result.Count);
			Assert.IsTrue(result.Contains("Required"));
			Assert.IsNull(result["Required"]);
		}

		[Test]
		public void AnonymousObjectIsWrittenAsLookup()
		{
			IDictionary result = (IDictionary)Serializer.Serialize(new Body { Required = "r", Extra = new { id = 5 } }, Context);

			IDictionary extra = (IDictionary)result["Extra"];
			Assert.AreEqual(5, extra["id"]);
		}

		[Test]
		public void IPValuesRoundTrip()
		{
			Body source = new Body
			{
				Required = "r",
				Address = IPAddress.Parse("192.168.1.10"),
				EndPoint = new IPEndPoint(IPAddress.Loopback, 5055)
			};

			IDictionary data = (IDictionary)Serializer.Serialize(source, Context);
			Assert.AreEqual("192.168.1.10", data["Address"]);
			Assert.AreEqual("127.0.0.1:5055", data["EndPoint"]);

			Body result = (Body)Serializer.Deserialize(typeof(Body), data, Context);
			Assert.AreEqual(source.Address, result.Address);
			Assert.AreEqual(source.EndPoint, result.EndPoint);
		}

		[Test]
		public void MemberOverridesTakePrecedenceOverTheDefinition()
		{
			IDictionary included = (IDictionary)Serializer.Serialize(new NullRulesBody(), Context);
			CollectionAssert.AreEquivalent(new[] { "Included", "Plain", "Count" }, included.Keys);

			IDictionary ignored = (IDictionary)Serializer.Serialize(new NullRulesBody(), IgnoringContext);
			CollectionAssert.AreEquivalent(new[] { "Included", "Count" }, ignored.Keys);
		}

		[Test]
		public void NullCheckedRequiredMemberThrowsWhenWritten()
		{
			Assert.Throws<SerializationException>(() => Serializer.Serialize(new NullCheckedBody(), Context));
		}

		[Test]
		public void NullClearsExistingValueAndMissingIsUntouched()
		{
			NullRulesBody target = new NullRulesBody { Plain = "old", Ignored = "keep" };
			Serializer.Deserialize(target, new Dictionary<string, object> { { "Plain", null }, { "Count", 3 } }, Context);

			Assert.IsNull(target.Plain);
			Assert.AreEqual("keep", target.Ignored);
			Assert.AreEqual(3, target.Count);
		}

		[Test]
		public void FieldsAndPropertiesAreKeyedByTheirKeyOrName()
		{
			KeyRulesBody source = new KeyRulesBody { Unnamed = 1, Named = "a", Property = "b", NamedProperty = 2 };

			IDictionary data = (IDictionary)Serializer.Serialize(source, Context);
			Assert.AreEqual(1, data["Unnamed"]);
			Assert.AreEqual("a", data["custom"]);
			Assert.AreEqual("b", data["Property"]);
			Assert.AreEqual(2, data["prop"]);
			Assert.AreEqual(4, data.Count);

			// A response is read back with the same keys.
			KeyRulesBody result = (KeyRulesBody)Serializer.Deserialize(typeof(KeyRulesBody), data, Context);
			Assert.AreEqual(1, result.Unnamed);
			Assert.AreEqual("a", result.Named);
			Assert.AreEqual("b", result.Property);
			Assert.AreEqual(2, result.NamedProperty);
		}
	
		[Test]
		public void TypeInformationIsWrittenUnderTheConfiguredKey()
		{
			SerializationContext context = new SerializationContext(new WebRpcBodySerializationDefinition { TypeResolutionKey = "$kind" });

			IDictionary data = (IDictionary)Serializer.Serialize(new Cat { Name = "Tom" }, context);
			Assert.AreEqual("cat", data["$kind"]);
			Assert.IsFalse(data.Contains("jsi:type"), "The default key is replaced.");

			Animal result = Serializer.Deserialize<Animal>(data, context);
			Assert.AreEqual(typeof(Cat), result.GetType());
			Assert.AreEqual("Tom", result.Name);
		}

		[Test]
		public void SequencesAreWrittenAsObjectArrays()
		{
			// Photon can send object arrays, but not lists. This includes Unity types written as arrays.
			WebRpcBodySerializationDefinition definition = new WebRpcBodySerializationDefinition();
			definition.UpdateUnityPrimitiveRepresentation(PrimitiveProcessingMethod.Sequence);
			SerializationContext context = new SerializationContext(definition);

			IDictionary data = (IDictionary)Serializer.Serialize(new SequenceBody(), context);
			Assert.AreEqual(typeof(object[]), data["list"].GetType());
			CollectionAssert.AreEqual(new object[] { 1, 2 }, (object[])data["list"]);
			Assert.AreEqual(typeof(object[]), data["entry"].GetType());
			CollectionAssert.AreEqual(new object[] { 7 }, (object[])data["entry"]);
			Assert.AreEqual(typeof(object[]), data["position"].GetType());
			CollectionAssert.AreEqual(new object[] { 1f, 2f, 3f }, (object[])data["position"]);

			SequenceBody result = (SequenceBody)Serializer.Deserialize(typeof(SequenceBody), data, context);
			Assert.AreEqual(new Vector3(1f, 2f, 3f), result.Position);
		}
	}
}
