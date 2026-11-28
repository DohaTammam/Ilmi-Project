# ilmi ERD diagrams

Generated from the approved design (`../erd.md` and `../database-design.md`) and kept in line with the implemented EF Core configurations (revision 7, 43 tables).
There are no SQL/DDL scripts in the repository; the migrations in each module's Infrastructure project create the schema, and `../db-table-reference.md` explains every column.
The only "DDL02" is the SRS lookup table of disability types.

| Deliverable | File |
|---|---|
| Complete PDF (7 pages: overview + six modules) | [ilmi-erd-all.pdf](ilmi-erd-all.pdf) |
| Editable draw.io (7 pages) | [ilmi-erd.drawio](ilmi-erd.drawio) |
| Overall ERD (keys only) | [svg](svg/ilmi-erd-00-overview.svg) · [png](png/ilmi-erd-00-overview.png) |
| Users & Identity (21 tables) | [svg](svg/ilmi-erd-01-users-identity.svg) · [png](png/ilmi-erd-01-users-identity.png) |
| Family (1 table) | [svg](svg/ilmi-erd-02-family.svg) · [png](png/ilmi-erd-02-family.png) |
| Notifications (4 tables) | [svg](svg/ilmi-erd-03-notifications.svg) · [png](png/ilmi-erd-03-notifications.png) |
| Platform (2 tables) | [svg](svg/ilmi-erd-04-platform.svg) · [png](png/ilmi-erd-04-platform.png) |
| Support (4 tables) | [svg](svg/ilmi-erd-05-support.svg) · [png](png/ilmi-erd-05-support.png) |
| CMS (11 tables) | [svg](svg/ilmi-erd-06-cms.svg) · [png](png/ilmi-erd-06-cms.png) |
| Automated validation result | [validation.txt](validation.txt) |

PNGs are rendered at 2x. Notation: PK / FK / UQ / LR badges, solid line = physical foreign key, dashed line = logical cross-module reference,
crow's foot cardinality, `NULL` marks nullable columns (blank = NOT NULL), one colour per module, dashed grey boxes are references to a table owned by another module.

## Regenerate

```powershell
python tools/erd/build_erd.py          # SVG, drawio, validation; PNG and PDF via a local Chrome or Edge (regenerated for revision 7)
python tools/erd/build_erd.py --no-raster
```

The script parses the two design documents, so editing `erd.md` and re-running it is the only way the diagrams change. It exits with an error if a validation check fails.

## Validation (all automated checks pass; the full list is in `validation.txt`)

- 43 tables, exactly the inventory in `database-design.md`; six modules with 21 / 1 / 4 / 2 / 4 / 11 tables; every table is in both the overview and its module diagram.
- Not present anywhere: `job_executions`, `accessibility_modes`, `user_accessibility_modes`, `accessibility_mode_id`, `user_credentials`, `external_logins`, `external_users`, the `AspNet*` names, any employee/department/job-title attribute, and the removed attributes (`email_verified_at`, `teen_from_date`, `adult_from_date`, `notify_ilmi_special_needs`, `is_age_based`, `user_kind`, `receive_newsletter`).
- `users` has `user_type`, `account_status`, `is_active`, `activation_expires_at`, `password_changed_at` and `updated_at`, and no mobile number; `external_user_profiles` has `life_stage`, `mobile_country_id`, `mobile_national_number`, unique `mobile_e164`;
  `internal_users` has exactly `user_id`, `mobile_phone`, `avatar_id`, `date_of_birth`, `updated_at`, `updated_by_user_id`; `user_settings` has the two email opt-ins and no accessibility column.
- `rules` has `user_type`, `age_from`, `age_to`; `user_rule_assignments` is keyed by `user_id` alone (one current Rule).
- `disability_types` is drawn as a lookup with its four seed rows; `user_accessibility_needs` is the composite-PK junction between it and `external_user_profiles`.
- `notifications` to `notification_deliveries` is one-to-many (physical FK, nullable on the notification side).
- Social-only users: `users.password_hash` is nullable; `user_logins` holds at most one Google/Apple identity per account.
- `user_sessions.expires_at` and `last_used_at` are NOT NULL (sliding expiry); `otp_challenges.pending_payload` is `varbinary(max)` and has no channel column; no passcode column in `quick_login_registrations`.
- Every relationship between different modules is a dashed logical reference; no solid line crosses a module boundary.

## Points for your decision (not assumed)

1. **Main users table:** `users` (ASP.NET Core Identity, formerly `AspNetUsers`) is the main users table. `external_user_profiles` and `internal_users` are keyed by `user_id` (PK and FK); the application checks the user type. Email is the login identifier and stays on `users`; the mobile number is on the profiles (External: country id + national number + E.164, unique; Internal: optional phone). Identity's own `phone_number` column is not used.
2. **`internal_users`:** holds only `mobile_phone`, `avatar_id`, `date_of_birth` and the update audit. Employee attributes are not defined by the requirements and are not invented.
3. **Identity roles:** `roles` and related tables exist (Identity creates them) but no security roles are defined. They are separate from the business Rules.
4. **Mobile uniqueness:** `ux_external_user_profiles_mobile_e164` over the full international number, for all External accounts including children. This supersedes the earlier computed-column index `ux_users_mobile`.
5. **Disability lookup columns:** SRS DDL02 defines only ID, English name and Arabic name; `code`, `sort_order` and `is_active` come from the shared lookup design.
6. **Overview scope:** the overall ERD shows key columns only; all attributes are in the six module diagrams.
7. Open business questions are listed in `../database-design.md` section 10 (Q15 and Q16 deferred).
