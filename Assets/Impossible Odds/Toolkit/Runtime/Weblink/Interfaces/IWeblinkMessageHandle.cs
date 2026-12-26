using System.Collections;

namespace ImpossibleOdds.Weblink
{
	/// <summary>
	/// Handle that keeps track of messages in transit.
	/// </summary>
	public interface IWeblinkMessageHandle : IEnumerator
	{
		/// <summary>
		/// The request of this message.
		/// </summary>
		IWeblinkRequest Request
		{
			get;
		}

		/// <summary>
		/// The response of this message.
		/// </summary>
		IWeblinkResponse Response
		{
			get;
		}

		/// <summary>
		/// True when the message has completed, failed, or was stopped.
		/// </summary>
		bool IsDone
		{
			get;
		}

		/// <summary>
		/// True when the message was stopped before it could complete.
		/// </summary>
		bool IsStopped
		{
			get;
		}
	}

	public interface IWeblinkMessageHandle<out TRequest, out TResponse> : IWeblinkMessageHandle
	where TRequest : IWeblinkRequest
	where TResponse : IWeblinkResponse
	{
		/// <inheritdoc />
		new TRequest Request
		{
			get;
		}

		/// <inheritdoc />
		new TResponse Response
		{
			get;
		}
	}
}