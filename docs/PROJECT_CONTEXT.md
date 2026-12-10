

# Darcom Project Context

**Audit date:** 2026-12-03  
**Scope:** Static source audit. Git status showed extensive pre-existing modifications and untracked migrations/tests; those were treated as user work and preserved. Builds/tests were subsequently run as part of the follow-up implementation task, not during the original audit.

## Project overview

Darcom is a React and ASP.NET Core real-estate platform with public property browsing, purchase/rental inquiries, user accounts, owner listing requests, broker workflows, and an Admin dashboard. The catalog uses North Coast Village/Zone data while retaining a legacy City/Area/Location hierarchy. The public search path restricts listings to active villages, but other content (notably the developer directory, sample assets, and legacy data) includes markets outside the North Coast brief.

## Actual technology stack

- Backend: .NET 10 / ASP.NET Core Web API, C#, EF Core 10, SQL Server, ASP.NET Core Identity, JWT, MediatR, FluentValidation, SignalR, Hangfire, and xUnit.
- Frontend: React 18, Vite 5, JavaScript/JSX, React Router, Axios, Bootstrap 5, Bootstrap Icons, Swiper, and SignalR client.
- Solution: `Backend/Darcom.slnx` contains API, Application, Domain, Infrastructure, and Tests.
- Local storage is implemented behind `IStorageProvider`; only the Local provider is registered. External object storage is not present.

## Repository structure and architecture

| Area | Responsibility |
|---|---|
| `Backend/Domain` | Entities, enums, core rules, base entity |
| `Backend/Application` | DTOs, validators, services, MediatR features, abstractions, pipeline behaviors |
| `Backend/Infrastructure` | EF Core context/configurations/migrations/stores, security integrations, storage, notifications, Hangfire, seeding |
| `Backend/API` | Controllers, authentication setup, middleware, SignalR hub, configuration |
| `Backend/Tests` | xUnit test suite |
| `frontend/src/pages` | Public, account, broker, and admin pages |
| `frontend/src/components` | Reusable UI components |
| `frontend/src/services` | Axios client and API wrappers |
| `frontend/src/context`, `hooks`, `i18n`, `styles` | Shared state, hooks, translations, global styling |
| `phases` | Historical implementation plans |

Typical flow: React page -> service wrapper -> API controller -> MediatR feature/Application service -> store interface -> EF Infrastructure store -> SQL Server. Controllers commonly dispatch MediatR requests. Application registers validation, request logging without payload values, and performance behaviors. API middleware maps validation and business errors to a standard response envelope.

## Domain entities and relationships

- **Identity:** `User`, `Role`, `UserRefreshToken`, `EmailOtpCode`; user links to optional `BrokerProfile`, favorites, notifications, and owned/managed/broker properties and submissions.
- **Catalog:** `Property` relates to `PropertyType`, required `Village`, optional `Zone`, legacy `Location`, optional owner/agent/creator/broker/listing request; it owns images, videos, documents, features, amenities, favorites, reviews, and rental periods. `Village` contains `Zone`; old `City` -> `Area` -> `Location` remains. `Amenity` and `PropertyType` are lookups.
- **Transactions:** `PurchaseRequest` -> property and buyer; `BookingRequest` -> property and renter; confirmed dates are `RentalPeriod`; `Payment` can link to either request; `Document` may link to a user or purchase request.
- **Leads/workflows:** `PropertyRequirement` optionally links to user, type, village, zone, and assigned staff. `PropertyListingRequest` links a user to optional village/zone and resulting property, with manual location fields. `BrokerPropertySubmission` links broker, village, zone, and resulting property. `BrokerPropertyRequest` links broker and property.
- **Operations/engagement:** `Favorite`, `Review`, `PropertyInquiry`, `PropertyView`, `SearchHistory`, `ContactMessage`, `Notification`, `AuditLog`, `SiteContent`, `ScheduledJobRecord`, `JobDispatchLog`.

Configurations define relational delete behavior, uniqueness for slugs/request numbers, filtered indexes for active duplicate requests, and property lookup indexes. Rental overlap is checked in application code; no DB exclusion/locking mechanism for overlapping periods was identified in the schema.

## Database and configuration

`DarcomDbContext` is in `Backend/Infrastructure/Persistence`; configurations, seed logic, migration files, and model snapshot are in sibling folders. The migration chain begins with `20260920004737_InitialCreate`, then auth, request deduplication, CMS, broker/North Coast workflows, Identity, notifications/jobs, and recent WhatsApp/manual-location and booking-note migrations. Recent migrations were untracked at audit time; database application state was not inspected.

SQL Server uses `ConnectionStrings:Default`. Development launch settings bind API to `http://localhost:5153`; frontend `.env.example` uses `http://localhost:5153/api` and Vite uses 5173. Production example uses placeholders. Production startup fails without `JWT:Key`; Development configuration contains development-only key and seed/admin settings. Do not use those values outside local development. No secrets are reproduced in this report. Database connectivity and migrations were not tested in the original audit.

## API endpoint map

