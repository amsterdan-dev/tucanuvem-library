using CompanyName.MyMeetings.Modules.Administration.Domain.MeetingGroupProposals;
using CompanyName.MyMeetings.Modules.Administration.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CompanyName.MyMeetings.Modules.Administration.Infrastructure.Domain.MeetingGroupProposals
{
    internal class MeetingGroupProposalEntityTypeConfiguration : IEntityTypeConfiguration<MeetingGroupProposal>
    {
        public void Configure(EntityTypeBuilder<MeetingGroupProposal> builder)
        {
            builder.ToTable("meetinggroupproposals", "administration");

            builder.HasKey(x => x.Id);

            builder.Property<string>("_name").HasColumnName("name");
            builder.Property<string>("_description").HasColumnName("description");
            builder.Property<UserId>("_proposalUserId").HasColumnName("proposaluserid");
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

            builder.OwnsOne<MeetingGroupProposalDecision>("_decision", b =>
            {
                b.Property(p => p.Code).HasColumnName("decisioncode");
                b.Property(p => p.Date).HasColumnName("decisiondate");
                b.Property(p => p.RejectReason).HasColumnName("decisionrejectreason");
                b.Property(p => p.UserId).HasColumnName("decisionuserid");
            });
        }
    }
}
