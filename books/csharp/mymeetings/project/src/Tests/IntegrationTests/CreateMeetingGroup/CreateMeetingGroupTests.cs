using CompanyName.MyMeetings.BuildingBlocks.IntegrationTests.Probing;
using CompanyName.MyMeetings.IntegrationTests.SeedWork;
using CompanyName.MyMeetings.Modules.Administration.Application.Contracts;
using CompanyName.MyMeetings.Modules.Administration.Application.MeetingGroupProposals.AcceptMeetingGroupProposal;
using CompanyName.MyMeetings.Modules.Administration.Application.MeetingGroupProposals.GetMeetingGroupProposal;
using CompanyName.MyMeetings.Modules.Administration.Domain.MeetingGroupProposals;
using CompanyName.MyMeetings.Modules.Administration.IntegrationEvents.MeetingGroupProposals;
using CompanyName.MyMeetings.Modules.Meetings.Application.Contracts;
using CompanyName.MyMeetings.Modules.Meetings.Application.MeetingGroupProposals.ProposeMeetingGroup;
using CompanyName.MyMeetings.Modules.Meetings.Application.MeetingGroups.GetAllMeetingGroups;
using Dapper;
using Npgsql;
using NUnit.Framework;

namespace CompanyName.MyMeetings.IntegrationTests.CreateMeetingGroup
{
    public class CreateMeetingGroupTests : TestBase
    {
        private string Recipient => $"{ExecutionContext.UserId:N}@example.test";

        [SetUp]
        public async Task RegisterCreator()
        {
            await using var db = new NpgsqlConnection(ConnectionString);
            await db.ExecuteAsync(
                "INSERT INTO meetings.members (id, login, email, firstname, lastname, name) " +
                "VALUES (@Id, @Email, @Email, 'Lia', 'Lima', 'Lia Lima')",
                new { Id = ExecutionContext.UserId, Email = Recipient });
        }

        [Test]
        public async Task CreateMeetingGroupScenario_WhenProposalIsAccepted()
        {
            var name = new string('A', 255);
            var meetingGroupId = await MeetingsModule.ExecuteCommandAsync(
                new ProposeMeetingGroupCommand(
                    name,
                    "Description",
                    "Location",
                    "PL"));

            await AssertEventually(
                new GetMeetingGroupProposalFromAdministrationProbe(meetingGroupId, AdministrationModule),
                10000);

            await AdministrationModule.ExecuteCommandAsync(new AcceptMeetingGroupProposalCommand(meetingGroupId));

            await AssertEventually(
                new GetCreatedMeetingGroupFromMeetingsProbe(meetingGroupId, MeetingsModule),
                15000);
            await AssertEventually(new GroupEmailProbe(ConnectionString, Recipient, name + " created"), 15000);
        }

        [Test]
        public async Task LostAcknowledgements_DoNotBlockTheNextGroup()
        {
            await using var db = new NpgsqlConnection(ConnectionString);
            await db.OpenAsync();
            var first = await CreateAndApprove("Recife");
            var proposal = await Reopen("meetings", "MeetingGroupProposedNotification");
            var approval = await Reopen("administration", "MeetingGroupProposalAcceptedNotification");
            var next = await CreateAndApprove("Olinda");

            Assert.That(next, Is.Not.EqualTo(first));
            var groups = await db.QueryAsync<Guid>("SELECT id FROM meetings.meetinggroups");
            Assert.That(groups, Is.EquivalentTo(new[] { first, next }));
            await CheckDelivery("meetings", "administration", proposal);
            await CheckDelivery("administration", "meetings", approval);

            await AssertEventually(
                new GroupEmailProbe(ConnectionString, Recipient, "Olinda created", "Recife created"),
                15000);

            // Reusing an existing ID for a different decision must never look like a retry.
            Assert.ThrowsAsync<InvalidOperationException>(() => EventsBus.Publish(
                new MeetingGroupProposalAcceptedIntegrationEvent(approval, DateTime.UtcNow, next)));

            async Task<Guid> CreateAndApprove(string name)
            {
                var id = await MeetingsModule.ExecuteCommandAsync(
                    new ProposeMeetingGroupCommand(name, "Description", name, "BR"));
                await AssertEventually(new GetMeetingGroupProposalFromAdministrationProbe(id, AdministrationModule), 15000);
                await AdministrationModule.ExecuteCommandAsync(new AcceptMeetingGroupProposalCommand(id));
                await AssertEventually(new GetCreatedMeetingGroupFromMeetingsProbe(id, MeetingsModule), 20000);
                return id;
            }

            async Task<Guid> Reopen(string source, string type)
            {
                // Only replay completed work. Keep the destination's receipt intact.
                return await db.QuerySingleAsync<Guid>(
                    $"UPDATE {source}.outboxmessages SET processeddate = NULL " +
                    "WHERE type = @type AND processeddate IS NOT NULL RETURNING id",
                    new { type });
            }

            async Task CheckDelivery(string source, string destination, Guid id)
            {
                var count = await db.ExecuteScalarAsync<int>(
                    $"SELECT count(*) FROM {source}.outboxmessages AS o " +
                    $"JOIN {destination}.inboxmessages AS i ON i.id = o.id " +
                    "WHERE o.id = @id AND o.processeddate IS NOT NULL AND i.processeddate IS NOT NULL",
                    new { id });
                Assert.That(count, Is.EqualTo(1), source);
            }
        }

