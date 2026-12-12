# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

**Before creating or changing any C# code, invoke the `developer` skill (`.claude/skills/developer/SKILL.md`). Do this at the start of every coding task, even if it was loaded earlier in the session.** It defines how code is written here: no over-engineering, plain models, validation on request records, and the checks to run before reporting.

**Whenever plan mode is active, or the user asks a design or investigation question (how to approach, compare or choose something), invoke the `investigate` skill (`.claude/skills/investigate/SKILL.md`) first.** It keeps answers brief and clear, with one recommendation and a concrete example.

## Stack

ASP.NET Core Web API on .NET 10 (SDK pinned in `global.json`), EF Core + Npgsql (PostgreSQL), ASP.NET Core Identity, JWT bearer auth. Solution file is `UP.slnx`.

## Commands

```bash
dotnet build UP.slnx                       # build (warnings are errors, see below)
dotnet run --project src/UP.Api            # run the API
dotnet format UP.slnx                      # apply .editorconfig style fixes
dotnet test --solution UP.slnx             # integration tests (Docker must be running)
dotnet test --solution UP.slnx --artifacts-path artifacts/test   # same, while the API is running (avoids locked DLLs in src/UP.Api/bin)

dotnet tool restore                        # one-time: installs pinned dotnet-ef
dotnet ef migrations add <Name> --project src/UP.Infrastructure --startup-project src/UP.Api --output-dir Persistence/Migrations
dotnet ef migrations remove --project src/UP.Infrastructure --startup-project src/UP.Api
dotnet ef database update --project src/UP.Infrastructure --startup-project src/UP.Api
dotnet format UP.slnx --verify-no-changes
```

### Required secrets

The app fails at startup (`ValidateOnStart`) without these. They are not in `appsettings.json`; set them via user secrets on `UP.Api`:

```bash
dotnet user-secrets set "Options:Jwt:Key" "<at least 32 chars>" --project src/UP.Api
dotnet user-secrets set "Options:Database:ConnectionString" "Host=localhost;Port=5432;Database=up;Username=up;Password=<pw>" --project src/UP.Api
```

Optional: the first admin account, created on startup (see "Auth design"):

```bash
dotnet user-secrets set "Options:Admin:Email" "admin@up.local" --project src/UP.Api
dotnet user-secrets set "Options:Admin:Password" "<at least 12 chars>" --project src/UP.Api
```

Optional: the mailbox that sends invitation and password emails (see "Auth design"). Without it the API starts, but sending fails with "Email is not set up on the server.":

```bash
dotnet user-secrets set "Options:Email:Host" "smtp.gmail.com" --project src/UP.Api
dotnet user-secrets set "Options:Email:Username" "<address>" --project src/UP.Api
dotnet user-secrets set "Options:Email:Password" "<app password>" --project src/UP.Api
dotnet user-secrets set "Options:Email:FromAddress" "<address>" --project src/UP.Api
dotnet user-secrets set "Options:Email:FromName" "UP" --project src/UP.Api
```

The port is 587 (STARTTLS) unless `Options:Email:Port` says otherwise; 465 uses implicit TLS. Production must also set `Options:AdminPanel:BaseUrl`, the admin panel address that emailed links point to.

## Build rules

`Directory.Build.props` enables `TreatWarningsAsErrors`, `Nullable`, `AnalysisLevel=latest-recommended` and `EnforceCodeStyleInBuild`, so analyzer and `.editorconfig` warnings break the build. Migration files are marked `generated_code = true` in `.editorconfig` to stay exempt.

Package versions are managed centrally in `Directory.Packages.props`: add `<PackageVersion>` there and a version-less `<PackageReference>` in the `.csproj`.

## Tests

`tests/UP.Api.IntegrationTests` (xUnit v3 on Microsoft Testing Platform, opted in via `global.json`; Shouldly for assertions) runs the real API in memory against a real PostgreSQL in Docker. SQLite or EF InMemory can't stand in, because the code relies on advisory locks, `ExecuteUpdate` in transactions and unique-violation codes.

