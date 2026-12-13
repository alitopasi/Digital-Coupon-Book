using System.ComponentModel.DataAnnotations;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public record CreateCityRequest(
    [Required, StringLength(100)] string NameAr,
    [Required, StringLength(100)] string NameEn);

public record UpdateCityRequest(
    [Required, StringLength(100)] string NameAr,
    [Required, StringLength(100)] string NameEn,
    bool IsActive);

public record CreateCategoryRequest(
    [Required, StringLength(100)] string NameAr,
    [Required, StringLength(100)] string NameEn,
    [StringLength(100)] string? Icon = null);

public record UpdateCategoryRequest(
    [Required, StringLength(100)] string NameAr,
    [Required, StringLength(100)] string NameEn,
    [StringLength(100)] string? Icon,
    bool IsActive);

public record CreateProviderRequest(
    [Required, StringLength(150)] string Name,
    [Range(1, int.MaxValue)] int CategoryId,
    [StringLength(150)] string? ContactPerson = null,
    [StringLength(30)] string? Phone = null,
    [StringLength(200)] string? WorkingHours = null,
    [StringLength(500)] string? LogoUrl = null);

public record UpdateProviderRequest(
    [Required, StringLength(150)] string Name,
    [Range(1, int.MaxValue)] int CategoryId,
    [StringLength(150)] string? ContactPerson,
    [StringLength(30)] string? Phone,
    [StringLength(200)] string? WorkingHours,
    [StringLength(500)] string? LogoUrl,
    AccountStatus Status);

[ApiController]
[Route("api/admin/catalog")]
[Authorize(Roles = "Admin")]
public class AdminCatalogController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminCatalogController(AppDbContext db)
    {
        _db = db;
    }

    // --- Cities ---

    [HttpGet("cities")]
    public async Task<IActionResult> GetCities(CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        var cities = await _db.Cities
            .AsNoTracking()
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
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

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
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        var city = await _db.Cities.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (city is null)
            return NotFound(new { code = "city_not_found" });

        city.NameAr = request.NameAr.Trim();
        city.NameEn = request.NameEn.Trim();
        city.IsActive = request.IsActive;

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { city.Id, city.NameAr, city.NameEn, city.IsActive });
    }

    // --- Categories ---

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        var categories = await _db.Categories
            .AsNoTracking()
            .OrderBy(x => x.NameEn)
            .Select(x => new { x.Id, x.NameAr, x.NameEn, x.Icon, x.IsActive })
            .ToListAsync(cancellationToken);

        return Ok(categories);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(
        CreateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        var category = new Category
        {
            NameAr = request.NameAr.Trim(),
            NameEn = request.NameEn.Trim(),
            Icon = request.Icon?.Trim() ?? "",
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
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        var category = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (category is null)
            return NotFound(new { code = "category_not_found" });

        category.NameAr = request.NameAr.Trim();
        category.NameEn = request.NameEn.Trim();
        category.Icon = request.Icon?.Trim() ?? "";
        category.IsActive = request.IsActive;

        await _db.SaveChangesAsync(cancellationToken);

        return Ok(new { category.Id, category.NameAr, category.NameEn, category.Icon, category.IsActive });
    }

    // --- Providers ---

    [HttpGet("providers")]
    public async Task<IActionResult> GetProviders(CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        var providers = await _db.Providers
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.Name,
                x.CategoryId,
                CategoryName = x.Category.NameEn,
                x.ContactPerson,
                x.Phone,
                x.WorkingHours,
                x.LogoUrl,
                x.Status
            })
            .ToListAsync(cancellationToken);

        return Ok(providers);
    }

    [HttpPost("providers")]
    public async Task<IActionResult> CreateProvider(
        CreateProviderRequest request,
        CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        var categoryExists = await _db.Categories.AnyAsync(
            x => x.Id == request.CategoryId && x.IsActive,
            cancellationToken);

        if (!categoryExists)
            return NotFound(new { code = "active_category_not_found" });

        var provider = new Provider
        {
            Name = request.Name.Trim(),
            CategoryId = request.CategoryId,
            ContactPerson = request.ContactPerson?.Trim() ?? "",
            Phone = request.Phone?.Trim() ?? "",
            WorkingHours = request.WorkingHours?.Trim() ?? "",
            LogoUrl = request.LogoUrl?.Trim() ?? "",
            Status = AccountStatus.Active
        };

        _db.Providers.Add(provider);
        await _db.SaveChangesAsync(cancellationToken);

        return StatusCode(201, new { id = provider.Id });
    }

    [HttpPut("providers/{id:int}")]
    public async Task<IActionResult> UpdateProvider(
        int id,
        UpdateProviderRequest request,
        CancellationToken cancellationToken)
    {
        if (!await IsActiveAdminAsync(cancellationToken))
            return Forbid();

        var provider = await _db.Providers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (provider is null)
            return NotFound(new { code = "provider_not_found" });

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
            provider.Status
        });
    }

    private Task<bool> IsActiveAdminAsync(CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirst("sub")?.Value, out var adminId))
            return Task.FromResult(false);

        return _db.Users.AnyAsync(
            user => user.Id == adminId && user.IsAdmin && user.Status == UserStatus.Active,
            cancellationToken);
    }
}