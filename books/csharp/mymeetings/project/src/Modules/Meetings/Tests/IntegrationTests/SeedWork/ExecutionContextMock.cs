using CompanyName.MyMeetings.BuildingBlocks.Application;

namespace CompanyName.MyMeetings.Modules.Meetings.IntegrationTests.SeedWork
{
    public class ExecutionContextMock : IExecutionContextAccessor
    {
        private readonly Guid _userId;
        private readonly AsyncLocal<Guid?> _currentUserId = new();

        public ExecutionContextMock(Guid userId)
        {
            _userId = userId;
        }

        public Guid UserId => _currentUserId.Value ?? _userId;

        public async Task RunAsAsync(Guid userId, Func<Task> action)
        {
            var previousUser = _currentUserId.Value;
            _currentUserId.Value = userId;
            try
            {
                await action();
            }
            finally
            {
                _currentUserId.Value = previousUser;
            }
        }

        public Guid CorrelationId { get; }

        public bool IsAvailable { get; }
    }
}