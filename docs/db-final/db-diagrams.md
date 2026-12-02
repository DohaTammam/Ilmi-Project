# ilmi final database diagrams (Mermaid)

Diagrams for [db-final-design.md](db-final-design.md). They render in VS Code's Markdown preview (built-in Mermaid support, or the "Markdown Preview Mermaid Support" extension).

**Legend**

| Notation | Meaning |
|---|---|
| Solid line `--` | Physical foreign key, same module (schema) only |
| Dotted line `..` | **Logical** cross-module reference by Id (no database constraint) |
| `X_table` stub | A table owned by another module, drawn with its key only (`UI_` = Users & Identity, `PLT_` = Platform, `FAM_` = Family) |
| `\|\|` / `o\|` / `o{` | exactly one / zero or one / zero or many |
| comment `null` | nullable column (no comment means NOT NULL) |

Contents: [a) Modules](#a-modules-and-dependencies) · [b1 Platform](#b1-platform) · [b2 Users & Identity: accounts](#b2-users--identity-accounts-profiles-rules) · [b3 Users & Identity: authentication](#b3-users--identity-authentication) · [b4 Notifications](#b4-notifications) · [b5 Family](#b5-family) · [b6 Cms](#b6-cms) · [b7 Support](#b7-support) · [c) Full ERD](#c-full-database-erd-relationships-only)

---

## a) Modules and dependencies

Arrows point **from** the referencing module **to** the module it references by Id. Numbers are the build order. No arrow is a physical foreign key.

```mermaid
flowchart LR
  PLT["1 Platform<br/>schema platform<br/>3 tables"]
  UI["2 Users and Identity<br/>schema users<br/>20 tables (7 from ASP.NET Identity)"]
  NOT["3 Notifications<br/>schema notifications<br/>4 tables"]
  FAM["4 Family<br/>schema family<br/>1 table"]
  CMS["5 Cms<br/>schema cms<br/>11 tables"]
  SUP["6 Support<br/>schema support<br/>4 tables"]

  UI -- "mobile_country_id" --> PLT
  UI -. "related_family_link_id (history only)" .-> FAM
  PLT -. "updated_by / uploaded_by / deleted_by user ids" .-> UI
  NOT -- "user_id" --> UI
  FAM -- "guardian / dependent user ids" --> UI
  CMS -- "onboarding user_id (null = guest)" --> UI
  SUP -- "user_id (null = guest)" --> UI
  SUP -- "mobile_country_id, attachment_id" --> PLT
```

Solid arrows are the main dependencies; dotted arrows are informational back-references (audit, history) that do not affect build order.
At code level, modules call each other only through `*.Contracts` (for example Users & Identity → Notifications.Contracts to send an OTP email).

---

## b1) Platform

```mermaid
erDiagram
  system_settings {
    varchar(100) setting_key PK
    nvarchar(500) setting_value
    varchar(10) value_type "Int Duration Bool String"
    nvarchar(500) description "null"
    datetime2(3) created_at
    datetime2(3) updated_at
    uniqueidentifier updated_by_user_id "null; logical -> users.users"
    rowversion row_version
  }
  country_calling_codes {
    smallint id PK
    nvarchar(100) name_en UK
    nvarchar(100) name_ar
    varchar(5) calling_code "not unique"
    tinyint min_length
    tinyint max_length
    varchar(20) example "null"
    bit is_default "filtered UQ where 1"
    smallint sort_order
    bit is_active
  }
  attachments {
    uniqueidentifier id PK
    nvarchar(255) original_file_name
    nvarchar(255) stored_file_name
    varchar(10) file_extension "lower case, no dot"
    varchar(150) content_type
    bigint size_bytes "CHECK > 0"
    nvarchar(500) storage_path UK
    binary(32) sha256 "null"
    uniqueidentifier uploaded_by_user_id "null = guest; logical -> users.users"
    datetime2(3) uploaded_at
    bit is_deleted "soft delete"
    datetime2(3) deleted_at "null"
    uniqueidentifier deleted_by_user_id "null; logical -> users.users"
  }
  UI_users {
    uniqueidentifier id PK "owned by Users and Identity"
  }
  UI_users |o..o{ attachments : "logical uploaded_by_user_id, null = guest"
```

Three standalone tables; no foreign keys. `attachments` (revision 3) is the shared file catalogue; modules link to it from their own link tables (for example `support.ticket_attachments`, b7) and check it through `IAttachmentDirectory` in `Platform.Contracts`.

> **بالمصري:** `attachments` جدول عام فيه بيانات كل فايل اترفع (الاسم، النوع، الحجم، المكان، مين رفعه)، والفايل نفسه في الـ storage. الخط المنقط معناه إن `uploaded_by_user_id` بيشاور على `users` من غير FK.

---

## b2) Users & Identity: accounts, profiles, Rules

```mermaid
erDiagram
  users ||--o| external_user_profiles : "1 : 0..1 (External only, app rule)"
  users ||--o| user_settings : "1 : 0..1"
  users ||--o{ external_user_profiles : "terms accepted by"
  users |o--o{ users : "created_by / updated_by"
  avatars |o--o{ external_user_profiles : "avatar"
  external_user_profiles ||--o{ user_accessibility_needs : "declares, cascade"
  disability_types ||--o{ user_accessibility_needs : "chosen in"
  users ||--o| user_rule_assignments : "current Rule"
  rules ||--o{ user_rule_assignments : "assigned"
  users ||--o{ user_rule_history : "history"
  rules |o--o{ user_rule_history : "from_rule_id"
  rules ||--o{ user_rule_history : "to_rule_id"
  PLT_country_calling_codes ||..o{ external_user_profiles : "logical mobile_country_id"
  FAM_family_links |o..o{ user_rule_history : "logical related_family_link_id"

  users {
    uniqueidentifier id PK "IDENTITY"
    nvarchar(256) user_name "IDENTITY; equals email"
    nvarchar(256) normalized_user_name UK "IDENTITY"
    nvarchar(256) email "IDENTITY; login id"
    nvarchar(256) normalized_email UK "IDENTITY"
    bit email_confirmed "IDENTITY"
    nvarchar(max) password_hash "IDENTITY; null = social-only"
    nvarchar(max) security_stamp "IDENTITY; null"
    nvarchar(max) concurrency_stamp "IDENTITY; null"
    nvarchar(max) phone_number "IDENTITY; unused"
    bit phone_number_confirmed "IDENTITY; unused"
    bit two_factor_enabled "IDENTITY; unused"
    datetimeoffset lockout_end "IDENTITY; null"
    bit lockout_enabled "IDENTITY"
    int access_failed_count "IDENTITY"
    datetime2(3) password_changed_at "null"
    varchar(8) user_type "External Internal"
    datetime2(3) email_verified_at "null"
    nvarchar(250) first_name "letters and spaces"
    nvarchar(250) last_name "letters and spaces"
    varchar(17) account_status "Active PendingActivation Deactivated"
    bit is_active "access gate"
    datetime2(3) activation_expires_at "null; required if PendingActivation"
    datetime2(3) created_at
    datetime2(3) updated_at
    uniqueidentifier created_by_user_id FK "null"
    uniqueidentifier updated_by_user_id FK "null"
    rowversion row_version
  }
  external_user_profiles {
    uniqueidentifier user_id PK, FK "External users only"
    date date_of_birth
    date teen_from_date "computed persisted"
    date adult_from_date "computed persisted"
    varchar(6) gender "null; Male Female"
    varchar(5) life_stage "Child Teen Adult"
    smallint mobile_country_id "logical -> platform"
    varchar(15) mobile_national_number "digits"
    varchar(16) mobile_e164 UK "unique across all accounts"
    char(10) qr_code UK "A-Z 0-9; BIN2"
    smallint avatar_id FK "null"
    varchar(20) terms_version
    datetime2(3) terms_accepted_at
    uniqueidentifier terms_accepted_by_user_id FK
    datetime2(3) created_at
    datetime2(3) updated_at
    rowversion row_version
  }
  user_settings {
    uniqueidentifier user_id PK, FK
    char(2) language "ar en"
    bit marketing_emails_opt_in
    bit newsletter_opt_in
    bit notify_ilmi_special_needs "moved from profile"
    datetime2(3) created_at
    datetime2(3) updated_at
    rowversion row_version
  }
  avatars {
    smallint id PK
    varchar(40) code UK
    nvarchar(100) name_en
    nvarchar(100) name_ar "null"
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
    uniqueidentifier user_id PK, FK
    smallint disability_type_id PK, FK
    datetime2(3) created_at
  }
  rules {
    smallint id PK
    varchar(30) code UK "Child Teen Adult Parent RegistrationOfficer"
    nvarchar(100) name_en
    nvarchar(100) name_ar "null"
    varchar(8) user_type "External Internal"
    bit is_age_based
    tinyint age_from "null; required iff is_age_based"
    tinyint age_to "null; required iff is_age_based"
    smallint sort_order
    bit is_active
  }
  user_rule_assignments {
    uniqueidentifier user_id PK, FK
    smallint rule_id FK
    datetime2(3) assigned_at
    uniqueidentifier assigned_by_user_id FK "null = system"
  }
  user_rule_history {
    bigint id PK "identity"
    uniqueidentifier user_id FK
    smallint from_rule_id FK "null"
    smallint to_rule_id FK
    varchar(30) reason
    uniqueidentifier related_family_link_id "null; logical -> family"
    datetime2(3) changed_at
    uniqueidentifier changed_by_user_id FK "null = system"
  }
  PLT_country_calling_codes {
    smallint id PK "owned by Platform"
  }
  FAM_family_links {
    uniqueidentifier id PK "owned by Family"
  }
```

---

## b3) Users & Identity: authentication

```mermaid
erDiagram
  users ||--o| user_logins : "one social identity"
  users ||--o{ user_roles : "security roles"
  roles ||--o{ user_roles : "grants"
  roles ||--o{ role_claims : "has"
  users ||--o{ user_claims : "has (unused)"
  users ||--o{ user_tokens : "has (unused)"
  users |o--o{ otp_challenges : "user_id"
  users |o--o{ otp_challenges : "initiated_by_user_id"
  users ||--o{ user_sessions : "owns"
  users ||--o{ quick_login_registrations : "registers"
  users |o--o{ login_audit : "attempted by"

  users {
    uniqueidentifier id PK "IDENTITY; see b2 (password and lockout columns live here)"
  }
  user_logins {
    nvarchar(128) login_provider PK "IDENTITY; Google Apple"
    nvarchar(128) provider_key PK "IDENTITY; provider sub"
    nvarchar(max) provider_display_name "IDENTITY; null, unused"
    uniqueidentifier user_id FK, UK "IDENTITY; UQ = one per account"
    nvarchar(254) provider_email
    bit is_private_relay
    datetime2(3) created_at
    datetime2(3) last_used_at "null"
  }
  roles {
    uniqueidentifier id PK "IDENTITY; security roles only, empty"
    nvarchar(256) name "null"
    nvarchar(256) normalized_name UK "null"
    nvarchar(max) concurrency_stamp "null"
  }
  user_roles {
    uniqueidentifier user_id PK, FK "IDENTITY"
    uniqueidentifier role_id PK, FK "IDENTITY"
  }
  role_claims {
    int id PK "IDENTITY; identity column"
    uniqueidentifier role_id FK
    nvarchar(max) claim_type "null"
    nvarchar(max) claim_value "null"
  }
  user_claims {
    int id PK "IDENTITY; identity column"
    uniqueidentifier user_id FK
    nvarchar(max) claim_type "null"
    nvarchar(max) claim_value "null"
  }
  user_tokens {
    uniqueidentifier user_id PK, FK "IDENTITY"
    nvarchar(128) login_provider PK
    nvarchar(128) name PK
    nvarchar(max) value "null"
  }
  otp_challenges {
    uniqueidentifier id PK
    varchar(25) purpose "Registration Login PasswordReset DependentCreation EmailChange"
    nvarchar(254) target_email
    uniqueidentifier user_id FK "null"
    uniqueidentifier initiated_by_user_id FK "null; guardian"
    binary(32) code_hash "HMAC-SHA-256"
    datetime2(3) expires_at
    tinyint attempt_count
    tinyint resend_count
    datetime2(3) consumed_at "null"
    varbinary(max) pending_payload "null; encrypted"
    datetime2(3) created_at
  }
  verification_lockouts {
    varchar(20) scope PK "OtpEmail AddDependent"
    varchar(64) scope_key PK "hash of email or parent id"
    tinyint failed_count
    datetime2(3) last_failed_at "null"
    datetime2(3) locked_until "null"
    datetime2(3) updated_at
  }
  user_sessions {
    uniqueidentifier id PK
    uniqueidentifier user_id FK
    varchar(6) client_type "Web Mobile"
    varchar(100) device_id "null"
    binary(32) refresh_token_hash UK
    datetime2(3) issued_at
    datetime2(3) last_used_at
    datetime2(3) expires_at "sliding, configurable"
    datetime2(3) revoked_at "null"
    varchar(30) revoked_reason "null"
  }
  quick_login_registrations {
    uniqueidentifier id PK
    uniqueidentifier user_id FK
    varchar(100) device_id "filtered UQ where enabled"
    varchar(7) platform "iOS Android"
    varbinary(512) public_key "no PIN stored"
    varchar(10) key_algorithm
    binary(32) key_fingerprint UK
    binary(32) challenge_nonce "null"
    datetime2(3) challenge_expires_at "null"
    bit is_enabled
    datetime2(3) enabled_at
    datetime2(3) last_used_at "null"
    datetime2(3) revoked_at "null"
    varchar(25) revoked_reason "null"
  }
  login_audit {
    bigint id PK "identity"
    uniqueidentifier user_id FK "null"
    varchar(12) login_method "PasswordOtp Google Apple QuickLogin"
    varchar(30) outcome
    nvarchar(254) email_masked "null"
    varchar(6) client_type
    varchar(100) device_id "null"
    varchar(45) ip_address "null; pending Q16"
    datetime2(3) occurred_at
  }
```

`verification_lockouts` has no foreign key on purpose: the email may not belong to an account yet.
Comments starting with `IDENTITY` mark columns and tables that come from ASP.NET Core Identity (renamed to snake_case); everything else is custom. Revision 1's `user_credentials` and `external_logins` are gone (see [db-identity-reuse-analysis.md](db-identity-reuse-analysis.md)).

---

## b4) Notifications

```mermaid
erDiagram
  notification_templates ||--o{ notifications : "template of"
  notification_templates ||--o{ notification_deliveries : "template of"
  notifications |o--o{ notification_deliveries : "1 : N, SET NULL"
  UI_users ||..o{ notifications : "logical user_id"
  UI_users |o..o{ notification_deliveries : "logical user_id"
  UI_users ||..o{ push_device_tokens : "logical user_id"

  UI_users {
    uniqueidentifier id PK "owned by Users and Identity"
  }
  notification_templates {
    varchar(20) code PK "MSG001 ..."
    varchar(12) category "Account Security Marketing Newsletter"
    bit shows_in_app
    nvarchar(250) description "null"
    bit is_active
    datetime2(3) created_at
    datetime2(3) updated_at
  }
  notifications {
    bigint id PK "identity"
    uniqueidentifier user_id "logical -> users"
    varchar(20) template_code FK
    nvarchar(max) parameters_json "null; never secrets"
    bit is_read
    datetime2(3) read_at "null"
    datetime2(3) deleted_at "null; delete or clear all"
    datetime2(3) created_at
  }
  notification_deliveries {
    bigint id PK "identity"
    bigint notification_id FK "null"
    uniqueidentifier user_id "null; logical -> users"
    varchar(20) template_code FK
    varchar(5) channel "Email Sms Push"
    nvarchar(254) recipient_masked
    varbinary(max) payload_encrypted "null; cleared after send"
    varchar(8) status "Pending Sent Failed"
    tinyint attempt_count
    datetime2(3) next_attempt_at "null"
    datetime2(3) sent_at "null"
    nvarchar(500) last_error "null"
    varchar(100) provider_message_id "null"
    datetime2(3) created_at
  }
  push_device_tokens {
    uniqueidentifier id PK "conditional table"
    uniqueidentifier user_id "logical -> users; UQ with device_id"
    varchar(100) device_id
    varchar(7) platform "iOS Android"
    nvarchar(500) token
    bit is_active
    datetime2(3) created_at
    datetime2(3) last_seen_at "null"
  }
```

---

## b5) Family

```mermaid
erDiagram
  UI_users ||..o{ family_links : "logical guardian_user_id"
  UI_users ||..o{ family_links : "logical dependent_user_id"
  UI_users |o..o{ family_links : "logical unlinked_by_user_id"

  UI_users {
    uniqueidentifier id PK "owned by Users and Identity"
  }
  family_links {
    uniqueidentifier id PK
    uniqueidentifier guardian_user_id "logical; not equal to dependent"
    uniqueidentifier dependent_user_id "logical; filtered UQ with guardian where Active"
    varchar(8) status "Active Unlinked"
    varchar(10) link_method "Created QrScan ManualCode"
    datetime2(3) linked_at
    datetime2(3) unlinked_at "null; null when Active"
    uniqueidentifier unlinked_by_user_id "null; logical"
    varchar(20) unlink_reason "null; GuardianUnlinked SelfUnlinked"
    datetime2(3) created_at
    datetime2(3) updated_at
    uniqueidentifier created_by_user_id "null; logical"
    uniqueidentifier updated_by_user_id "null; logical"
    rowversion row_version
  }
```

---

## b6) Cms

```mermaid
erDiagram
  exhibition_nodes |o--o{ exhibition_nodes : "parent_id"
  exhibition_nodes ||--o{ exhibition_node_translations : "cascade"
  exhibition_nodes |o--o{ exhibitions : "node_id"
  exhibitions ||--o{ exhibition_translations : "cascade"
  update_categories ||--o{ updates : "category_id"
  updates ||--o{ update_translations : "cascade"
  events ||--o{ event_translations : "cascade"
  UI_users |o..o{ onboarding_completions : "logical user_id, null = guest"

  UI_users {
    uniqueidentifier id PK "owned by Users and Identity"
  }
  content_pages {
    varchar(50) page_key PK
    char(2) locale PK "ar en"
    nvarchar(max) payload "ISJSON"
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  exhibition_nodes {
    uniqueidentifier id PK
    varchar(100) source_id UK
    uniqueidentifier parent_id FK "null"
    varchar(8) node_type "Wing Gallery Cluster; provisional"
    smallint sort_order
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  exhibition_node_translations {
    uniqueidentifier node_id PK, FK
    char(2) locale PK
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
    int trending_order "null"
    tinyint target_age_min "null"
    tinyint target_age_max "null"
    smallint sort_order
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  exhibition_translations {
    uniqueidentifier exhibition_id PK, FK
    char(2) locale PK
    nvarchar(250) name
    nvarchar(max) description "null"
    nvarchar(max) location "null"
    nvarchar(max) price "null"
    nvarchar(max) target_audience "null"
    nvarchar(max) duration "null"
    nvarchar(max) disclaimer "null"
  }
  update_categories {
    smallint id PK
    varchar(100) source_id UK
    nvarchar(100) name_en
    nvarchar(100) name_ar
    varchar(64) source_hash
    bit is_published
    datetime2(3) fetched_at
  }
  updates {
    uniqueidentifier id PK
    varchar(100) source_id UK
    varchar(12) update_type "News Announcement"
    smallint category_id FK
    nvarchar(500) image_url "null"
    datetime2(3) published_at
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  update_translations {
    uniqueidentifier update_id PK, FK
    char(2) locale PK
    nvarchar(250) title
    nvarchar(max) brief "null"
    nvarchar(max) body "null"
  }
  events {
    uniqueidentifier id PK "tentative"
    varchar(50) source_system "UQ with source_id"
    varchar(100) source_id
    datetime2(3) starts_at
    datetime2(3) ends_at
    nvarchar(500) image_url "null"
    nvarchar(max) raw_payload "ISJSON"
    varchar(64) source_hash
    bit is_published
    datetime2(3) source_updated_at "null"
    datetime2(3) fetched_at
  }
  event_translations {
    uniqueidentifier event_id PK, FK
    char(2) locale PK
    nvarchar(250) title
    nvarchar(max) description "null"
  }
  onboarding_completions {
    bigint id PK "identity"
    uniqueidentifier user_id "null; logical -> users"
    varchar(100) device_id
    varchar(7) platform "null"
    datetime2(3) completed_at
  }
```

`content_pages` stands alone (keyed by page and locale).

---

## b7) Support

```mermaid
erDiagram
  ticket_types ||--o{ support_tickets : "type of"
  ticket_statuses ||--o{ support_tickets : "status of"
  support_tickets ||--o{ ticket_attachments : "1 : 0..5, cascade"
  UI_users |o..o{ support_tickets : "logical user_id, null = guest"
  PLT_country_calling_codes ||..o{ support_tickets : "logical mobile_country_id"
  PLT_attachments ||..o| ticket_attachments : "logical attachment_id, UQ"

  UI_users {
    uniqueidentifier id PK "owned by Users and Identity"
  }
  PLT_country_calling_codes {
    smallint id PK "owned by Platform"
  }
  PLT_attachments {
    uniqueidentifier id PK "owned by Platform (file metadata)"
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
    varchar(30) code PK "seed Submitted"
    nvarchar(100) name_en
    nvarchar(100) name_ar
    smallint sort_order
    bit is_active
  }
  support_tickets {
    uniqueidentifier id PK
    int ticket_number UK "SEQUENCE 10000-99999"
    smallint ticket_type_id FK
    varchar(30) status_code FK
    uniqueidentifier user_id "null; logical"
    nvarchar(250) first_name
    nvarchar(250) last_name
    nvarchar(254) email
    smallint mobile_country_id "logical -> platform"
    varchar(15) mobile_national_number
    nvarchar(100) title "null; deferred"
    nvarchar(2500) description
    datetime2(3) submitted_at
    datetime2(3) created_at
    datetime2(3) updated_at
    rowversion row_version
  }
  ticket_attachments {
    uniqueidentifier ticket_id PK,FK "cascade"
    uniqueidentifier attachment_id PK,UK "logical -> platform.attachments"
    tinyint attachment_no "1-5; UQ with ticket"
    datetime2(3) created_at
  }
```

Since revision 3 `ticket_attachments` is a link table. The file details (name, extension, type, size, hash, storage path) are in `platform.attachments` (b1). Support checks extension (G11), size (3 MB) and duplicate hashes in the application, and checks that the attachment exists through `IAttachmentDirectory`, because `attachment_id` has no FK.

> **بالمصري:** `ticket_attachments` بقى بيربط التذكرة بالفايل وبس. الخط الصلب من `support_tickets` معناه FK حقيقي وCASCADE. الخط المنقط من `PLT_attachments` معناه إن الربط logical من غير FK، فـ Support بيتأكد إن الفايل موجود عن طريق `Platform.Contracts`.

---

## c) Full database ERD (relationships only)

All 43 tables with columns would not stay readable, so this diagram shows **every table and every relationship without columns**. Columns are in section b.
Logical cross-module references are dotted lines.

```mermaid
erDiagram
  %% Platform (no physical FKs)
  system_settings {
    varchar(100) setting_key PK
  }

  %% Users and Identity (physical)
  users ||--o| external_user_profiles : "profile"
  users ||--o| user_settings : "settings"
  users |o--o{ users : "created/updated by"
  avatars |o--o{ external_user_profiles : "avatar"
  external_user_profiles ||--o{ user_accessibility_needs : "needs"
  disability_types ||--o{ user_accessibility_needs : "type"
  users ||--o| user_rule_assignments : "current rule"
  rules ||--o{ user_rule_assignments : "rule"
  users ||--o{ user_rule_history : "history"
  rules ||--o{ user_rule_history : "from/to"
  users ||--o| user_logins : "social (Identity)"
  users ||--o{ user_roles : "roles (Identity)"
  roles ||--o{ user_roles : "members (Identity)"
  roles ||--o{ role_claims : "claims (Identity)"
  users ||--o{ user_claims : "claims (Identity)"
  users ||--o{ user_tokens : "tokens (Identity)"
  users |o--o{ otp_challenges : "otp"
  users ||--o{ user_sessions : "sessions"
  users ||--o{ quick_login_registrations : "quick login"
  users |o--o{ login_audit : "audit"
  verification_lockouts {
    varchar(20) scope PK
    varchar(64) scope_key PK
  }

  %% Notifications (physical)
  notification_templates ||--o{ notifications : "template"
  notification_templates ||--o{ notification_deliveries : "template"
  notifications |o--o{ notification_deliveries : "deliveries"

  %% Support (physical)
  ticket_types ||--o{ support_tickets : "type"
  ticket_statuses ||--o{ support_tickets : "status"
  support_tickets ||--o{ ticket_attachments : "attachments"

  %% Cms (physical)
  exhibition_nodes |o--o{ exhibition_nodes : "parent"
  exhibition_nodes ||--o{ exhibition_node_translations : "i18n"
  exhibition_nodes |o--o{ exhibitions : "node"
  exhibitions ||--o{ exhibition_translations : "i18n"
  update_categories ||--o{ updates : "category"
  updates ||--o{ update_translations : "i18n"
  events ||--o{ event_translations : "i18n"
  content_pages {
    varchar(50) page_key PK
    char(2) locale PK
  }

  %% Cross-module (logical, by Id)
  country_calling_codes ||..o{ external_user_profiles : "mobile_country_id"
  country_calling_codes ||..o{ support_tickets : "mobile_country_id"
  users ||..o{ family_links : "guardian / dependent"
  users ||..o{ notifications : "user_id"
  users |o..o{ notification_deliveries : "user_id"
  users ||..o{ push_device_tokens : "user_id"
  users |o..o{ support_tickets : "user_id"
  users |o..o{ onboarding_completions : "user_id"
  family_links |o..o{ user_rule_history : "related link"
  users |o..o{ attachments : "uploaded_by_user_id"
  attachments ||..o| ticket_attachments : "attachment_id"
```

---

## Change log

| Date | Revision | Diagrams changed | What changed |
|---|---|---|---|
| 2026-12-01 | 3 | a, b1, b7, c | New `platform.attachments` (b1, c). `ticket_attachments` is now a link table `(ticket_id, attachment_id)` with a logical link to `platform.attachments` (b7, c). Platform 2 → 3 tables; total 42 → 43. Details: [db-final-design.md](db-final-design.md) section 14. |

> **بالمصري:** الرسومات اتحدّثت عشان تبيّن الجدول العام الجديد للفايلات في Platform، وإن `ticket_attachments` بقى جدول ربط. والخط المنقط بين الاتنين معناه إن مفيش FK بين الـ schemas.
