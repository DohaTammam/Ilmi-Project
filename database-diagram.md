# Ilmi database diagram

SQL Server, EF Core 10 code-first. One `DbContext` and one schema per module, and each module keeps its own `__EFMigrationsHistory` table in its schema. By default all modules share the `UsersIdentity` connection string, and each can be given its own (`ConnectionStrings:Platform`, `:Notifications`, `:Family`, `:Cms`, `:Support`).

## 1. Architecture: contexts, schemas and connections

```mermaid
flowchart LR
    API["Ilmi.Api / Ilmi.Worker<br/>(host)"]

    subgraph DB["SQL Server database (default: single shared DB)"]
        direction TB
        S1[("schema users<br/>UsersIdentityDbContext<br/>IdentityDbContext + domain")]
        S2[("schema platform<br/>PlatformDbContext<br/>+ attachments (shared files)")]
        S3[("schema family<br/>FamilyDbContext")]
        S4[("schema notifications<br/>NotificationsDbContext")]
        S5[("schema support<br/>SupportDbContext<br/>+ ticket_number_seq")]
        S6[("schema cms<br/>CmsDbContext<br/>(content cache)")]
    end

    API -->|"ConnectionStrings:UsersIdentity"| S1
    API -->|"Platform ?? UsersIdentity"| S2
    API -->|"Family ?? UsersIdentity"| S3
    API -->|"Notifications ?? UsersIdentity"| S4
    API -->|"Support ?? UsersIdentity"| S5
    API -->|"Cms ?? UsersIdentity"| S6

    S3 -. "guardian_user_id / dependent_user_id<br/>(no DB FK)" .-> S1
    S4 -. "user_id (no DB FK)" .-> S1
    S5 -. "user_id (no DB FK)" .-> S1
    S5 -. "ticket_attachments.attachment_id (no DB FK)" .-> S2
    S2 -. "attachments.uploaded_by_user_id (no DB FK)" .-> S1
    S6 -. "onboarding user_id (no DB FK)" .-> S1
    S1 -. "mobile_country_id (no DB FK)" .-> S2
```

Cross-schema references are plain columns with no foreign key, so modules can be split into separate databases later. Foreign keys exist only inside a schema. The owning module checks such a reference through its `Contracts`; for files that is `IAttachmentDirectory` in `Platform.Contracts`, which Support calls before it links a file to a ticket.

## 2. Users and Identity (`users` schema)

```mermaid
erDiagram
    users ||--o| external_user_profiles : "1:1 (UserType=External)"
    users ||--o| internal_users : "1:1 (UserType=Internal)"
    users ||--|| user_settings : "1:1"
    users ||--o| user_rule_assignments : "current rule"
    users ||--o{ user_rule_history : "rule changes"
    users ||--o{ user_sessions : has
    users ||--o{ otp_challenges : "user_id / initiated_by"
    users ||--o{ quick_login_registrations : has
    users ||--o{ login_audit : logs
    users ||--o| user_logins : "external login (unique per user)"
    users ||--o{ user_roles : has
    users ||--o{ user_claims : has
    users ||--o{ user_tokens : has
    roles ||--o{ user_roles : has
    roles ||--o{ role_claims : has
    users }o--o| users : "created_by / updated_by"
    rules ||--o{ user_rule_assignments : assigned
    rules ||--o{ user_rule_history : "from / to"
    avatars ||--o{ external_user_profiles : uses
    avatars ||--o{ internal_users : uses
    external_user_profiles ||--o{ user_accessibility_needs : has
    disability_types ||--o{ user_accessibility_needs : typed

    users {
        guid id PK "sequential GUID, shared with Identity"
        string user_type "External or Internal"
        string first_name
        string last_name
        string email UK "normalized_email unique"
        string account_status "Active, PendingActivation, ..."
        datetime activation_expires_at
        bool is_active
        rowversion row_version
        guid created_by_user_id FK
        guid updated_by_user_id FK
    }
    external_user_profiles {
        guid user_id PK,FK
        date date_of_birth
        string gender
        string life_stage
        short mobile_country_id "-> platform.country_calling_codes"
        string mobile_national_number
        string mobile_e164 UK
        char10 qr_code UK
        short avatar_id FK
        string terms_version
        guid terms_accepted_by_user_id FK
    }
    internal_users {
        guid user_id PK,FK
        string mobile_phone
        short avatar_id FK
        guid updated_by_user_id FK
    }
    user_settings {
        guid user_id PK,FK
        char2 language "ar or en"
        bool marketing_emails_opt_in
        bool newsletter_opt_in
    }
    rules {
        short id PK
        string code UK "Child, Teen, Adult, Parent, RegistrationOfficer"
        string user_type
        byte age_from
        byte age_to
    }
    user_rule_assignments {
        guid user_id PK,FK
        short rule_id FK
        guid assigned_by_user_id FK
    }
    user_rule_history {
        long id PK
        guid user_id FK
        short from_rule_id FK
        short to_rule_id FK
        string reason
        guid changed_by_user_id FK
        datetime changed_at
    }
    avatars {
        short id PK
        string code UK
        string image_key
    }
    disability_types {
        short id PK
        string code UK
    }
    user_accessibility_needs {
        guid user_id PK,FK
        short disability_type_id PK,FK
    }
    user_sessions {
        guid id PK
        guid user_id FK
        string client_type "Web or Mobile"
        binary32 refresh_token_hash UK
        datetime expires_at
        datetime revoked_at
    }
    otp_challenges {
        guid id PK
        string purpose
        string target_email
        binary32 code_hash
        varbinary pending_payload "encrypted"
        guid user_id FK
        guid initiated_by_user_id FK
        byte attempt_count
        datetime expires_at
    }
    verification_lockouts {
        string scope PK
        string scope_key PK
        byte failed_count
        datetime locked_until
    }
    quick_login_registrations {
        guid id PK
        guid user_id FK
        string device_id
        binary32 key_fingerprint UK
        bool is_enabled
    }
    login_audit {
        long id PK
        guid user_id FK
        string login_method
        string outcome
        datetime occurred_at
    }
    user_logins {
        guid user_id FK
        string login_provider PK
        string provider_key PK
        string provider_email
    }
    roles {
        guid id PK
    }
    user_roles {
        guid user_id PK,FK
        guid role_id PK,FK
    }
    user_claims {
        int id PK
        guid user_id FK
    }
    role_claims {
        int id PK
        guid role_id FK
    }
    user_tokens {
        guid user_id PK,FK
        string login_provider PK
        string name PK
    }
```

