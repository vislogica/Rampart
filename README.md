# Rampart — the Lab for *Attack-Proof*

This project accompanies the book **"Attack-Proof — .NET application security, vulnerability by
vulnerability, in the age of AI"** (Vis Logica).

It contains **Rampart**, the business app of *Paper & Co.*, a fictional office supplies distributor based
in Ohio. Every vulnerability in the book can be tried in the **Lab** section: first on the vulnerable
version of the code, then on the secure one. The trials are done **by hand, in the real pages** of the
application, the way an attacker would: an address changed in the browser bar, a form filled in, a file
uploaded, two tabs open on the same page.

> **Warning.** The code in the `Chapters/*/Vulnerable` folders is insecure on purpose. It is meant for
> learning: do not copy it into a real application, and do not publish Rampart on a server others can reach.

## How to download the project
The project is at **https://github.com/vislogica/Rampart**. Choose one of these ways.

**A. As a ZIP file (no Git needed, the simplest way)**
1. Open https://github.com/vislogica/Rampart in your browser.
2. Click the green **Code** button, then **Download ZIP**.
3. Find `Rampart-main.zip` in your *Downloads* folder, right-click it › **Extract All…** and choose a
   short folder, for example `C:\Rampart`. Short paths avoid problems with long file names on Windows.
4. Inside you will find `Rampart.sln`: that is the file to open (see *How to start*).

With the ZIP you get a copy of the project as it is today. To get a newer version later, download the ZIP
again.

**B. With Git (if you already use it)**
```
git clone https://github.com/vislogica/Rampart.git
```
It creates the `Rampart` folder; later, `git pull` inside it downloads the updates.

**C. From Visual Studio**
On the start window choose **Clone a repository**, paste `https://github.com/vislogica/Rampart.git`
and press **Clone**.

## Requirements
- .NET SDK 10
- Visual Studio 2022 (17.14 or later), Visual Studio 2026, or VS Code with C# Dev Kit
- A recent browser (Chrome, Edge or Firefox)
- Nothing else: the database is SQLite and is created on first run in `src/Rampart.Web/App_Data/`.

## How to start
1. Trust the HTTPS development certificate (one time only):
   ```
   dotnet dev-certs https --trust
   ```
2. Open `Rampart.sln` and run the `Rampart.Web` project (`https` profile),
   or from the command line:
   ```
   dotnet run --project src/Rampart.Web --launch-profile https
   ```
3. Open https://localhost:5001 and sign in with one of the users below.

The `https` profile opens two addresses:

| Address | What is there |
|---|---|
| `https://localhost:5001` | Rampart, the business app |
| `https://localhost:5002` | the **attacker's site**, used in the trials of chapters 4 and 15. Rampart itself serves it, but to the browser it is a different site |

If you start Rampart another way, keep both addresses open, or the trials of chapters 4 and 15 will not work:
```
dotnet run --project src/Rampart.Web --urls "https://localhost:5001;https://localhost:5002"
```

## Demo users
The password is the same for everyone: `Rampart-Demo-2026`.

| User | Name | Role |
|---|---|---|
| `anna` | Anna Reed | Administrator |
| `mark` | Mark Bishop | Operator |
| `greenfield` | Greenfield Studio | Customer (portal) |
| `lumen` | Lumen Optics | Customer (portal) |

Once signed in, the menu at the top right (**Sign in as…**) switches user without a password. It exists
only in this demo application and only in the Development environment.

## How to use the Lab
The Lab opens even without signing in: https://localhost:5001/lab

1. Open a chapter. Each case has two boxes, **Vulnerable version** and **Secure version**, with the steps
   to follow, what should happen, what it proves and where to put the breakpoint in the debugger.
2. Press **Start the trial** on the version you want to see: you are signed out and land on the sign-in
   page. The trial's username and password are already filled in, so you do not have to type them for
   every trial (a real application must never do this); you can change them. The eye icon next to the
   password shows it.
3. Follow the steps by hand, in the pages of the application. The banner at the top always shows which
   case and which version of the code are answering; **Show the steps** opens them again.
4. At the end press **I did the trial** in the banner: you go back to the chapter, the trial is marked as
   done and the database goes back to its initial state. Every **Start the trial** starts from clean data
   anyway.
5. To follow the attack in the code, run Rampart with the debugger (F5), set the breakpoint shown in the
   box and repeat the last step.

Outside a trial, the secure version of the code always answers.

### The tools used in the trials
The trials use only pages and tools any user already has:

