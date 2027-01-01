namespace OnlineShop.WebApi.Authorization;

[AttributeUsage(AttributeTargets.Method)]
public sealed class OptionalBearerAttribute : Attribute
{
}