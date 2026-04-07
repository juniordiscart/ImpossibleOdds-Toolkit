using ImpossibleOdds.Weblink;

namespace ImpossibleOdds.Http
{
	public interface IHttpRequest : IWeblinkRequest
	{
		string URL
		{
			get;
		}
	}
}
