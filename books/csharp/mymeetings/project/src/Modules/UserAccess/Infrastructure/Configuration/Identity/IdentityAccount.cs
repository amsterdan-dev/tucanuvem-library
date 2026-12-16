using Microsoft.AspNetCore.Identity;

namespace CompanyName.MyMeetings.Modules.UserAccess.Infrastructure.Configuration.Identity;

internal sealed class IdentityAccount : IdentityUser<Guid>
{
    public long Version { get; set; }
}
