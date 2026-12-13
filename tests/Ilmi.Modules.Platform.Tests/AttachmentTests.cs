using System.Security.Cryptography;
using System.Text;
using Ilmi.Modules.Platform.Application;
using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Contracts.Dtos;
using Ilmi.Modules.Platform.Contracts.Services;
using Ilmi.Modules.Platform.Domain.Entities;
using Ilmi.Modules.Platform.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Platform.Tests;

/// <summary>Records what would be written to object storage.</summary>
public sealed class InMemoryFileStorage : IFileStorage
{
    public Dictionary<string, (byte[] Bytes, string ContentType)> Files { get; } = [];

    public async Task SaveAsync(string storagePath, Stream content, string contentType, CancellationToken ct)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, ct);
        Files[storagePath] = (copy.ToArray(), contentType);
    }
}

public class AttachmentDomainTests
{
    private static readonly DateTime Now = new(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Register_keeps_only_the_file_name_lower_cases_the_extension_and_generates_the_storage_name()
    {
        var a = Attachment.Register(@"C:\Users\sara\Report.Final.PDF", "application/pdf", 1200, null, null, Now).Value;
        Assert.Equal("Report.Final.PDF", a.OriginalFileName);
        Assert.Equal("pdf", a.FileExtension);
        Assert.Equal($"{a.Id:N}.pdf", a.StoredFileName);
        Assert.Equal($"attachments/{a.StoredFileName}", a.StoragePath);
        Assert.False(a.IsDeleted);
        Assert.Equal(Now, a.UploadedAt);
    }

    [Theory]
    [InlineData("", "application/pdf", 10, "attachment.file_name_invalid")]
    [InlineData("no-extension", "application/pdf", 10, "attachment.extension_invalid")]
    [InlineData("file.", "application/pdf", 10, "attachment.extension_invalid")]
    [InlineData("file.toolongextension", "application/pdf", 10, "attachment.extension_invalid")]
    [InlineData("file.p-f", "application/pdf", 10, "attachment.extension_invalid")]
    [InlineData("file.pdf", "", 10, "attachment.content_type_invalid")]
    [InlineData("file.pdf", "application/pdf", 0, "attachment.empty")]
    public void Register_refuses_a_file_that_breaks_a_catalogue_rule(string name, string type, long size, string code) =>
        Assert.Equal(code, Attachment.Register(name, type, size, null, null, Now).Error!.Code);

    [Fact]
    public void A_hash_must_be_32_bytes()
    {
        Assert.Equal("attachment.hash_invalid", Attachment.Register("a.png", "image/png", 5, [1, 2, 3], null, Now).Error!.Code);
        Assert.True(Attachment.Register("a.png", "image/png", 5, new byte[32], null, Now).IsSuccess);
    }

    [Fact]
    public void Soft_delete_is_idempotent_and_keeps_the_first_time_and_actor()
    {
        var a = Attachment.Register("a.png", "image/png", 5, null, null, Now).Value;
        var first = Guid.NewGuid();
        a.SoftDelete(first, Now);
        a.SoftDelete(Guid.NewGuid(), Now.AddHours(1));
        Assert.True(a.IsDeleted);
        Assert.Equal((Now, first), (a.DeletedAt!.Value, a.DeletedBy!.Value));
    }
}

[Collection("sql")]
public class AttachmentDirectoryTests(SqlServerFixture db)
{
    private ServiceProvider Services(IFileStorage? storage = null)
    {
        var services = new ServiceCollection();
        if (storage is not null) services.AddSingleton(storage);    // before Infrastructure, which only TryAdds the unconfigured default
        services.AddPlatformApplication();
        services.AddPlatformInfrastructure(db.ConnectionString);
        return services.BuildServiceProvider();
    }

    private static async Task<T> InScope<T>(ServiceProvider sp, Func<IAttachmentDirectory, Task<T>> work)
    {
        await using var scope = sp.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<IAttachmentDirectory>());
    }

    private static AttachmentUploadDto Upload(string content, string name = "receipt.PDF", Guid? by = null) =>
        new(new MemoryStream(Encoding.UTF8.GetBytes(content)), name, "application/pdf", by);

