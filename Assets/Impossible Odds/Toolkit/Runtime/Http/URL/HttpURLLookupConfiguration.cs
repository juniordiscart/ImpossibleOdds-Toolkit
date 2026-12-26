using System.Collections.Generic;
using ImpossibleOdds.Serialization;

namespace ImpossibleOdds.Http
{
    public class HttpURLLookupConfiguration : LookupSerializationConfiguration<HttpURLObjectAttribute, HttpURLFieldAttribute>
    {
        public HttpURLLookupConfiguration()
            : base((i) => new Dictionary<string, string>())
        { }
    }
}