# ilmi database: table and column reference

**What this is:** a plain-language explanation of every table and every column in the approved design ([db-final-design.md](db-final-design.md)). It is written for developers who are new to the project.
**What this is not:** a new design. If this file and `db-final-design.md` disagree, `db-final-design.md` wins. Where the design leaves a type open (some Cms columns), this file says **"type not fixed"** and gives the proposed type.
**Scope:** 43 tables in 6 modules (design revision 3, 2026-12-01: new `platform.attachments`, `support.ticket_attachments` became a link table; see section 8), listed in build order. Users & Identity uses ASP.NET Core Identity in a hybrid form (confirmed 2026-11-26, see [db-identity-reuse-analysis.md](db-identity-reuse-analysis.md)): sections 2.1, 2.10 and 2.11 describe the Identity-based tables, and 2.17 lists the Identity tables that stay empty in Phase 1.

---

## 0. How to read this document

### 0.1 Words used in the tables

| Term | Meaning |
|---|---|
| **PK** | Primary key: the column (or columns) that identifies one row. |
| **FK** | Foreign key: a column that must match a row in another table. The database enforces it. FKs exist **only inside one module**. |
| **logical →** | A reference to a table in **another module**. It stores the other row's Id but has **no FK**. The application checks that the row exists, using the other module's `Contracts`. |
| **UQ** | Unique: no two rows may have the same value. A *filtered* UQ applies only to rows that match a condition (for example only active rows). |
| **CHECK** | A rule the database checks on every insert and update (for example "value must be `Web` or `Mobile`"). |
| **IX** | A normal index, used to make a query fast. |
| **default** | The value SQL Server uses when the insert does not provide one. |
| **computed PERSISTED** | SQL Server calculates the value from other columns and stores it, so it can be indexed. Nobody writes it. |
| **Null?** | `yes` = the column may be empty (NULL). `no` = always filled. |

### 0.2 Columns that appear in many tables

These columns are explained once here. In each table below they are listed again with a short reminder.

| Column | Type | What it is for | Who sets it |
|---|---|---|---|
| `id` | `uniqueidentifier`, `bigint IDENTITY` or `smallint` | Row identifier. Business entities use a GUID that **the application** generates (sequential, so inserts stay fast). High-volume logs use an auto-increment `bigint`. Small lookup lists use a `smallint` plus a readable `code`. | The application (GUID), SQL Server (IDENTITY), or the seed (lookups) |
| `created_at` | `datetime2(3)` | When the row was inserted, in UTC. Default `SYSUTCDATETIME()`. | The EF Core audit interceptor (the default is a safety net) |
| `updated_at` | `datetime2(3)` | When the row last changed, in UTC. | The EF Core audit interceptor on every save |
| `created_by_user_id` / `updated_by_user_id` | `uniqueidentifier` | Which user created or last changed the row. **NULL means the system did it** (a background job, or self-registration before a user exists). | The audit interceptor, from the signed-in user |
| `row_version` | `rowversion` | Optimistic concurrency. SQL Server changes it on every update. If two people edit the same row, the second save fails instead of silently overwriting the first. | SQL Server (automatic) |
| `sort_order` | `smallint` | Order in which a lookup list is shown in dropdowns. | Seed data |
| `is_active` | `bit` | Hides a lookup value from new choices without deleting it (old rows may still point to it). | Seed data or an admin |
| `name_en` / `name_ar` | `nvarchar(100)` | Display name in English and Arabic. | Seed data |

### 0.3 General rules that explain many design choices

* **Enum columns** are `varchar` with a CHECK listing the allowed values. The values are written exactly like the C# enum members (PascalCase, for example `PendingActivation`). EF Core stores the enum as text.
* **All times are UTC** `datetime2(3)` (millisecond precision). Dates of birth are `date` (no time).
* **Secrets are never stored in clear text**: passwords are hashed, OTP codes and refresh tokens are stored as SHA-256/HMAC (`binary(32)`), and temporary form data is encrypted (`varbinary(max)`).
* **Nothing is hard-deleted** for users in Phase 1. Rows are deactivated, revoked or soft-deleted instead.
* **`nvarchar`** is used for anything a person types or anything in Arabic. **`varchar`** is used for codes, hashes and ASCII-only values.

---

## 1. Module Platform (schema `platform`), 3 tables

Shared configuration, reference data and the shared file catalogue. Platform depends on no other module, which is why it is built first.

### 1.1 `platform.system_settings`

**Purpose:** a key/value store for numbers and switches that the business may change without a new release: OTP expiry, lock times, session lifetime, job intervals, attachment limits. Every module reads it through `Platform.Contracts` (`ISystemSettings`). It is needed by registration, login, OTP, Add Dependent, Contact Us and the background jobs.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `setting_key` | `varchar(100)` | no | **PK** | The setting's name, for example `otp.expiry_seconds`. Dotted names group related settings. It is not called `key` because `KEY` is a reserved word in SQL Server. Code uses constants (`SettingKeys`) instead of typing the string. |
| `setting_value` | `nvarchar(500)` | no | | The value, always stored as text (for example `"180"`, `"true"`). The reader converts it using `value_type`. |
| `value_type` | `varchar(10)` | no | CHECK `Int, Duration, Bool, String` | Tells the reader how to parse the value. `Duration` is a whole number of seconds or minutes, as the key name says. A wrong value (for example `"abc"` for an `Int`) is rejected by the domain before saving. |
| `description` | `nvarchar(500)` | yes | | Human explanation for admins ("How long an OTP code is valid"). Optional. |
| `created_at` | `datetime2(3)` | no | default `SYSUTCDATETIME()` | Audit, see 0.2. |
| `updated_at` | `datetime2(3)` | no | default `SYSUTCDATETIME()` | Audit, see 0.2. Shows when a value last changed. |
| `updated_by_user_id` | `uniqueidentifier` | yes | **logical →** `users.users.id` | Which admin changed the value. NULL when the value came from the seed. There is no `created_by_user_id` because settings are created by the seed only. |
| `row_version` | `rowversion` | no | | Concurrency, see 0.2. Two admins cannot overwrite each other's change. |

**Relationships:** none inside the module. One logical reference to Users & Identity (`updated_by_user_id`).
**Indexes:** only the PK. The table is tiny (about 20 rows) and is read by key.

### 1.2 `platform.country_calling_codes`

**Purpose:** the 63 countries from the SRS list DDL03, with their international calling code and the allowed length of a national mobile number. It feeds the country dropdown on registration and Contact Us, and validates mobile numbers (GSR017).

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `smallint` | no | **PK** (not auto-generated) | Fixed number assigned in the seed (Saudi Arabia = 1). Other modules store this id, so **it must never change** after seeding. |
| `name_en` | `nvarchar(100)` | no | **UQ** | Country name in English, for the dropdown. Unique so the list has no duplicates. |
| `name_ar` | `nvarchar(100)` | no | | Country name in Arabic. |
| `calling_code` | `varchar(5)` | no | | For example `+966`. **Not unique**: the USA and Canada both use `+1`. |
| `min_length` | `tinyint` | no | CHECK `min_length <= max_length` | Shortest allowed national number (without the calling code). |
| `max_length` | `tinyint` | no | | Longest allowed national number. Together these two validate what the user types. |
| `example` | `varchar(20)` | yes | | A sample number to show as a placeholder in the form. Optional. |
| `is_default` | `bit` | no | filtered **UQ** `WHERE is_default = 1` | Marks the country pre-selected in the dropdown (Saudi Arabia). The filtered unique index allows **only one** default row. |
| `sort_order` | `smallint` | no | | Display order in the dropdown. |
| `is_active` | `bit` | no | | Hides a country from new forms without breaking existing rows that use it. |

**Relationships:** none inside the module. Referenced **logically** by `users.external_user_profiles.mobile_country_id` and `support.support_tickets.mobile_country_id`.
**Indexes:** UQ `name_en`; filtered UQ on `is_default` (only one default).

### 1.3 `platform.attachments` (new in revision 3)

**Purpose:** one row per file uploaded by anyone, for any module. The file itself is in object storage; this table stores what we know about it. A module that owns files (today only Support) links to these rows through its **own link table**, for example `support.ticket_attachments` (6.4).

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Attachment id, generated by the application (0.2). Link tables in other modules store it. |
| `original_file_name` | `nvarchar(255)` | no | | The file name as the user uploaded it, for display and download. Never used as a path. |
| `stored_file_name` | `nvarchar(255)` | no | | The safe name the application gave the file in storage (GUID + extension), so two uploads called `cv.pdf` never clash. |
| `file_extension` | `varchar(10)` | no | | Lower case, without the dot (`pdf`). Which extensions are allowed is decided by each module, not by this table. |
| `content_type` | `varchar(150)` | no | | MIME type (for example `application/pdf`), for correct download. |
| `size_bytes` | `bigint` | no | CHECK `> 0` | File size. The maximum is each module's rule (Support: 3 MB). |
| `storage_path` | `nvarchar(500)` | no | **UQ** | Where the file is in object storage. Unique: two rows never point at the same file. |
| `sha256` | `binary(32)` | yes | filtered IX where not NULL | Optional content hash, for integrity checks and finding duplicates. |
| `uploaded_by_user_id` | `uniqueidentifier` | yes | **logical →** `users.users.id` | Who uploaded it. NULL for a guest (Contact Us allows guests) or the system. |
| `uploaded_at` | `datetime2(3)` | no | default `SYSUTCDATETIME()` | Upload time, UTC. Plays the role of `created_at`. |
| `is_deleted` | `bit` | no | default `0` | Soft delete: the row stays, the file is hidden and later removed from storage by a job. |
| `deleted_at` | `datetime2(3)` | yes | CHECK: set when and only when `is_deleted = 1` | When it was soft-deleted. |
| `deleted_by_user_id` | `uniqueidentifier` | yes | **logical →** `users.users.id` | Who deleted it. NULL when the system did it. |

