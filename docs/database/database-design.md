# ilmi database design (revision 7: 43 tables, Users & Identity aligned with the approved table reference)

**Status: all six modules have their database layer implemented** (EF Core entities, configurations, `*DbContext`, one initial migration each; Users & Identity also has `AlignWithDbReferenceRev3`). 43 tables: Users & Identity 21 (Identity's `users` table is the main users table, with `external_user_profiles` and `internal_users`), Family 1, Notifications 4, Platform 2, Support 4, Cms 11.
Every migration was applied to a scratch SQL Server LocalDB database (43 tables, no foreign key crosses a schema). Nothing is applied to any shared database automatically.
Column-level definitions are in [db-table-reference.md](db-table-reference.md) (plain-language, every column) and in the ERDs: [erd.md](erd.md). This document holds everything those cannot show:
inventory, constraints, indexes, rules, ownership, change log and open decisions. If this file and `db-table-reference.md` disagree, this file wins; where this file documents the **code's real state** it says so.

Sources: ilmi Web & Application Phase 1 SRS v3.1, the earlier database designs (revisions 2-6) and the confirmed decisions made since.

## 1. Module to schema mapping

One SQL Server database. One schema per module. Each module owns its own DbContext, configurations and migrations.

| # | Module | Schema | Projects (`Ilmi.Modules.<Name>.*`) | Tables |
|---|---|---|---|---|
| 1 | Users & Identity | `users` | `UsersIdentity` | 21 |
| 2 | Family | `family` | `Family` | 1 |
| 3 | Notifications | `notifications` | `Notifications` | 4 |
| 4 | Platform | `platform` | `Platform` | 2 |
| 5 | Support | `support` | `Support` | 4 |
| 6 | Cms | `cms` | `Cms` | 11 |
| | | | **Total** | **43** |

Retired schemas: `identity` (merged into `users`) and `settings` (split: user preferences into `users`, application configuration into `platform`).

## 2. Table inventory

Status: **Required** = directly required by the SRS or a confirmed decision. **Conditional** = depends on an undefined SRS item. **Deferred** = structure kept, details postponed. **Tentative** = source system unknown.

| # | Table | Schema | Status | Purpose |
|---|---|---|---|---|
| 1 | users | users | Required | The main users table: ASP.NET Core Identity users (email, password hash, lockout) plus the shared account fields (`user_type`, names, status) |
| 2 | external_user_profiles | users | Required | Profile of External users (date of birth, life stage, mobile, QR code, avatar, terms); PK/FK to users |
| 3 | internal_users | users | Required | One-to-one extension of Internal (staff) accounts (mobile phone, avatar, date of birth); PK/FK to users |
| 4 | avatars | users | Required | 5 static avatars (lookup) |
| 5 | disability_types | users | Required | 4 special-needs values (lookup, DDL02) |
| 6 | user_accessibility_needs | users | Required | Declared special needs (multi-select), belongs to the External profile |
| 7 | user_settings | users | Required | Language and the two email opt-ins |
| 8 | rules | users | Required | The five business Rules (lookup, with user type and age range) |
| 9 | user_rule_assignments | users | Required | The one current Rule of each user |
| 10 | user_rule_history | users | Required (recommended) | Append-only audit of Rule changes |
| 11 | user_logins | users | Required (Identity) | Google and Apple logins (Identity's login table plus four columns) |
| 12 | otp_challenges | users | Required | Email OTP attempts |
| 13 | verification_lockouts | users | Required | Temporary locks (OTP per email, Parent Add Dependent) |
| 14 | user_sessions | users | Required | Revocable sliding sessions |
| 15 | quick_login_registrations | users | Required (mobile) | Device-bound public key for Quick Login |
| 16 | login_audit | users | Required | Login log |
| 17 | roles | users | Required (Identity) | Identity security roles (not business Rules); none defined yet |
| 18 | user_roles | users | Required (Identity) | Users in security roles |
| 19 | role_claims | users | Required (Identity) | Identity role claims |
| 20 | user_claims | users | Required (Identity) | Identity user claims |
| 21 | user_tokens | users | Required (Identity) | Identity user tokens (unused until needed) |
| 22 | family_links | family | Required | Guardian to dependent links with history |
| 23 | notification_templates | notifications | Required | The message types MSG001-MSG005 and their behaviour |
| 24 | notifications | notifications | Required | In-app notification centre |
| 25 | notification_deliveries | notifications | Required | Per-channel delivery and retry outbox (1:N from notifications) |
| 26 | push_device_tokens | notifications | **Conditional** | Needs a defined push provider (built) |
| 27 | system_settings | platform | Required | Runtime configuration |
| 28 | country_calling_codes | platform | Required | 63 countries (DDL03) |
| 29 | ticket_types | support | Required | 5 ticket types (lookup, DDL01) |
| 30 | ticket_statuses | support | Required | Ticket states (only `Submitted` now) |
| 31 | support_tickets | support | Required, details **Deferred (Q15)** | Contact Us tickets |
| 32 | ticket_attachments | support | Required | Up to 5 files per ticket |
| 33 | content_pages | cms | Required | Cached page JSON |
| 34 | exhibition_nodes | cms | Required, **provisional hierarchy** | Cached tree (Wing/Gallery/Cluster) |
| 35 | exhibition_node_translations | cms | Required | ar/en names |
| 36 | exhibitions | cms | Required, **provisional categories** | Cached exhibitions |
| 37 | exhibition_translations | cms | Required | ar/en texts |
| 38 | update_categories | cms | Required | Cached update categories |
| 39 | updates | cms | Required | Cached news and announcements |
| 40 | update_translations | cms | Required | ar/en texts |
| 41 | events | cms | **Tentative** (Q2) | Home-page events |
| 42 | event_translations | cms | **Tentative** (Q2) | ar/en event texts |
| 43 | onboarding_completions | cms | Required | Completion log (application data, not cache) |

**Seed data not yet present** (the source lists are not in the repository): the 63 countries (`country_calling_codes`), the 5 `ticket_types`, the `notification_templates` MSG001-MSG005, the avatars. Registration needs a country, so it cannot succeed against a real database until the countries are seeded.

## 3. Table specifications (constraints, indexes, rules)

Conventions: UTC `datetime2(3)` with `SYSUTCDATETIME()` defaults on `created_at` / `updated_at`; `uniqueidentifier` keys created by the application (sequential GUIDs); `bigint IDENTITY` for high-volume logs; `smallint` lookup keys; string enums
with CHECK constraints; `rowversion` for optimistic concurrency where concurrent edits are plausible; default delete behaviour RESTRICT. Names: tables and columns snake_case, `ux_` unique indexes, `ix_` indexes, `ck_` CHECKs.

### 3.1 Users & Identity (schema `users`): implemented on ASP.NET Core Identity

Identity's tables are renamed to snake_case (`AspNetUsers` -> `users`, `AspNetUserLogins` -> `user_logins`, `AspNetRoles` -> `roles`, `AspNetUserRoles` -> `user_roles`, `AspNetRoleClaims` -> `role_claims`, `AspNetUserClaims` -> `user_claims`, `AspNetUserTokens` -> `user_tokens`) and every one of their foreign keys is RESTRICT. Columns are in the ERD ([erd.md](erd.md)) and in [db-table-reference.md](db-table-reference.md).

**users** is the main users table. One row is shared by two code models: Identity's `ApplicationUser` (Infrastructure) owns Identity's columns, the Domain `User` (a plain class) owns the business columns (see section 7.1).
- From Identity: `id`, `user_name` (the email address), `normalized_user_name`, `email`, `normalized_email`, `email_confirmed`, `password_hash` (null for social-only users), `security_stamp`, `concurrency_stamp`, `phone_number` (not used), `phone_number_confirmed`, `two_factor_enabled`, `lockout_end`, `lockout_enabled`, `access_failed_count`.
- Added by the module: `password_changed_at`, `user_type` (External or Internal), `first_name`, `last_name`, `account_status`, `is_active`, `activation_expires_at`, `created_at`, `updated_at`, `created_by_user_id`, `updated_by_user_id`, `row_version`. There is **no mobile number, no age group and no `email_verified_at`** on this table.
- UQ `ux_users_normalized_email` and UQ `ux_users_normalized_user_name` (both NOT NULL, unfiltered; the user name is the email address). Filtered IX `ix_users_activation_expires_at` `WHERE account_status = 'PendingActivation'`.
- CHECKs: `ck_users_user_type`, `ck_users_account_status`, `ck_users_activation_expiry` (`PendingActivation => activation_expires_at NOT NULL`), `ck_users_first_name` / `ck_users_last_name` (Arabic or English letters and spaces only, `COLLATE Latin1_General_100_BIN2`, G13). `account_status` defaults to `'Active'`, `is_active` to 1. FKs (RESTRICT): `created_by_user_id`, `updated_by_user_id` -> users.
- `updated_at` is set automatically by the persistence interceptor whenever the user, its profile row, or Identity's side of the row (password, lockout, logins) is modified. `is_active` (access gate) is independent of `account_status` (lifecycle). `password_changed_at` is set when a password is created or replaced.

**external_user_profiles** (1 : 0..1 with users): PK/FK `user_id` (RESTRICT). That the account is External is checked by the application. Columns: `date_of_birth`, `gender`, `life_stage`, `mobile_country_id` (logical reference to Platform), `mobile_national_number`, `mobile_e164`, `qr_code` (`char(10)`, collation `Latin1_General_100_BIN2`), `avatar_id`, `terms_version`, `terms_accepted_at`, `terms_accepted_by_user_id`, `created_at`, `updated_at`, `row_version`.
UQ `ux_external_user_profiles_mobile_e164` (section 4.3), UQ `ux_external_user_profiles_qr_code`, IX `ix_external_user_profiles_avatar_id`, IX `ix_external_user_profiles_terms_accepted_by`. CHECKs: `ck_external_user_profiles_gender`, `_life_stage`, `_mobile_digits` (digits only), `_qr_code` (10 characters, 0-9 A-Z; case sensitivity comes from the column collation). FKs: `avatar_id` -> avatars, `terms_accepted_by_user_id` -> users (both RESTRICT).

**internal_users** (1 : 0..1 with users): PK/FK `user_id` (RESTRICT). That the account is Internal is checked by the application. Columns: `mobile_phone` (`varchar(16)`, E.164, nullable, **not unique**), `avatar_id`, `date_of_birth`, `updated_at`, `updated_by_user_id` (NULL = system). IX `ix_internal_users_avatar_id`, IX `ix_internal_users_updated_by_user_id`; FKs to avatars and users (RESTRICT). No created_* columns and no employee attributes: the requirements define none.

**user_logins** (Identity's login table): PK `(login_provider, provider_key)`; CHECK `ck_user_logins_provider` (`Google`, `Apple`); UQ `ux_user_logins_user_id` (one social identity per account); extra columns `provider_email`, `is_private_relay`, `created_at`, `last_used_at`. The other Identity tables (`roles`, `user_roles`, `role_claims`, `user_claims`, `user_tokens`) are unchanged apart from names; `roles` keeps Identity's filtered UQ `RoleNameIndex`. Roles are security roles and are **not** the business Rules; none are defined or seeded.

**rules**: PK `id`; UQ `ux_rules_code` (`Child`, `Teen`, `Adult`, `Parent`, `RegistrationOfficer`); seeded. Columns `user_type` (External for all except RegistrationOfficer), `age_from`, `age_to`; CHECK `ck_rules_user_type` and **`CK_rules_age_range`** (both bounds present and ordered, or both NULL). Seed ranges: Child 6-12, Teen 13-16, Adult 17-120 (120 = no upper limit), Parent and RegistrationOfficer none. `name_ar` is nullable and seeded null (Q25). No `is_age_based` / `is_staff` columns and no permissions columns.

**user_rule_assignments**: **PK `user_id`**: one current Rule per user (if several Rules are allowed later, Q17, the PK becomes `(user_id, rule_id)` in one migration). FKs (RESTRICT): `user_id`, `assigned_by_user_id` -> users, `rule_id` -> rules. IX `ix_user_rule_assignments_rule_id`, IX `ix_user_rule_assignments_assigned_by`.

**user_rule_history**: append-only (the interceptor rejects updates and deletes). PK `id` bigint identity. FKs: `user_id`, `changed_by_user_id` -> users; `from_rule_id`, `to_rule_id` -> rules. `related_family_link_id` is a logical reference to Family. IX `ix_user_rule_history_user_changed` `(user_id, changed_at DESC)`.

**avatars**: lookup, UQ `ux_avatars_code`, no seed. **disability_types**: lookup (SRS DDL02), UQ `ux_disability_types_code`, seeded with the four documented values (codes `UnableToWalk`, `UnableToWalkLongDistances`, `VisualImpairmentBlindness`, `HearingLossDeafness`).

**user_accessibility_needs**: junction, composite PK `(user_id, disability_type_id)`. FK `user_id` -> **external_user_profiles** (CASCADE), FK to disability_types (RESTRICT); IX `ix_user_accessibility_needs_disability_type_id`. Frontend accessibility modes are not stored.

**user_settings**: PK/FK `user_id` -> users (RESTRICT). Columns `language`, `marketing_emails_opt_in`, `newsletter_opt_in` (both default 0), `created_at`, `updated_at`, `row_version`. CHECK `ck_user_settings_language`. There is no `notify_ilmi_special_needs` and no accessibility mode column.

**otp_challenges**: no `channel` column (email is the only channel). Purposes: Registration, Login, PasswordReset, DependentCreation, EmailChange (CHECK `ck_otp_challenges_purpose`). `target_email nvarchar(254)`. IX `ix_otp_challenges_target_purpose_created` `(target_email, purpose, created_at DESC)`, IX `ix_otp_challenges_expires_at`, IX `ix_otp_challenges_user_id`, IX `ix_otp_challenges_initiated_by_user_id`. `code_hash binary(32)` (HMAC-SHA-256 with a server key); `pending_payload` is **`varbinary(max)` AES-GCM ciphertext**, wiped when consumed. FKs `user_id`, `initiated_by_user_id` -> users.

**verification_lockouts**: PK `(scope, scope_key)`; `scope` is `OtpEmail` or `AddDependent` (CHECK `ck_verification_lockouts_scope`); `scope_key varchar(64)` is the hex SHA-256 of the normalised email (all OTP purposes share one counter) or of the Parent's user id; `updated_at` NOT NULL (also defaulted by the database); IX `ix_verification_lockouts_locked_until`; no FK by design.
**user_sessions**: UQ `ux_user_sessions_token_hash` (SHA-256 of the opaque token); `last_used_at` and `expires_at` NOT NULL; the session **slides**: `expires_at = last_used_at + timeout` (`session.web_timeout_seconds` / `session.mobile_timeout_seconds`, default one year), refreshed at most once an hour on use; `revoked_reason` in (`UserLogout`, `PasswordChanged`, `SystemRevoked`); filtered IX `ix_user_sessions_user_active` `WHERE revoked_at IS NULL`, IX `ix_user_sessions_expires_at`.
**login_audit**: append-only; `outcome` in (`Success`, `InvalidCredentials`, `InvalidOtp`, `Locked`, `Inactive`, `SocialEmailExists`); `email_masked`, `client_type` (NOT NULL), `ip_address` (stays empty until Q16); IX `ix_login_audit_user_occurred`, IX `ix_login_audit_occurred_at`.

**quick_login_registrations**: device-bound public key only (`public_key varbinary(512)`, `key_algorithm`, `key_fingerprint` UQ `ux_quick_login_key_fingerprint`, one-time challenge, `is_enabled`, `enabled_at`, `last_used_at`, `revoked_at`, `revoked_reason` in `UserDisabled`, `PasswordChanged`, `ReplacedByOtherUser`, `SystemRevoked`). Filtered UQ `ux_quick_login_device_enabled` `(device_id) WHERE is_enabled = 1`; CHECK `ck_quick_login_state` (`is_enabled = 1 XOR revoked_at set`); IX `ix_quick_login_user_id`. No PIN, passcode hash or biometric data.

#### 3.1.1 Differences between the code and the reference (code is the documented state)

| Topic | `db-table-reference.md` | Code (and this document) |
|---|---|---|
| FK-support indexes | lists `avatar_id`, `updated_by_user_id`, `user_id` indexes | additionally `ix_external_user_profiles_terms_accepted_by`, `ix_user_rule_assignments_assigned_by`, `ix_otp_challenges_initiated_by_user_id` |
| Defaults | `created_at` / `updated_at` default on most tables | the default `SYSUTCDATETIME()` is applied to **every** `created_at` / `updated_at` column, including `verification_lockouts.updated_at` (and `user_logins.created_at`) |
| `qr_code` CHECK | uppercase letters and digits | `LEN = 10 AND NOT LIKE '%[^0-9A-Z]%'`; exact-case comparison from the column collation `Latin1_General_100_BIN2` |
| Names | "PK", "UQ" | unique indexes are named `ux_...`, CHECKs `ck_...` (age range keeps `CK_rules_age_range`), Identity keeps its own default names for `PK_*` and `IX_*` indexes it creates |
| `roles.normalized_name` | filtered UQ | filtered UQ `RoleNameIndex` (Identity name) |
| Identity FKs | RESTRICT | RESTRICT (applied to `user_roles`, `role_claims`, `user_claims`, `user_logins`, `user_tokens`) |
| `internal_users.updated_at` | default `SYSUTCDATETIME()` | same, set by the interceptor on every update |
| `external_user_profiles` / `user_settings` audit | `created_at`, `updated_at` only | same; the entity classes ignore the `*_by` properties because the tables have no such columns |
| `users.created_by_user_id` / `updated_by_user_id` | set from the signed-in user | set by the interceptor from `ICurrentUser` |

### 3.2 Family (schema `family`)

**family_links**: PK `id`. **Filtered UQ `(guardian_user_id, dependent_user_id) WHERE status = 'Active'`**. CHECK `guardian_user_id <> dependent_user_id`. CHECK status, link_method, unlink_reason, and `(status = 'Active') = (unlinked_at IS NULL)`.
IX `(guardian_user_id, status)`, IX `(dependent_user_id, status)`. `row_version`. No limit on guardians or dependents anywhere.
All user columns are logical references, with no physical FK and no navigation property to a Users & Identity entity.

### 3.3 Notifications (schema `notifications`)

**notification_templates**: PK `code` (`MSG001`...); `category` (Account, Security, Marketing, Newsletter) decides whether opt-outs apply; `shows_in_app`.
**notifications**: PK bigint identity; FK `template_code` -> notification_templates. `parameters_json` CHECK `ISJSON`; soft delete with `deleted_at`. Filtered IX `(user_id, created_at DESC) WHERE deleted_at IS NULL`; filtered IX `(user_id) WHERE is_read = 0 AND deleted_at IS NULL`. Must never contain secrets.
**notification_deliveries**: FK `notification_id` → notifications, **SET NULL, one notification to many deliveries**; FK `template_code`. `recipient_masked` (the real address is only in the encrypted payload). IX `(status, next_attempt_at)`, IX `(notification_id)`, IX `(user_id, created_at DESC)`.
`payload_encrypted` is `varbinary(max)` ciphertext cleared after sending. **push_device_tokens** (Conditional): UQ `(user_id, device_id)`, IX `(token)`.

### 3.4 Platform (schema `platform`)

**system_settings**: PK `setting_key` (`key` is a reserved word in SQL Server); `updated_by_user_id` is a logical reference. Seeded keys (migration `InitialPlatform`):

| Key | Seed | Source |
|---|---|---|
| otp.expiry_seconds | 180 | SRS |
| otp.max_resends | 3 | SRS |
| otp.lock_minutes | 10 | confirmed |
| login.max_failures / login.lock_minutes | 5 / 10 | SRS |
| session.web_timeout_seconds / session.mobile_timeout_seconds | 31536000 / 31536000 (one year) | confirmed default |
| add_dependent.lock_minutes | 10 | confirmed |
| account.pending_activation_minutes | 10 | confirmed (key name to be confirmed) |
| add_dependent.max_failed_attempts | **no seed (Open, Q21)** | |

Not yet seeded (decision pending where the values live): `jobs.cms_sync_interval_hours`, `jobs.age_check_interval_hours` (24 / 24), `support.attachment_max_count` / `support.attachment_max_mb` (5 / 3).
`otp.max_attempts` (5) is currently read from application configuration only.

**country_calling_codes**: UQ `name_en`; `calling_code` is not unique (+1 is shared); filtered UQ on `is_default`. Other tables store the **country id** (`mobile_country_id`, logical reference), never a foreign key; the full international number is stored as `mobile_e164`. `Platform.Contracts.ICountryDirectory` lets other modules look a country up.

### 3.5 Support (schema `support`)

**ticket_types**: lookup (SRS DDL01). **ticket_statuses**: PK `code`, seeded with `Submitted`.
**support_tickets**: UQ `ticket_number` (default `NEXT VALUE FOR support.ticket_number_seq`, `START 10000 MIN 10000 MAX 99999 NO CYCLE`, CHECK 10000-99999), FK `ticket_type_id`, FK `status_code` (default `Submitted`), IX `(user_id, submitted_at DESC)`, IX `(email)`. `user_id` is a nullable logical reference (guests); `mobile_country_id` is a logical reference to Platform. Name CHECKs as on `users` (G13).
**ticket_attachments**: FK `ticket_id` (CASCADE), UQ `(ticket_id, attachment_no)` with CHECK 1-5, UQ `(ticket_id, sha256)`, CHECK `size_bytes <= 3 MB`, CHECK `file_extension IN (jpg, jpeg, png, pdf, pptx, doc, docx)`. Files live in object storage.
Title, numbering format and guest-data retention are **Deferred - Requires Future Business Discussion** (Q15).

### 3.6 Cms (schema `cms`)

The external CMS remains the source of truth and the database holds a local cache. Every cache root table carries `source_hash`, `is_published`, `source_updated_at`, `fetched_at`; all except `content_pages` also `source_id` (UQ; `events`: UQ `(source_system, source_id)`). Cache rows are un-published (`is_published = 0`), not deleted, when they disappear from the CMS.
Translation tables use composite PKs `(parent_id, locale)` with CASCADE; `locale` CHECK `ar`, `en`. `content_pages` PK `(page_key, locale)`, `payload` CHECK `ISJSON`. IX `updates(is_published, published_at DESC)`; filtered IX `exhibitions(trending_order) WHERE is_trending = 1`.
`events` / `event_translations` are tentative (Q2). `onboarding_completions` is application data, not cache. Hierarchy (Wing/Gallery/Cluster) and categories remain **provisional**.

**Synchronisation:** a Worker job pulls the content every 24 hours (configurable) under a single-runner lock. Items are matched by `source_id`; unchanged items (same `source_hash`) are skipped;
after a fully successful fetch items missing from the source are un-published; failures keep serving the last good cache. Read queries use only local tables. Where the job's run state is stored
is outside Ilmi's database (Section 8); the CMS API contract and watermark are Open (Q26).

## 4. Relationships and cardinality

### 4.1 Physical foreign keys (same module only)

| From → To | Cardinality | On delete |
|---|---|---|
| external_user_profiles.user_id -> users.id | **1 : 0..1** | RESTRICT |
| external_user_profiles.avatar_id -> avatars.id; internal_users.avatar_id -> avatars.id | N : 0..1 | RESTRICT |
| external_user_profiles.terms_accepted_by_user_id -> users.id | N : 1 | RESTRICT |
| internal_users.user_id -> users.id | **1 : 0..1** | RESTRICT |
| internal_users.updated_by_user_id -> users.id | N : 0..1 | RESTRICT |
| user_logins / user_roles / user_claims / user_tokens .user_id -> users.id | 1 : N (user_logins: 1 : 0..1 through the unique index) | RESTRICT |
| user_roles.role_id, role_claims.role_id -> roles.id | 1 : N | RESTRICT |
| user_accessibility_needs.user_id -> external_user_profiles.user_id | 1 : N | CASCADE |
| user_accessibility_needs.disability_type_id → disability_types.id | N : 1 | RESTRICT |
| user_settings.user_id -> users.id | 1 : 0..1 | RESTRICT |
| user_rule_assignments.user_id -> users.id; .assigned_by_user_id -> users.id; .rule_id -> rules.id | **1 : 0..1** (one current Rule) | RESTRICT |
| user_rule_history.user_id, changed_by_user_id → users.id; from/to rule → rules.id | 1 : N | RESTRICT |
| otp_challenges.user_id, initiated_by_user_id; user_sessions.user_id; quick_login_registrations.user_id; login_audit.user_id → users.id | 0..1 : N | RESTRICT |
| users.created_by_user_id / updated_by_user_id -> users.id | N : 0..1 | RESTRICT |
| notifications.template_code, notification_deliveries.template_code → notification_templates.code | N : 1 | RESTRICT (no action) |
| notification_deliveries.notification_id → notifications.id | **1 : N** | SET NULL |
| support_tickets.ticket_type_id → ticket_types.id; status_code → ticket_statuses.code | N : 1 | RESTRICT |
| ticket_attachments.ticket_id → support_tickets.id | 1 : 0..5 | CASCADE |
| exhibition_nodes.parent_id → exhibition_nodes.id; exhibitions.node_id → exhibition_nodes.id | 1 : N | RESTRICT |
| every `*_translations` table → its parent | 1 : N, one row per language | CASCADE |
| updates.category_id → update_categories.id | N : 1 | RESTRICT |

### 4.2 Logical cross-module references (no database constraint)

| Column | Owner of the target | Validated through | Notes |
|---|---|---|---|
| family_links.guardian_user_id, dependent_user_id, unlinked_by_user_id, created_by/updated_by_user_id | Users & Identity | UsersIdentity.Contracts (user directory) | validated on write |
| notifications.user_id; notification_deliveries.user_id; push_device_tokens.user_id | Users & Identity | UsersIdentity.Contracts | validated on write |
| support_tickets.user_id (nullable) | Users & Identity | UsersIdentity.Contracts | null for guests |
| onboarding_completions.user_id (nullable) | Users & Identity | informational | null for guests |
| system_settings.updated_by_user_id (nullable) | Users & Identity | informational | null for the seed |
| external_user_profiles.mobile_country_id; support_tickets.mobile_country_id | Platform | Platform.Contracts (`ICountryDirectory`) | validated on write |
| user_rule_history.related_family_link_id (nullable) | Family | informational | |

Rules for logical references: plain column with an index where useful; never a navigation property; never a read of another module's tables or DbContext;
users are never hard-deleted (deletion is part of deferred Q16), so a reference cannot dangle; an integrity-check job reports orphans and never deletes.
Writes that span modules (for example link a dependent and change the guardian's Rule) run in one transaction on the shared database connection.

### 4.3 Mobile-number uniqueness (revised in revision 7)

**Rule:** a mobile number belongs to one External account. `external_user_profiles.mobile_e164` (the full international number built from the country's calling code and the national number) has a plain **unique index `ux_external_user_profiles_mobile_e164`**.
It covers every External user, **children included** (C5), and comparing the full number avoids the `+1` ambiguity between countries.
Internal users keep an optional `mobile_phone` on `internal_users` that is **not** covered by any unique index.

This replaces revision 6's computed-column index `ux_users_mobile` (unique across Internal and External users, Children excepted). As a consequence the Child -> Teen mobile conflict (Q20) can no longer occur, and the decision "D9 (approved)" is superseded.
The application also checks the number before saving (`registration.mobile_taken`); the index is what makes it safe under concurrency. The national number length is validated against the country's `min_length` / `max_length`.

## 5. UserType, LifeStage, Rule, and Identity roles

| Concept | Values | Applies to | Stored in | Driven by |
|---|---|---|---|---|
| **UserType** | External, Internal | every user | `users.user_type`; `rules.user_type` | how the account was created |
| **LifeStage** | Child (6-12), Teen (13-16), Adult (17+) | External only | `external_user_profiles.life_stage` | age (completed years), ranges in `rules.age_from` / `age_to` |
| **Rule** | Child, Teen, Adult, Parent, RegistrationOfficer | see Q30 | `user_rule_assignments` -> `rules` | registration, family events, age transitions |
| **Identity role** | (none defined) | security | `roles` / `user_roles` | internal authorization model, not designed |

Until the 2026-11-28 amendment these were called UserKind (`user_kind`) and UserType (`user_type`, the age group).

- Rules business logic is unchanged: Adult -> Parent when an Adult successfully links a dependent; Parent -> Adult when the last active dependent is unlinked (driven by the Family module through `IUserRuleService`);
  Child -> Teen on the 13th birthday and Teen -> Adult on the 17th (age job not implemented). A Parent keeps `life_stage = Adult`.
- **RegistrationOfficer** stays a Rule only (`rules.user_type = Internal`): its permissions and assignment workflow are undefined and it is not a security role. Identity roles and permissions are separate and not designed.
- Both user types use the same Identity authentication infrastructure (password hash, lockout, logins); `user_type` lets authentication and authorization policies differ per type.

### 5.1 `is_active` and `account_status` (non-conflicting definitions, needs approval)

| | `account_status` | `is_active` |
|---|---|---|
| Meaning | Business **lifecycle** of the account | Administrative **access gate** (record-level switch) |
| Values | Active, PendingActivation, Deactivated | 1 = enabled, 0 = disabled |
| Changed by | Lifecycle events only: dependent added (PendingActivation), activation (Active), deactivation (Deactivated) | Administrative or system action only (and any future deletion design, Q16) |
| Never changed by | `is_active` | account_status events |

Access rule: a user may sign in only when **`is_active = 1` AND `account_status = 'Active'`**. Because the two columns never change for the same reason and neither is derived from the other,
they cannot contradict each other. `account_status` is not removed. What actually sets `is_active = 0`, and who may, is not defined in the requirements (Q32).

### 5.2 `updated_at`

The Domain property `UpdatedOn` is mapped to the `updated_at` column (`datetime2(3)`, UTC, NOT NULL, equal to creation time until the first modification). An EF Core `SaveChangesInterceptor` in the Users & Identity Infrastructure
sets it for every entry in state **Modified**, and touches the owning `users` row when its profile or Identity row changes. No database trigger. Bulk `ExecuteUpdate` bypasses the interceptor and must set the value explicitly.
The other modules' interceptors set `created_at` / `updated_at` the same way but leave `*_by_user_id` empty until a current-user port exists there.

## 6. Integrity checks (scheduled, report only)

Orphaned logical references; `external_user_profiles` rows whose account is not External and `internal_users` rows whose account is not Internal (the database does not enforce this); External users without exactly one Rule assignment or without a profile; the Rule/LifeStage and Parent consistency checks above.

## 7. DbContext ownership and configuration structure

Each module has exactly one DbContext in its own Infrastructure project. A DbContext never contains another module's entities and is never injected into another module.
Migrations live with their module and use a history table in the module's schema (`<schema>.__EFMigrationsHistory`).

| Module | DbContext | Schema | Entities (DbSets) | Migrations |
|---|---|---|---|---|
| Users & Identity | `UsersIdentityDbContext` | users | 21 tables (22 entity types: the Identity user and the Domain user share `users`) | `InitialUsersIdentity`, `AlignWithDbReferenceRev3` |
| Family | `FamilyDbContext` | family | 1 | `InitialFamily` |
| Notifications | `NotificationsDbContext` | notifications | 4 | `InitialNotifications` |
| Platform | `PlatformDbContext` | platform | 2 | `InitialPlatform` |
| Support | `SupportDbContext` | support | 4 | `InitialSupport` |
| Cms | `CmsDbContext` | cms | 11 | `InitialCms` |

`AlignWithDbReferenceRev3` moves the mobile number to the External profile, renames and reshapes the Users tables as described in this document, and **refuses to run (throws) while any account exists**: existing accounts cannot be converted automatically
(a calling code such as `+1` does not identify a country). Export or clear the users data first.

Structure of the Users & Identity Infrastructure project:

```text
Ilmi.Modules.UsersIdentity.Infrastructure/
  Persistence/
    UsersIdentityDbContext
    Configurations/
      Users/      User, ExternalUser (external_user_profiles), InternalUser, Avatar, DisabilityType, UserAccessibilityNeed, UserSettings, Rule, UserRuleAssignment, UserRuleHistory
      Identity/   ApplicationUserLogin, OtpChallenge, VerificationLockout, UserSession, QuickLoginRegistration, LoginAudit
    Interceptors/   audit timestamps (UpdatedOn) and append-only guard
    Migrations/     history table users.__EFMigrationsHistory
    Repositories/
Ilmi.Modules.<Family|Notifications|Platform|Support|Cms>.Infrastructure/
  Persistence/  <Module>DbContext, Configurations/, Migrations/ (Repositories/ empty so far)
```

Domain entities for Users & Identity live in `Domain/Entities/Users` and `Domain/Entities/Identity` (one module, two cohesive areas). The Application and Presentation layers mirror this with `Users` and `Identity` sub-folders.

### 7.1 ASP.NET Core Identity stays out of the Domain

The Domain `User` is a plain class (no `IdentityUser`, no Identity package). Everything Identity-specific is in Infrastructure:

| Piece | Where | Role |
|---|---|---|
| `User` | Domain | Business account: names, type, status, email (as the login identifier), Rules. Knows nothing about Identity |
| `ApplicationUser : IdentityUser<Guid>` | Infrastructure (`Persistence/Identity`) | The Identity user: user name, normalized email, password hash, security stamp, lockout. `ApplicationUser.From(user)` is the one place that maps a Domain user to an Identity user |
| `ApplicationRole`, `ApplicationUserLogin` | Infrastructure | Identity security role (not a business Rule); the login row with its four extra columns |
| `UsersIdentityDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid, ..., ApplicationUserLogin, ...>` | Infrastructure | Both user entities map `users` (EF Core table splitting on the shared primary key); `email` and `normalized_email` are the two columns both map and always carry the same value |
| `IUserAccountManager` | Application (port) | Create account, password check/change, lockout, external logins. Use cases depend only on this port |
| `UserAccountManager` | Infrastructure | Implements the port with `UserManager<ApplicationUser>` and the DbContext. The only place that uses `UserManager` |

Architecture tests (`IdentityIsolationTests`) fail the build if the Domain, Application, Contracts or Presentation reference an Identity package or mention Identity types, or if a use case uses `UserManager` directly.

## 8. Removed, moved, merged and modified

| Kind | Item | Detail |
|---|---|---|
| **Merged** | module Users + Identity -> **Users & Identity** | projects `Ilmi.Modules.UsersIdentity.*`, schema `users`; the `identity` schema is retired |
| **Renamed** | module Settings -> **Platform** | projects `Ilmi.Modules.Platform.*`, schema `platform` |
| **Moved** | `country_calling_codes`, `system_settings` | Settings -> Platform |
| **Moved** | `user_settings` | Settings -> Users & Identity |
| **Replaced** | my own `users` table -> Identity's users table | the main users table, `users.users` (formerly `AspNetUsers`) |
| **Renamed** (rev. 7) | Identity tables to snake_case | `AspNetUsers` -> `users`, `AspNetUserLogins` -> `user_logins`, `AspNetRoles` -> `roles`, `AspNetUserRoles` -> `user_roles`, `AspNetRoleClaims` -> `role_claims`, `AspNetUserClaims` -> `user_claims`, `AspNetUserTokens` -> `user_tokens` |
| **Renamed** (rev. 7) | `user_kind` -> `users.user_type`; age-group `user_type` -> `external_user_profiles.life_stage` | the composite FK `(user_id, user_kind)` and the UQ `(Id, UserKind)` are removed; the application checks the type |
| **Renamed** (rev. 7) | `external_users` -> `external_user_profiles` | adds `life_stage`, `mobile_country_id`, `mobile_national_number`, `mobile_e164`, `terms_version`, `terms_accepted_by_user_id`, `created_at`, `updated_at` |
| **Moved** (rev. 7) | mobile number | account table -> `external_user_profiles` (country id, national number, E.164) and `internal_users.mobile_phone`; the computed key and `ux_users_mobile` are gone (section 4.3) |
| **Removed** (rev. 7) | `email_verified_at` (users); `teen_from_date`, `adult_from_date` (external profile); `notify_ilmi_special_needs` (profile and settings); `is_age_based` (rules); `rules.is_staff` | the obsolete attributes of the earlier drafts; in the revision-6 code `notify_ilmi_special_needs`, `is_age_based` and `is_staff` existed and were dropped, the others never did |
| **Replaced** (rev. 7) | `external_users.receive_newsletter`, `user_settings.email_notifications_enabled` -> `user_settings.marketing_emails_opt_in`, `newsletter_opt_in` | consents live in settings |
| **Added** | `internal_users` | one-to-one extension of Internal accounts: `mobile_phone`, `avatar_id`, `date_of_birth`, `updated_at`, `updated_by_user_id`; PK/FK `user_id` |
| **Added** (rev. 7) | `users.password_changed_at`; `rules.user_type`, `age_from`, `age_to` with `CK_rules_age_range` | |
| **Changed** (rev. 7) | `user_rule_assignments` PK `(user_id, rule_id)` -> `user_id` | one current Rule per user (Q17 stays open) |
| **Changed** (rev. 7) | `user_accessibility_needs.user_id` FK -> `external_user_profiles` (was users) | needs belong to the External profile |
| **Changed** (rev. 7) | `verification_lockouts` PK `(purpose, scope_key)` -> `(scope, scope_key)`; `otp_challenges.channel` removed; `DependentVerification` -> `DependentCreation`; `quick_login_registrations.disabled_*` -> `revoked_*`; sessions slide (`last_used_at`, `expires_at` NOT NULL); `login_audit` gains `email_masked`, `client_type`, `ip_address`; `user_logins` gains `provider_email`, `is_private_relay`, `created_at`, `last_used_at` | |
| **Added** (rev. 7) | `notification_templates`, `ticket_statuses`, `cms.events`, `cms.event_translations` | 39 -> 43 tables |
| **Changed** (rev. 7) | `support_tickets` and `country_calling_codes` store a country id (`mobile_country_id`) instead of a calling-code text; `support_tickets.status` -> `status_code` FK | |
| **Added** | `roles`, `user_roles`, `role_claims`, `user_claims`, `user_tokens` | Identity's standard tables; unused until needed |
| **Replaced** | `user_credentials` -> `users.password_hash`, `lockout_end`, `access_failed_count`, `password_changed_at` | Identity hashes passwords and tracks lockout; social-only users have a null hash |
| **Replaced** | `external_logins` -> `user_logins` | Google / Apple; PK (login_provider, provider_key) plus UQ (user_id) |
| **Modified** | `rules.name_ar`, `avatars.name_ar` | nullable (Arabic names not provided) |
| **Removed** | `accessibility_modes`, `user_settings.accessibility_mode_id` | modes are managed by the Frontend only |
| **Removed** | `job_executions` | managed by a separate external job database |

External job database: Ilmi has no entity, DbSet, configuration, migration or repository for it (open, Q33).

## 9. Confirmed rules carried over unchanged

Email-only login and OTP · Google/Apple sign-in · social-only users have no password · mobile number unique per External account (children included) · age classification by whole years ·
Adult ↔ Parent transitions · Registration Officer is a Rule with undefined permissions · 10-minute Pending Activation (`activation_expires_at`; nothing is invented after expiry) ·
10-minute Parent Add Dependent lockout (attempt count Open) · sessions slide for one year of use (web and mobile defaults) · the Device PIN is never stored or received (Quick Login uses a device-bound public key with
a server challenge) · the generated password is emailed (hashed in the database, encrypted payload cleared after sending, never in an in-app notification) · CMS content cached locally ·
Q15 and Q16 deferred.

Quick Login in one paragraph: the device creates a key pair in secure hardware whose private key needs OS user verification (the Device PIN). The backend stores only the public key, its
fingerprint and a one-time challenge. Sign-in = the device signs the challenge after the OS asks for the PIN; the backend verifies the signature. A new enable creates a new row; revocation sets
`is_enabled = 0` with a reason. Failed PIN attempts and lockout are handled by the operating system, so the database has no PIN counters.

## 10. Assumptions, decisions and open questions

### Assumptions made during implementation (please confirm or correct)

| # | Assumption |
|---|---|
| A1 | Age is the number of completed whole years from the date of birth and the current UTC date. |
| A2 | The SRS's "CRM" (GSR019) means the external CMS. |
| A3 | A dependent has a `users` row in `PendingActivation` from the moment a Parent adds them (Family drives this; not implemented yet). |
| A4 | `UpdatedOn` is the `updated_at` column; it is NOT NULL on every table that has it. |
| A5 | `first_name`, `last_name` and email are shared account fields on `users`; date of birth, gender, mobile, QR code and terms are in the profile tables. Identity's `phone_number` is not used. |
| A6 | Opaque session tokens (hashed in `user_sessions`) are used instead of JWTs. Identity is registered without cookies or its sign-in UI (`AddIdentityCore`): the module issues its own sessions after the email OTP. |
| A7 | Login `outcome` values beyond Success (InvalidCredentials, InvalidOtp, Locked, Inactive, SocialEmailExists) are an addition: the requirements define only the successful-login log; the final list is fixed in code review. |
| A8 | Quick Login challenges live for 60 seconds (configurable); the requirements do not specify it. |
| A9 | `disability_types.code` values are derived from the English names (PascalCase); the Rules have no Arabic names yet. |
| A10 | The pending-activation setting key is `account.pending_activation_minutes`; the Arabic label of ticket status `Submitted` is "تم الإرسال"; the terms version string is `1.0`. |

### Decisions that need your approval

| # | Decision |
|---|---|
| D7 (revised again) | Rules held in `user_rule_assignments` with **PK `user_id`** (one current Rule), plus append-only `user_rule_history`. The revision-6 variant (PK `(user_id, rule_id)`) is superseded. |
| D8 | Quick Login = device-bound ES256 public key plus one-time server challenge (implemented). The brief's `Method` column is not stored (the OS owns the PIN/biometric choice) and `KeyMetadata` is the algorithm, fingerprint and platform columns. |
| D9 (superseded) | Mobile uniqueness is now a plain unique index on `mobile_e164` across all External accounts, children included; Internal phones are not unique (section 4.3). |
| D10 | `is_active` (access gate) and `account_status` (lifecycle) as defined in Section 5.1. |
| D12 (revised) | `external_user_profiles` and `internal_users` are keyed by `user_id` only; the user type is checked by the application, not by a composite foreign key. `internal_users` holds only `mobile_phone`, `avatar_id`, `date_of_birth` and the update audit. |
| D14 | `users.password_hash` is NULL for social-only users (Identity's model); they cannot create or use a password. |
| D15 | Deactivate / activate / administrative-access operations exist in the Application layer but are **not exposed over HTTP** until the internal authorization model is defined. |

### Open questions

| # | Question | Status |
|---|---|---|
| Q17 | Can a user hold several Rules? (The primary key of `user_rule_assignments` changes in one migration if yes.) | Open |
| Q18 | Registration Officer: permissions, assignment workflow, whether it can coexist with Adult/Parent | Open |
| Q19 | What happens when Pending Activation expires (row fate, email reuse)? | Open |
| Q20 | Mobile-number conflict when a Child becomes a Teen | **Moot**: numbers are unique for all External accounts from the start (section 4.3) |
| Q21 | Failed attempts and counting window before the Parent Add Dependent lockout (the 10-minute duration is confirmed) | Open |
| Q22 | Does a still-pending dependent count as "successfully added" for Adult -> Parent? | Open |
| Q23 | Confirm "years only" means completed whole years | Open |
| Q24 | Mobile session lifetime (default one year); whether Quick Login skips email OTP; optional key attestation | Open |
| Q25 | Arabic avatar names and Arabic Rule names | Open |
| Q26 | CMS API contract, exact hierarchy and categories, age filtering, media caching | Open |
| Q27 | May an account hold both a password and a social login? (Linking Google/Apple to an existing email account is refused until decided.) | Open |
| Q29 | How is a duplicate dependent detected (ERR024)? | Open |
| Q30 | Do Internal users have a business Rule at all? | Open |
| Q31 | Internal user attributes and authentication/authorisation policy differences | Open |
| Q32 | What sets `is_active = 0` and who may do it? Who may deactivate an account? | Open |
| Q33 | How the Worker talks to the external job database | Open |
| Q34 | Mobile uniqueness across Internal and External users | **Superseded**: unique across External accounts only (section 4.3) |
| Q15 | Support ticket numbering, statuses, title, guest data | **Deferred - Requires Future Business Discussion** |
| Q16 | Privacy, retention, deletion, minors' data, logging, consent history | **Deferred - Requires Future Business Discussion** |

Not implemented, awaiting the integrations: email delivery (Notifications module), Google/Apple token verification, reading limits from Platform `system_settings` (the Users module reads them from configuration), seed data listed under section 2.

## 11. Validation performed

- No removed entity (`accessibility_modes`, `user_accessibility_modes`, `job_executions`, `identity`/`settings` schemas, `users.rule_id`) appears in this design or in the ERDs.
- All dependency rules are enforced by `tests/Ilmi.ArchitectureTests` (reads every project file): Contracts reference nothing; Domain → SharedKernel; Application → own Domain/Contracts + other modules' Contracts;
  Infrastructure → own Application; Presentation → own Application/Contracts; modules reach each other only through Contracts; hosts are referenced by nobody. A test also asserts the retired
  `Users`, `Identity` and `Settings` projects no longer exist.
- Physical foreign keys exist only inside one module; every cross-module column is listed in Section 4.2. A scratch-database check found 43 tables and no foreign key across schemas.
- The Users & Identity tests (`tests/Ilmi.Modules.UsersIdentity.Tests`) run against a real SQL Server and assert the exact column set of the Users tables, the removed attributes, the foreign keys, the unique indexes and the CHECK constraints described above.
