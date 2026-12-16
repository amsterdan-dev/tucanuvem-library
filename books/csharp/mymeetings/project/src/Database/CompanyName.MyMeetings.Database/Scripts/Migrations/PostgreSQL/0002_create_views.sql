CREATE VIEW administration.v_meetinggroupproposals
AS
SELECT
    meetinggroupproposal.id,
    meetinggroupproposal.name,
    meetinggroupproposal.description,
    meetinggroupproposal.locationcity,
    meetinggroupproposal.locationcountrycode,
    meetinggroupproposal.proposaluserid,
    meetinggroupproposal.proposaldate,
    meetinggroupproposal.statuscode,
    meetinggroupproposal.decisiondate,
    meetinggroupproposal.decisionuserid,
    meetinggroupproposal.decisioncode,
    meetinggroupproposal.decisionrejectreason
FROM administration.meetinggroupproposals AS meetinggroupproposal;

CREATE VIEW administration.v_members
AS
SELECT
    member.id,
    member.login,
    member.email,
    member.firstname,
    member.lastname,
    member.name
FROM administration.members AS member;

CREATE VIEW meetings.v_countriess
AS
SELECT
    country.code,
    country.name
FROM meetings.countries AS country;

CREATE VIEW meetings.v_meetingattendees
AS
SELECT
    meetingattendee.meetingid,
    meetingattendee.attendeeid,
    meetingattendee.decisiondate,
    meetingattendee.rolecode,
    meetingattendee.guestsnumber,

    member.firstname,
    member.lastname
FROM meetings.meetingattendees AS meetingattendee
    INNER JOIN meetings.members AS member
        ON meetingattendee.attendeeid = member.id;

CREATE VIEW meetings.v_meetingcomments
AS
SELECT
    meetingcomments.Id,
    meetingcomments.MeetingId,
    meetingcomments.AuthorId,
    meetingcomments.InReplyToCommentId,
    meetingcomments.Comment,
    meetingcomments.CreateDate,
    meetingcomments.EditDate
FROM meetings.meetingcomments AS meetingcomments
WHERE NOT meetingcomments.IsRemoved;

CREATE VIEW meetings.v_meetingdetails
AS
SELECT
    meeting.id,
    meeting.meetinggroupid,
    meeting.title,
    meeting.termstartdate,
    meeting.termenddate,
    meeting.description,
    meeting.locationname,
    meeting.locationaddress,
    meeting.locationpostalcode,
    meeting.locationcity,
    meeting.attendeeslimit,
    meeting.guestslimit,
    meeting.rsvptermstartdate,
    meeting.rsvptermenddate,
    meeting.eventfeevalue,
    meeting.eventfeecurrency
FROM meetings.meetings AS meeting;

CREATE VIEW meetings.v_meetinggroupmembers
AS
SELECT
    meetinggroupmember.MeetingGroupId,
    meetinggroupmember.MemberId,
    meetinggroupmember.RoleCode
FROM meetings.meetinggroupmembers AS meetinggroupmember;

CREATE VIEW meetings.v_meetinggroupproposals
AS
SELECT
    meetinggroupproposal.id,
    meetinggroupproposal.name,
    meetinggroupproposal.description,
    meetinggroupproposal.locationcity,
    meetinggroupproposal.locationcountrycode,
    meetinggroupproposal.proposaluserid,
    meetinggroupproposal.proposaldate,
    meetinggroupproposal.statuscode
FROM meetings.meetinggroupproposals AS meetinggroupproposal;

CREATE VIEW meetings.v_meetinggroups
AS
SELECT
    meetinggroup.Id,
    meetinggroup.name,
    meetinggroup.description,
    meetinggroup.locationcountrycode,
    meetinggroup.locationcity
FROM meetings.meetinggroups AS meetinggroup;

CREATE VIEW meetings.v_meetings
AS
SELECT
    Meeting.id,
    Meeting.title,
    Meeting.description,
    Meeting.LocationAddress,
    Meeting.LocationCity,
    Meeting.LocationPostalCode,
    Meeting.TermStartDate,
    Meeting.TermEndDate
FROM meetings.meetings AS meeting;

CREATE VIEW meetings.v_membermeetinggroups
AS
SELECT
    meetinggroup.Id,
    meetinggroup.name,
    meetinggroup.description,
    meetinggroup.locationcountrycode,
    meetinggroup.locationcity,

    meetinggroupmember.memberid,
    meetinggroupmember.rolecode,
    meetinggroupmember.isactive,
    meetinggroupmember.joineddate
FROM meetings.meetinggroups AS meetinggroup
    INNER JOIN meetings.meetinggroupmembers AS meetinggroupmember
        ON meetinggroup.id = meetinggroupmember.meetinggroupid;

CREATE VIEW meetings.v_membermeetings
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
        ON meeting.id = meetingattendee.meetingid;

CREATE VIEW meetings.v_members
AS
SELECT
    member.Id,
    member.name,
    member.login,
    member.email
FROM meetings.members AS member;

CREATE VIEW registrations.v_userregistrations
AS
SELECT
    userregistration.id,
    userregistration.login,
    userregistration.email,
    userregistration.firstname,
    userregistration.lastname,
    userregistration.name,
    userregistration.statuscode,
    userregistration.password
FROM registrations.userregistrations AS userregistration;

CREATE VIEW users.v_userpermissions
AS
SELECT
    DISTINCT
    userrole.UserId,
    rolestopermission.PermissionCode
FROM users.userroles AS userrole
    INNER JOIN users.rolestopermissions AS rolestopermission
        ON userrole.RoleCode = rolestopermission.RoleCode;

CREATE VIEW users.v_userroles
AS
SELECT
    userrole.userid,
    userrole.rolecode
FROM users.userroles AS userrole;

CREATE VIEW users.v_users
AS
SELECT
    "user".id,
    "user".isactive,
    "user".login,
    "user".password,
    "user".email,
    "user".name
FROM users.users AS "user";
