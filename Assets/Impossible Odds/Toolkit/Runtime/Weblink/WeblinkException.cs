namespace ImpossibleOdds.Weblink
{
	public sealed class WeblinkException : ImpossibleOddsException
	{
		public WeblinkException()
		{ }

		public WeblinkException(string errMsg)
		: base(errMsg)
		{ }
	}
}
