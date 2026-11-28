# Room Reserver

CWEB2302 Web Development II: group project.
Team: **Joel Grey, Mickaila Allen, Annalys Thomas, Annalisia Williams**

## What the app does and who uses it

Room Reserver is a web app for booking labs, study rooms and other rooms on the Excelsior Community College main campus (137 Mountain View Avenue).

- **Visitors** (not logged in) can browse buildings and rooms, register and log in.
- **Students** search and filter rooms, book a room for a date and time slot, see their own bookings on **My bookings**, and cancel a booking that is still pending.
- **Staff** add, edit and delete rooms, add and edit buildings, see every booking, and approve or reject booking requests.

A booking stays **Pending** until Staff approve or reject it. Two bookings for the same room can't overlap.

The app also has a **JSON API** for rooms, secured with JWT tokens.

Built with ASP.NET Core MVC (.NET 8), Entity Framework Core (code-first, SQL Server), ASP.NET Core Identity and JWT bearer tokens.

## How to run it

1. Install Visual Studio 2022 (17.8 or later) or Visual Studio 2026 with the **ASP.NET and web development** workload. That includes .NET 8 and SQL Server LocalDB.
2. Clone the repository and open `RoomReserver.sln`.
3. Open **Tools → NuGet Package Manager → Package Manager Console**, set *Default project* to **RoomReserver**, and run:

   ```
   Update-Database
   ```

   This builds the database `RoomReserver` on `(localdb)\mssqllocaldb` with every table and the seed data (6 buildings and 21 rooms on the Excelsior Community College main campus).
4. Press **F5**. When the app starts it makes the roles, the test accounts and a few sample bookings.
5. To run the tests: **Test → Test Explorer → Run All**. The tests use an in-memory database, so they need no set-up.

The connection string is in `RoomReserver/appsettings.json` (`ConnectionStrings:DefaultConnection`).

## Test accounts

These use **test passwords only**. The repository is public, so no real password is stored in it.

| Role | Email | Password | Where it comes from |
|---|---|---|---|
| Staff (Admin) | `admin@roomreserver.test` | `Admin@12345` | `SeedAdmin` in appsettings.json |
| Student | `student@roomreserver.test` | `Student@12345` | `SeedStudent` in appsettings.json |

Anyone who registers on the **Register** page becomes a Student.

## Pages

| Page | URL | Who |
|---|---|---|
| Home | `/` | Everyone |
| Rooms list with search, filter and sort | `/Rooms` | Everyone |
| Rooms in one building (our own route) | `/buildings/{buildingId:int}/rooms/{sort=code}` | Everyone |
| Room details | `/Rooms/Details/{id}` | Everyone |
| Add / edit / delete a room | `/Rooms/Create`, `/Rooms/Edit/{id}`, `/Rooms/Delete/{id}` | Staff |
| Raw SQL vs LINQ report | `/Rooms/CapacityReport?minCapacity=10` | Staff |
| Buildings list, add, edit | `/Buildings`, `/Buildings/Create`, `/Buildings/Edit/{id}` | Staff |
| Book a room | `/Bookings/Create` | Student |
| My bookings | `/Bookings/Mine` | Student |
| All bookings, approve or reject | `/Bookings?status=Pending` | Staff |
| Booking details | `/Bookings/Details/{id}` | The student who made it, or Staff |
| Statistics | `/Stats` | Staff |

## API endpoints

Log in first to get a token, then send it as `Authorization: Bearer <token>`.

| Method | URL | Token needed | Success | Other codes |
|---|---|---|---|---|
| POST | `/api/auth/login` | No | 200 + `{ token, expiresAt, roles }` | 400, 401 |
| GET | `/api/rooms?search=` | No | 200 | |
| GET | `/api/rooms/{id}` | No | 200 | 404 |
| POST | `/api/rooms` | Staff | 201 + `Location` | 400, 401, 403, 409 (duplicate code) |
| PUT | `/api/rooms/{id}` | Staff | 204 | 400, 401, 403, 404, 409 |
| DELETE | `/api/rooms/{id}` | Staff | 204 | 401, 403, 404, 409 (room has bookings) |
| GET | `/api/rooms/error-test` | No | 500 JSON (Development only, shows the exception filter) | |

The API sends and receives DTOs (`Dtos/RoomDtos.cs`), never the entity classes. Without a token it answers **401**, and with a Student token on a write it answers **403**, never a redirect to the login page.

Every endpoint is tested in:
- `RoomReserver/RoomReserver.http`: open it in Visual Studio and send the requests from top to bottom.
- `RoomReserver.postman_collection.json`: import it into Postman and run it with the Collection Runner.

Each request's name says the status code it expects.

## Our own middleware, filter and services

- **`Middleware/RequestTimingMiddleware`** logs every request with its status code and how long it took, and adds an `X-Response-Time-ms` header. It comes after `UseStaticFiles` so CSS and JS files aren't logged, and before `UseRouting` so the time includes authorization and the action.
- **`Filters/ApiExceptionFilter`** is an exception filter on the API controllers. If an action crashes, the caller gets a short JSON 500 and the full error goes to the log.
- **`Services/BookingService`** (`IBookingService`) is registered as **Scoped**. It holds the booking rules, such as the overlap check, and it uses `AppDbContext`, which is itself Scoped (one per request). A Singleton would keep one DbContext for the whole app, which isn't thread-safe. A Transient would work, but there's no reason to make a new one each time it's injected within a request.
- **`Services/JwtTokenService`** (`IJwtTokenService`) is registered as **Singleton**. It keeps no per-request data and only reads settings, so one shared instance is safe and cheapest.

## Deploying to IIS

Run `Deploy-to-IIS.bat` (double-click it in the solution folder, then click **Yes** when Windows asks). It:

1. turns on IIS and checks the .NET 8 Hosting Bundle and SQL Server Express are installed (it says what to install if not)
2. publishes the app to `C:\inetpub\RoomReserver` with a SQL Server Express connection string
3. sets up the `RoomReserver` site and app pool (No Managed Code) on port 8080
4. gives the app pool access to the database, starts the site and opens http://localhost:8080

Run it again after any change to redeploy. The migrations must exist first (`Add-Migration InitialCreate`).

## Where it was deployed

> TODO: fill in. For example: "IIS on Joel's laptop, site `RoomReserver` on http://localhost:8080, database on SQL Server Express (`.\SQLEXPRESS`)."

## Who built which part

| Member | Part |
|---|---|
| **Joel Grey** | Data: models, `AppDbContext`, migrations, seed data, unique indexes, lazy loading, raw SQL vs LINQ, database errors caught and logged. Rooms pages: list with search, filter and sort, details, add, edit, delete, and the `/buildings/{id}/rooms` route. |
| **Mickaila Allen** | Bookings and Buildings pages, the booking form with its room dropdown, the custom `[NotInPast]` rule (server and browser), the `RoomSchedule` view component, the `_StatusBadge` partial, TempData messages, the layout and navigation, and My bookings. |
| **Annalys Thomas** | Identity, roles, named policies and the fallback policy; seeding the test accounts; the JWT login and Rooms API with DTOs; the `.http` and Postman tests; the middleware, filter and services; the unit and integration tests. |
| **Annalisia Williams** | The Statistics page: LINQ GroupBy reports on bookings by status, busiest rooms, and rooms and seats per building (Staff only), with its view model and unit tests. |
| **All** | Deployment to IIS, this README, and the video. |
