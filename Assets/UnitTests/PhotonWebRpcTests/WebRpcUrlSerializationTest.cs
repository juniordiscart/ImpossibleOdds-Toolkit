using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using ImpossibleOdds.Photon.WebRpc;
using ImpossibleOdds.Serialization;
using NUnit.Framework;
using UnityEngine;

namespace Tests.Photon
{
	/// <summary>
	/// Tests the value types supported in WebRPC URL parameters,
	/// and that a value of an unsupported type fails instead of being written as the name of a collection type.
	/// </summary>
	public class WebRpcUrlSerializationTest
	{
		[WebRpcUrlObject]
		public class Parameters
		{
			[WebRpcUrlField("amount")]
			public decimal Amount;
			[WebRpcUrlField("address")]
			public IPAddress Address;
			[WebRpcUrlField("endpoint")]
			public IPEndPoint EndPoint;
		}

		public class Unsupported
		{
			public int value = 1;
		}

		[WebRpcUrlObject]
		public class VectorParameter
		{
			[WebRpcUrlField("value")]
			public Vector2 Value = new Vector2(1f, 2f);
		}

		[WebRpcUrlObject]
		public class ListParameter
		{
			[WebRpcUrlField("value")]
			public List<int> Value = new List<int> { 1, 2 };
		}

		[WebRpcUrlObject]
		public class ObjectParameter
		{
			[WebRpcUrlField("value")]
			public Unsupported Value = new Unsupported();
		}

		private static SerializationContext Context => new SerializationContext(new WebRpcUrlSerializationDefinition());

		[Test]
		public void WritesDecimalAndIPValuesAsText()
		{
			IDictionary parameters = (IDictionary)Serializer.Serialize(new Parameters { Amount = 12.345m, Address = IPAddress.Parse("192.168.1.20"), EndPoint = new IPEndPoint(IPAddress.Parse("10.0.0.1"), 8080) }, Context);

			Assert.AreEqual("12.345", parameters["amount"]);
			Assert.AreEqual("192.168.1.20", parameters["address"]);
			Assert.AreEqual("10.0.0.1:8080", parameters["endpoint"]);
		}

		[Test]
		public void RoundTripsDecimalAndIPValues()
		{
			Parameters source = new Parameters { Amount = 12.345m, Address = IPAddress.Parse("192.168.1.20"), EndPoint = new IPEndPoint(IPAddress.Parse("10.0.0.1"), 8080) };

			Parameters result = (Parameters)Serializer.Deserialize(typeof(Parameters), Serializer.Serialize(source, Context), Context);

			Assert.AreEqual(source.Amount, result.Amount);
			Assert.AreEqual(source.Address, result.Address);
			Assert.AreEqual(source.EndPoint, result.EndPoint);
		}

		[TestCase(typeof(VectorParameter))]
		[TestCase(typeof(ListParameter))]
		[TestCase(typeof(ObjectParameter))]
		public void ParameterOfAnUnsupportedTypeThrows(Type holderType)
		{
			object holder = Activator.CreateInstance(holderType);
			Assert.Throws<SerializationException>(() => Serializer.Serialize(holder, Context));
		}
	}
}
