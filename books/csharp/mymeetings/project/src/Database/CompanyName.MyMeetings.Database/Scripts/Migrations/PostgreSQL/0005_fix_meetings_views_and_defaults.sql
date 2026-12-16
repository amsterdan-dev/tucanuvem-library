ALTER VIEW meetings.v_countriess RENAME TO v_countries;

ALTER TABLE meetings.meetingcomments ALTER COLUMN likescount SET DEFAULT 0;
