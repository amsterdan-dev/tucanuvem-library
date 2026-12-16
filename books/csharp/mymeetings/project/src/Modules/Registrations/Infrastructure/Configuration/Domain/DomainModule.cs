using Autofac;
using CompanyName.MyMeetings.BuildingBlocks.Application.Security;
using CompanyName.MyMeetings.Modules.Registrations.Application.UserRegistrations;
using CompanyName.MyMeetings.Modules.Registrations.Application.UserRegistrations.ConfirmUserRegistration;
using CompanyName.MyMeetings.Modules.Registrations.Domain.UserRegistrations;
using CompanyName.MyMeetings.Modules.Registrations.Infrastructure.Users;
using CompanyName.MyMeetings.Modules.UserAccess.Infrastructure.Configuration.Identity;

namespace CompanyName.MyMeetings.Modules.Registrations.Infrastructure.Configuration.Domain
{
    internal class DomainModule : Module
    {
        protected override void Load(ContainerBuilder builder)
        {
            builder.RegisterType<MeetingPasswordHasher>().As<IPasswordHashing>().SingleInstance();
            builder.RegisterType<UsersCounter>()
                .As<IUsersCounter>()
                .InstancePerLifetimeScope();

            builder.RegisterType<UserAccessGateway>()
                .As<IUserCreator>()
                .InstancePerLifetimeScope();
        }
    }
}