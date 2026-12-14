using Microsoft.AspNetCore.Identity;

namespace Zytonaa.Api.Security;

public static class PasswordHashingPolicy
{
    public static void Configure(PasswordHasherOptions options)
    {
        options.CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3;
        options.IterationCount = 220_000;
    }
}
