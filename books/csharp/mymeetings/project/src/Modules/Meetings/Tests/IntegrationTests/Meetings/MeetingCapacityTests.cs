using CompanyName.MyMeetings.BuildingBlocks.Domain;
using CompanyName.MyMeetings.Modules.Meetings.Application.MeetingGroups.GetAllMeetingGroups;
using CompanyName.MyMeetings.Modules.Meetings.Application.MeetingGroups.JoinToGroup;
using CompanyName.MyMeetings.Modules.Meetings.Application.Meetings.AddMeetingAttendee;
using CompanyName.MyMeetings.Modules.Meetings.Application.Meetings.AddMeetingNotAttendee;
using CompanyName.MyMeetings.Modules.Meetings.Application.Meetings.GetMeetingAttendees;
using CompanyName.MyMeetings.Modules.Meetings.Application.Meetings.SignUpMemberToWaitlist;
using CompanyName.MyMeetings.Modules.Meetings.Application.Members.CreateMember;
using CompanyName.MyMeetings.Modules.Meetings.Domain.Meetings.Rules;
using CompanyName.MyMeetings.Modules.Meetings.IntegrationTests.SeedWork;
using Dapper;
using Npgsql;
using NUnit.Framework;

namespace CompanyName.MyMeetings.Modules.Meetings.IntegrationTests.Meetings
{
    [TestFixture]
    public class MeetingCapacityTests : TestBase
    {
        [Test]
        public async Task ConcurrentSignupsForLastSeat_ConfirmOneAndPromoteTheOtherAfterCancellation()
        {
            var organizerId = ExecutionContext.UserId;
            await CreateMemberAsync(organizerId);
            var meetingId = await MeetingHelper.CreateMeetingAsync(MeetingsModule, ExecutionContext, attendeesLimit: 2);
            var groups = await MeetingsModule.ExecuteQueryAsync(new GetAllMeetingGroupsQuery());
            var groupId = groups.Single().Id;
            var candidates = new[] { Guid.NewGuid(), Guid.NewGuid() };
            foreach (var candidate in candidates)
            {
                await CreateMemberAsync(candidate);
                await ExecutionContext.RunAsAsync(candidate, () =>
                    MeetingsModule.ExecuteCommandAsync(new JoinToGroupCommand(groupId)));
            }

            await using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync();
            await using var rowLock = await connection.BeginTransactionAsync();
            await connection.ExecuteAsync(
                "SELECT id FROM meetings.meetings WHERE id = @MeetingId FOR UPDATE",
                new { MeetingId = meetingId },
                rowLock);
            var attempts = candidates.Select(TrySignupAsync).ToArray();

            await using var observer = new NpgsqlConnection(ConnectionString);
            const string waiting = "SELECT count(*) FROM pg_stat_activity " +
                                   "WHERE datname = current_database() " +
                                   "AND wait_event_type = 'Lock' " +
                                   "AND query LIKE 'SELECT id FROM meetings.meetings%FOR UPDATE'";
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            try
            {
                while (await observer.ExecuteScalarAsync<int>(
                    new CommandDefinition(waiting, cancellationToken: timeout.Token)) != candidates.Length)
                {
                    await Task.Delay(25, timeout.Token);
                }
            }
            finally
            {
                await rowLock.RollbackAsync();
            }

            var winners = (await Task.WhenAll(attempts)).OfType<Guid>().ToArray();
            Assert.That(winners, Has.Length.EqualTo(1));
            var winner = winners.Single();
            var other = candidates.Single(candidate => candidate != winner);

            var attendees = await MeetingsModule.ExecuteQueryAsync(new GetMeetingAttendeesQuery(meetingId));
            Assert.That(attendees.Select(attendee => attendee.AttendeeId), Is.EquivalentTo(new[] { organizerId, winner }));

            await ExecutionContext.RunAsAsync(other, () =>
                MeetingsModule.ExecuteCommandAsync(new SignUpMemberToWaitlistCommand(meetingId)));
            await ExecutionContext.RunAsAsync(winner, () =>
                MeetingsModule.ExecuteCommandAsync(new AddMeetingNotAttendeeCommand(meetingId)));

            attendees = await MeetingsModule.ExecuteQueryAsync(new GetMeetingAttendeesQuery(meetingId));
            Assert.That(attendees.Select(attendee => attendee.AttendeeId), Is.EquivalentTo(new[] { organizerId, other }));

            async Task<Guid?> TrySignupAsync(Guid candidate)
            {
                try
                {
                    await ExecutionContext.RunAsAsync(candidate, () =>
                        MeetingsModule.ExecuteCommandAsync(new AddMeetingAttendeeCommand(meetingId, 0)));
                    return candidate;
                }
                catch (BusinessRuleValidationException exception) when (exception.BrokenRule is MeetingAttendeesNumberIsAboveLimitRule)
                {
                    return null;
                }
            }
        }

        private Task CreateMemberAsync(Guid member)
        {
            var userName = $"member-{member:N}";
            return MeetingsModule.ExecuteCommandAsync(new CreateMemberCommand(
                Guid.NewGuid(), member, userName, $"{userName}@example.test", "Meeting", "Member", "Meeting Member"));
        }
    }
}
