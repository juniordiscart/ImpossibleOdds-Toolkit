using System.Collections.Generic;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Http
{
    public class HttpUrlLookupConfiguration : LookupSerializationConfiguration<HttpUrlObjectAttribute, HttpUrlFieldAttribute>
    {
        public HttpUrlLookupConfiguration()
            : base((i) => new Dictionary<string, string>())
        { }
    }
}