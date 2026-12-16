using CompanyName.MyMeetings.BuildingBlocks.Infrastructure;
using CompanyName.MyMeetings.Modules.Meetings.Application.Configuration.Commands;
using CompanyName.MyMeetings.Modules.Meetings.Application.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CompanyName.MyMeetings.Modules.Meetings.Infrastructure.Configuration.Processing
{
    internal class UnitOfWorkCommandHandlerDecorator<T> : ICommandHandler<T>
        where T : ICommand
    {
        private readonly ICommandHandler<T> _decorated;
        private readonly IUnitOfWork _unitOfWork;
        private readonly MeetingsContext _meetingContext;

        public UnitOfWorkCommandHandlerDecorator(
            ICommandHandler<T> decorated,
            IUnitOfWork unitOfWork,
            MeetingsContext meetingContext)
        {
            _decorated = decorated;
            _unitOfWork = unitOfWork;
            _meetingContext = meetingContext;
        }

        public async Task Handle(T command, CancellationToken cancellationToken)
        {
            var capacityCommand = command as IMeetingCapacityCommand;
            await using var transaction = capacityCommand is null
                ? null
                : await _meetingContext.Database.BeginTransactionAsync(cancellationToken);

            if (capacityCommand is not null)
            {
                // Lock the aggregate before the handler reads the attendees and waitlist.
                await _meetingContext.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT id FROM meetings.meetings WHERE id = {capacityCommand.MeetingId} FOR UPDATE",
                    cancellationToken);
            }

            await this._decorated.Handle(command, cancellationToken);

            if (command is InternalCommandBase)
            {
                var internalCommand =
                    await _meetingContext.InternalCommands.FirstOrDefaultAsync(
                        x => x.Id == command.Id,
                        cancellationToken: cancellationToken);

                if (internalCommand != null)
                {
                    internalCommand.ProcessedDate = DateTime.UtcNow;
                }
            }

            await this._unitOfWork.CommitAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
    }
}