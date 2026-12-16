CREATE SCHEMA IF NOT EXISTS administration;
CREATE SCHEMA IF NOT EXISTS app;
CREATE SCHEMA IF NOT EXISTS meetings;
CREATE SCHEMA IF NOT EXISTS payments;
CREATE SCHEMA IF NOT EXISTS registrations;
CREATE SCHEMA IF NOT EXISTS users;

CREATE TABLE administration.inboxmessages
(
    id uuid NOT NULL,
    occurredon timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    CONSTRAINT pk_administration_inboxmessages_id PRIMARY KEY (id)
);

CREATE TABLE administration.internalcommands
(
    id uuid NOT NULL,
    enqueuedate timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    error text NULL,
    CONSTRAINT pk_administration_internalcommands_id PRIMARY KEY (id)
);

CREATE TABLE administration.meetinggroupproposals
(
    id uuid NOT NULL,
    name varchar(255) NOT NULL,
    description VARCHAR(200) NULL,
    locationcity varchar(50) NOT NULL,
    locationcountrycode varchar(3) NOT NULL,
    proposaluserid uuid NOT NULL,
    proposaldate timestamptz NOT NULL,
    statuscode varchar(50) NOT NULL,
    decisiondate timestamptz NULL,
    decisionuserid uuid NULL,
    decisioncode varchar(50) NULL,
    decisionrejectreason varchar(250) NULL,
    CONSTRAINT pk_administration_meetinggroupproposals_id PRIMARY KEY (id)
);

CREATE TABLE administration.members
(
    id uuid NOT NULL,
    login varchar(100) NOT NULL,
    email varchar (255) NOT NULL,
    firstname varchar(50) NOT NULL,
    lastname varchar(50) NOT NULL,
    name varchar (255) NOT NULL,
    CONSTRAINT pk_administration_members_id PRIMARY KEY (id)
);

CREATE TABLE administration.outboxmessages
(
    id uuid NOT NULL,
    occurredon timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    CONSTRAINT pk_administration_outboxmessages_id PRIMARY KEY (id)
);

CREATE TABLE app.emails
(
    id uuid NOT NULL,
    "from" varchar(255) NOT NULL,
    "to" varchar(255) NOT NULL,
    subject varchar(255) NOT NULL,
    content text NOT NULL,
    date timestamptz NOT NULL,
    CONSTRAINT pk_app_emails_id PRIMARY KEY (id)
);

CREATE TABLE meetings.countries
(
    code CHAR(2) NOT NULL,
    name varchar(50) NOT NULL,
    CONSTRAINT pk_meetings_countries_code PRIMARY KEY (code)
);

CREATE TABLE meetings.inboxmessages
(
    id uuid NOT NULL,
    occurredon timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    CONSTRAINT pk_meetings_inboxmessages_id PRIMARY KEY (id)
);

CREATE TABLE meetings.internalcommands
(
    id uuid NOT NULL,
    enqueuedate timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    error text NULL,
    CONSTRAINT pk_meetings_internalcommands_id PRIMARY KEY (id)
);

CREATE TABLE meetings.meetingattendees
(
    meetingid uuid NOT NULL,
    attendeeid uuid NOT NULL,
    decisiondate timestamptz NOT NULL,
    rolecode VARCHAR(50) NULL,
    guestsnumber integer NULL,
    decisionchanged boolean NOT NULL,
    decisionchangedate timestamptz NULL,
    isremoved boolean NOT NULL,
    removingmemberid uuid NULL,
    removingreason varchar(500) NULL,
    removeddate timestamptz NULL,
    becamenotattendeedate timestamptz NULL,
    feevalue DECIMAL(5, 0) NULL,
    feecurrency VARCHAR(3) NULL,
    isfeepaid boolean NOT NULL,
    CONSTRAINT pk_meetings_meetingattendees_id PRIMARY KEY (meetingid, attendeeid, decisiondate)
);

