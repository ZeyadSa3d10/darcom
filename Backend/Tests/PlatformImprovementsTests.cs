using Application;
using Application.DTOs;
using Application.Features.ViewingRequests.Commands;
using Application.Features.ViewingRequests.Queries;
using Application.Security;
using Application.Services;
using Application.Storage;
using Application.Stores;
using Application.Validators;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Stores;
using Infrastructure.Security;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Tests;

public sealed class PlatformImprovementsTests
{
    private sealed class StubEmailSender : IEmailSender
    {
        public Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
            => Task.FromResult(true);
    }

    private sealed class StubGoogleValidator : IGoogleTokenValidator
    {
        public Task<GoogleUserPayload?> ValidateAsync(string idToken, CancellationToken ct = default)
            => Task.FromResult<GoogleUserPayload?>(null);
    }

    private sealed class StubPrivateStorage : IPrivateDocumentStorage
    {
        public Task<string> SavePrivateDocumentAsync(Stream content, string fileName, string contentType, string folder, CancellationToken ct = default)
            => Task.FromResult($"{folder}/{fileName}");

        public Task<(Stream Stream, string ContentType)?> GetPrivateDocumentAsync(string relativePath, CancellationToken ct = default)
            => Task.FromResult<(Stream, string)?>(null);

        public Task DeletePrivateDocumentAsync(string relativePath, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private sealed class StubNotifier : IAdminRealtimeNotifier
    {
        public Task NotifyAdminsAsync(
            string type,
            string title,
            string message,
            int? relatedEntityId = null,
            string? relatedEntityType = null,
            string? eventKey = null,
            CancellationToken ct = default)
            => Task.CompletedTask;
    }

    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        var dbName = $"DarcomPlatformImprovements_{Guid.NewGuid():N}";

        services.AddLogging();
        services.AddMemoryCache();
        services.AddDbContext<DarcomDbContext>(o =>
            o.UseInMemoryDatabase(dbName)
             .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

        services.AddScoped<IPasswordHasher<User>, LegacyCompatiblePasswordHasher>();
        services.AddIdentityCore<User>(o =>
        {
            o.User.RequireUniqueEmail = true;
            o.Password.RequireDigit = true;
            o.Password.RequireLowercase = true;
            o.Password.RequireUppercase = true;
            o.Password.RequireNonAlphanumeric = false;
            o.Password.RequiredLength = 8;
        })
        .AddRoles<Role>()
        .AddEntityFrameworkStores<DarcomDbContext>();

        services.Configure<JwtOptions>(o =>
        {
            o.Issuer = "DarcomTest";
            o.Audience = "DarcomTest";
            o.Key = "TEST-ONLY-darcom-jwt-signing-key-32-chars-minimum!!";
            o.AccessTokenMinutes = 15;
            o.RefreshTokenDays = 7;
        });

        services.Configure<EmailOtpOptions>(o =>
        {
            o.ExpiryMinutes = 5;
            o.ResendCooldownSeconds = 60;
            o.MaxAttempts = 5;
            o.SecretPepper = "test-pepper";
        });

        services.AddSingleton<IAdminRealtimeNotifier, StubNotifier>();
        services.AddSingleton<IEmailSender, StubEmailSender>();
        services.AddSingleton<IGoogleTokenValidator, StubGoogleValidator>();
        services.AddSingleton<IPrivateDocumentStorage, StubPrivateStorage>();

        services.AddScoped<IPropertyStore, PropertyStore>();
        services.AddScoped<IRequestStore, RequestStore>();
        services.AddScoped<IEngagementStore, EngagementStore>();
        services.AddScoped<IAuthStore, AuthStore>();
        services.AddScoped<IAdminStore, AdminStore>();
        services.AddScoped<IAuditWriter, AuditWriter>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IOtpService, OtpService>();
        services.AddScoped<IEmailOtpService, EmailOtpService>();

        services.AddScoped<IPropertyService, PropertyService>();
        services.AddScoped<IRequestService, RequestService>();
        services.AddScoped<ISellerService, SellerService>();
        services.AddScoped<IInquiryService, InquiryService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<INotificationService, NotificationService>();

        services.AddApplicationLayer();

        var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DarcomDbContext>();
        var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<Role>>();
        foreach (var r in new[] { "Admin", "Agent", "Seller", "Buyer", "Broker" })
            roleMgr.CreateAsync(new Role { Name = r }).GetAwaiter().GetResult();

        db.Cities.Add(new City { Id = 1, Name = "North Coast", Slug = "north-coast", Country = "Egypt" });
        db.Locations.Add(new Location { Id = 1, CityId = 1, Name = "Sidi Abdel Rahman" });
        db.PropertyTypes.Add(new PropertyType { Id = 1, Name = "Chalet", Slug = "chalet" });
        db.Villages.AddRange(
            new Village { Id = 1, Name = "Marassi", NameAr = "مراسي", Slug = "marassi", IsActive = true },
            new Village { Id = 2, Name = "Hacienda Bay", NameAr = "هاسيندا باي", Slug = "hacienda-bay", IsActive = true });
        db.Zones.AddRange(
            new Zone { Id = 1, VillageId = 1, Name = "Marina", NameAr = "مارينا", Slug = "marina", IsActive = true },
            new Zone { Id = 2, VillageId = 2, Name = "Senior", NameAr = "سينيور", Slug = "senior", IsActive = true });
        db.SaveChanges();

        return provider;
    }

    private static async Task<User> CreateUserAsync(ServiceProvider provider, string email, string role, string? phone = null)
    {
        using var scope = provider.CreateScope();
        var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = email,
            Email = email,
            FullName = email.Split('@')[0],
            PhoneNumber = phone,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        await userMgr.CreateAsync(user, "TestPass123!");
        await userMgr.AddToRoleAsync(user, role);
        return user;
    }

    [Fact]
    public async Task PropertyQuery_Filters_By_Developer_With_Purpose_Sort_And_Pagination()
    {
        using var provider = BuildContainer();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DarcomDbContext>();
        var props = scope.ServiceProvider.GetRequiredService<IPropertyService>();

        db.Properties.AddRange(
            new Property { Id = 101, Title = "Emaar Chalet 1", Slug = "emaar-1", ReferenceNumber = "DAR-101", Price = 8_000_000, Purpose = PropertyPurpose.Sale, Status = PropertyStatus.Published, PropertyTypeId = 1, VillageId = 1, LocationId = 1, Developer = "Emaar Misr" },
            new Property { Id = 102, Title = "Emaar Villa 2", Slug = "emaar-2", ReferenceNumber = "DAR-102", Price = 18_000_000, Purpose = PropertyPurpose.Sale, Status = PropertyStatus.Published, PropertyTypeId = 1, VillageId = 1, LocationId = 1, Developer = "Emaar Misr" },
            new Property { Id = 103, Title = "Emaar Rental 3", Slug = "emaar-3", ReferenceNumber = "DAR-103", Price = 25_000, Purpose = PropertyPurpose.Rent, Status = PropertyStatus.Published, PropertyTypeId = 1, VillageId = 1, LocationId = 1, Developer = "Emaar Misr" },
            new Property { Id = 104, Title = "TMG SouthMed Residence", Slug = "tmg-1", ReferenceNumber = "DAR-104", Price = 12_000_000, Purpose = PropertyPurpose.Sale, Status = PropertyStatus.Published, PropertyTypeId = 1, VillageId = 2, LocationId = 1, Developer = "Talaat Moustafa" }
        );
        await db.SaveChangesAsync();

        // Filter by Emaar Misr + Sale sorted by price_desc
        var emaarSale = await props.SearchAsync(new PropertyQuery
        {
            Developer = "Emaar Misr",
            Purpose = "Sale",
            Sort = "price_desc",
            Page = 1,
            PageSize = 1
        }, isAdmin: false);

        Assert.True(emaarSale.Succeeded);
        Assert.Equal(2, emaarSale.Data!.TotalCount);
        Assert.Equal(2, emaarSale.Data.TotalPages);
        Assert.Single(emaarSale.Data.Data);
        Assert.Equal("Emaar Villa 2", emaarSale.Data.Data[0].Title);

        // TMG alias must match "Talaat Moustafa"
        var tmgAlias = await props.SearchAsync(new PropertyQuery { Developer = "TMG", Purpose = "Sale" }, isAdmin: false);
        Assert.True(tmgAlias.Succeeded);
        Assert.Single(tmgAlias.Data!.Data);
        Assert.Equal("TMG SouthMed Residence", tmgAlias.Data.Data[0].Title);
    }

    [Fact]
    public async Task RequestProperty_Saves_And_Updates_Customer_Phone_And_WhatsApp_On_User()
    {
        using var provider = BuildContainer();
        var customer = await CreateUserAsync(provider, "customer@darcom.test", "Buyer", phone: null);

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DarcomDbContext>();
        var requests = scope.ServiceProvider.GetRequiredService<IRequestService>();
        var users = scope.ServiceProvider.GetRequiredService<IUserService>();

        db.Properties.Add(new Property
        {
            Id = 201,
            Title = "Marassi Beach Chalet",
            Slug = "marassi-beach-chalet",
            ReferenceNumber = "DAR-201",
            Price = 15_000,
            Purpose = PropertyPurpose.Rent,
            Status = PropertyStatus.Published,
            PropertyTypeId = 1,
            VillageId = 1,
            LocationId = 1
        });
        await db.SaveChangesAsync();

        // First submission: customer supplies Phone + separate WhatsApp number
        var bookingRes = await requests.CreateBookingAsync(customer.Id, new CreateBookingRequest(
            201, "Customer Name", "customer@darcom.test", "01012345678",
            DateTime.UtcNow.Date.AddDays(5), "1 Week", "Summer holiday",
            DateTime.UtcNow.Date.AddDays(12), WhatsAppNumber: "01198765432"));

        Assert.True(bookingRes.Succeeded);
        Assert.Equal("01198765432", bookingRes.Data!.WhatsAppNumber);

        // User profile now exposes BOTH numbers for prefill
        var me1 = await users.GetMeAsync(customer.Id);
        Assert.True(me1.Succeeded);
        Assert.Equal("01012345678", me1.Data!.PhoneNumber);
        Assert.Equal("01198765432", me1.Data.WhatsAppNumber);

        // Subsequent submission with edited WhatsApp/Phone updates DB cleanly
        var reqRes = await requests.CreateRequirementAsync(customer.Id, new CreatePropertyRequirementRequest(
            "Customer Name", "customer@darcom.test", "01222223333", "Rent",
            1, 1, null, 10000, 30000, 3, DateTime.UtcNow.Date.AddDays(20), DateTime.UtcNow.Date.AddDays(27),
            null, "Updated contact numbers", WhatsAppNumber: "01555556666"));

        Assert.True(reqRes.Succeeded);
        var me2 = await users.GetMeAsync(customer.Id);
        Assert.Equal("01222223333", me2.Data!.PhoneNumber);
        Assert.Equal("01555556666", me2.Data.WhatsAppNumber);
    }

    [Fact]
    public async Task MyListingRequests_AreScopedToTheCustomer_AndIncludeOnlyPublicPropertyRouteData()
    {
        using var provider = BuildContainer();
        var first = await CreateUserAsync(provider, "first-owner@darcom.test", "Buyer");
        var second = await CreateUserAsync(provider, "second-owner@darcom.test", "Buyer");
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DarcomDbContext>();
        var requests = scope.ServiceProvider.GetRequiredService<IRequestService>();
        var property = new Property
        {
            Title = "Marassi Townhouse", Slug = "marassi-townhouse", ReferenceNumber = "DAR-MY-1",
            Price = 12000000m, Purpose = PropertyPurpose.Sale, Status = PropertyStatus.Published,
            PropertyTypeId = 1, VillageId = 1, LocationId = 1, FloorPlanImageUrl = "/media/plan.png"
        };
        db.Properties.Add(property);
        await db.SaveChangesAsync();
        db.PropertyListingRequests.AddRange(
            new PropertyListingRequest
            {
                RequestNumber = "LR-FIRST", UserId = first.Id, VillageId = 1, ZoneId = 1,
                BuildingNumber = "A", UnitNumber = "12", PhoneNumber = "01000000001",
                Status = ListingRequestStatus.Completed, PropertyId = property.Id, AdminNotes = "private note"
            },
            new PropertyListingRequest
            {
                RequestNumber = "LR-SECOND", UserId = second.Id, VillageId = 1, ZoneId = 1,
                BuildingNumber = "B", UnitNumber = "9", PhoneNumber = "01000000002"
            });
        await db.SaveChangesAsync();

        var result = await requests.MyListingRequestsAsync(first.Id, 1, 12);

        Assert.True(result.Succeeded);
        var request = Assert.Single(result.Data!.Data);
        Assert.Equal("LR-FIRST", request.RequestNumber);
        Assert.Equal("marassi-townhouse", request.PropertySlug);
        Assert.Equal("Published", request.PropertyStatus);
        Assert.Equal("DAR-MY-1", request.PropertyReference);
        Assert.Null(request.AdminNotes);
    }

    [Fact]
    public async Task PropertyManagement_EnforcesOwnerScopeForReadUpdateAndDelete()
    {
        using var provider = BuildContainer();
        var owner = await CreateUserAsync(provider, "ownership.owner@darcom.test", "Seller");
        var otherSeller = await CreateUserAsync(provider, "ownership.other@darcom.test", "Seller");
        using var scope = provider.CreateScope();
        var properties = scope.ServiceProvider.GetRequiredService<IPropertyService>();

        var created = await properties.CreateAsync(owner.Id, "Seller", new CreatePropertyRequest
        {
            Title = "Owner Scoped Chalet", PropertyTypeId = 1, Purpose = "Sale", Price = 4200000m,
            VillageId = 1, LocationId = 1
        });
        Assert.True(created.Succeeded);
        var propertyId = created.Data!.Id;

        var ownerProperties = await properties.MyPropertiesAsync(owner.Id, 1, 12);
        var otherProperties = await properties.MyPropertiesAsync(otherSeller.Id, 1, 12);
        Assert.Contains(ownerProperties.Data!.Data, property => property.Id == propertyId);
        Assert.DoesNotContain(otherProperties.Data!.Data, property => property.Id == propertyId);

        var update = await properties.UpdateAsync(otherSeller.Id, false, propertyId,
            new UpdatePropertyRequest { Title = "Unauthorized title" });
        Assert.False(update.Succeeded);
        Assert.Equal(403, update.StatusCode);

        var delete = await properties.DeleteAsync(otherSeller.Id, false, propertyId);
        Assert.False(delete.Succeeded);
        Assert.Equal(403, delete.StatusCode);
    }

    [Fact]
    public async Task PropertyAreaRows_CalculateMissingArea_AndPreserveAnOfficialManualArea()
    {
        using var provider = BuildContainer();
        var admin = await CreateUserAsync(provider, "plans-admin@darcom.test", "Admin");
        using var scope = provider.CreateScope();
        var properties = scope.ServiceProvider.GetRequiredService<IPropertyService>();
        var result = await properties.CreateAsync(admin.Id, "Admin", new CreatePropertyRequest
        {
            Title = "Measured Chalet", PropertyTypeId = 1, Purpose = "Sale", Price = 5000000m,
            VillageId = 1, LocationId = 1,
            AreaItems = new()
            {
                new PropertyAreaItemInputDto("Master Bedroom", 6.4m, 4.8m, null),
                new PropertyAreaItemInputDto("Reception", 8.8m, 5.2m, 45.70m)
            }
        });

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Data!.AreaItems!.Count);
        Assert.Equal(30.72m, result.Data.AreaItems[0].Area);
        Assert.Equal(45.70m, result.Data.AreaItems[1].Area);
    }

