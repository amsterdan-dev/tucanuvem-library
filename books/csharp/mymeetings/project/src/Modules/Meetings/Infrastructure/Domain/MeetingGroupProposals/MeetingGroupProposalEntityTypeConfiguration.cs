using CompanyName.MyMeetings.Modules.Meetings.Domain.MeetingGroupProposals;
using CompanyName.MyMeetings.Modules.Meetings.Domain.MeetingGroups;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Members;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CompanyName.MyMeetings.Modules.Meetings.Infrastructure.Domain.MeetingGroupProposals
{
    internal class MeetingGroupProposalEntityTypeConfiguration : IEntityTypeConfiguration<MeetingGroupProposal>
    {
        public void Configure(EntityTypeBuilder<MeetingGroupProposal> builder)
        {
            builder.ToTable("meetinggroupproposals", "meetings");

            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id);

            builder.Property<string>("_name").HasColumnName("name");
            builder.Property<string>("_description").HasColumnName("description");
            builder.Property<MemberId>("_proposalUserId").HasColumnName("proposaluserid");
            builder.Property<DateTime>("_proposalDate").HasColumnName("proposaldate");

            builder.OwnsOne<MeetingGroupLocation>("_location", b =>
            {
                b.Property(p => p.City).HasColumnName("locationcity");
                b.Property(p => p.CountryCode).HasColumnName("locationcountrycode");
            });

            builder.OwnsOne<MeetingGroupProposalStatus>("_status", b =>
            {
                b.Property(p => p.Value).HasColumnName("statuscode");
            });
        }
    }
}