Notes:
- The `users` table is shared by two entity types. `ApplicationUser` (ASP.NET Identity) and the domain `User` map to the same table, linked 1:1 on `Id`.
- The domain type is `Accounts`.
- `UserType` decides which profile exists.
- All FKs are `Restrict`, except `external_user_profiles` to `user_accessibility_needs`, which cascades.

## 3. Other modules

```mermaid
erDiagram
    family_links {
        guid id PK
        guid guardian_user_id "-> users.users (no FK)"
        guid dependent_user_id "-> users.users (no FK)"
        string status "Active or Unlinked"
        string link_method
        datetime linked_at
        datetime unlinked_at
        string unlink_reason
        rowversion row_version
    }

    system_settings {
        string setting_key PK
        string setting_value
        string value_type
        rowversion row_version
    }
    country_calling_codes {
        short id PK
        string name_en UK
        string name_ar
        string calling_code
        byte min_length
        byte max_length
        bool is_default UK "only one true"
    }
    attachments {
        guid id PK
        string original_file_name "as uploaded"
        string stored_file_name "GUID + extension"
        string file_extension
        string content_type
        long size_bytes "CHECK > 0"
        string storage_path UK
        binary32 sha256 "nullable"
        guid uploaded_by_user_id "-> users (no FK), null = guest"
        datetime uploaded_at
        bool is_deleted "soft delete"
        datetime deleted_at
        guid deleted_by_user_id "-> users (no FK)"
    }

    notification_templates ||--o{ notifications : "template_code"
    notification_templates ||--o{ notification_deliveries : "template_code"
    notifications |o--o{ notification_deliveries : "SetNull on delete"
    notification_templates {
        string code PK
        string category
    }
    notifications {
        long id PK
        guid user_id "-> users (no FK)"
        string template_code FK
        json parameters_json
        bool is_read
        datetime deleted_at "soft delete"
    }
    notification_deliveries {
        long id PK
        long notification_id FK
        guid user_id
        string channel
        varbinary payload_encrypted
        string status
        datetime next_attempt_at
    }
    push_device_tokens {
        guid id PK
        guid user_id "unique with device_id"
        string device_id
        string platform
        string token
    }

    ticket_types ||--o{ support_tickets : typed
    ticket_statuses ||--o{ support_tickets : status
    support_tickets ||--o{ ticket_attachments : "max 5, cascade"
    attachments ||..o| ticket_attachments : "attachment_id (logical, no FK)"
    ticket_types {
        short id PK
        string code UK
    }
    ticket_statuses {
        string code PK
    }
    support_tickets {
        guid id PK
        int ticket_number UK "sequence 10000-99999"
        short ticket_type_id FK
        string status_code FK
        guid user_id "nullable, guest allowed"
        string email
        string description
    }
    ticket_attachments {
        guid ticket_id PK,FK "cascade"
        guid attachment_id PK,UK "-> platform.attachments (no FK)"
        byte attachment_no "1-5, UQ with ticket"
        datetime created_at
    }
```