        private sealed class GroupEmailProbe : IProbe
        {
            private readonly string _connectionString;
            private readonly string _recipient;
            private readonly string[] _expected;
            private string[] _subjects = Array.Empty<string>();

            public GroupEmailProbe(string connectionString, string recipient, params string[] expected)
            {
                _connectionString = connectionString;
                _recipient = recipient;
                _expected = expected;
            }

            public async Task SampleAsync()
            {
                await using var db = new NpgsqlConnection(_connectionString);
                var subjects = await db.QueryAsync<string>(
                    """SELECT subject FROM app.emails WHERE "to" = @Recipient ORDER BY subject""",
                    new { Recipient = _recipient });
                _subjects = subjects.ToArray();
            }

            public bool IsSatisfied() => _subjects.SequenceEqual(_expected);

            public string DescribeFailureTo() => $"Expected {_expected.Length} group emails, found {_subjects.Length}.";
        }

        private class GetCreatedMeetingGroupFromMeetingsProbe : IProbe
        {
            private readonly Guid _expectedMeetingGroupId;

            private readonly IMeetingsModule _meetingsModule;

            private List<MeetingGroupDto> _allMeetingGroups;

            public GetCreatedMeetingGroupFromMeetingsProbe(
                Guid expectedMeetingGroupId,
                IMeetingsModule meetingsModule)
            {
                _expectedMeetingGroupId = expectedMeetingGroupId;
                _meetingsModule = meetingsModule;
            }

            public bool IsSatisfied()
            {
                return _allMeetingGroups != null &&
                       _allMeetingGroups.Any(x => x.Id == _expectedMeetingGroupId);
            }

            public async Task SampleAsync()
            {
                _allMeetingGroups = await _meetingsModule.ExecuteQueryAsync(new GetAllMeetingGroupsQuery());
            }

            public string DescribeFailureTo()
                => $"Meeting group with ID: {_expectedMeetingGroupId} is not created";
        }

        private class GetMeetingGroupProposalFromAdministrationProbe : IProbe
        {
            private readonly Guid _expectedMeetingGroupProposalId;

            private readonly IAdministrationModule _administrationModule;

            private MeetingGroupProposalDto _meetingGroupProposal;

            public GetMeetingGroupProposalFromAdministrationProbe(
                Guid expectedMeetingGroupProposalId,
                IAdministrationModule administrationModule)
            {
                _expectedMeetingGroupProposalId = expectedMeetingGroupProposalId;
                _administrationModule = administrationModule;
            }

            public bool IsSatisfied()
            {
                if (_meetingGroupProposal == null)
                {
                    return false;
                }

                if (_meetingGroupProposal.Id == _expectedMeetingGroupProposalId &&
                    _meetingGroupProposal.StatusCode == MeetingGroupProposalStatus.ToVerify.Value)
                {
                    return true;
                }

                return false;
            }

            public async Task SampleAsync()
            {
                try
                {
                    _meetingGroupProposal =
                        await _administrationModule.ExecuteQueryAsync(
                            new GetMeetingGroupProposalQuery(_expectedMeetingGroupProposalId));
                }
                catch
                {
                    // ignored
                }
            }

            public string DescribeFailureTo()
                => $"Meeting group proposal with ID: {_expectedMeetingGroupProposalId} to verification not created";
        }
    }
}