    [Fact]
    public async Task An_upload_is_stored_and_registered_with_its_size_and_hash_and_can_be_read_back()
    {
        var storage = new InMemoryFileStorage();
        await using var sp = Services(storage);
        var user = Guid.NewGuid();

        var result = await InScope(sp, d => d.UploadAsync(Upload("hello ilmi", by: user)));
        Assert.Equal(AttachmentUploadOutcome.Stored, result.Outcome);
        var dto = result.Attachment!;
        Assert.Equal(("receipt.PDF", "pdf", "application/pdf", 10L, user), (dto.OriginalFileName, dto.FileExtension, dto.ContentType, dto.SizeBytes, dto.UploadedByUserId!.Value));
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("hello ilmi"))), dto.Sha256);

        await using var ctx = db.NewContext();
        var row = await ctx.Attachments.AsNoTracking().SingleAsync(a => a.Id == dto.Id);
        Assert.Equal("hello ilmi", Encoding.UTF8.GetString(storage.Files[row.StoragePath].Bytes));   // the bytes went to storage, under the generated path
        Assert.Equal("application/pdf", storage.Files[row.StoragePath].ContentType);

        Assert.Equal(dto, await InScope(sp, d => d.GetAsync(dto.Id)));
    }

    [Fact]
    public async Task Without_configured_storage_the_upload_is_refused_and_nothing_is_registered()
    {
        await using var sp = Services();          // the host default: UnconfiguredFileStorage
        await using var ctx = db.NewContext();
        var before = await ctx.Attachments.CountAsync();

        var result = await InScope(sp, d => d.UploadAsync(Upload("x")));
        Assert.Equal((AttachmentUploadOutcome.StorageNotConfigured, "integration.not_configured"), (result.Outcome, result.ErrorCode));
        Assert.Null(result.Attachment);
        Assert.Equal(before, await ctx.Attachments.CountAsync());
    }

    [Fact]
    public async Task An_invalid_upload_is_refused_before_anything_is_stored()
    {
        var storage = new InMemoryFileStorage();
        await using var sp = Services(storage);
        var empty = await InScope(sp, d => d.UploadAsync(Upload("")));
        var noExtension = await InScope(sp, d => d.UploadAsync(Upload("x", name: "README")));
        Assert.Equal((AttachmentUploadOutcome.Invalid, "attachment.empty"), (empty.Outcome, empty.ErrorCode));
        Assert.Equal("attachment.extension_invalid", noExtension.ErrorCode);
        Assert.Empty(storage.Files);
    }

    [Fact]
    public async Task A_soft_deleted_attachment_is_hidden_and_unknown_ids_are_reported()
    {
        await using var sp = Services(new InMemoryFileStorage());
        var id = (await InScope(sp, d => d.UploadAsync(Upload("to delete")))).Attachment!.Id;
        var by = Guid.NewGuid();

        Assert.True(await InScope(sp, d => d.SoftDeleteAsync(id, by)));
        Assert.True(await InScope(sp, d => d.SoftDeleteAsync(id, Guid.NewGuid())));     // idempotent
        Assert.Null(await InScope(sp, d => d.GetAsync(id)));
        Assert.False(await InScope(sp, d => d.SoftDeleteAsync(Guid.NewGuid(), by)));
        Assert.Null(await InScope(sp, d => d.GetAsync(Guid.NewGuid())));

        await using var ctx = db.NewContext();
        var row = await ctx.Attachments.AsNoTracking().SingleAsync(a => a.Id == id);   // the row stays: soft delete only
        Assert.True(row.IsDeleted);
        Assert.Equal(by, row.DeletedBy);
        Assert.NotNull(row.DeletedAt);
    }

    [Fact]
    public async Task The_database_enforces_size_soft_delete_consistency_and_unique_storage_paths()
    {
        await using var ctx = db.NewContext();
        const string Columns = "id, original_file_name, stored_file_name, file_extension, content_type, size_bytes, storage_path, is_deleted, deleted_at";
        async Task<string> Insert(string values) =>
            (await Assert.ThrowsAnyAsync<Exception>(() => ctx.Database.ExecuteSqlRawAsync($"INSERT platform.attachments ({Columns}) VALUES ({values})")))
                .GetBaseException().Message;

        Assert.Contains("ck_attachments_size_bytes", await Insert($"NEWID(), 'a.pdf', 'x.pdf', 'pdf', 'application/pdf', 0, 'p/{Guid.NewGuid()}', 0, NULL"));
        Assert.Contains("ck_attachments_soft_delete", await Insert($"NEWID(), 'a.pdf', 'x.pdf', 'pdf', 'application/pdf', 5, 'p/{Guid.NewGuid()}', 1, NULL"));
        Assert.Contains("ck_attachments_soft_delete", await Insert($"NEWID(), 'a.pdf', 'x.pdf', 'pdf', 'application/pdf', 5, 'p/{Guid.NewGuid()}', 0, SYSUTCDATETIME()"));

        var path = $"p/{Guid.NewGuid()}";
        await ctx.Database.ExecuteSqlRawAsync($"INSERT platform.attachments ({Columns}) VALUES (NEWID(), 'a.pdf', 'x.pdf', 'pdf', 'application/pdf', 5, '{path}', 0, NULL)");
        Assert.Contains("ux_attachments_storage_path", await Insert($"NEWID(), 'b.pdf', 'y.pdf', 'pdf', 'application/pdf', 5, '{path}', 0, NULL"));
    }

    [Fact]
    public void The_host_registers_the_attachment_contract_with_the_unconfigured_storage_by_default()
    {
        using var sp = Services();
        using var scope = sp.CreateScope();
        Assert.IsType<Ilmi.Modules.Platform.Application.Services.AttachmentDirectoryService>(scope.ServiceProvider.GetRequiredService<IAttachmentDirectory>());
        Assert.IsType<Ilmi.Modules.Platform.Infrastructure.ExternalServices.UnconfiguredFileStorage>(scope.ServiceProvider.GetRequiredService<IFileStorage>());
    }
}
