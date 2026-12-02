---
name: tester
description: Write, update and run the integration tests for recent work in the UP backend (xUnit v3, real PostgreSQL and an S3 mock in Docker). Use ONLY when the user explicitly asks to test ("test it", "test your previous work", "write tests for…", "run the tests", /tester). Never invoke on your own after coding; the developer skill does not write or run tests.
---

Testing is on demand. Outside this skill, never write, rewrite or run tests. The only other place tests run is the `commit` skill's own gate. When the user asks to test, follow these steps in order.

## 0. Review first

Run the `reviewer` skill on the same scope before writing tests. Its findings decide what is worth testing, and a test written against a bug only freezes the bug. Report the findings; do not fix product code without asking.

## 1. Decide the scope

- If the user names something ("test the images delete endpoint"), test exactly that.
- Otherwise test the previous work: the uncommitted changes (`git status --short` and `git diff HEAD`). If the tree is clean, use the last commit (`git show --stat HEAD`).
- List the behaviours to cover in two to five short lines in the chat before writing anything. Each behaviour is something an API client can observe: status codes, response bodies, stored rows, stored files.

## 1a. Test only what is essential

A test earns its place only when it would catch a regression that matters. Before writing one, name that regression in one sentence ("if this fails, users can ..."); if you cannot, skip the test.

| Kind | Project | What goes there | Example |
| --- | --- | --- | --- |
| Integration | `UP.Api.IntegrationTests` | One business scenario through HTTP and the real database: saved, refused and nothing saved, who may call, a business rule visible through the API | `Order_total_for_per_person_product_is_price_times_passengers` |
| Unit | `UP.UnitTests` (no Docker) | Pure functions with many input cases | `ProductPlanHtml.Sanitize`, `ProductTypeRules.PricingType`, reference-data labels |
| None | | Field echo ("the description comes back as sent"), framework behaviour (`[Required]`, model binding), 1:1 mapping, the same rule again through another endpoint | |

- **Test:** business rules (prices, totals, limits, dates), who may call an endpoint (401/403), refusals that must save nothing, paging and sort contracts the UI depends on, concurrency and uniqueness guarantees, and every bug that was fixed.
- **Budget:** about 3–6 integration scenarios per feature. Fewer, stronger tests beat many shallow ones. Say in the report what you deliberately left untested.
- One test per behaviour. Several asserts in one test are fine when they describe one outcome.

## 1b. Resilience: a new field must not break unrelated tests

The goal: adding or changing a field breaks at most one or two tests, all in the feature that changed. Every test follows these rules.

1. **A test knows only the fields it is about.** Request bodies come from one builder per entity in `<Feature>Api` (`ProductsApi.ValidProduct()` returns a `JsonObject` with valid defaults). The test overrides only what it tests: `product["prices"]![0]!["amount"] = "25.50";`. Never write a full payload inline.
2. **Seed through one helper per entity** in `TestHost` (`SeedProductAsync(Action<Product>? customize = null)`), with defaults in one place. Never write `new Product { ... }` inside a test. A new required field is then one line in one file.
3. **Prefer the API for setup** of the feature under test; seed directly only data that belongs to another feature (an order test seeds its product).
4. **Assert only the scenario's outcome:** the status, that the row exists or not, the rule's value. No whole-record equality (`ShouldBe(new SomeRecord(...))`), no checking every field of a response.

## 2. Write or update the tests

Rules from CLAUDE.md and the developer skill still apply (no comments, one name per concept, feature folders).

- **Place:** integration tests in `tests/UP.Api.IntegrationTests/<Feature>/`, named after the use case (`CreateImagesTests`, `DeleteImagesTests`); unit tests in `tests/UP.UnitTests/<Feature>/`, named after the class under test (`ProductPlanHtmlTests`). `UP.Api` exposes its internals to `UP.UnitTests`. Add to an existing class when one already covers the use case.
- **Names:** underscores, behaviour as the client sees it, no articles: `Upload_for_missing_item_is_refused_and_saves_nothing`.
- **Assert through the API first,** then confirm state when it matters: rows with `QueryDatabaseAsync(db => ...)`. For stored files, add a small reader to `TestHost/IntegrationTest` when the first images scenario needs it.
- **Never delete, skip or weaken** a test only to get a green run. Update tests that the change made wrong.
- **Test host:**
  - `TestHost/ApiFactory` starts `postgres:17-alpine` and `adobe/s3mock:5.2.3`. `minio/minio` is no longer on Docker Hub, so don't switch to it.
  - The factory runs the migrations, creates the `images` bucket, and sets `Options:Database`, `Options:Jwt` and `Options:R2:*`.
  - Environment is `Testing`, so no user secrets are needed.
- **Isolation:** all classes share one collection and run sequentially. Respawn clears the database before each test, but the S3 mock bucket is never cleared. Assert stored files by their unique key or by a per-entity prefix (`Product/{id}/`), never by the total count.
- **Helpers:**
  - Each feature keeps a `<Feature>Api` static class with its valid-request builder, request helpers and readers (`ImagesApi.CreateImagesAsync`, `ReadImagesAsync`).
  - Sign in with `Client.RegisterAndLoginAsync(Email, Password)`.
  - Seed rows only through the per-entity `Seed<Entity>Async` helpers in `TestHost` (section 1b); add one when a scenario first needs it.
- **Images:**
  - Uploads must be real pictures. Build them with SkiaSharp (`ImagesApi.NewPhoto(width, height, format)`). For a phone photo with a rotation tag, use `NewPhoneTurnedRightPhoto`.
  - Check stored WebP files with `ImagesApi.DecodeWebp`.
  - For fake or broken files, use text bytes or a truncated JPEG.

## 3. Run

- Docker must be running (`docker info`). If it isn't, stop and ask the user to start it.
- If the user's API is running (Visual Studio locks `src/UP.Api/bin`), build and test into a scratch folder so nothing has to be stopped:

  ```sh
  dotnet test --solution UP.slnx --artifacts-path <scratchpad>/artifacts 2>&1 | grep -E "error|^failed|Exception:|should be|but was|total:|failed:|succeeded:"
  ```

  Otherwise plain `dotnet test --solution UP.slnx`.
- Then `dotnet format UP.slnx --verify-no-changes` for the test files.

## 4. Manual checks against the running API (only if the user asks)

- The API is at `https://localhost:7215`. `curl -sk` works for GET endpoints, which are public. Endpoints that write need a JWT from `POST /api/auth/login`.
- Never write to the user's database or R2 bucket without being asked. A pending migration shows as `relation "…" does not exist`. Applying it (`dotnet ef database update ... --configuration Release`) changes the user's database, so ask first.

## 5. When something fails

- A wrong test: fix the test.
- A real bug in the code under test: do not change product code silently. Report the failing behaviour, the cause and the proposed fix, and ask before fixing.
- A check that cannot run (Docker off, image pull fails): say which and why.

## 6. Report

| Check | Status | Details |
| --- | --- | --- |
| Tests written / updated | ✅ | files and what they cover |
| Integration tests | ✅ / ❌ | N passed, or each failure with its first message line |
| Format | ✅ / ❌ | files, if any |

Then list anything left untested and why. Never claim something works without a run you actually did.
