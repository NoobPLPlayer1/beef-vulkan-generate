using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace BeefConstruct
{
	[XmlRoot(ElementName = "platform")]
	public record Platform
	{
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "protect")]
		public string Protect { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
	}

	[XmlRoot(ElementName = "platforms")]
	public record Platforms
	{
		[XmlElement(ElementName = "platform")]
		public List<Platform> Platform { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
	}

	[XmlRoot(ElementName = "tag")]
	public record Tag
	{
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "author")]
		public string Author { get; set; }
		[XmlAttribute(AttributeName = "contact")]
		public string Contact { get; set; }
	}

	[XmlRoot(ElementName = "tags")]
	public record Tags
	{
		[XmlElement(ElementName = "tag")]
		public List<Tag> Tag { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
	}

	[XmlRoot(ElementName = "type")]
	public record Type
	{
		[XmlAttribute(AttributeName = "name")]
		public string _Name { get; set; }
		[XmlElement(ElementName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "category")]
		public string Category { get; set; }
		[XmlText]
		public string Text { get; set; }
		[XmlAttribute(AttributeName = "requires")]
		public string Requires { get; set; }
		[XmlElement(ElementName = "type")]
		public List<string> DataType { get; set; }
		[XmlAttribute(AttributeName = "alias")]
		public string Alias { get; set; }
		[XmlAttribute(AttributeName = "bitvalues")]
		public string Bitvalues { get; set; }
		[XmlAttribute(AttributeName = "objtypeenum")]
		public string Objtypeenum { get; set; }
		[XmlAttribute(AttributeName = "parent")]
		public string Parent { get; set; }
		[XmlElement(ElementName = "member")]
		public List<Member> Member { get; set; }
		[XmlAttribute(AttributeName = "returnedonly")]
		public string Returnedonly { get; set; }
		[XmlAttribute(AttributeName = "structextends")]
		public string Structextends { get; set; }
		[XmlElement(ElementName = "comment")]
		public List<string> Comment { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string _Comment { get; set; }
		[XmlAttribute(AttributeName = "allowduplicate")]
		public string Allowduplicate { get; set; }
	}

	[XmlRoot(ElementName = "member")]
	public record Member
	{
		[XmlElement(ElementName = "type")]
		public string Type { get; set; }
		[XmlElement(ElementName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "optional")]
		public string Optional { get; set; }
		[XmlAttribute(AttributeName = "noautovalidity")]
		public bool Noautovalidity { get; set; }
		[XmlAttribute(AttributeName = "limittype")]
		public string Limittype { get; set; }
		[XmlElement(ElementName = "enum")]
		public string Enum { get; set; }
		[XmlElement(ElementName = "comment")]
		public string Comment { get; set; }
		[XmlAttribute(AttributeName = "values")]
		public string Values { get; set; }
		[XmlAttribute(AttributeName = "len")]
		public string Len { get; set; }
		[XmlAttribute(AttributeName = "altlen")]
		public string Altlen { get; set; }
		[XmlAttribute(AttributeName = "objecttype")]
		public string Objecttype { get; set; }
		[XmlAttribute(AttributeName = "externsync")]
		public string Externsync { get; set; }
		[XmlAttribute(AttributeName = "selection")]
		public string Selection { get; set; }
		[XmlAttribute(AttributeName = "selector")]
		public string Selector { get; set; }

		[XmlText]
		public List<string> Text { get; set; }
	}

	[XmlRoot(ElementName = "types")]
	public record Types
	{
		[XmlElement(ElementName = "type")]
		public List<Type> Type { get; set; }
		[XmlElement(ElementName = "comment")]
		public List<string> Comment { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string _Comment { get; set; }
	}

	[XmlRoot(ElementName = "enum")]
	public record Enum
	{
		[XmlAttribute(AttributeName = "type")]
		public string Type { get; set; }
		[XmlAttribute(AttributeName = "value")]
		public string Value { get; set; }
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "alias")]
		public string Alias { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
		[XmlAttribute(AttributeName = "bitpos")]
		public string Bitpos { get; set; }
		[XmlAttribute(AttributeName = "extends")]
		public string Extends { get; set; }
		[XmlAttribute(AttributeName = "extnumber")]
		public string Extnumber { get; set; }
		[XmlAttribute(AttributeName = "offset")]
		public string Offset { get; set; }
		[XmlAttribute(AttributeName = "dir")]
		public string Dir { get; set; }
		[XmlAttribute(AttributeName = "protect")]
		public string Protect { get; set; }
	}

	[XmlRoot(ElementName = "enums")]
	public record Enums
	{
		[XmlElement(ElementName = "enum")]
		public List<Enum> Enum { get; set; }
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string _Comment { get; set; }
		[XmlElement(ElementName = "comment")]
		public List<string> Comment { get; set; }
		[XmlAttribute(AttributeName = "type")]
		public string Type { get; set; }
		[XmlElement(ElementName = "unused")]
		public Unused Unused { get; set; }
		[XmlAttribute(AttributeName = "bitwidth")]
		public string Bitwidth { get; set; }
	}

	[XmlRoot(ElementName = "unused")]
	public record Unused
	{
		[XmlAttribute(AttributeName = "start")]
		public string Start { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
	}

	[XmlRoot(ElementName = "proto")]
	public record Proto
	{
		[XmlElement(ElementName = "type")]
		public string Type { get; set; }
		[XmlElement(ElementName = "name")]
		public string Name { get; set; }


		[XmlText]
		public List<string> Text { get; set; }
	}

	[XmlRoot(ElementName = "param")]
	public record Param
	{
		[XmlElement(ElementName = "type")]
		public string Type { get; set; }
		[XmlElement(ElementName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "optional")]
		public string Optional { get; set; }
		[XmlAttribute(AttributeName = "externsync")]
		public string Externsync { get; set; }
		[XmlAttribute(AttributeName = "len")]
		public string Len { get; set; }
		[XmlAttribute(AttributeName = "noautovalidity")]
		public bool Noautovalidity { get; set; }
		[XmlAttribute(AttributeName = "objecttype")]
		public string Objecttype { get; set; }


		[XmlText]
		public List<string> Text { get; set; }
		public string Ref { get; set; } = "";
		public string PreCall { get; set; } = "";
	}

	[XmlRoot(ElementName = "command")]
	public record Command
	{
		[XmlElement(ElementName = "proto")]
		public Proto Proto { get; set; }
		[XmlElement(ElementName = "param")]
		public List<Param> Param { get; set; }
		[XmlAttribute(AttributeName = "successcodes")]
		public string Successcodes { get; set; }
		[XmlAttribute(AttributeName = "errorcodes")]
		public string Errorcodes { get; set; }
		[XmlElement(ElementName = "implicitexternsyncparams")]
		public Implicitexternsyncparams Implicitexternsyncparams { get; set; }
		[XmlAttribute(AttributeName = "queues")]
		public string Queues { get; set; }
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "alias")]
		public string Alias { get; set; }
		[XmlAttribute(AttributeName = "renderpass")]
		public string Renderpass { get; set; }
		[XmlAttribute(AttributeName = "cmdbufferlevel")]
		public string Cmdbufferlevel { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
	}

	[XmlRoot(ElementName = "implicitexternsyncparams")]
	public record Implicitexternsyncparams
	{
		[XmlElement(ElementName = "param")]
		public string Param { get; set; }
	}

	[XmlRoot(ElementName = "commands")]
	public record Commands
	{
		[XmlElement(ElementName = "command")]
		public List<Command> Command { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
	}

	[XmlRoot(ElementName = "require")]
	public record Require
	{
		[XmlElement(ElementName = "type")]
		public List<Type> Type { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string _Comment { get; set; }
		[XmlElement(ElementName = "comment")]
		public List<string> Comment { get; set; }
		[XmlElement(ElementName = "enum")]
		public List<Enum> Enum { get; set; }
		[XmlElement(ElementName = "command")]
		public List<Command> Command { get; set; }
		[XmlAttribute(AttributeName = "feature")]
		public string Feature { get; set; }
		[XmlAttribute(AttributeName = "extension")]
		public string Extension { get; set; }
	}

	[XmlRoot(ElementName = "feature")]
	public record Feature
	{
		[XmlElement(ElementName = "require")]
		public List<Require> Require { get; set; }
		[XmlAttribute(AttributeName = "api")]
		public string Api { get; set; }
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "number")]
		public string Number { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
	}

	[XmlRoot(ElementName = "extension")]
	public record Extension
	{
		[XmlElement(ElementName = "require")]
		public List<Require> Require { get; set; }
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "number")]
		public string Number { get; set; }
		[XmlAttribute(AttributeName = "type")]
		public string Type { get; set; }
		[XmlAttribute(AttributeName = "author")]
		public string Author { get; set; }
		[XmlAttribute(AttributeName = "contact")]
		public string Contact { get; set; }
		[XmlAttribute(AttributeName = "supported")]
		public string Supported { get; set; }
		[XmlAttribute(AttributeName = "requires")]
		public string Requires { get; set; }
		[XmlAttribute(AttributeName = "platform")]
		public string Platform { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
		[XmlAttribute(AttributeName = "specialuse")]
		public string Specialuse { get; set; }
		[XmlAttribute(AttributeName = "deprecatedby")]
		public string Deprecatedby { get; set; }
		[XmlAttribute(AttributeName = "promotedto")]
		public string Promotedto { get; set; }
		[XmlAttribute(AttributeName = "provisional")]
		public string Provisional { get; set; }
		[XmlAttribute(AttributeName = "obsoletedby")]
		public string Obsoletedby { get; set; }
		[XmlAttribute(AttributeName = "requiresCore")]
		public string RequiresCore { get; set; }
		[XmlAttribute(AttributeName = "sortorder")]
		public string Sortorder { get; set; }
	}

	[XmlRoot(ElementName = "extensions")]
	public record Extensions
	{
		[XmlElement(ElementName = "extension")]
		public List<Extension> Extension { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
	}

	[XmlRoot(ElementName = "component")]
	public record Component
	{
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "bits")]
		public string Bits { get; set; }
		[XmlAttribute(AttributeName = "numericFormat")]
		public string NumericFormat { get; set; }
		[XmlAttribute(AttributeName = "planeIndex")]
		public string PlaneIndex { get; set; }
	}

	[XmlRoot(ElementName = "format")]
	public record Format
	{
		[XmlElement(ElementName = "component")]
		public List<Component> Component { get; set; }
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
		[XmlAttribute(AttributeName = "record")]
		public string Class { get; set; }
		[XmlAttribute(AttributeName = "blockSize")]
		public string BlockSize { get; set; }
		[XmlAttribute(AttributeName = "texelsPerBlock")]
		public string TexelsPerBlock { get; set; }
		[XmlAttribute(AttributeName = "packed")]
		public string Packed { get; set; }
		[XmlElement(ElementName = "spirvimageformat")]
		public Spirvimageformat Spirvimageformat { get; set; }
		[XmlAttribute(AttributeName = "blockExtent")]
		public string BlockExtent { get; set; }
		[XmlAttribute(AttributeName = "compressed")]
		public string Compressed { get; set; }
		[XmlAttribute(AttributeName = "chroma")]
		public string Chroma { get; set; }
		[XmlElement(ElementName = "plane")]
		public List<Plane> Plane { get; set; }
	}

	[XmlRoot(ElementName = "spirvimageformat")]
	public record Spirvimageformat
	{
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
	}

	[XmlRoot(ElementName = "plane")]
	public record Plane
	{
		[XmlAttribute(AttributeName = "index")]
		public string Index { get; set; }
		[XmlAttribute(AttributeName = "widthDivisor")]
		public string WidthDivisor { get; set; }
		[XmlAttribute(AttributeName = "heightDivisor")]
		public string HeightDivisor { get; set; }
		[XmlAttribute(AttributeName = "compatible")]
		public string Compatible { get; set; }
	}

	[XmlRoot(ElementName = "formats")]
	public record Formats
	{
		[XmlElement(ElementName = "format")]
		public List<Format> Format { get; set; }
	}

	[XmlRoot(ElementName = "enable")]
	public record Enable
	{
		[XmlAttribute(AttributeName = "version")]
		public string Version { get; set; }
		[XmlAttribute(AttributeName = "extension")]
		public string Extension { get; set; }
		[XmlAttribute(AttributeName = "struct")]
		public string Struct { get; set; }
		[XmlAttribute(AttributeName = "feature")]
		public string Feature { get; set; }
		[XmlAttribute(AttributeName = "requires")]
		public string Requires { get; set; }
		[XmlAttribute(AttributeName = "property")]
		public string Property { get; set; }
		[XmlAttribute(AttributeName = "member")]
		public string Member { get; set; }
		[XmlAttribute(AttributeName = "value")]
		public string Value { get; set; }
		[XmlAttribute(AttributeName = "alias")]
		public string Alias { get; set; }
	}

	[XmlRoot(ElementName = "spirvextension")]
	public record Spirvextension
	{
		[XmlElement(ElementName = "enable")]
		public List<Enable> Enable { get; set; }
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
	}

	[XmlRoot(ElementName = "spirvextensions")]
	public record Spirvextensions
	{
		[XmlElement(ElementName = "spirvextension")]
		public List<Spirvextension> Spirvextension { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
	}

	[XmlRoot(ElementName = "spirvcapability")]
	public record Spirvcapability
	{
		[XmlElement(ElementName = "enable")]
		public List<Enable> Enable { get; set; }
		[XmlAttribute(AttributeName = "name")]
		public string Name { get; set; }
	}

	[XmlRoot(ElementName = "spirvcapabilities")]
	public record Spirvcapabilities
	{
		[XmlElement(ElementName = "spirvcapability")]
		public List<Spirvcapability> Spirvcapability { get; set; }
		[XmlAttribute(AttributeName = "comment")]
		public string Comment { get; set; }
	}

	[XmlRoot(ElementName = "registry")]
	public record Registry
	{
		[XmlElement(ElementName = "comment")]
		public List<string> Comment { get; set; }
		[XmlElement(ElementName = "platforms")]
		public Platforms Platforms { get; set; }
		[XmlElement(ElementName = "tags")]
		public Tags Tags { get; set; }
		[XmlElement(ElementName = "types")]
		public Types Types { get; set; }
		[XmlElement(ElementName = "enums")]
		public List<Enums> Enums { get; set; }
		[XmlElement(ElementName = "commands")]
		public Commands Commands { get; set; }
		[XmlElement(ElementName = "feature")]
		public List<Feature> Feature { get; set; }
		[XmlElement(ElementName = "extensions")]
		public Extensions Extensions { get; set; }
		[XmlElement(ElementName = "formats")]
		public Formats Formats { get; set; }
		[XmlElement(ElementName = "spirvextensions")]
		public Spirvextensions Spirvextensions { get; set; }
		[XmlElement(ElementName = "spirvcapabilities")]
		public Spirvcapabilities Spirvcapabilities { get; set; }
	}

}
