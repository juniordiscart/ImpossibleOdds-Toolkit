using System.Collections;
using System.Collections.Generic;
using System.Net;
using ImpossibleOdds.Http;
using ImpossibleOdds.Json;
using ImpossibleOdds.Serialization;
using NUnit.Framework;
using UnityEngine;

namespace Tests.Weblink
{
	/// <summary>
	/// Tests the HTTP body definition: request bodies keep the JSON type of their values, the HTTP body attributes are used
	/// to write requests and read structured responses, and null members follow the definition and member settings.
	/// </summary>
	public class HttpBodySerializationTest
	{
		[HttpBodyObject]
		public class BodyInner
		{
			[HttpBodyField]
			public int Value;
		}

		[HttpBodyArray]
		public class BodyPair
		{
			[HttpBodyIndex(0)]
			public string Label;
			[HttpBodyIndex(1)]
			public int Amount;
		}

		[HttpBodyObject]
		public class BodyRequest : IHttpPostRequest
		{
			[HttpBodyField]
			public int Score;
			[HttpBodyField]
			public bool Flag;
			[HttpBodyField]
			public double Ratio;
			[HttpBodyField]
			public string Name;
			[HttpBodyField]
			public BodyInner Inner;
			[HttpBodyField]
			public List<int> Values;
			[HttpBodyField]
			public BodyPair Pair;
			[HttpBodyField]
			public Vector3 Position;

			public string URL => "http://127.0.0.1/";
		}

		[HttpBodyObject]
		public class NullableBodyRequest : IHttpPostRequest
		{
			[HttpBodyField]
			public string Optional;
			[HttpBodyField, HttpBodyRequired]
			public string Required;
			[HttpBodyField]
			public object Extra;
			[HttpBodyField]
			public IPAddress Address;
			[HttpBodyField]
			public IPEndPoint EndPoint;

			public string URL => "http://127.0.0.1/";
		}

		/// <summary>
		/// A PATCH-style request: only the fields to change are sent, and a null value clears a field on the server.
		/// </summary>
		[HttpBodyObject]
		public class PatchRequest : IHttpPostRequest
		{
			[HttpBodyField(NullValueHandling = NullValueHandling.Ignore)]
			public string Name;
			[HttpBodyField(NullValueHandling = NullValueHandling.Include)]
			public string Nickname;

			public string URL => "http://127.0.0.1/";
		}

		[HttpBodyObject]
		public class NullRulesBody
		{
			[HttpBodyField]
			public string FollowsDefinition;
			[HttpBodyField]
			public int Count;
			[HttpBodyField]
			public string Text;
		}

		[HttpBodyObject]
		public class NullCheckedBody : IHttpPostRequest
		{
			[HttpBodyField, HttpBodyRequired(NullCheck = true)]
			public string Name;

			public string URL => "http://127.0.0.1/";
		}

		private static JsonOptions BodyOptions()
		{
			return new JsonOptions { SerializationDefinition = new HttpBodySerializationDefinition() };
		}

		private static BodyRequest CreateRequest()
		{
			return new BodyRequest
			{
				Score = 42,
				Flag = true,
				Ratio = 0.5,
				Name = "player",
				Inner = new BodyInner { Value = 7 },
				Values = new List<int> { 1, 2, 3 },
				Pair = new BodyPair { Label = "gold", Amount = 10 },
				Position = new Vector3(1f, 2f, 3f)
			};
		}

		private static string GeneratePostBody(BodyRequest request)
		{
			// The configurator the HTTP messenger uses by default to create the body of a POST request.
			return new HttpMessenger.DefaultMessageConfigurator().GenerateRequestPostBody(request);
		}

		[Test]
		public void PostBodyKeepsJsonValueTypes()
		{
			Dictionary<string, object> body = (Dictionary<string, object>)JsonProcessor.Deserialize(GeneratePostBody(CreateRequest()));

			Assert.AreEqual(42, body["Score"]);
			Assert.AreEqual(true, body["Flag"]);
			Assert.AreEqual(0.5, body["Ratio"]);
			Assert.AreEqual("player", body["Name"]);

			Assert.IsInstanceOf<Dictionary<string, object>>(body["Inner"]);
			Assert.AreEqual(7, ((Dictionary<string, object>)body["Inner"])["Value"]);

			CollectionAssert.AreEqual(new object[] { 1, 2, 3 }, (IList)body["Values"]);
			CollectionAssert.AreEqual(new object[] { "gold", 10 }, (IList)body["Pair"]);

			Assert.IsInstanceOf<Dictionary<string, object>>(body["Position"]);
			Assert.AreEqual(2, ((Dictionary<string, object>)body["Position"])["y"]);
		}

		[Test]
		public void PostBodyRoundTrips()
		{
			JsonOptions options = new JsonOptions()
			{
				SerializationDefinition = new HttpBodySerializationDefinition()
			};

			BodyRequest result = JsonProcessor.Deserialize<BodyRequest>(GeneratePostBody(CreateRequest()), options);

			Assert.AreEqual(42, result.Score);
			Assert.IsTrue(result.Flag);
			Assert.AreEqual(0.5, result.Ratio);
			Assert.AreEqual("player", result.Name);
			Assert.AreEqual(7, result.Inner.Value);
			CollectionAssert.AreEqual(new[] { 1, 2, 3 }, result.Values);
			Assert.AreEqual("gold", result.Pair.Label);
			Assert.AreEqual(10, result.Pair.Amount);
			Assert.AreEqual(new Vector3(1f, 2f, 3f), result.Position);
		}

