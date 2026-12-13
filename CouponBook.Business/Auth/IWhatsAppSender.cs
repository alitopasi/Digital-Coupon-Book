using System;
using System.Collections.Generic;
using System.Text;
using CouponBook.Data.Entities;

namespace CouponBook.Business.Auth;

public record WhatsAppSendResult(
    bool Sent,
    string? ProviderMessageId = null,
    string? ErrorMessage = null
);

public record WhatsAppGiftMessageRequest(
    string RecipientMobile,
    string SenderName,
    string BookTitle,
    string? OptionalMessage,
    string AppDownloadUrl
);

public record WhatsAppDeliveryRecord(
    string Channel,
    string RecipientMobile,
    string Status,
    string? ProviderMessageId,
    string? ErrorMessage,
    DateTime RecordedAtUtc
);

public interface IWhatsAppSender
{
    Task<WhatsAppSendResult> SendOtpAsync(
        string MobileNumber,
        string code,
        CancellationToken cancellationToken = default
    );

    Task<WhatsAppSendResult> SendGiftMessageAsync(
        WhatsAppGiftMessageRequest request,
        CancellationToken cancellationToken = default
    );

    Task RecordDeliveryStatusAsync(
        WhatsAppDeliveryRecord deliveryRecord,
        CancellationToken cancellationToken = default
    );
}