    [Fact]
    public async Task ListingRequest_Supports_Manual_Village_And_Zone_Without_AutoCreating_Catalog_Records()
    {
        using var provider = BuildContainer();
        var seller = await CreateUserAsync(provider, "owner@darcom.test", "Buyer");

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DarcomDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var initialVillageCount = await db.Villages.CountAsync();
        var initialZoneCount = await db.Zones.CountAsync();

        // 1. Validation rejects when neither VillageId nor ManualVillageName is provided
        var validator = new CreatePropertyListingRequestValidator();
        var missingVillage = await validator.ValidateAsync(new CreatePropertyListingRequest(
            null, null, "B2", "U44", "01011112222", WhatsAppNumber: "01011112222", ManualVillageName: ""));
        Assert.False(missingVillage.IsValid);

        // 2. Rejects selecting a Zone that belongs to Village 2 when Village 1 is chosen
        var wrongZoneRes = await mediator.Send(new CreatePropertyListingRequestCommand(
            seller.Id,
            new CreatePropertyListingRequest(1, 2, "B3", "U10", "01011112222", WhatsAppNumber: "01011112222")));
        Assert.False(wrongZoneRes.Succeeded);
        Assert.Equal(422, wrongZoneRes.StatusCode);

        // 3. Valid manual Village + manual Zone succeeds AND does NOT insert into Villages/Zones tables
        var manualRes = await mediator.Send(new CreatePropertyListingRequestCommand(
            seller.Id,
            new CreatePropertyListingRequest(
                VillageId: null,
                ZoneId: null,
                BuildingNumber: "B14",
                UnitNumber: "CH-88",
                PhoneNumber: "01011112222",
                WhatsAppNumber: "01233334444",
                ManualVillageName: "Mountain View North Coast",
                ManualZoneName: "Scala Phase 2",
                Purpose: "Rent")));

        Assert.True(manualRes.Succeeded);
        Assert.True(manualRes.Data!.IsManualLocation);
        Assert.Null(manualRes.Data.VillageId);
        Assert.Equal("Mountain View North Coast", manualRes.Data.ManualVillageName);
        Assert.Equal("Scala Phase 2", manualRes.Data.ManualZoneName);
        Assert.Equal("Rent", manualRes.Data.Purpose);

        Assert.Equal(initialVillageCount, await db.Villages.CountAsync());
        Assert.Equal(initialZoneCount, await db.Zones.CountAsync());

        // 4. Existing DB Village + Manual Zone also succeeds cleanly
        var hybridRes = await mediator.Send(new CreatePropertyListingRequestCommand(
            seller.Id,
            new CreatePropertyListingRequest(
                VillageId: 1,
                ZoneId: null,
                BuildingNumber: "B19",
                UnitNumber: "CH-99",
                PhoneNumber: "01011112222",
                ManualZoneName: "Greek Hills Custom Zone",
                Purpose: "Rent")));

        Assert.True(hybridRes.Succeeded);
        Assert.Equal(1, hybridRes.Data!.VillageId);
        Assert.Equal("Marassi", hybridRes.Data.VillageName);
        Assert.Null(hybridRes.Data.ZoneId);
        Assert.Equal("Greek Hills Custom Zone", hybridRes.Data.ManualZoneName);
    }

