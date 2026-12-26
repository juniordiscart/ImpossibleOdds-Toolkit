namespace ImpossibleOdds.StateMachines
{
	public class StateMachineException : ImpossibleOddsException
	{
		public StateMachineException()
		{ }

		public StateMachineException(string errMsg)
		: base(errMsg)
		{ }
	}
}
