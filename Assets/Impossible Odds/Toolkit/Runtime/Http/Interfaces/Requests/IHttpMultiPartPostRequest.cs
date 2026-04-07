using System.Collections.Generic;
using UnityEngine.Networking;

namespace ImpossibleOdds.Http
{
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