		[Test]
		public void DeserializesOntoExistingLookupObject()
		{
			// Deserializing onto an existing object only reads the members it defines, found using the definition's configurations.
			// Using the JSON attributes instead would read none of the HTTP body members.
			BodyInner target = new BodyInner();
			JsonProcessor.Deserialize(target, "{\"Value\":7,\"Other\":1}", new JsonOptions { SerializationDefinition = new HttpBodySerializationDefinition() });

			Assert.AreEqual(7, target.Value);
		}

		[Test]
		public void DeserializesOntoExistingSequenceObject()
		{
			BodyPair target = new BodyPair();
			JsonProcessor.Deserialize(target, "[\"label\",3,\"extra\"]", new JsonOptions { SerializationDefinition = new HttpBodySerializationDefinition() });

			Assert.AreEqual("label", target.Label);
			Assert.AreEqual(3, target.Amount);
		}

		[Test]
		public void NullBodyMembersAreWrittenByDefault()
		{
			string body = new HttpMessenger.DefaultMessageConfigurator().GenerateRequestPostBody(new NullableBodyRequest());
			Assert.AreEqual("{\"Optional\":null,\"Required\":null,\"Extra\":null,\"Address\":null,\"EndPoint\":null}", body);
		}

		[Test]
		public void NullBodyMembersAreLeftOutWhenIgnoredUnlessRequired()
		{
			HttpBodySerializationDefinition bodyDefinition = new HttpBodySerializationDefinition { NullValueHandling = NullValueHandling.Ignore };
			HttpMessenger.DefaultMessageConfigurator configurator = new HttpMessenger.DefaultMessageConfigurator(bodyDefinition, new HttpUrlSerializationDefinition(), new HttpHeaderSerializationDefinition());

			Assert.AreEqual("{\"Required\":null}", configurator.GenerateRequestPostBody(new NullableBodyRequest()));
		}

		[TestCase(NullValueHandling.Include)]
		[TestCase(NullValueHandling.Ignore)]
		public void MembersChooseWhetherTheirNullIsSentWhateverTheDefinitionSays(NullValueHandling definitionHandling)
		{
			// Leaving out Name keeps it unchanged on the server, while the null Nickname clears it.
			HttpBodySerializationDefinition bodyDefinition = new HttpBodySerializationDefinition { NullValueHandling = definitionHandling };
			HttpMessenger.DefaultMessageConfigurator configurator = new HttpMessenger.DefaultMessageConfigurator(bodyDefinition, new HttpUrlSerializationDefinition(), new HttpHeaderSerializationDefinition());

			Assert.AreEqual("{\"Nickname\":null}", configurator.GenerateRequestPostBody(new PatchRequest()));
		}

		[Test]
		public void AnonymousObjectInBodyIsWrittenAsObject()
		{
			string body = new HttpMessenger.DefaultMessageConfigurator().GenerateRequestPostBody(new NullableBodyRequest { Required = "r", Extra = new { id = 5, tags = new[] { "a" } } });
			StringAssert.Contains("\"Extra\":{\"id\":5,\"tags\":[\"a\"]}", body);
		}

		[Test]
		public void IPValuesInBodyRoundTrip()
		{
			NullableBodyRequest source = new NullableBodyRequest
			{
				Required = "r",
				Address = IPAddress.Parse("10.0.0.1"),
				EndPoint = new IPEndPoint(IPAddress.IPv6Loopback, 443)
			};

			string body = new HttpMessenger.DefaultMessageConfigurator().GenerateRequestPostBody(source);
			StringAssert.Contains("\"Address\":\"10.0.0.1\"", body);
			StringAssert.Contains("\"EndPoint\":\"[::1]:443\"", body);

			NullableBodyRequest result = JsonProcessor.Deserialize<NullableBodyRequest>(body, new JsonOptions { SerializationDefinition = new HttpBodySerializationDefinition() });
			Assert.AreEqual(source.Address, result.Address);
			Assert.AreEqual(source.EndPoint, result.EndPoint);
		}

		[Test]
		public void NullCheckedRequiredBodyMemberThrowsWhenWritten()
		{
			Assert.Throws<SerializationException>(() => new HttpMessenger.DefaultMessageConfigurator().GenerateRequestPostBody(new NullCheckedBody()));
		}

		[Test]
		public void NullInResponseBodyClearsExistingValue()
		{
			NullRulesBody target = new NullRulesBody { Text = "old", FollowsDefinition = "keep" };
			JsonProcessor.Deserialize(target, "{\"Text\":null,\"Count\":2}", BodyOptions());

			Assert.IsNull(target.Text);
			Assert.AreEqual("keep", target.FollowsDefinition, "A missing member is left untouched.");
			Assert.AreEqual(2, target.Count);
		}
	}
}
