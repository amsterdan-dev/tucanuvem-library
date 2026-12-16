using CompanyName.MyMeetings.Modules.Meetings.Domain.MeetingComments;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Meetings;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Members;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CompanyName.MyMeetings.Modules.Meetings.Infrastructure.Domain.MeetingComments
{
    public class MeetingCommentEntityTypeConfiguration : IEntityTypeConfiguration<MeetingComment>
    {
        public void Configure(EntityTypeBuilder<MeetingComment> builder)
        {
            builder.ToTable("meetingcomments", "meetings");

            builder.HasKey(c => c.Id);

            builder.Property<string>("_comment").HasColumnName("comment");
            builder.Property<MeetingId>("_meetingId").HasColumnName("meetingid");
            builder.Property<MemberId>("_authorId").HasColumnName("authorid");
            builder.Property<MeetingCommentId>("_inReplyToCommentId").HasColumnName("inreplytocommentid");
            builder.Property<bool>("_isRemoved").HasColumnName("isremoved");
            builder.Property<string>("_removedByReason").HasColumnName("removedbyreason");
            builder.Property<DateTime>("_createDate").HasColumnName("createdate");
            builder.Property<DateTime?>("_editDate").HasColumnName("editdate");
        }
    }
}