**Relationships:** none inside the module (no FK at all). Referenced **logically** by `support.ticket_attachments.attachment_id`, and by any future module link table.
**Indexes:** UQ `storage_path`; IX `(uploaded_by_user_id, uploaded_at DESC)`; filtered IX `(sha256) WHERE sha256 IS NOT NULL`; filtered IX `(deleted_at) WHERE is_deleted = 1` (clean-up job).
**Contracts:** `Platform.Contracts` exposes `IAttachmentDirectory` so other modules can check that an attachment exists and is not deleted (there is no FK to do it for them).

**بالمصري، عمود عمود:**
- **الجدول نفسه:** "كتالوج" لكل الفايلات اللي اترفعت على السيستم. الفايل الحقيقي مش في الداتابيز، هنا بس بياناته.
- `id`: رقم الفايل. أي جدول ربط في موديول تاني بيحتفظ بيه.
- `original_file_name`: الاسم اللي اليوزر رفع بيه الفايل، بنعرضه وقت التحميل بس.
- `stored_file_name`: الاسم اللي إحنا ادّيناه للفايل في الـ storage، عشان لو اتنين رفعوا `cv.pdf` الأسامي متخبطش في بعض.
- `file_extension`: الامتداد (زي `pdf`) من غير نقطة. كل موديول بيحدد الامتدادات المسموحة عنده.
- `content_type`: نوع الفايل (MIME)، عشان المتصفح يفتحه أو ينزّله صح.
- `size_bytes`: الحجم بالبايت، ولازم يبقى أكبر من صفر. الحد الأقصى بيحدده كل موديول.
- `storage_path`: مكان الفايل في الـ storage، ومينفعش صفين يشاوروا على نفس المكان.
- `sha256`: "بصمة" للفايل، اختيارية، بنستخدمها عشان نتأكد إن الفايل متغيّرش أو نلاقي فايلات متكررة.
- `uploaded_by_user_id`: مين رفع الفايل. NULL لو ضيف. مفيش عليه FK لإن `users` في schema تانية.
- `uploaded_at`: إمتى اترفع (UTC).
- `is_deleted` و`deleted_at` و`deleted_by_user_id`: الـ soft delete. بنعلّم الفايل إنه اتمسح، إمتى، ومين اللي مسحه، من غير ما نشيل الصف.

---

## 2. Module Users & Identity (schema `users`), 20 tables

7 tables come from **ASP.NET Core Identity** (renamed to snake_case, Guid keys, in schema `users`): `users`, `user_logins`, `roles`, `user_roles`, `role_claims`, `user_claims`, `user_tokens`. The other 13 are custom. Identity's code (`UserManager`) reads and writes the Identity tables; our code adds the business columns.

Everything about a person and how they sign in: accounts, profiles, Rules, special needs, preferences, password, Google/Apple login, OTP, lockouts, sessions, Quick Login and the login log (UC002-UC008).

Three ideas must never be mixed:

| Concept | Values | Where it lives |
|---|---|---|
| **UserType** | `External` (public app users), `Internal` (staff) | `users.user_type`; also `rules.user_type` (whom a Rule is for) |
| **LifeStage** (age group) | `Child` 6-12, `Teen` 13-16, `Adult` 17+ | `external_user_profiles.life_stage` |
| **Rule** (business role) | `Child`, `Teen`, `Adult`, `Parent`, `RegistrationOfficer` | `user_rule_assignments` → `rules` |

Until the 2026-11-28 amendment these were called UserKind (`user_kind`) and UserType (`user_type`, the age group). Older notes may still use those names.

### 2.1 `users.users`

**Purpose:** one row per account, for both External and Internal users. It is **ASP.NET Core Identity's user table** (`AspNetUsers`, mapped by `ApplicationUser : IdentityUser<Guid>`), renamed to snake_case, with our business columns added. It holds what every account has: email (the login identifier), password, lockout, name, status. Every other module points here by `users.id`. Used by all registration and login use cases.

Columns marked *(Identity)* are defined and maintained by ASP.NET Core Identity; the others are ours.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | *(Identity)* The user's id, generated by the application. This is the id other modules store as `user_id`. |
| `user_name` | `nvarchar(256)` | no | | *(Identity)* Identity requires a user name. We always set it **equal to the email**, because users log in by email only. |
| `normalized_user_name` | `nvarchar(256)` | no | **UQ** | *(Identity)* Upper-case copy of `user_name`, used by Identity for lookups. |
| `email` | `nvarchar(256)` | no | | *(Identity)* The **only** login identifier (C6). Configured NOT NULL. |
| `normalized_email` | `nvarchar(256)` | no | **UQ** | *(Identity)* Upper-case copy of the email. The unique index here makes `A@x.com` and `a@x.com` the same account. |
| `email_confirmed` | `bit` | no | | *(Identity)* Yes/no: the user proved they own the email. Set together with `email_verified_at`. |
| `email_verified_at` | `datetime2(3)` | yes | | When the user proved they own this email by entering an OTP sent to it. NULL means not verified yet (for example an internal account created by staff). Kept because Identity only stores yes/no. |
| `password_hash` | `nvarchar(max)` | yes | | *(Identity)* The password after Identity's slow, salted hash (PBKDF2). **NULL means the account has no password** and signs in only with Google/Apple (C4). |
| `password_changed_at` | `datetime2(3)` | yes | | When the password was last set. NULL for social-only accounts. |
| `security_stamp` | `nvarchar(max)` | yes | | *(Identity)* A random value Identity changes when security data changes (for example a new password). Sessions created before the change can be rejected. |
| `concurrency_stamp` | `nvarchar(max)` | yes | | *(Identity)* Identity's own concurrency check (a random value changed on each update). |
| `phone_number` | `nvarchar(max)` | yes | | *(Identity)* **Not used.** The mobile number lives in `external_user_profiles` (it needs a country and global uniqueness). Always NULL. |
| `phone_number_confirmed` | `bit` | no | | *(Identity)* Not used; always 0. |
| `two_factor_enabled` | `bit` | no | | *(Identity)* Not used (our email OTP is a separate mechanism); always 0. |
| `lockout_end` | `datetimeoffset` | yes | | *(Identity)* The account cannot log in with a password before this time (`login.lock_minutes`, 10). NULL = not locked. `datetimeoffset` is Identity's type, an accepted exception to the `datetime2(3)` rule. |
| `lockout_enabled` | `bit` | no | | *(Identity)* Whether lockout applies to this account. Always 1. |
| `access_failed_count` | `int` | no | | *(Identity)* Wrong passwords in a row. Reset after a successful login. At `login.max_failures` (5), `lockout_end` is set. Only passwords; wrong OTP codes are counted in `verification_lockouts`. |
| `user_type` | `varchar(8)` | no | CHECK `External, Internal` | Says whether this is a public user or staff. Only `External` users may have an `external_user_profiles` row; the application checks this (see 2.2). Renamed from `user_kind` on 2026-11-28. |
| `first_name` | `nvarchar(250)` | no | CHECK Arabic/English letters and spaces only | First name (G13). The CHECK blocks digits and symbols. |
| `last_name` | `nvarchar(250)` | no | same CHECK | Last name. |
| `account_status` | `varchar(17)` | no | CHECK `Active, PendingActivation, Deactivated`; default `Active` | Life-cycle state. `PendingActivation` is used for a dependent account created by a Parent: it must be activated within 10 minutes. `Deactivated` blocks the account permanently. |
| `is_active` | `bit` | no | default `1` | Administrative on/off switch, separate from the life cycle (for example staff can block access temporarily). Sign-in is allowed only when `is_active = 1` **and** `account_status = 'Active'`. |
| `activation_expires_at` | `datetime2(3)` | yes | CHECK: required when `account_status = 'PendingActivation'` | Deadline to activate a pending account. NULL for every other status. A background job deactivates or removes expired pending accounts. |
| `created_at` | `datetime2(3)` | no | default | Audit (0.2). Registration time. |
| `updated_at` | `datetime2(3)` | no | default | Audit (0.2). |
| `created_by_user_id` | `uniqueidentifier` | yes | **FK → users.id** (self), RESTRICT | Who created the account. NULL for self-registration. Filled with the Parent's id when a Parent creates a dependent, or the staff member's id for internal accounts. |
| `updated_by_user_id` | `uniqueidentifier` | yes | **FK → users.id** (self), RESTRICT | Who last changed the row (the user, their guardian, or staff). |
| `row_version` | `rowversion` | no | | Concurrency (0.2). For example a guardian and the user editing at the same time. Kept next to Identity's `concurrency_stamp` for consistency with the other tables. |

