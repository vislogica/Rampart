using Rampart.Web.Data;
using Microsoft.Data.Sqlite;

namespace Rampart.Web.Chapters.Ch09;

// The folder of uploaded documents: App_Data/documents, next to the database.
// The Lab empties it on every "Reset data".
public sealed class DocumentStore
{
    public DocumentStore(DbConnectionFactory factory)
    {
        Root = RootFor(factory.ConnectionString);
        Directory.CreateDirectory(Root);
    }

    public string Root { get; }

    // The folder that holds the database (App_Data): the chapter 9 cases check
    // that no file arrives here or is read from here.
    public string DataFolder => Path.GetDirectoryName(Root)!;

    public static string RootFor(string connectionString)
    {
        // STEP 1: derive the database file from the connection string.
        SqliteConnectionStringBuilder builder = new SqliteConnectionStringBuilder(connectionString);
        string databaseFile = builder.DataSource;

        // STEP 2: the documents folder sits next to the database.
        string databaseFolder = Path.GetFullPath(Path.GetDirectoryName(databaseFile)!);
        string documentsFolder = Path.Combine(databaseFolder, "documents");
        return documentsFolder;
    }

    #region book: checked-path
    // Last line of defense: the final path, resolved by Path.GetFullPath, must stay inside Root.
    public string PathFor(string storedName)
    {
        // STEP 1: the documents folder, in full form and with the trailing separator.
        string root = Path.GetFullPath(Root) + Path.DirectorySeparatorChar;

        // STEP 2: join the name to the folder and resolve the path: GetFullPath removes
        // the "..", so you see where it really points.
        string combined = Path.Combine(root, storedName);
        string full = Path.GetFullPath(combined);

        // STEP 3: if the final path is not inside the documents folder, stop.
        bool isInsideRoot = full.StartsWith(root, StringComparison.OrdinalIgnoreCase);
        if (!isInsideRoot)
        {
            throw new InvalidOperationException("Path outside the documents folder.");
        }
        return full;
    }
    #endregion
}
