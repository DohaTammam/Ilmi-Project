# Reusing the ASP.NET Core Identity tables in Users & Identity

**Status:** **decided 2026-11-26**: option 2 (hybrid) and all decisions D1-D12 in section 9 confirmed as recommended. The design documents were updated to revision 2; code and migrations are not changed yet.
**Inputs:** the approved design [db-final-design.md](db-final-design.md) (section 5), the table reference [db-table-reference.md](db-table-reference.md), the existing `MyAppDb` database, and the repo's existing Users & Identity code and migration.
**Important:** approved decision **Q-F6 / F22** ("no ASP.NET Core Identity stores, only the password hasher") was confirmed on 2026-11-26. Choosing option 1 or 2 below **reverses that decision**, so it needs explicit re-approval.

---

## 1. What exists today (checked, not assumed)

There are **three** different starting points, and they do not agree.

| # | What | Where | Shape | Data |
|---|---|---|---|---|
| E1 | **`MyAppDb`** database with the `Init` migration | LocalDB `(localdb)\MSSQLLocalDB`, history row `20261125164258_Init` (EF 10.0.15) in `dbo.__EFMigrationsHistory` | Default Identity v2 schema: the 7 `AspNet*` tables in **`dbo`**, PascalCase, keys **`nvarchar(450)` (string)**, cascade deletes, `EmailIndex` not unique | **0 rows in every table** (checked 2026-11-26) |
| E2 | The `MyApp` project and its `Migrations` folder | **Not found** in this repository or its parent folders | n/a | n/a |
| E3 | The repo's own Users & Identity module: `UsersIdentityDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>` and migration [`20261125231946_InitialUsersIdentity`](../../src/Modules/UsersIdentity/Ilmi.Modules.UsersIdentity.Infrastructure/Persistence/Migrations/20261125231946_InitialUsersIdentity.cs) | `src/Modules/UsersIdentity` | **Already a hybrid**: the 7 `AspNet*` tables in schema **`users`** with **Guid** keys, PascalCase, plus custom snake_case tables. The Domain `User` and `ApplicationUser` share the `AspNetUsers` row (table splitting). | **Not applied anywhere**: no `Ilmi` database exists on LocalDB |

Consequences:

* `MyAppDb` cannot be "reused" as it is: its key type (string) and schema (`dbo`) both conflict with the module rules (section 4, points 5 and 6). Because it is **empty**, nothing is lost by not reusing the physical tables. What we really reuse is Identity's **table model and its tested code** (`UserManager`, `SignInManager`, password hasher, lockout, security stamp, external-login linking).
* The repo (E3) already follows the hybrid path, but it was written **before** the final design and differs from it in several places (section 7.3). It is unapplied, so it can be regenerated without risk.
* The request mentions Razor Pages; this repository is an API with controllers (`Ilmi.Api`, `MapControllers`). The analysis holds for both, but see decision D11.

---

## 2. Table-by-table decision

| Approved table (`users.`) | Decision | Identity table used | Why |
|---|---|---|---|
| `users` | **Map onto Identity** | `AspNetUsers` (custom `ApplicationUser : IdentityUser<Guid>`) with extra columns | Identity's user table already has email, password hash, lockout and security stamp. Our business columns are added to it. |
| `user_credentials` | **Remove** (merged into the user row) | `AspNetUsers.PasswordHash`, `AccessFailedCount`, `LockoutEnd` | Identity keeps the password on the user. A NULL `PasswordHash` means "social-only account". |
| `external_logins` | **Map onto Identity** | `AspNetUserLogins` (custom `IdentityUserLogin<Guid>` subclass) with extra columns | Same purpose: provider + provider's user key → user. |
| *(future security roles)* | **Use Identity**, empty in Phase 1 | `AspNetRoles`, `AspNetUserRoles`, `AspNetRoleClaims` | The design reserved "roles/permissions" tables for later. Identity's are a good fit. **Business Rules never go here.** |
| *(no equivalent)* | **Keep, unused** | `AspNetUserClaims`, `AspNetUserTokens` | Required by `IdentityDbContext`; empty in Phase 1. Not used for OTP or refresh tokens (section 4). |
| `external_user_profiles` | **Keep custom** | n/a | External-only data (birth date, age group, mobile, QR, terms). Identity has nothing like it. Plain FK `user_id` → the Identity user table; "External users only" is an application rule since the 2026-11-28 amendment (the composite FK on `user_kind` was removed). |
| `avatars`, `disability_types`, `user_accessibility_needs` | **Keep custom** | n/a | Business lookups and declared needs. |
| `user_settings` | **Keep custom** | n/a | Language, email opt-ins and the special-needs consent (`notify_ilmi_special_needs`, moved here 2026-11-28); not an Identity concept. |
| `rules`, `user_rule_assignments`, `user_rule_history` | **Keep custom** | n/a | Business Rules must stay separate from security roles (section 4, point 4). The `rules.user_type`, `age_from`, `age_to` columns added on 2026-11-28 are business data and stay on `rules`, not on Identity's `roles`. |
| `otp_challenges`, `verification_lockouts` | **Keep custom** | n/a | Identity's token providers cannot model them (section 4, point 2). |
| `user_sessions` | **Keep custom** | n/a | `AspNetUserTokens` holds one value per (user, provider, name) with no expiry, device or revoke data. |
| `quick_login_registrations` | **Keep custom** | n/a | Not covered by Identity (section 4, point 3). |
| `login_audit` | **Keep custom** | n/a | Identity has no login log. |

