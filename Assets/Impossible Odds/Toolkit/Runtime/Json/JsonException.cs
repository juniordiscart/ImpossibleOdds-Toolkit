using System;

namespace ImpossibleOdds.Json
{
	public sealed class JsonException : ImpossibleOddsException
	{
		public JsonException()
		{ }

		public JsonException(string errMsg)
		: base(errMsg)
		{ }

		/// <summary>
		/// An exception caused by another one, which is kept as the inner exception, along with its stack trace.
		/// </summary>
		/// <param name="errMsg">The error message.</param>
		/// <param name="innerException">The exception that caused this one.</param>
		public JsonException(string errMsg, Exception innerException)
		: base(errMsg, innerException)
		{ }
	}
}
