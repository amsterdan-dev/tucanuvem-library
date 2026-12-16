using CompanyName.MyMeetings.BuildingBlocks.Application.Security;
using CompanyName.MyMeetings.Modules.UserAccess.Application.Configuration.Commands;
using CompanyName.MyMeetings.Modules.UserAccess.Domain.Users;

namespace CompanyName.MyMeetings.Modules.UserAccess.Application.Users.AddAdminUser
{
    internal class AddAdminUserCommandHandler : ICommandHandler<AddAdminUserCommand>
    {
        private readonly IPasswordHashing _passwordHashing;

        private readonly IUserRepository _userRepository;

        public AddAdminUserCommandHandler(IPasswordHashing passwordHashing, IUserRepository userRepository)
        {
            _passwordHashing = passwordHashing;
            _userRepository = userRepository;
        }

        public async Task Handle(AddAdminUserCommand command, CancellationToken cancellationToken)
        {
            var password = _passwordHashing.Hash(command.Password);

            var user = User.CreateAdmin(
                command.Login,
                password,
                command.Email,
                command.FirstName,
                command.LastName,
                command.Name);

            await _userRepository.AddAsync(user);
        }
    }
}