using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace CompanyName.MyMeetings.BuildingBlocks.Application.Observability;

public static class MeetingsTelemetry
{
    public const string Name = "MyMeetings";
    public const string ProposalIdTag = "mymeetings.proposal.id";

    public static ActivitySource Activities { get; } = new(Name);

    private static readonly Meter Meter = new(Name);
    private static readonly Counter<long> ProposalTransitions =
        Meter.CreateCounter<long>("mymeetings.proposal.transitions", description: "Committed proposal submissions and approvals.");

    public static string CurrentTraceParent =>
        Activity.Current is { IdFormat: ActivityIdFormat.W3C } activity ? activity.Id : null;

    public static string CurrentTraceState => Activity.Current?.TraceStateString;

    public static Activity StartMessage(
        string module, string stage, string type, string traceParent, string traceState)
    {
        if (!ActivityContext.TryParse(traceParent, traceState, isRemote: false, out var parent))
        {
            return null;
        }

        return Activities.StartActivity(
            $"{module} {stage} {type.Split('.')[^1]}",
            ActivityKind.Consumer,
            parent,
            new ActivityTagsCollection
            {
                { "mymeetings.module", module },
                { "mymeetings.queue.stage", stage },
                { "messaging.message.type", type }
            });
    }

    public static void RecordProposalTransition(string transition) =>
        ProposalTransitions.Add(1, new KeyValuePair<string, object>("transition", transition));
}
