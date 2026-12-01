namespace AuthService.Application.Features.AccountEndpoints.ResendVerifyEmail
{
    public record ResendVerifyEmailRequest(
        string? Email
    );
}
