CREATE OR REPLACE VIEW meetings.v_meetingcomments AS
SELECT id, meetingid, authorid, inreplytocommentid, comment, createdate, editdate, likescount
FROM meetings.meetingcomments
WHERE NOT isremoved;
