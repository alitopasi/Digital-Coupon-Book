using System.ComponentModel.DataAnnotations;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using CouponBook.Business.Auth;

namespace CouponBook.Api.Controllers;

public record CreateCityRequest(
    [Required, StringLength(100)] string NameAr,
    [Required, StringLength(100)] string NameEn);

public record UpdateCityRequest(
    [Required, StringLength(100)] string NameAr,
    [Required, StringLength(100)] string NameEn,
    bool IsActive);

public record CreateCategoryRequest(
    [Required, StringLength(100)]
    string NameAr,

    [Required, StringLength(100)]
    string NameEn,

    [StringLength(100)]
    string? Icon = null,

    [StringLength(500)]
    [RegularExpression(
        @"^/uploads/categories/[a-fA-F0-9]{32}\.webp$")]
    string? IconImageUrl = null);

public record UpdateCategoryRequest(
    [Required, StringLength(100)]
    string NameAr,

    [Required, StringLength(100)]
    string NameEn,

    [StringLength(100)]
    string? Icon,

    bool IsActive,

    [StringLength(500)]
    [RegularExpression(
        @"^/uploads/categories/[a-fA-F0-9]{32}\.webp$")]
    string? IconImageUrl = null);

public record CreateProviderRequest(
    [Required, StringLength(150)]
    string Name,

    [Range(1, int.MaxValue)]
    int CategoryId,

    [Required, StringLength(500)]
    string Address,

    // Provider login mobile number

    [Required, StringLength(30)]
    string ScannerMobile,

    [StringLength(150)]
    string? ContactPerson = null,

    [StringLength(30)]
    string? Phone = null,

    [StringLength(200)]
    string? WorkingHours = null,

    [StringLength(500)]
    string? LogoUrl = null,

    [StringLength(2000)]
    string? MapLink = null);

public record UpdateProviderRequest(
    [Required, StringLength(150)]
    string Name,

    [Range(1, int.MaxValue)]
    int CategoryId,

    [StringLength(150)]
    string? ContactPerson,

    [StringLength(30)]
    string? Phone,

    [StringLength(200)]
    string? WorkingHours,

    [StringLength(500)]
    string? LogoUrl,

    AccountStatus Status,

    [StringLength(500)]
    string? Address = null,

    [StringLength(2000)]
    string? MapLink = null);

public record ChangeScannerAccountRequest(
    [Required, StringLength(150)]
    string FullName,

    [Required, StringLength(30)]
    string ScannerMobile
);

[ApiController]
[Route("api/admin/catalog")]
[Authorize(Policy = "ActiveAdmin")]
public class AdminCatalogController : ControllerBase
{
    private readonly AppDbContext _db;

    private readonly UserManager<User> _userManager;

    public AdminCatalogController(
        AppDbContext db,
        UserManager<User> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // --- Cities ---

    [HttpGet("cities")]
    public async Task<IActionResult> GetCities(CancellationToken cancellationToken)
    {
        

        var cities = await _db.Cities
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.NameEn)
            .Select(x => new { x.Id, x.NameAr, x.NameEn, x.IsActive })
            .ToListAsync(cancellationToken);

        return Ok(cities);
    }

    [HttpPost("cities")]
    public async Task<IActionResult> CreateCity(
        CreateCityRequest request,
        CancellationToken cancellationToken)
    {
       

        var city = new City
        {
            NameAr = request.NameAr.Trim(),
            NameEn = request.NameEn.Trim(),
            IsActive = true
        };

        _db.Cities.Add(city);
        await _db.SaveChangesAsync(cancellationToken);

        return StatusCode(201, new { id = city.Id });
    }

