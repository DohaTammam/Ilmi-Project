# ilmi database ERDs (one diagram per area)

Design **and implementation**: every table below exists as an EF Core configuration and migration in its module (revision 7, 43 tables). Target: one SQL Server database, one schema per module.
Column-level detail with explanations is in [db-table-reference.md](db-table-reference.md); constraints, indexes and decisions are in [database-design.md](database-design.md).

## How to read these diagrams

| Notation | Meaning |
|---|---|
| `PK` | Primary key |
| `FK` | Foreign key (a **physical** constraint in the database, same module only) |
| `UK` | Single-column unique constraint. Composite, filtered and CHECK constraints are written in the column comment and listed in [database-design.md](database-design.md) |
| comment `null` | Column is nullable. No comment on nullability means NOT NULL |
| comment `logical -> ...` | **Logical cross-module reference**: a plain column with no database foreign key. Existence is validated through the owning module's Contracts |
| **Solid line** | Physical foreign key between tables of the **same** module |
| **Dotted line** | Logical cross-module reference (no constraint). The other module's table is drawn as a stub named `<Module>_<table>` showing only its key |
| `\|\|--o{` etc. | Crow's foot cardinality: `\|\|` exactly one, `o\|` zero or one, `}o` zero or many, `}\|` one or many |

Types are SQL Server types (`uniqueidentifier`, `datetime2(3)` in UTC, `rowversion`). Audit columns (`created_at`, `updated_at`, `created_by_user_id`, `updated_by_user_id`) are written out where the table has them.