CREATE TABLE meetings.meetingcomments
(
    id                    uuid NOT NULL,
    meetingid             uuid NOT NULL,
    authorid              uuid NOT NULL,
    inreplytocommentid    uuid NULL,
    comment               VARCHAR(300)     NULL,
    isremoved             boolean              NOT NULL,
    removedbyreason       VARCHAR(300)     NULL,
    createdate            timestamptz         NOT NULL,
    editdate              timestamptz         NULL,
    likescount            integer              NOT NULL,
    CONSTRAINT pk_meetings_meetingcomments_id PRIMARY KEY (id)
);

CREATE TABLE meetings.meetinggroupmembers
(
    meetinggroupid uuid NOT NULL,
    memberid uuid NOT NULL,
    joineddate timestamptz NOT NULL,
    rolecode VARCHAR(50) NOT NULL,
    isactive boolean NOT NULL,
    leavedate timestamptz NULL,
    CONSTRAINT pk_meetings_meetinggroupmembers_meetinggroupid_memberid_joineddate PRIMARY KEY (meetinggroupid, memberid, joineddate)
);

CREATE TABLE meetings.meetinggroupproposals
(
    id uuid NOT NULL,
    name varchar(255) NOT NULL,
    description VARCHAR(200) NULL,
    locationcity varchar(50) NOT NULL,
    locationcountrycode varchar(3) NOT NULL,
    proposaluserid uuid NOT NULL,
    proposaldate timestamptz NOT NULL,
    statuscode varchar(50) NOT NULL,
    CONSTRAINT pk_meetings_meetinggroupproposals_id PRIMARY KEY (id)
);

CREATE TABLE meetings.meetinggroups
(
    id uuid NOT NULL,
    name varchar(255) NOT NULL,
    description VARCHAR(200) NULL,
    locationcity varchar(50) NOT NULL,
    locationcountrycode varchar(3) NOT NULL,
    creatorid uuid NOT NULL,
    createdate timestamptz NOT NULL,
    paymentdateto DATE NULL,
    CONSTRAINT pk_meetings_meetinggroups_id PRIMARY KEY (id)
);

CREATE TABLE meetings.meetingnotattendees
(
    meetingid uuid NOT NULL,
    memberid uuid NOT NULL,
    decisiondate timestamptz NOT NULL,
    decisionchanged boolean NOT NULL,
    decisionchangedate timestamptz NULL,
    CONSTRAINT pk_meetings_meetingnotattendees_id PRIMARY KEY (meetingid, memberid, decisiondate)
);

CREATE TABLE meetings.meetingwaitlistmembers
(
    meetingid uuid NOT NULL,
    memberid uuid NOT NULL,
    signupdate timestamptz NOT NULL,
    issignedoff boolean NOT NULL,
    signoffdate timestamptz NULL,
    ismovedtoattendees boolean NOT NULL,
    movedtoattendeesdate timestamptz NULL,
    CONSTRAINT pk_meetings_meetingwaitlistmembers_meetingid_memberid_signupdate PRIMARY KEY (meetingid, memberid, signupdate)
);

CREATE TABLE meetings.meetings
(
    id uuid NOT NULL,
    meetinggroupid uuid NOT NULL,
    creatorid uuid NOT NULL,
    createdate timestamptz NOT NULL,
    title varchar(200) NOT NULL,
    description varchar(4000) NOT NULL,
    termstartdate timestamptz NOT NULL,
    termenddate timestamptz NOT NULL,
    locationname varchar(200) NOT NULL,
    locationaddress varchar(200) NOT NULL,
    locationpostalcode varchar(200) NULL,
    locationcity varchar(50) NOT NULL,
    attendeeslimit integer NULL,
    guestslimit integer NOT NULL,
    rsvptermstartdate timestamptz NULL,
    rsvptermenddate timestamptz NULL,
    eventfeevalue DECIMAL(5, 0) NULL,
    eventfeecurrency VARCHAR(3) NULL,
    changedate timestamptz NULL,
    changememberid uuid NULL,
    canceldate timestamptz NULL,
    cancelmemberid uuid NULL,
    iscanceled boolean NOT NULL,
    CONSTRAINT pk_meetings_meetings_id PRIMARY KEY (id)
);

CREATE TABLE meetings.membersubscriptions
(
    id uuid NOT NULL,
    expirationdate timestamptz NOT NULL,
    CONSTRAINT pk_meetings_membersubscriptions_id PRIMARY KEY (id)
);