- `TestHost/ApiFactory` starts a `postgres:17-alpine` container (Testcontainers), runs the EF migrations, and supplies the connection string and a test JWT key. It runs in environment `Testing`, so no user secrets are needed.
- Test classes derive from `TestHost/IntegrationTest`. All of them share one collection (one container) and run sequentially. Respawn clears all data before each test.
- Use `Client` (base address `https://localhost`): the `__Secure-` refresh cookie only round-trips over HTTPS. Assert database state with `QueryDatabaseAsync`.
- Test classes go in feature folders (`Auth/`). Test names use underscores (`Login_returns_401_for_unknown_email`); CA1707 is off in `tests/.editorconfig`.

`tests/UP.UnitTests` (xUnit v3, no Docker) covers pure functions with many input cases (`ProductRichTextHtml.Sanitize`, `ProductTypeRules`, reference-data labels). `UP.Api` exposes its internals to it.

Strategy (details in the `tester` skill): integration tests are a few business scenarios per feature (saved, refused and nothing saved, who may call, a rule visible through the API), never field echoes. A test knows only the fields it is about: payloads come from one valid-request builder per entity, seed data from one `Seed<Entity>Async` helper, and assertions check only the scenario's outcome. Why: the earlier suite broke in 15–20 files on every new product field, so a red run no longer meant something important was broken. On 2026-12-02 all feature tests except `Auth/` were deleted to be rebuilt under these rules.

## Architecture

Clean Architecture: four projects under `src/`. Dependencies point inward only, enforced by project references:

```
UP.Api  →  UP.Infrastructure  →  UP.Application  →  UP.Domain
```

A project may use only the projects to its right. Why: the outer layers (web, database, libraries) change more often than the inner ones, so inner code must never depend on them.

### Layers

| Project | Responsibility | May contain | Must not contain |
|---|---|---|---|
| **UP.Domain** | Business concepts and rules that hold regardless of storage or transport | Entities, value objects, pure logic | Any package or project reference |
| **UP.Application** | What the app can do, as contracts | Service interfaces and the result types they return | EF Core, Identity, JWT, anything from ASP.NET Core HTTP |
| **UP.Infrastructure** | How it is done, with concrete libraries | Implementations of Application interfaces, EF entities and configurations, options classes | HTTP types (cookies, action results, `HttpContext`) |
| **UP.Api** | Translating HTTP to service calls and back | Controllers, route constants, request/response records, cookie and claims helpers | Business logic, direct database access |

Quick placement test: uses HTTP → Api. Uses EF, Identity or JWT → Infrastructure. A contract or result that both sides share → Application. A rule that needs none of these → Domain.

### Folder rules

- **Group by feature, not by type.** Inside each project, code lives in a feature folder (`Auth/`, and later `Orders/` and so on). One feature therefore has a folder in several projects, each holding only that layer's part. Why: a change to a feature touches one known folder per layer.
- **Keep feature folders flat.** No type subfolders such as `Services/`, `Requests/` or `Responses/`. Why: file names already state the type, and small type folders spread one change across many places. Split a large feature by sub-feature (use case) only when it becomes hard to scan.
- **Create only the layer folders a feature needs.** A feature with no HTTP surface has no Api folder.
- **Shared code sits outside feature folders.** Code used by many features gets its own top-level folder named after what it is. It never goes inside the first feature that needed it. Examples: `Infrastructure/Persistence/` (the single `AppDbContext`, migrations) and `Infrastructure/Identity/` (the user entity and user manager).

### Boundary rules

- **Wire formats stay in Api.** Request/response records describe JSON shape and validation attributes. Application returns its own result types, and the controller maps them to status codes. Why: the HTTP contract and the service contract can change independently.
- **Infrastructure is hidden.** Its classes are `internal sealed` and reachable only through Application interfaces. The only public entry point is `AddInfrastructure()` in `DependencyInjection.cs`, where every implementation and options class is registered.
- **Controllers are thin.** Read input, call a service, translate the result to HTTP. Route strings live in a per-feature `*Routes` constants class, not inline.

