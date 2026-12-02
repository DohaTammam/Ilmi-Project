# ilmi seed data (lookup values)

**Status:** plan only. These rows are not in any database or migration yet. They will be added as `HasData` seeds in each module's initial migration ([db-implementation-plan.md](db-implementation-plan.md)).
**Source:** *ilmi_Web & Application_Phase 1-SRS_V3.1* ([docs/database/ilmi_Web & Application_Phase 1-SRS_V3.1.docx](../database/ilmi_Web%20&%20Application_Phase%201-SRS_V3.1.docx)), section 5 "Lookup Values" and the "Messages and Notifications List".
Values marked **SRS** are copied from the document. Values marked **proposed** are not in the SRS and need confirmation.

---

## 1. Platform

### 1.1 platform.country_calling_codes (DDL03, 63 rows, all SRS)

- `id` and `sort_order` = the SRS row number (#).
- A single "Number length" becomes `min_length = max_length`; a range such as `7-8` is split.
- `is_default = 1` only for Saudi Arabia: "The default selected value is Saudi Arabia (+966)" (SRS, UC002 field table).
- `is_active = 1` for every row.
- +1 is shared by the United States and Canada, so `calling_code` is not unique (as designed).

| id | name_en | name_ar | calling_code | min_length | max_length | example | is_default |
|---|---|---|---|---|---|---|---|
<!--COUNTRIES-->

### 1.2 platform.system_settings

| setting_key | value | value_type | Source |
|---|---|---|---|
| otp.expiry_seconds | 180 | Int | SRS: "expires after (e.g. 3 minutes, configurable)" |
| otp.max_failed_attempts | 5 | Int | SRS: "(e.g. 5 attempts, configurable)" |
| otp.lock_minutes | 10 | Int | SRS: "(e.g. 10 minutes, configurable)" |
| password_reset.max_resends | 3 | Int | SRS UC008: "requests a resend (max three)" |
| otp.max_resends | 3 | Int | **proposed**: the SRS sets a limit only for Forgot Password; the same value is proposed for registration and login |
| login.max_failures / login.lock_minutes | 5 / 10 | Int | as in the design |
| session.web_timeout_seconds / session.mobile_timeout_seconds | 31536000 / 31536000 | Int | decision C3 / NFR |
| pending_activation.minutes | 10 | Int | confirmed decision |
| add_dependent.lock_minutes | 10 | Int | confirmed decision |
| add_dependent.max_failed_attempts | *none* | Int | open (Q21); no row seeded |
| jobs.cms_sync_interval_hours / jobs.age_check_interval_hours / jobs.events_sync_interval_hours | 24 / 24 / 24 | Int | SRS |
| support.attachment_max_count / support.attachment_max_mb | 5 / 3 | Int | SRS. Since revision 3 (2026-12-01) these are the **only** place the Support limits live: `platform.attachments` is general, so the old size CHECK on `ticket_attachments` is gone and Support checks these values in the application |
| terms.current_version | *to be supplied* | String | **not in the SRS** |

---

## 2. Users & Identity

### 2.1 users.disability_types (DDL02, SRS)

| id | code | name_en | name_ar | sort_order |
|---|---|---|---|---|
| 1 | UnableToWalk | Unable to Walk | عدم القدرة على المشي | 1 |
| 2 | UnableToWalkLongDistances | Unable to Walk Long Distances | عدم القدرة على المشي لمسافات طويلة | 2 |
| 3 | VisualImpairment | Visual Impairment / Blindness | ضعف البصر / العمى | 3 |
| 4 | HearingLoss | Hearing Loss / Deafness | فقد حاسة السمع | 4 |

`code` values are **proposed** (the SRS has only the names).

### 2.2 users.rules (codes from the design; names proposed)

| id | code | name_en | name_ar (**proposed**, Q25) | user_type | is_age_based | age_from | age_to |
|---|---|---|---|---|---|---|---|
| 1 | Child | Child | طفل | External | 1 | 6 | 12 |
| 2 | Teen | Teen | مراهق | External | 1 | 13 | 16 |
| 3 | Adult | Adult | بالغ | External | 1 | 17 | 120 |
| 4 | Parent | Parent | ولي أمر | External | 0 | NULL | NULL |
| 5 | RegistrationOfficer | Registration Officer | مسؤول التسجيل | Internal | 0 | NULL | NULL |

`user_type`, `age_from` and `age_to` were added on 2026-11-28. `CK_rules_age_range` requires both ages for age-based Rules and forbids them otherwise. Adult has no upper age in the SRS; `120` stands for "no upper limit" (design section 13.3, A4). The ages must match the 13/17 in the profile's computed `teen_from_date` / `adult_from_date`.

The SRS uses ولي الأمر (parent) and الأطفال والمراهقين (children and teens) in its messages, but gives no Arabic Rule names.

### 2.3 users.avatars: **not in the SRS**

The SRS says only: "The avatars will be static images in phase 1, until the approach of avatars is defined at later phases." The number of avatars, their codes and their image files are **still needed** (the "5 avatars" in the earlier design has no SRS source).

---

## 3. Notifications

### 3.1 notifications.notification_templates (SRS MSG001-MSG005)

All five are "Email & System Notification" in the SRS, so each creates an email **and** an in-app item (`shows_in_app = 1`). All are account or security messages, so none can be switched off (G14). The ar/en texts go in application resources (confirmed assumption A1), not in this table.

| code | category | shows_in_app | Trigger (SRS) | Parameters |
|---|---|---|---|---|
| MSG001 | Account | 1 | Self-registration completed (UC002) | User_Name, User_Email, Generated_Password |
| MSG002 | Security | 1 | Password changed or reset (UC008, Forgot Password) | none |
| MSG003 | Account | 1 | Dependent account created by a Parent (UC013) | User_Name, User_Email, Generated_Password |
| MSG004 | Account | 1 | Account linked to a parent (UC014) | none |
| MSG005 | Account | 1 | Dependent self-unlinked; sent to the former parents (UC016) | Parent_Name, Dependent_Name |

Rules carried from the design:
- **MSG001 and MSG003:** the email contains `{Generated_Password}`. The **in-app copy must omit it**, and `notifications.parameters_json` must never hold it. The password travels only inside the encrypted `notification_deliveries.payload_encrypted`, which is cleared after sending.
- **MSG005:** the English body in the SRS starts with two salutations ("Dear {User_Name}, Dear {Parent_Name},"). The Arabic body uses only `{Parent_Name}`. The resource text should use `{Parent_Name}` only. This is an SRS text error to report.
- The SRS has **no Marketing or Newsletter templates** in Phase 1. The opt-in flags in `user_settings` exist (G14), but no current message depends on them.

---

## 4. Support

### 4.1 support.ticket_types (DDL01, SRS)

| id | code (**proposed**) | name_en | name_ar | sort_order |
|---|---|---|---|---|
| 1 | Feedback | Feedback | الملاحظات | 1 |
| 2 | BugReport | Bug Report | إبلاغ عن مشكلة تقنية | 2 |
| 3 | Inquiry | Inquiry | استفسار | 3 |
| 4 | Complaint | Complaints | الشكاوى | 4 |
| 5 | Other | Other | اخرى | 5 |

### 4.2 support.ticket_statuses

| code | name_en | name_ar (**proposed**) | sort_order |
|---|---|---|---|
| Submitted | Submitted | تم الإرسال | 1 |

The ticket lifecycle is deferred (Q15); only `Submitted` is seeded.

---

## 5. Still missing after reading the SRS

| Item | Needed for |
|---|---|
| Avatar list (count, codes, image files, names) | Users & Identity seed |
| `terms.current_version` value | Platform seed and registration |
| Arabic Rule names: confirm the proposed values in 2.2 | Users & Identity seed (otherwise `name_ar` stays null) |
| Proposed `code` values, `otp.max_resends` = 3, and the Arabic name for `Submitted` | Confirmation only |

---

## Change log

| Date | Revision | What changed |
|---|---|---|
| 2026-12-01 | 3 | No new seed rows. Note added to `support.attachment_max_count` / `_max_mb` (1.2): they are now the only place the Support file limits live. The new `platform.attachments` table has no seed. |

> **بالمصري:** مفيش بيانات seed جديدة. بس بقى مهم إن إعدادات `support.attachment_max_*` هي المكان الوحيد اللي فيه حدود فايلات الدعم (5 فايلات، 3 ميجا)، لإن الجدول العام مفيهوش القيود دي.
