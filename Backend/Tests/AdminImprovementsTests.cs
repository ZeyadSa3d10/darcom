using API.Controllers;
using Application;
using Application.DTOs;
using Application.Features.Admin.Queries;
using Application.Features.Bookings.Commands;
using Application.Features.Bookings.Queries;
using Application.Features.Properties.Queries;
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
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace Tests;

public sealed class AdminImprovementsTests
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

    private static ServiceProvider BuildContainer(int maxFailedAccessAttempts = 5)
    {
        var services = new ServiceCollection();
        var dbName = $"DarcomAdminImprovements_{Guid.NewGuid():N}";

        services.AddLogging();
        services.AddMemoryCache();
        services.AddDbContext<DarcomDbContext>(o =>
            o.UseInMemoryDatabase(dbName)
             .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

        services.AddScoped<IPasswordHasher<User>, LegacyCompatiblePasswordHasher>();
        services.AddIdentityCore<User>(o =>
        {
            o.User.RequireUniqueEmail = true;
            o.Lockout.AllowedForNewUsers = true;
            o.Lockout.MaxFailedAccessAttempts = maxFailedAccessAttempts;
            o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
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

    private static async Task<User> CreateUserAsync(
        ServiceProvider provider,
        string email,
        string[] roles,
        string? phone = null,
        string? whatsApp = null)
    {
        using var scope = provider.CreateScope();
        var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = email,
            Email = email,
            FullName = email.Split('@')[0],
            PhoneNumber = phone,
            WhatsAppNumber = whatsApp,
            EmailConfirmed = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        await userMgr.CreateAsync(user, "TestPass123!");
        foreach (var role in roles)
            await userMgr.AddToRoleAsync(user, role);
        return user;
    }

    [Fact]
    public void AdminController_Enforces_Admin_Role_Authorization()
    {
        var attr = typeof(AdminController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: false)
            .Cast<AuthorizeAttribute>()
            .FirstOrDefault();

        Assert.NotNull(attr);
        Assert.Equal("Admin", attr!.Roles);
    }

    [Fact]
    public async Task AdminLogin_Rejects_NonAdmin_And_Unknown_Uniformly_And_Locks_Out_On_Repeated_Failures()
    {
        using var provider = BuildContainer(maxFailedAccessAttempts: 3);
        await CreateUserAsync(provider, "admin.sec@darcom.test", new[] { "Admin" });
        await CreateUserAsync(provider, "buyer.sec@darcom.test", new[] { "Buyer" });
        await CreateUserAsync(provider, "broker.sec@darcom.test", new[] { "Broker" });

        using var scope = provider.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        // 1. Valid Admin login succeeds
        var okRes = await auth.AdminLoginAsync(new LoginRequest("admin.sec@darcom.test", "TestPass123!"), "127.0.0.1");
        Assert.True(okRes.Succeeded);
        Assert.Equal("Admin", okRes.Data!.User.Role);
        Assert.False(string.IsNullOrWhiteSpace(okRes.Data.AccessToken));

        // 2. Customer or Broker trying Admin portal receives uniform 401 "Invalid credentials."
        var buyerAttempt = await auth.AdminLoginAsync(new LoginRequest("buyer.sec@darcom.test", "TestPass123!"), "127.0.0.1");
        Assert.False(buyerAttempt.Succeeded);
        Assert.Equal(401, buyerAttempt.StatusCode);
        Assert.Equal("Invalid credentials.", buyerAttempt.Message);

        var brokerAttempt = await auth.AdminLoginAsync(new LoginRequest("broker.sec@darcom.test", "TestPass123!"), "127.0.0.1");
        Assert.False(brokerAttempt.Succeeded);
        Assert.Equal(401, brokerAttempt.StatusCode);
        Assert.Equal("Invalid credentials.", brokerAttempt.Message);

        // 3. Unknown email returns identical uniform 401 message (no enumeration)
        var unknownAttempt = await auth.AdminLoginAsync(new LoginRequest("nobody@darcom.test", "Wrong123!"), "127.0.0.1");
        Assert.False(unknownAttempt.Succeeded);
        Assert.Equal(401, unknownAttempt.StatusCode);
        Assert.Equal("Invalid credentials.", unknownAttempt.Message);

        // 4. Repeated bad passwords lock out the Admin account cleanly (429)
        await auth.AdminLoginAsync(new LoginRequest("admin.sec@darcom.test", "WrongPass1!"), "127.0.0.1");
        await auth.AdminLoginAsync(new LoginRequest("admin.sec@darcom.test", "WrongPass2!"), "127.0.0.1");
        var lockoutRes = await auth.AdminLoginAsync(new LoginRequest("admin.sec@darcom.test", "WrongPass3!"), "127.0.0.1");
        Assert.False(lockoutRes.Succeeded);
        Assert.Equal(429, lockoutRes.StatusCode);
    }

    [Fact]
    public async Task PurchaseAndRental_Details_Include_AdminNotes_CustomerNotes_And_Privacy_Protected_OwnerInfo()
    {
        using var provider = BuildContainer();
        var admin = await CreateUserAsync(provider, "admin.req@darcom.test", new[] { "Admin" });
        var owner = await CreateUserAsync(provider, "owner.req@darcom.test", new[] { "Seller" }, phone: "01055556666", whatsApp: "01055557777");
        var customer = await CreateUserAsync(provider, "cust.req@darcom.test", new[] { "Buyer" });

        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DarcomDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var saleProp = new Property
        {
            Id = 501,
            Title = "Marassi Marina Villa",
            Slug = "marassi-marina-villa",
            ReferenceNumber = "DAR-501",
            Price = 15_000_000,
            Purpose = PropertyPurpose.Sale,
            Status = PropertyStatus.Published,
            PropertyTypeId = 1,
            VillageId = 1,
            ZoneId = 1,
            LocationId = 1,
            OwnerId = owner.Id,
            CreatedByUserId = owner.Id
        };
        saleProp.Images.Add(new PropertyImage { PropertyId = 501, Url = "/uploads/marassi.jpg", IsPrimary = true, Order = 1 });

        var rentProp = new Property
        {
            Id = 502,
            Title = "Hacienda Independent Chalet",
            Slug = "hacienda-indep-chalet",
            ReferenceNumber = "DAR-502",
            Price = 18_000,
            Purpose = PropertyPurpose.Rent,
            Status = PropertyStatus.Published,
            PropertyTypeId = 1,
            VillageId = 2,
            ZoneId = 2,
            LocationId = 1,
            OwnerId = null,
            OwnerName = "Independent Owner Khaled",
            OwnerPhone = "01288889999",
            CreatedByUserId = admin.Id
        };
        db.Properties.AddRange(saleProp, rentProp);
        await db.SaveChangesAsync();

        // 1. Purchase request workflow + Admin notes privacy
        var createdPurchase = await mediator.Send(new CreatePurchaseRequestCommand(
            customer.Id,
            new CreatePurchaseRequest(
                PropertyId: 501,
                FullName: "Customer Buyer",
                Email: "cust.req@darcom.test",
                Phone: "01012345678",
                Country: "Egypt",
                City: "Cairo",
                NationalId: null,
                PreferredContact: "WhatsApp",
                Address: null,
                Notes: "Interested in 5-year installment schedule",
                PaymentMethod: "Installments",
                FinancingRequired: true,
                PreferredAppointment: null,
                Timeline: "Within 30 days",
                WhatsAppNumber: "01012345678")));
        Assert.True(createdPurchase.Succeeded);

        // Illegal transition Pending -> Completed must be rejected (422)
        var badTransition = await mediator.Send(new UpdatePurchaseStatusCommand(
            admin.Id,
            createdPurchase.Data!.Id,
            new UpdateRequestStatusRequest("Completed", "Skipping steps"),
            "127.0.0.1"));
        Assert.False(badTransition.Succeeded);
        Assert.Equal(422, badTransition.StatusCode);

        // Valid transition Pending -> UnderReview persists AdminNotes
        var okTransition = await mediator.Send(new UpdatePurchaseStatusCommand(
            admin.Id,
            createdPurchase.Data.Id,
            new UpdateRequestStatusRequest("UnderReview", "Called customer, awaiting ID verification"),
            "127.0.0.1"));
        Assert.True(okTransition.Succeeded);
        Assert.Equal("UnderReview", okTransition.Data!.Status);
        Assert.Equal("Called customer, awaiting ID verification", okTransition.Data.AdminNotes);
        Assert.Equal("Interested in 5-year installment schedule", okTransition.Data.Notes);

        // Admin GetById sees full request + thumbnail + AdminNotes; Buyer GetMy sees AdminNotes == null
        var adminPurchase = await mediator.Send(new GetPurchaseRequestByIdQuery(createdPurchase.Data.Id));
        Assert.True(adminPurchase.Succeeded);
        Assert.Equal("/uploads/marassi.jpg", adminPurchase.Data!.Property.PrimaryImageUrl);
        Assert.Equal("Called customer, awaiting ID verification", adminPurchase.Data.AdminNotes);

        var buyerPurchases = await mediator.Send(new GetMyPurchasesQuery(customer.Id, 1, 10));
        Assert.Single(buyerPurchases.Data!.Data);
        Assert.Null(buyerPurchases.Data.Data[0].AdminNotes);

        // 2. Booking (Rental) workflow + AdminNotes + Privacy
        var createdBooking = await mediator.Send(new CreateBookingRequestCommand(
            customer.Id,
            new CreateBookingRequest(
                PropertyId: 502,
                FullName: "Customer Renter",
                Email: "cust.req@darcom.test",
                Phone: "01012345678",
                StartDate: DateTime.UtcNow.Date.AddDays(10),
                Duration: "5 Nights",
                Notes: "Family check-in at 2 PM",
                EndDate: DateTime.UtcNow.Date.AddDays(15),
                WhatsAppNumber: "01012345678")));
        Assert.True(createdBooking.Succeeded);

        var updatedBooking = await mediator.Send(new UpdateBookingStatusCommand(
            admin.Id,
            createdBooking.Data!.Id,
            new UpdateRequestStatusRequest("UnderReview", "Verifying independent owner calendar"),
            "127.0.0.1"));
        Assert.True(updatedBooking.Succeeded);
        Assert.Equal("Verifying independent owner calendar", updatedBooking.Data!.AdminNotes);
        Assert.Equal("5 Nights", updatedBooking.Data.Duration);
        Assert.Equal("Family check-in at 2 PM", updatedBooking.Data.Notes);

        var renterBookings = await mediator.Send(new GetMyBookingsQuery(customer.Id, 1, 10));
        Assert.Single(renterBookings.Data!.Data);
        Assert.Null(renterBookings.Data.Data[0].AdminNotes);

        // 3. Property & Owner details privacy: Public query hides owner fields, Admin query exposes full registered / independent owner
        var publicSaleProp = await mediator.Send(new GetPropertyByIdQuery(501, IsAdmin: false));
        Assert.Null(publicSaleProp.Data!.OwnerId);
        Assert.Null(publicSaleProp.Data.OwnerName);
        Assert.Null(publicSaleProp.Data.OwnerPhone);
        Assert.Null(publicSaleProp.Data.OwnerEmail);
        Assert.Null(publicSaleProp.Data.OwnerWhatsAppNumber);

        var adminSaleProp = await mediator.Send(new GetPropertyByIdQuery(501, IsAdmin: true));
        Assert.Equal("RegisteredUser", adminSaleProp.Data!.OwnerType);
        Assert.Equal(owner.FullName, adminSaleProp.Data.OwnerName);
        Assert.Equal("01055556666", adminSaleProp.Data.OwnerPhone);
        Assert.Equal("01055557777", adminSaleProp.Data.OwnerWhatsAppNumber);
        Assert.Equal("owner.req@darcom.test", adminSaleProp.Data.OwnerEmail);

        var adminRentProp = await mediator.Send(new GetPropertyByIdQuery(502, IsAdmin: true));
        Assert.Equal("Independent", adminRentProp.Data!.OwnerType);
        Assert.Equal("Independent Owner Khaled", adminRentProp.Data.OwnerName);
        Assert.Equal("01288889999", adminRentProp.Data.OwnerPhone);
        Assert.Null(adminRentProp.Data.OwnerEmail);

        // Missing/deleted property returns 404 safely
        var missingProp = await mediator.Send(new GetPropertyByIdQuery(99999, IsAdmin: true));
        Assert.False(missingProp.Succeeded);
        Assert.Equal(404, missingProp.StatusCode);
    }

    [Fact]
    public async Task AdminPropertyManagement_Filters_By_Purpose_AllStatuses_And_Pagination()
    {
        using var provider = BuildContainer();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DarcomDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        db.Properties.AddRange(
            new Property { Id = 601, Title = "Admin Sale Draft", Slug = "a-601", ReferenceNumber = "DAR-601", Price = 5_000_000, Purpose = PropertyPurpose.Sale, Status = PropertyStatus.Draft, PropertyTypeId = 1, VillageId = 1, LocationId = 1 },
            new Property { Id = 602, Title = "Admin Sale Published", Slug = "a-602", ReferenceNumber = "DAR-602", Price = 7_000_000, Purpose = PropertyPurpose.Sale, Status = PropertyStatus.Published, PropertyTypeId = 1, VillageId = 1, LocationId = 1 },
            new Property { Id = 603, Title = "Admin Rent Pending", Slug = "a-603", ReferenceNumber = "DAR-603", Price = 15_000, Purpose = PropertyPurpose.Rent, Status = PropertyStatus.PendingReview, PropertyTypeId = 1, VillageId = 1, LocationId = 1 });
        await db.SaveChangesAsync();

        // All Properties (Admin): sees Draft, Published, and PendingReview
        var allAdmin = await mediator.Send(new GetPropertiesQuery(new PropertyQuery { Page = 1, PageSize = 10 }, IsAdmin: true));
        Assert.Equal(3, allAdmin.Data!.TotalCount);

        // For Sale only
        var saleAdmin = await mediator.Send(new GetPropertiesQuery(new PropertyQuery { Purpose = "Sale", Page = 1, PageSize = 10 }, IsAdmin: true));
        Assert.Equal(2, saleAdmin.Data!.TotalCount);
        Assert.All(saleAdmin.Data.Data, p => Assert.Equal("Sale", p.Purpose));

        // For Rent only
        var rentAdmin = await mediator.Send(new GetPropertiesQuery(new PropertyQuery { Purpose = "Rent", Page = 1, PageSize = 10 }, IsAdmin: true));
        Assert.Single(rentAdmin.Data!.Data);
        Assert.Equal("Rent", rentAdmin.Data.Data[0].Purpose);
        Assert.Equal("PendingReview", rentAdmin.Data.Data[0].Status);

        // Pagination preserves purpose
        var pagedSale = await mediator.Send(new GetPropertiesQuery(new PropertyQuery { Purpose = "Sale", Page = 2, PageSize = 1 }, IsAdmin: true));
        Assert.Equal(2, pagedSale.Data!.TotalCount);
        Assert.Single(pagedSale.Data.Data);
        Assert.Equal("Sale", pagedSale.Data.Data[0].Purpose);
    }

    [Fact]
    public async Task AdminUserManagement_Filters_By_Role_Handles_MultiRole_Users_And_Lists_Identity_Roles()
    {
        using var provider = BuildContainer();
        await CreateUserAsync(provider, "alpha.admin@darcom.test", new[] { "Admin" });
        await CreateUserAsync(provider, "multi.partner@darcom.test", new[] { "Seller", "Broker" });
        await CreateUserAsync(provider, "pure.buyer@darcom.test", new[] { "Buyer" });
        await CreateUserAsync(provider, "pure.broker@darcom.test", new[] { "Broker" });

        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // 1. Existing Broker assignments remain queryable, but Broker is no longer assignable.
        var rolesRes = await mediator.Send(new GetAdminRolesQuery());
        Assert.True(rolesRes.Succeeded);
        Assert.Contains("Admin", rolesRes.Data!);
        Assert.DoesNotContain("Broker", rolesRes.Data!);
        Assert.Contains("Buyer", rolesRes.Data!);

        // 2. All Roles returns all 4 users
        var allUsers = await mediator.Send(new GetAdminUsersQuery(null, null, 1, 20));
        Assert.Equal(4, allUsers.Data!.TotalCount);

        // 3. Broker filter captures BOTH pure Broker AND multi-role Seller+Broker
        var brokers = await mediator.Send(new GetAdminUsersQuery(null, "Broker", 1, 20));
        Assert.Equal(2, brokers.Data!.TotalCount);
        var multiUser = brokers.Data.Data.First(u => u.Email == "multi.partner@darcom.test");
        Assert.Contains("Seller", multiUser.Roles!);
        Assert.Contains("Broker", multiUser.Roles!);

        // 4. Seller filter ALSO captures multi-role Seller+Broker
        var sellers = await mediator.Send(new GetAdminUsersQuery(null, "Seller", 1, 20));
        Assert.Single(sellers.Data!.Data);
        Assert.Equal("multi.partner@darcom.test", sellers.Data.Data[0].Email);

        // 5. Search + Role combined filtering works and preserves pagination
        var searchBroker = await mediator.Send(new GetAdminUsersQuery("pure", "Broker", 1, 10));
        Assert.Single(searchBroker.Data!.Data);
        Assert.Equal("pure.broker@darcom.test", searchBroker.Data.Data[0].Email);
    }

    [Fact]
    public async Task Admin_Can_Update_Lead_Requirement_Through_All_Lead_Statuses_And_Reject_Invalid_Ones()
    {
        using var provider = BuildContainer();
        var admin = await CreateUserAsync(provider, "lead.admin@darcom.test", new[] { "Admin" });
        var staff = await CreateUserAsync(provider, "lead.staff@darcom.test", new[] { "Admin" });

        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<DarcomDbContext>();

        var created = await mediator.Send(new CreateRequirementCommand(null, new CreatePropertyRequirementRequest(
            CustomerName: "Lead Buyer",
            CustomerEmail: "lead.buyer@darcom.test",
            CustomerPhone: "+201001112233",
            Purpose: "Sale",
            PropertyTypeId: null,
            VillageId: null,
            ZoneId: null,
            MinPrice: 4_000_000,
            MaxPrice: 6_000_000,
            Bedrooms: 3,
            StartDate: null,
            EndDate: null,
            DesiredAmenities: "Sea view",
            Notes: "Original buyer note",
            ManualVillageName: "Marassi")));
        Assert.True(created.Succeeded);
        Assert.Equal("Pending", created.Data!.Status);

        // Every supported Lead CRM status succeeds via MediatR + FluentValidation and persists to DB
        foreach (var status in new[] { "Contacted", "Qualified", "Closed", "Rejected", "Pending" })
        {
            var res = await mediator.Send(new UpdateRequirementStatusCommand(
                admin.Id,
                created.Data.Id,
                new UpdateRequirementStatusRequest(status, staff.Id)));
            Assert.True(res.Succeeded);
            Assert.Equal(status, res.Data!.Status);
            Assert.Equal(staff.Id, res.Data.AssignedStaffId);
            Assert.Equal("Original buyer note", res.Data.Notes);

            var filtered = await mediator.Send(new GetAllRequirementsQuery(status, 1, 20));
            Assert.Contains(filtered.Data!.Data, r => r.Id == created.Data.Id && r.Status == status);
        }

        // Clearing AssignedStaffId works cleanly
        var cleared = await mediator.Send(new UpdateRequirementStatusCommand(
            admin.Id,
            created.Data.Id,
            new UpdateRequirementStatusRequest("Qualified", null, ClearAssignedStaff: true)));
        Assert.True(cleared.Succeeded);
        Assert.Null(cleared.Data!.AssignedStaffId);

        // Non-existent staff ID fails cleanly with 422 instead of FK 500
        var badStaff = await mediator.Send(new UpdateRequirementStatusCommand(
            admin.Id,
            created.Data.Id,
            new UpdateRequirementStatusRequest("Qualified", 999999)));
        Assert.False(badStaff.Succeeded);
        Assert.Equal(422, badStaff.StatusCode);

        // Invalid / blank / numeric / purchase-only statuses are rejected by FluentValidation
        var validator = new UpdateRequirementStatusValidator();
        foreach (var invalid in new[] { "", "   ", null!, "Shipped", "99", "2", "Approved", "UnderReview" })
        {
            var valRes = await validator.ValidateAsync(new UpdateRequirementStatusRequest(invalid, null));
            Assert.False(valRes.IsValid);
        }

        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() =>
            mediator.Send(new UpdateRequirementStatusCommand(
                admin.Id,
                created.Data.Id,
                new UpdateRequirementStatusRequest("Shipped", null))));

        // Standard Purchase/Booking request validator still rejects Lead-only statuses Qualified/Closed
        var purchaseValidator = new UpdateRequestStatusValidator();
        Assert.False((await purchaseValidator.ValidateAsync(new UpdateRequestStatusRequest("Qualified", null))).IsValid);
        Assert.False((await purchaseValidator.ValidateAsync(new UpdateRequestStatusRequest("Closed", null))).IsValid);

        // Verify persisted status & audit trail in DB
        var entity = await db.PropertyRequirements.AsNoTracking().FirstAsync(x => x.Id == created.Data.Id);
        Assert.Equal(RequestStatus.Qualified, entity.Status);
        Assert.True(await db.AuditLogs.AnyAsync(a => a.Action == "requirement.status" && a.EntityId == created.Data.Id.ToString()));
    }
}