    [HttpPut("cities/{id:int}")]
    public async Task<IActionResult> UpdateCity(
        int id,
        UpdateCityRequest request,
        CancellationToken cancellationToken)
    {
       

        var city = await _db.Cities.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (city is null)
            return NotFound(new { code = "city_not_found" });

        city.NameAr = request.NameAr.Trim();
        city.NameEn = request.NameEn.Trim();
        city.IsActive = request.IsActive;

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { city.Id, city.NameAr, city.NameEn, city.IsActive });
    }

    // Soft delete: the row stays in the database
    [HttpDelete("cities/{id:int}")]
    public async Task<IActionResult> DeleteCity(int id, CancellationToken cancellationToken)
    {
        var city = await _db.Cities.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (city is null)
            return NotFound(new { code = "city_not_found" });

        city.IsDeleted = true;
        city.IsActive = false;
        await _db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    // --- Categories ---

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {

        var categories = await _db.Categories
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.NameEn)
            .Select(x => new
            {
                x.Id,
                x.NameAr,
                x.NameEn,
                x.Icon,
                x.IconImageUrl,
                x.IsActive
            })
            .ToListAsync(cancellationToken);

        return Ok(categories);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(
        CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {


        var icon = request.Icon?.Trim() ?? "";

        var iconImageUrl = request.IconImageUrl?.Trim();

        if (!string.IsNullOrWhiteSpace(iconImageUrl))
        {
            icon = "custom";
        }

        if (icon.Equals(
                "custom",
                StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(iconImageUrl))
        {
            return BadRequest(new
            {
                code = "category_image_required"
            });
        }

        var category = new Category
        {
            NameAr = request.NameAr.Trim(),

            NameEn = request.NameEn.Trim(),

            Icon = icon,

            IconImageUrl = string.IsNullOrWhiteSpace(iconImageUrl)
                ? null
                : iconImageUrl,

            IsActive = true
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);

        return StatusCode(201, new { id = category.Id });
    }

    [HttpPut("categories/{id:int}")]
    public async Task<IActionResult> UpdateCategory(
        int id,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        

        var category = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (category is null)
            return NotFound(new { code = "category_not_found" });

        category.NameAr = request.NameAr.Trim();

        category.NameEn = request.NameEn.Trim();

        category.IsActive = request.IsActive;

        // Update custom category image

        if (!string.IsNullOrWhiteSpace(request.IconImageUrl))
        {
            category.Icon = "custom";

            category.IconImageUrl =
                request.IconImageUrl.Trim();
        }
        else if (!string.IsNullOrWhiteSpace(request.Icon))
        {
            var icon = request.Icon.Trim();

            if (icon.Equals(
                "custom",
                StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(
                    category.IconImageUrl))
                {
                    return BadRequest(new
                    {
                        code = "category_image_required"
                    });
                }

                category.Icon = "custom";
            }
            else
            {
                // Switch back to a built-in icon

                category.Icon = icon;

                category.IconImageUrl = null;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            category.Id,
            category.NameAr,
            category.NameEn,
            category.Icon,
            category.IconImageUrl,
            category.IsActive
        });
    }

    // ==============================
    // Get Providers
    // ==============================

    [HttpDelete("categories/{id:int}")]
    public async Task<IActionResult> DeleteCategory(int id, CancellationToken cancellationToken)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (category is null)
            return NotFound(new { code = "category_not_found" });

        if (await _db.Providers.AnyAsync(p => p.CategoryId == id, cancellationToken))
            return Conflict(new { code = "category_has_providers" });

        category.IsDeleted = true;
        category.IsActive = false;
        await _db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpGet("providers")]
    public async Task<IActionResult> GetProviders(
        CancellationToken cancellationToken)
    {
        var providers = await _db.Providers
            .AsNoTracking()
            .OrderBy(provider => provider.Name)
            .Select(provider => new
            {
                provider.Id,

                provider.Name,

                provider.CategoryId,

                CategoryName = provider.Category.NameEn,

                CategoryNameAr = provider.Category.NameAr,

                provider.ContactPerson,

                provider.Phone,

                provider.WorkingHours,

                provider.LogoUrl,

                provider.Address,

                provider.MapLink,

                provider.Status,

                provider.CreatedAt,

                // Provider Scanner Account

                ScannerAccount = _db.ProviderUsers
                    .Where(account =>
                        account.ProviderId == provider.Id)
                    .Select(account => new
                    {
                        ProviderUserId = account.Id,

                        account.UserId,

                        FullName = account.User.FullName,

                        ScannerMobile = account.User.PhoneNumber,

                        AccountStatus = account.Status,

                        UserStatus = account.User.Status,

                        PhoneConfirmed =
                            account.User.PhoneNumberConfirmed
                    })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return Ok(providers);
    }

    // ==============================
    // Create Provider
    // ==============================

    [HttpPost("providers")]
    public async Task<IActionResult> CreateProvider(
        CreateProviderRequest request,
        CancellationToken cancellationToken)
    {
        // Get authenticated admin ID

        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        // Validate map location

        if (!IsValidMapLink(request.MapLink))
        {
            return BadRequest(new
            {
                code = "invalid_map_location"
            });
        }

        // Normalize scanner mobile number

        var mobile = AdminActivation.NormalizeMobile(
            request.ScannerMobile);

        if (!AdminActivation.IsValidMobile(mobile))
        {
            return BadRequest(new
            {
                code = "invalid_scanner_mobile"
            });
        }

        // Validate category

        var categoryExists = await _db.Categories
            .AnyAsync(category =>
                category.Id == request.CategoryId &&
                category.IsActive,
                cancellationToken);

        if (!categoryExists)
        {
            return NotFound(new
            {
                code = "active_category_not_found"
            });
        }

        // Start transaction

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            // Prevent simultaneous assignments
            // for the same mobile number

            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({mobile}, 0))",
                cancellationToken);

            // Support existing mobile number formats

            var localMobile = "0" + mobile[4..];

            var internationalMobile = mobile[1..];

            var mobileFormats = new[]
            {
            mobile,
            localMobile,
            internationalMobile,
            "00" + internationalMobile
        };

            // Find existing user

            var matchingUsers = await _db.Users
                .Where(user =>
                    user.PhoneNumber != null &&
                    mobileFormats.Contains(user.PhoneNumber))
                .Take(2)
                .ToListAsync(cancellationToken);

            if (matchingUsers.Count > 1)
            {
                return Conflict(new
                {
                    code = "duplicate_mobile_accounts"
                });
            }

            var user = matchingUsers.SingleOrDefault();

            var newAccountCreated = false;

            // ==============================
            // Create or reuse user account
            // ==============================

            if (user == null)
            {
                user = new User
                {
                    UserName = mobile,

                    PhoneNumber = mobile,

                    PhoneNumberConfirmed = false,

                    FullName =
                        string.IsNullOrWhiteSpace(
                            request.ContactPerson)
                        ? request.Name.Trim()
                        : request.ContactPerson.Trim(),

                    IsCustomer = false,

                    IsAdmin = false,

                    Status = UserStatus.Active,

                    CreatedAt = DateTime.UtcNow
                };

                var result =
                    await _userManager.CreateAsync(user);

                if (!result.Succeeded)
                {
                    return BadRequest(new
                    {
                        code = "provider_account_creation_failed",

                        errors = result.Errors
                            .Select(error => error.Description)
                    });
                }

                newAccountCreated = true;
            }
            else
            {
                // Check blocked account

                if (user.Status == UserStatus.Blocked)
                {
                    return Conflict(new
                    {
                        code = "user_blocked"
                    });
                }

                // Check existing provider assignment

                var alreadyAssigned =
                    await _db.ProviderUsers.AnyAsync(
                        providerUser =>
                            providerUser.UserId == user.Id,
                        cancellationToken);

                if (alreadyAssigned)
                {
                    return Conflict(new
                    {
                        code = "user_already_assigned_to_provider"
                    });
                }
            }

            // ==============================
            // Create provider
            // ==============================

            var provider = new Provider
            {
                Name = request.Name.Trim(),

                CategoryId = request.CategoryId,

                ContactPerson =
                    request.ContactPerson?.Trim() ?? "",

                Phone = request.Phone?.Trim() ?? "",

                WorkingHours =
                    request.WorkingHours?.Trim() ?? "",

                LogoUrl = request.LogoUrl?.Trim() ?? "",

                Address = request.Address.Trim(),

                MapLink =
                    string.IsNullOrWhiteSpace(request.MapLink)
                    ? null
                    : request.MapLink.Trim(),

                Status = AccountStatus.Active,

                CreatedAt = DateTime.UtcNow
            };

            _db.Providers.Add(provider);

            await _db.SaveChangesAsync(cancellationToken);

            // ==============================
            // Link user to provider
            // ==============================

            var providerAccount = new ProviderUser
            {
                UserId = user.Id,

                ProviderId = provider.Id,

                Status = AccountStatus.Active
            };

            _db.ProviderUsers.Add(providerAccount);

            // ==============================
            // Record admin activity
            // ==============================

            _db.ActivityLogs.Add(new ActivityLog
            {
                ActorId = adminId,

                ActorType = ActorType.Admin,

                AdminId = adminId,

                Action = "CREATE_PROVIDER",

                EntityType = "Provider",

                EntityId = provider.Id.ToString(),

                Result = "SUCCESS",

                MetadataJson =
                    System.Text.Json.JsonSerializer.Serialize(
                        new
                        {
                            providerId = provider.Id,

                            providerName = provider.Name,

                            userId = user.Id,

                            newAccountCreated,

                            categoryId = provider.CategoryId
                        }),

                Ip = HttpContext.Connection
                    .RemoteIpAddress?.ToString(),

                CreatedAt = DateTime.UtcNow
            });

            // Save all changes

            await _db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return StatusCode(201, new
            {
                message = "Provider created successfully",

                provider = new
                {
                    provider.Id,

                    provider.Name,

                    provider.CategoryId,

                    provider.Phone,

                    provider.ContactPerson,

                    provider.WorkingHours,

                    provider.LogoUrl,

                    provider.Address,

                    provider.MapLink,

                    Status = provider.Status.ToString(),

                    provider.CreatedAt
                },

                account = new
                {
                    UserId = user.Id,

                    ProviderUserId = providerAccount.Id,

                    ScannerMobile = user.PhoneNumber,

                    NewAccountCreated = newAccountCreated,

                    IsCustomer = user.IsCustomer,

                    IsProvider = true
                }
            });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is
                Npgsql.PostgresException postgresException &&
                postgresException.SqlState == "23505")
        {
            return Conflict(new
            {
                code = "provider_or_account_already_exists"
            });
        }
    }

    [HttpPut("providers/{id:int}")]
    public async Task<IActionResult> UpdateProvider(
        int id,
        UpdateProviderRequest request,
        CancellationToken cancellationToken)
    {
        

        var provider = await _db.Providers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (provider is null)
            return NotFound(new { code = "provider_not_found" });

        // Validate map location

        if (!IsValidMapLink(request.MapLink))
        {
            return BadRequest(new
            {
                code = "invalid_map_location"
            });
        }

        var categoryExists = await _db.Categories.AnyAsync(
            x => x.Id == request.CategoryId && x.IsActive,
            cancellationToken);

        if (!categoryExists)
            return NotFound(new { code = "active_category_not_found" });

        provider.Name = request.Name.Trim();
        provider.CategoryId = request.CategoryId;
        provider.ContactPerson = request.ContactPerson?.Trim() ?? "";
        provider.Phone = request.Phone?.Trim() ?? "";
        provider.WorkingHours = request.WorkingHours?.Trim() ?? "";
        provider.LogoUrl = request.LogoUrl?.Trim() ?? "";
        provider.Status = request.Status;

        // Update provider address

        if (request.Address != null)
        {
            if (string.IsNullOrWhiteSpace(request.Address))
            {
                return BadRequest(new
                {
                    code = "provider_address_required"
                });
            }

            provider.Address = request.Address.Trim();
        }

        // Update provider map location

        if (request.MapLink != null)
        {
            provider.MapLink =
                string.IsNullOrWhiteSpace(request.MapLink)
                    ? null
                    : request.MapLink.Trim();
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            provider.Id,
            provider.Name,
            provider.CategoryId,
            provider.ContactPerson,
            provider.Phone,
            provider.WorkingHours,
            provider.LogoUrl,
            provider.Address,
            provider.MapLink,
            provider.Status
        });
    }

    // ==============================
    // Change Provider Scanner Account
    // ==============================

    [HttpPut("providers/{providerId:int:min(1)}/scanner")]
    public async Task<IActionResult> ChangeScannerAccount(
        int providerId,
        ChangeScannerAccountRequest request,
        CancellationToken cancellationToken)
    {
        // Get authenticated admin ID

        if (!int.TryParse(
            User.FindFirst("admin_id")?.Value,
            out var adminId))
        {
            return Forbid();
        }

        // Normalize mobile number

        var mobile = AdminActivation.NormalizeMobile(
            request.ScannerMobile);

        if (!AdminActivation.IsValidMobile(mobile))
        {
            return BadRequest(new
            {
                code = "invalid_scanner_mobile"
            });
        }

        // Start transaction

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            // Lock mobile number

            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({mobile}, 0))",
                cancellationToken);

            // Lock provider

            var providers = await _db.Providers
                .FromSqlInterpolated(
                    $"SELECT * FROM \"Providers\" WHERE \"Id\" = {providerId} FOR UPDATE")
                .AsTracking()
                .ToListAsync(cancellationToken);

            var provider = providers.SingleOrDefault();

            if (provider == null)
            {
                return NotFound(new
                {
                    code = "provider_not_found"
                });
            }

            if (provider.Status != AccountStatus.Active)
            {
                return Conflict(new
                {
                    code = "provider_inactive"
                });
            }

            // Lock current scanner assignment

            var assignments = await _db.ProviderUsers
                .FromSqlInterpolated(
                    $"SELECT * FROM \"ProviderUsers\" WHERE \"ProviderId\" = {providerId} FOR UPDATE")
                .AsTracking()
                .ToListAsync(cancellationToken);

            var assignment = assignments.SingleOrDefault();

            var previousUserId = assignment?.UserId;

            // Support existing phone number formats

            var mobileFormats = new[]
            {
            mobile,
            "0" + mobile[4..],
            mobile[1..],
            "00" + mobile[1..]
        };

            // Find new scanner account

            var matchingUsers = await _db.Users
                .Where(user =>
                    user.PhoneNumber != null &&
                    mobileFormats.Contains(user.PhoneNumber))
                .Take(2)
                .ToListAsync(cancellationToken);

            if (matchingUsers.Count > 1)
            {
                return Conflict(new
                {
                    code = "duplicate_mobile_accounts"
                });
            }

            var newUser = matchingUsers.SingleOrDefault();

            var newAccountCreated = false;

            // ==============================
            // Create new account if needed
            // ==============================

            if (newUser == null)
            {
                newUser = new User
                {
                    UserName = mobile,

                    PhoneNumber = mobile,

                    PhoneNumberConfirmed = false,

                    FullName = request.FullName.Trim(),

                    IsCustomer = false,

                    IsAdmin = false,

                    Status = UserStatus.Active,

                    CreatedAt = DateTime.UtcNow
                };

                var result =
                    await _userManager.CreateAsync(newUser);

                if (!result.Succeeded)
                {
                    return BadRequest(new
                    {
                        code = "scanner_account_creation_failed",

                        errors = result.Errors
                            .Select(error => error.Description)
                    });
                }

                newAccountCreated = true;
            }
            else
            {
                // Check blocked account

                if (newUser.Status == UserStatus.Blocked)
                {
                    return Conflict(new
                    {
                        code = "user_blocked"
                    });
                }

                // Prevent linking to multiple providers

                var linkedToAnotherProvider =
                    await _db.ProviderUsers.AnyAsync(
                        account =>
                            account.UserId == newUser.Id &&
                            account.ProviderId != providerId,
                        cancellationToken);

                if (linkedToAnotherProvider)
                {
                    return Conflict(new
                    {
                        code = "user_already_assigned_to_provider"
                    });
                }
            }

            // Prevent unnecessary updates

            if (assignment != null &&
                assignment.UserId == newUser.Id &&
                assignment.Status == AccountStatus.Active)
            {
                await transaction.CommitAsync(
                    cancellationToken);

                return Ok(new
                {
                    message = "Scanner account is already assigned",

                    providerId,

                    userId = newUser.Id,

                    changed = false
                });
            }

            // ==============================
            // Update scanner assignment
            // ==============================

            if (assignment == null)
            {
                assignment = new ProviderUser
                {
                    ProviderId = providerId,

                    UserId = newUser.Id,

                    Status = AccountStatus.Active
                };

                _db.ProviderUsers.Add(assignment);
            }
            else
            {
                assignment.UserId = newUser.Id;

                assignment.Status = AccountStatus.Active;
            }

            // ==============================
            // Record admin activity
            // ==============================

            _db.ActivityLogs.Add(new ActivityLog
            {
                ActorId = adminId,

                ActorType = ActorType.Admin,

                AdminId = adminId,

                Action = "CHANGE_PROVIDER_SCANNER",

                EntityType = "Provider",

                EntityId = providerId.ToString(),

                Result = "SUCCESS",

                MetadataJson =
                    System.Text.Json.JsonSerializer.Serialize(
                        new
                        {
                            providerId,

                            previousUserId,

                            newUserId = newUser.Id,

                            newAccountCreated
                        }),

                Ip = HttpContext.Connection
                    .RemoteIpAddress?.ToString(),

                CreatedAt = DateTime.UtcNow
            });

            // Save changes

            await _db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return Ok(new
            {
                message = "Scanner account changed successfully",

                providerId,

                previousUserId,

                newUserId = newUser.Id,

                scannerName = newUser.FullName,

                scannerMobile = newUser.PhoneNumber,

                newAccountCreated,

                changed = true
            });
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is
                Npgsql.PostgresException postgresException &&
                postgresException.SqlState == "23505")
        {
            return Conflict(new
            {
                code = "scanner_account_conflict"
            });
        }
    }

    // ==============================
    // Validate Provider Map Location
    // ==============================

    private static bool IsValidMapLink(string? mapLink)
    {
        // Map location is optional

        if (string.IsNullOrWhiteSpace(mapLink))
        {
            return true;
        }

        var value = mapLink.Trim();

        // Validate HTTP / HTTPS URL

        if (Uri.TryCreate(
            value,
            UriKind.Absolute,
            out var uri))
        {
            if ((uri.Scheme == Uri.UriSchemeHttp ||
                 uri.Scheme == Uri.UriSchemeHttps) &&
                !string.IsNullOrWhiteSpace(uri.Host) &&
                !value.Any(char.IsWhiteSpace) &&
                string.IsNullOrEmpty(uri.UserInfo))
            {
                return true;
            }
        }

        // Validate geographic coordinates

        var coordinates = value.Split(',');

        if (coordinates.Length != 2)
        {
            return false;
        }

        var numberStyle =
            System.Globalization.NumberStyles.AllowDecimalPoint |
            System.Globalization.NumberStyles.AllowLeadingSign;

        var culture =
            System.Globalization.CultureInfo.InvariantCulture;

        if (!double.TryParse(
            coordinates[0].Trim(),
            numberStyle,
            culture,
            out var latitude))
        {
            return false;
        }

        if (!double.TryParse(
            coordinates[1].Trim(),
            numberStyle,
            culture,
            out var longitude))
        {
            return false;
        }

        // Validate latitude and longitude ranges

        return double.IsFinite(latitude) &&
               double.IsFinite(longitude) &&
               latitude >= -90 &&
               latitude <= 90 &&
               longitude >= -180 &&
               longitude <= 180;
    }
}