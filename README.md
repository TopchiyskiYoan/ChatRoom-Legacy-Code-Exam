# ChatRoom Legacy Code Exam

Solution of the Software Engineering exam on maintaining legacy code: the
SoftUni ChatRoom application upgraded to **.NET 10 LTS**, refactored into a
service layer, covered with automated tests and extended with room
membership management.

- **Student:** _Name Surname_
- **Class:** _12 ..._
- **Exam instructions:** [docs/05.Working-with-Legacy-Code-Exam.docx](docs/05.Working-with-Legacy-Code-Exam.docx)

## Requirements

- **.NET 10 SDK** (verified with SDK `10.0.401`, target framework `net10.0`)
- An IDE that supports .NET 10 (Visual Studio 2026, Rider, VS Code + C# Dev Kit) or just the .NET CLI
- **SQL Server Express LocalDB** (installed with Visual Studio) for running the web application.
  The tests do **not** need SQL Server.

## Local database setup

The default connection string in `ChatRoom.WebApp/appsettings.json` is:

```text
Server=(localdb)\mssqllocaldb;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true
```

The database is created and seeded automatically on the first start
(`Database.EnsureCreated()`), no migrations need to be applied.

To use a different SQL Server instance, override the connection string without
committing credentials, for example with user secrets:

```text
dotnet user-secrets --project ChatRoom.WebApp set "ConnectionStrings:DefaultConnection" "Server=...;Database=ChatRoom;..."
```

or with an environment variable `ConnectionStrings__DefaultConnection`.

## Build, test and run

From the solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

The application listens on `https://localhost:13369` and `http://localhost:13370`.
If the browser warns about the development certificate, run `dotnet dev-certs https --trust` once.

Demonstration accounts (the username is also the password):

| Username | Password |
| --- | --- |
| guest | guest |
| guest2 | guest2 |
| maria | maria |

## Project structure

| Project | Purpose |
| --- | --- |
| `ChatRoom.Data` | EF Core entities, `ApplicationDbContext`, seed data |
| `ChatRoom.Services` | Service contracts, implementations and service models |
| `ChatRoom.WebApp` | ASP.NET Core MVC application (controllers, views, Identity pages, form models) |
| `ChatRoom.Tests.Common` | In-memory `TestDb` used by the tests |
| `ChatRoom.Tests` | NUnit tests for all services |

## Summary of changes

### Framework upgrade (.NET 6 → .NET 10 LTS)

- All five projects now target `net10.0`.
- Package changes:

| Package | Before | After |
| --- | --- | --- |
| Microsoft.EntityFrameworkCore, .SqlServer, .Tools | 6.0.11 | 10.0.15 |
| Microsoft.EntityFrameworkCore.InMemory | 7.0.0 (did not match EF Core 6) | 10.0.15 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore, .Identity.UI | 6.0.11 | 10.0.15 |
| Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore | 6.0.11 | 10.0.15 |
| Microsoft.AspNetCore.Identity | 2.2.0 (obsolete) | removed, provided by the shared framework / Identity.EntityFrameworkCore |
| Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation | 6.0.11 | removed (not used) |
| Microsoft.VisualStudio.Web.CodeGeneration.Design | 6.0.10 | removed (scaffolding tool, not needed to build or run) |
| Moq | 4.18.3 | removed (not used) |
| Microsoft.NET.Test.Sdk | 17.1.0 | 18.12.0 |
| NUnit | 3.13.3 | 4.6.1 |
| NUnit3TestAdapter | 4.2.1 | 6.3.1 |
| NUnit.Analyzers | 3.3.0 | 4.15.0 |
| coverlet.collector | 3.1.2 | 10.1.1 |

- Removed an unused `using Microsoft.AspNetCore.Razor.Language.Intermediate` in the Register page
  that only compiled because of the old runtime-compilation package.

### Refactoring

- **Service layer.** All database access and business logic moved from the controllers into
  `ChatService`, `HomeService`, `MessageService` and `UserService`. Controllers depend only on
  `IChatService`, `IHomeService`, `IMessageService` and `IUserService` (registered as scoped services
  in `Program.cs`) and keep only request handling, model validation, authorization results and redirects.
- **Service models** (`ChatRoomModel`, `ChatRoomViewModel`, `UserFormModel`, `UserModel`,
  `HomeViewModel`, `MessageViewModel`, `MembershipResult`) live in `ChatRoom.Services/Models`.
  Form models with validation attributes stay in the web project. Views no longer receive EF entities
  (`ChatUser`), only service models.
- **Asynchronous database access.** Every query and save uses the EF Core async API
  (`ToListAsync`, `FirstOrDefaultAsync`, `AnyAsync`, `FindAsync`, `SaveChangesAsync`); async is
  propagated through the service contracts and controller actions. No `Task.Run`, `.Result` or `.Wait()`
  in application code.
- Creating a room adds the room and the owner's membership in one `SaveChanges`.
- Deleting a room explicitly removes its memberships and messages as well.

### Room membership management

- **Add User** lists only users who are not members of the room; the POST action adds the selected user.
- **Remove User** (new view `RemoveUser.cshtml`) lists the members of the room except the owner;
  the POST action removes the selected membership.
- The rules are enforced in `UserService` on the server: only the room owner may manage members,
  the room and the user must exist, a user cannot be added twice, a non-member cannot be removed and
  the owner cannot be removed from their own room. Invalid requests return 404/401 or an error message
  and never change membership data.
- After a successful change the user is redirected to the room details page with the up-to-date member list.

### Other fixes

- Posting a message now checks that the room exists and that the user is a member of it
  (previously any logged-in user could post into any room).
- `[AutoValidateAntiforgeryToken]` on the MVC controllers, so all POST actions validate the antiforgery token.
- The details page script no longer throws a JavaScript error when a room has no messages.
- `TestDb` uses a GUID for the in-memory database name so tests never share data.

## Tests

`ChatRoom.Tests` contains 27 NUnit tests. They inherit from `UnitTestsBase`, use `TestDb` from
`ChatRoom.Tests.Common` (EF Core InMemory, a fresh database per test) and verify returned data
and persisted changes with a separate `DbContext`:

- `ChatServiceTests` – room details, get room, membership check, create, edit, delete (including missing rooms)
- `HomeServiceTests` – a user's rooms
- `MessageServiceTests` – message creation
- `UserServiceTests` – candidate lists for adding and removing, successful addition and removal,
  duplicate add, missing room or user, removing a non-member or the owner, and non-owner attempts

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project
is at <https://github.com/SoftUni/ChatRoom>. The starter repository is
<https://github.com/Nik-Sun/ChatRoom-Legacy-Code-Exam>. Existing third-party
license files are retained in `ChatRoom.WebApp/wwwroot/lib`.
