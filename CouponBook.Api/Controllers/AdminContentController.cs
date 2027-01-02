using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.Controllers;

public record AdminBannerRequest(
    [Required, StringLength(250)] string Title,
    [StringLength(500)] string? ImageUrl,
    [StringLength(2000)] string? LinkUrl,
    bool IsActive = true);

public record AdminFaqRequest(
    [Required, StringLength(250)] string Question,
    [Required, StringLength(10000)] string Answer,
    bool IsActive = true);

public record UpdateAppContentRequest(
    [Required, MaxLength(50)]
    List<AdminBannerRequest> Banners,

    [Required, MaxLength(200)]
    List<AdminFaqRequest> Faqs,

    [Required] string Terms,

    [Required] string Privacy,

    [Required] string Version);

[ApiController]
[Route("api/admin/content")]
[Authorize(Policy = "ActiveAdmin")]
public class AdminContentController : ControllerBase
{
    private readonly AppDbContext _db;

    private static readonly string[] ManagedTypes =
    {
        "banner",
        "faq",
        "terms",
        "privacy"
    };

    public AdminContentController(AppDbContext db)
    {
        _db = db;
    }

    // Get all managed content
    [HttpGet]
    public async Task<IActionResult> GetContent(
        CancellationToken cancellationToken)
    {
        var contents = await _db.AppContents
            .AsNoTracking()
            .Where(x => ManagedTypes.Contains(x.ContentType))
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
                displayOrder = x.DisplayOrder,
                isActive = x.IsActive
            })
            .ToList();

        var faqs = contents
            .Where(x => x.ContentType == "faq")
            .Select(x => new
            {
                id = x.Id,
                question = x.Title,
                answer = x.Body,
                displayOrder = x.DisplayOrder,
                isActive = x.IsActive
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
            privacy = privacy?.Body ?? "",
            version = GetVersion(contents)
        });
    }

    // Save all content changes
    [HttpPut]
    public async Task<IActionResult> UpdateContent(
        [FromBody] UpdateAppContentRequest input,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(
                User.FindFirst("admin_id")?.Value,
                out var adminId) || adminId <= 0)
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(input.Terms))
        {
            return BadRequest(new
            {
                code = "terms_required"
            });
        }

        if (string.IsNullOrWhiteSpace(input.Privacy))
        {
            return BadRequest(new
            {
                code = "privacy_required"
            });
        }

        foreach (var banner in input.Banners)
        {
            if (banner is null ||
                string.IsNullOrWhiteSpace(banner.Title))
            {
                return BadRequest(new
                {
                    code = "banner_title_required"
                });
            }

            if (!IsValidUrl(banner.LinkUrl))
            {
                return BadRequest(new
                {
                    code = "invalid_banner_link"
                });
            }

            if (!IsValidUrl(banner.ImageUrl))
            {
                return BadRequest(new
                {
                    code = "invalid_banner_image"
                });
            }
        }

        foreach (var faq in input.Faqs)
        {
            if (faq is null ||
                string.IsNullOrWhiteSpace(faq.Question) ||
                string.IsNullOrWhiteSpace(faq.Answer))
            {
                return BadRequest(new
                {
                    code = "faq_question_and_answer_required"
                });
            }
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                cancellationToken);

        // Prevent concurrent content updates.
        await _db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(78452102);",
            cancellationToken);

        var existingContent = await _db.AppContents
            .Where(x => ManagedTypes.Contains(x.ContentType))
            .ToListAsync(cancellationToken);

        if (input.Version != GetVersion(existingContent))
        {
            return Conflict(new
            {
                code = "content_updated_by_another_admin"
            });
        }

        var now = DateTime.UtcNow;

        var existingBanners = existingContent
            .Where(x => x.ContentType == "banner")
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .ToList();

        var existingFaqs = existingContent
            .Where(x => x.ContentType == "faq")
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .ToList();

        // Save banners
        for (var i = 0; i < input.Banners.Count; i++)
        {
            var item = input.Banners[i];

            AppContent banner;

            if (i < existingBanners.Count)
            {
                banner = existingBanners[i];
            }
            else
            {
                banner = new AppContent
                {
                    ContentType = "banner",
                    CreatedAt = now
                };

                _db.AppContents.Add(banner);
            }

            banner.Title = item.Title.Trim();
            banner.Body = "";
            banner.ImageUrl = CleanUrl(item.ImageUrl);
            banner.LinkUrl = CleanUrl(item.LinkUrl);
            banner.DisplayOrder = i + 1;
            banner.IsActive = item.IsActive;
            banner.UpdatedAt = now;
        }

        // Remove deleted banners
        if (existingBanners.Count > input.Banners.Count)
        {
            _db.AppContents.RemoveRange(
                existingBanners.Skip(input.Banners.Count));
        }

        // Save frequently asked questions
        for (var i = 0; i < input.Faqs.Count; i++)
        {
            var item = input.Faqs[i];

            AppContent faq;

            if (i < existingFaqs.Count)
            {
                faq = existingFaqs[i];
            }
            else
            {
                faq = new AppContent
                {
                    ContentType = "faq",
                    CreatedAt = now
                };

                _db.AppContents.Add(faq);
            }

            faq.Title = item.Question.Trim();
            faq.Body = item.Answer.Trim();
            faq.DisplayOrder = i + 1;
            faq.IsActive = item.IsActive;
            faq.UpdatedAt = now;
        }

        // Remove deleted FAQs
        if (existingFaqs.Count > input.Faqs.Count)
        {
            _db.AppContents.RemoveRange(
                existingFaqs.Skip(input.Faqs.Count));
        }

        // Save terms and conditions
        SaveTextContent(
            existingContent,
            "terms",
            "الشروط والأحكام",
            input.Terms,
            now);

        // Save privacy policy
        SaveTextContent(
            existingContent,
            "privacy",
            "سياسة الخصوصية",
            input.Privacy,
            now);

        // Record admin activity
        _db.ActivityLogs.Add(new ActivityLog
        {
            ActorId = adminId,
            ActorType = ActorType.Admin,
            AdminId = adminId,
            Action = "UPDATE_APP_CONTENT",
            EntityType = "AppContent",
            EntityId = "all",
            Result = "SUCCESS",

            MetadataJson = JsonSerializer.Serialize(new
            {
                bannersCount = input.Banners.Count,
                faqsCount = input.Faqs.Count,

                activeBanners = input.Banners.Count(
                    x => x.IsActive),

                activeFaqs = input.Faqs.Count(
                    x => x.IsActive),

                termsUpdated = true,
                privacyUpdated = true
            }),

            Ip = HttpContext.Connection
                .RemoteIpAddress?.ToString(),

            CreatedAt = now
        });

        await _db.SaveChangesAsync(cancellationToken);

        var savedContent = await _db.AppContents
            .AsNoTracking()
            .Where(x => ManagedTypes.Contains(x.ContentType))
            .ToListAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Ok(new
        {
            message = "App content updated successfully",
            bannersCount = input.Banners.Count,
            faqsCount = input.Faqs.Count,
            version = GetVersion(savedContent),
            updatedAt = now
        });
    }

    private void SaveTextContent(
        List<AppContent> contents,
        string contentType,
        string title,
        string body,
        DateTime now)
    {
        var matches = contents
            .Where(x => x.ContentType == contentType)
            .OrderBy(x => x.Id)
            .ToList();

        var content = matches.FirstOrDefault();

        if (content is null)
        {
            content = new AppContent
            {
                ContentType = contentType,
                CreatedAt = now
            };

            _db.AppContents.Add(content);
        }

        content.Title = title;
        content.Body = body.Trim();
        content.IsActive = true;
        content.DisplayOrder = 1;
        content.UpdatedAt = now;

        if (matches.Count > 1)
        {
            _db.AppContents.RemoveRange(matches.Skip(1));
        }
    }

    private static string? CleanUrl(string? url)
    {
        return string.IsNullOrWhiteSpace(url)
            ? null
            : url.Trim();
    }

    private static bool IsValidUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return true;
        }

        url = url.Trim();

        if (url.Contains('\\') ||
            url.Any(char.IsControl))
        {
            return false;
        }

        if (url.StartsWith("/") &&
            !url.StartsWith("//"))
        {
            return true;
        }

        return Uri.TryCreate(
                   url,
                   UriKind.Absolute,
                   out var uri)
               && uri.Scheme == Uri.UriSchemeHttps
               && !string.IsNullOrWhiteSpace(uri.Host);
    }

    private static string GetVersion(
        IEnumerable<AppContent> contents)
    {
        var values = contents
            .OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.ContentType,
                x.Title,
                x.Body,
                x.ImageUrl,
                x.LinkUrl,
                x.DisplayOrder,
                x.IsActive,
                x.UpdatedAt
            });

        var bytes = JsonSerializer.SerializeToUtf8Bytes(values);

        return Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(bytes));
    }
}