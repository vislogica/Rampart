using System.Xml;

namespace Rampart.Web.Chapters.Ch18.Secure;

// SECURE VERSION (case 18.1).
// Reads an XML document safely: document type definitions (DTDs) are prohibited and no
// external resource is resolved. That way an XML file cannot make the server read files or addresses.
public static class SafeXmlImport
{
    #region book: xml-secure
    // Safe settings: no DTD, no resolver for external resources.
    private static readonly XmlReaderSettings SafeSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,   // external entities are defined in the DTD: with it prohibited, they vanish
        XmlResolver = null,                        // no external resource is ever opened
        MaxCharactersFromEntities = 1024,
    };

    // Reads the value of the <name> element from the received XML.
    public static string? ReadCustomerName(string xml)
    {
        // STEP 1: prepare to read the XML text, with the safe settings.
        using StringReader text = new StringReader(xml);
        using XmlReader reader = XmlReader.Create(text, SafeSettings);

        // STEP 2: load the document. If the XML contains a DTD, reading stops here
        // with an exception: no server file is opened.
        XmlDocument document = new XmlDocument();
        document.XmlResolver = null;
        document.Load(reader);

        // STEP 3: read the customer's name.
        XmlNode? nameNode = document.SelectSingleNode("/customer/name");
        if (nameNode is null)
        {
            return null;
        }
        string name = nameNode.InnerText;
        return name;
    }
    #endregion
}
