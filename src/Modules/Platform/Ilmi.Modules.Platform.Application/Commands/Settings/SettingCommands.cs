using FluentValidation;
using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Application.Common;
using Ilmi.Modules.Platform.Application.Dtos;
using Ilmi.Modules.Platform.Domain.Entities;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Platform.Application.Commands.Settings;

/// <summary>
/// Changes the value of an existing setting. Any signed-in user may call it (decided for this phase). Settings are never created or
/// deleted here. The key comes from the route; the value is checked against the setting's type by the entity.
/// </summary>
public sealed record ChangeSettingCommand(string Key, string Value) : ICommand<SettingDto>;

public sealed class ChangeSettingValidator : AbstractValidator<ChangeSettingCommand>
{
    public ChangeSettingValidator()
    {
        RuleFor(x => x.Key).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Value).NotNull().MaximumLength(SystemSetting.MaxValueLength).WithMessage("The value is required (max 500 characters).");
    }
}

public sealed class ChangeSettingHandler(
    IValidator<ChangeSettingCommand> validator, ICurrentUser current, ISettingRepository settings, IUnitOfWork uow)
    : ICommandHandler<ChangeSettingCommand, SettingDto>
{
    public async Task<Result<SettingDto>> HandleAsync(ChangeSettingCommand c, CancellationToken ct)
    {
        if (await validator.CheckAsync(c, ct) is { } invalid) return invalid;
        if (current.UserId is not { } userId) return PlatformApplicationErrors.Unauthenticated;
        var setting = await settings.GetAsync(c.Key, ct);
        if (setting is null) return PlatformApplicationErrors.SettingNotFound;
        var changed = setting.ChangeValue(c.Value, userId);
        if (changed.IsFailure) return changed.Error!;
        await uow.SaveChangesAsync(ct);                         // updated_at is set by the audit interceptor
        return setting.ToDto();
    }
}