Typical request flow: controller → Application interface → Infrastructure implementation (database, Identity, token generation) → Application result type → controller maps it to an HTTP response.

### Configuration pattern

All settings live under the `Options:` section (`Options:Database`, `Options:Jwt`, `Options:RefreshToken`). Each has an options class with a `SectionName` const, bound in `DependencyInjection` with `.BindConfiguration(...)`, `.Validate(...)` rules and `.ValidateOnStart()`. Follow this pattern for new settings.

### Auth design (built in phases, see commit history)

- Access tokens: short-lived HS256 JWTs. `MapInboundClaims = false`; name claim is `sub`, role claim is `JwtClaimTypes.Role`.
- Refresh tokens: random 64-byte values; only the SHA-256 hash is stored (`RefreshTokens` table). Tokens belong to a **family** (`FamilyId`). Every refresh rotates the token. Reusing a revoked token revokes the whole family (theft detection). A missing user also revokes the family. Lockout only blocks new logins and never ends existing sessions, so failed passwords can't be used to force someone out.
- Rotation uses a conditional `ExecuteUpdate` (`RevokedAt == null`) inside a transaction run through `CreateExecutionStrategy()`. This is required because `EnableRetryOnFailure` is on. It guarantees only one concurrent refresh wins.
- Rotation and every revocation (family or user-wide) take a per-user Postgres advisory lock (`pg_advisory_xact_lock`) inside their transaction. Without it, a revocation cannot see the replacement row of a concurrent rotation, and that token would survive logout.
- The refresh token travels only in an HttpOnly, `SameSite=Strict` `__Secure-refresh_token` cookie (`RefreshTokenCookie`). On a failed refresh the controller deliberately does not clear the cookie.
- Logout is anonymous (it must work with an expired access token), revokes the cookie's family and always returns 204. It deletes the cookie only when the request carried one, so a cross-site POST cannot log the user out. The access token stays valid until it expires.
- Logout-all is also cookie-based but requires a live (not revoked, not expired) token, so an old leaked token can't sign the user out everywhere. It revokes all of the user's refresh tokens and answers 401 otherwise.
- Every request with an access token checks that its user still exists and is not deactivated (`ActiveUserValidator`, JwtBearer's `OnTokenValidated`) and gets 401 otherwise, so deleting or deactivating a user logs them out at their next request instead of when the token expires.
- `/me` is `[Authorize]` and reads the ID, email, first and last name from the access-token claims only, so it can be up to 15 min stale after logout or a change of email or name.
- `GET` / `PUT api/profile` (`Users/ProfileController`) is for any signed-in user: it reads the caller's own name and email from the database, so unlike `/me` it is never stale, and saves the first and last name. `PUT api/profile/photo` (multipart `photo`) replaces the photo: `UserPhotoService` keeps one image per user (`ImageEntityType.User`), returned as `photoUrl` and deleted with the user. `PUT api/users/{id}/photo` does the same for any user; single-user responses (`UserDetailsResponse`) carry `photoUrl`, the users list does not. The email is the login and cannot be changed there.
- In `AuthController`, `[AllowAnonymous]` goes on each anonymous action, never on the class: a class-level one overrides `[Authorize]` and would make `/me` public.
- Admin seeding: `Infrastructure/Identity/AdminSeeder` (hosted service) runs on startup when `Options:Admin:Email` is set. It creates the `Admin` role (`Application/Auth/Roles`) and the admin user if missing and adds the role. It never changes an existing user's password, so a password changed later survives restarts. A bad configured password stops startup. Tests don't set `Options:Admin`, so nothing is seeded there.
- **Users are invited; there is no public registration.** A signed-in user creates a user without a password (`POST api/users`), which emails nothing. Emails are sent only on request, any number of times, with `POST api/users/{id}/password-emails`: a pending user gets an invitation, an active one a link to change their password, and both are the same kind of link (`Infrastructure/Email/EmailSender`, MailKit, during the request; 502 when it cannot be sent). Only the API builds the link, from `Options:AdminPanel:BaseUrl`, never from the request, so a request cannot point it at another site. The user sets a password through the anonymous `POST api/auth/set-password`, which also revokes all their refresh tokens, so a changed password ends their other sessions. `UserStatus` is computed, not stored: Inactive when `ApplicationUser.IsDeactivated`, else Pending without a password, else Active. It changes only through `PUT api/users/{id}/status` (`isActive`). An inactive user cannot log in or refresh, and gets no password emails (409).
- **No role checks yet.** Authorization is out of scope: every signed-in user may call every endpoint, including editing and deleting other users. The only limit is that nobody can delete or deactivate their own account (409), so at least one account always remains. The `Admin` role is still seeded for later. `UserService.UpdateAsync` sets `Email` and `UserName` directly: Identity's `SetEmailAsync` changes the security stamp, which would break links already sent.
- The token in the link is Identity's password reset token (`AddDefaultTokenProviders`): valid for 1 day and single-use, because setting the password changes the security stamp. Nothing is stored in the database. It is signed with the Data Protection keys, so production must persist those keys or links stop working after a redeploy.
- Current phase (4) is complete: invitations, login, refresh, logout, logout-all and me are implemented.

## Front end

Angular SPA in `client/` (kept out of `src/` so .NET tooling never touches it). Standalone components only, `OnPush` everywhere, signals for state, zoneless, strict TypeScript and `strictTemplates`, SCSS, Vitest. Node version is pinned in `client/.nvmrc` and `engines`.

```bash
cd client
npm ci                 # install from package-lock.json
npm start              # https://localhost:4200, proxies /api to the API
npm test               # unit tests, single run (npm run test:watch to watch)
npm run lint           # ESLint, zero warnings allowed
npm run format:check   # Prettier (npm run format to fix)
npm run build          # production build to client/dist
```

`npm start` needs the API running with the `https` profile: `dotnet run --project src/UP.Api --launch-profile https`.

One-time HTTPS setup: the dev server reuses the trusted .NET dev certificate, exported to the git-ignored `client/.cert/` (`sslCert`/`sslKey` in `angular.json`). Without it `npm start` fails with `ENOENT ... .cert/localhost.pem`:

```bash
dotnet dev-certs https --trust
mkdir -p client/.cert
dotnet dev-certs https --export-path client/.cert/localhost.pem --format Pem --no-password
```

### UI components

UI is built with Optimus UI (`@openng/optimus-ui`, the MIT fork of PrimeNG v21; docs at https://optimus.openng.org). The theme is a black-and-white "Noir" preset (`core/noir-preset.ts`, built on Aura with zinc as primary and surface), wired in `app.config.ts` with `provideOptimus`; dark mode follows the OS. Change the look there, not with custom tokens. Import each component standalone from its entry point (`import { Button } from '@openng/optimus-ui/button'`). Use a library component before writing a custom one. Do not add custom design tokens: for colors in component SCSS use the theme's CSS variables (`--p-text-color`, `--p-content-background`, `--p-primary-color`, ...).

### Same origin, no CORS

The refresh cookie is `Secure`, `SameSite=Strict` and scoped to `/api/auth`, so the browser only sends it when the SPA calls the API on its own origin over HTTPS. The dev server therefore runs on HTTPS and forwards `/api` to `https://localhost:7215` (`client/proxy.conf.json`). `environment.apiBaseUrl` stays the relative `/api`. Do not add CORS to the API.

### Folders

```
client/src/
├── styles.scss        global base styles only
├── environments/
└── app/
    ├── app.ts, app.config.ts, app.routes.ts
    ├── core/          app-wide singletons: interceptors, guards, error handling, API config, session state
    ├── shared/        stateless, reusable components, pipes, directives, pure utils
    ├── layout/        the shell that frames every page
    └── features/<name>/   one folder per feature: <name>.routes.ts, pages, components, API service, models
```

- Same rules as the backend: group by feature, keep feature folders flat (no `components/` or `services/` subfolders), create a folder only when something goes in it.
- Imports point one way: `features → core/shared/layout`, `layout → core/shared`, `core → shared`. A feature never imports another feature. Import other layers through the `@core/*`, `@shared/*`, `@layout/*` and `@features/*` aliases. ESLint (`no-restricted-imports` in `client/eslint.config.js`) enforces all of this.
- Every feature is lazy-loaded from `app.routes.ts`.
- A feature's API service is the only place that knows the backend's JSON shapes; it maps them to the feature's own types.
- File names follow the current CLI style (`home-page.ts`, class `HomePage`), with no `.component` suffix.
- The no-comments rule applies to the client too.

### Conventions

- Map between request/response records and Domain models with Mapperly (`Riok.Mapperly`): one `[Mapper]` static partial class per feature in Api (`Api/Products/ProductMapper.cs`). Keep request/response field names equal to the model so the mapping is a plain one-to-one copy (no flattening); small conversions are private methods in the mapper. Unmapped members break the build. Controllers contain only endpoints, no mapping helpers.
- Domain entities are plain data models: only their essential fields and relationships, no validation. Validation lives outside the model.
- Inject `TimeProvider` for current time rather than using `DateTimeOffset.UtcNow`; entity IDs use `Guid.CreateVersion7`.
- Fixed value lists (enums such as `ProductType` and `OrderStatus`) are not stored in the database. Their readable labels live only in `Api/ReferenceData` (`ReferenceDataLabels`), and `GET /api/reference-data` serves every list as `{ value, label }` items in one response, so UPAdmin and UPWeb never hardcode a label. To add a list: an `<Enum>Option` record, a `<Enum>_<Value>` entry per value in the three label files (`ReferenceDataLabels.resx` English, `.ru.resx`, `.cs.resx`), and a property on `ReferenceDataResponse`. A value without an English label throws at runtime; a missing translation falls back to English. `?language=Russian` (an `InterfaceLanguage`) picks the language, English by default, so UPWeb gets English.
- The admin panel's language is per user: `UserSettings.InterfaceLanguage`, next to `Theme`. It is unrelated to content languages. API error messages and emails are still English only.
- A product's `Status` (`Draft`, `Published`, `Archived`) decides whether the storefront sees it. The product read endpoints stay anonymous: anonymous callers (UPWeb) get only `Published` products (`ProductsQuery.PublishedOnly`, `GetByIdsAsync(..., publishedOnly)`, so a hidden product's `by-ids` is 404; `GET /api/products/{id}` is the storefront's product page read and returns published products only, whoever calls), and signed-in callers (UPAdmin) get every product. Status is a plain field on create and update, changed in UPAdmin's product form; any status can move to any other. Products that existed before the column were migrated as `Published` (the column's SQL default; requests always send a status, so the default is never used for new rows).
- What a product type implies for pricing lives only in `Domain/Products/ProductTypeRules.PricingType` (per person or per group: individual types are priced per group, whether the group rides in one car or not), which decides whether an order item's total is multiplied by passengers. It is not stored: `Product.PricingType` is a read-only property computed from `Type` (not mapped by EF) and returned as the plain value `pricingType` (`PerPerson` / `PerGroup`) on product list rows and details. It has no API label and no reference-data list: no client chooses a pricing, so each frontend names the value itself (the one exception to API-owned labels). Reference data serves only fixed lists and their labels, never rules: `ProductTypeOption` is `{ value, label }`.
- Every product is one `Product` class (one `Products` table); `Type` (`GroupExcursion`, `IndividualExcursion`, `GroupTransfer`, `IndividualTransfer`) is a plain required field, and what a type implies lives only in `ProductTypeRules` (pricing, max meeting points). There are no per-type classes: the types share every field (the route `From` / `To` is a required translatable text on every product). A saved product's type can't change (400). To add a type: an enum value and label, and an arm in each `ProductTypeRules` switch. A field only one type needs would still go on `Product`, required for that type and rejected for others by `ProductTypeFieldsValidation`.
- Translatable text is a `Dictionary<string, string>` from language code (`ContentLanguage.Code`, e.g. `en`) to text, stored as one PostgreSQL `hstore` column per field; there is no translation table. Each product lists its translatable fields in `Texts()` and the ones a language must fill in `RequiredTexts()`. Rules (in `ProductService.CheckTranslationsAsync`): every key is an existing language, the default language has every required text, and any language that has some text has every required text. A language's code can't change after it is created (`UpdateLanguageRequest` has no `Code`), so keys never go stale. The default language only marks which key is required, so moving it changes no product data. Queries read hstore through `TranslatedTextFunctions` (`Infrastructure/Translations`) (`InLanguage` for sorting by the default-language name, `AllLanguages` for search), because Npgsql doesn't translate dictionary members on hstore. List responses and order item names carry the default-language text (`TranslatedTexts.InLanguage`, `Domain/Translations`); request records validate each map with `LocalizedText` (`Api/Translations`); details responses carry the whole maps.
- A product's rich texts are `Description` (the long text of the product page, written for search engines; the 160-character `SeoDescription` stays the meta description), `Included` and `NotIncluded` (what the price covers and what it does not). Each is an optional per-language HTML text written in UPAdmin's editor, limited to headings and paragraphs. `ProductRichTextHtml.Sanitize` (HtmlSanitizer, called from `ProductMapper.ToProduct`) keeps only `h3`, `p` and `br` without attributes, keeps the text of other tags but drops the content of tags that hold no readable text (`script`, `style`, `template`, `noscript`, `iframe`, `object`, `textarea`, `select`, `title`), and drops languages whose text is empty, so UPWeb can render the stored HTML as is. Another entity that needs rules, an FAQ or notes gets its own field the same way.
- `POST api/products/copies?ids=` copies products in one `SaveChanges` and returns their details (201, or 404 when a source is missing). A copy gets new ids, goes to the end of the list, is a `Draft` and has `(copy) ` before its name in every language (once: a copy of a copy keeps a single prefix), so it is never public before an admin checks it and is easy to tell apart. It copies the texts, manual prices, meeting point and vehicle links, plan steps and schedule; it does not copy images or order items. The source is already valid, so no checks run.
- A product's plan (an excursion's itinerary, how a transfer works) is a list of plan steps (`Domain/Products/PlanStep`), a resource under the product with the same API as every other entity (`/api/products/{productId}/plan-steps`: paged list, `by-ids`, bulk `POST` and `PUT` returning the steps, `DELETE ?ids=`), served by the `PlanSteps` feature like order items. A step has a `SortOrder` (see row order below; the list and the storefront's product are ordered by it, and it is set only by moving), an `Icon` and translatable `Title` (required in every language the step uses) and `Description` (plain text). `Icon` is an Optimus icon name (`car`, `users`, `map-marker`), a plain string the API stores without interpreting (only its shape is checked: lowercase letters, digits and hyphens, ≤50): UPAdmin owns the list of icons and draws them, UPWeb maps the names to its own icons. A new icon needs no API change. `GET /api/products/{id}` (`PublicProductResponse`: `product` plus `planSteps`) returns the ordered steps with full text maps, so UPWeb needs no extra call; `by-ids` leaves them out, because UPAdmin loads them on its Plan page. Step texts are checked like product texts: in the step service, on language delete and on default-language moves.
- A plan step's `DurationMinutes` (`int?`, 0–10080) is how long it takes, the same in every language, so it is a plain column; 0 is a moment (a departure, an arrival), null means not filled in and counts as 0. Steps carry no clock times, because one plan serves every departure: the schedule holds when a product starts, the plan how long each step takes, and the product's total duration follows from the steps, so it is stored nowhere. `GET /api/products/{id}` calculates both: `durationMinutes` (the total, null when no step has a duration) and `departures`, one entry per distinct upcoming start time in the schedule (`ProductDepartures.Upcoming`, ordered by weekday from Monday, then by start time; departures only on override dates come last) with its `startTime`, its `days` (`DayOfWeek` names; all seven means every day) or, for override-only departures, its `dates` (`{ from, to }`), and each step's `{ start, end }` by step id (`PublicProductMapper`; `end` is null for a step without a duration). Without durations or start times `departures` is empty.
- The API sends values, never display text: money as a number `amount` plus its ISO 4217 `currencyCode`, moments as ISO 8601 `DateTimeOffset`, calendar dates as `DateOnly` (`2026-12-05`), times of day as `TimeOnly` (`11:00:00`), durations as whole minutes, weekdays as `DayOfWeek` names, fixed choices as enum names (labels in reference data). UPAdmin and UPWeb format them with `Intl` for their language. The API still does every calculation (prices, conversions, totals, step times); only how a value looks belongs to the frontends. Choosing which language's text to send (`GET /api/products?language=`) is data, not formatting, and stays.
- Currencies are admin-only except `GET /api/currencies/public` (anonymous, `[AllowAnonymous]` on the action): the codes in the saved order with `isBase`, for UPWeb's currency switcher. Rates and names stay admin-only; product prices already come in every currency.
- A meeting point (`Domain/MeetingPoints/MeetingPoint`, `api/meeting-points`, admin-only) is a reusable place: translatable `Name` (required in every used language) and `Description`, a required `MapUrl` (a Google Maps place link pasted by the admin; absolute URL, ≤2000), and photos through the images API (`ImageEntityType.MeetingPoint`). The link is the only location data: it is stored exactly as pasted, and there are no coordinates, because a place link already gives the exact pin and Google's directions. Products link to meeting points through `ProductMeetingPoint` (ordered by `SortOrder`); requests send `MeetingPointIds` in order, and product details return the full meeting points with their images, so UPWeb needs no extra call. How many a type may have lives only in `ProductTypeRules.MaxMeetingPoints` (individual types 1, group types unlimited), checked only by the API in `ProductTypeFieldsValidation` (400 on save); clients do not get or repeat the rule. A meeting point used by a product can't be deleted (409), and language delete and default-language moves check meeting point texts like product texts. A pickup from the customer's own address is not a meeting point: it is the order item's `PickupAddress`.
- A vehicle (`Domain/Vehicles/Vehicle`, `api/vehicles`, admin-only) is the reusable transport a product uses (a "Mercedes-Benz V-Class or similar", a minibus, a coach), built exactly like a meeting point: translatable `Name` (required in every used language) and `Description` (plain text, also where amenities such as air conditioning go), `PassengerCapacity` (1–100 seats for customers, driver excluded), `LargeSuitcases` (checked bags) and `SmallSuitcases` (cabin bags) (0–100 each), and photos through the images API (`ImageEntityType.Vehicle`). There is no category, amenity list, provider or active flag: the name says the class, and a vehicle used by a product can't be deleted (409). Products link to vehicles through `ProductVehicle` (ordered by `SortOrder`, any number per type, e.g. a car for small groups first and a minibus second); requests send `VehicleIds` in order (duplicates refused in `ProductTypeFieldsValidation`), and product details return the full vehicles with their images. Language delete and default-language moves check vehicle texts like meeting point texts. Order items are not checked against a vehicle's capacity yet.
- `GET api/products` takes an optional `type` (`ProductType`) that keeps only products of that type; UPAdmin's order item editor uses it to search products of the chosen type.
- An order (`api/orders`, admin-only) belongs to a customer and holds up to 10 items; any product status may be ordered (UPWeb ordering will need `Published` only). `OrderItemPreparer` checks each item against its product and snapshots `ProductType`, `ProductName` and the base-currency `UnitPrice` (no base price: 400); `Order.CurrencyCode` is the base currency at creation, so totals keep their meaning when the base currency changes. Where an item starts follows `ProductTypeRules.Pickup`, sent on product details as `pickupKind` and `needsDropoff` (computed like `pricingType`) so UPAdmin shows the right fields without repeating the rule: group types need `MeetingPointId`, one of the product's meeting points, and no addresses; individual types need `PickupAddress` and no meeting point, and `IndividualTransfer` also needs `DropoffAddress` (`ProductTypeRules.NeedsDropoff`); anything else is 400. A meeting point used by an order item can't be deleted (409). Item requests send `DepartureDate` + `DepartureTime` (Prague local time, `Domain/Schedules/ScheduleTimeZone`, the schedule's clock); `OrderItemPreparer` stores both and computes `StartsAt` (UTC) from them, so no client converts time zones. They must be a departure of the product's schedule (400 otherwise, and 400 when the product has no schedule), and a day with no fixed start (empty `DailyDepartureTimes`, or a weekday departure without a time) accepts any time that day. `ScheduleDepartures.Between` (`Domain/Schedules`) is the one place that turns a schedule into dated departures: an override replaces its dates (no times = no departures), otherwise the active period and the availability decide. `GET api/products/{id}/schedule/departures?from=&to=` (at most 366 days) returns them as `{ date, time }` (`time` null = no fixed start) for UPAdmin's departure picker.
- Images (`Images` feature, owners `Product`, `MeetingPoint`, `Vehicle`, `User`) live in Cloudflare R2, never in the database. `ImageEncoder` (SkiaSharp) turns every upload into two WebP files: the image (longest side ≤1600 px, quality 80, key `{EntityType}/{EntityId}/{ImageId}.webp`) and a thumbnail (≤160 px, quality 75, same key with `-thumb.webp`, derived in `ImageService.ThumbnailKey`, not stored). Both are uploaded with `Cache-Control: public, max-age=31536000, immutable`, because a key is never reused, and deleted together. `ImageResponse` carries `url` and `thumbnailUrl`. The product, meeting point and vehicle list rows carry `thumbnailUrl`, the thumbnail of the first image by `SortOrder` (the cover), or `null` (`IImageService.GetCoverThumbnailUrlsAsync`, one query per page). `POST /api/images/thumbnails` rebuilds every thumbnail from the stored images; run it once after changing the thumbnail size or for images uploaded before thumbnails existed. Missing or unreadable files are skipped with a warning (`ImageLog` 1101).
- Every entity with the shared list API (products, orders, customers, currencies, languages, meeting points, order items, plan steps) has a manual row order: `SortOrder` on the model (`Domain/Ordering/ISortable`), never in a create or update request and not in list responses. `GetAllAsync` orders by `SortOrder`, then `Id` (products only when no `sortField` is given). `CreateAsync` appends new records at the end (`SortOrdering.NextSortOrderAsync`, or the parent's last child + 1 for order items and plan steps). Each controller has `PUT <base>/order` with `MoveRequest { id, targetId }` (204, or 404 when either row is not in that list), which puts the row where the target is through `SortOrdering.MoveAsync` (`Infrastructure/Ordering`): one transaction that shifts the rows between them by one with `ExecuteUpdate`. Moving by the target's id instead of an index keeps it right when the client has only some pages loaded and when deletes left gaps. A new sortable entity implements `ISortable` and uses both helpers.
- Logging uses source-generated `[LoggerMessage]` methods, not `logger.LogX(...)` calls. Each feature keeps them in one `<Feature>Log` class as `ILogger` extension methods with unique event IDs (see `Infrastructure/Auth/AuthLog.cs`: Auth owns 1000–1099).
- No comments in code: no `//` or `/* */` comments, no `/// <summary>` blocks, no section dividers, and no "why" comments. Express intent through names (variables, methods, constants, test names). Rationale goes in the commit message, this file or `BACKLOG.md`. Generated migrations are exempt.
