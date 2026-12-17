# Ketemu (ASP.NET Core)

**Live site:** https://ketemu-aspnet-781c5.containers.snapdeploy.app

**Source:** https://github.com/Squash07/ketemu-aspnet

Ketemu (Indonesian for "found it", and also "we meet") is a lost-property office for ITS on the web. Students report what they lost or found on campus, file claims with proof of ownership, and pick items up at an SKK (campus security) post.

This is the Final Exam project for EF234301 Web Programming (D). It continues our Quiz 2 website, which was built with Java JSP/Servlet, and rebuilds it with **ASP.NET Core 8 MVC**, **ADO.NET (Npgsql)** and **PostgreSQL**. The idea, features, database design and look stay the same.

Ketemu is a student project. It is not an official ITS service.

> **Note on the live site:** it runs on a free plan that puts the server to sleep after about 15 minutes without visitors. The first page load after that can take **about 1 minute** while the server wakes up. After that, pages load normally.

## Demo accounts

All demo accounts use the password **`ketemu123`**.

| Role | Email | Good for trying |
|---|---|---|
| Admin (SKK desk) | `admin@ketemu.test` | Admin pages: desk ledger, categories, locations, users |
| Student | `rani@ketemu.test` | Finder of the grey umbrella and the earbuds case |
| Student | `ayu@ketemu.test` | Has a pending claim on the Casio calculator |
| Student | `bima@ketemu.test` | Approved claim on the earbuds case, finder of the calculator |

You can also create your own account on the Register page.

## Features


| # | Feature | Create | Read | Update | Delete | Status |
|---|---|---|---|---|---|---|
| 1 | Accounts and profile | Register | Profile page | Edit details, change password | Delete account | Done |
| 2 | Item reports | Report a lost or found item | Board with search, filters and paging; item page | Edit, close, reopen, mark recovered | Delete report | Done |
| 3 | Item photos | Upload up to 3 photos | Gallery on the item page, thumbnail on the board | Replace a photo, change the cover | Remove a photo | Done |
| 4 | Claims | File a claim with proof and a pickup post | My claims, claim ticket, incoming claims | Edit proof, approve, reject, mark returned | Cancel a claim | Done |
| 5 | Comments | Comment on an item | Thread on the item page | Edit own comment | Delete own comment (admin: any) | Done |
| 6 | Watchlist | Save an item | Watchlist page | Private note per item | Remove from watchlist | Done |
| 7 | Categories (admin) | Add a category | Category table | Rename, change icon | Delete (blocked while used) | Done |
| 8 | Campus locations (admin) | Add a location | Location table | Edit name, zone, SKK post flag | Delete (blocked while used) | Done |
| 9 | Users (admin) | (students register themselves) | User table with search | Change role (student or admin) | Remove an account | Done |
| 10 | Desk ledger (admin) | - | Items by status, newest reports | - | - | Done |
| 11 | Notifications | Sent automatically on claims, decisions, comments and watched items | Notification list, unread count on the bell | Mark read, mark all as read | Delete one, clear all | Done |

### How to try them

**Register, log in, log out**
1. Click **Register** (top right). Fill in NRP, full name, email, an optional phone number and a password of at least 8 characters, twice. You are logged in and taken to the board.
2. Click **Log out** in the header. The header shows Log in and Register again.
3. Click **Log in** and use a demo account from the table above. Your first name appears in the header.

**Item reports**
1. On the board (home page), type in the search tag, for example `umbrella`, or use the **All / Lost / Found** switch and the **Category**, **Place** and **Status** filters. Twelve tags are shown per page; use **Next** and **Previous** at the bottom.
2. Click a tag to open the item page with all its details.
3. Log in and click **Report an item**. Choose *I lost it* or *I found it*, fill in what it is, the category, the place, the date and, for found items, the SKK post that keeps it. The new item gets a tag number such as `KTM-0412` and appears on the board with an **Open** stamp.
4. On your own item page you can **Edit report**, **Close report** (it leaves the board; **Reopen report** brings it back), **I got it back** (lost items only, the stamp changes to Returned) and **Delete report**.
5. The admin account can edit or delete any report. Other students get a 403 page if they try to edit an item that is not theirs.