Result: **2 approved tables disappear** (`user_credentials`, `external_logins`), **7 Identity tables** are added (5 of them stay empty in Phase 1), **13 custom tables stay**. Users & Identity goes from 16 to **20 tables**; the database from 38 to **42**.

---

## 3. Column mapping

### 3.1 `users.users` + `users.user_credentials` → Identity user table

Proposed physical name: `users.users` with snake_case columns (decision D3). The second column shows the Identity property; "**new**" means a column added to `ApplicationUser`.

| Approved column | Identity property / column | Notes |
|---|---|---|
| `users.id` `uniqueidentifier` | `Id` (`IdentityUser<Guid>`) | Same type. The application still generates sequential GUIDs. |
| `users.email` `nvarchar(254)` UQ, lower case | `Email` + `NormalizedEmail` | Identity stores the address as typed in `Email` and an **upper-case** copy in `NormalizedEmail`; uniqueness goes on `NormalizedEmail`. Configure `Email` as NOT NULL and set `RequireUniqueEmail = true`. Length: Identity default 256 (or configure 254). |
| *(none)* | `UserName`, `NormalizedUserName` | Identity requires a user name; set it **equal to the email** (the repo already does). Duplicate data, accepted. |
| `users.email_verified_at` | `EmailConfirmed` (bit) **+ new `email_verified_at`** | Identity keeps only a yes/no flag. Keep the timestamp as an extra column if the date is needed (decision D6). |
| `user_credentials.password_hash` | `PasswordHash` (`nvarchar(max)`, NULL) | NULL = no password (social-only, C4). Same PBKDF2 hasher the design already planned to reuse. |
| `user_credentials.password_changed_at` | **new `password_changed_at`** (NULL) | Not in Identity. `SecurityStamp` also changes on password change and can invalidate sessions. |
| `user_credentials.failed_login_count` | `AccessFailedCount` (`int`) | Password-login failures. |
| `user_credentials.locked_until` | `LockoutEnd` (`datetimeoffset`) + `LockoutEnabled` | Type is `datetimeoffset`, not `datetime2(3)`: an accepted exception to the convention. |
| `user_credentials.row_version` | `ConcurrencyStamp` + the user's `row_version` | Identity uses `ConcurrencyStamp` as its concurrency token. Keeping `row_version` too is redundant but harmless (decision D12). |
| *(none)* | `SecurityStamp` | **Useful**: changes when the password changes; sessions can check it. |
| *(none)* | `PhoneNumber`, `PhoneNumberConfirmed`, `TwoFactorEnabled` | **Unused**, left NULL/false. The mobile stays in `external_user_profiles.mobile_e164` (needs the country id and global uniqueness). |
| `users.user_type` (was `user_kind`) | **new `user_type`** | + CHECK `External, Internal`. The alternate key `(id, user_kind)` was dropped on 2026-11-28 with the profile's composite FK. |
| `users.first_name`, `last_name` | **new** | + name CHECK. |
| `users.account_status` | **new** | + CHECK, default `Active`. |
| `users.is_active` | **new** | Default 1. |
| `users.activation_expires_at` | **new** | + CHECK required when `PendingActivation`. |
| `users.created_at`, `updated_at` | **new** | Audit interceptor. |
| `users.created_by_user_id`, `updated_by_user_id` | **new** | Self FK, RESTRICT. |
| `users.row_version` | **new** | `rowversion`. |

### 3.2 `users.external_logins` → Identity user logins table

Proposed physical name: `users.user_logins`.