    [Fact]
    public async Task RentalPeriods_Hidden_From_Customers_But_Accessible_To_Owner_And_Overlap_Protected()
    {
        using var provider = BuildContainer();
        var owner = await CreateUserAsync(provider, "propowner@darcom.test", "Seller");
        var customer = await CreateUserAsync(provider, "renter@darcom.test", "Buyer");

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DarcomDbContext>();
        var props = scope.ServiceProvider.GetRequiredService<IPropertyService>();
        var requests = scope.ServiceProvider.GetRequiredService<IRequestService>();

        var prop = new Property
        {
            Id = 301,
            Title = "Private Rental Chalet",
            Slug = "private-rental-chalet",
            ReferenceNumber = "DAR-301",
            Price = 20_000,
            Purpose = PropertyPurpose.Rent,
            Status = PropertyStatus.Published,
            PropertyTypeId = 1,
            VillageId = 1,
            LocationId = 1,
            OwnerId = owner.Id,
            CreatedByUserId = owner.Id
        };
        db.Properties.Add(prop);
        db.RentalPeriods.Add(new RentalPeriod
        {
            PropertyId = 301,
            StartDate = DateTime.UtcNow.Date.AddDays(10),
            EndDate = DateTime.UtcNow.Date.AddDays(15),
            RenterName = "Confidential Guest",
            RenterPhone = "01000000001"
        });
        await db.SaveChangesAsync();

        // Anonymous or Customer must be blocked (403)
        var anonRes = await props.GetPublicRentalPeriodsAsync(301, null, isAdmin: false);
        Assert.False(anonRes.Succeeded);
        Assert.Equal(403, anonRes.StatusCode);

        var customerRes = await props.GetPublicRentalPeriodsAsync(301, customer.Id, isAdmin: false);
        Assert.False(customerRes.Succeeded);
        Assert.Equal(403, customerRes.StatusCode);

        // Property Owner and Admin can still view intervals
        var ownerRes = await props.GetPublicRentalPeriodsAsync(301, owner.Id, isAdmin: false);
        Assert.True(ownerRes.Succeeded);
        Assert.Single(ownerRes.Data!);

        var adminRes = await props.GetPublicRentalPeriodsAsync(301, null, isAdmin: true);
        Assert.True(adminRes.Succeeded);
        Assert.Single(adminRes.Data!);

        // Past dates & Checkout <= Checkin rejected with 422
        var invalidEx = await Assert.ThrowsAsync<RequestFailure>(() => requests.CreateBookingAsync(customer.Id, new CreateBookingRequest(
            301, "Guest", "renter@darcom.test", "01022223333",
            DateTime.UtcNow.Date.AddDays(20), "1 Week", null,
            DateTime.UtcNow.Date.AddDays(20), "01022223333")));
        Assert.Equal(422, invalidEx.StatusCode);

        // Customer requests are saved even when the requested dates are already unavailable.
        var overlapRequest = await requests.CreateBookingAsync(customer.Id, new CreateBookingRequest(
            301, "Guest", "renter@darcom.test", "01022223333",
            DateTime.UtcNow.Date.AddDays(12), "1 Week", null,
            DateTime.UtcNow.Date.AddDays(18), "01022223333"));
        Assert.True(overlapRequest.Succeeded);
        Assert.Equal(RequestStatus.Pending.ToString(), overlapRequest.Data!.Status);
        Assert.Single(await db.RentalPeriods.Where(period => period.PropertyId == 301).ToListAsync());

        db.Properties.AddRange(
            new Property
            {
                Id = 302, Title = "Available Alternative", Slug = "available-alternative", ReferenceNumber = "DAR-302",
                Price = 18000, Purpose = PropertyPurpose.Rent, Status = PropertyStatus.Published,
                PropertyTypeId = 1, VillageId = 1, LocationId = 1, Bedrooms = 3
            },
            new Property
            {
                Id = 303, Title = "Booked Alternative", Slug = "booked-alternative", ReferenceNumber = "DAR-303",
                Price = 19000, Purpose = PropertyPurpose.Rent, Status = PropertyStatus.Published,
                PropertyTypeId = 1, VillageId = 1, LocationId = 1, Bedrooms = 3
            },
            new Property
            {
                Id = 304, Title = "Different Bedroom Count", Slug = "different-bedroom-count", ReferenceNumber = "DAR-304",
                Price = 17000, Purpose = PropertyPurpose.Rent, Status = PropertyStatus.Published,
                PropertyTypeId = 1, VillageId = 1, LocationId = 1, Bedrooms = 2
            });
        db.RentalPeriods.Add(new RentalPeriod
        {
            PropertyId = 303,
            StartDate = DateTime.UtcNow.Date.AddDays(14),
            EndDate = DateTime.UtcNow.Date.AddDays(16),
            RenterName = "Alternative Guest"
        });
        await db.SaveChangesAsync();

        var alternatives = await requests.SearchAlternativeRentalsAsync(
            overlapRequest.Data.Id, villageId: 1, propertyTypeId: 1, bedrooms: 3, page: 1, pageSize: 10);
        Assert.True(alternatives.Succeeded);
        Assert.Equal(new[] { 302 }, alternatives.Data!.Data.Select(property => property.Id));

        var availability = await requests.CheckBookingAvailabilityAsync(overlapRequest.Data.Id);
        Assert.True(availability.Succeeded);
        Assert.False(availability.Data!.IsAvailable);
        Assert.NotNull(availability.Data.Conflict);
        Assert.Equal(DateTime.UtcNow.Date.AddDays(10), availability.Data.Conflict!.ConflictingStartDate.Date);
        var nearestDates = await requests.GetNearestAvailableRentalDatesAsync(overlapRequest.Data.Id);
        Assert.True(nearestDates.Succeeded);
        Assert.NotEmpty(nearestDates.Data!);
        Assert.All(nearestDates.Data!, suggestion =>
            Assert.Equal(6, (suggestion.EndDate.Date - suggestion.StartDate.Date).Days));

        db.Notifications.Add(new Notification
        {
            UserId = customer.Id,
            Title = "Legacy rental suggestion",
            Body = "This previous suggestion must remain hidden from customers.",
            Type = "booking-suggestion"
        });
        await db.SaveChangesAsync();
        var engagements = scope.ServiceProvider.GetRequiredService<IEngagementStore>();
        var customerNotifications = await engagements.GetNotificationsAsync(customer.Id, 1, 20);
        Assert.DoesNotContain(customerNotifications.Data, notification => notification.Type == "booking-suggestion");
    }

