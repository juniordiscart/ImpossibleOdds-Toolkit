using System;

namespace ImpossibleOdds.Xml
{
	public sealed class XmlException : ImpossibleOddsException
	{
		public XmlException()
		{ }

		public XmlException(string errMsg)
		: base(errMsg)
		{ }

		public XmlException(string errMsg, Exception innerException)
		: base(errMsg, innerException)
		{ }
	}
}
