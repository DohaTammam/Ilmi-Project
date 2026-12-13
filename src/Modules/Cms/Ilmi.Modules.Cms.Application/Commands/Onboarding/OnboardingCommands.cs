using FluentValidation;
using Ilmi.Modules.Cms.Application.Abstractions;
using Ilmi.Modules.Cms.Application.Common;
using Ilmi.Modules.Cms.Application.Dtos;
using Ilmi.Modules.Cms.Domain.Entities;
using Ilmi.Modules.Cms.Domain.Enums;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Cms.Application.Commands.Onboarding;

// ============================================================ mobile onboarding (G12): shown once per device. Guests included.
/// <summary>
/// Records that the device finished the onboarding screens. A valid session also records the user. Idempotent per device and user:
/// a repeat returns the first completion instead of adding a row. <c>Platform</c> is optional: <c>iOS</c> or <c>Android</c> (any case).
/// It is text, not the enum, because Users &amp; Identity exposes its own DevicePlatform enum and the API schema names must be unique.
/// </summary>
public sealed record CompleteOnboardingCommand(string DeviceId, string? Platform = null) : ICommand<OnboardingStatusDto>
{
    internal DevicePlatform? ParsedPlatform => Enum.TryParse<DevicePlatform>(Platform, ignoreCase: true, out var p) ? p : null;
}

public sealed class CompleteOnboardingValidator : AbstractValidator<CompleteOnboardingCommand>
{
    public CompleteOnboardingValidator()
    {
        RuleFor(x => x.DeviceId).NotEmpty().MaximumLength(100).Must(id => id is null || id.Trim().All(c => c is > ' ' and <= '~'))
            .WithMessage("The device id is 1-100 visible ASCII characters.");
        RuleFor(x => x.Platform).Must(p => Enum.GetNames<DevicePlatform>().Contains(p, StringComparer.OrdinalIgnoreCase))
            .When(x => x.Platform is not null).WithMessage("The platform must be iOS or Android.");
    }
}

public sealed class CompleteOnboardingHandler(
    IValidator<CompleteOnboardingCommand> validator, ICurrentUser current, IOnboardingRepository onboarding, IUnitOfWork uow, TimeProvider clock)
    : ICommandHandler<CompleteOnboardingCommand, OnboardingStatusDto>
{
    public async Task<Result<OnboardingStatusDto>> HandleAsync(CompleteOnboardingCommand c, CancellationToken ct)
    {
        if (await validator.CheckAsync(c, ct) is { } invalid) return invalid;
        var deviceId = c.DeviceId.Trim();
        var existing = await onboarding.GetAsync(deviceId, current.UserId, ct);
        if (existing is not null) return new OnboardingStatusDto(deviceId, true, existing.CompletedAt);

        var now = clock.GetUtcNow().UtcDateTime;
        now = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMillisecond));         // completed_at is datetime2(3)
        var completion = new OnboardingCompletion(current.UserId, deviceId, c.ParsedPlatform, now);
        onboarding.Add(completion);
        await uow.SaveChangesAsync(ct);
        return new OnboardingStatusDto(deviceId, true, completion.CompletedAt);
    }
}

/// <summary>Has this device finished onboarding (by anyone, signed in or not)? Public.</summary>
public sealed record GetOnboardingStatusQuery(string DeviceId) : IQuery<OnboardingStatusDto>;

public sealed class GetOnboardingStatusValidator : AbstractValidator<GetOnboardingStatusQuery>
{
    public GetOnboardingStatusValidator() =>
        RuleFor(x => x.DeviceId).NotEmpty().MaximumLength(100).WithMessage("The device id is 1-100 characters.");
}

public sealed class GetOnboardingStatusHandler(IValidator<GetOnboardingStatusQuery> validator, IOnboardingRepository onboarding)
    : IQueryHandler<GetOnboardingStatusQuery, OnboardingStatusDto>
{
    public async Task<Result<OnboardingStatusDto>> HandleAsync(GetOnboardingStatusQuery q, CancellationToken ct)
    {
        if (await validator.CheckAsync(q, ct) is { } invalid) return invalid;
        var deviceId = q.DeviceId.Trim();
        var first = await onboarding.GetFirstForDeviceAsync(deviceId, ct);
        return new OnboardingStatusDto(deviceId, first is not null, first?.CompletedAt);
    }
}
