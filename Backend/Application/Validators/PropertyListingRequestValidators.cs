using Application.DTOs;
using Domain.Enums;
using FluentValidation;
using System.Text.RegularExpressions;

namespace Application.Validators;

public sealed class CreatePropertyListingRequestValidator : AbstractValidator<CreatePropertyListingRequest>
{
    private static bool IsValidPhoneFormat(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return false;
        var trimmed = phone.Trim();
        return Regex.IsMatch(trimmed, @"^\+?[0-9\s\-()]{8,20}$") && trimmed.Count(char.IsDigit) >= 8;
    }

    public CreatePropertyListingRequestValidator()
    {
        RuleFor(x => x.VillageId)
            .GreaterThan(0)
            .When(x => x.VillageId.HasValue)
            .WithMessage("Selected village is invalid.");

        RuleFor(x => x.ZoneId)
            .GreaterThan(0)
            .When(x => x.ZoneId.HasValue)
            .WithMessage("Selected zone is invalid.");

        RuleFor(x => x.ManualVillageName)
            .MaximumLength(160)
            .When(x => !string.IsNullOrWhiteSpace(x.ManualVillageName))
            .WithMessage("Village name cannot exceed 160 characters.");

        RuleFor(x => x.ManualZoneName)
            .MaximumLength(160)
            .When(x => !string.IsNullOrWhiteSpace(x.ManualZoneName))
            .WithMessage("Zone name cannot exceed 160 characters.");

        RuleFor(x => x)
            .Must(x => (x.VillageId.HasValue && x.VillageId.Value > 0) || !string.IsNullOrWhiteSpace(x.ManualVillageName))
            .OverridePropertyName("VillageId")
            .WithMessage("Village is required — select a village or enter its name.");

        RuleFor(x => x)
            .Must(x => !x.ZoneId.HasValue || (x.VillageId.HasValue && x.VillageId.Value > 0))
            .OverridePropertyName("ZoneId")
            .WithMessage("A database zone can only be selected alongside an existing village.");

        RuleFor(x => x.Purpose)
            .Must(p => string.IsNullOrWhiteSpace(p)
                || p.Trim().Equals("Sale", StringComparison.OrdinalIgnoreCase)
                || p.Trim().Equals("Rent", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Purpose must be Sale or Rent.");

        RuleFor(x => x.BuildingNumber)
            .NotEmpty().WithMessage("Building number is required.")
            .MaximumLength(64).WithMessage("Building number cannot exceed 64 characters.");

        RuleFor(x => x.UnitNumber)
            .NotEmpty().WithMessage("Property / Unit number is required.")
            .MaximumLength(64).WithMessage("Property / Unit number cannot exceed 64 characters.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(32).WithMessage("Phone number cannot exceed 32 characters.")
            .Must(IsValidPhoneFormat).WithMessage("Please enter a valid phone number.");

        RuleFor(x => x.WhatsAppNumber)
            .MaximumLength(32).WithMessage("WhatsApp number cannot exceed 32 characters.")
            .Must(IsValidPhoneFormat).WithMessage("Please enter a valid WhatsApp number.")
            .When(x => !string.IsNullOrWhiteSpace(x.WhatsAppNumber));
    }
}

public sealed class UpdateListingRequestStatusValidator : AbstractValidator<UpdateListingRequestStatusRequest>
{
    public UpdateListingRequestStatusValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty().WithMessage("Status is required.")
            .Must(s => Enum.TryParse<ListingRequestStatus>(s, true, out _))
            .WithMessage("Status must be one of: Pending, Contacted, InspectionScheduled, Inspected, Completed, Rejected.");

        RuleFor(x => x.AdminNotes)
            .MaximumLength(2000).When(x => !string.IsNullOrEmpty(x.AdminNotes));
    }
}

