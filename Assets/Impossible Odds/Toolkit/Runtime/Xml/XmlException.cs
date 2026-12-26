namespace ImpossibleOdds.Xml
{
	public sealed class XmlException : ImpossibleOddsException
	{
		public XmlException()
		{ }

		public XmlException(string errMsg)
		: base(errMsg)
		{ }
	}
}
