using System.Text.Encodings.Web;

namespace Ch05.SupplyChain;

// Uses the old package, so it is not an "unused" dependency: the known vulnerability
// concerns exactly this component. The code itself is trivial; what matters is the package version.
public static class Sample
{
    public static string EncodeHtml(string text) => HtmlEncoder.Default.Encode(text);
}
