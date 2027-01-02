using CouponBook.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

[ApiController]
[Route("api/content")]
[AllowAnonymous]
public class ContentController : ControllerBase
{
    private readonly AppDbContext _db;

    public ContentController(AppDbContext db)
    {
        _db = db;
    }

    // Get all public content
    [HttpGet]
    public async Task<IActionResult> GetContent(
        CancellationToken cancellationToken)
    {
        var contents = await _db.AppContents
            .AsNoTracking()
            .Where(x => x.IsActive &&
                (x.ContentType == "banner" ||
                 x.ContentType == "faq" ||
                 x.ContentType == "terms" ||
                 x.ContentType == "privacy"))
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

        var banners = contents
            .Where(x => x.ContentType == "banner")
            .Select(x => new
            {
                id = x.Id,
                title = x.Title,
                imageUrl = x.ImageUrl,
                linkUrl = x.LinkUrl,
                displayOrder = x.DisplayOrder
            })
            .ToList();

        var faqs = contents
            .Where(x => x.ContentType == "faq")
            .Select(x => new
            {
                id = x.Id,
                question = x.Title,
                answer = x.Body,
                displayOrder = x.DisplayOrder
            })
            .ToList();

        var terms = contents
            .FirstOrDefault(x => x.ContentType == "terms");

        var privacy = contents
            .FirstOrDefault(x => x.ContentType == "privacy");

        return Ok(new
        {
            banners,
            faqs,
            terms = terms?.Body ?? "",
            privacy = privacy?.Body ?? ""
        });
    }

    // Get home banners
    [HttpGet("banners")]
    public async Task<IActionResult> GetBanners(
        CancellationToken cancellationToken)
    {
        var banners = await _db.AppContents
            .AsNoTracking()
            .Where(x =>
                x.ContentType == "banner" &&
                x.IsActive)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .Select(x => new
            {
                id = x.Id,
                title = x.Title,
                imageUrl = x.ImageUrl,
                linkUrl = x.LinkUrl,
                displayOrder = x.DisplayOrder
            })
            .ToListAsync(cancellationToken);

        return Ok(banners);
    }

    // Get frequently asked questions
    [HttpGet("faqs")]
    public async Task<IActionResult> GetFaqs(
        CancellationToken cancellationToken)
    {
        var faqs = await _db.AppContents
            .AsNoTracking()
            .Where(x =>
                x.ContentType == "faq" &&
                x.IsActive)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .Select(x => new
            {
                id = x.Id,
                question = x.Title,
                answer = x.Body,
                displayOrder = x.DisplayOrder
            })
            .ToListAsync(cancellationToken);

        return Ok(faqs);
    }

    // Get terms and conditions
    [HttpGet("terms")]
    public async Task<IActionResult> GetTerms(
        CancellationToken cancellationToken)
    {
        var terms = await _db.AppContents
            .AsNoTracking()
            .Where(x =>
                x.ContentType == "terms" &&
                x.IsActive)
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                title = x.Title,
                body = x.Body,
                updatedAt = x.UpdatedAt ?? x.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (terms is null)
        {
            return NotFound(new
            {
                code = "terms_not_found"
            });
        }

        return Ok(terms);
    }

    // Get privacy policy
    [HttpGet("privacy")]
    public async Task<IActionResult> GetPrivacy(
        CancellationToken cancellationToken)
    {
        var privacy = await _db.AppContents
            .AsNoTracking()
            .Where(x =>
                x.ContentType == "privacy" &&
                x.IsActive)
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                title = x.Title,
                body = x.Body,
                updatedAt = x.UpdatedAt ?? x.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (privacy is null)
        {
            return NotFound(new
            {
                code = "privacy_not_found"
            });
        }

        return Ok(privacy);
    }
}