| Approved column | Identity property / column | Notes |
|---|---|---|
| `id` | *(none)* | Identity's PK is `(LoginProvider, ProviderKey)`; no surrogate id is needed. |
| `user_id` FK, **UQ** | `UserId` FK | Add **UQ `(user_id)`** for "one social identity per account" (C4). The repo currently has UQ `(UserId, LoginProvider)`, which allows Google **and** Apple on one account (decision D5). |
| `provider` CHECK `Google, Apple` | `LoginProvider` | Add CHECK `IN ('Google','Apple')`. |
| `provider_subject` | `ProviderKey` | The provider's `sub`. |
| UQ `(provider, provider_subject)` | PK `(LoginProvider, ProviderKey)` | Same guarantee. |
| *(none)* | `ProviderDisplayName` | Optional label, unused. |
| `provider_email` | **new** (custom `IdentityUserLogin<Guid>` subclass) | Needed for "email already exists" handling. |
| `is_private_relay` | **new** | Apple relay addresses. |
| `created_at` | **new** | |
| `last_used_at` | **new** | |

### 3.3 Identity tables with no approved equivalent

| Table (proposed name) | Identity origin | Phase 1 use |
|---|---|---|
| `users.roles` | `AspNetRoles` | Empty. Future security roles only. |
| `users.user_roles` | `AspNetUserRoles` | Empty. |
| `users.role_claims` | `AspNetRoleClaims` | Empty. |
| `users.user_claims` | `AspNetUserClaims` | Empty. |
| `users.user_tokens` | `AspNetUserTokens` | Empty. Not used for OTP or refresh tokens. |

---

## 4. Conflicts and risks (the reasons the original design rejected Identity)

| # | Concern | Finding | Verdict |
|---|---|---|---|
| 1 | **Social-only accounts with no password** | `PasswordHash` is nullable and `UserManager.HasPasswordAsync` checks it, so storage is fine. Two gaps: (a) "one social identity per account" needs an extra UQ on `UserId` in the logins table; (b) the logins table needs extra columns (`provider_email`, `is_private_relay`, `created_at`, `last_used_at`), which means a custom `IdentityUserLogin<Guid>` subclass and the longer generic form of `IdentityDbContext`. | **Solved** with configuration. Loses the clean "no credentials row" model, but `PasswordHash IS NULL` says the same thing. |
| 2 | **Email OTP for every login, encrypted pending payload, cross-purpose lockout** | Identity's email token providers create codes from the security stamp. They cannot store a code **before the account exists**, count resends, keep an encrypted form payload, or share one lock across purposes. `AspNetUserTokens` has no expiry or attempt columns. | **Not covered.** Keep `otp_challenges` and `verification_lockouts`. Identity lockout (`AccessFailedCount`/`LockoutEnd`) is used **only** for wrong passwords. |
| 3 | **Quick Login with a device public key** | Identity has no device-key model. Newer Identity versions add browser passkey (WebAuthn) support; that is a different flow (browser ceremony, no "one user per device" rule, no revoke reasons) and would need its own evaluation. | **Not covered.** Keep `quick_login_registrations`. |
| 4 | **Business Rules must not mix with security roles** | Nothing forces Rules into `AspNetRoles`. Keep `rules` / `user_rule_assignments` / `user_rule_history` custom and leave the roles tables for authorisation. The repo already does this. | **Solved** by discipline, plus an architecture/code-review rule: no `RoleManager` call with a Rule code. |
| 5 | **Schema per module and snake_case** | Schema: `HasDefaultSchema("users")` already puts Identity tables (and `users.__EFMigrationsHistory`) in `users` (the repo does it). Names: after `base.OnModelCreating`, `ToTable("users")`, `ToTable("user_logins")`... and `HasColumnName("password_hash")`... rename everything; Identity's stores work through EF mapping, so renamed tables and columns are fully supported. Index names (`UserNameIndex`, `RoleNameIndex`, `EmailIndex`) can be renamed with `HasDatabaseName`. If the tables were already deployed, the rename is a separate migration (`RenameTable` / `RenameColumn` = `sp_rename`, metadata only) that must be **reviewed** so EF does not generate drop-and-create. Here nothing is deployed, so the first migration simply creates the final names. | **Solved** with configuration (decision D3). |
| 6 | **Primary key type** | Default `IdentityUser` uses a string key (as in `MyAppDb`: `nvarchar(450)`). Use **`IdentityUser<Guid>`** / `IdentityRole<Guid>` (the repo already does). A string key would force every `user_id` column in all 6 modules to become `nvarchar(450)`. | **Use `IdentityUser<Guid>`.** `MyAppDb` cannot be kept as is. |
| 7 | **No physical FK across schemas** | All Identity tables live in `users`; their FKs stay inside the module. Other modules keep plain `user_id` columns with no FK. Nothing changes. | **No conflict.** |
| 8 | **Cascade deletes** *(extra)* | Identity configures CASCADE from the user to logins, claims, tokens and roles. The design uses RESTRICT and never hard-deletes users. | Override to RESTRICT (decision D8). Low risk either way, since users are not deleted. |
| 9 | **Lockout settings come from the database** *(extra)* | The design reads `login.max_failures` and `login.lock_minutes` from `platform.system_settings` at runtime. Identity's `LockoutOptions` are fixed at startup. | Read the settings when the app starts (a change then needs a restart), or keep the lockout check in our code using Identity's columns (decision D7). |
| 10 | **`UserManager` saves on its own** *(extra)* | `UserStore` calls `SaveChanges` after each `UserManager` operation. Cross-module writes (for example "create dependent" + "guardian becomes Parent" + family link) must run in one transaction. | Wrap such flows in an explicit transaction on the shared connection (already rule 4 of the cross-module rules), or use the store with `AutoSaveChanges = false`. Must be covered by integration tests. |
| 11 | **Wider tables and two concurrency tokens** *(extra)* | Unused columns (`PhoneNumber`, `TwoFactorEnabled`), duplicate `UserName`, `ConcurrencyStamp` + `row_version`. | Accepted cost; no functional risk. |
| 12 | **Dependency on Identity schema versions** *(extra)* | Future Identity versions may add columns or tables (for example passkeys). Upgrades then need a reviewed migration. | Pin the Identity schema version in configuration; review each upgrade. |

