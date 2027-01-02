using CouponBook.Data;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Api.BackgroundServices;

public sealed class BookExpiryNotificationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly ILogger<BookExpiryNotificationService> _logger;

    public BookExpiryNotificationService(
        IServiceScopeFactory scopeFactory,
        ILogger<BookExpiryNotificationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromHours(1));

        do
        {
            try
            {
                await SendExpiryNotificationsAsync(
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error sending book expiry notifications.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SendExpiryNotificationsAsync(
        CancellationToken cancellationToken)
    {
        await using var scope =
            _scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                cancellationToken);

        // Prevent concurrent execution by multiple API instances.
        await db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(78452101);",
            cancellationToken);

        var now = DateTime.UtcNow;

        var reminders = new[] { 14, 3 };

        foreach (var days in reminders)
        {
            var notificationType = $"book_expiry_{days}_days";

            var messageSuffix = days == 14
                ? " ستنتهي صلاحيته بعد 14 يومًا، استفد من عروضك المتبقية."
                : " ستنتهي صلاحيته بعد 3 أيام، استفد من عروضك المتبقية.";

            var count =
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"""
                    INSERT INTO "Notifications"
                    (
                        "UserId",
                        "ProviderUserId",
                        "Type",
                        "Title",
                        "Body",
                        "DataJson",
                        "Channel",
                        "Status",
                        "IsRead",
                        "CreatedAt",
                        "SentAt"
                    )
                    SELECT
                        pb."OwnerUserId",
                        NULL,
                        {notificationType},
                        'اقتراب انتهاء صلاحية الدفتر',
                        CONCAT(
                            'دفتر ',
                            pb."BookTitleSnapshot",
                            {messageSuffix}
                        ),
                        jsonb_build_object(
                            'bookId', pb."BookId",
                            'purchasedBookId', pb."Id",
                            'remainingDays', {days}
                        )::text,
                        'in_app',
                        'Sent',
                        FALSE,
                        {now},
                        {now}
                    FROM "PurchasedBooks" AS pb
                    INNER JOIN "Users" AS u
                        ON u."Id" = pb."OwnerUserId"
                    WHERE pb."Status" = 'Active'
                    AND pb."OwnerUserId" IS NOT NULL
                    AND u."Status" = 'Active'
                    AND u."IsCustomer" = TRUE
                    AND pb."ExpiresAt" > {now}
                    AND (
                        (pb."ExpiresAt" AT TIME ZONE 'Asia/Amman')::date
                        -
                        ({now} AT TIME ZONE 'Asia/Amman')::date
                    ) = {days}
                    AND NOT EXISTS
                    (
                        SELECT 1
                        FROM "Notifications" AS n
                        WHERE n."UserId" = pb."OwnerUserId"
                        AND n."Type" = {notificationType}
                        AND n."DataJson" =
                            jsonb_build_object(
                                'bookId', pb."BookId",
                                'purchasedBookId', pb."Id",
                                'remainingDays', {days}
                            )::text
                    )
                    """,
                    cancellationToken);

            _logger.LogInformation(
                "Created {Count} expiry reminders for {Days} days.",
                count,
                days);
        }

        await transaction.CommitAsync(cancellationToken);
    }
}