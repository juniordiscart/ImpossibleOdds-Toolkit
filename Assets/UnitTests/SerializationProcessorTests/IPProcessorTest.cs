using System;
using System.Collections.Generic;
using System.Net;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using NUnit.Framework;

namespace Tests
{
	public class IPProcessorTest
	{
		private static TestSerializationDefinition StringDefinition => new TestSerializationDefinition(new HashSet<Type>() { typeof(string) });

		[TestCase("127.0.0.1")]
		[TestCase("::1")]
		[TestCase("fe80::1ff:fe23:4567:890a")]
		public void IPAddressRoundTrips(string address)
		{
			IPAddressProcessor processor = new IPAddressProcessor();
			IPAddress value = IPAddress.Parse(address);

			object serialized = processor.SerializeValue(StringDefinition, value);
			Assert.AreEqual(address, serialized);
			Assert.AreEqual(value, processor.DeserializeValue(StringDefinition, typeof(IPAddress), serialized));
		}

		[TestCase("192.168.0.1", 80, "192.168.0.1:80")]
		[TestCase("::1", 8080, "[::1]:8080")]
		[TestCase("fe80::1ff:fe23:4567:890a", 65535, "[fe80::1ff:fe23:4567:890a]:65535")]
		public void IPEndPointRoundTrips(string address, int port, string expected)
		{
			IPEndPointProcessor processor = new IPEndPointProcessor();
			IPEndPoint value = new IPEndPoint(IPAddress.Parse(address), port);

			object serialized = processor.SerializeValue(StringDefinition, value);
			Assert.AreEqual(expected, serialized, "An IPv6 address is put between brackets, to separate it from the port.");
			Assert.AreEqual(value, processor.DeserializeValue(StringDefinition, typeof(IPEndPoint), serialized));
		}

		[Test]
		public void SupportedTypeIsPassedThrough()
		{
			TestSerializationDefinition definition = new TestSerializationDefinition(new HashSet<Type>() { typeof(IPAddress), typeof(IPEndPoint) });
			IPAddress address = IPAddress.Loopback;
			IPEndPoint endPoint = new IPEndPoint(address, 1);

			Assert.AreSame(address, new IPAddressProcessor().SerializeValue(definition, address));
			Assert.AreSame(endPoint, new IPEndPointProcessor().SerializeValue(definition, endPoint));
		}

		[TestCase("not an address")]
		[TestCase("")]
		[TestCase("1")]
		[TestCase("1.2")]
		[TestCase("1.2.3")]
		[TestCase("4294967295")]
		[TestCase("0x7f.0.0.1")]
		[TestCase("010.0.0.1")]
		[TestCase("001.002.003.004")]
		public void InvalidIPAddressThrows(string value)
		{
			Assert.Throws<SerializationException>(() => new IPAddressProcessor().DeserializeValue(StringDefinition, typeof(IPAddress), value));
		}

		[TestCase("192.168.0.1")]
		[TestCase("192.168.0.1:")]
		[TestCase("192.168.0.1:70000")]
		[TestCase("192.168.0.1:-1")]
		[TestCase("::1:80")]
		[TestCase("host:80")]
		[TestCase("1:80")]
		[TestCase("010.0.0.1:80")]
		public void InvalidIPEndPointThrows(string value)
		{
			Assert.Throws<SerializationException>(() => new IPEndPointProcessor().DeserializeValue(StringDefinition, typeof(IPEndPoint), value));
		}

		[TestCase("0.0.0.0")]
		[TestCase("255.255.255.255")]
		[TestCase("10.0.0.1")]
		[TestCase("[::1]")]
		[TestCase("fe80::1%3")]
		[TestCase("::ffff:1.2.3.4")]
		public void StandardAddressFormsAreRead(string value)
		{
			string expected = value.Trim('[', ']');
			Assert.AreEqual(IPAddress.Parse(expected), new IPAddressProcessor().DeserializeValue(StringDefinition, typeof(IPAddress), value));
		}

		[Test]
		public void SurroundingWhitespaceIsIgnoredByBoth()
		{
			Assert.AreEqual(IPAddress.Parse("127.0.0.1"), new IPAddressProcessor().DeserializeValue(StringDefinition, typeof(IPAddress), " 127.0.0.1 "));
			Assert.AreEqual(new IPEndPoint(IPAddress.Parse("127.0.0.1"), 80), new IPEndPointProcessor().DeserializeValue(StringDefinition, typeof(IPEndPoint), " 127.0.0.1:80 "));
		}

		[Test]
		public void OtherValuesAreNotAccepted()
		{
			TestSerializationDefinition definition = StringDefinition;

			Assert.IsFalse(new IPAddressProcessor().CanSerialize("127.0.0.1", definition));
			Assert.IsFalse(new IPAddressProcessor().CanDeserialize(typeof(string), "127.0.0.1", definition));
			Assert.IsFalse(new IPAddressProcessor().CanDeserialize(typeof(IPAddress), 5, definition));
			Assert.IsFalse(new IPEndPointProcessor().CanSerialize(IPAddress.Loopback, definition));
			Assert.IsFalse(new IPEndPointProcessor().CanDeserialize(typeof(IPEndPoint), null, definition));
			Assert.IsFalse(new IPAddressProcessor().CanSerialize(IPAddress.Loopback, new TestSerializationDefinition(new HashSet<Type>())));
		}
	}
}
