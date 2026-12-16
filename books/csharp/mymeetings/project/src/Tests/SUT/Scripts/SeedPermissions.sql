-- Permissions
INSERT INTO users.permissions (code, name) VALUES
	-- Meetings
	('GetMeetingGroupProposals', 'GetMeetingGroupProposals'),
	('ProposeMeetingGroup', 'ProposeMeetingGroup'),
	('CreateNewMeeting','CreateNewMeeting'),
	('EditMeeting','EditMeeting'),
	('AddMeetingAttendee','AddMeetingAttendee'),
	('RemoveMeetingAttendee','RemoveMeetingAttendee'),
	('AddNotAttendee','AddNotAttendee'),
	('ChangeNotAttendeeDecision','ChangeNotAttendeeDecision'),
	('SignUpMemberToWaitlist','SignUpMemberToWaitlist'),
	('SignOffMemberFromWaitlist','SignOffMemberFromWaitlist'),
	('SetMeetingHostRole','SetMeetingHostRole'),
	('SetMeetingAttendeeRole','SetMeetingAttendeeRole'),
	('CancelMeeting','CancelMeeting'),
	('GetAllMeetingGroups','GetAllMeetingGroups'),
	('EditMeetingGroupGeneralAttributes','EditMeetingGroupGeneralAttributes'),
	('JoinToGroup','JoinToGroup'),
	('LeaveMeetingGroup','LeaveMeetingGroup'),
	('AddMeetingComment','AddMeetingComment'),
	('EditMeetingComment','EditMeetingComment'),
	('RemoveMeetingComment','RemoveMeetingComment'),
	('AddMeetingCommentReply','AddMeetingCommentReply'),
	('LikeMeetingComment','LikeMeetingComment'),
	('UnlikeMeetingComment','UnlikeMeetingComment'),
	('EnableMeetingCommenting','EnableMeetingCommenting'),
	('DisableMeetingCommenting','DisableMeetingCommenting'),
	('MyMeetingGroupsView','MyMeetingGroupsView'),
	('AllMeetingGroupsView','AllMeetingGroupsView'),
	('SubscriptionView','SubscriptionView'),
	('MyMeetingsView','MyMeetingsView'),
	('GetAuthenticatedMemberMeetings','GetAuthenticatedMemberMeetings'),

	-- Administration
	('AcceptMeetingGroupProposal','AcceptMeetingGroupProposal'),
	('AdministrationsView','AdministrationsView'),

	-- Payments
	('RegisterPayment','RegisterPayment'),
	('BuySubscription','BuySubscription'),
	('RenewSubscription','RenewSubscription'),
	('CreatePriceListItem','CreatePriceListItem'),
	('ActivatePriceListItem','ActivatePriceListItem'),
	('DeactivatePriceListItem','DeactivatePriceListItem'),
	('ChangePriceListItemAttributes','ChangePriceListItemAttributes'),
	('GetAuthenticatedPayerSubscription','GetAuthenticatedPayerSubscription'),
	('GetPriceListItem','GetPriceListItem')

-- Role To Permissions
---- Meetings
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetMeetingGroupProposals') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'ProposeMeetingGroup') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'CreateNewMeeting') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'EditMeeting') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'AddMeetingAttendee') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'RemoveMeetingAttendee') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'AddNotAttendee') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'ChangeNotAttendeeDecision') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'SignUpMemberToWaitlist') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'SignOffMemberFromWaitlist') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'SetMeetingHostRole') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'SetMeetingAttendeeRole') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'CancelMeeting') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetAllMeetingGroups') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'EditMeetingGroupGeneralAttributes') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'JoinToGroup') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'LeaveMeetingGroup') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'AddMeetingComment') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'EditMeetingComment') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'RemoveMeetingComment') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'AddMeetingCommentReply') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'LikeMeetingComment') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'UnlikeMeetingComment') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetAuthenticatedMemberMeetingGroups') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetMeetingGroupDetails') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetMeetingDetails') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetMeetingAttendees') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'MyMeetingsGroupsView') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'SubscriptionView') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'AllMeetingGroupsView') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'MyMeetingsView') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetAuthenticatedMemberMeetings') ON CONFLICT DO NOTHING;

---- Administration
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'AcceptMeetingGroupProposal') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'AdministrationsView') ON CONFLICT DO NOTHING;

---- Payments
INSERT INTO users.RolesToPermissions VALUES ('Member', 'RegisterPayment') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'BuySubscription') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'RenewSubscription') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetAuthenticatedPayerSubscription') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetPriceListItem') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'CreatePriceListItem') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'ActivatePriceListItem') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'DeactivatePriceListItem') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'ChangePriceListItemAttributes') ON CONFLICT DO NOTHING;
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'GetPriceListItem') ON CONFLICT DO NOTHING;
