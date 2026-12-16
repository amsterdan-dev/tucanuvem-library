using CompanyName.MyMeetings.Modules.UserAccess.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CompanyName.MyMeetings.Modules.UserAccess.Infrastructure.Domain.Users
{
    internal class UserEntityTypeConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> builder)
        {
            builder.ToTable("users", "users");

            builder.HasKey(x => x.Id);

            builder.Property<string>("_login").HasColumnName("login");
            builder.Property<string>("_email").HasColumnName("email");
            builder.Property<string>("_password").HasColumnName("password");
            builder.Property<bool>("_isActive").HasColumnName("isactive");
            builder.Property<string>("_firstName").HasColumnName("firstname");
            builder.Property<string>("_lastName").HasColumnName("lastname");
            builder.Property<string>("_name").HasColumnName("name");

            builder.OwnsMany<UserRole>("_roles", b =>
            {
                b.WithOwner().HasForeignKey("UserId");
                b.ToTable("userroles", "users");
                b.Property<UserId>("UserId");
                b.Property<string>("Value").HasColumnName("rolecode");
                b.HasKey("UserId", "Value");
            });
        }
    }
}
