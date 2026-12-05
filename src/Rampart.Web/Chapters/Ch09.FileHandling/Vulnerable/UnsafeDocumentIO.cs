namespace Rampart.Web.Chapters.Ch09.Vulnerable;

// VULNERABLE VERSION. Deliberately insecure code, for the Lab only.
// Saves and reads files by joining the documents folder to the name chosen by the user, with no
// check at all. A name that climbs up a folder takes the file, or the read, outside the intended area.
public static class UnsafeDocumentIO
{
    #region book: save-file-vulnerable
    // The path is built with the received name, as is: if the name climbs up a folder,
    // the file is written outside the documents folder.
    public static string SaveByName(DocumentStore store, string fileName, byte[] content)
    {
        // STEP 1: join the documents folder to the name chosen by the user.
        // If fileName is  ../database.db  the path leaves the documents folder.
        string path = Path.Combine(store.Root, fileName);

        // STEP 2: write the file at that path, whatever it is.
        File.WriteAllBytes(path, content);

        // STEP 3: return the full path where the file ended up.
        string fullPath = Path.GetFullPath(path);
        return fullPath;
    }
    #endregion

    #region book: download-file-vulnerable
    // Likewise, on read: the name asked for by the user decides which file is opened. A name that
    // climbs up a folder makes it read a file that lives outside the documents folder.
    public static byte[] ReadByName(DocumentStore store, string fileName)
    {
        // STEP 1: join the documents folder to the name asked for by the user.
        string path = Path.Combine(store.Root, fileName);

        // STEP 2: read the file at that path, whatever it is.
        byte[] content = File.ReadAllBytes(path);
        return content;
    }
    #endregion
}