---

## 5. What would change in `MyAppDb` and the `Init` migration, and how to do it safely

### 5.1 Needed changes (if the physical `MyAppDb` tables were kept)

| Change | Why | Difficulty |
|---|---|---|
| Move the 7 tables from `dbo` to `users` | Schema per module | Easy: `ALTER SCHEMA users TRANSFER dbo.AspNetUsers` (metadata only) |
| Change every key from `nvarchar(450)` to `uniqueidentifier` | Section 4 point 6 | **Hard**: every PK, FK and index on those columns must be dropped and recreated, and existing string ids converted |
| Rename tables and columns to snake_case | Naming convention (D3) | Easy: `sp_rename` |
| Add the business columns (section 3.1, 3.2) | Design | Easy for empty tables; existing rows would need defaults |
| Make `Email` NOT NULL, unique `NormalizedEmail`, UQ `user_logins(user_id)`, CHECKs, RESTRICT | Design | Easy for empty tables |
| Move the history row from `dbo.__EFMigrationsHistory` to `users.__EFMigrationsHistory` and own it from `UsersIdentityDbContext` | One context and history per module | The `Init` migration belongs to another project's DbContext (`MyApp`), so it cannot simply continue |

### 5.2 Recommended way, given that `MyAppDb` is empty

1. **Do not alter `MyAppDb` in place.** Leave it alone (or drop it once the team agrees); it holds no data.
2. **Do not build on the `Init` migration.** It belongs to a different project and DbContext.
3. Point the application at the module database (`Ilmi`, or whatever name is chosen, decision D2) and let `UsersIdentityDbContext` create the Identity tables **in `users`, with Guid keys and final names**, in its **first** migration.
4. Delete and regenerate the repo's unapplied `InitialUsersIdentity` after the design is updated (section 7.3), so the first applied migration already matches the approved design.

### 5.3 If a database with real Identity data ever has to be converted

Use a **copy-and-switch** approach, never an in-place key change:

1. Back up the database and freeze writes (maintenance window).
2. Create the new tables in `users` with Guid keys (the new migration).
3. Copy users with a mapping table old string id → new Guid (use `TRY_CONVERT(uniqueidentifier, Id)` when the old ids are GUID strings, otherwise generate new ids). Keep `PasswordHash` and `SecurityStamp` unchanged so existing passwords still work.
4. Copy logins, roles, user roles and claims through the mapping table. Do not copy tokens (users sign in again).
5. Check row counts and spot-check logins in a test environment.
6. Switch the application, keep the old tables read-only for one release, then drop them.

---

## 6. Recommendation

### 6.1 The three options