**Relationships:** self-references for the two audit columns. Parent table of every other table in this module.
**Indexes:** UQ `normalized_email`; UQ `normalized_user_name`; filtered IX `(activation_expires_at) WHERE account_status = 'PendingActivation'` so the expiry job finds pending accounts quickly.

### 2.2 `users.external_user_profiles`

**Purpose:** extra details that **only External users** have: date of birth, age group, mobile, QR code, avatar, accepted terms. One row per External user (1 to 0..1). Needed by registration (UC002/UC003), profile (UC006/UC007), Family linking by QR code, and the daily age job.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | no | **PK**, FK → `users.id` | Same id as the account. Using it as the PK makes the relationship 1 to 1. The account must have `users.user_type = 'External'`: the application checks this when it creates the profile, and the integrity job reports violations. (Until 2026-11-28 a `user_kind` column plus a composite FK enforced this in the database; that column was removed.) |
| `date_of_birth` | `date` | no | | Used to compute the age group. The application rejects future dates (ERR017). |
| `teen_from_date` | `date` | no | **computed PERSISTED** from `date_of_birth` | The day the user turns 13. SQL Server calculates it. Someone born on 29 February becomes a Teen on 1 March in non-leap years (C1). Stored so the age job can use an index. |
| `adult_from_date` | `date` | no | computed PERSISTED | The day the user turns 17, same rule. |
| `gender` | `varchar(6)` | yes | CHECK `Male, Female` | Optional. NULL when the user did not answer. |
| `life_stage` | `varchar(5)` | no | CHECK `Child, Teen, Adult` | Current age group (renamed from `user_type` on 2026-11-28). Set at registration from the date of birth, then updated by the daily age job when `teen_from_date` or `adult_from_date` is reached. |
| `mobile_country_id` | `smallint` | no | **logical →** `platform.country_calling_codes.id` | Which country the mobile number belongs to. No FK because Platform is another module. |
| `mobile_national_number` | `varchar(15)` | no | CHECK digits only | The number without the calling code, exactly as typed (digits only). Its length is checked against the country's `min_length`/`max_length` by the application. |
| `mobile_e164` | `varchar(16)` | no | **UQ** | The full international number, for example `+966501234567`. The application builds it from the two previous columns. It is **unique across all accounts**, children included (C5). Comparing this column avoids problems with `+1` being shared by two countries. |
| `qr_code` | `char(10)`, collation `Latin1_General_100_BIN2` | no | **UQ**; CHECK uppercase letters and digits only | A personal code shown as a QR code. A guardian scans it (or types it) to link a dependent. The binary collation makes the comparison exact and case-sensitive. |
| `avatar_id` | `smallint` | yes | FK → `avatars.id` | The avatar picture the user chose. NULL = no avatar chosen. |
| `terms_version` | `varchar(20)` | no | | Which version of the terms and conditions was accepted (G15). When the terms change, the app can ask users to accept again. |
| `terms_accepted_at` | `datetime2(3)` | no | | When the terms were accepted. |
| `terms_accepted_by_user_id` | `uniqueidentifier` | no | FK → `users.id` | Who accepted: the user themself, or the Parent who created the dependent. |
| `created_at` | `datetime2(3)` | no | default | Audit (0.2). |
| `updated_at` | `datetime2(3)` | no | default | Audit (0.2). |
| `row_version` | `rowversion` | no | | Concurrency (0.2). A guardian and a teen may edit the same profile. |

"Has special needs" is **not a column**: it is true when the user has at least one row in `user_accessibility_needs`. The consent to share those needs with ilmi staff is `user_settings.notify_ilmi_special_needs` (2.6); it was on this table until 2026-11-28.
**Relationships:** FK to `users` (`user_id`), FK to `avatars`, FK to `users` for `terms_accepted_by_user_id`. Logical reference to Platform countries. Parent of `user_accessibility_needs`.
**Indexes:** UQ `mobile_e164` (one account per mobile); UQ `qr_code`; IX `(life_stage, teen_from_date)` and IX `(life_stage, adult_from_date)` so the daily job can find "Children who turn 13 today" and "Teens who turn 17 today" fast; IX `(avatar_id)` (supports the FK).

### 2.3 `users.avatars`

**Purpose:** the fixed list of avatar pictures a user can pick on registration or in the profile. The list is not in the SRS yet, so the table may ship empty.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `smallint` | no | **PK** | Fixed id from the seed. Stored in `external_user_profiles.avatar_id`. |
| `code` | `varchar(40)` | no | **UQ** | Stable readable key (for example `FOX`), used by code and the apps instead of the number. |
| `name_en` | `nvarchar(100)` | no | | English label (for accessibility, for example screen readers). |
| `name_ar` | `nvarchar(100)` | yes | | Arabic label. Nullable because the Arabic names were not provided (Q25). |
| `image_key` | `nvarchar(250)` | no | | Name or path of the image file in the app's static assets. The database does not store the image itself. |
| `sort_order` | `smallint` | no | | Display order (0.2). |
| `is_active` | `bit` | no | | Hide an avatar from new choices without breaking users who already picked it (0.2). |

**Relationships:** referenced by `external_user_profiles.avatar_id`. **Indexes:** UQ `code`.

### 2.4 `users.disability_types`

**Purpose:** the 4 types of special needs from SRS list DDL02 (for example "Unable to walk"). Users pick from it in the "special needs" part of registration and profile.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `smallint` | no | **PK** | Fixed id from the seed. |
| `code` | `varchar(40)` | no | **UQ** | Stable readable key, for example `UnableToWalk`. |
| `name_en` | `nvarchar(100)` | no | | English label. |
| `name_ar` | `nvarchar(100)` | no | | Arabic label (provided by the SRS). |
| `sort_order` | `smallint` | no | | Display order. |
| `is_active` | `bit` | no | | Hide a type without deleting it. |

**Relationships:** referenced by `user_accessibility_needs.disability_type_id`. **Indexes:** UQ `code`.

### 2.5 `users.user_accessibility_needs`

**Purpose:** which special needs a user declared. A user can have several, so this is a many-to-many link between profiles and disability types. Used by registration and profile, and by staff who prepare visit assistance.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | no | **PK part 1**, FK → `external_user_profiles.user_id`, **CASCADE** | The user. CASCADE: these rows belong to the profile and have no meaning without it. |
| `disability_type_id` | `smallint` | no | **PK part 2**, FK → `disability_types.id`, RESTRICT | The declared need. RESTRICT: a type in use cannot be deleted. The two-column PK stops the same need being added twice. |
| `created_at` | `datetime2(3)` | no | default | When the need was declared. There is no `updated_at`: a row is either present or removed, never edited. |

This table is **not** about the app's accessibility display modes (high contrast, large text). Those are a frontend setting and are not stored.
**Indexes:** IX `(disability_type_id)` for "all users with need X" and for the FK.

### 2.6 `users.user_settings`

**Purpose:** personal preferences and consents for every user (External and Internal): app language, email opt-ins and the special-needs consent. Used by the Settings screen, by Notifications to decide whether a marketing email may be sent, and by staff tools to know whether they may see a visitor's special needs. One row per user at most (1 to 0..1, keyed by `user_id`); a missing row means all defaults.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | no | **PK**, FK → `users.id` | One settings row per user. |
| `language` | `char(2)` | no | CHECK `ar, en` | Preferred language for the app and for emails. |
| `marketing_emails_opt_in` | `bit` | no | default `0` | The user agreed to receive marketing emails (G14). Off by default. |
| `newsletter_opt_in` | `bit` | no | default `0` | The user agreed to receive the newsletter (G14). Off by default. |
| `notify_ilmi_special_needs` | `bit` | no | default `0` | The user agreed that ilmi staff may be told about their declared special needs (for assistance during a visit). Moved here from `external_user_profiles` on 2026-11-28. Only External users declare needs, so it stays `0` for Internal users. |
| `created_at` | `datetime2(3)` | no | default | Audit (0.2). |
| `updated_at` | `datetime2(3)` | no | default | Audit (0.2). |
| `row_version` | `rowversion` | no | | Concurrency (0.2). |

Account and security emails (OTP, password) are always sent, whatever these flags say. The template's `category` in Notifications decides that.
**Indexes:** only the PK.

### 2.7 `users.rules`