Attachments (revision 3, 2026-12-01):
- `platform.attachments` is the shared file catalogue. It keeps one row per uploaded file, for any module, and the file itself is in object storage.
- `support.ticket_attachments` is a link table between a ticket and a file. Its PK is `(ticket_id, attachment_id)`, and `attachment_id` is unique, so one file belongs to one ticket.
- Deleting a ticket cascades to its link rows only. Attachments are soft-deleted.
- Support enforces its own rules in the application before it links a file: extension in `jpg, jpeg, png, pdf, pptx, doc, docx`, 3 MB, max 5 (`system_settings`), no duplicate `sha256` per ticket, and the attachment exists (`IAttachmentDirectory`).
- Another module that needs files adds its own link table the same way. There is no polymorphic `entity_type` / `entity_id`.

> **بالمصري:** `attachments` جدول عام لكل الفايلات: الاسم الأصلي، الاسم اللي اتخزن بيه، الامتداد، النوع، الحجم، المكان في الـ storage، الـ hash (اختياري)، مين رفعه وإمتى، وكمان soft delete. `ticket_attachments` بقى بيربط التذكرة بالفايل بس: `ticket_id` عليه FK وCASCADE، و`attachment_id` من غير FK لإنه في schema تانية، وعشان كده Support بيتأكد منه عن طريق `IAttachmentDirectory`. `attachment_no` لسه بيحدد 5 فايلات بالكتير.

## 4. CMS content cache (`cms` schema)

Every cache table carries `source_hash` and a source id. Translations are keyed `(entity id, locale)`, where locale is `ar` or `en`.

```mermaid
erDiagram
    exhibition_nodes ||--o{ exhibition_nodes : "parent_id (tree)"
    exhibition_nodes ||--o{ exhibition_node_translations : "cascade"
    exhibition_nodes ||--o{ exhibitions : node_id
    exhibitions ||--o{ exhibition_translations : "cascade"
    update_categories ||--o{ updates : category_id
    updates ||--o{ update_translations : "cascade"
    events ||--o{ event_translations : "cascade"

    content_pages {
        string page_key PK
        char2 locale PK
        json payload
    }
    exhibition_nodes {
        guid id PK
        string node_type
        guid parent_id FK
        string source_id UK
    }
    exhibitions {
        guid id PK
        guid node_id FK
        string source_id UK
        bool is_published
        bool is_trending
    }
    updates {
        guid id PK
        int category_id FK
        string update_type
        bool is_published
        datetime published_at
    }
    events {
        guid id PK
        string source_system "unique with source_id"
        string source_id
        json raw_payload
        datetime starts_at
    }
    onboarding_completions {
        long id PK
        string device_id
        guid user_id "-> users (no FK)"
        string platform
    }
```

## Conventions

| Topic | Implementation |
|---|---|
| Naming | `snake_case` columns, set by a convention loop in each `OnModelCreating` |
| Enums | stored as strings, with a `CHECK (col IN (...))` generated by `SqlChecks.In<T>` |
| Timestamps | `datetime2(3)` in UTC, default `SYSUTCDATETIME()` |
| Concurrency | `rowversion` on `users`, `external_user_profiles`, `user_settings`, `family_links`, `system_settings` and `support_tickets` |
| Auditing | `IAuditable` (`created_at/by`, `updated_at/by`); `IAppendOnly` for `login_audit` |
| Security | hashes stored as `binary(32)`: OTP code, refresh token, key fingerprint, attachment SHA-256 (`platform.attachments.sha256`, optional); payloads stored as `varbinary(max)` ciphertext |
| Soft delete | `notifications.deleted_at`; `platform.attachments` (`is_deleted`, `deleted_at`, `deleted_by_user_id`) |
| Indexes | filtered unique indexes, such as one active family link per pair, one enabled quick-login per device and one default country |
| Seed data | `rules`, `disability_types`, `system_settings`, `ticket_statuses`, via `HasData` |
| Migrations | per module, history in `<schema>.__EFMigrationsHistory` |

## Change log

| Date | Revision | What changed | Why |
|---|---|---|---|
| 2026-12-01 | 3 | New `platform.attachments` (section 3). `support.ticket_attachments` became a link table `(ticket_id, attachment_id)`; its file columns moved to `platform.attachments` (`storage_key` → `storage_path`). Logical links added to the architecture diagram (section 1). Conventions: attachment hash location and soft delete. | One general, reusable attachments table. Other modules add their own link table. No cross-schema FK, so Support checks the file through `IAttachmentDirectory` in `Platform.Contracts`. Full details: [docs/db-final/db-final-design.md](docs/db-final/db-final-design.md) section 14. |

> **بالمصري:** ضفنا جدول عام للفايلات في Platform، و`ticket_attachments` بقى جدول ربط. كده أي موديول بعد كده يقدر يستخدم نفس الجدول من غير ما نكرر بيانات الفايل.
