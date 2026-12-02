# ilmi database designs: summary and comparison

Inputs (read only, not modified):

| Short name | File | Revision |
|---|---|---|
| **DD** | [docs/database/database-design.md](../database/database-design.md) (+ its column-level ERDs in [docs/database/erd.md](../database/erd.md)) | Revision 3, "six modules" |
| **P1** | [docs/database/ilmi-phase1-analysis-and-db-plan.md](../database/ilmi-phase1-analysis-and-db-plan.md) | Revision 4, 24/11/2026 |

Supporting context also read: [docs/architecture.md](../architecture.md), [docs/srs-open-questions.md](../srs-open-questions.md).

---

## 1. Summary of each design

### 1.1 DD: database-design.md (modular, 34 tables, 6 schemas)

- **Organisation:** one SQL Server database, **one schema per module**, one DbContext and one migration history per module:
  `users` (Users & Identity, 16 tables), `family` (1), `notifications` (3), `platform` (2), `support` (3), `cms` (9).
- **Entities:**
  - **Users & Identity:** `users` (shared by External and Internal users), `external_user_profiles`, `avatars`, `disability_types`, `user_accessibility_needs`, `user_settings`,
    `rules`, `user_rule_assignments`, `user_rule_history`, `user_credentials`, `external_logins`, `otp_challenges`, `verification_lockouts`, `user_sessions`, `quick_login_registrations`, `login_audit`.
  - **Other modules:** `family_links`; `notifications`, `notification_deliveries`, `push_device_tokens`; `system_settings`, `country_calling_codes`;
    `ticket_types`, `support_tickets`, `ticket_attachments`; a CMS cache (pages, exhibition tree and exhibitions with translations, updates with categories and translations, onboarding completions).
- **Relationships:** physical FKs only **inside** a module. Every cross-module reference (for example `family_links.guardian_user_id`) is a **logical** `uniqueidentifier` with an index,
  validated through the owning module's Contracts. An integrity job reports orphans.
- **Key ideas:**
  - Three separate concepts: UserKind (External/Internal), UserType (Child/Teen/Adult, from age) and Rule (Child/Teen/Adult/Parent/RegistrationOfficer). Parent is a stored **Rule**, with a history table.
  - Password and social login live in separate tables, so a social-only user has no credentials row.
  - Quick Login uses a device-bound public key.
  - `account_status` (lifecycle) and `is_active` (access gate) are separate columns.

### 1.2 P1: ilmi-phase1-analysis-and-db-plan.md (requirements-driven, ~24 tables, flat)

- **Organisation:** requirements analysis (SRS conflicts C1-C9, gaps G1-G15, all with decisions) plus a database plan grouped by **functional area**
  (lookups, users, family, auth, notifications, support, events). **No schemas, no modules**, all FKs physical, including across areas.
- **Entities:**
  - **Lookups and settings:** `country_codes`, `disability_types`, `ticket_types`, `ticket_statuses`, `accessibility_settings`, `avatars`, `notification_templates`, `system_settings`.
  - **Users:** a single wide `users` table (about 33 columns: identity, password hash, mobile, QR, preferences, terms), plus `user_accessibility_settings`, `user_disabilities`, `user_social_identities`.
  - **Authentication:** `family_links`, `otp_verifications`, `otp_lockouts`, `devices`, `sessions`, `login_audit`.
  - **Notifications and support:** `notifications`, `notification_deliveries`, `support_tickets`, `ticket_attachments`.
  - **Events (tentative):** `events`, `event_sync_runs`.
- **Relationships:** everything hangs off `users` through physical FKs, including `support_tickets.country_code_id → country_codes`.
- **Key ideas:**
  - **Parent is derived** from active family links and is not stored.
  - `auth_provider` and `password_hash` sit on `users`, with a CHECK that keeps social accounts password-free.
  - Mobile numbers are **globally unique** through `mobile_e164` (decision C5).
  - Persisted computed `teen_from_date` and `adult_from_date` columns handle 29 February births.
  - Terms version and the accepting user are recorded.
  - Notification templates carry a category, so account and security emails cannot be switched off.
  - Explicit CHECK constraints validate names.
  - No CMS tables.

---

## 2. Side-by-side comparison

