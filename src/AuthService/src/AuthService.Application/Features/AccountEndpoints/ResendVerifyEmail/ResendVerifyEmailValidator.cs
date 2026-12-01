using AuthService.Application.Errors;
using AuthService.Application.Validations.Shared;
using Common.Http.Response.Structures;
using Common.Http.Validation;

namespace AuthService.Application.Features.AccountEndpoints.ResendVerifyEmail
{
    public class ResendVerifyEmailValidator : IValidator<ResendVerifyEmailRequest>
    {
        public List<ErrorItem> Validate(ResendVerifyEmailRequest value)
        {
            var errors = new List<ErrorItem>();

            if (value.Email == null)
            {
                errors.Add(ServiceErrors.EmailRequiredError);
            }
            else
            {
                errors.AddRange(new EmailValidator().Validate(value.Email));
            }

            return errors;
        }
    }
}
