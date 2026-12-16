using CompanyName.MyMeetings.BuildingBlocks.Domain;
using CompanyName.MyMeetings.Modules.Administration.Application.MeetingGroupProposals.AcceptMeetingGroupProposal;
using CompanyName.MyMeetings.Modules.Administration.Application.MeetingGroupProposals.GetMeetingGroupProposal;
using CompanyName.MyMeetings.Modules.Administration.Application.MeetingGroupProposals.RequestMeetingGroupProposalVerification;
using CompanyName.MyMeetings.Modules.Administration.Domain.MeetingGroupProposals;
using CompanyName.MyMeetings.Modules.Administration.Domain.MeetingGroupProposals.Rules;
using CompanyName.MyMeetings.Modules.Administration.IntegrationTests.SeedWork;
using Dapper;
using Npgsql;
using NUnit.Framework;

namespace CompanyName.MyMeetings.Modules.Administration.IntegrationTests.MeetingGroupProposals
{
    [TestFixture]
    public class MeetingGroupProposalTests : TestBase
    {
        [Test]
        public async Task RequestMeetingGroupProposalVerification_Test()
        {
            var proposalId = await AdministrationModule.ExecuteCommandAsync(new RequestMeetingGroupProposalVerificationCommand(
                MeetingGroupProposalSampleData.MeetingGroupProposalId,
                MeetingGroupProposalSampleData.MeetingGroupProposalId,
                MeetingGroupProposalSampleData.Name,
                MeetingGroupProposalSampleData.Description,
                MeetingGroupProposalSampleData.LocationCity,
                MeetingGroupProposalSampleData.LocationCountryCode,
                MeetingGroupProposalSampleData.ProposalUserId,
                MeetingGroupProposalSampleData.ProposalDate));

            var meetingGroupProposal = await AdministrationModule.ExecuteQueryAsync(new GetMeetingGroupProposalQuery(proposalId));

            Assert.That(meetingGroupProposal.Id, Is.EqualTo(MeetingGroupProposalSampleData.MeetingGroupProposalId));
            Assert.That(meetingGroupProposal.StatusCode, Is.EqualTo(MeetingGroupProposalStatus.ToVerify.Value));
            Assert.That(meetingGroupProposal.Name, Is.EqualTo(MeetingGroupProposalSampleData.Name));
            Assert.That(meetingGroupProposal.Description, Is.EqualTo(MeetingGroupProposalSampleData.Description));
            Assert.That(meetingGroupProposal.LocationCity, Is.EqualTo(MeetingGroupProposalSampleData.LocationCity));
            Assert.That(meetingGroupProposal.LocationCountryCode, Is.EqualTo(MeetingGroupProposalSampleData.LocationCountryCode));
            Assert.That(meetingGroupProposal.ProposalUserId, Is.EqualTo(MeetingGroupProposalSampleData.ProposalUserId));
            Assert.That(meetingGroupProposal.ProposalDate, Is.EqualTo(MeetingGroupProposalSampleData.ProposalDate));
        }

        [Test]
        public async Task AcceptMeetingGroupProposal_WhenProposalIsNotAccepted_IsSuccessful()
        {
            var proposalId = await AdministrationModule.ExecuteCommandAsync(new RequestMeetingGroupProposalVerificationCommand(
                MeetingGroupProposalSampleData.MeetingGroupProposalId,
                MeetingGroupProposalSampleData.MeetingGroupProposalId,
                MeetingGroupProposalSampleData.Name,
                MeetingGroupProposalSampleData.Description,
                MeetingGroupProposalSampleData.LocationCity,
                MeetingGroupProposalSampleData.LocationCountryCode,
                MeetingGroupProposalSampleData.ProposalUserId,
                MeetingGroupProposalSampleData.ProposalDate));

            await AdministrationModule.ExecuteCommandAsync(
                new AcceptMeetingGroupProposalCommand(MeetingGroupProposalSampleData.MeetingGroupProposalId));

            var meetingGroupProposal = await AdministrationModule.ExecuteQueryAsync(new GetMeetingGroupProposalQuery(proposalId));
            Assert.That(meetingGroupProposal.StatusCode, Is.EqualTo(MeetingGroupProposalStatus.Verified.Value));
            Assert.That(meetingGroupProposal.DecisionUserId, Is.EqualTo(ExecutionContext.UserId));

            var acceptedNotification = await GetLastOutboxMessage<MeetingGroupProposalAcceptedNotification>();

            Assert.That(acceptedNotification.DomainEvent.MeetingGroupProposalId.Value, Is.EqualTo(proposalId));
        }