| Criterion | DD (database-design) | P1 (phase1 plan) | Better |
|---|---|---|---|
| **Normalization** | High. Shared `users` split from `external_user_profiles`; credentials, social logins and settings in their own 1:0..1 tables; translations in child tables. | Lower. `users` holds about 33 columns mixing identity, auth (`password_hash`, `failed_login_count`, `locked_until`), contact, preferences and terms. `devices` mixes push, Quick Login and onboarding. Bilingual text as `_en`/`_ar` columns. | **DD** |
| **Naming consistency** | snake_case tables and columns; PascalCase enum values (`External`, `PendingActivation`). Small inconsistencies: `calling_code` vs `mobile_country_code`; audit columns `created_by`/`updated_by`. | snake_case with lowercase enum values (`child`, `qr_scan`); `*_user_id` suffix for user FKs (`created_by_user_id`), which is clearer. Lookup keys mix `id SMALLINT`, `code VARCHAR` and `id UNIQUEIDENTIFIER` (avatars). | DD for enums (they match C# enum names with EF `HasConversion<string>()`); **P1 for `*_user_id`** |
| **Relationships and FKs** | Physical FKs only inside a module. Cross-module references are logical and listed explicitly. Deliberate delete rules (RESTRICT by default, CASCADE on owned children, SET NULL on deliveries). | All FKs physical, including across what would be modules (`notifications.user_id`, `support_tickets.country_code_id`). `NO ACTION` everywhere. Simpler to reason about, but it ties every area to `users`. | **DD** for a modular build |
| **Scalability** | Bigint identity for high-volume logs, sequential GUIDs, filtered indexes for active rows, an outbox-style delivery table with `next_attempt_at`, a CMS cache read model. | Sequential GUIDs, bigint logs, computed age columns with indexes for the daily job. Notifications have a GUID key, and deliveries have no retry columns. | **DD**, plus P1's computed age columns |
| **Module separation** | Explicit: six modules, six schemas, six DbContexts, enforced by architecture tests. | None: one flat model. | **DD** |
| **Coupling between modules** | Low. Logical references only; cross-module writes go through Contracts on one shared connection. | High. Every area depends physically on `users` and on the shared lookups. | **DD** |
| **Users and roles / ASP.NET Core Identity** | Custom tables, no `AspNetUsers`. Covers both user kinds (External and Internal). Rule kept separate from future security roles. Registration Officer is a Rule. | Custom tables, no `AspNetUsers`. External users only, no Internal users, no Rules (Parent derived). | **DD**. Neither uses ASP.NET Core Identity (see 3.4). |
| **EF Core migrations** | Very good fit: one DbContext per schema, `<schema>.__EFMigrationsHistory`, string enums via value converters, an interceptor for `updated_at`, no triggers. The composite FK `(user_id, user_kind)` needs an alternate key, which is supported. | Possible but awkward: one big context or a later split; `DEFAULT NEWSEQUENTIALID()` duplicates EF's client-side GUID generation; self-referencing `terms_accepted_by_user_id` needs the id supplied up front. Computed columns map cleanly with `HasComputedColumnSql(stored: true)`. | **DD** |
| **Requirements coverage** | Strong on architecture; misses some confirmed P1 decisions: terms version, global mobile uniqueness, mandatory vs opt-out email categories, in-app delete. | Strong on business rules: C1-C9 and G1-G15, name validation, 29 February rule, ticket numbering 10000-99999, events sync. | **P1** |

### 2.1 Strengths and weaknesses

**DD strengths**
- Modular, schema-per-module layout with DbContext ownership. It matches the code skeleton that already exists in `src/Modules`.
- A clean split between UserKind, UserType and Rule. It supports Internal users and Registration Officer.
- Security choices:
  - Social-only users have no credentials row.
  - OTP codes are HMAC hashes, and pending form data is encrypted (`varbinary`).
  - Quick Login uses a public key, so no PIN or secret is stored.
  - Refresh tokens are stored hashed as `binary(32)`.
- An outbox-style `notification_deliveries` with retries. Deliveries are allowed without an in-app notification (OTP emails).
- A CMS cache with translation tables and source hashes.

**DD weaknesses**
- Mobile uniqueness lets children share numbers (D9). This **contradicts P1's confirmed decision C5** (unique across all accounts).
- Missing:
  - terms **version** and accepting user (G15);
  - marketing versus newsletter opt-ins (G14); it has one `email_notifications_enabled` flag plus `receive_newsletter` in another table;
  - notification template categories;
  - in-app notification **delete** (`deleted_at`);
  - ticket status lookup;
  - the events table for the Home page (G8).
- Support ticket number range and statuses are left Deferred, although P1 resolved the range (five digits, G11).
- `user_sessions.expires_at` nullable ("until logout") versus the confirmed configurable timeout (C3).
- `user_rule_assignments` has both PK `(user_id, rule_id)` and UQ `(user_id)`, which is redundant today.
- Age transitions use `(user_type, date_of_birth)` and must compute the 29 February rule in the application.

**P1 strengths**
- Every SRS conflict and gap is analysed and decided (C1-C9, G1-G15).
- Persisted computed `teen_from_date` and `adult_from_date` give correct 29 February handling and an indexable daily job.
- `mobile_e164` with a global unique index; terms version and the accepting user recorded.
- Name-validation CHECK; `notification_templates` with `is_mandatory`; ticket number sequence 10000-99999 `NO CYCLE`; `ticket_statuses` lookup.
- Idempotent event sync by `(source_system, external_id)` and `raw_payload`.

**P1 weaknesses**
- No modules or schemas, and physical cross-area FKs. It cannot be built module by module without breaking the FKs.
- A wide `users` table mixing auth state and profile. `auth_provider` and `password_hash` on `users` do not fit Internal users or a future password plus social mix.
- `devices` overloads three concerns: push token, Quick Login user and onboarding.
- Quick Login stores only "enabled at", with no key material, so the server cannot verify the device. DD's public key plus challenge is sounder.
- OTP `payload` stored as plain JSON text: it holds personal data before the account exists.
- Parent is derived, so there is no Rule concept, no Registration Officer and no Rule history.
- Plaintext `ip_address` and `user_agent` are mandatory in `login_audit`, which is a privacy question (DD's Q16).
- Bilingual `_en`/`_ar` columns do not scale to more locales and differ from the translation-table pattern.

### 2.2 Conflicts between the two designs

| # | Topic | DD | P1 | Resolution in final design |
|---|---|---|---|---|
| X1 | Mobile uniqueness | Filtered UQ for Teen/Adult only; children may share (D9) | Unique across **all** accounts (C5, confirmed) | **P1**: global UQ on `mobile_e164`. Needs confirmation (Q-F1) because DD records D9 as a decision |
| X2 | Parent | Stored Rule + history | Derived from active family links | **DD** (Rule), the documented skeleton decision; P1's derivation becomes an integrity check |
| X3 | Password / social | `user_credentials` + `external_logins` tables | `auth_provider` + `password_hash` on `users` | **DD** tables, with P1's rule "one social identity per account" as UQ `(user_id)` |
| X4 | Lock counters | On `user_credentials` | On `users` | **DD** (password-only state) |
| X5 | OTP lock scope | `(purpose, scope_key)` | Per email, across all purposes (C2) | DD's generic table, with `scope` = `OtpEmail` shared by all OTP purposes (meets C2) |
| X6 | Accessibility settings | Removed: frontend only | Persisted `accessibility_settings` + `user_accessibility_settings` | **DD** (not stored). Needs confirmation (Q-F2) |
| X7 | Devices | Split: `quick_login_registrations`, `push_device_tokens`, `onboarding_completions` | One `devices` table | **DD** split, which keeps module ownership |
| X8 | Session expiry | NULL = until logout | NOT NULL, configurable, default one year (C3) | **P1**: NOT NULL sliding expiry from `system_settings` |
| X9 | Email preferences | `user_settings.email_notifications_enabled` + `receive_newsletter` on profile | `marketing_emails_opt_in`, `newsletter_opt_in` + template category | **P1** semantics, stored in `user_settings` |
| X10 | Content / events | CMS cache tables, no events | No CMS tables; `events` + `event_sync_runs` | Both: CMS cache (DD) **plus** `events` in Cms (P1). No sync-run table, because job state is external (DD) |
| X11 | Country code reference | Plain calling-code text | FK `country_code_id` | Logical `mobile_country_id` by Id (no cross-module FK), **plus** `mobile_e164` |
| X12 | Enum value casing | PascalCase | lowercase | PascalCase (matches C# enums) |
| X13 | Ticket number / status | Deferred | 10000-99999 sequence; `ticket_statuses` lookup | **P1** |
| X14 | Account status | `account_status` (Active/PendingActivation/Deactivated) + `is_active` | `status` (active/deactivated) | **DD** |
| X15 | Dependent creation | `users` row in PendingActivation when the Parent adds them (A3) | Account created only after OTP verified | Both hold: the row is created **after** the Parent enters the OTP, then stays PendingActivation until first activation (Q-F5) |

### 2.3 Duplicates and naming differences for the same concept

| Concept | DD name | P1 name | Final name |
|---|---|---|---|
| Country list (DDL03) | `country_calling_codes` | `country_codes` | `country_calling_codes` |
| Declared special needs | `user_accessibility_needs` | `user_disabilities` | `user_accessibility_needs` |
| Social identity | `external_logins` | `user_social_identities` | `external_logins` |
| OTP | `otp_challenges` | `otp_verifications` | `otp_challenges` |
| OTP lock | `verification_lockouts` | `otp_lockouts` | `verification_lockouts` |
| Session | `user_sessions` | `sessions` | `user_sessions` |
| User age band | `user_type` | `account_type` | `life_stage` (renamed from `user_type` on 2026-11-28; `user_type` now means External/Internal) |

### 2.4 Tables present in one design only

| Only in DD | Only in P1 |
|---|---|
| `external_user_profiles`, `user_settings`, `rules`, `user_rule_assignments`, `user_rule_history`, `user_credentials`, `quick_login_registrations`, `push_device_tokens`, all 9 CMS tables | `accessibility_settings`, `user_accessibility_settings`, `ticket_statuses`, `notification_templates`, `devices`, `events`, `event_sync_runs` |

**Missing from both:** internal security roles and permissions (out of scope, not designed); an account-deletion design (G1/Q16, deferred); a terms-version history (not needed, because users do not re-accept).