**Purpose:** the list of business Rules: `Child`, `Teen`, `Adult`, `Parent`, `RegistrationOfficer`. A Rule decides what a user may do in the app (for example a Parent can manage dependents). These are **not** security roles.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `smallint` | no | **PK** | Fixed id from the seed. |
| `code` | `varchar(30)` | no | **UQ** | Stable key used by code: `Child`, `Teen`, `Adult`, `Parent`, `RegistrationOfficer`. |
| `name_en` | `nvarchar(100)` | no | | English display name. |
| `name_ar` | `nvarchar(100)` | yes | | Arabic display name (proposed names were confirmed; nullable in the design because they were missing at first). |
| `user_type` | `varchar(8)` | no | CHECK `External, Internal` | Which kind of user the Rule is for: `Internal` for RegistrationOfficer, `External` for the others. The application only assigns a Rule to a user with the same `users.user_type`. Added 2026-11-28. |
| `is_age_based` | `bit` | no | | `1` for Child, Teen and Adult: the age job may change these automatically. `0` for Parent and RegistrationOfficer, which are given by an action, not by age. |
| `age_from` | `tinyint` | yes | `CK_rules_age_range` | Youngest age (in whole years, inclusive) for this Rule. Required when `is_age_based = 1`, must be NULL when it is `0`. Added 2026-11-28. |
| `age_to` | `tinyint` | yes | `CK_rules_age_range` | Oldest age (inclusive). Same rule as `age_from`, and `age_from <= age_to`. Adult uses `120` to mean "no upper limit". Added 2026-11-28. |
| `sort_order` | `smallint` | no | | Display order. |
| `is_active` | `bit` | no | | Disable a Rule without deleting it. |

**Constraint `CK_rules_age_range`:** `(is_age_based = 1 AND age_from IS NOT NULL AND age_to IS NOT NULL AND age_from <= age_to) OR (is_age_based = 0 AND age_from IS NULL AND age_to IS NULL)`. So an age-based Rule always has both ages, and an action-based Rule never has any.
The ages must match the 13 and 17 used by `teen_from_date` / `adult_from_date` in 2.2; change both together.
**Relationships:** referenced by `user_rule_assignments.rule_id` and the two rule columns of `user_rule_history`. **Indexes:** UQ `code`.
These are business Rules, not ASP.NET Core Identity roles: they never go into `roles` / `user_roles` (2.17).

### 2.8 `users.user_rule_assignments`

**Purpose:** the **current** Rule of each user (one per user). For example an Adult who adds a dependent gets the `Parent` Rule, and goes back to `Adult` when the last dependent is unlinked.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `user_id` | `uniqueidentifier` | no | **PK**, FK → `users.id` | The user. Being the PK enforces **one current Rule per user**. If several Rules are allowed later (Q17), the PK becomes `(user_id, rule_id)` in one migration. |
| `rule_id` | `smallint` | no | FK → `rules.id` | The current Rule. |
| `assigned_at` | `datetime2(3)` | no | | When this Rule was given. |
| `assigned_by_user_id` | `uniqueidentifier` | yes | FK → `users.id` | Who gave it. NULL means the system (registration, the age job, the Family module). |

Every change here also writes a row to `user_rule_history`.
**Indexes:** IX `(rule_id)` for "all Parents" type queries.

### 2.9 `users.user_rule_history`

**Purpose:** an append-only log of every Rule change, with the reason. It answers "why is this user a Parent?" and supports audits. Rows are never updated or deleted.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `bigint IDENTITY` | no | **PK** | Auto-increment, because this is a growing log. |
| `user_id` | `uniqueidentifier` | no | FK → `users.id` | Whose Rule changed. |
| `from_rule_id` | `smallint` | yes | FK → `rules.id` | The previous Rule. NULL for the first assignment at registration. |
| `to_rule_id` | `smallint` | no | FK → `rules.id` | The new Rule. |
| `reason` | `varchar(30)` | no | CHECK `Registered, DependentAdded, LastDependentUnlinked, AgeTransition, OfficerAssigned, OfficerRemoved` | Why it changed: registration, first dependent added (→ Parent), last dependent removed (Parent → Adult), birthday (Child → Teen → Adult), or staff assigning/removing the officer Rule. |
| `related_family_link_id` | `uniqueidentifier` | yes | **logical →** `family.family_links.id` | For `DependentAdded` / `LastDependentUnlinked`: which family link caused the change. NULL for other reasons. No FK because Family is another module. |
| `changed_at` | `datetime2(3)` | no | | When the change happened. |
| `changed_by_user_id` | `uniqueidentifier` | yes | FK → `users.id` | Who caused it. NULL = the system. |

**Indexes:** IX `(user_id, changed_at DESC)` to show a user's history, newest first.

### 2.10 ~~`users.user_credentials`~~ (removed in revision 2)

Revision 1 kept the password in a separate table. With ASP.NET Core Identity the password and its lockout counters are columns of `users.users` (section 2.1):

| Revision 1 column | Now |
|---|---|
| `password_hash` | `users.password_hash` (NULL = social-only account) |
| `password_changed_at` | `users.password_changed_at` |
| `failed_login_count` | `users.access_failed_count` |
| `locked_until` | `users.lockout_end` |
| `row_version`, `created_at`, `updated_at` | the user row's own columns |

### 2.11 `users.user_logins` (from ASP.NET Core Identity; replaces `external_logins`)

**Purpose:** links an account to a Google or Apple identity, for "Sign in with Google/Apple". It is Identity's `AspNetUserLogins` table (renamed), with four extra columns of ours. Each account can have **at most one** social identity (C4).

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `login_provider` | `nvarchar(128)` | no | **PK part 1**; CHECK `Google, Apple` | *(Identity)* Which provider. |
| `provider_key` | `nvarchar(128)` | no | **PK part 2** | *(Identity)* The provider's permanent user id (the `sub` claim). Used to find the account at login. Emails can change; this id does not. The two-column PK means one Google/Apple identity belongs to one account only. |
| `provider_display_name` | `nvarchar(max)` | yes | | *(Identity)* Optional label for the provider. Not used. |
| `user_id` | `uniqueidentifier` | no | FK → `users.id` (RESTRICT), **UQ** | *(Identity, plus our unique index)* The account. Unique, so one account has one social identity only. |
| `provider_email` | `nvarchar(254)` | no | | The email the provider returned. Used to detect "an account with this email already exists" (SocialEmailExists). |
| `is_private_relay` | `bit` | no | | `1` when Apple gave a hidden relay address instead of the real one. Such an address must not be matched to an existing account by email. |
| `created_at` | `datetime2(3)` | no | default | When the identity was linked. |
| `last_used_at` | `datetime2(3)` | yes | | Last successful login with this provider. NULL until first use after linking. |

The last four columns (`provider_email`, `is_private_relay`, `created_at`, `last_used_at`) are ours, added through a custom Identity login class.
**Indexes:** PK `(login_provider, provider_key)` (one account per Google/Apple identity); UQ `(user_id)` (one identity per account).

### 2.12 `users.otp_challenges`

**Purpose:** each one-time code sent by email: on registration, every login, password reset, dependent creation and email change. It also keeps the form data of a registration **before** the account exists (encrypted), so the account is created only after the code is correct.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Challenge id. The app returns it to the client, which sends it back with the code. |
| `purpose` | `varchar(25)` | no | CHECK `Registration, Login, PasswordReset, DependentCreation, EmailChange` | What the code is for. A code for one purpose cannot be used for another. |
| `target_email` | `nvarchar(254)` | no | | Where the code was sent. For `EmailChange` it is the **new** address; for `DependentCreation` it is the child's address. |
| `user_id` | `uniqueidentifier` | yes | FK → `users.id` | The account concerned. NULL for `Registration` (the account does not exist yet). |
| `initiated_by_user_id` | `uniqueidentifier` | yes | FK → `users.id` | The Parent who started a `DependentCreation` and will type the code. NULL otherwise. |
| `code_hash` | `binary(32)` | no | | HMAC-SHA-256 of the code. The code itself is never stored, so a database leak does not reveal valid codes. |
| `expires_at` | `datetime2(3)` | no | | Code expiry (`otp.expiry_seconds`, 180 s). |
| `attempt_count` | `tinyint` | no | default `0` | Wrong codes typed for this challenge. |
| `resend_count` | `tinyint` | no | default `0` | How many times the user asked to resend. Limited by `otp.max_resends`. |
| `consumed_at` | `datetime2(3)` | yes | | When the code was used successfully. A consumed code cannot be used again (single use). NULL = not used yet. |
| `pending_payload` | `varbinary(max)` | yes | | **Encrypted** form data waiting for the code (for example the registration form). Cleared once used. NULL when there is nothing to keep. |
| `created_at` | `datetime2(3)` | no | default | When the code was sent. |

**Indexes:** IX `(target_email, purpose, created_at DESC)` to find the latest challenge for an address; IX `(expires_at)` for the clean-up job; IX `(user_id)` for the FK.

### 2.13 `users.verification_lockouts`

