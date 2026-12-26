namespace ImpossibleOdds.Http
{
	public sealed class HttpException : ImpossibleOddsException
	{
		public HttpException()
		{ }

		public HttpException(string errMsg)
		: base(errMsg)
		{ }
	}
}
