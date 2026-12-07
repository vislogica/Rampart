using System.Xml;

namespace Rampart.Web.Chapters.Ch18.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Reads an XML document with permissive settings: document type definitions (DTDs) are
// allowed and external resources are resolved. That way an XML file can make the server open
// a file or an address named by the XML itself.
public static class UnsafeXmlImport
{
    #region book: xml-vulnerable
    // Permissive settings: the DTD is processed and a resolver opens external resources.
    // ATTACK EXAMPLE: an XML document with <!ENTITY secret SYSTEM "file:///.../appsettings.json"> and
    // <name>&secret;</name> makes the server open that file and send it back inside the customer's name.
    private static readonly XmlReaderSettings UnsafeSettings = new()
    {
        DtdProcessing = DtdProcessing.Parse,
        XmlResolver = new XmlUrlResolver(),
    };

    public static string? ReadCustomerName(string xml)
    {
        // STEP 1: prepare to read the XML text, with the permissive settings.
        using StringReader text = new StringReader(xml);
        using XmlReader reader = XmlReader.Create(text, UnsafeSettings);

        // STEP 2: load the document. The DTD is processed: if the XML declares an external
        // entity (for example a server file), its content enters the document.
        XmlDocument document = new XmlDocument();
        document.XmlResolver = new XmlUrlResolver();
        document.Load(reader);

        // STEP 3: read the customer's name, which can now contain the server file.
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
