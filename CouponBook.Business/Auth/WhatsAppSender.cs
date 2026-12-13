using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace CouponBook.Business.Auth;

public class WhatsAppSender : IWhatsAppSender
{
    private readonly AppDbContext _db;
    private readonly ILogger<WhatsAppSender> _logger;

    public WhatsAppSender(AppDbContext db,ILogger<WhatsAppSender> logger)
    {
        _db = db;
        _logger = logger;
    }

    public Task RecordDeliveryStatusAsync(WhatsAppDeliveryRecord deliveryRecord, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<WhatsAppSendResult> SendGiftMessageAsync(WhatsAppGiftMessageRequest request, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public async Task<WhatsAppSendResult> SendOtpAsync(string MobileNumber, string code, CancellationToken cancellationToken = default)
    {
        var message = new WhatsAppMessage
        {
            MobileNumber = MobileNumber,
            MessageType="otp",
            DeliveryStatus = MessageDeliveryStatus.Pending
        };
        _db.WhatsAppMessages.Add(message);
        try
        {
            var providerRef=Guid.NewGuid().ToString("N");

            message.DeliveryStatus = MessageDeliveryStatus.Sent;
            message.ProviderReference= providerRef;
            message.SentAt = DateTime.UtcNow;
            return new WhatsAppSendResult(Sent: true,ProviderMessageId: providerRef);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send WhatsApp OTP to {Mobile}", MobileNumber);
            message.DeliveryStatus= MessageDeliveryStatus.Failed;
            return new WhatsAppSendResult(Sent: false,ErrorMessage: ex.Message);
        }
    }
}