| | (1) Reuse Identity fully | (2) **Hybrid** | (3) No Identity stores (approved design) |
|---|---|---|---|
| What it means | Use Identity for everything it offers: tokens for OTP, `AspNetUserTokens` for sessions, roles for Rules | Identity for user, password, lockout, social logins and future roles; custom tables for profile, Rules, OTP, sessions, Quick Login, audit | Custom tables for all; only `PasswordHasher<T>` reused |
| Fits the requirements | **No**: OTP-before-account, cross-purpose locks, sessions, Quick Login and Rules do not fit (section 4) | Yes, with configuration | Yes, by design |
| Speed to build | Fast at first, then slow: the gaps must be built anyway, on top of tables not designed for them | **Fastest overall**: password, lockout, security stamp and login linking come tested; the repo is already written this way | Slowest: lockout, security stamp and login-linking code must be written and tested |
| Long-term safety | Weakest: business logic hidden in generic token tables | Good: well-known, widely reviewed security code; cost is unused columns and Identity upgrade reviews | Good: smallest, clearest schema; all security code is ours to maintain and review |
| Schema clarity | Low | Medium (two concurrency tokens, unused columns, `UserName` = email) | High |
| Future security roles | Built in | Built in | New tables to design |

### 6.2 Verdict: **option 2, hybrid**

* Option 1 is not workable: four of the seven checks fail.
* Between 2 and 3 the difference is **who owns the password and lockout code**. Hybrid hands it to the Identity framework, which is reviewed by many people and already wired in this repo. Option 3 gives a cleaner schema but more security code of our own.
* Hybrid only stays safe if three rules are kept: business Rules never go into the roles table; OTP, sessions and Quick Login stay in custom tables; and cross-module writes run in an explicit transaction (risk 10).
* If the team prefers the cleaner schema and is happy to own the security code, option 3 remains valid. It is the design already approved; choosing it means removing Identity from the existing repo code.

---

## 7. Revised Users & Identity design (hybrid)

Unchanged tables keep every column, key and index from [db-final-design.md](db-final-design.md) section 5 and [db-table-reference.md](db-table-reference.md) section 2. Only the differences are listed.

### 7.1 Tables (20)

| Table | Origin | Change from approved design |
|---|---|---|
| `users.users` | **Identity** `AspNetUsers` (`ApplicationUser : IdentityUser<Guid>`) | Replaces approved `users` + `user_credentials`; columns in 7.2 |
| `users.user_logins` | **Identity** `AspNetUserLogins` (custom subclass) | Replaces `external_logins`; columns in 7.2 |
| `users.roles`, `users.user_roles`, `users.role_claims` | **Identity** | New, empty in Phase 1 |
| `users.user_claims`, `users.user_tokens` | **Identity** | New, empty in Phase 1 |
| `users.external_user_profiles` | Custom | Plain FK `user_id` → the Identity table. Amendment 2026-11-28: `user_kind` and the composite FK removed; `user_type` renamed `life_stage`; `notify_ilmi_special_needs` moved to `user_settings` |
| `users.avatars`, `users.disability_types`, `users.user_accessibility_needs` | Custom | Unchanged |
| `users.user_settings` | Custom | Amendment 2026-11-28: + `notify_ilmi_special_needs` |
| `users.rules` | Custom | Amendment 2026-11-28: + `user_type`, `age_from`, `age_to`, `CK_rules_age_range` |
| `users.user_rule_assignments`, `users.user_rule_history` | Custom | Unchanged |
| `users.otp_challenges`, `users.verification_lockouts`, `users.user_sessions`, `users.quick_login_registrations`, `users.login_audit` | Custom | Unchanged; `revoked_reason` values `PasswordChanged` now triggered by an Identity password change |
| ~~`users.user_credentials`~~, ~~`users.external_logins`~~ | | **Removed** |

### 7.2 Changed tables in full

#### `users.users` (Identity user + business columns)
| Column | Type | Null | Key / constraint | Origin |
|---|---|---|---|---|
| id | uniqueidentifier | no | PK | Identity `Id` |
| user_name | nvarchar(256) | no | | Identity (= email) |
| normalized_user_name | nvarchar(256) | no | UQ | Identity |
| email | nvarchar(256) | no | | Identity (configured NOT NULL) |
| normalized_email | nvarchar(256) | no | **UQ** | Identity (unique by configuration) |
| email_confirmed | bit | no | | Identity |
| email_verified_at | datetime2(3) | yes | | custom (D6) |
| password_hash | nvarchar(max) | yes | | Identity; NULL = social-only |
| password_changed_at | datetime2(3) | yes | | custom |
| security_stamp | nvarchar(max) | yes | | Identity |
| concurrency_stamp | nvarchar(max) | yes | | Identity |
| phone_number | nvarchar(max) | yes | | Identity, **unused** |
| phone_number_confirmed | bit | no | | Identity, **unused** |
| two_factor_enabled | bit | no | | Identity, **unused** |
| lockout_end | datetimeoffset | yes | | Identity (password lockout) |
| lockout_enabled | bit | no | | Identity (always 1) |
| access_failed_count | int | no | | Identity |
| user_type | varchar(8) | no | CHECK `External, Internal` (was `user_kind` + AK, changed 2026-11-28) | custom |
| first_name, last_name | nvarchar(250) | no | name CHECK | custom |
| account_status | varchar(17) | no | CHECK, default `Active` | custom |
| is_active | bit | no | default 1 | custom |
| activation_expires_at | datetime2(3) | yes | CHECK | custom |
| created_at, updated_at | datetime2(3) | no | | custom |
| created_by_user_id, updated_by_user_id | uniqueidentifier | yes | self FK, RESTRICT | custom |
| row_version | rowversion | no | | custom |

