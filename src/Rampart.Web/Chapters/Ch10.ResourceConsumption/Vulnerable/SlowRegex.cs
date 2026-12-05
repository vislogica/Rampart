using System.Text.RegularExpressions;

namespace Rampart.Web.Chapters.Ch10.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
public static class SlowRegex
{
    #region book: regex-vulnerable
    // A regular expression with "catastrophic backtracking" and no time limit: on certain specially
    // crafted inputs, the matching time grows explosively and keeps the CPU busy.
    private static readonly Regex Pattern = new("^(a+)+$");

    public static bool IsMatch(string input)
    {
        // No length limit and no timeout. With the Lab text,
        //   aaaaaaaaaaaaaaaaaaaaaaaaaa!   (26 "a" characters and an exclamation mark)
        // the engine tries about 33 million ways of splitting the characters before answering
        // "no match": this line keeps the CPU busy for seconds.
        bool matches = Pattern.IsMatch(input);
        return matches;
    }
    #endregion
}
