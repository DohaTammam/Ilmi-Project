using System.Text.RegularExpressions;
using FluentValidation;
using Ilmi.Modules.Platform.Contracts.Services;
using Ilmi.Modules.Support.Application.Abstractions;
using Ilmi.Modules.Support.Application.Common;
using Ilmi.Modules.Support.Application.Dtos;
using Ilmi.Modules.Support.Domain.Entities;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;

namespace Ilmi.Modules.Support.Application.Commands.Tickets;

// ============================================================ Contact Us: submit a ticket (UC019). Guests and signed-in users.
/// <summary>
/// The contact details are a snapshot as typed, also for a signed-in user. The title is deferred (Q15) and attachments are not
/// accepted yet (no file storage), so neither is part of the request.
/// </summary>
public sealed record SubmitSupportTicketCommand(
    short TicketTypeId, string FirstName, string LastName, string Email, short MobileCountryId, string MobileNationalNumber,
    string Description) : ICommand<TicketSubmittedDto>;

public sealed partial class SubmitSupportTicketValidator : AbstractValidator<SubmitSupportTicketCommand>
{
    public SubmitSupportTicketValidator()
    {
        RuleFor(x => x.TicketTypeId).GreaterThan((short)0).WithMessage("The type of inquiry is required.");
        // The same name rule as user accounts (G13); the database enforces it too (ck_support_tickets_*_name).
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(250).Must(IsName)
            .WithMessage("The first name may contain only Arabic or English letters and spaces.");
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(250).Must(IsName)
            .WithMessage("The last name may contain only Arabic or English letters and spaces.");
        RuleFor(x => x.Email).Must(IsEmail).WithMessage("A valid email address is required.");
        RuleFor(x => x.MobileCountryId).GreaterThan((short)0).WithMessage("The mobile country is required.");
        RuleFor(x => x.MobileNationalNumber).NotEmpty().Matches(@"^\d{4,15}$").WithMessage("The mobile number must be 4 to 15 digits.");
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2500).WithMessage("The description is required (max 2500 characters).");
    }

    /// <summary>Arabic or English letters and spaces only (G13), as for user accounts.</summary>
    internal static bool IsName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= 250 &&
        value.Trim().All(c => c == ' ' || (c is >= 'A' and <= 'Z') || (c is >= 'a' and <= 'z') || (c is >= 'ء' and <= 'ي'));

    /// <summary>The account email pattern; the limit is the column length (254).</summary>
    internal static bool IsEmail(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= 254 && EmailPattern().IsMatch(value.Trim());

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}

public sealed class SubmitSupportTicketHandler(
    IValidator<SubmitSupportTicketCommand> validator, ISupportTicketRepository tickets, ICountryDirectory countries,
    ICurrentUser current, IUnitOfWork uow, TimeProvider clock) : ICommandHandler<SubmitSupportTicketCommand, TicketSubmittedDto>
{
    public async Task<Result<TicketSubmittedDto>> HandleAsync(SubmitSupportTicketCommand c, CancellationToken ct)
    {
        if (await validator.CheckAsync(c, ct) is { } invalid) return invalid;
        var type = await tickets.GetTicketTypeAsync(c.TicketTypeId, ct);
        if (type is null || !type.IsActive) return SupportErrors.UnknownTicketType;
        // mobile_country_id is a logical reference to Platform: checked through its Contracts (no foreign key).
        var country = await countries.FindAsync(c.MobileCountryId, ct);
        if (country is null || !country.IsActive) return SupportErrors.UnknownCountry;
        if (c.MobileNationalNumber.Length < country.MinLength || c.MobileNationalNumber.Length > country.MaxLength) return SupportErrors.MobileLengthInvalid;

        var ticket = new SupportTicket(SequentialGuid.Create(), type.Id, current.UserId, c.FirstName.Trim(), c.LastName.Trim(), c.Email.Trim(),
            c.MobileCountryId, c.MobileNationalNumber, title: null, c.Description.Trim(), clock.GetUtcNow().UtcDateTime);
        tickets.Add(ticket);
        await uow.SaveChangesAsync(ct);                         // the database assigns the ticket number (support.ticket_number_seq)
        return new TicketSubmittedDto(ticket.Id, ticket.TicketNumber, ticket.SubmittedAt);
    }
}