        [Test]
        public async Task ConcurrentApprovals_OnlyOneSucceedsAndWritesAnOutboxMessage()
        {
            var proposalId = Guid.NewGuid();
            await AdministrationModule.ExecuteCommandAsync(new RequestMeetingGroupProposalVerificationCommand(
                proposalId,
                proposalId,
                MeetingGroupProposalSampleData.Name,
                MeetingGroupProposalSampleData.Description,
                MeetingGroupProposalSampleData.LocationCity,
                MeetingGroupProposalSampleData.LocationCountryCode,
                MeetingGroupProposalSampleData.ProposalUserId,
                MeetingGroupProposalSampleData.ProposalDate));

            await using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync();
            await using var rowLock = await connection.BeginTransactionAsync();
            await connection.ExecuteAsync(
                "SELECT id FROM administration.meetinggroupproposals WHERE id = @ProposalId FOR UPDATE",
                new { ProposalId = proposalId },
                rowLock);
            var first = TryApproveAsync();
            var second = TryApproveAsync();

            await using var observer = new NpgsqlConnection(ConnectionString);
            const string waiting = "SELECT count(*) FROM pg_stat_activity " +
                                   "WHERE datname = current_database() " +
                                   "AND wait_event_type = 'Lock' " +
                                   "AND query LIKE 'SELECT id FROM administration.meetinggroupproposals%FOR UPDATE'";
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            try
            {
                while (await observer.ExecuteScalarAsync<int>(
                    new CommandDefinition(waiting, cancellationToken: timeout.Token)) != 2)
                {
                    await Task.Delay(25, timeout.Token);
                }
            }
            finally
            {
                await rowLock.RollbackAsync();
            }

            Assert.That(await Task.WhenAll(first, second), Is.EquivalentTo(new[] { true, false }));
            var proposal = await AdministrationModule.ExecuteQueryAsync(new GetMeetingGroupProposalQuery(proposalId));
            Assert.That(proposal.StatusCode, Is.EqualTo(MeetingGroupProposalStatus.Verified.Value));

            var messages = await OutboxMessagesHelper.GetOutboxMessages(connection);
            var accepted = messages.Single(message => message.Type == "MeetingGroupProposalAcceptedNotification");
            var notification = OutboxMessagesHelper.Deserialize<MeetingGroupProposalAcceptedNotification>(accepted);
            Assert.That(notification.DomainEvent.MeetingGroupProposalId.Value, Is.EqualTo(proposalId));

            async Task<bool> TryApproveAsync()
            {
                try
                {
                    await AdministrationModule.ExecuteCommandAsync(new AcceptMeetingGroupProposalCommand(proposalId));
                    return true;
                }
                catch (BusinessRuleValidationException exception) when (exception.BrokenRule is MeetingGroupProposalCanBeVerifiedOnceRule)
                {
                    return false;
                }
            }
        }

        [Test]
        public async Task AcceptMeetingGroupProposal_WhenProposalIsAlreadyAccepted_BreaksMeetingGroupProposalCanBeVerifiedOnceRule()
        {
            var proposalId = await AdministrationModule.ExecuteCommandAsync(new RequestMeetingGroupProposalVerificationCommand(
                MeetingGroupProposalSampleData.MeetingGroupProposalId,
                MeetingGroupProposalSampleData.MeetingGroupProposalId,
                MeetingGroupProposalSampleData.Name,
                MeetingGroupProposalSampleData.Description,
                MeetingGroupProposalSampleData.LocationCity,
                MeetingGroupProposalSampleData.LocationCountryCode,
                MeetingGroupProposalSampleData.ProposalUserId,
                MeetingGroupProposalSampleData.ProposalDate));

            await AdministrationModule.ExecuteCommandAsync(
                new AcceptMeetingGroupProposalCommand(MeetingGroupProposalSampleData.MeetingGroupProposalId));

            AssertBrokenRule<MeetingGroupProposalCanBeVerifiedOnceRule>(async () =>
                await AdministrationModule.ExecuteCommandAsync(
                    new AcceptMeetingGroupProposalCommand(MeetingGroupProposalSampleData.MeetingGroupProposalId)));
        }
    }
}