using CompanyName.MyMeetings.Modules.Meetings.Domain.MeetingGroups;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Members;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CompanyName.MyMeetings.Modules.Meetings.Infrastructure.Domain.MeetingGroups
{
    internal class MeetingGroupsEntityTypeConfiguration : IEntityTypeConfiguration<MeetingGroup>
    {
        public void Configure(EntityTypeBuilder<MeetingGroup> builder)
        {
            builder.ToTable("meetinggroups", "meetings");

            builder.HasKey(x => x.Id);

            builder.Property<string>("_name").HasColumnName("name");
            builder.Property<string>("_description").HasColumnName("description");
            builder.Property<MemberId>("_creatorId").HasColumnName("creatorid");
            builder.Property<DateTime>("_createDate").HasColumnName("createdate");
            builder.Property<DateTime?>("_paymentDateTo").HasColumnName("paymentdateto");

            builder.OwnsOne<MeetingGroupLocation>("_location", b =>
            {
                b.Property(p => p.City).HasColumnName("locationcity");
                b.Property(p => p.CountryCode).HasColumnName("locationcountrycode");
            });

            builder.OwnsMany<MeetingGroupMember>("_members", y =>
            {
                y.WithOwner().HasForeignKey("MeetingGroupId");
                y.ToTable("meetinggroupmembers", "meetings");
                y.Property<MemberId>("MemberId");
                y.Property<MeetingGroupId>("MeetingGroupId");
                y.Property<DateTime>("JoinedDate").HasColumnName("joineddate");
                y.HasKey("MemberId", "MeetingGroupId", "JoinedDate");

                y.Property<DateTime?>("_leaveDate").HasColumnName("leavedate");

                y.Property<bool>("_isActive").HasColumnName("isactive");

                y.OwnsOne<MeetingGroupMemberRole>("_role", b =>
                {
                    b.Property<string>(x => x.Value).HasColumnName("rolecode");
                });
            });
        }
    }
}
