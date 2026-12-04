using PayLense.Domain.Enums;

namespace PayLense.Application.Interfaces;

public interface IOtpService
{
    Task<string> GenerateAsync(string userId, OtpPurpose purpose);

    Task<bool> VerifyAsync(string userId, OtpPurpose purpose, string code);
}
