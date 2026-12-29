using System.Collections.Generic;
using UnityEngine.Networking;

namespace ImpossibleOdds.Http
{
	/// <summary>
	/// Interface to denote that the request should be sent as an HTTP POST request with multipart/form-data content, e.g. to upload files.
	/// </summary>
	public interface IHttpMultiPartPostRequest : IHttpRequest
	{
		/// <summary>
		/// The form sections to be sent in the request.
		/// </summary>
		IEnumerable<IMultipartFormSection> FormSections
		{
			get;
		}
	}
}
