using System.Net;
using System.Xml.Linq;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	public class XmlIPValueTest
	{
		[XmlObject]
		public class Server
		{
			[XmlAttribute]
			public IPAddress Address;

			[XmlAttribute]
			public IPEndPoint AttributeEndPoint;

			[XmlElement]
			public IPEndPoint EndPoint;

			[XmlElement]
			public IPAddress ElementAddress;
		}

		[Test]
		public void IPValuesRoundTripAsAttributesAndElements()
		{
			Server source = new Server
			{
				Address = IPAddress.Parse("10.1.2.3"),
				AttributeEndPoint = new IPEndPoint(IPAddress.Parse("10.1.2.4"), 81),
				EndPoint = new IPEndPoint(IPAddress.Parse("fe80::1"), 8080),
				ElementAddress = IPAddress.IPv6Loopback
			};

			string xml = XmlProcessor.Serialize(source);
			XElement root = XDocument.Parse(xml).Root;
			Assert.AreEqual("10.1.2.3", (string)root.Attribute("Address"));
			Assert.AreEqual("10.1.2.4:81", (string)root.Attribute("AttributeEndPoint"));
			Assert.AreEqual("[fe80::1]:8080", (string)root.Element("EndPoint"));
			Assert.AreEqual("::1", (string)root.Element("ElementAddress"));

			Server result = XmlProcessor.Deserialize<Server>(xml);
			Assert.AreEqual(source.Address, result.Address);
			Assert.AreEqual(source.AttributeEndPoint, result.AttributeEndPoint);
			Assert.AreEqual(source.EndPoint, result.EndPoint);
			Assert.AreEqual(source.ElementAddress, result.ElementAddress);
		}
	}
}
