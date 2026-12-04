using System.Xml;

namespace VulnerableApp.Xml;

public static class Import
{
    public static XmlDocument Load(string xml)
    {
        var document = new XmlDocument { XmlResolver = new XmlUrlResolver() };
        document.LoadXml(xml);
        return document;
    }

    public static XmlReader Read(Stream input) => XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Parse });

    // Safe: the defaults prohibit DTDs and resolve nothing.
    public static XmlReader ReadSafely(Stream input) => XmlReader.Create(input, new XmlReaderSettings());
}