| Area | Main routes | Access |
|---|---|---|
| Health | `GET /api/health` | Public |
| Auth | `/api/auth/*` including OTP, Google, register/login/admin-login, refresh/logout, password reset | Public flows; session revocation requires auth; refresh token uses HttpOnly cookie |
| Users | `/api/users/me`, `/change-password` | Authenticated |
| Catalog | `/api/properties`, `/featured`, `/search`, `/slug/{slug}`, `/{id}`, `/{id}/related` | Public reads; authorized writes |
| Availability/media | `/api/properties/{id}/rental-periods`; `/api/properties/{id}/media/*`; seller/broker rental period routes | Owner/Admin access checks for calendar/mutations; public media listing |
| Purchases/rentals | `/api/purchase-requests`, `/api/booking-requests` and `/my` | Authenticated; Admin queues/status under `/api/admin/*` |
| Listing requests | `/api/property-listing-requests` and `/my`; Admin listing/status/create-property routes | Authenticated submitter; Admin management |
| Seller/broker | `/api/seller/properties/*`, `/api/broker/*` | Authenticated; role/approval checks in API/services |
| Leads | `/api/requirements` and `/my`; Admin `/api/admin/requirements` and status | Public create; own reads; Admin management |
| Inquiries/contact | `/api/inquiries/properties/{id}`, `/api/inquiries`, `/api/contact` | Public submission; Admin inquiry listing |
| Favorites/notifications | `/api/favorites/*`, `/api/notifications/*` | Authenticated own data |
| Lookups/CMS | `/api/lookups/*`, `/api/site-content/*` | Public reads; Admin CMS writes |
| Admin | `/api/admin/*` | Controller requires Admin role; dashboard, transactions, properties, users, villages/zones, brokers, leads, reviews, CMS, audit |

Frontend service paths should be checked against controllers when contracts change. API responses generally use `{ success, message, data, errors }`.

## Frontend pages and API mapping

`App.jsx` provides routes and client guards. `/`, `/properties`, `/properties/:slug`, and `/rent` use catalog/lookups/content; `/rent` redirects to a filtered property list. `/checkout/:slug` uses property details and purchase/booking services. `/sell` submits owner listing requests. Login/register/reset pages use auth services; `/profile` uses user/request services; `/broker/*` uses broker endpoints; `/admin` hosts dashboard modules via admin services. Compare/favorites use catalog/favorite APIs. Contact submits to contact endpoint. `/developers` currently uses a hardcoded directory rather than authoritative developer records/API. React role guards are navigation UX only; API authorization is the security boundary.

## Authentication and authorization

ASP.NET Identity stores users/roles with integer IDs, lockout, and password hashing. Self-registration chooses Buyer server-side. Broker registration includes phone OTP/document flow; email OTP and Google OAuth/login are implemented. JWT checks issuer/audience/signature/lifetime. Refresh tokens are hashed and revocable; browser refresh token is HttpOnly and omitted from JSON. Admin login has IP rate limiting. API also configures rate limiting, CORS, security headers, and production JWT fail-fast. Admin controllers and SignalR hub require Admin. Owner data is included by the property-details mapper only when it receives the Admin flag; public DTOs should continue to be audited for private fields.

## Business workflows and implementation status

- **Properties:** purpose/status enums, server-side filtering/pagination, public status visibility, active North Coast village restriction, seller draft/review, Admin approval/rejection, media metadata, publish scheduling. Partial: legacy geography remains; developer content and some assets drift outside North Coast scope.
- **Rentals:** authenticated request validates rent purpose/status, dates, duplicates, and confirmed-period overlap. Admin status approval creates `RentalPeriod`; leaving Approved removes it. Customer reads own requests. Owner/Admin availability APIs are gated. Concurrency remains a risk: transaction + overlap check is not a demonstrated serializable/locked guarantee.
- **Purchases:** authenticated request checks property and active duplicate, records customer/financial fields, creates reference, notifies Admin, audits; customers read own and Admin reviews/updates status and notes.
- **Owner listing:** authenticated request accepts official or manual location fields; Admin reviews, schedules inspection, and can create property from request.
- **Brokers/leads:** broker profile approval and submission/request workflows; public/authenticated customer requirement leads; Admin queues and status/assignment management.

## Admin modules and permissions

Admin UI tabs include overview, purchase/rental requests, properties, users, approvals, owner listing requests, villages/zones, brokers, customer leads, inquiries, reviews, catalog, CMS, and audit. Backend `/api/admin` uses `[Authorize(Roles = "Admin")]`; private broker documents and admin hub have role restrictions. Continue validating ownership and DTO shaping server-side.

## Issues, gaps, and priorities

1. Add SQL Server integration coverage and reliable concurrency control for overlapping rental approvals/admin periods.
2. Audit public/private DTOs and owner/media/document endpoints, including mutations and per-resource ownership.
3. Enforce North Coast-only content across developer listings, seeded/sample content, and legacy fallbacks.
4. Reconcile recent working-tree edits/migrations and verify them against a disposable database snapshot before deployment.
5. The README API map and historical green checks are stale relative to current routes and modifications; rerun builds/tests and update docs.
6. Developer directory is hardcoded; hero references remote Unsplash imagery and asset TODOs remain.
7. Validate production SQL, SMTP/Google, CORS, storage, Hangfire, and migrations in deployment configuration.
8. Some Arabic source strings appear mojibaked in terminal output; verify source encoding and actual browser rendering.

**Verification limits at audit time:** no database, deployment, or runtime audit; build/test state was not established then. A later follow-up build/test run passed frontend production build and all 128 xUnit tests, with pre-existing nullable-reference warnings in InquiryService, RequestService, MediaService, and EngagementStore.
