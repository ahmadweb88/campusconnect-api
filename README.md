# CampusConnect API — Campus Modules Phase

This version keeps the existing Phase 2 authentication and SQLite `Users` data, and adds campus entities, public read endpoints, authenticated course enrollment, profile endpoints, and server-enforced administrator operations.

## What was added

- `User.Role` (`Student` by default; no role can be chosen during registration)
- `Course`, `CourseEnrollment`, `TimetableEntry`, `Announcement`, `CampusEvent`
- Idempotent SQLite schema upgrade in `Data/DatabaseInitializer.cs`
- `GET/PUT /api/profile/me`
- `POST /api/profile/me/image` — authenticated profile image upload (JPEG/PNG/WebP, max 5 MB)
- Public reads and Admin-only management for courses, timetable, announcements, events
- Student self-service course enrollment
- Admin-only user listing, role changes, and student deletion
- JWT role claims; `[Authorize(Roles = "Admin")]` is enforced on the server

## Important database migration notes

1. **Stop the API and back up `campusconnect.db` first.** The startup initializer upgrades the existing Phase 2 database without deleting existing users. It checks whether the `Role` column exists before adding it and creates new tables/indexes only when missing.
2. Startup now calls `DatabaseInitializer.InitializeAsync` instead of `EnsureCreated()`. Do not put `EnsureCreated()` back; it does not support incremental schema changes.
3. `Migrations/001_CampusModules.sql` is provided as a one-time reference script for manual database migration. Do not run it on a database where `Role` already exists; the application initializer is the safer repeatable path.
4. The project does not yet have a generated EF Core migrations history/snapshot. This upgrade is an idempotent SQLite schema migration, not a generated `dotnet ef database update` migration. If you want formal EF migrations later, baseline the existing schema first so EF does not try to recreate the already-existing `Users` table.

## Run the API

Install the .NET 10 SDK, then:

```bash
cd CampusConnect.API
dotnet restore
dotnet build
dotnet run --launch-profile http
```

Open `http://localhost:5072/swagger` if the HTTP launch profile selects port 5072.

## Bootstrap the first administrator safely

There is intentionally no public registration field or endpoint that lets a user make themselves Admin.

1. Register the account that should become the administrator using the normal registration endpoint.
2. Stop the API.
3. Set `AdminBootstrap__Email` to that exact account email in the environment (recommended), for example on macOS/Linux:

   ```bash
   export AdminBootstrap__Email="admin@your-university.edu"
   ```

4. Set a strong JWT signing key through `Jwt__Key` (at least 32 bytes) before deployment. Do not commit production secrets.
5. Restart the API. At startup, only the configured existing account is promoted to `Admin`. Clear `AdminBootstrap__Email` after bootstrap if you do not want startup to re-promote that account after a manual role change.
6. Sign in again to get a fresh token containing the Admin role. Existing tokens retain their old role until they expire.

The `Jwt:Key` currently in the original project is a development placeholder. Replace it before deployment.

## API endpoint overview

| Method | Endpoint | Access | Purpose |
|---|---|---|---|
| GET | `/api/profile/me` | Signed-in user | Read own profile |
| PUT | `/api/profile/me` | Signed-in user | Update own profile fields |
| POST | `/api/profile/me/image` | Signed-in user | Upload/replace profile image using multipart form field `image` |
| GET | `/api/courses` | Public | List active courses |
| GET | `/api/courses/{id}` | Public | Course detail |
| POST/PUT/DELETE | `/api/courses[/{id}]` | Admin | Manage courses |
| GET | `/api/courses/mine` | Signed-in user | List own enrollments |
| POST/DELETE | `/api/courses/{id}/enroll` | Signed-in user | Enroll/unenroll self |
| GET | `/api/timetable?dayOfWeek=1` | Public | Timetable, optional day filter (0=Sunday…6=Saturday) |
| POST/PUT/DELETE | `/api/timetable[/{id}]` | Admin | Manage timetable entries |
| GET | `/api/announcements` | Public | Published, non-expired announcements |
| POST/PUT/DELETE | `/api/announcements[/{id}]` | Admin | Manage announcements |
| GET | `/api/events?upcomingOnly=true` | Public | Published events; defaults to upcoming only |
| POST/PUT/DELETE | `/api/events[/{id}]` | Admin | Manage events |
| GET | `/api/admin/users` | Admin | List users and roles (never password hashes) |
| PUT | `/api/admin/users/{id}/role` | Admin | Set `Student` or `Admin` role |
| DELETE | `/api/admin/users/{id}` | Admin | Delete a non-admin user |
| GET | `/api/auth/users` | Admin | Legacy user list, now protected |