**Item photos**
1. In **Report an item** (or **Edit report** on your own item), choose up to 3 photos: JPG, PNG or WebP, max 1 MB each. A preview appears before you post. The first photo becomes the cover.
2. The cover shows on the tag on the board. On the item page, click the small thumbnails to switch between photos.
3. On **Edit report**, the section *Photos on this tag* has **Replace photo**, **Make cover** and **Remove photo** for each photo.
4. Files that are too large, files that are not real images (for example a PDF renamed to .jpg) and a fourth photo are refused with a message next to the field.

**Claims**
1. Log in as `rani@ketemu.test` and open a found item that someone else reported (for example an Open tag with a *Found* stamp). Under **Claim this item**, describe a detail only the owner would know (at least 15 characters) and pick the SKK post where you want to pick it up, then **Send claim**. The claim gets a number such as `KTM-0401-01` and is Pending.
2. **My claims** in the header lists your claims with their status. Click one to open its ticket (claim number, item code, pickup post, status). While it is Pending you can **Edit proof** or **Cancel claim**.
3. You cannot claim your own item, and you cannot file a second active claim on the same item; both show a message instead.
4. Log in as the finder of the item. The item page shows **Incoming claims** with **Approve** and **Reject**. Approving one claim marks the item Claimed and rejects the other pending claims. Every claimant gets a notification (the bell in the header).
5. After the handover, the finder clicks **Mark returned**. The stamp changes to Returned.

**Comments**
1. Log in and open any item. Under **Sightings and comments**, write where and when you saw it and click **Post comment**. The reporter of the item and everyone who saved it get a notification.
2. Your own comments have **Edit** and **Delete** links. An edited comment shows "(edited)".
3. An empty comment is refused with a message under the field.
4. Log in as `admin@ketemu.test` to see a **Delete** link on every comment. Other students cannot edit or delete comments that are not theirs.

**Watchlist**
1. On an item page, click **Save to watchlist**. The button changes to **Remove from watchlist**.
2. Click **Watchlist** in the header. Each saved item shows its tag, its status and your note. **Add note** (or **Edit note**) saves a private note of up to 140 characters.
3. **Remove** takes the item off your watchlist. You get notifications when a saved item is claimed, returned, closed or gets a comment.

**Admin (SKK desk)**
1. Log in as `admin@ketemu.test` and click **Admin** in the header. The **Ledger** tab shows how many items are open, claimed, returned and closed, and the 20 newest reports.
2. **Categories**: add a category with a name and an icon, then **Edit** or **Delete** it. A new category shows up straight away in the category list of **Report an item**. A category that items still use cannot be deleted, and a name that already exists is refused.
3. **Locations**: add a campus location with an optional zone and the *This is an SKK post* box. SKK posts appear as pickup points on the claim form and as "held at" places for found items. A location where items were reported cannot be deleted.
4. **Users**: search by name, email or NRP, change a user's role, or **Remove** an account (its items, claims and comments go with it). You cannot change your own role or remove yourself here. Students get a 403 page on every admin page.

**Notifications**
1. Log in as `ayu@ketemu.test`. The bell in the header shows how many notifications are unread.
2. Click the bell. Unread ones have a red dot. **Open KTM-xxxx** marks it read and opens the item; **Mark read** and **Mark all as read** update the count on the bell.
3. **Delete** removes one notification and **Clear all** removes all of them.
4. To make a new one, log in as another student in a second browser and comment on an item that Ayu saved (for example *Black wallet, KTM inside*).

**Access rules**
- Guests who open a page that needs an account (for example **Report an item**) are sent to the login page and brought back after logging in.
- Students get a 403 page when they try to change someone else's item, claim or comment, or open an admin page.
- Unknown addresses show a 404 page.

**Profile**
1. Log in and click your name in the header to open your profile.
2. **Edit profile** changes your NRP, name, email and phone.
3. **Change password** asks for your current password first. After the change, the old password no longer works.
4. **Delete my account** asks for your password and a confirmation. Your items, claims, comments, watchlist and notifications are deleted with the account. Please use an account you created yourself, not a demo account.

## Tech stack

