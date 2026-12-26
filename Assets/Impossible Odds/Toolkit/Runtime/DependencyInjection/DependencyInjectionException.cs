namespace ImpossibleOdds.DependencyInjection
{
	public sealed class DependencyInjectionException : ImpossibleOddsException
	{
		public DependencyInjectionException()
		{ }

		public DependencyInjectionException(string errMsg)
		: base(errMsg)
		{ }
	}
}
