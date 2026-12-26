namespace ImpossibleOdds.Examples.Xml
{
	using System;
	using System.Text;
	using UnityEngine;
	using ImpossibleOdds.Xml;

	[XmlObject]
	public class Actor
	{
		public static StringBuilder SerializationLog
		{
			get;
			set;
		}

		[XmlAttribute("Name"), XmlRequired(NullCheck = true)]
		private string name = string.Empty;
		[XmlElement("Biography")]
		private string bio = string.Empty;
		[XmlElement("DateOfBirth")]
		private DateTime dateOfBirth = DateTime.MinValue;
		[XmlCData("Picture")]
		private byte[] rawPictureData = null;

		private Texture2D picture = null;

		public string Name
		{
			get => name;
			set => name = value;
		}

		public string Biography
		{
			get => bio;
			set => bio = value;
		}

		public DateTime DateOfBirth
		{
			get => dateOfBirth;
			set => dateOfBirth = value;
		}

		private Texture2D Picture
		{
			get => picture;
			set => picture = value;
		}

		[OnXmlSerializing]
		private void OnSerializing()
		{
			SerializationLog.AppendLine($"Serializing actor with name {Name}.");
			rawPictureData = (picture != null) ? picture.EncodeToPNG() : null;
		}

		[OnXmlSerialized]
		private void OnSerialized()
		{
			SerializationLog.AppendLine($"Serialized actor with name {Name}.");
			rawPictureData = null;  // Clear the data again after serialization.
		}

		[OnXmlDeserializing]
		private void OnDeserializing()
		{
			SerializationLog.AppendLine("Deserializing actor. No name available yet.");
			rawPictureData = null;  // Clear the data before deserialization.
		}

		[OnXmlDeserialized]
		private void OnDeserialized()
		{
			SerializationLog.AppendLine($"Deserialized actor with name {Name}.");

			if ((rawPictureData != null) && (rawPictureData.Length > 0))
			{
				picture = new Texture2D(2, 2);
				picture.LoadImage(rawPictureData);
				rawPictureData = null;  // Clear the data as we don't need it anymore now.
				SerializationLog.AppendLine($"Actor {Name} has a profile picture of size {picture.width}x{picture.height}.");
			}
		}
	}
}