    [Fact]
    public async Task CreatePropertyListingRequestValidator_Emits_Proper_Field_Names_And_Handles_Phone_Formatting()
    {
        var validator = new CreatePropertyListingRequestValidator();

        var missingVillage = await validator.ValidateAsync(new CreatePropertyListingRequest(
            null, null, "B1", "U1", "01012345678", WhatsAppNumber: "01012345678"));
        Assert.False(missingVillage.IsValid);
        Assert.Contains(missingVillage.Errors, e => e.PropertyName == "VillageId");

        var zoneWithoutVillage = await validator.ValidateAsync(new CreatePropertyListingRequest(
            null, 2, "B1", "U1", "01012345678", WhatsAppNumber: "01012345678", ManualVillageName: "Custom"));
        Assert.False(zoneWithoutVillage.IsValid);
        Assert.Contains(zoneWithoutVillage.Errors, e => e.PropertyName == "ZoneId");

        var punctuationOnlyPhone = await validator.ValidateAsync(new CreatePropertyListingRequest(
            1, null, "B1", "U1", "--------", WhatsAppNumber: "01012345678"));
        Assert.False(punctuationOnlyPhone.IsValid);
        Assert.Contains(punctuationOnlyPhone.Errors, e => e.PropertyName == "PhoneNumber");

        var validPaddedPhones = await validator.ValidateAsync(new CreatePropertyListingRequest(
            1, null, " B1 ", " U1 ", " 01012345678 ", WhatsAppNumber: " +20 100-123-4567 ", Purpose: "Sale"));
        Assert.True(validPaddedPhones.IsValid);
    }