CREATE TABLE meetings.members
(
    id uuid NOT NULL,
    login varchar(100) NOT NULL,
    email varchar (255) NOT NULL,
    firstname varchar(50) NOT NULL,
    lastname varchar(50) NOT NULL,
    name varchar (255) NOT NULL,
    CONSTRAINT pk_meetings_members_id PRIMARY KEY (id)
);

CREATE TABLE meetings.outboxmessages
(
    id uuid NOT NULL,
    occurredon timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    CONSTRAINT pk_meetings_outboxmessages_id PRIMARY KEY (id)
);

CREATE TABLE meetings.meetingcommentingconfigurations
(
    id                    uuid NOT NULL,
    meetingid             uuid NOT NULL,
    iscommentingenabled   boolean              NOT NULL,
    CONSTRAINT pk_meetings_meetingcommentingconfigurations_id PRIMARY KEY (id),
    CONSTRAINT fk_meetings_meetingcommentingconfigurations_meetings FOREIGN KEY (meetingid) REFERENCES meetings.meetings (id)
);

CREATE TABLE meetings.meetingmembercommentlikes
(
    id uuid NOT NULL,
    memberid  uuid NOT NULL,
    meetingcommentid uuid NOT NULL,
    CONSTRAINT pk_meetings_meetingmembercommentlikes_id PRIMARY KEY (id),
    CONSTRAINT fk_meetings_meetingmembercommentlikes_members FOREIGN KEY (memberid) REFERENCES meetings.members (id),
    CONSTRAINT fk_meetings_meetingmembercommentlikes_meetingcomments FOREIGN KEY (meetingcommentid) REFERENCES meetings.meetingcomments (id)
);

CREATE TABLE payments.inboxmessages
(
    id uuid NOT NULL,
    occurredon timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    CONSTRAINT pk_payments_inboxmessages_id PRIMARY KEY (id)
);

CREATE TABLE payments.internalcommands
(
    id uuid NOT NULL,
    enqueuedate timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    error text NULL,
    CONSTRAINT pk_payments_internalcommands_id PRIMARY KEY (id)
);

CREATE TABLE payments.meetingfees
(
    meetingfeeid uuid NOT NULL,
    payerid uuid NOT NULL,
    meetingid uuid NOT NULL,
    feevalue DECIMAL(18, 2) NOT NULL,
    feecurrency VARCHAR(50) NOT NULL,
    status VARCHAR(50) NOT NULL,
    CONSTRAINT pk_payments_meetingfees_meetingfeeid PRIMARY KEY (meetingfeeid)
);

CREATE TABLE payments.outboxmessages
(
    id uuid NOT NULL,
    occurredon timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    CONSTRAINT pk_payments_outboxmessages_id PRIMARY KEY (id)
);

CREATE TABLE payments.payers
(
    id uuid NOT NULL,
    login varchar(100) NOT NULL,
    email varchar (255) NOT NULL,
    firstname varchar(50) NOT NULL,
    lastname varchar(50) NOT NULL,
    name varchar (255) NOT NULL,
    CONSTRAINT pk_payments_payers_id PRIMARY KEY (id)
);

CREATE TABLE payments.pricelistitems
(
    id uuid NOT NULL,
    subscriptionperiodcode VARCHAR(50) NOT NULL,
    categorycode VARCHAR(50) NOT NULL,
    countrycode VARCHAR(50) NOT NULL,
    moneyvalue DECIMAL(18, 2) NOT NULL,
    moneycurrency VARCHAR(50) NOT NULL,
    isactive boolean NOT NULL
);

CREATE TABLE payments.subscriptioncheckpoints
(
    code VARCHAR(50) NOT NULL,
    position BIGINT NOT NULL
);

CREATE TABLE payments.subscriptiondetails
(
    id uuid NOT NULL,
    payerid uuid NOT NULL,
    period VARCHAR(50) NOT NULL,
    status VARCHAR(50) NOT NULL,
    countrycode VARCHAR(50) NOT NULL,
    expirationdate timestamptz NOT NULL,
    CONSTRAINT pk_payments_subscriptiondetails_id PRIMARY KEY (id)
);

