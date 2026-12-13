using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Application.Commands.Users;
using Ilmi.Modules.UsersIdentity.Domain;
using Ilmi.Modules.UsersIdentity.Domain.Entities;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Domain.Rules;
using Ilmi.Modules.UsersIdentity.Domain.ValueObjects;
using Ilmi.Modules.UsersIdentity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>Runs against a real SQL Server database created by the real migrations.</summary>
[Collection("sql")]
public class PersistenceTests(SqlServerFixture db)
{
    private static readonly DateTime Now = new(2026, 11, 25, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 11, 25);

    private static User NewUser(DateOnly dob, string? mobile = null, string? email = null, string code = "+966")
    {
        var data = new NewExternalUser("Test", "User", email ?? TestApp.NewEmail(), (short)1, code, mobile ?? TestApp.NewMobile(), dob, null, false,
            QrCode.Generate(), null, "1.0", Now, Language.En);
        return User.CreateExternal(data, Today, Now).Value;
    }

    private async Task<User> Save(User user)
    {
        await using var ctx = db.NewContext();
        ctx.AddAccount(user);
        await ctx.SaveChangesAsync();
        return user;
    }

    /// <summary>Raw SQL surfaces the SqlException itself (EF wraps only SaveChanges failures).</summary>
    private static async Task<string> SqlError(Func<Task> action) =>
        (await Assert.ThrowsAnyAsync<Exception>(action)).GetBaseException().Message;

    private async Task<List<string>> Sql(string sql)
    {
        await using var ctx = db.NewContext();
        return await ctx.Database.SqlQueryRaw<string>(sql).ToListAsync();
    }

    private async Task<List<string>> Columns(string table) =>
        (await Sql($"SELECT COLUMN_NAME AS [Value] FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'users' AND TABLE_NAME = '{table}'")).Order().ToList();

    // ------------------------------------------------------------------ schema and model
    [Fact]
    public async Task Every_table_of_the_module_lives_in_the_users_schema()
    {
        var tables = await Sql("SELECT TABLE_SCHEMA + '.' + TABLE_NAME AS [Value] FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE'");
        Assert.All(tables, t => Assert.StartsWith("users.", t));
        var expected = new[]
        {
            // ASP.NET Core Identity, renamed to snake_case
            "users", "roles", "user_roles", "user_claims", "role_claims", "user_logins", "user_tokens",
            // the two profile tables with a foreign key to users
            "external_user_profiles", "internal_users",
            // the module's own tables
            "avatars", "disability_types", "user_accessibility_needs", "rules", "user_rule_assignments", "user_rule_history", "user_settings",
            "otp_challenges", "verification_lockouts", "user_sessions", "quick_login_registrations", "login_audit"
        }.Select(t => "users." + t).Append("users.__EFMigrationsHistory");
        Assert.Equal(expected.Order(), tables.Order());
    }

    [Fact]
    public async Task Excluded_and_obsolete_entities_do_not_exist()
    {
        var tables = await Sql("SELECT TABLE_SCHEMA + '.' + TABLE_NAME AS [Value] FROM INFORMATION_SCHEMA.TABLES");
        Assert.DoesNotContain(tables, t => t.Contains("accessibility_modes") || t.Contains("job_executions") || t.Contains("user_credentials")
                                          || t.Contains("external_logins") || t.Contains("AspNet") || t.EndsWith(".external_users"));
        Assert.DoesNotContain(tables, t => t.StartsWith("identity.") || t.StartsWith("settings."));
    }