**Purpose:** counts failed verification attempts and locks further attempts for a while. Two kinds: wrong OTP codes for an email address, and wrong attempts in Add Dependent for a Parent. **It deliberately has no FK**, because an email may not belong to any account yet.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `scope` | `varchar(20)` | no | **PK part 1**; CHECK `OtpEmail, AddDependent` | What is being limited. **All OTP purposes share one `OtpEmail` counter** (C2), so a user cannot get around a lock by switching from login to password reset. |
| `scope_key` | `varchar(64)` | no | **PK part 2** | Who is limited: the hex SHA-256 of the normalised email (for `OtpEmail`) or of the Parent's user id (for `AddDependent`). Hashing avoids storing email addresses in clear in this table. |
| `failed_count` | `tinyint` | no | | Failures in a row. Reset after a success or when the lock expires. |
| `last_failed_at` | `datetime2(3)` | yes | | Time of the last failure. NULL if none yet. |
| `locked_until` | `datetime2(3)` | yes | | Blocked until this time (`otp.lock_minutes` or `add_dependent.lock_minutes`, 10). NULL = not locked. |
| `updated_at` | `datetime2(3)` | no | | Last change. Used to clean up old rows. |

**Indexes:** IX `(locked_until)` for the clean-up job.

### 2.14 `users.user_sessions`

**Purpose:** one row per signed-in device or browser. It stores a hash of the refresh token so the app can keep the user signed in, show active sessions, and log out one device or all devices. Used by login, logout, token refresh and password change.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Session id (also placed in the access token). |
| `user_id` | `uniqueidentifier` | no | FK → `users.id` | Whose session. |
| `client_type` | `varchar(6)` | no | CHECK `Web, Mobile` | Which client. Each has its own timeout setting. |
| `device_id` | `varchar(100)` | yes | | The mobile device id. NULL for web. |
| `refresh_token_hash` | `binary(32)` | no | **UQ** | SHA-256 of the refresh token. The token itself stays only on the device. On refresh the app hashes what it receives and looks it up. |
| `issued_at` | `datetime2(3)` | no | | When the session started. |
| `last_used_at` | `datetime2(3)` | no | | Last refresh. Used for the sliding expiry. |
| `expires_at` | `datetime2(3)` | no | | `last_used_at` + `session.web_timeout_seconds` or `session.mobile_timeout_seconds` (default one year). It moves forward on each use (sliding, C3). |
| `revoked_at` | `datetime2(3)` | yes | | When the session was ended. NULL = still valid (if not expired). |
| `revoked_reason` | `varchar(30)` | yes | CHECK `UserLogout, PasswordChanged, SystemRevoked` | Why it ended. Filled together with `revoked_at`. |

**Indexes:** UQ `refresh_token_hash`; filtered IX `(user_id) WHERE revoked_at IS NULL` to list or revoke a user's active sessions; IX `(expires_at)` for clean-up.

### 2.15 `users.quick_login_registrations`

**Purpose:** "Quick Login" on mobile: after a normal login, the user can turn on fast login with the phone's PIN or biometrics. The phone creates a key pair; the server stores only the **public key**. Next time the phone signs a server challenge with the private key. Only one user per device at a time.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Registration id. |
| `user_id` | `uniqueidentifier` | no | FK → `users.id` | The user who enabled Quick Login. |
| `device_id` | `varchar(100)` | no | filtered **UQ** `WHERE is_enabled = 1` | The phone. Only one **enabled** registration per device, so a shared phone has one Quick Login user. Old disabled rows are kept. |
| `platform` | `varchar(7)` | no | CHECK `iOS, Android` | Phone platform. |
| `public_key` | `varbinary(512)` | no | | The device's public key (SubjectPublicKeyInfo format), used to verify signatures. **No PIN is stored** (G10); the PIN never leaves the phone. |
| `key_algorithm` | `varchar(10)` | no | | Signature algorithm, for example `ES256`. |
| `key_fingerprint` | `binary(32)` | no | **UQ** | SHA-256 of the public key. Stops the same key being registered twice. |
| `challenge_nonce` | `binary(32)` | yes | | The random value the phone must sign at the next Quick Login. One-time; cleared after use. NULL when no login is in progress. |
| `challenge_expires_at` | `datetime2(3)` | yes | | The nonce is only valid until this time. |
| `is_enabled` | `bit` | no | CHECK `(is_enabled = 1 AND revoked_at IS NULL) OR (is_enabled = 0 AND revoked_at IS NOT NULL)` | Is Quick Login on for this device and user. The CHECK keeps it consistent with `revoked_at`. |
| `enabled_at` | `datetime2(3)` | no | | When it was turned on. |
| `last_used_at` | `datetime2(3)` | yes | | Last successful Quick Login. NULL until first use. |
| `revoked_at` | `datetime2(3)` | yes | | When it was turned off. NULL while enabled. |
| `revoked_reason` | `varchar(25)` | yes | CHECK `UserDisabled, PasswordChanged, ReplacedByOtherUser, SystemRevoked` | Why it was turned off: by the user, after a password change, because another user enabled Quick Login on the same phone, or by the system. |

**Indexes:** filtered UQ `(device_id) WHERE is_enabled = 1`; UQ `key_fingerprint`; IX `(user_id)`.

### 2.16 `users.login_audit`

**Purpose:** an append-only log of every login attempt, successful or not. Used for security investigation and support ("why can't I log in?"). It can grow large, so it is purged after a retention period.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `bigint IDENTITY` | no | **PK** | Auto-increment log id. |
| `user_id` | `uniqueidentifier` | yes | FK → `users.id` | The account, if known. NULL when the email does not match any account. |
| `login_method` | `varchar(12)` | no | CHECK `PasswordOtp, Google, Apple, QuickLogin` | How the user tried to log in. |
| `outcome` | `varchar(30)` | no | CHECK `Success, InvalidCredentials, InvalidOtp, Locked, Inactive, SocialEmailExists, ...` (final list fixed in code review) | The result. Lets support see exactly why a login failed. |
| `email_masked` | `nvarchar(254)` | yes | | The email typed, partly hidden (for example `s***@gmail.com`), as the privacy requirements ask. NULL for Quick Login. |
| `client_type` | `varchar(6)` | no | CHECK `Web, Mobile` | Which client was used. |
| `device_id` | `varchar(100)` | yes | | Mobile device id. NULL for web. |
| `ip_address` | `varchar(45)` | yes | | Caller's IP address (45 characters fits IPv6). Nullable until the logging policy (Q16) says whether it may be stored. |
| `occurred_at` | `datetime2(3)` | no | | When the attempt happened. |

**Indexes:** IX `(user_id, occurred_at DESC)` for a user's login history; IX `(occurred_at)` for the retention purge.

### 2.17 Identity tables that stay empty in Phase 1

ASP.NET Core Identity's `IdentityDbContext` always creates these. They are renamed to snake_case, use Guid user/role ids and RESTRICT deletes. **Business Rules are never stored here**; Rules use `rules` / `user_rule_assignments`.

| Table | Column | Type | Null? | Key / constraint | Why it exists |
|---|---|---|---|---|---|
| `users.roles` (`AspNetRoles`) | `id` | `uniqueidentifier` | no | **PK** | Id of a future **security** role (for example a staff admin). |
| | `name` | `nvarchar(256)` | yes | | Role name. |
| | `normalized_name` | `nvarchar(256)` | yes | filtered **UQ** (`IS NOT NULL`) | Upper-case name for lookups; no duplicate roles. |
| | `concurrency_stamp` | `nvarchar(max)` | yes | | Identity's concurrency check. |
| `users.user_roles` (`AspNetUserRoles`) | `user_id` | `uniqueidentifier` | no | **PK part 1**, FK → `users.id` | Which user has the role. |
| | `role_id` | `uniqueidentifier` | no | **PK part 2**, FK → `roles.id`; IX | Which role. |
| `users.role_claims` (`AspNetRoleClaims`) | `id` | `int IDENTITY` | no | **PK** | Row id. |
| | `role_id` | `uniqueidentifier` | no | FK → `roles.id`; IX | The role. |
| | `claim_type` | `nvarchar(max)` | yes | | A permission name given to the role. |
| | `claim_value` | `nvarchar(max)` | yes | | Its value. |
| `users.user_claims` (`AspNetUserClaims`) | `id` | `int IDENTITY` | no | **PK** | Row id. |
| | `user_id` | `uniqueidentifier` | no | FK → `users.id`; IX | The user. |
| | `claim_type` | `nvarchar(max)` | yes | | Extra claim for one user. Unused in Phase 1. |
| | `claim_value` | `nvarchar(max)` | yes | | Its value. |
| `users.user_tokens` (`AspNetUserTokens`) | `user_id` | `uniqueidentifier` | no | **PK part 1**, FK → `users.id` | The user. |
| | `login_provider` | `nvarchar(128)` | no | **PK part 2** | Who issued the token. |
| | `name` | `nvarchar(128)` | no | **PK part 3** | Token name. |
| | `value` | `nvarchar(max)` | yes | | Token value. **Not used** for OTP codes or refresh tokens (those are in `otp_challenges` and `user_sessions`). |

---

## 3. Module Notifications (schema `notifications`), 4 tables

The in-app notification centre and the outbox that sends emails, SMS and push messages. Users & Identity and Family use it.

