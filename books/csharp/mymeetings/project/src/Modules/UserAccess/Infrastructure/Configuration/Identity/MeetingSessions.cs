using Microsoft.AspNetCore.Identity;

namespace CompanyName.MyMeetings.Modules.UserAccess.Infrastructure.Configuration.Identity;

internal sealed class MeetingSessions(SignInManager<IdentityAccount> signInManager) : IMeetingSessions
{
    public async Task<bool> SignIn(string login, string password)
    {
        var result = await signInManager.PasswordSignInAsync(login, password, isPersistent: false, lockoutOnFailure: true);

        return result.Succeeded;
    }

    public Task SignOut() => signInManager.SignOutAsync();
}