    [Fact]
    public async Task ListingRequest_Workflow_Prevents_Duplicates_DoesNot_AutoPublish_And_Visible_In_Admin()
    {
        using var provider = BuildContainer();
        var seller = await CreateUserAsync(provider, "seller-flow@darcom.test", "Buyer");

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DarcomDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var initialPropCount = await db.Properties.CountAsync();

        var created = await mediator.Send(new CreatePropertyListingRequestCommand(
            seller.Id,
            new CreatePropertyListingRequest(
                VillageId: 1,
                ZoneId: null,
                BuildingNumber: "14",
                UnitNumber: "204",
                PhoneNumber: "01012345678",
                WhatsAppNumber: "01198765432",
                ManualZoneName: "Greek Village",
                Purpose: "Sale")));

        Assert.True(created.Succeeded);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal("Pending", created.Data!.Status);
        Assert.Equal("01198765432", created.Data.WhatsAppNumber);
        Assert.Equal(initialPropCount, await db.Properties.CountAsync());

        // Duplicate active request for same unit must be rejected with 409 Conflict
        var dup = await mediator.Send(new CreatePropertyListingRequestCommand(
            seller.Id,
            new CreatePropertyListingRequest(
                VillageId: 1,
                ZoneId: null,
                BuildingNumber: "14",
                UnitNumber: "204",
                PhoneNumber: "01012345678",
                WhatsAppNumber: "01198765432",
                Purpose: "Sale")));

        Assert.False(dup.Succeeded);
        Assert.Equal(409, dup.StatusCode);

        // Appears in both user's tracker and Admin query
        var my = await mediator.Send(new GetMyListingRequestsQuery(seller.Id, 1, 10));
        Assert.True(my.Succeeded);
        Assert.Single(my.Data!.Data);

        var adminAll = await mediator.Send(new GetAllListingRequestsQuery("Pending", 1, 10));
        Assert.True(adminAll.Succeeded);
        Assert.Contains(adminAll.Data!.Data, r => r.Id == created.Data.Id && r.WhatsAppNumber == "01198765432");
    }
}
