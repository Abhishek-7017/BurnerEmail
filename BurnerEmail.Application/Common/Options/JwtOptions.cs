namespace BurnerEmail.Application.Common.Options;

public class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; }
    public string Audience { get; set; }
    public string Key { get; set; }
    public int AccessTokenExpiryMinutes { get; set; }
    public int RefreshTokenExpiryDays { get; set; }
}