Indexes: UQ `normalized_email`; UQ `normalized_user_name`; filtered IX `(activation_expires_at) WHERE account_status = 'PendingActivation'`.

#### `users.user_logins` (Identity login + extra columns)
| Column | Type | Null | Key / constraint | Origin |
|---|---|---|---|---|
| login_provider | nvarchar(128) | no | PK part 1; CHECK `Google, Apple` | Identity |
| provider_key | nvarchar(128) | no | PK part 2 | Identity (provider `sub`) |
| provider_display_name | nvarchar(max) | yes | | Identity, unused |
| user_id | uniqueidentifier | no | FK → users, RESTRICT; **UQ** | Identity + UQ (C4) |
| provider_email | nvarchar(254) | no | | custom |
| is_private_relay | bit | no | | custom |
| created_at | datetime2(3) | no | | custom |
| last_used_at | datetime2(3) | yes | | custom |

#### Identity tables kept as standard (snake_case names, Guid keys, RESTRICT)
`roles (id PK, name, normalized_name UQ filtered, concurrency_stamp)`, `user_roles (user_id, role_id) PK`, `role_claims (id int IDENTITY PK, role_id FK, claim_type, claim_value)`, `user_claims (id int IDENTITY PK, user_id FK, claim_type, claim_value)`, `user_tokens (user_id, login_provider, name) PK, value`.

### 7.3 Differences between the repo's current `InitialUsersIdentity` and this revision

The repo's unapplied migration (E3) must be aligned before it is regenerated:

| Item | Repo today | Revised design |
|---|---|---|
| Identity table and column names | `AspNet*`, PascalCase | snake_case (if D3 = rename) |
| Mobile number | On `AspNetUsers`, as text country code, unique **except children** (`MobileUniquenessKey`) | On `external_user_profiles`: `mobile_country_id` + `mobile_e164`, **unique for everyone** (C5) |
| Age group (`UserType` in the repo) | On `AspNetUsers` | On `external_user_profiles`, named `life_stage` |
| `UserKind` (External/Internal) | `user_kind` | `users.user_type` |
| `internal_users` table | Exists | Not in the design (Internal users have no profile) |
| `external_users` | Name; no `teen_from_date`/`adult_from_date`, `terms_version`, `terms_accepted_by_user_id`, `mobile_*`, `user_type`; has `receive_newsletter` | `external_user_profiles` as designed (no `user_kind`; age group in `life_stage`); newsletter flag and `notify_ilmi_special_needs` on `user_settings` |
| `user_settings` | `email_notifications_enabled` | `marketing_emails_opt_in`, `newsletter_opt_in`, `notify_ilmi_special_needs` |
| `rules` | No `user_type`, `age_from`, `age_to` | + `user_type`, `age_from`, `age_to`, `CK_rules_age_range` |
| `user_rule_assignments` PK | `(user_id, rule_id)` | `user_id` |
| `verification_lockouts` | Keyed by `purpose` | Keyed by `scope` (`OtpEmail` shared by all purposes, C2; `AddDependent`) |
| `otp_challenges.purpose` | `DependentVerification` | `DependentCreation` |
| `user_sessions.expires_at`, `last_used_at` | Nullable | NOT NULL, sliding (C3) |
| `quick_login_registrations` | `disabled_at` / `disabled_reason` | `revoked_at` / `revoked_reason` |
| `login_audit` | No `email_masked`, `client_type`, `ip_address` | As designed |
| Audit column names | `CreatedBy`, `UpdatedOn`, `created_by`, `assigned_by`, `changed_by` | `created_by_user_id`, `updated_at`, `assigned_by_user_id`, `changed_by_user_id` |
| One social login per account | UQ `(UserId, LoginProvider)` | UQ `(user_id)` |
| `qr_code` collation | `Latin1_General_BIN` | `Latin1_General_100_BIN2` |

### 7.4 Diagram: where each table comes from

