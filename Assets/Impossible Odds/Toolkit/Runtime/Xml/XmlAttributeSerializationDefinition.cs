using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using ImpossibleOdds.Serialization;
using ImpossibleOdds.Serialization.Processors;
using ImpossibleOdds.Xml.Processors;

namespace ImpossibleOdds.Xml
{

	public class XmlAttributeSerializationDefinition : ISerializationDefinition
	{
		private readonly ISerializationProcessor[] serializationProcessors;
		private readonly IDeserializationProcessor[] deserializationProcessors;

		/// <inheritdoc />
		public IReadOnlyList<ISerializationProcessor> SerializationProcessors => serializationProcessors;

		/// <inheritdoc />
		public IReadOnlyList<IDeserializationProcessor> DeserializationProcessors => deserializationProcessors;

		/// <inheritdoc />
		public HashSet<Type> SupportedTypes { get; }

		public XmlAttributeSerializationDefinition()
		{
			SupportedTypes = new HashSet<Type>()
			{
				typeof(short),
				typeof(int),
				typeof(long),
				typeof(float),
				typeof(double),
				typeof(bool),
				typeof(string),
				typeof(char),
				typeof(XAttribute)
			};

			List<IProcessor> processors = new List<IProcessor>()
			{
				new NullValueProcessor(),
				new ExactMatchProcessor(),
				new EnumProcessor()
				{
					AliasFeature = new EnumAliasFeature<XmlEnumStringAttribute, XmlEnumAliasAttribute>()
				},
				new XmlPrimitiveTypeProcessor(),
				new DecimalProcessor(),
				new DateTimeProcessor(),
				new TimeSpanProcessor(),
				new VersionProcessor(),
				new GuidProcessor(),
				new IPAddressProcessor(),
				new IPEndPointProcessor(),
				new StringProcessor(),
			};

			serializationProcessors = processors.Where(p => p is ISerializationProcessor).Cast<ISerializationProcessor>().ToArray();
			deserializationProcessors = processors.Where(p => p is IDeserializationProcessor).Cast<IDeserializationProcessor>().ToArray();
		}
	}
}