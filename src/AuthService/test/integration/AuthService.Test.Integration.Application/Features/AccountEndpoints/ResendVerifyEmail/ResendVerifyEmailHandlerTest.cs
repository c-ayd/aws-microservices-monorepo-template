using System.Net;
using System.Net.Http.Json;
using AuthService.Application.Features.AccountEndpoints.ResendVerifyEmail;
using AuthService.Domain.Entities;
using AuthService.Domain.Enums;
using AuthService.Persistence.DbContexts;
using AuthService.Test.Integration.Application.Collections;
using Common.Constants;
using Common.Test.Generators;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Test.Integration.Application.Features.AccountEndpoints.ResendVerifyEmail
{
    [Collection(nameof(AuthApiCollection))]
    public class ResendVerifyEmailHandlerTest
    {
        private readonly string _endpoint = "/accounts/resend-verify-email";

        private readonly AuthApiCollectionCluster _collectionCluster;

        public ResendVerifyEmailHandlerTest(AuthApiCollectionCluster collectionCluster)
        {
            _collectionCluster = collectionCluster;
        }

        [Fact]
        public async Task HandleAsync_WhenAccountDoesNotExist_ShouldReturnBadRequest()
        {
            // Arrange
            var request = new ResendVerifyEmailRequest(EmailGenerator.Generate());

            var client = _collectionCluster.AuthApiWebApp.CreateHttpClient();

            // Act
            var response = await client.PostAsJsonAsync(_endpoint, request);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task HandleAsync_WhenEmailIsAlreadyVerified_ShouldReturnBadRequest()
        {
            // Arrange
            await using var authDbContext = _collectionCluster.PostgreSqlFixture.CreateDbContext<AuthDbContext>();

            var email = EmailGenerator.Generate();
            var account = new Account(
                email,
                PasswordGenerator.GenerateValid(),
                SupportedLanguages.DefaultLanguage);

            account.IsEmailVerified = true;

            await authDbContext.Accounts.AddAsync(account);
            await authDbContext.SaveChangesAsync();

            var request = new ResendVerifyEmailRequest(email);

            var client = _collectionCluster.AuthApiWebApp.CreateHttpClient();

            // Act
            var response = await client.PostAsJsonAsync(_endpoint, request);

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task HandleAsync_WhenThereIsOnlyOneEmailVerificationToken_ShouldReturnNoContentAndAddNewTokenToDb()
        {
            // Arrange
            await using var authDbContext = _collectionCluster.PostgreSqlFixture.CreateDbContext<AuthDbContext>();

            var email = EmailGenerator.Generate();
            var account = new Account(
                email,
                PasswordGenerator.GenerateValid(),
                SupportedLanguages.DefaultLanguage);
            var token = new Token(
                account.Id,
                ETokenPurpose.EmailVerification,
                valueHashed: StringGenerator.GenerateAlphanumeric(),
                expirationDate: DateTimeOffset.UtcNow.AddDays(1));

            account.Tokens.Add(token);
            await authDbContext.Accounts.AddAsync(account);
            await authDbContext.SaveChangesAsync();

            var request = new ResendVerifyEmailRequest(email);

            var client = _collectionCluster.AuthApiWebApp.CreateHttpClient();

            // Act
            var response = await client.PostAsJsonAsync(_endpoint, request);

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            authDbContext.ChangeTracker.Clear();

            var tokensFromDb = await authDbContext.Tokens
                .Where(t => t.AccountId == account.Id &&
                    t.Purpose == ETokenPurpose.EmailVerification)
                .ToListAsync();

            Assert.Single(tokensFromDb);
            Assert.NotEqual(token.Id, tokensFromDb[0].Id);
        }

        [Fact]
        public async Task HandleAsync_WhenThereIsNoEmailVerificationToken_ShouldReturnNoContentAndAddTokenToDb()
        {
            // Arrange
            await using var authDbContext = _collectionCluster.PostgreSqlFixture.CreateDbContext<AuthDbContext>();

            var email = EmailGenerator.Generate();
            var account = new Account(
                email,
                PasswordGenerator.GenerateValid(),
                SupportedLanguages.DefaultLanguage);

            await authDbContext.Accounts.AddAsync(account);
            await authDbContext.SaveChangesAsync();

            var request = new ResendVerifyEmailRequest(email);

            var client = _collectionCluster.AuthApiWebApp.CreateHttpClient();

            // Act
            var response = await client.PostAsJsonAsync(_endpoint, request);

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            var tokensFromDb = await authDbContext.Tokens
                .Where(t => t.AccountId == account.Id &&
                    t.Purpose == ETokenPurpose.EmailVerification)
                .ToListAsync();

            Assert.Single(tokensFromDb);
        }

        [Fact]
        public async Task HandleAsync_WhenThereAreMultipleEmailVerificationTokens_ShouldReturnNoContentAndAddNewTokenToDbAndDeleteOtherTokens()
        {
            // Arrange
            await using var authDbContext = _collectionCluster.PostgreSqlFixture.CreateDbContext<AuthDbContext>();

            var email = EmailGenerator.Generate();
            var account = new Account(
                email,
                PasswordGenerator.GenerateValid(),
                SupportedLanguages.DefaultLanguage);

            var tokenIds = new List<Guid>();
            for (int i = 0; i < 3; ++i)
            {
                var token = new Token(
                    account.Id,
                    ETokenPurpose.EmailVerification,
                    valueHashed: StringGenerator.GenerateAlphanumeric(),
                    expirationDate: DateTimeOffset.UtcNow.AddDays(1));

                tokenIds.Add(token.Id);
                account.Tokens.Add(token);
            }

            await authDbContext.Accounts.AddAsync(account);
            await authDbContext.SaveChangesAsync();

            var request = new ResendVerifyEmailRequest(email);

            var client = _collectionCluster.AuthApiWebApp.CreateHttpClient();

            // Act
            var response = await client.PostAsJsonAsync(_endpoint, request);

            // Assert
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

            authDbContext.ChangeTracker.Clear();

            var tokensFromDb = await authDbContext.Tokens
                .Where(t => t.AccountId == account.Id &&
                    t.Purpose == ETokenPurpose.EmailVerification)
                .ToListAsync();

            Assert.Single(tokensFromDb);
            Assert.DoesNotContain(tokenIds, t => t == tokensFromDb[0].Id);
        }
    }
}
