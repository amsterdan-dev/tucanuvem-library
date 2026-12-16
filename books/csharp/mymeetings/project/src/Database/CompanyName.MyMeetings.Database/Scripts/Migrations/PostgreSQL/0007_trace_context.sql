-- Optional W3C trace context for work that continues outside the HTTP request.
ALTER TABLE meetings.outboxmessages
    ADD COLUMN traceparent text,
    ADD COLUMN tracestate text;

ALTER TABLE meetings.inboxmessages
    ADD COLUMN traceparent text,
    ADD COLUMN tracestate text;

ALTER TABLE meetings.internalcommands
    ADD COLUMN traceparent text,
    ADD COLUMN tracestate text;

ALTER TABLE administration.outboxmessages
    ADD COLUMN traceparent text,
    ADD COLUMN tracestate text;

ALTER TABLE administration.inboxmessages
    ADD COLUMN traceparent text,
    ADD COLUMN tracestate text;

ALTER TABLE administration.internalcommands
    ADD COLUMN traceparent text,
    ADD COLUMN tracestate text;

ALTER TABLE registrations.outboxmessages
    ADD COLUMN traceparent text,
    ADD COLUMN tracestate text;

ALTER TABLE users.outboxmessages
    ADD COLUMN traceparent text,
    ADD COLUMN tracestate text;