- ASP.NET Core 8 MVC (C#, Razor views)
- ADO.NET with Npgsql: hand-written SQL, parameterized commands only (no Entity Framework)
- PostgreSQL 16
- Cookie authentication, passwords hashed with ASP.NET's `PasswordHasher` (PBKDF2 with a random salt)
- Antiforgery token on every POST form
- Plain CSS and a small vanilla JavaScript file (same design as Quiz 2)
- Docker; hosted on SnapDeploy (container) with the database on Neon (PostgreSQL)

## Run it locally

### With Docker Compose (easiest)

```bash
docker compose up --build
```

Open http://localhost:8080. On the first start the app creates the tables and loads the sample data by itself.

### Without Docker

You need the .NET 8 SDK and PostgreSQL 16.

```bash
# 1. Create a database and a user (or do it in pgAdmin)
psql -U postgres -c "CREATE USER ketemu PASSWORD 'ketemu'"
psql -U postgres -c "CREATE DATABASE ketemu OWNER ketemu"

# 2. Run the app (it uses this local database by default)
dotnet run
```

Open the URL shown in the terminal (for example http://localhost:5000). To use another database, set `DATABASE_URL` first.

## Environment variables

| Name | Required | Description |
|---|---|---|
| `DATABASE_URL` | yes (on hosting) | PostgreSQL connection. Either `Host=...;Database=...;Username=...;Password=...` or the `postgresql://user:pass@host/db?sslmode=require` URL that Neon shows. Defaults to a local database `ketemu` with user and password `ketemu`. |
| `DEMO_PASSWORD` | no | Password given to the seeded demo accounts the first time the database is created (default `ketemu123`). |
| `DATAPROTECTION_KEY` | yes (on hosting) | Fixed key for the login cookie and the form (antiforgery) tokens, as one Base64 line. Without it, every restart of the server logs everyone out. See below. |
| `PORT` | no | HTTP port, if the hosting platform sets one. The Docker image listens on 8080. |

Secrets are never committed. See `.env.example` for the variable names.

### Setting `DATAPROTECTION_KEY`

ASP.NET protects the login cookie and the form tokens with a secret key. On the free plan the server sleeps and restarts, and a container does not keep files, so a new key would be made on every restart and users would be logged out. Ketemu reads the key from an environment variable instead, so logins and open forms stay valid after the server wakes up.

1. Make a key (once) on your own computer, in the project folder:

   ```bash
   dotnet run -- generate-key
   ```

   It prints one long Base64 line. The key is valid for 10 years.
2. In the hosting dashboard, add an environment variable named `DATAPROTECTION_KEY` and paste that line as its value. Then redeploy.
3. Keep the value private. Do not put it in the repository or in `.env.example`. If it leaks, make a new one and replace it; everyone just has to log in again.

For local development the variable can be left empty.

The login cookie expires after 120 minutes without activity (sliding expiration), the same as the session timeout of the Quiz 2 version.

## Project structure

```
Ketemu/
├─ Program.cs                 services, middleware, routes
├─ Controllers/               Home (board), Account, Profile, Items, Photos, Claims, Comments, Watchlist, Notifications, Admin, Error
├─ Models/                    User, Item, Category, Location and view models with validation
├─ Services/                  AccountService, ItemService (ownership and status rules), ClaimService (claim rules), CommentService, ItemPageBuilder, PhotoUploads, DataProtectionKeys, Flash
├─ Helpers/                   date formatting, paging, category icons
├─ Data/
│  ├─ Db.cs                   NpgsqlDataSource from DATABASE_URL
│  ├─ DbInitializer.cs        runs schema.sql and seed.sql on start
│  ├─ Repositories/           one repository per table, ADO.NET only
│  ├─ schema.sql              9 tables, constraints, indexes
│  └─ seed.sql                demo accounts, categories, locations, items
├─ TagHelpers/                <pen-field>: form field with label and error
├─ Views/                     Razor views and shared layout
├─ wwwroot/                   css/, js/, img/
├─ docs/screenshots/          screenshots used in the report
├─ Dockerfile, docker-compose.yml, .env.example
└─ README.md
```

## Team

| Name | Student ID |
|---|---|
| Fawwas Razzan Sulfi Andreyawan | 5025251202 |
| Muhammad Rayza Buftiem | 5025251262 |
| Tubagus Muhammad Afif | 5025251083 |
