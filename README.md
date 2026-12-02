# Room Reserver

CWEB2302 Web Development II: group project.
Team: **Joel Grey, Mickaila Allen, Annalys Thomas, Annalisia Williams**

## What the app does and who uses it

Room Reserver is a web app for booking labs, study rooms and other rooms on the Excelsior Community College main campus (137 Mountain View Avenue).

- **Visitors** (not logged in) can browse buildings and rooms, register and log in.
- **Students** search and filter rooms, book a room for a date and time slot, see their own bookings on **My bookings**, and cancel a booking that is still pending.
- **Staff** add, edit and delete rooms, add and edit buildings, see every booking, and approve or reject booking requests.

A booking stays **Pending** until Staff approve or reject it.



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







| Member | Part |
|---|---|
| **Joel Grey** | Data: models, `AppDbContext`, migrations, seed data, unique indexes, lazy loading, raw SQL vs LINQ, database errors caught and logged. Rooms pages: list with search, filter and sort, details, add, edit, delete, and the `/buildings/{id}/rooms` route. |
| **Mickaila Allen** | Bookings and Buildings pages, the booking form with its room dropdown, the custom `[NotInPast]` rule (server and browser), the `RoomSchedule` view component, the `_StatusBadge` partial, TempData messages, the layout and navigation, and My bookings. |
| **Annalys Thomas** | Identity, roles, named policies and the fallback policy; seeding the test accounts; the JWT login and Rooms API with DTOs; the `.http` and Postman tests; the middleware, filter and services; the unit and integration tests. |
| **Annalisia Williams** | The Statistics page: LINQ GroupBy reports on bookings by status, busiest rooms, and rooms and seats per building (Staff only), with its view model and unit tests. |
| **All** | Deployment to IIS, this README, and the video. |
