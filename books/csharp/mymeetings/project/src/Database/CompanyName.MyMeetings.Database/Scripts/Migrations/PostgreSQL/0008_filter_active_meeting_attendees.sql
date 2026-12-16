CREATE OR REPLACE VIEW meetings.v_meetingattendees
AS
SELECT
    attendee.meetingid,
    attendee.attendeeid,
    attendee.decisiondate,
    attendee.rolecode,
    attendee.guestsnumber,
    member.firstname,
    member.lastname
FROM meetings.meetingattendees AS attendee
INNER JOIN meetings.members AS member ON member.id = attendee.attendeeid
WHERE NOT attendee.decisionchanged AND NOT attendee.isremoved;
