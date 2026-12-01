using System.Net;
using System.Text;
using AuthService.Application.Abstractions.Crypto;
using AuthService.Application.Abstractions.DbContexts;
using AuthService.Application.Abstractions.MessageBrokers;
using AuthService.Application.Errors;
using AuthService.Application.Options;
using AuthService.Domain.Entities;
using AuthService.Domain.Enums;
using Common.Crypto;
using Common.Http.Response;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Shared.RabbitMq.Notifications.Messages;
using Shared.RabbitMq.Notifications.Templates;

namespace AuthService.Application.Features.AccountEndpoints.ResendVerifyEmail
{
    public class ResendVerifyEmailHandler
    {
        public static async Task<IResult> HandleAsync(
            ResendVerifyEmailRequest request,
            IAuthDbContext authDbContext,
            IHashVersions hashVersions,
            IOptions<TokenLifespansOptions> tokenLifespansOptions,
            IEmailService emailService,
            HttpContext context)
        {
            // Get email verification tokens
            var account = await authDbContext.Accounts
                .Where(a => a.Email == request.Email)
                .Select(a => new
                {
                    a.Id,
                    a.IsEmailVerified,
                    Tokens = a.Tokens
                        .Where(t => t.Purpose == ETokenPurpose.EmailVerification)
                        .OrderByDescending(t => t.CreatedDate)
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (account == null || account.IsEmailVerified)
                return JsonResponseBuilder.Error(
                    HttpStatusCode.BadRequest,
                    errors: [
                        ServiceErrors.AccountNotFound
                    ]
                );

            // Token entities are not updateable. Therefore, the old email verification tokens
            // are deleted from the DB.
            if (account.Tokens.Count != 0)
            {
                authDbContext.Tokens.RemoveRange(account.Tokens);
            }

            // Create new email verification token
            var tokenValue = TokenGenerator.GenerateBase64UrlSafe();
            authDbContext.Tokens.Add(new Token(
                account.Id,
                ETokenPurpose.EmailVerification,
                valueHashed: Convert.ToBase64String(ValueHasher.Hash(
                    value: Encoding.UTF8.GetBytes(tokenValue).AsSpan(),
                    hashVersions.CurrentVersion,
                    hashVersions.GetHashOptions,
                    out var salt)),
                expirationDate: DateTimeOffset.UtcNow.AddHours(tokenLifespansOptions.Value.EmailVerificationLifespanInHours)));

            await authDbContext.SaveChangesAsync();

            // Send an email verification message to the message broker.
            // Both plaintext token value and the salt value that was used to
            // hash this token value are combined in emails with the delimeter dot,
            // so that the email verification endpoint can find and compare token values.
            await emailService.SendAsync(new EmailMessage(
                To: [request.Email!],
                TemplateId: EmailTemplates.EmailVerification,
                Language: (string)context.Items["PreferredLanguage"]!,
                Parameters: new Dictionary<string, string>()
                {
                    { "Token", $"{tokenValue}.{WebEncoders.Base64UrlEncode(salt)}" }
                })
            );

            return JsonResponseBuilder.Success(HttpStatusCode.NoContent);
        }
    }
}