| Tool | Where | Chapters |
|---|---|---|
| The address bar | the browser | 1, 7, 8, 9, 10, 15, 18 |
| Forms and buttons of the real pages | the business app and the customer portal | almost all |
| Two tabs on the same page | right-click the tab › *Duplicate* | 3, 7, 11, 16 |
| The developer tools (F12) | *Elements* tab (7.4), *Console* tab (8.1, 11.2) | 7, 8, 11 |
| Test files to download | `/lab/file/...`, given in the steps | 10, 18 |
| The attacker's site | `https://localhost:5002` (pages of chapters 4 and 15, `/panel`) | 4, 15 |
| **Fake mailbox** | *Tools* menu: the emails Rampart "sends" | 12, 15 |
| **Log** | *Tools* menu: the application's internal log | 13, 14 |
| **Database view** | administrator menu, Lab only | 12 |

The browser console is used only in the two cases where it is the attacker's actual weapon: a field no
page sends (8.1) and a method the page exposes to JavaScript (11.2).

Two simplifications, also explained in the book:
- **Chapter 16 (race conditions).** In reality the window between check and write lasts milliseconds. In
  the Lab it lasts **3 seconds**, in both versions, so it can be opened by hand with two tabs.
- **Chapter 15.2 (Host header).** A browser cannot forge that header: the attacker's panel does it, in
  place of the tool a real attacker would use.

Chapters 5 and 6 are about **process** (vulnerable components, secrets in code, Data Protection keys):
there is nothing to try in the browser, and the case box lists the steps to take on the project.

### The cases
| Chapter | Cases |
|---|---|
| 1 · Access control | 1.1 Another customer's order · 1.2 Rule only in the interface |
| 2 · Injection | 2.1 SQL injection in the search · 2.2 Script in the order note |
| 3 · Authentication and sessions | 3.1 Passwords tried one after another · 3.2 The session that never dies |
| 4 · Configuration and security headers | 4.1 Frameable page (clickjacking) · 4.2 CORS too open |
| 5 · Vulnerable components and supply chain | Components with known vulnerabilities |
| 6 · Secrets and Data Protection keys | 6.1 Secret in the code · 6.2 Ephemeral Data Protection keys |
| 7 · Business logic and insecure design | 7.1 Issued invoice still editable · 7.2 Data not frozen · 7.3 Skipped state · 7.4 Negative quantity |
| 8 · Mass assignment and overposting | 8.1 Customer turned administrator · 8.2 Price chosen by the customer |
| 9 · Upload, download and path traversal | 9.1 Path traversal on upload · 9.2 Path traversal on download |
| 10 · Resource consumption and denial of service | 10.1 Image with huge dimensions · 10.2 Slow regular expression · 10.3 Export with no limits |
| 11 · Blazor Server specifics | 11.1 Another customer's invoices · 11.2 Method called from the console |
| 12 · Weak cryptography | 12.1 Password with a weak hash · 12.2 Predictable reset code |
| 13 · Error and exception handling | 13.1 An error that reveals too much · 13.2 An error that opens the door |
| 14 · Logging and monitoring | 14.1 Secrets in the log · 14.2 Untracked sensitive action |
| 15 · Open redirect and Host header | 15.1 Open redirect · 15.2 Link poisoned through the Host |
| 16 · Race conditions | 16.1 Discount coupon used more than once · 16.2 Two invoices for one order |
| 17 · Risks of AI-powered apps | 17.1 An instruction hidden in the data · 17.2 An assistant with too much power |
| 18 · Insecure deserialization and XXE | 18.1 XML that brings its own definition · 18.2 The data chooses the type |

## Automated tests
```
dotnet test
```
The tests repeat what the reader does: they start the trial, sign in as the case's user and use the
real pages (forms with their antiforgery token, addresses, test files). For each case one test shows that
the attack succeeds on the vulnerable version, another that it is blocked on the secure one.

## Structure
```
src/Rampart.Web/
  Domain/         the Paper & Co. domain (customers, orders, invoices, users)
  Data/           SQLite database: schema, initial data, shared queries
  Auth/           sign-in and sign-out
  Infrastructure/ fake mailbox, in-memory log, shared page actions
  Lab/            the shared part of the Lab (hands-on trials, trial cookie, data reset)
  Chapters/       one folder per chapter: Vulnerable/, Secure/, Scenarios/ (see Chapters/README.md)
  Components/     Blazor pages (MudBlazor)
  wwwroot/lab/    page scripts used by some trials (chapters 11, 13, 17)
tests/Rampart.Tests/  one test file per chapter
```

## License
To be defined.
