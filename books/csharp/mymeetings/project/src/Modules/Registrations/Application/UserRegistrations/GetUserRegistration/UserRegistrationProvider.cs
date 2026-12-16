using System.Data;
using Dapper;

namespace CompanyName.MyMeetings.Modules.Registrations.Application.UserRegistrations.GetUserRegistration;

internal static class UserRegistrationProvider
{
    internal static async Task<UserRegistrationDto> GetById(
        IDbConnection connection,
        Guid userRegistrationId)
    {
        const string sql = $"""
                            SELECT
                                userregistration.id as {nameof(UserRegistrationDto.Id)},
                                userregistration.login as {nameof(UserRegistrationDto.Login)},
                                userregistration.email as {nameof(UserRegistrationDto.Email)},
                                userregistration.firstname as {nameof(UserRegistrationDto.FirstName)},
                                userregistration.lastname as {nameof(UserRegistrationDto.LastName)},
                                userregistration.name as {nameof(UserRegistrationDto.Name)},
                                userregistration.statuscode as {nameof(UserRegistrationDto.StatusCode)},
                                userregistration.password as {nameof(UserRegistrationDto.Password)}
                            FROM registrations.v_userregistrations AS userregistration
                            WHERE userregistration.id = @UserRegistrationId
                            """;

        return await connection.QuerySingleAsync<UserRegistrationDto>(
            sql,
            new
            {
                userRegistrationId
            });
    }
}