Diagram index: [1 Users core](#1-users--identity--accounts-and-profiles), [2 Rules](#2-users--identity--rules), [3 Authentication](#3-users--identity--authentication),
[4 Family](#4-family), [5 Notifications](#5-notifications), [6 Platform](#6-platform), [7 Support](#7-support), [8 CMS exhibitions](#8-cms--exhibitions), [9 CMS pages, updates, events, onboarding](#9-cms--pages-updates-events-onboarding).

---

## 1. Users & Identity: accounts and profiles

Schema `users`. **`users` is ASP.NET Core Identity's users table** (`AspNetUsers`, renamed to snake_case): email, password hash, lockout, security stamp and phone fields come from Identity; the module adds the shared account fields. Person data lives in two profile tables, each keyed by a foreign key to `users`: `external_user_profiles` (visitors, parents, teens, children) and `internal_users` (staff). Email is the login identifier and stays on `users`.
**The mobile number is on the profiles** (External: `mobile_country_id` + `mobile_national_number` + `mobile_e164`, unique across all accounts; Internal: optional `mobile_phone` in E.164). That a profile belongs to an account of the right `user_type` is checked by the application, not by a composite key.
In code, the Identity user lives in Infrastructure and the Domain `User` is a plain class; both map the same `users` row.

```mermaid
erDiagram
  users ||--o| external_user_profiles : "physical FK user_id, 1 : 0..1"
  users ||--o| internal_users : "physical FK user_id, 1 : 0..1"
  users ||--o| user_settings : "physical FK, 1 : 0..1"
  avatars |o--o{ external_user_profiles : "physical FK"
  avatars |o--o{ internal_users : "physical FK"
  external_user_profiles ||--o{ user_accessibility_needs : "physical FK, cascade"
  disability_types ||--o{ user_accessibility_needs : "physical FK"

  users {
    uniqueidentifier id PK "Identity key"
    nvarchar(256) user_name "the email address"
    nvarchar(256) normalized_user_name UK "ux_users_normalized_user_name"
    nvarchar(256) email "login identifier; as entered"
    nvarchar(256) normalized_email UK "ux_users_normalized_email"
    bit email_confirmed
    nvarchar(max) password_hash "null; Identity hash; null for social-only users"
    datetime2(3) password_changed_at "null"
    nvarchar(max) security_stamp "null"
    nvarchar(max) concurrency_stamp "null"
    nvarchar(max) phone_number "null; not used: mobile is in the profile tables"
    bit phone_number_confirmed
    bit two_factor_enabled
    datetimeoffset lockout_end "null"
    bit lockout_enabled
    int access_failed_count
    varchar(8) user_type "External|Internal"
    nvarchar(250) first_name "CHECK Arabic or English letters and spaces"
    nvarchar(250) last_name "CHECK Arabic or English letters and spaces"
    varchar(17) account_status "Active|PendingActivation|Deactivated; default Active"
    bit is_active "administrative access gate; default 1"
    datetime2(3) activation_expires_at "null; required while PendingActivation"
    datetime2(3) created_at
    datetime2(3) updated_at "set automatically by the EF interceptor"
    uniqueidentifier created_by_user_id "null; FK users.id"
    uniqueidentifier updated_by_user_id "null; FK users.id"
    rowversion row_version
  }
  external_user_profiles {
    uniqueidentifier user_id PK "FK users.id"
    date date_of_birth
    varchar(6) gender "null; Male|Female"
    varchar(5) life_stage "Child|Teen|Adult"
    smallint mobile_country_id "logical -> platform.country_calling_codes.id"
    varchar(15) mobile_national_number "digits only"
    varchar(16) mobile_e164 UK "unique across all accounts, children included"
    char(10) qr_code UK "0-9 A-Z; collation Latin1_General_100_BIN2"
    smallint avatar_id FK "null"
    varchar(20) terms_version
    datetime2(3) terms_accepted_at
    uniqueidentifier terms_accepted_by_user_id FK "FK users.id; the user or the Parent"
    datetime2(3) created_at
    datetime2(3) updated_at
    rowversion row_version
  }
  internal_users {
    uniqueidentifier user_id PK "FK users.id"
    varchar(16) mobile_phone "null; E.164"
    smallint avatar_id FK "null"
    date date_of_birth "null"
    datetime2(3) updated_at
    uniqueidentifier updated_by_user_id FK "null; null = system"
  }
  avatars {
    smallint id PK
    varchar(40) code UK
    nvarchar(100) name_en
    nvarchar(100) name_ar "null; Arabic names not provided"
    nvarchar(250) image_key
    smallint sort_order
    bit is_active
  }
  disability_types {
    smallint id PK
    varchar(40) code UK
    nvarchar(100) name_en
    nvarchar(100) name_ar
    smallint sort_order
    bit is_active
  }
  user_accessibility_needs {
    uniqueidentifier user_id PK "FK external_user_profiles.user_id, cascade"
    smallint disability_type_id PK "FK disability_types.id, restrict"
    datetime2(3) created_at
  }
  user_settings {
    uniqueidentifier user_id PK "FK users.id"
    char(2) language "ar|en"
    bit marketing_emails_opt_in "default 0"
    bit newsletter_opt_in "default 0"
    datetime2(3) created_at
    datetime2(3) updated_at
    rowversion row_version
  }
```

---

## 2. Users & Identity: Rules

`LifeStage` (age group) and `Rule` (business category) are separate. A Parent keeps `life_stage = Adult`. `user_rule_assignments` holds the **one current Rule** of each user (PK `user_id`; if several Rules are allowed later, Q17, the key becomes `(user_id, rule_id)` in one migration);
`user_rule_history` is the append-only record of every change. Rules are **not** Identity roles: Identity roles (`roles`) are security roles and are separate.

```mermaid
erDiagram
  users ||--o| user_rule_assignments : "physical FK; one current Rule per user"
  rules ||--o{ user_rule_assignments : "physical FK"
  users ||--o{ user_rule_history : "physical FK"
  rules |o--o{ user_rule_history : "physical FK from_rule_id"
  rules ||--o{ user_rule_history : "physical FK to_rule_id"
  user_rule_history }o..o| Family_family_links : "logical -> family.family_links.id"

  users {
    uniqueidentifier id PK
    varchar(8) user_type
  }
  rules {
    smallint id PK
    varchar(30) code UK "Child|Teen|Adult|Parent|RegistrationOfficer"
    nvarchar(100) name_en
    nvarchar(100) name_ar "null; Arabic names not provided"
    varchar(8) user_type "External|Internal: whom the Rule is for"
    tinyint age_from "null; CK_rules_age_range; null for Parent and RegistrationOfficer"
    tinyint age_to "null; Adult uses 120 for no upper limit"
    smallint sort_order
    bit is_active
  }
  user_rule_assignments {
    uniqueidentifier user_id PK "FK users.id"
    smallint rule_id FK "FK rules.id"
    datetime2(3) assigned_at
    uniqueidentifier assigned_by_user_id FK "null; FK users.id; null = system"
  }
  user_rule_history {
    bigint id PK "identity"
    uniqueidentifier user_id FK
    smallint from_rule_id FK "null for first assignment"
    smallint to_rule_id FK
    varchar(30) reason "Registered|DependentAdded|LastDependentUnlinked|AgeTransition|OfficerAssigned|OfficerRemoved"
    uniqueidentifier related_family_link_id "null; logical -> family.family_links.id"
    datetime2(3) changed_at
    uniqueidentifier changed_by_user_id FK "null; FK users.id; null = system"
  }
  Family_family_links {
    uniqueidentifier id PK "owned by Family"
  }
```

---

## 3. Users & Identity: ASP.NET Core Identity tables and authentication

Identity's standard tables (renamed to snake_case, RESTRICT deletes): roles, claims, **external logins (Google and Apple, `user_logins`)** and tokens. Roles, claims and tokens stay
empty or unused until needed (no roles are defined by the requirements). **Social-only users have a null `password_hash`.** Password, lockout (`lockout_end`, `access_failed_count`)
and external logins are handled by Identity; the module adds email OTP, sessions, Quick Login and the login audit.

```mermaid
erDiagram
  users ||--o| user_logins : "physical FK; Google|Apple; one per account"
  users ||--o{ user_roles : "physical FK"
  roles ||--o{ user_roles : "physical FK"
  users ||--o{ user_claims : "physical FK"
  roles ||--o{ role_claims : "physical FK"
  users ||--o{ user_tokens : "physical FK"

  users {
    uniqueidentifier id PK
    varchar(8) user_type
  }
  roles {
    uniqueidentifier id PK
    nvarchar(256) name "null; security role, not a business Rule"
    nvarchar(256) normalized_name UK "null; filtered unique (RoleNameIndex)"
    nvarchar(max) concurrency_stamp "null"
  }
  user_roles {
    uniqueidentifier user_id PK "FK users.id"
    uniqueidentifier role_id PK "FK roles.id"
  }
  user_claims {
    int id PK "identity"
    uniqueidentifier user_id FK
    nvarchar(max) claim_type "null"
    nvarchar(max) claim_value "null"
  }
  role_claims {
    int id PK "identity"
    uniqueidentifier role_id FK
    nvarchar(max) claim_type "null"
    nvarchar(max) claim_value "null"
  }
  user_logins {
    nvarchar(128) login_provider PK "CHECK Google|Apple"
    nvarchar(128) provider_key PK "the provider subject"
    nvarchar(max) provider_display_name "null"
    uniqueidentifier user_id FK "UQ ux_user_logins_user_id: one social identity per account"
    nvarchar(254) provider_email "the email the provider returned"
    bit is_private_relay "Apple hidden relay address"
    datetime2(3) created_at
    datetime2(3) last_used_at "null"
  }
  user_tokens {
    uniqueidentifier user_id PK "FK users.id"
    nvarchar(128) login_provider PK
    nvarchar(128) name PK
    nvarchar(max) value "null"
  }
```

```mermaid
erDiagram
  users |o--o{ otp_challenges : "physical FK user_id"
  users |o--o{ otp_challenges : "physical FK initiated_by_user_id"
  users ||--o{ user_sessions : "physical FK"
  users ||--o{ quick_login_registrations : "physical FK"
  users |o--o{ login_audit : "physical FK"

  users {
    uniqueidentifier id PK
    varchar(8) user_type
    varchar(17) account_status
    bit is_active
  }
  otp_challenges {
    uniqueidentifier id PK
    varchar(25) purpose "Registration|Login|PasswordReset|DependentCreation|EmailChange"
    nvarchar(254) target_email "OTP is sent by email only"
    uniqueidentifier user_id FK "null"
    uniqueidentifier initiated_by_user_id FK "null; the Parent"
    binary(32) code_hash "HMAC-SHA-256"
    datetime2(3) expires_at
    tinyint attempt_count "default 0"
    tinyint resend_count "default 0"
    datetime2(3) consumed_at "null"
    varbinary(max) pending_payload "null; encrypted bytes, cleared on use"
    datetime2(3) created_at
  }
  verification_lockouts {
    varchar(20) scope PK "OtpEmail|AddDependent"
    varchar(64) scope_key PK "hex SHA-256 of the normalised email, or of the Parent user id"
    tinyint failed_count
    datetime2(3) last_failed_at "null"
    datetime2(3) locked_until "null"
    datetime2(3) updated_at
  }
  user_sessions {
    uniqueidentifier id PK
    uniqueidentifier user_id FK
    varchar(6) client_type "Web|Mobile"
    varchar(100) device_id "null"
    binary(32) refresh_token_hash UK
    datetime2(3) issued_at
    datetime2(3) last_used_at "basis of the sliding expiry"
    datetime2(3) expires_at "last_used_at + session timeout (default one year); slides"
    datetime2(3) revoked_at "null"
    varchar(30) revoked_reason "null; UserLogout|PasswordChanged|SystemRevoked"
  }
  quick_login_registrations {
    uniqueidentifier id PK
    uniqueidentifier user_id FK
    varchar(100) device_id "filtered UQ WHERE is_enabled = 1"
    varchar(7) platform "iOS|Android"
    varbinary(512) public_key "SubjectPublicKeyInfo; never a PIN"
    varchar(10) key_algorithm "ES256"
    binary(32) key_fingerprint UK "SHA-256 of public_key"
    binary(32) challenge_nonce "null; one-time"
    datetime2(3) challenge_expires_at "null"
    bit is_enabled
    datetime2(3) enabled_at
    datetime2(3) last_used_at "null"
    datetime2(3) revoked_at "null"
    varchar(25) revoked_reason "null; UserDisabled|PasswordChanged|ReplacedByOtherUser|SystemRevoked"
  }
  login_audit {
    bigint id PK "identity"
    uniqueidentifier user_id FK "null"
    varchar(12) login_method "PasswordOtp|Google|Apple|QuickLogin"
    varchar(30) outcome "Success|InvalidCredentials|InvalidOtp|Locked|Inactive|SocialEmailExists"
    nvarchar(254) email_masked "null; s***@gmail.com"
    varchar(6) client_type "Web|Mobile"
    varchar(100) device_id "null"
    varchar(45) ip_address "null; stays empty until the logging policy (Q16)"
    datetime2(3) occurred_at
  }
```

`verification_lockouts` has no foreign key on purpose: its key is a hash of an email address (registration, when no user exists yet) or of a Parent's user id. All OTP purposes share one `OtpEmail` counter per email.

---

## 4. Family

Schema `family`. All user columns are **logical** references to `users.users.id`.

```mermaid
erDiagram
  UsersIdentity_users ||..o{ family_links : "logical: guardian_user_id"
  UsersIdentity_users ||..o{ family_links : "logical: dependent_user_id"
  UsersIdentity_users |o..o{ family_links : "logical: unlinked_by_user_id"

  UsersIdentity_users {
    uniqueidentifier id PK "owned by Users and Identity"
  }
  family_links {
    uniqueidentifier id PK
    uniqueidentifier guardian_user_id "logical -> users.users.id; CHECK <> dependent"
    uniqueidentifier dependent_user_id "logical -> users.users.id; filtered UQ(guardian,dependent) WHERE status = Active"
    varchar(8) status "Active|Unlinked"
    varchar(10) link_method "Created|QrScan|ManualCode"
    datetime2(3) linked_at
    datetime2(3) unlinked_at "null"
    uniqueidentifier unlinked_by_user_id "null; logical -> users.users.id"
    varchar(20) unlink_reason "null; GuardianUnlinked|SelfUnlinked"
    datetime2(3) created_at
    datetime2(3) updated_at
    uniqueidentifier created_by_user_id "null; logical"
    uniqueidentifier updated_by_user_id "null; logical"
    rowversion row_version
  }
```

No maximum number of guardians or dependents: there is no counter or cap anywhere.

---

## 5. Notifications

Schema `notifications`. **One notification has many deliveries (1:N).** A delivery may have no notification (OTP and password emails). `notification_templates` holds the behaviour of each message type (MSG001-MSG005).

```mermaid
erDiagram
  notification_templates ||--o{ notifications : "physical FK template_code"
  notification_templates ||--o{ notification_deliveries : "physical FK template_code"
  notifications |o--o{ notification_deliveries : "physical FK, 1 : N (SET NULL)"
  UsersIdentity_users ||..o{ notifications : "logical: user_id"
  UsersIdentity_users |o..o{ notification_deliveries : "logical: user_id"
  UsersIdentity_users ||..o{ push_device_tokens : "logical: user_id"

  UsersIdentity_users {
    uniqueidentifier id PK "owned by Users and Identity"
  }
  notification_templates {
    varchar(20) code PK "MSG001 ..."
    varchar(12) category "Account|Security|Marketing|Newsletter"
    bit shows_in_app
    nvarchar(250) description "null"
    bit is_active
    datetime2(3) created_at
    datetime2(3) updated_at
  }
  notifications {
    bigint id PK "identity"
    uniqueidentifier user_id "logical -> users.users.id"
    varchar(20) template_code FK
    nvarchar(max) parameters_json "null; never secrets; CHECK ISJSON"
    bit is_read "default 0"
    datetime2(3) read_at "null"
    datetime2(3) deleted_at "null; soft delete"
    datetime2(3) created_at
  }
  notification_deliveries {
    bigint id PK "identity"
    bigint notification_id FK "null; SET NULL"
    uniqueidentifier user_id "null; logical -> users.users.id"
    varchar(20) template_code FK
    varchar(5) channel "Email|Sms|Push"
    nvarchar(254) recipient_masked
    varbinary(max) payload_encrypted "null; ciphertext, cleared after send"
    varchar(8) status "Pending|Sent|Failed"
    tinyint attempt_count "default 0"
    datetime2(3) next_attempt_at "null"
    datetime2(3) sent_at "null"
    nvarchar(500) last_error "null"
    varchar(100) provider_message_id "null"
    datetime2(3) created_at
  }
  push_device_tokens {
    uniqueidentifier id PK "conditional table"
    uniqueidentifier user_id "logical -> users.users.id; UQ(user_id,device_id)"
    varchar(100) device_id
    varchar(7) platform "iOS|Android"
    nvarchar(500) token
    bit is_active
    datetime2(3) created_at
    datetime2(3) last_seen_at "null"
  }
```

---

## 6. Platform

Schema `platform`. Two independent reference tables with no relationships. Accessibility modes (frontend only) and `job_executions` (external job database) are intentionally absent.

```mermaid
erDiagram
  system_settings {
    varchar(100) setting_key PK "KEY is a reserved word in SQL Server"
    nvarchar(500) setting_value
    varchar(10) value_type "Int|Duration|Bool|String"
    nvarchar(500) description "null"
    datetime2(3) created_at
    datetime2(3) updated_at
    uniqueidentifier updated_by_user_id "null; logical -> users.users.id"
    rowversion row_version
  }
  country_calling_codes {
    smallint id PK
    nvarchar(100) name_en UK
    nvarchar(100) name_ar
    varchar(5) calling_code "not unique (+1 shared)"
    tinyint min_length
    tinyint max_length
    varchar(20) example "null"
    bit is_default "filtered UQ WHERE is_default = 1"
    smallint sort_order
    bit is_active
  }
```

---

## 7. Support

Schema `support`. In Phase 1 tickets are only submitted; there is no staff workflow.

```mermaid
erDiagram
  ticket_types ||--o{ support_tickets : "physical FK"
  ticket_statuses ||--o{ support_tickets : "physical FK status_code"
  support_tickets ||--o{ ticket_attachments : "physical FK, cascade; max 5"
  UsersIdentity_users |o..o{ support_tickets : "logical: user_id (null for guests)"

  UsersIdentity_users {
    uniqueidentifier id PK "owned by Users and Identity"
  }
  ticket_types {
    smallint id PK
    varchar(30) code UK
    nvarchar(100) name_en
    nvarchar(100) name_ar
    smallint sort_order
    bit is_active
  }
  ticket_statuses {
    varchar(30) code PK "Submitted"
    nvarchar(100) name_en
    nvarchar(100) name_ar
    smallint sort_order
    bit is_active
  }
  support_tickets {
    uniqueidentifier id PK
    int ticket_number UK "default NEXT VALUE FOR ticket_number_seq; CHECK 10000-99999"
    smallint ticket_type_id FK
    varchar(30) status_code FK "default Submitted"
    uniqueidentifier user_id "null; logical -> users.users.id"
    nvarchar(250) first_name "contact snapshot; CHECK letters and spaces"
    nvarchar(250) last_name
    nvarchar(254) email
    smallint mobile_country_id "logical -> platform.country_calling_codes.id"
    varchar(15) mobile_national_number
    nvarchar(100) title "null; Deferred (Q15)"
    nvarchar(2500) description
    datetime2(3) submitted_at
    datetime2(3) created_at
    datetime2(3) updated_at
    rowversion row_version
  }
  ticket_attachments {
    uniqueidentifier id PK
    uniqueidentifier ticket_id FK "UQ(ticket_id,attachment_no), UQ(ticket_id,sha256)"
    tinyint attachment_no "CHECK 1-5"
    nvarchar(255) file_name
    varchar(5) file_extension "CHECK jpg|jpeg|png|pdf|pptx|doc|docx"
    varchar(150) content_type
    int size_bytes "CHECK <= 3 MB"
    binary(32) sha256
    nvarchar(500) storage_key "file bytes live in object storage"
    datetime2(3) created_at
  }
```

---

## 8. CMS: exhibitions

Schema `cms`. Local cache (read model) of the external CMS. Hierarchy and categories are **provisional** (Open): the requirements do not define them clearly. Every cache root table also carries `source_hash`, `source_updated_at` and `fetched_at` (see [db-table-reference.md](db-table-reference.md) section 5.0).

```mermaid
erDiagram
  exhibition_nodes |o--o{ exhibition_nodes : "physical FK parent_id"
  exhibition_nodes ||--o{ exhibition_node_translations : "physical FK, cascade"
  exhibition_nodes |o--o{ exhibitions : "physical FK"
  exhibitions ||--o{ exhibition_translations : "physical FK, cascade"

  exhibition_nodes {
    uniqueidentifier id PK
    varchar(100) source_id UK "id in the external CMS"
    uniqueidentifier parent_id FK "null"
    varchar(8) node_type "Wing|Gallery|Cluster; provisional"
    smallint sort_order
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  exhibition_node_translations {
    uniqueidentifier node_id PK "FK exhibition_nodes.id"
    char(2) locale PK "ar|en"
    nvarchar(250) name
  }
  exhibitions {
    uniqueidentifier id PK
    varchar(100) source_id UK
    uniqueidentifier node_id FK "null"
    varchar(7) category "null; provisional"
    nvarchar(500) image_url "null"
    nvarchar(500) video_url "null"
    date availability_from "null"
    date availability_to "null"
    bit is_trending
    int trending_order "null; filtered IX WHERE is_trending = 1"
    tinyint target_age_min "null; provisional"
    tinyint target_age_max "null; provisional"
    smallint sort_order
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  exhibition_translations {
    uniqueidentifier exhibition_id PK "FK exhibitions.id"
    char(2) locale PK "ar|en"
    nvarchar(250) name
    nvarchar(max) description "null"
    nvarchar(max) location "null"
    nvarchar(max) price "null"
    nvarchar(max) target_audience "null"
    nvarchar(max) duration "null"
    nvarchar(max) disclaimer "null"
  }
```

---

## 9. CMS: pages, updates, events, onboarding

`onboarding_completions` is application data (UC012 BR03), not part of the cache. `events` and `event_translations` are **tentative** (the source system is not known yet, Q2).

```mermaid
erDiagram
  update_categories ||--o{ updates : "physical FK"
  updates ||--o{ update_translations : "physical FK, cascade"
  events ||--o{ event_translations : "physical FK, cascade"
  UsersIdentity_users |o..o{ onboarding_completions : "logical: user_id (null for guests)"

  UsersIdentity_users {
    uniqueidentifier id PK "owned by Users and Identity"
  }
  content_pages {
    varchar(50) page_key PK
    char(2) locale PK "ar|en"
    nvarchar(max) payload "CHECK ISJSON"
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  update_categories {
    smallint id PK
    varchar(100) source_id UK
    nvarchar(100) name_en
    nvarchar(100) name_ar
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  updates {
    uniqueidentifier id PK
    varchar(100) source_id UK
    varchar(12) update_type "News|Announcement"
    smallint category_id FK
    nvarchar(500) image_url "null"
    datetime2(3) published_at
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  update_translations {
    uniqueidentifier update_id PK "FK updates.id"
    char(2) locale PK "ar|en"
    nvarchar(250) title
    nvarchar(max) brief "null"
    nvarchar(max) body "null"
  }
  events {
    uniqueidentifier id PK "tentative"
    varchar(50) source_system "UQ(source_system,source_id)"
    varchar(100) source_id
    datetime2(3) starts_at
    datetime2(3) ends_at "null; type not fixed"
    nvarchar(500) image_url "null; type not fixed"
    nvarchar(max) raw_payload "null; CHECK ISJSON; type not fixed"
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  event_translations {
    uniqueidentifier event_id PK "FK events.id"
    char(2) locale PK "ar|en"
    nvarchar(250) title
    nvarchar(max) description "null"
  }
  onboarding_completions {
    bigint id PK "identity"
    uniqueidentifier user_id "null; logical -> users.users.id"
    varchar(100) device_id
    varchar(7) platform "null; iOS|Android"
    datetime2(3) completed_at
  }
```
