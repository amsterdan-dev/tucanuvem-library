CREATE OR REPLACE VIEW meetings.v_membermeetings
AS
SELECT
    meeting.id,
    meeting.title,
    meeting.description,
    meeting.locationaddress,
    meeting.locationcity,
    meeting.locationpostalcode,
    meeting.termstartdate,
    meeting.termenddate,

    meetingattendee.attendeeid,
    meetingattendee.isremoved,
    meetingattendee.rolecode
FROM meetings.meetings AS meeting
    INNER JOIN meetings.meetingattendees AS meetingattendee
        ON meeting.id = meetingattendee.meetingid
WHERE NOT meetingattendee.decisionchanged AND NOT meetingattendee.isremoved;