CREATE TABLE payments.subscriptionpayments
(
    paymentid uuid NOT NULL,
    payerid uuid NOT NULL,
    type VARCHAR(50) NOT NULL,
    status VARCHAR(50) NOT NULL,
    period VARCHAR(50) NOT NULL,
    date timestamptz NOT NULL,
    subscriptionid uuid NULL,
    moneyvalue DECIMAL(18, 2) NOT NULL,
    moneycurrency VARCHAR(50) NOT NULL
);

CREATE TABLE registrations.inboxmessages
(
    id uuid NOT NULL,
    occurredon timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    CONSTRAINT pk_registrations_inboxmessages_id PRIMARY KEY (id)
);

CREATE TABLE registrations.internalcommands
(
    id uuid NOT NULL,
    enqueuedate timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    error text NULL,
    CONSTRAINT pk_registrations_internalcommands_id PRIMARY KEY (id)
);

CREATE TABLE registrations.outboxmessages
(
    id uuid NOT NULL,
    occurredon timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    CONSTRAINT pk_registrations_outboxmessages_id PRIMARY KEY (id)
);

CREATE TABLE registrations.userregistrations
(
    id uuid NOT NULL,
    login varchar(100) NOT NULL,
    email varchar (255) NOT NULL,
    password varchar(255) NOT NULL,
    firstname varchar(50) NOT NULL,
    lastname varchar(50) NOT NULL,
    name varchar (255) NOT NULL,
    statuscode VARCHAR(50) NOT NULL,
    registerdate timestamptz NOT NULL,
    confirmeddate timestamptz NULL,
    CONSTRAINT pk_registrations_userregistrations_id PRIMARY KEY (id)
);

CREATE TABLE users.inboxmessages
(
    id uuid NOT NULL,
    occurredon timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    CONSTRAINT pk_users_inboxmessages_id PRIMARY KEY (id)
);

CREATE TABLE users.internalcommands
(
    id uuid NOT NULL,
    enqueuedate timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    error text NULL,
    CONSTRAINT pk_users_internalcommands_id PRIMARY KEY (id)
);

CREATE TABLE users.outboxmessages
(
    id uuid NOT NULL,
    occurredon timestamptz NOT NULL,
    type VARCHAR(255) NOT NULL,
    data text NOT NULL,
    processeddate timestamptz NULL,
    CONSTRAINT pk_users_outboxmessages_id PRIMARY KEY (id)
);

CREATE TABLE users.permissions
(
    code VARCHAR(50) NOT NULL,
    name VARCHAR(100) NOT NULL,
    description varchar(255) NULL,
    CONSTRAINT pk_users_permissions_code PRIMARY KEY (code)
);

CREATE TABLE users.rolestopermissions
(
    rolecode VARCHAR(50) NOT NULL,
    permissioncode VARCHAR(50) NOT NULL,
    CONSTRAINT pk_rolestopermissions_rolecode_permissioncode PRIMARY KEY (RoleCode, PermissionCode)
);

CREATE TABLE users.userroles
(
    userid uuid NOT NULL,
    rolecode varchar(50)
);

CREATE TABLE users.users (
    id uuid PRIMARY KEY,
    login varchar(100) NOT NULL,
    email varchar(255) NOT NULL,
    password varchar(255) NOT NULL,
    isactive boolean NOT NULL,
    firstname varchar(50) NOT NULL,
    lastname varchar(50) NOT NULL,
    name varchar(255) NOT NULL,
    normalizedlogin text GENERATED ALWAYS AS (upper(login)) STORED UNIQUE,
    securitystamp varchar(64) NOT NULL DEFAULT gen_random_uuid()::text,
    lockoutend timestamptz,
    accessfailedcount integer NOT NULL DEFAULT 0,
    identityversion bigint NOT NULL DEFAULT 0
);

CREATE TABLE payments.messages (
    position bigint GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
    streamid text NOT NULL,
    streamversion integer NOT NULL CHECK (streamversion >= 0),
    id uuid NOT NULL UNIQUE,
    type text NOT NULL,
    data jsonb NOT NULL,
    UNIQUE (streamid, streamversion)
);
