namespace CouponBook.Business.Dtos.Redemptions;

public record GenerateQrResponseDto
(
    int CustomerVoucherId,
    string QrToken,
    string ManualCode,
    DateTime ExpiresAtUtc
);
public record ScanVoucherRequestDto
(
    string? QrToken,
    string? ManualCode
);
public record ScanVoucherResponseDto
(
    bool IsValid,
    string? RejectionReason,
    DateTime? LastUsedAtUtc,
    int? CustomerVoucherId,
    string? Title,
    string? Description,
    string? Terms,
    int UsesRemaining,
    int UsageLimit,
    decimal FaceValue,
    string? CustomerFirstName
);
public record ConfirmRedemptionRequestDto
(
    int CustomerVoucherId,
    decimal? BillAmount
);
public record ConfirmRedemptionResponseDto
(
    int RedemptionId,
    int CustomerVoucherId,
    int UsesRemaining,
    string VoucherStatus,
    DateTime RedeemedAtUtc
);