```mermaid
flowchart LR
  classDef identity fill:#dbeafe,stroke:#1d4ed8,color:#1e3a8a
  classDef custom fill:#dcfce7,stroke:#15803d,color:#14532d
  classDef removed fill:#fee2e2,stroke:#b91c1c,color:#7f1d1d,stroke-dasharray: 4 3

  subgraph IDN["From ASP.NET Core Identity (schema users, Guid keys)"]
    U["users<br/>(AspNetUsers + business columns)"]:::identity
    UL["user_logins<br/>(AspNetUserLogins + extra columns)"]:::identity
    R["roles (AspNetRoles)<br/>empty in Phase 1"]:::identity
    UR["user_roles (AspNetUserRoles)"]:::identity
    RC["role_claims (AspNetRoleClaims)"]:::identity
    UC["user_claims (AspNetUserClaims)"]:::identity
    UT["user_tokens (AspNetUserTokens)"]:::identity
  end

  subgraph CUS["Custom (schema users)"]
    EP[external_user_profiles]:::custom
    AV[avatars]:::custom
    DT[disability_types]:::custom
    AN[user_accessibility_needs]:::custom
    ST[user_settings]:::custom
    RU[rules]:::custom
    RA[user_rule_assignments]:::custom
    RH[user_rule_history]:::custom
    OTP[otp_challenges]:::custom
    VL["verification_lockouts<br/>(no FK)"]:::custom
    SE[user_sessions]:::custom
    QL[quick_login_registrations]:::custom
    LA[login_audit]:::custom
  end

  subgraph GONE["Removed from the approved design"]
    X1["user_credentials<br/>(now users.password_hash, lockout columns)"]:::removed
    X2["external_logins<br/>(now user_logins)"]:::removed
  end

  U --- UL & UR & UC & UT
  R --- UR & RC
  U --- EP & ST & RA & RH & OTP & SE & QL & LA
  EP --- AN
  AV --- EP
  DT --- AN
  RU --- RA & RH
  X1 -.-> U
  X2 -.-> UL
```

```mermaid
erDiagram
  users ||--o| external_user_profiles : "has (External only)"
  users ||--o| user_settings : has
  users ||--o| user_logins : "social login (max 1)"
  users ||--o{ user_roles : "security roles"
  roles ||--o{ user_roles : grants
  roles ||--o{ role_claims : has
  users ||--o{ user_claims : has
  users ||--o{ user_tokens : has
  users ||--o| user_rule_assignments : "current Rule"
  rules ||--o{ user_rule_assignments : assigned
  users ||--o{ user_rule_history : "Rule changes"
  rules ||--o{ user_rule_history : "from / to"
  avatars |o--o{ external_user_profiles : chosen
  external_user_profiles ||--o{ user_accessibility_needs : declares
  disability_types ||--o{ user_accessibility_needs : type
  users |o--o{ otp_challenges : "for / initiated by"
  users ||--o{ user_sessions : has
  users ||--o{ quick_login_registrations : has
  users |o--o{ login_audit : logged

  users {
    uniqueidentifier id PK "IDENTITY: Id"
    nvarchar normalized_email UK "IDENTITY"
    nvarchar password_hash "IDENTITY, null = social-only"
    int access_failed_count "IDENTITY"
    datetimeoffset lockout_end "IDENTITY"
    nvarchar security_stamp "IDENTITY"
    varchar user_type "CUSTOM"
    varchar account_status "CUSTOM"
    rowversion row_version "CUSTOM"
  }
  user_logins {
    nvarchar login_provider PK "IDENTITY"
    nvarchar provider_key PK "IDENTITY"
    uniqueidentifier user_id FK "IDENTITY, UQ added"
    nvarchar provider_email "CUSTOM"
    bit is_private_relay "CUSTOM"
  }
  roles {
    uniqueidentifier id PK "IDENTITY, security roles only"
  }
  user_roles {
    uniqueidentifier user_id PK "IDENTITY"
    uniqueidentifier role_id PK "IDENTITY"
  }
  role_claims {
    int id PK "IDENTITY"
  }
  user_claims {
    int id PK "IDENTITY"
  }
  user_tokens {
    uniqueidentifier user_id PK "IDENTITY"
  }
  external_user_profiles {
    uniqueidentifier user_id PK "CUSTOM"
    varchar mobile_e164 UK "CUSTOM"
    char qr_code UK "CUSTOM"
  }
  user_settings {
    uniqueidentifier user_id PK "CUSTOM"
  }
  rules {
    smallint id PK "CUSTOM, business Rules"
  }
  user_rule_assignments {
    uniqueidentifier user_id PK "CUSTOM"
    smallint rule_id FK "CUSTOM"
  }
  user_rule_history {
    bigint id PK "CUSTOM"
  }
  avatars {
    smallint id PK "CUSTOM"
  }
  disability_types {
    smallint id PK "CUSTOM"
  }
  user_accessibility_needs {
    uniqueidentifier user_id PK "CUSTOM"
    smallint disability_type_id PK "CUSTOM"
  }
  otp_challenges {
    uniqueidentifier id PK "CUSTOM"
  }
  verification_lockouts {
    varchar scope PK "CUSTOM, no FK"
    varchar scope_key PK "CUSTOM"
  }
  user_sessions {
    uniqueidentifier id PK "CUSTOM"
  }
  quick_login_registrations {
    uniqueidentifier id PK "CUSTOM"
  }
  login_audit {
    bigint id PK "CUSTOM"
  }
```

