using System.Reflection;

namespace Rampart.Web.Chapters.Ch14.Secure;

// SECURE VERSION.
public static class SafeLog
{
    #region book: mask-sensitive-fields
    // Describes an object for the log, field by field. The fields marked with [Sensitive]
    // show their name but not their value: "***" is written in place of the value.
    public static string Describe(object value)
    {
        // STEP 1: read the object's fields (its properties).
        Type type = value.GetType();
        PropertyInfo[] properties = type.GetProperties();

        List<string> parts = new List<string>();
        foreach (PropertyInfo property in properties)
        {
            // STEP 2: check whether the field carries the [Sensitive] label.
            bool isSensitive = property.IsDefined(typeof(SensitiveAttribute));

            // STEP 3: if it is sensitive write "***", otherwise the real value.
            string text = "***";
            if (!isSensitive)
            {
                object? propertyValue = property.GetValue(value);
                text = Convert.ToString(propertyValue) ?? "";
            }
            parts.Add($"{property.Name} = {text}");
        }

        // STEP 4: put the description together, for example
        // "LoginAttemptRequest { Username = lumen, Password = *** }".
        string fields = string.Join(", ", parts);
        string description = $"{type.Name} {{ {fields} }}";
        return description;
    }
    #endregion
}