    [Fact]
    public async Task The_model_has_one_module_context_and_no_accessibility_mode_property()
    {
        await using var ctx = db.NewContext();
        var entities = ctx.Model.GetEntityTypes().ToList();
        Assert.Equal(22, entities.Count);                       // 22 entity types on 21 tables: the Identity user and the Domain user share users.users
        Assert.All(entities, e => Assert.Equal("users", e.GetSchema()));
        Assert.DoesNotContain(entities.SelectMany(e => e.GetProperties()), p => p.Name == "AccessibilityModeId");
        Assert.Empty(await ctx.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task The_tables_have_exactly_the_columns_of_the_approved_design()
    {
        Assert.Equal(["access_failed_count", "account_status", "activation_expires_at", "concurrency_stamp", "created_at", "created_by_user_id", "email",
                      "email_confirmed", "first_name", "id", "is_active", "last_name", "lockout_enabled", "lockout_end", "normalized_email",
                      "normalized_user_name", "password_changed_at", "password_hash", "phone_number", "phone_number_confirmed", "row_version",
                      "security_stamp", "two_factor_enabled", "updated_at", "updated_by_user_id", "user_name", "user_type"],
            await Columns("users"));
        Assert.Equal(["avatar_id", "created_at", "date_of_birth", "gender", "life_stage", "mobile_country_id", "mobile_e164", "mobile_national_number",
                      "qr_code", "row_version", "terms_accepted_at", "terms_accepted_by_user_id", "terms_version", "updated_at", "user_id"],
            await Columns("external_user_profiles"));
        Assert.Equal(["avatar_id", "date_of_birth", "mobile_phone", "updated_at", "updated_by_user_id", "user_id"], await Columns("internal_users"));
        Assert.Equal(["created_at", "language", "marketing_emails_opt_in", "newsletter_opt_in", "row_version", "updated_at", "user_id"], await Columns("user_settings"));
        Assert.Equal(["age_from", "age_to", "code", "id", "is_active", "name_ar", "name_en", "sort_order", "user_type"], await Columns("rules"));
        Assert.Equal(["created_at", "is_private_relay", "last_used_at", "login_provider", "provider_display_name", "provider_email", "provider_key", "user_id"],
            await Columns("user_logins"));
        Assert.Equal(["failed_count", "last_failed_at", "locked_until", "scope", "scope_key", "updated_at"], await Columns("verification_lockouts"));
        Assert.Equal(["client_type", "device_id", "email_masked", "id", "ip_address", "login_method", "occurred_at", "outcome", "user_id"], await Columns("login_audit"));
        Assert.Equal(["assigned_at", "assigned_by_user_id", "rule_id", "user_id"], await Columns("user_rule_assignments"));

        // the attributes removed by the approved design are gone
        Assert.DoesNotContain("email_verified_at", await Columns("users"));
        Assert.DoesNotContain("user_kind", await Columns("users"));
        Assert.DoesNotContain(await Columns("external_user_profiles"), c => c is "teen_from_date" or "adult_from_date" or "user_kind" or "receive_newsletter" or "notify_ilmi_special_needs");
        Assert.DoesNotContain("notify_ilmi_special_needs", await Columns("user_settings"));
        Assert.DoesNotContain("is_age_based", await Columns("rules"));
        Assert.DoesNotContain(await Columns("internal_users"), c => c.Contains("employee", StringComparison.OrdinalIgnoreCase) || c.Contains("department") || c.Contains("job_title"));
    }

    [Fact]
    public async Task Foreign_keys_stay_inside_the_module_and_the_profiles_point_at_users()
    {
        var fks = await Sql(@"SELECT OBJECT_NAME(fk.parent_object_id) + ' -> ' + OBJECT_NAME(fk.referenced_object_id) AS [Value]
                              FROM sys.foreign_keys fk WHERE OBJECT_SCHEMA_NAME(fk.parent_object_id) = 'users'");
        foreach (var expected in new[]
                 {
                     "external_user_profiles -> users", "internal_users -> users", "user_settings -> users", "user_logins -> users",
                     "user_rule_assignments -> users", "user_rule_history -> users", "external_user_profiles -> avatars", "internal_users -> avatars",
                     "user_accessibility_needs -> external_user_profiles", "user_accessibility_needs -> disability_types"
                 })
            Assert.Contains(expected, fks);
        var crossSchema = await Sql(@"SELECT OBJECT_NAME(fk.parent_object_id) AS [Value] FROM sys.foreign_keys fk
                                      WHERE OBJECT_SCHEMA_NAME(fk.referenced_object_id) <> OBJECT_SCHEMA_NAME(fk.parent_object_id)");
        Assert.Empty(crossSchema);
    }

    [Fact]
    public async Task Secrets_are_stored_as_hashes_or_ciphertext_never_as_text()
    {
        var types = await Sql(@"SELECT TABLE_NAME + '.' + COLUMN_NAME + ':' + DATA_TYPE + ':' + CAST(ISNULL(CHARACTER_MAXIMUM_LENGTH, 0) AS varchar(12)) AS [Value]
                                FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'users'");
        Assert.Contains("otp_challenges.pending_payload:varbinary:-1", types);      // varbinary(max)
        Assert.Contains("otp_challenges.code_hash:binary:32", types);
        Assert.Contains("user_sessions.refresh_token_hash:binary:32", types);
        Assert.Contains("quick_login_registrations.public_key:varbinary:512", types);
        Assert.Contains("external_user_profiles.mobile_e164:varchar:16", types);
        Assert.Contains("external_user_profiles.qr_code:char:10", types);
        Assert.Contains("internal_users.mobile_phone:varchar:16", types);
        Assert.Contains("verification_lockouts.scope_key:varchar:64", types);
        Assert.DoesNotContain(types, t => t.StartsWith("quick_login_registrations.") &&
            new[] { "pin", "passcode", "biometric", "secret" }.Any(w => t.Contains(w, StringComparison.OrdinalIgnoreCase)));
    }

    // ------------------------------------------------------------------ lookups and seeds
    [Fact]
    public async Task DisabilityTypes_seed_matches_SRS_DDL02()
    {
        await using var ctx = db.NewContext();
        var rows = await ctx.DisabilityTypes.AsNoTracking().OrderBy(d => d.Id).ToListAsync();
        Assert.Equal(4, rows.Count);
        Assert.Equal([(1, "Unable to Walk", "عدم القدرة على المشي"),
                      (2, "Unable to Walk Long Distances", "عدم القدرة على المشي لمسافات طويلة"),
                      (3, "Visual Impairment / Blindness", "ضعف البصر / العمى"),
                      (4, "Hearing Loss / Deafness", "فقد حاسة السمع")],
            rows.Select(r => ((int)r.Id, r.NameEn, r.NameAr)).ToArray());
        Assert.All(rows, r => Assert.True(r.IsActive));
        Assert.Equal(["UnableToWalk", "UnableToWalkLongDistances", "VisualImpairmentBlindness", "HearingLossDeafness"], rows.Select(r => r.Code).ToArray());
        Assert.Equal(new short[] { 1, 2, 3, 4 }, rows.Select(r => r.SortOrder).ToArray());
    }

    [Fact]
    public async Task Rules_seed_has_the_five_documented_Rules_with_their_user_type_and_age_range()
    {
        await using var ctx = db.NewContext();
        var rules = await ctx.Rules.AsNoTracking().OrderBy(r => r.SortOrder).ToListAsync();
        Assert.Equal(["Child", "Teen", "Adult", "Parent", "RegistrationOfficer"], rules.Select(r => r.Code).ToArray());
        Assert.Equal(["Child", "Teen", "Adult", "Parent", "Registration Officer"], rules.Select(r => r.NameEn).ToArray());
        Assert.Equal([UserType.External, UserType.External, UserType.External, UserType.External, UserType.Internal], rules.Select(r => r.UserType).ToArray());
        Assert.Equal(new (int?, int?)[] { (6, 12), (13, 16), (17, 120), (null, null), (null, null) },
            rules.Select(r => ((int?)r.AgeFrom, (int?)r.AgeTo)).ToArray());
        Assert.All(rules, r => Assert.True(r.IsActive));
    }

    [Fact]
    public async Task Rule_age_range_check_requires_both_bounds_or_neither_and_ordered()
    {
        await using var ctx = db.NewContext();
        foreach (var (from, to) in new (string, string)[] { ("5", "NULL"), ("NULL", "5"), ("20", "10") })
        {
            var error = await SqlError(() => ctx.Database.ExecuteSqlRawAsync(
                $"INSERT users.rules (id, code, name_en, user_type, age_from, age_to, sort_order, is_active) VALUES (99, 'X{from}{to}', 'X', 'External', {from}, {to}, 9, 1)"));
            Assert.Contains("CK_rules_age_range", error);
        }
    }

    [Fact]
    public async Task Client_type_is_optional_but_still_limited_to_Web_or_Mobile()
    {
        // Password login and Google/Apple sign-in take no client type, so their sessions and audit rows store NULL.
        Assert.Equal(["login_audit:YES", "user_sessions:YES"], (await Sql(
            "SELECT TABLE_NAME + ':' + IS_NULLABLE AS [Value] FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = 'users' AND COLUMN_NAME = 'client_type'")).Order().ToList());
        await using var ctx = db.NewContext();
        var error = await SqlError(() => ctx.Database.ExecuteSqlRawAsync(
            "INSERT users.login_audit (login_method, outcome, client_type, occurred_at) VALUES ('PasswordOtp', 'Success', 'Tablet', SYSUTCDATETIME())"));
        Assert.Contains("ck_login_audit_client_type", error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Seeding_is_repeatable_and_creates_no_duplicates()
    {
        await using var ctx = db.NewContext();
        await ctx.Database.MigrateAsync();      // already applied: a no-op
        await ctx.Database.MigrateAsync();
        Assert.Equal(4, await ctx.DisabilityTypes.CountAsync());
        Assert.Equal(5, await ctx.Rules.CountAsync());
    }

    // ------------------------------------------------------------------ keys
    [Fact]
    public async Task UserAccessibilityNeeds_uses_the_composite_key_and_rejects_duplicates_and_unknown_types()
    {
        var user = NewUser(new DateOnly(1990, 1, 1));
        user.ReplaceAccessibilityNeeds([1], Now);
        await Save(user);

        await using var ctx = db.NewContext();
        Assert.Equal(["UserId", "DisabilityTypeId"], ctx.Model.FindEntityType(typeof(UserAccessibilityNeed))!.FindPrimaryKey()!.Properties.Select(p => p.Name).ToArray());

        ctx.UserAccessibilityNeeds.Add(new UserAccessibilityNeed(user.Id, 1, Now));
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
        ctx.ChangeTracker.Clear();

        ctx.UserAccessibilityNeeds.Add(new UserAccessibilityNeed(user.Id, 99, Now));
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());   // unknown disability type: foreign key
        ctx.ChangeTracker.Clear();

        ctx.UserAccessibilityNeeds.Add(new UserAccessibilityNeed(user.Id, 2, Now));  // a different type is fine
        await ctx.SaveChangesAsync();
    }

    [Fact]
    public async Task Accessibility_needs_belong_to_the_external_profile_and_cascade_with_it()
    {
        var user = NewUser(new DateOnly(1990, 1, 1));
        user.ReplaceAccessibilityNeeds([1, 2], Now);
        await Save(user);
        await using var ctx = db.NewContext();
        // a need cannot exist without an External profile (the foreign key targets external_user_profiles)
        var staff = await Save(User.CreateInternal("Omar", "Staff", TestApp.NewEmail(), Language.En, Now).Value);
        ctx.UserAccessibilityNeeds.Add(new UserAccessibilityNeed(staff.Id, 1, Now));
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
        ctx.ChangeTracker.Clear();

        // CASCADE: deleting the profile removes its needs
        await ctx.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM users.external_user_profiles WHERE user_id = {user.Id}");
        Assert.Equal(0, await ctx.UserAccessibilityNeeds.CountAsync(n => n.UserId == user.Id));
    }

    [Fact]
    public async Task One_disability_type_serves_many_users_and_one_user_has_many_needs()
    {
        var a = NewUser(new DateOnly(1990, 1, 1)); a.ReplaceAccessibilityNeeds([3, 4], Now);
        var b = NewUser(new DateOnly(1991, 1, 1)); b.ReplaceAccessibilityNeeds([3], Now);
        await Save(a); await Save(b);
        await using var ctx = db.NewContext();
        Assert.Equal(2, await ctx.UserAccessibilityNeeds.CountAsync(n => n.UserId == a.Id));
        Assert.Equal(2, await ctx.UserAccessibilityNeeds.CountAsync(n => n.DisabilityTypeId == 3 && (n.UserId == a.Id || n.UserId == b.Id)));
    }

    [Fact]
    public async Task UserRuleAssignments_has_one_current_Rule_per_user()
    {
        var user = NewUser(new DateOnly(1990, 1, 1));
        await Save(user);
        await using var ctx = db.NewContext();
        var loaded = await ctx.Accounts.Include(u => u.CurrentRule).SingleAsync(u => u.Id == user.Id);
        Assert.Equal(RuleIds.Adult, loaded.CurrentRule!.RuleId);
        Assert.Equal(["UserId"], ctx.Model.FindEntityType(typeof(UserRuleAssignment))!.FindPrimaryKey()!.Properties.Select(p => p.Name).ToArray());
        Assert.Equal(UserErrors.RuleAlreadyAssigned, loaded.AssignRule(RuleIds.Parent, RuleChangeReason.DependentAdded, Now, null, null).Error);

        // the database refuses a second current Rule, even for a different Rule id
        var duplicate = await SqlError(() =>
            ctx.Database.ExecuteSqlInterpolatedAsync($"INSERT users.user_rule_assignments (user_id, rule_id, assigned_at) VALUES ({user.Id}, {RuleIds.Parent}, SYSUTCDATETIME())"));
        Assert.Contains("PRIMARY KEY", duplicate, StringComparison.OrdinalIgnoreCase);

        // replacing the current Rule updates the one row and records history
        Assert.True(loaded.ReplaceRule(RuleIds.Adult, RuleIds.Parent, RuleChangeReason.DependentAdded, Now, null, null).IsSuccess);
        await ctx.SaveChangesAsync();
        Assert.Equal(1, await ctx.UserRuleAssignments.CountAsync(a => a.UserId == user.Id));
        Assert.Equal(RuleIds.Parent, (await ctx.UserRuleAssignments.SingleAsync(a => a.UserId == user.Id)).RuleId);
        Assert.Equal(2, await ctx.UserRuleHistory.CountAsync(h => h.UserId == user.Id));
    }

    // ------------------------------------------------------------------ email and mobile uniqueness, name checks
    [Fact]
    public async Task Email_is_unique_on_the_normalized_form()
    {
        var email = TestApp.NewEmail();
        await Save(NewUser(new DateOnly(1990, 1, 1), email: email));
        var clash = NewUser(new DateOnly(1991, 1, 1), email: email.ToUpperInvariant());
        await using var ctx = db.NewContext();
        ctx.AddAccount(clash);
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
        var message = ex.GetBaseException().Message;
        Assert.True(message.Contains("ux_users_normalized_email") || message.Contains("ux_users_normalized_user_name"), message);   // the user name is the email address too
    }

    [Fact]
    public async Task Mobile_e164_may_be_shared_by_several_accounts_since_BR05_and_stays_indexed()
    {
        // BR05: dependents may share a mobile number (usually the Parent's). The database therefore no longer enforces uniqueness;
        // self-registration still refuses a mobile in use in the application (registration.mobile_taken, see the registration tests).
        var mobile = TestApp.NewMobile();
        var adult = await Save(NewUser(new DateOnly(1985, 1, 1), mobile));
        Assert.Equal(LifeStage.Adult, adult.LifeStage);
        Assert.Equal("+966" + mobile, adult.MobileE164);
        foreach (var dob in new[] { new DateOnly(2016, 1, 1), new DateOnly(2011, 1, 1) })   // a Child and a Teen with the same number
            Assert.Equal("+966" + mobile, (await Save(NewUser(dob, mobile))).MobileE164);

        var indexes = await Sql("SELECT name + ':' + CAST(is_unique AS varchar) AS [Value] FROM sys.indexes WHERE object_id = OBJECT_ID('users.external_user_profiles') AND name LIKE '%mobile_e164%'");
        Assert.Equal(["ix_external_user_profiles_mobile_e164:0"], indexes);
    }

    [Fact]
    public async Task Same_national_number_with_a_different_calling_code_is_a_different_number()
    {
        var mobile = TestApp.NewMobile();
        await Save(NewUser(new DateOnly(1985, 1, 1), mobile, code: "+966"));
        await Save(NewUser(new DateOnly(1986, 1, 1), mobile, code: "+968"));
    }

    [Fact]
    public async Task Internal_users_keep_an_optional_mobile_phone_that_is_not_unique()
    {
        await Save(User.CreateInternal("A", "Staff", TestApp.NewEmail(), Language.En, Now).Value);
        await Save(User.CreateInternal("B", "Staff", TestApp.NewEmail(), Language.En, Now).Value);      // no phone: no collision
        await Save(User.CreateInternal("C", "Staff", TestApp.NewEmail(), Language.En, Now, "+201012345678").Value);
        await Save(User.CreateInternal("D", "Staff", TestApp.NewEmail(), Language.En, Now, "+201012345678").Value);   // internal_users has no unique phone
    }

    [Fact]
    public async Task Names_accept_only_Arabic_or_English_letters_and_spaces()
    {
        var user = await Save(NewUser(new DateOnly(1990, 1, 1)));
        await using var ctx = db.NewContext();
        Assert.Contains("ck_users_first_name", await SqlError(() => ctx.Database.ExecuteSqlInterpolatedAsync($"UPDATE users.users SET first_name = N'Sara1' WHERE id = {user.Id}")));
        Assert.Contains("ck_users_last_name", await SqlError(() => ctx.Database.ExecuteSqlInterpolatedAsync($"UPDATE users.users SET last_name = N'OBrien-Smith' WHERE id = {user.Id}")));
        await ctx.Database.ExecuteSqlInterpolatedAsync($"UPDATE users.users SET first_name = N'سارة علي', last_name = N'Al Harbi' WHERE id = {user.Id}");   // Arabic and a space are fine
        Assert.True(User.CreateInternal("Omar2", "Staff", TestApp.NewEmail(), Language.En, Now).IsFailure);   // the domain refuses digits too
    }

    [Fact]
    public async Task Account_status_checks_hold_in_the_database()
    {
        var user = await Save(NewUser(new DateOnly(1990, 1, 1)));
        await using var ctx = db.NewContext();
        Assert.Contains("ck_users_account_status", await SqlError(() => ctx.Database.ExecuteSqlInterpolatedAsync($"UPDATE users.users SET account_status = 'Banned' WHERE id = {user.Id}")));
        Assert.Contains("ck_users_activation_expiry", await SqlError(() => ctx.Database.ExecuteSqlInterpolatedAsync($"UPDATE users.users SET account_status = 'PendingActivation' WHERE id = {user.Id}")));
        Assert.Contains("ck_users_user_type", await SqlError(() => ctx.Database.ExecuteSqlInterpolatedAsync($"UPDATE users.users SET user_type = 'Alien' WHERE id = {user.Id}")));
    }

    [Fact]
    public async Task UpdatedOn_also_moves_when_only_the_profile_row_changes()
    {
        await using var app = new TestApp(db);
        var (userId, _, _) = await app.RegisterAsync();
        var createdAt = app.Clock.Now.UtcDateTime;
        app.Clock.Advance(TimeSpan.FromHours(2));
        app.Current.UserId = userId;
        // same names, different gender: only external_user_profiles changes
        Assert.True((await app.Send(new UpdateMyProfileCommand("Sara", "Alharbi", Gender.Male, null))).IsSuccess);
        await using var ctx = db.NewContext();
        var user = await ctx.Accounts.AsNoTracking().SingleAsync(u => u.Id == userId);
        Assert.Equal(createdAt.AddHours(2), user.UpdatedOn);
        var profile = await ctx.ExternalUsers.AsNoTracking().SingleAsync(p => p.UserId == userId);
        Assert.Equal(createdAt.AddHours(2), profile.UpdatedOn);
    }

    [Fact]
    public async Task Internal_users_persist_with_their_own_profile_and_no_life_stage()
    {
        var user = User.CreateInternal("Omar", "Staff", TestApp.NewEmail(), Language.Ar, Now, "+201012345678", new DateOnly(1988, 3, 4)).Value;
        await Save(user);
        await using var ctx = db.NewContext();
        var loaded = await ctx.Accounts.Include(u => u.InternalUser).Include(u => u.ExternalUser).AsNoTracking().SingleAsync(u => u.Id == user.Id);
        Assert.Equal(UserType.Internal, loaded.UserType);
        Assert.NotNull(loaded.InternalUser);
        Assert.Null(loaded.ExternalUser);
        Assert.Null(loaded.LifeStage);
        Assert.Equal(new DateOnly(1988, 3, 4), loaded.InternalUser!.DateOfBirth);
        Assert.Equal("+201012345678", loaded.InternalUser.MobilePhone);
        Assert.Null(loaded.InternalUser.UpdatedBy);            // NULL means the system made the change
    }

    [Fact]
    public async Task Internal_user_profile_references_the_account_avatar_and_updater_with_foreign_keys()
    {
        var staff = await Save(User.CreateInternal("Omar", "Staff", TestApp.NewEmail(), Language.En, Now).Value);
        await using var ctx = db.NewContext();
        Assert.Contains("FOREIGN KEY", await SqlError(() => ctx.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT users.internal_users (user_id, avatar_id, updated_at) VALUES ({Guid.NewGuid()}, NULL, SYSUTCDATETIME())")), StringComparison.OrdinalIgnoreCase);   // no account
        Assert.Contains("FOREIGN KEY", await SqlError(() => ctx.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE users.internal_users SET avatar_id = 999 WHERE user_id = {staff.Id}")), StringComparison.OrdinalIgnoreCase);   // no such avatar
        Assert.Contains("FOREIGN KEY", await SqlError(() => ctx.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE users.internal_users SET updated_by_user_id = {Guid.NewGuid()} WHERE user_id = {staff.Id}")), StringComparison.OrdinalIgnoreCase);   // no such updater
    }

    [Fact]
    public async Task User_logins_hold_one_Google_or_Apple_identity_per_account()
    {
        await using var app = new TestApp(db);
        var (userId, _, _) = await app.RegisterAsync();
        await using var ctx = db.NewContext();
        Assert.Contains("ck_user_logins_provider", await SqlError(() => ctx.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT users.user_logins (login_provider, provider_key, user_id, provider_email, is_private_relay, created_at) VALUES ('Facebook', 'k', {userId}, 'a@b.co', 0, SYSUTCDATETIME())")));
        await ctx.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT users.user_logins (login_provider, provider_key, user_id, provider_email, is_private_relay, created_at) VALUES ('Google', 'k1', {userId}, 'a@b.co', 0, SYSUTCDATETIME())");
        Assert.Contains("ux_user_logins_user_id", await SqlError(() => ctx.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT users.user_logins (login_provider, provider_key, user_id, provider_email, is_private_relay, created_at) VALUES ('Apple', 'k2', {userId}, 'a@b.co', 0, SYSUTCDATETIME())")));
    }

    [Fact]
    public async Task Verification_lockouts_have_the_two_documented_scopes()
    {
        await using var ctx = db.NewContext();
        Assert.Contains("ck_verification_lockouts_scope", await SqlError(() => ctx.Database.ExecuteSqlRawAsync(
            "INSERT users.verification_lockouts (scope, scope_key, failed_count, updated_at) VALUES ('Login', 'x', 0, SYSUTCDATETIME())")));
        await ctx.Database.ExecuteSqlRawAsync("INSERT users.verification_lockouts (scope, scope_key, failed_count, updated_at) VALUES ('OtpEmail', 'x', 0, SYSUTCDATETIME())");
        await ctx.Database.ExecuteSqlRawAsync("INSERT users.verification_lockouts (scope, scope_key, failed_count, updated_at) VALUES ('AddDependent', 'x', 0, SYSUTCDATETIME())");
    }

    [Fact]
    public async Task Identity_stores_passwords_roles_and_logins_without_any_role_seeded()
    {
        await using var app = new TestApp(db);
        var (userId, _, password) = await app.RegisterAsync();
        await using var ctx = db.NewContext();
        var user = await ctx.Users.AsNoTracking().SingleAsync(u => u.Id == userId);     // Identity's user
        Assert.False(string.IsNullOrEmpty(user.PasswordHash));
        Assert.DoesNotContain(password, user.PasswordHash);            // only Identity's salted hash is stored
        Assert.True(user.LockoutEnabled);
        Assert.NotNull((await ctx.Accounts.AsNoTracking().SingleAsync(u => u.Id == userId)).PasswordChangedAt);
        Assert.Equal(0, await ctx.Roles.CountAsync());                 // roles are security roles; none are defined by the requirements
    }

    [Fact]
    public async Task RowVersion_detects_concurrent_changes()
    {
        var user = await Save(NewUser(new DateOnly(1990, 1, 1)));
        await using var first = db.NewContext();
        await using var second = db.NewContext();
        var a = await first.Accounts.SingleAsync(u => u.Id == user.Id);
        var b = await second.Accounts.SingleAsync(u => u.Id == user.Id);
        a.Rename("First", "Writer");
        b.Rename("Second", "Writer");
        await first.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public async Task UpdatedOn_is_maintained_automatically_when_a_user_is_modified()
    {
        await using var app = new TestApp(db);
        var (userId, _, _) = await app.RegisterAsync();
        var createdAt = app.Clock.Now.UtcDateTime;

        app.Clock.Advance(TimeSpan.FromHours(1));
        app.Current.UserId = userId;
        var updated = await app.Send(new UpdateMyProfileCommand("Renamed", "Person", Gender.Female, null));
        Assert.True(updated.IsSuccess, updated.Error?.Message);

        await using var ctx = db.NewContext();
        var user = await ctx.Accounts.AsNoTracking().SingleAsync(u => u.Id == userId);
        Assert.Equal("Renamed", user.FirstName);
        Assert.Equal(createdAt, user.CreatedAt);                       // creation time never changes
        Assert.Equal(createdAt.AddHours(1), user.UpdatedOn);          // UpdatedOn moved to the time of the change
        Assert.Equal(userId, user.UpdatedBy);

        // a save that changes nothing leaves UpdatedOn alone
        app.Clock.Advance(TimeSpan.FromHours(1));
        await app.Send(new UpdateMyProfileCommand("Renamed", "Person", Gender.Female, null));
        await using var ctx2 = db.NewContext();
        Assert.Equal(createdAt.AddHours(1), (await ctx2.Accounts.AsNoTracking().SingleAsync(u => u.Id == userId)).UpdatedOn);
    }

    [Fact]
    public async Task Rule_history_and_login_audit_are_append_only()
    {
        await using var app = new TestApp(db);
        var (userId, email, password) = await app.RegisterAsync();
        await app.LoginAsync(email, password);

        await app.WithScope(async sp =>
        {
            var ctx = sp.GetRequiredService<UsersIdentityDbContext>();
            var history = await ctx.UserRuleHistory.FirstAsync(h => h.UserId == userId);
            ctx.UserRuleHistory.Remove(history);
            await Assert.ThrowsAsync<InvalidOperationException>(() => ctx.SaveChangesAsync());
            ctx.ChangeTracker.Clear();

            var audit = await ctx.LoginAudits.FirstAsync(a => a.UserId == userId);
            ctx.Entry(audit).Property(a => a.Outcome).CurrentValue = LoginOutcome.Locked;
            await Assert.ThrowsAsync<InvalidOperationException>(() => ctx.SaveChangesAsync());
            return true;
        });
    }
}
