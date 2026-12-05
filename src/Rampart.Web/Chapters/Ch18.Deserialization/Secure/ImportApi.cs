namespace Rampart.Web.Chapters.Ch18.Secure;

// SECURE VERSION. The same imports, with the safe reading methods.
public static class ImportApi
{
    // Case 18.1: "Import a customer from XML" on the Customers page.
    public static void MapXml(RouteGroupBuilder group)
    {
        group.MapPost("/import/xml", async (IFormFile file, Ch18Imports imports) =>
        {
            // STEP 1: read the received file.
            string xml = await Ch18Imports.ReadAsync(file);

            try
            {
                // STEP 2: interpret it with the safe settings.
                string? name = SafeXmlImport.ReadCustomerName(xml);
                return await imports.AddCustomerAsync(name);
            }
            catch (System.Xml.XmlException)
            {
                // STEP 3: an XML file that tries to use a DTD is rejected by the safe reader.
                return Ch18Imports.Refused("/customers", "The file contains a DTD: for security reasons it is not read.");
            }
        });
    }

    // Case 18.2: "Import an order from a file" on the Orders page.
    public static void MapJson(RouteGroupBuilder group)
    {
        group.MapPost("/import/json", async (IFormFile file) =>
        {
            // STEP 1: read the received file.
            string json = await Ch18Imports.ReadAsync(file);

            try
            {
                // STEP 2: interpret it into the fixed ImportedOrder type.
                SafeDeserialization.ImportedOrder? order = SafeDeserialization.Read(json);
                return Ch18Imports.ShowImported(order);
            }
            catch (System.Text.Json.JsonException)
            {
                // STEP 3: an unexpected field, such as "$type", gets the file rejected.
                return Ch18Imports.Refused("/orders", "The file contains fields not expected for an order: it is not imported.");
            }
        });
    }
}
