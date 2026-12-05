namespace Rampart.Web.Chapters.Ch18.Vulnerable;

// A class an attacker can get created behind the scenes through insecure deserialization.
// Here the effect is harmless but visible: the constructor does what an attacker's code does
// first, that is, it finds out where it is running and leaves a trace on the server's disk. In a real
// attack, a harmful command would run in place of these lines.
public sealed class DangerousType
{
    // The file it leaves on the server: the same name, next to the database, on every import.
    public const string EvidenceFileName = "created-by-dangeroustype.txt";

    // The database folder (App_Data): the chapter 18 module sets it at startup.
    public static string EvidenceFolder { get; set; } = AppContext.BaseDirectory;

    // What the constructor found out last time, to show it on the page.
    public static DangerousTypeReport? LastReport { get; private set; }

    public DangerousType()
    {
        // Put a breakpoint here: with the vulnerable version the debugger stops, because it is
        // the attacker's JSON that gets this class built.

        // STEP 1: the code finds out where it is running: computer, user and program folder.
        string computer = Environment.MachineName;
        string user = Environment.UserName;
        string folder = AppContext.BaseDirectory;

        // STEP 2: leave a file on the server's disk, next to the database.
        string evidencePath = Path.Combine(EvidenceFolder, EvidenceFileName);
        string evidence =
            "File created by the DangerousType constructor (Rampart Lab, case 18.2).\n" +
            $"Date: {DateTime.Now:MM/dd/yyyy HH:mm:ss}\nComputer: {computer}\nUser: {user}\nFolder: {folder}\n" +
            "In a real attack, a command chosen by the attacker would run in place of this file.\n";
        File.WriteAllText(evidencePath, evidence);

        LastReport = new DangerousTypeReport(computer, user, folder, evidencePath);
    }
}

public sealed record DangerousTypeReport(string Computer, string User, string Folder, string EvidencePath);
