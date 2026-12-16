namespace CompanyName.MyMeetings.BuildingBlocks.Application.Security;

public interface IPasswordHashing
{
    string Hash(string password);
}
