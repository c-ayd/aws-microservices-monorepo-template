using AuthService.Application.Features.AccountEndpoints.ResendVerifyEmail;
using Common.Test.Generators;

namespace AuthService.Test.Unit.Application.Features.AccountEndpoints.ResendVerifyEmail
{
    public class ResendVerifyEmailValidatorTest
    {
        private readonly ResendVerifyEmailValidator _validator;

        public ResendVerifyEmailValidatorTest()
        {
            _validator = new ResendVerifyEmailValidator();
        }

        [Fact]
        public void Validate_WhenEmailIsNull_ShouldReturnError()
        {
            // Arrange
            var request = new ResendVerifyEmailRequest(null);

            // Act
            var errors = _validator.Validate(request);

            // Assert
            Assert.Single(errors);
        }

        [Fact]
        public void Validate_WhenEmailIsValid_ShouldReturnNoError()
        {
            // Arrange
            var request = new ResendVerifyEmailRequest(EmailGenerator.Generate());

            // Act
            var errors = _validator.Validate(request);

            // Assert
            Assert.Empty(errors);
        }
    }
}
