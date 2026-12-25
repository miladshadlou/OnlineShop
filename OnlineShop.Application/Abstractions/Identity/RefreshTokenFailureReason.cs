namespace OnlineShop.Application.Abstractions.Identity;

public enum RefreshTokenFailureReason
{
    None,
    Invalid,
    Expired,
    Revoked,
    FamilyExpired,
    ReuseDetected
}