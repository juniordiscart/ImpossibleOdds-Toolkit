using System.Collections.Generic;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Photon.WebRpc
{
    public class WebRpcUrlLookupConfiguration : LookupSerializationConfiguration<WebRpcUrlObjectAttribute, WebRpcUrlFieldAttribute>
    {
        public WebRpcUrlLookupConfiguration()
            : base((i) => new Dictionary<string, string>(i))
        { }
    }
}