For all Admin endpoints, click Swagger **Authorize** and enter `Bearer <token>`.

## Request examples

Create a course (Admin token):

```json
{
  "code": "CS301",
  "title": "Mobile Application Development",
  "instructor": "Dr. Ahmed",
  "creditHours": 3,
  "semester": "5",
  "isActive": true
}
```

Create a timetable entry (Admin token; `dayOfWeek` 0=Sunday):

```json
{
  "courseId": 1,
  "dayOfWeek": 1,
  "startTime": "09:00:00",
  "endTime": "10:30:00",
  "room": "Lab 2",
  "instructorOverride": ""
}
```

Create an announcement (Admin token):

```json
{
  "title": "Midterm schedule",
  "body": "The midterm timetable is available from the department office.",
  "category": "Academic",
  "isPublished": true,
  "expiresAt": null
}
```

Create an event (Admin token; timestamps should be ISO 8601):

```json
{
  "title": "Campus Tech Day",
  "description": "Student project showcase.",
  "location": "Main Auditorium",
  "startsAt": "2026-11-10T09:00:00Z",
  "endsAt": "2026-11-10T16:00:00Z",
  "isPublished": true
}
```

## Upload a profile image

The signed-in user can upload an image using `multipart/form-data`. In Swagger, click **Authorize**, enter `Bearer <token>`, then open `POST /api/profile/me/image` and upload a file using the `image` field.

- Accepted formats: JPEG, PNG, WebP. The API checks the file signature, not only the extension.
- Maximum image size: 5 MB.
- The image is saved under `wwwroot/uploads/profile` with a generated filename.
- The `Users.ProfileImageUrl` column stores a relative URL such as `/uploads/profile/<generated-name>.jpg`.
- `GET /api/profile/me` returns `profileImageUrl`. Combine this relative path with the API base URL to display it in the Android app.
- Re-uploading an image replaces the profile's URL and attempts to delete the previous image.
- The startup initializer adds `ProfileImageUrl` only if the column is missing, preserving existing user records.
- `ProfileImageUrl` is a relative path; prepend the API origin (for example `http://10.0.2.2:5072`) when displaying it from an Android emulator.

Example request:

```bash
curl -X POST "http://localhost:5072/api/profile/me/image" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -F "image=@/path/to/profile-photo.jpg"
```

Example success response:

```json
{
  "profileImageUrl": "/uploads/profile/7d6e7d8c0c4d4edeb7f37fcb43bb70e2.jpg",
  "message": "Profile image uploaded successfully."
}
```

Use the same bearer token as the profile endpoints. Uploaded images are served as static files, so anyone who has the generated URL can view that image. Do not upload sensitive images.

## Android Compose screens

`../CampusConnect.AndroidScreens/CampusScreens.kt` contains reusable UI composables for Courses, Timetable, Announcements, Events, admin user management, and generic admin content management. They are deliberately not wired to Retrofit or a navigation graph yet, following the requested backend-first order. The app must pass API data into these composables and connect callbacks to repository/ViewModel methods later.

## Security reminders

- Admin writes are protected by backend `[Authorize(Roles = "Admin")]`, not by UI visibility.
- Students cannot select a role during registration.
- User listing is no longer public.
- Role changes apply to newly issued tokens; sign in again after promotion/demotion.
- Use HTTPS and a production secret manager/environment variables in deployment.
