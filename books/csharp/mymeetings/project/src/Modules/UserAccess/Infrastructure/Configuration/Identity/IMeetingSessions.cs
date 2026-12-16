namespace CompanyName.MyMeetings.Modules.UserAccess.Infrastructure.Configuration.Identity;

public interface IMeetingSessions
{
    Task<bool> SignIn(string login, string password);

    Task SignOut();
}
