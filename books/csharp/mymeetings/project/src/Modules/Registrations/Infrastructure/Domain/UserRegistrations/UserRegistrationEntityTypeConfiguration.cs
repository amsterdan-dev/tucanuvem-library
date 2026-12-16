using CompanyName.MyMeetings.Modules.Registrations.Domain.UserRegistrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CompanyName.MyMeetings.Modules.Registrations.Infrastructure.Domain.UserRegistrations
{
    internal class UserRegistrationEntityTypeConfiguration : IEntityTypeConfiguration<UserRegistration>
    {
        public void Configure(EntityTypeBuilder<UserRegistration> builder)
        {
            builder.ToTable("userregistrations", "registrations");

            builder.HasKey(x => x.Id);

            builder.Property<string>("_login").HasColumnName("login");
            builder.Property<string>("_email").HasColumnName("email");
            builder.Property<string>("_password").HasColumnName("password");
            builder.Property<string>("_firstName").HasColumnName("firstname");
            builder.Property<string>("_lastName").HasColumnName("lastname");
            builder.Property<string>("_name").HasColumnName("name");
            builder.Property<DateTime>("_registerDate").HasColumnName("registerdate");
            builder.Property<DateTime?>("_confirmedDate").HasColumnName("confirmeddate");

            builder.OwnsOne<UserRegistrationStatus>("_status", b =>
                {
                    b.Property(x => x.Value).HasColumnName("statuscode");
                });
        }
    }
}