In the ER diagram, the comment on each column says `IDENTITY` (comes from ASP.NET Core Identity) or `CUSTOM` (ours). `verification_lockouts` has no relationship on purpose.

---

## 8. Impact on the other 5 modules

With a **Guid** key (recommended), the user id type stays `uniqueidentifier`, so **no column in another module changes**.

| Module | References | Impact |
|---|---|---|
| **Platform** | `system_settings.updated_by_user_id` (logical) | None in the schema. Behaviour: `login.max_failures` / `login.lock_minutes` must feed Identity's lockout options (read at startup, or a custom check; D7). |
| **Notifications** | `notifications.user_id`, `notification_deliveries.user_id`, `push_device_tokens.user_id` (logical) | None in the schema. Recipient lookup goes through `IUserDirectory` as before; its implementation reads the Identity-based `users` table. Identity's own email/confirmation token emails are **not** used; OTP emails still go through the Notifications outbox. |
| **Family** | `family_links.guardian_user_id`, `dependent_user_id`, `unlinked_by_user_id`, `created_by_user_id`, `updated_by_user_id` (logical) | None in the schema. Behaviour: "create dependent" now calls `UserManager.CreateAsync`, which saves on its own; the combined flow (account + Rule change + family link) must run in one explicit transaction on the shared connection (risk 10). |
| **Cms** | `onboarding_completions.user_id` (logical) | None. |
| **Support** | `support_tickets.user_id` (logical) | None. |
| **All (architecture)** | | The Identity EF package stays in `UsersIdentity.Infrastructure` only; `ApplicationUser` never leaves it; other modules keep using `UsersIdentity.Contracts`. Architecture tests are unaffected. Integrity and reporting queries must use the final table name (`users.users`, or `users.AspNetUsers` if D3 keeps the Identity names). |

**If a string key were kept (as in `MyAppDb`)**, every user reference listed above (11 columns in 5 modules, plus every custom table in Users & Identity) would become `nvarchar(450)`: larger indexes, slower joins, and a break with the design's id convention. This is the strongest reason not to keep `MyAppDb` as it is.

---

## 9. Decisions to confirm before any implementation

| # | Decision | Recommendation |
|---|---|---|
| D1 | Option 1, 2 or 3 (this **reverses Q-F6 / F22** if 1 or 2) | **2, hybrid** |
| D2 | Physical database: leave or drop the empty `MyAppDb`; which database the module uses (`Ilmi`?) | Leave `MyAppDb` unused (drop later); create Identity tables in the module database through `UsersIdentityDbContext` |
| D3 | Identity table/column names: snake_case (`users.users`, `user_logins`...) or keep `AspNet*` PascalCase | snake_case |
| D4 | Remove `user_credentials` and `external_logins`; add the custom columns of section 3 to the Identity tables | Yes |
| D5 | One social login per account: UQ `user_logins(user_id)` (C4), not the repo's UQ `(user_id, provider)` | UQ `(user_id)` |
| D6 | Keep `email_verified_at` next to Identity's `email_confirmed` | Keep both |
| D7 | Password lockout: Identity's lockout with options loaded from `platform.system_settings` at startup (change = restart), or our own check on Identity's columns | Identity's lockout, loaded at startup |
| D8 | Delete behaviour on Identity FKs: RESTRICT instead of Identity's CASCADE | RESTRICT |
| D9 | Create the roles tables now (`IdentityDbContext`) or wait (`IdentityUserContext`, no roles) | Create now, empty |
| D10 | Delete and regenerate the repo's unapplied `InitialUsersIdentity` after aligning it to section 7.3 | Yes |
| D11 | Web front end: Razor Pages with Identity cookie sign-in, or the API's session/refresh tokens (`user_sessions`) for web as well | API sessions (`user_sessions`) for web and mobile; the repo today is API-only |
| D12 | Keep `row_version` on `users` next to Identity's `concurrency_stamp` | Keep (consistent with other tables) |
