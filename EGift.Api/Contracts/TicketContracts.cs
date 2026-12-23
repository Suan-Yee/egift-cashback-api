namespace EGift.Api.Contracts;

public sealed record BatchRecipient(string Phone, int Quantity);
public sealed record CreateTicketBatchRequest(string EgiftPublicId, string IdempotencyKey, List<BatchRecipient> Recipients);
public sealed record TicketBatchResponse(string PublicId, string Status, int Total);
public sealed record TicketResponse(string PublicId, string CardNo, decimal FaceValue, DateOnly ExpiryDate, string Status);
public sealed record TicketDetailResponse(string PublicId, string CardNo, decimal FaceValue, DateOnly ExpiryDate, string Status, string PromoCode);
