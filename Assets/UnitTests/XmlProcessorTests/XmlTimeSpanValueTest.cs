using System;
using System.Xml.Linq;
using ImpossibleOdds.Xml;
using NUnit.Framework;

namespace Tests
{
	public class XmlTimeSpanValueTest
	{
		[XmlObject]
		public class Timer
		{
			[XmlAttribute]
			public TimeSpan Duration;

			[XmlElement]
			public TimeSpan Elapsed;

			[XmlElement]
			public TimeSpan? Remaining;
		}

		[Test]
		public void TimeSpansRoundTripAsAttributesAndElements()
		{
			Timer source = new Timer
			{
				Duration = new TimeSpan(1, 2, 3, 4, 500),
				Elapsed = new TimeSpan(-5, -6, -7),
				Remaining = TimeSpan.FromTicks(1)
			};

			string xml = XmlProcessor.Serialize(source);
			XElement root = XDocument.Parse(xml).Root;
			Assert.AreEqual("1.02:03:04.5000000", (string)root.Attribute("Duration"));
			Assert.AreEqual("-05:06:07", (string)root.Element("Elapsed"));
			Assert.AreEqual("00:00:00.0000001", (string)root.Element("Remaining"));

			Timer result = XmlProcessor.Deserialize<Timer>(xml);
			Assert.AreEqual(source.Duration, result.Duration);
			Assert.AreEqual(source.Elapsed, result.Elapsed);
			Assert.AreEqual(source.Remaining, result.Remaining);
		}
	}
}
