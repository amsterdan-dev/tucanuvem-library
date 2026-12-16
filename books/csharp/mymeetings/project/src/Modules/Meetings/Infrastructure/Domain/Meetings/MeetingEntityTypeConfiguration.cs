using CompanyName.MyMeetings.Modules.Meetings.Domain.MeetingGroups;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Meetings;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Members;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CompanyName.MyMeetings.Modules.Meetings.Infrastructure.Domain.Meetings
{
    internal class MeetingEntityTypeConfiguration : IEntityTypeConfiguration<Meeting>
    {
        public void Configure(EntityTypeBuilder<Meeting> builder)
        {
            builder.ToTable("meetings", "meetings");

            builder.HasKey(x => x.Id);

            builder.Property<MeetingGroupId>("_meetingGroupId").HasColumnName("meetinggroupid");
            builder.Property<string>("_title").HasColumnName("title");
            builder.Property<string>("_description").HasColumnName("description");
            builder.Property<MemberId>("_creatorId").HasColumnName("creatorid");
            builder.Property<MemberId>("_changeMemberId").HasColumnName("changememberid");
            builder.Property<DateTime>("_createDate").HasColumnName("createdate");
            builder.Property<DateTime?>("_changeDate").HasColumnName("changedate");
            builder.Property<DateTime?>("_cancelDate").HasColumnName("canceldate");
            builder.Property<bool>("_isCanceled").HasColumnName("iscanceled");
            builder.Property<MemberId>("_cancelMemberId").HasColumnName("cancelmemberid");

            builder.OwnsOne<MeetingTerm>("_term", b =>
            {
                b.Property(p => p.StartDate).HasColumnName("termstartdate");
                b.Property(p => p.EndDate).HasColumnName("termenddate");
            });

            builder.OwnsOne<Term>("_rsvpTerm", b =>
            {
                b.Property(p => p.StartDate).HasColumnName("rsvptermstartdate");
                b.Property(p => p.EndDate).HasColumnName("rsvptermenddate");
            });

            builder.OwnsOne<MoneyValue>("_eventFee", b =>
            {
                b.Property(p => p.Value).HasColumnName("eventfeevalue");
                b.Property(p => p.Currency).HasColumnName("eventfeecurrency");
            });

            builder.OwnsOne<MeetingLocation>("_location", b =>
            {
                b.Property(p => p.Name).HasColumnName("locationname");
                b.Property(p => p.Address).HasColumnName("locationaddress");
                b.Property(p => p.PostalCode).HasColumnName("locationpostalcode");
                b.Property(p => p.City).HasColumnName("locationcity");
            });

            builder.OwnsMany<MeetingAttendee>("_attendees", y =>
            {
                y.WithOwner().HasForeignKey("MeetingId");
                y.ToTable("meetingattendees", "meetings");
                y.Property<MemberId>("AttendeeId");
                y.Property<MeetingId>("MeetingId");
                y.Property<DateTime>("_decisionDate").HasColumnName("decisiondate");
                y.HasKey("AttendeeId", "MeetingId", "_decisionDate");
                y.Property<bool>("_decisionChanged").HasColumnName("decisionchanged");
                y.Property<int>("_guestsNumber").HasColumnName("guestsnumber");
                y.Property<DateTime?>("_decisionChangeDate").HasColumnName("decisionchangedate");
                y.Property<bool>("_isRemoved").HasColumnName("isremoved");
                y.Property<string>("_removingReason").HasColumnName("removingreason");
                y.Property<MemberId>("_removingMemberId").HasColumnName("removingmemberid");
                y.Property<DateTime?>("_removedDate").HasColumnName("removeddate");
                y.Property<bool>("_isFeePaid").HasColumnName("isfeepaid");

                y.OwnsOne<MeetingAttendeeRole>("_role", b =>
                {
                    b.Property(x => x.Value).HasColumnName("rolecode");
                });

                y.OwnsOne<MoneyValue>("_fee", b =>
                {
                    b.Property(p => p.Value).HasColumnName("feevalue");
                    b.Property(p => p.Currency).HasColumnName("feecurrency");
                });
            });

            builder.OwnsMany<MeetingNotAttendee>("_notAttendees", y =>
            {
                y.WithOwner().HasForeignKey("MeetingId");
                y.ToTable("meetingnotattendees", "meetings");
                y.Property<MemberId>("MemberId");
                y.Property<MeetingId>("MeetingId");
                y.Property<DateTime>("_decisionDate").HasColumnName("decisiondate");
                y.HasKey("MemberId", "MeetingId", "_decisionDate");
                y.Property<bool>("_decisionChanged").HasColumnName("decisionchanged");
                y.Property<DateTime?>("_decisionChangeDate").HasColumnName("decisionchangedate");
            });

            builder.OwnsMany<MeetingWaitlistMember>("_waitlistMembers", y =>
            {
                y.WithOwner().HasForeignKey("MeetingId");
                y.ToTable("meetingwaitlistmembers", "meetings");
                y.Property<MemberId>("MemberId");
                y.Property<MeetingId>("MeetingId");
                y.Property<DateTime>("SignUpDate").HasColumnName("signupdate");
                y.HasKey("MemberId", "MeetingId", "SignUpDate");
                y.Property<bool>("_isSignedOff").HasColumnName("issignedoff");
                y.Property<DateTime?>("_signOffDate").HasColumnName("signoffdate");

                y.Property<bool>("_isMovedToAttendees").HasColumnName("ismovedtoattendees");
                y.Property<DateTime?>("_movedToAttendeesDate").HasColumnName("movedtoattendeesdate");
            });

            builder.OwnsOne<MeetingLimits>("_meetingLimits", meetingLimits =>
            {
                meetingLimits.Property(x => x.AttendeesLimit).HasColumnName("attendeeslimit");
                meetingLimits.Property(x => x.GuestsLimit).HasColumnName("guestslimit");
            });
        }
    }
}