### 3.1 `notifications.notification_templates`

**Purpose:** the list of message types (MSG001-MSG005 from the SRS). It does not hold the texts (they are in application resource files); it holds the **behaviour**: is the message mandatory, does it appear in the in-app list.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `code` | `varchar(20)` | no | **PK** | The message code, for example `MSG001`. Code refers to it directly, so a readable PK is used instead of a number. |
| `category` | `varchar(12)` | no | CHECK `Account, Security, Marketing, Newsletter` | Decides whether user opt-outs apply. `Account` and `Security` (OTP, password) are always sent. `Marketing` and `Newsletter` are sent only if the user opted in (G14). |
| `shows_in_app` | `bit` | no | | `1` = also create a row in the in-app notification list. `0` = email/SMS only (for example an OTP). |
| `description` | `nvarchar(250)` | yes | | Internal note on when the message is used. |
| `is_active` | `bit` | no | | Switch a message type off without a deploy. |
| `created_at` | `datetime2(3)` | no | default | Audit (0.2). |
| `updated_at` | `datetime2(3)` | no | default | Audit (0.2). |

**Relationships:** referenced by `notifications.template_code` and `notification_deliveries.template_code`. **Indexes:** only the PK.

### 3.2 `notifications.notifications`

**Purpose:** the user's in-app notification centre (UC020): the list with read/unread state, Delete and Clear All.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `bigint IDENTITY` | no | **PK** | Auto-increment (high volume). |
| `user_id` | `uniqueidentifier` | no | **logical →** `users.users.id` | Who receives the notification. No FK because Users & Identity is another module. |
| `template_code` | `varchar(20)` | no | FK → `notification_templates.code` | Which message. The app picks the text in the user's language from resources. |
| `parameters_json` | `nvarchar(max)` | yes | CHECK `ISJSON(parameters_json) = 1` | Values to put in the text (for example the dependent's name). **Never secrets** such as a generated password. NULL when the text needs no values. |
| `is_read` | `bit` | no | default `0` | Read/unread state, for the badge counter. |
| `read_at` | `datetime2(3)` | yes | | When it was read. NULL while unread. |
| `deleted_at` | `datetime2(3)` | yes | | Soft delete for Delete and Clear All. NULL = visible. The row is kept for history. |
| `created_at` | `datetime2(3)` | no | default | When the notification was created (list order). |

**Indexes:** filtered IX `(user_id, created_at DESC) WHERE deleted_at IS NULL` for the list; filtered IX `(user_id) WHERE is_read = 0 AND deleted_at IS NULL` for the unread counter.

### 3.3 `notifications.notification_deliveries`

**Purpose:** the outbox. One row per message to send by email, SMS or push. A background worker sends pending rows and retries failures. One in-app notification can produce several deliveries (for example email + push).

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `bigint IDENTITY` | no | **PK** | Auto-increment. |
| `notification_id` | `bigint` | yes | FK → `notifications.id`, **SET NULL** | The in-app notification this delivery belongs to. NULL for messages with no in-app row (OTP, generated password). SET NULL keeps the delivery record if the notification row is ever removed. |
| `user_id` | `uniqueidentifier` | yes | **logical →** `users.users.id` | The recipient account. NULL when there is no account yet (registration OTP). |
| `template_code` | `varchar(20)` | no | FK → `notification_templates.code` | Which message. |
| `channel` | `varchar(5)` | no | CHECK `Email, Sms, Push` | How to send it. |
| `recipient_masked` | `nvarchar(254)` | no | | The address, partly hidden, for support screens. The real address is only inside the encrypted payload. |
| `payload_encrypted` | `varbinary(max)` | yes | | Encrypted content to send (real address, rendered text, maybe an OTP). **Cleared after the message is `Sent`**, so secrets do not stay in the database. |
| `status` | `varchar(8)` | no | CHECK `Pending, Sent, Failed` | Delivery state. The worker picks up `Pending` rows. |
| `attempt_count` | `tinyint` | no | default `0` | How many send attempts so far. Used to stop retrying. |
| `next_attempt_at` | `datetime2(3)` | yes | | When to retry (back-off). NULL when no retry is planned. |
| `sent_at` | `datetime2(3)` | yes | | When the provider accepted the message. |
| `last_error` | `nvarchar(500)` | yes | | Last error from the provider, for troubleshooting. |
| `provider_message_id` | `varchar(100)` | yes | | The id the email/SMS provider gave, to match bounce or delivery reports. |
| `created_at` | `datetime2(3)` | no | default | When the delivery was queued. |

**Indexes:** IX `(status, next_attempt_at)` so the worker finds the next messages to send; IX `(notification_id)` for the FK; IX `(user_id, created_at DESC)` for a user's delivery history.

### 3.4 `notifications.push_device_tokens` (conditional)

**Purpose:** the push token of each user's phone, needed to send push notifications. **Conditional:** built only if a push provider is chosen (Q13).

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Row id. |
| `user_id` | `uniqueidentifier` | no | **logical →** `users.users.id`; UQ with `device_id` | Whose phone. |
| `device_id` | `varchar(100)` | no | UQ `(user_id, device_id)` | The phone. One token per user per device; a new token replaces the old one. |
| `platform` | `varchar(7)` | no | CHECK `iOS, Android` | Which push service to use (APNs or FCM). |
| `token` | `nvarchar(500)` | no | | The token the push service gave the app. |
| `is_active` | `bit` | no | | `0` when the push service says the token is no longer valid. |
| `created_at` | `datetime2(3)` | no | default | When the token was registered. |
| `last_seen_at` | `datetime2(3)` | yes | | Last time the app confirmed the token. Used to clean up old tokens. |

**Indexes:** UQ `(user_id, device_id)`; IX `(token)` to deactivate a token that the push service rejects.

---

## 4. Module Family (schema `family`), 1 table

### 4.1 `family.family_links`

**Purpose:** links a guardian (Parent) to a dependent (child or teen), with history (UC013-UC016). A link is created when a Parent creates a dependent account, scans their QR code or types their code. Unlinking keeps the row with status `Unlinked`.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Link id. Also stored in `users.user_rule_history.related_family_link_id`. |
| `guardian_user_id` | `uniqueidentifier` | no | **logical →** `users.users.id`; CHECK `guardian_user_id <> dependent_user_id` | The Parent. The CHECK stops a user linking to themself. |
| `dependent_user_id` | `uniqueidentifier` | no | **logical →** `users.users.id` | The child or teen. |
| `status` | `varchar(8)` | no | CHECK `Active, Unlinked` | Current state. Only `Active` links give the guardian rights over the dependent. |
| `link_method` | `varchar(10)` | no | CHECK `Created, QrScan, ManualCode` | How the link was made: the Parent created the account, scanned the QR code, or typed the code. |
| `linked_at` | `datetime2(3)` | no | | When the link was made. |
| `unlinked_at` | `datetime2(3)` | yes | CHECK `(status = 'Active') = (unlinked_at IS NULL)` | When the link ended. Must be NULL while `Active` and filled when `Unlinked`. |
| `unlinked_by_user_id` | `uniqueidentifier` | yes | **logical →** `users.users.id` | Who ended the link (guardian or dependent). |
| `unlink_reason` | `varchar(20)` | yes | CHECK `GuardianUnlinked, SelfUnlinked` | Whether the guardian removed the dependent or the dependent (a Teen) removed themself. |
| `created_at` | `datetime2(3)` | no | default | Audit (0.2). |
| `updated_at` | `datetime2(3)` | no | default | Audit (0.2). |
| `created_by_user_id` | `uniqueidentifier` | yes | **logical →** `users.users.id` | Audit (0.2). |
| `updated_by_user_id` | `uniqueidentifier` | yes | **logical →** `users.users.id` | Audit (0.2). |
| `row_version` | `rowversion` | no | | Concurrency (0.2): the guardian and the teen might both act on the link. |

There is no limit on the number of guardians or dependents.
**Indexes:** **filtered UQ `(guardian_user_id, dependent_user_id) WHERE status = 'Active'`**: the same pair cannot be linked twice at once (ERR014), but can be linked again after unlinking. IX `(guardian_user_id, status)` for "my dependents"; IX `(dependent_user_id, status)` for "my guardians".

---

## 5. Module Cms (schema `cms`), 11 tables

A local **read cache** of the external CMS (static pages, exhibitions, news/updates) and of Home-page events, plus the onboarding log. A Worker job copies the CMS data every 24 hours. The apps read from this cache, so they keep working if the CMS is down.

### 5.0 Columns shared by Cms tables

**Cache columns** (on every cache root table: `exhibition_nodes`, `exhibitions`, `update_categories`, `updates`, `events`; `content_pages` has all except `source_id`):

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `source_id` | type not fixed (proposed `varchar(100)`) | no | **UQ** | The item's id in the CMS. The sync job uses it to find the local row to update. |
| `source_hash` | `varchar(64)` | no | | SHA-256 (hex) of the item's content. If it has not changed, the sync skips the row (less work). |
| `is_published` | `bit` | no | | `1` = show in the apps. The sync sets `0` when the item disappears from the CMS (instead of deleting it). |
| `source_updated_at` | `datetime2(3)` | yes | | Last-modified time reported by the CMS, if it provides one. |
| `fetched_at` | `datetime2(3)` | no | | When the sync last wrote this row. |

**Translation tables** (`*_translations`): one row per item **per language**. PK `(parent id, locale)`; `locale char(2)` CHECK `ar, en`; FK to the parent with **CASCADE** (translations belong to their parent).

### 5.1 `cms.content_pages`

**Purpose:** static pages (About, Terms, Privacy, FAQ...) stored as JSON blocks, one row per page per language (UC018 and similar).

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `page_key` | `varchar(50)` | no | **PK part 1** | Which page, for example `terms`. |
| `locale` | `char(2)` | no | **PK part 2**; CHECK `ar, en` | Language of this copy. |
| `payload` | `nvarchar(max)` | no | CHECK `ISJSON(payload) = 1` | The page content as JSON, rendered by the apps. |
| `source_hash` | `varchar(64)` | no | | See 5.0. |
| `is_published` | `bit` | no | | See 5.0. |
| `source_updated_at` | `datetime2(3)` | yes | | See 5.0. |
| `fetched_at` | `datetime2(3)` | no | | See 5.0. |

No `source_id`: the page key itself identifies the page.

### 5.2 `cms.exhibition_nodes`

**Purpose:** the tree that organises exhibitions (Wing → Gallery → Cluster), for the Explore screen (UC009-UC010).

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Node id. |
| `parent_id` | `uniqueidentifier` | yes | FK → `exhibition_nodes.id` (self), RESTRICT | The parent node. NULL for the top level (a Wing). RESTRICT: a node with children cannot be deleted. |
| `node_type` | `varchar(8)` | no | CHECK `Wing, Gallery, Cluster` (provisional) | Level in the tree. Values may change once the CMS model is confirmed. |
| `sort_order` | `smallint` | no | | Order among siblings. |
| `source_id`, `source_hash`, `is_published`, `source_updated_at`, `fetched_at` | see 5.0 | | `source_id` UQ | Cache columns. |

**Indexes:** IX `(parent_id)` to load children; UQ `source_id`.

### 5.3 `cms.exhibition_node_translations`

**Purpose:** node names in Arabic and English.

| Column | Type | Null? | Key / constraint | Why |
|---|---|---|---|---|
| `node_id` | `uniqueidentifier` | no | **PK part 1**, FK → `exhibition_nodes.id` CASCADE | The node. |
| `locale` | `char(2)` | no | **PK part 2**, CHECK `ar, en` | Language. |
| `name` | `nvarchar(250)` | no | | Name shown in the app. |

### 5.4 `cms.exhibitions`

**Purpose:** each exhibition shown in Explore and on Home (trending list), with media, availability and target age.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Exhibition id. |
| `node_id` | `uniqueidentifier` | yes | FK → `exhibition_nodes.id` | Where it sits in the tree. NULL if not placed. |
| `category` | `varchar(7)` | yes | provisional | Exhibition category; values to be confirmed with the CMS. |
| `image_url` | type not fixed (proposed `nvarchar(500)`) | yes | | Main image. |
| `video_url` | `nvarchar(500)` | yes | | Optional video. |
| `availability_from` | `date` | yes | | First day it is open. NULL = no start limit. |
| `availability_to` | `date` | yes | | Last day. NULL = no end. |
| `is_trending` | `bit` | no | | Show in the Home "trending" list. |
| `trending_order` | `int` | yes | | Position in the trending list. NULL when not trending. |
| `target_age_min` | `tinyint` | yes | | Youngest recommended age. |
| `target_age_max` | `tinyint` | yes | | Oldest recommended age. |
| `sort_order` | `smallint` | no | | Order in lists. |
| `source_id`, `source_hash`, `is_published`, `source_updated_at`, `fetched_at` | see 5.0 | | `source_id` UQ | Cache columns. |

**Indexes:** IX `(is_published, node_id)` for Explore; filtered IX `(trending_order) WHERE is_trending = 1` for Home; UQ `source_id`.

### 5.5 `cms.exhibition_translations`

**Purpose:** exhibition texts in each language.

| Column | Type | Null? | Key / constraint | Why |
|---|---|---|---|---|
| `exhibition_id` | `uniqueidentifier` | no | **PK part 1**, FK → `exhibitions.id` CASCADE | The exhibition. |
| `locale` | `char(2)` | no | **PK part 2**, CHECK `ar, en` | Language. |
| `name` | `nvarchar(250)` | no | | Title. |
| `description` | `nvarchar(max)` | yes | | Long description. |
| `location` | `nvarchar(max)` | yes | | Where in the building. |
| `price` | `nvarchar(max)` | yes | | Price as text (the CMS sends formatted text, not a number). |
| `target_audience` | `nvarchar(max)` | yes | | Who it is for, as text. |
| `duration` | `nvarchar(max)` | yes | | Expected visit time, as text. |
| `disclaimer` | `nvarchar(max)` | yes | | Warnings or notes. |

### 5.6 `cms.update_categories`

**Purpose:** categories for news and announcements (filter chips in the Updates screen).

| Column | Type | Null? | Key / constraint | Why |
|---|---|---|---|---|
| `id` | `smallint` | no | **PK** | Category id. |
| `name_en` | `nvarchar(100)` | no | | English name. |
| `name_ar` | `nvarchar(100)` | no | | Arabic name. |
| `source_id`, `source_hash`, `is_published`, `source_updated_at`, `fetched_at` | see 5.0 | | `source_id` UQ | Cache columns. |

### 5.7 `cms.updates`

**Purpose:** news items and announcements (UC011-UC012).

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Item id. |
| `update_type` | `varchar(12)` | no | CHECK `News, Announcement` | Kind of item. |
| `category_id` | `smallint` | no | FK → `update_categories.id` | Its category. |
| `image_url` | type not fixed (proposed `nvarchar(500)`) | yes | | Optional image. |
| `published_at` | `datetime2(3)` | no | | Publication date shown to users; list order. |
| `source_id`, `source_hash`, `is_published`, `source_updated_at`, `fetched_at` | see 5.0 | | `source_id` UQ | Cache columns. |

**Indexes:** IX `(is_published, published_at DESC)` for the newest-first list; IX on `category_id` for the FK.

### 5.8 `cms.update_translations`

| Column | Type | Null? | Key / constraint | Why |
|---|---|---|---|---|
| `update_id` | `uniqueidentifier` | no | **PK part 1**, FK → `updates.id` CASCADE | The item. |
| `locale` | `char(2)` | no | **PK part 2**, CHECK `ar, en` | Language. |
| `title` | `nvarchar(250)` | no | | Headline. |
| `brief` | `nvarchar(max)` | yes | | Short summary for the list. |
| `body` | `nvarchar(max)` | yes | | Full text. |

### 5.9 `cms.events` (tentative)

**Purpose:** events shown on the Home page (G8). **Tentative**: the source system is not known yet (Q2).

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Event id. |
| `source_system` | `varchar(50)` | no | UQ together with `source_id` | Which external system the event came from. Two systems could use the same ids, so uniqueness is on the pair. |
| `starts_at` | `datetime2(3)` | no | | Start time. |
| `ends_at` | `datetime2(3)` | type/nullability not fixed (proposed nullable) | | End time. |
| `image_url` | type not fixed (proposed `nvarchar(500)`) | yes | | Image. |
| `raw_payload` | `nvarchar(max)` | type not fixed (proposed nullable) | CHECK `ISJSON` | The original record, kept so new fields can be used without a schema change. |
| `source_id`, `source_hash`, `is_published`, `source_updated_at`, `fetched_at` | see 5.0 | | | Cache columns (uniqueness on `(source_system, source_id)` instead of `source_id` alone). |

**Indexes:** UQ `(source_system, source_id)`; IX `(is_published, starts_at)` for upcoming events.

### 5.10 `cms.event_translations` (tentative)

| Column | Type | Null? | Key / constraint | Why |
|---|---|---|---|---|
| `event_id` | `uniqueidentifier` | no | **PK part 1**, FK → `events.id` CASCADE | The event. |
| `locale` | `char(2)` | no | **PK part 2**, CHECK `ar, en` | Language. |
| `title` | `nvarchar(250)` | no | | Title. |
| `description` | `nvarchar(max)` | yes | | Description. |

### 5.11 `cms.onboarding_completions`

**Purpose:** records that a device finished the mobile onboarding screens, so they are not shown again (G12). This is application data, **not** cache. Guests (not signed in) are included.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `bigint IDENTITY` | no | **PK** | Auto-increment. |
| `user_id` | `uniqueidentifier` | yes | **logical →** `users.users.id` | The signed-in user, or NULL for a guest. |
| `device_id` | `varchar(100)` | no | | The phone. Onboarding is per device. |
| `platform` | `varchar(7)` | yes | `iOS, Android` | Phone platform, if sent. |
| `completed_at` | `datetime2(3)` | no | | When onboarding was finished. |

**Indexes:** IX `(device_id)` (has this device finished?); IX `(user_id)`.

---

## 6. Module Support (schema `support`), 4 tables

"Contact Us" on the website (UC019). In Phase 1 tickets are only submitted; there is no staff workflow yet.

### 6.1 `support.ticket_types`

**Purpose:** the 5 request types from SRS list DDL01 (the "type of inquiry" dropdown).

| Column | Type | Null? | Key / constraint | Why |
|---|---|---|---|---|
| `id` | `smallint` | no | **PK** | Fixed id from the seed. |
| `code` | `varchar(30)` | no | **UQ** | Stable key used by code. |
| `name_en` | `nvarchar(100)` | no | | English label. |
| `name_ar` | `nvarchar(100)` | no | | Arabic label. |
| `sort_order` | `smallint` | no | | Dropdown order. |
| `is_active` | `bit` | no | | Hide a type without deleting it. |

### 6.2 `support.ticket_statuses`

**Purpose:** the possible ticket states. Only `Submitted` is seeded now; a lookup table (instead of a CHECK) lets the staff workflow add states later without changing a constraint.

| Column | Type | Null? | Key / constraint | Why |
|---|---|---|---|---|
| `code` | `varchar(30)` | no | **PK** | The status, for example `Submitted`. Readable PK because code uses it directly. |
| `name_en` | `nvarchar(100)` | no | | English label. |
| `name_ar` | `nvarchar(100)` | no | | Arabic label. |
| `sort_order` | `smallint` | no | | Display order. |
| `is_active` | `bit` | no | | Retire a status. |

### 6.3 `support.support_tickets`

**Purpose:** each Contact Us submission, from a signed-in user or a guest. It stores the contact details as typed (a snapshot), so the ticket stays correct even if the user later changes their profile.

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `id` | `uniqueidentifier` | no | **PK** | Internal id. |
| `ticket_number` | `int` | no | **UQ**; default `NEXT VALUE FOR support.ticket_number_seq`; CHECK `BETWEEN 10000 AND 99999` | The five-digit number shown to the user in the confirmation (G11). It comes from a sequence that stops (fails safely) when it runs out, instead of reusing numbers (Q3). |
| `ticket_type_id` | `smallint` | no | FK → `ticket_types.id` | Type of request. |
| `status_code` | `varchar(30)` | no | FK → `ticket_statuses.code`; default `Submitted` | Current state. |
| `user_id` | `uniqueidentifier` | yes | **logical →** `users.users.id` | The signed-in user. NULL for a guest. |
| `first_name` | `nvarchar(250)` | no | same name CHECK as users (G13) | Contact first name, as typed. |
| `last_name` | `nvarchar(250)` | no | same CHECK | Contact last name. |
| `email` | `nvarchar(254)` | no | | Where to reply. |
| `mobile_country_id` | `smallint` | no | **logical →** `platform.country_calling_codes.id` | Country of the mobile number. |
| `mobile_national_number` | `varchar(15)` | no | | Mobile number. **Not unique**: one person may send many tickets. |
| `title` | `nvarchar(100)` | yes | | Subject. Deferred (Q15), so optional for now. |
| `description` | `nvarchar(2500)` | no | | The message (text area limit 2500 from the SRS). |
| `submitted_at` | `datetime2(3)` | no | | When the user pressed Submit. |
| `created_at` | `datetime2(3)` | no | default | Audit (0.2). |
| `updated_at` | `datetime2(3)` | no | default | Audit (0.2). |
| `row_version` | `rowversion` | no | | Concurrency (0.2), for the future staff workflow. |

The sequence `support.ticket_number_seq` is `START WITH 10000 MINVALUE 10000 MAXVALUE 99999 NO CYCLE`.
**Indexes:** UQ `ticket_number`; IX `(user_id, submitted_at DESC)` for "my tickets"; IX `(email)` to find a guest's tickets.

### 6.4 `support.ticket_attachments` (link table since revision 3)

**Purpose:** links a ticket to its files (up to 5, max 3 MB each, allowed types from G11). Since revision 3 it stores only the link; the file's details are in `platform.attachments` (1.3).

| Column | Type | Null? | Key / constraint | Why it exists and how it is used |
|---|---|---|---|---|
| `ticket_id` | `uniqueidentifier` | no | **PK** (part 1); FK → `support_tickets.id`, **CASCADE** | The ticket. CASCADE: deleting a ticket deletes its link rows (not the files). |
| `attachment_id` | `uniqueidentifier` | no | **PK** (part 2); **UQ**; **logical →** `platform.attachments.id` | The file. No FK because the file catalogue is in another schema; Support checks it with `IAttachmentDirectory` before inserting. Unique: one file belongs to one ticket only. |
| `attachment_no` | `tinyint` | no | CHECK `1-5`; UQ `(ticket_id, attachment_no)` | Position 1 to 5. The CHECK plus the unique pair makes it impossible to store a sixth file. |
| `created_at` | `datetime2(3)` | no | default | When the file was linked to the ticket. |

**Checks done by the application** (the columns they used are now in `platform.attachments`): extension is one of `jpg, jpeg, png, pdf, pptx, doc, docx`; size `<= support.attachment_max_mb` (3 MB); the same `sha256` is not linked twice to one ticket; the attachment exists and is not soft-deleted.
**Indexes:** PK `(ticket_id, attachment_id)`; UQ `(attachment_id)`; UQ `(ticket_id, attachment_no)`.

**بالمصري، عمود عمود:**
- **الجدول نفسه:** بقى "جدول ربط" بس، كل صف معناه "الفايل ده تبع التذكرة دي". تفاصيل الفايل (الاسم، الحجم، المكان...) اتنقلت لـ `platform.attachments`.
- `ticket_id`: التذكرة. عليه FK حقيقي، ولو التذكرة اتمسحت صفوف الربط بتتمسح معاها، لكن الفايلات نفسها بتفضل في `platform.attachments`.
- `attachment_id`: الفايل. من غير FK لإنه في schema تانية، فلازم Support يسأل Platform الأول إن الفايل موجود ومش ممسوح. وUnique عشان الفايل الواحد ميتربطش بتذكرتين.
- `attachment_no`: ترتيب الفايل من 1 لـ 5، وبيمنع إن يبقى فيه فايل سادس.
- `created_at`: إمتى الفايل اتربط بالتذكرة.
- **اللي اتشال:** `id`، `file_name`، `file_extension`، `content_type`، `size_bytes`، `sha256`، `storage_key`. كلهم اتنقلوا لـ `platform.attachments`، وقيودهم (الامتدادات، الـ 3 ميجا، منع التكرار) بقت في الأبلكيشن.

---

## 7. Cross-module references (summary)

| Column | In table | Points to (no FK) |
|---|---|---|
| `updated_by_user_id` | `platform.system_settings` | `users.users.id` |
| `mobile_country_id` | `users.external_user_profiles` | `platform.country_calling_codes.id` |
| `related_family_link_id` | `users.user_rule_history` | `family.family_links.id` |
| `user_id` | `notifications.notifications`, `notification_deliveries`, `push_device_tokens` | `users.users.id` |
| `guardian_user_id`, `dependent_user_id`, `unlinked_by_user_id`, `created_by_user_id`, `updated_by_user_id` | `family.family_links` | `users.users.id` |
| `user_id` | `cms.onboarding_completions` | `users.users.id` |
| `user_id` | `support.support_tickets` | `users.users.id` |
| `mobile_country_id` | `support.support_tickets` | `platform.country_calling_codes.id` |
| `uploaded_by_user_id`, `deleted_by_user_id` | `platform.attachments` | `users.users.id` |
| `attachment_id` | `support.ticket_attachments` | `platform.attachments.id` (checked with `IAttachmentDirectory`) |

Each of these is checked by the application through the owning module's `Contracts`, and an integrity job reports (never deletes) orphans.

---

## 8. Change log

| Date | Revision | What changed | Why |
|---|---|---|---|
| 2026-12-01 | 3 | New table `platform.attachments` (1.3). `support.ticket_attachments` (6.4) is now a link table: `attachment_id` added; `id`, `file_name`, `file_extension`, `content_type`, `size_bytes`, `sha256`, `storage_key` moved to `platform.attachments` (as `original_file_name`, `file_extension`, `content_type`, `size_bytes`, `sha256`, `storage_path`). Two new rows in section 7. Platform: 2 → 3 tables; total 42 → 43. | One reusable place for file metadata that other modules can link to with their own link table. Details: [db-final-design.md](db-final-design.md) section 14. |

> **بالمصري:** في المراجعة 3 ضفنا جدول عام للفايلات (`platform.attachments`)، و`ticket_attachments` بقى بيربط التذكرة بالفايل وبس. ده عشان أي موديول بعد كده يحتاج فايلات يستخدم نفس الجدول ويعمل جدول ربط خاص بيه، من غير ما نكرر بيانات الفايل في كل حتة.
