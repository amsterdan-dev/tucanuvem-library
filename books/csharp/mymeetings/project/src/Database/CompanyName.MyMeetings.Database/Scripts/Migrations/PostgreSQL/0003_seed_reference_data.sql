-- Roles to Permissions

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
    ('GetPriceListItem','GetPriceListItem');

-- Meetings
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetMeetingGroupProposals');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'ProposeMeetingGroup');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'CreateNewMeeting');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'EditMeeting');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'AddMeetingAttendee');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'RemoveMeetingAttendee');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'AddNotAttendee');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'ChangeNotAttendeeDecision');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'SignUpMemberToWaitlist');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'SignOffMemberFromWaitlist');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'SetMeetingHostRole');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'SetMeetingAttendeeRole');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'CancelMeeting');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetAllMeetingGroups');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'EditMeetingGroupGeneralAttributes');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'JoinToGroup');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'LeaveMeetingGroup');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'AddMeetingComment');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'EditMeetingComment');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'RemoveMeetingComment');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'AddMeetingCommentReply');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'LikeMeetingComment');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'UnlikeMeetingComment');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetAuthenticatedMemberMeetingGroups');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetMeetingGroupDetails');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetMeetingDetails');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetMeetingAttendees');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'MyMeetingsGroupsView');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'SubscriptionView');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'AllMeetingGroupsView');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'MyMeetingsView');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetAuthenticatedMemberMeetings');

-- Administration
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'AcceptMeetingGroupProposal');
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'AdministrationsView');

-- Payments
INSERT INTO users.RolesToPermissions VALUES ('Member', 'RegisterPayment');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'BuySubscription');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'RenewSubscription');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetAuthenticatedPayerSubscription');
INSERT INTO users.RolesToPermissions VALUES ('Member', 'GetPriceListItem');
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'CreatePriceListItem');
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'ActivatePriceListItem');
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'DeactivatePriceListItem');
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'ChangePriceListItemAttributes');
INSERT INTO users.RolesToPermissions VALUES ('Administrator', 'GetPriceListItem');

INSERT INTO meetings.countries VALUES ('AD', 'Andorra');
INSERT INTO meetings.countries VALUES ('AE', 'United Arab Emirates');
INSERT INTO meetings.countries VALUES ('AF', 'Afghanistan');
INSERT INTO meetings.countries VALUES ('AG', 'Antigua and Barbuda');
INSERT INTO meetings.countries VALUES ('AI', 'Anguilla');
INSERT INTO meetings.countries VALUES ('AL', 'Albania');
INSERT INTO meetings.countries VALUES ('AM', 'Armenia');
INSERT INTO meetings.countries VALUES ('AN', 'Netherlands Antilles');
INSERT INTO meetings.countries VALUES ('AO', 'Angola');
INSERT INTO meetings.countries VALUES ('AQ', 'Antarctica');
INSERT INTO meetings.countries VALUES ('AR', 'Argentina');
INSERT INTO meetings.countries VALUES ('AS', 'American Samoa');
INSERT INTO meetings.countries VALUES ('AT', 'Austria');
INSERT INTO meetings.countries VALUES ('AU', 'Australia');
INSERT INTO meetings.countries VALUES ('AW', 'Aruba');
INSERT INTO meetings.countries VALUES ('AX', 'Aland Islands');
INSERT INTO meetings.countries VALUES ('AZ', 'Azerbaijan');
INSERT INTO meetings.countries VALUES ('BA', 'Bosnia and Herzegovina');
INSERT INTO meetings.countries VALUES ('BB', 'Barbados');
INSERT INTO meetings.countries VALUES ('BD', 'Bangladesh');
INSERT INTO meetings.countries VALUES ('BE', 'Belgium');
INSERT INTO meetings.countries VALUES ('BF', 'Burkina Faso');
INSERT INTO meetings.countries VALUES ('BG', 'Bulgaria');
INSERT INTO meetings.countries VALUES ('BH', 'Bahrain');
INSERT INTO meetings.countries VALUES ('BI', 'Burundi');
INSERT INTO meetings.countries VALUES ('BJ', 'Benin');
INSERT INTO meetings.countries VALUES ('BM', 'Bermuda');
INSERT INTO meetings.countries VALUES ('BN', 'Brunei Darussalam');
INSERT INTO meetings.countries VALUES ('BO', 'Bolivia');
INSERT INTO meetings.countries VALUES ('BR', 'Brazil');
INSERT INTO meetings.countries VALUES ('BS', 'Bahamas');
INSERT INTO meetings.countries VALUES ('BT', 'Bhutan');
INSERT INTO meetings.countries VALUES ('BV', 'Bouvet Island');
INSERT INTO meetings.countries VALUES ('BW', 'Botswana');
INSERT INTO meetings.countries VALUES ('BY', 'Belarus');
INSERT INTO meetings.countries VALUES ('BZ', 'Belize');
INSERT INTO meetings.countries VALUES ('CA', 'Canada');
INSERT INTO meetings.countries VALUES ('CC', 'Cocos (Keeling) Islands');
INSERT INTO meetings.countries VALUES ('CD', 'Congo, The Democratic Republic of the');
INSERT INTO meetings.countries VALUES ('CF', 'Central African Republic');
INSERT INTO meetings.countries VALUES ('CG', 'Congo');
INSERT INTO meetings.countries VALUES ('CH', 'Switzerland');
INSERT INTO meetings.countries VALUES ('CI', 'Cote DIvoire');
INSERT INTO meetings.countries VALUES ('CK', 'Cook Islands');
INSERT INTO meetings.countries VALUES ('CL', 'Chile');
INSERT INTO meetings.countries VALUES ('CM', 'Cameroon');
INSERT INTO meetings.countries VALUES ('CN', 'China');
INSERT INTO meetings.countries VALUES ('CO', 'Colombia');
INSERT INTO meetings.countries VALUES ('CR', 'Costa Rica');
INSERT INTO meetings.countries VALUES ('CU', 'Cuba');
INSERT INTO meetings.countries VALUES ('CV', 'Cape Verde');
INSERT INTO meetings.countries VALUES ('CX', 'Christmas Island');
INSERT INTO meetings.countries VALUES ('CY', 'Cyprus');
INSERT INTO meetings.countries VALUES ('CZ', 'Czech Republic');
INSERT INTO meetings.countries VALUES ('DE', 'Germany');
INSERT INTO meetings.countries VALUES ('DJ', 'Djibouti');
INSERT INTO meetings.countries VALUES ('DK', 'Denmark');
INSERT INTO meetings.countries VALUES ('DM', 'Dominica');
INSERT INTO meetings.countries VALUES ('DO', 'Dominican Republic');
INSERT INTO meetings.countries VALUES ('DZ', 'Algeria');
INSERT INTO meetings.countries VALUES ('EC', 'Ecuador');
INSERT INTO meetings.countries VALUES ('EE', 'Estonia');
INSERT INTO meetings.countries VALUES ('EG', 'Egypt');
INSERT INTO meetings.countries VALUES ('EH', 'Western Sahara');
INSERT INTO meetings.countries VALUES ('ER', 'Eritrea');
INSERT INTO meetings.countries VALUES ('ES', 'Spain');
INSERT INTO meetings.countries VALUES ('ET', 'Ethiopia');
INSERT INTO meetings.countries VALUES ('FI', 'Finland');
INSERT INTO meetings.countries VALUES ('FJ', 'Fiji');
INSERT INTO meetings.countries VALUES ('FK', 'Falkland Islands (Malvinas)');
INSERT INTO meetings.countries VALUES ('FM', 'Micronesia, Federated States of');
INSERT INTO meetings.countries VALUES ('FO', 'Faroe Islands');
INSERT INTO meetings.countries VALUES ('FR', 'France');
INSERT INTO meetings.countries VALUES ('GA', 'Gabon');
INSERT INTO meetings.countries VALUES ('GB', 'United Kingdom');
INSERT INTO meetings.countries VALUES ('GD', 'Grenada');
INSERT INTO meetings.countries VALUES ('GE', 'Georgia');
INSERT INTO meetings.countries VALUES ('GF', 'French Guiana');
INSERT INTO meetings.countries VALUES ('GG', 'Guernsey');
INSERT INTO meetings.countries VALUES ('GH', 'Ghana');
INSERT INTO meetings.countries VALUES ('GI', 'Gibraltar');
INSERT INTO meetings.countries VALUES ('GL', 'Greenland');
INSERT INTO meetings.countries VALUES ('GM', 'Gambia');
INSERT INTO meetings.countries VALUES ('GN', 'Guinea');
INSERT INTO meetings.countries VALUES ('GP', 'Guadeloupe');
INSERT INTO meetings.countries VALUES ('GQ', 'Equatorial Guinea');
INSERT INTO meetings.countries VALUES ('GR', 'Greece');
INSERT INTO meetings.countries VALUES ('GS', 'South Georgia and the South Sandwich Islands');
INSERT INTO meetings.countries VALUES ('GT', 'Guatemala');
INSERT INTO meetings.countries VALUES ('GU', 'Guam');
INSERT INTO meetings.countries VALUES ('GW', 'Guinea-Bissau');
INSERT INTO meetings.countries VALUES ('GY', 'Guyana');
INSERT INTO meetings.countries VALUES ('HK', 'Hong Kong');
INSERT INTO meetings.countries VALUES ('HM', 'Heard Island and Mcdonald Islands');
INSERT INTO meetings.countries VALUES ('HN', 'Honduras');
INSERT INTO meetings.countries VALUES ('HR', 'Croatia');
INSERT INTO meetings.countries VALUES ('HT', 'Haiti');
INSERT INTO meetings.countries VALUES ('HU', 'Hungary');
INSERT INTO meetings.countries VALUES ('ID', 'Indonesia');
INSERT INTO meetings.countries VALUES ('IE', 'Ireland');
INSERT INTO meetings.countries VALUES ('IL', 'Israel');
INSERT INTO meetings.countries VALUES ('IM', 'Isle of Man');
INSERT INTO meetings.countries VALUES ('IN', 'India');
INSERT INTO meetings.countries VALUES ('IO', 'British Indian Ocean Territory');
INSERT INTO meetings.countries VALUES ('IQ', 'Iraq');
INSERT INTO meetings.countries VALUES ('IR', 'Iran, Islamic Republic Of');
INSERT INTO meetings.countries VALUES ('IS', 'Iceland');
INSERT INTO meetings.countries VALUES ('IT', 'Italy');
INSERT INTO meetings.countries VALUES ('JE', 'Jersey');
INSERT INTO meetings.countries VALUES ('JM', 'Jamaica');
INSERT INTO meetings.countries VALUES ('JO', 'Jordan');
INSERT INTO meetings.countries VALUES ('JP', 'Japan');
INSERT INTO meetings.countries VALUES ('KE', 'Kenya');
INSERT INTO meetings.countries VALUES ('KG', 'Kyrgyzstan');
INSERT INTO meetings.countries VALUES ('KH', 'Cambodia');
INSERT INTO meetings.countries VALUES ('KI', 'Kiribati');
INSERT INTO meetings.countries VALUES ('KM', 'Comoros');
INSERT INTO meetings.countries VALUES ('KN', 'Saint Kitts and Nevis');
INSERT INTO meetings.countries VALUES ('KP', 'Korea, Democratic PeopleS Republic of');
INSERT INTO meetings.countries VALUES ('KR', 'Korea, Republic of');
INSERT INTO meetings.countries VALUES ('KW', 'Kuwait');
INSERT INTO meetings.countries VALUES ('KY', 'Cayman Islands');
INSERT INTO meetings.countries VALUES ('KZ', 'Kazakhstan');
INSERT INTO meetings.countries VALUES ('LA', 'Lao PeopleS Democratic Republic');
INSERT INTO meetings.countries VALUES ('LB', 'Lebanon');
INSERT INTO meetings.countries VALUES ('LC', 'Saint Lucia');
INSERT INTO meetings.countries VALUES ('LI', 'Liechtenstein');
INSERT INTO meetings.countries VALUES ('LK', 'Sri Lanka');
INSERT INTO meetings.countries VALUES ('LR', 'Liberia');
INSERT INTO meetings.countries VALUES ('LS', 'Lesotho');
INSERT INTO meetings.countries VALUES ('LT', 'Lithuania');
INSERT INTO meetings.countries VALUES ('LU', 'Luxembourg');
INSERT INTO meetings.countries VALUES ('LV', 'Latvia');
INSERT INTO meetings.countries VALUES ('LY', 'Libyan Arab Jamahiriya');
INSERT INTO meetings.countries VALUES ('MA', 'Morocco');
INSERT INTO meetings.countries VALUES ('MC', 'Monaco');
INSERT INTO meetings.countries VALUES ('MD', 'Moldova, Republic of');
INSERT INTO meetings.countries VALUES ('ME', 'Montenegro');
INSERT INTO meetings.countries VALUES ('MG', 'Madagascar');
INSERT INTO meetings.countries VALUES ('MH', 'Marshall Islands');
INSERT INTO meetings.countries VALUES ('MK', 'Macedonia, The Former Yugoslav Republic of');
INSERT INTO meetings.countries VALUES ('ML', 'Mali');
INSERT INTO meetings.countries VALUES ('MM', 'Myanmar');
INSERT INTO meetings.countries VALUES ('MN', 'Mongolia');
INSERT INTO meetings.countries VALUES ('MO', 'Macao');
INSERT INTO meetings.countries VALUES ('MP', 'Northern Mariana Islands');
INSERT INTO meetings.countries VALUES ('MQ', 'Martinique');
INSERT INTO meetings.countries VALUES ('MR', 'Mauritania');
INSERT INTO meetings.countries VALUES ('MS', 'Montserrat');
INSERT INTO meetings.countries VALUES ('MT', 'Malta');
INSERT INTO meetings.countries VALUES ('MU', 'Mauritius');
INSERT INTO meetings.countries VALUES ('MV', 'Maldives');
INSERT INTO meetings.countries VALUES ('MW', 'Malawi');
INSERT INTO meetings.countries VALUES ('MX', 'Mexico');
INSERT INTO meetings.countries VALUES ('MY', 'Malaysia');
INSERT INTO meetings.countries VALUES ('MZ', 'Mozambique');
INSERT INTO meetings.countries VALUES ('NA', 'Namibia');
INSERT INTO meetings.countries VALUES ('NC', 'New Caledonia');
INSERT INTO meetings.countries VALUES ('NE', 'Niger');
INSERT INTO meetings.countries VALUES ('NF', 'Norfolk Island');
INSERT INTO meetings.countries VALUES ('NG', 'Nigeria');
INSERT INTO meetings.countries VALUES ('NI', 'Nicaragua');
INSERT INTO meetings.countries VALUES ('NL', 'Netherlands');
INSERT INTO meetings.countries VALUES ('NO', 'Norway');
INSERT INTO meetings.countries VALUES ('NP', 'Nepal');
INSERT INTO meetings.countries VALUES ('NR', 'Nauru');
INSERT INTO meetings.countries VALUES ('NU', 'Niue');
INSERT INTO meetings.countries VALUES ('NZ', 'New Zealand');
INSERT INTO meetings.countries VALUES ('OM', 'Oman');
INSERT INTO meetings.countries VALUES ('PA', 'Panama');
INSERT INTO meetings.countries VALUES ('PE', 'Peru');
INSERT INTO meetings.countries VALUES ('PF', 'French Polynesia');
INSERT INTO meetings.countries VALUES ('PG', 'Papua New Guinea');
INSERT INTO meetings.countries VALUES ('PH', 'Philippines');
INSERT INTO meetings.countries VALUES ('PK', 'Pakistan');
INSERT INTO meetings.countries VALUES ('PL', 'Poland');
INSERT INTO meetings.countries VALUES ('PM', 'Saint Pierre and Miquelon');
INSERT INTO meetings.countries VALUES ('PN', 'Pitcairn');
INSERT INTO meetings.countries VALUES ('PR', 'Puerto Rico');
INSERT INTO meetings.countries VALUES ('PS', 'Palestinian Territory, Occupied');
INSERT INTO meetings.countries VALUES ('PT', 'Portugal');
INSERT INTO meetings.countries VALUES ('PW', 'Palau');
INSERT INTO meetings.countries VALUES ('PY', 'Paraguay');
INSERT INTO meetings.countries VALUES ('QA', 'Qatar');
INSERT INTO meetings.countries VALUES ('RE', 'Reunion');
INSERT INTO meetings.countries VALUES ('RO', 'Romania');
INSERT INTO meetings.countries VALUES ('RS', 'Serbia');
INSERT INTO meetings.countries VALUES ('RU', 'Russian Federation');
INSERT INTO meetings.countries VALUES ('RW', 'RWANDA');
INSERT INTO meetings.countries VALUES ('SA', 'Saudi Arabia');
INSERT INTO meetings.countries VALUES ('SB', 'Solomon Islands');
INSERT INTO meetings.countries VALUES ('SC', 'Seychelles');
INSERT INTO meetings.countries VALUES ('SD', 'Sudan');
INSERT INTO meetings.countries VALUES ('SE', 'Sweden');
INSERT INTO meetings.countries VALUES ('SG', 'Singapore');
INSERT INTO meetings.countries VALUES ('SH', 'Saint Helena');
INSERT INTO meetings.countries VALUES ('SI', 'Slovenia');
INSERT INTO meetings.countries VALUES ('SJ', 'Svalbard and Jan Mayen');
INSERT INTO meetings.countries VALUES ('SK', 'Slovakia');
INSERT INTO meetings.countries VALUES ('SL', 'Sierra Leone');
INSERT INTO meetings.countries VALUES ('SM', 'San Marino');
INSERT INTO meetings.countries VALUES ('SN', 'Senegal');
INSERT INTO meetings.countries VALUES ('SO', 'Somalia');
INSERT INTO meetings.countries VALUES ('SR', 'Suriname');
INSERT INTO meetings.countries VALUES ('ST', 'Sao Tome and Principe');
INSERT INTO meetings.countries VALUES ('SV', 'El Salvador');
INSERT INTO meetings.countries VALUES ('SY', 'Syrian Arab Republic');
INSERT INTO meetings.countries VALUES ('SZ', 'Swaziland');
INSERT INTO meetings.countries VALUES ('TC', 'Turks and Caicos Islands');
INSERT INTO meetings.countries VALUES ('TD', 'Chad');
INSERT INTO meetings.countries VALUES ('TF', 'French Southern Territories');
INSERT INTO meetings.countries VALUES ('TG', 'Togo');
INSERT INTO meetings.countries VALUES ('TH', 'Thailand');
INSERT INTO meetings.countries VALUES ('TJ', 'Tajikistan');
INSERT INTO meetings.countries VALUES ('TK', 'Tokelau');
INSERT INTO meetings.countries VALUES ('TL', 'Timor-Leste');
INSERT INTO meetings.countries VALUES ('TM', 'Turkmenistan');
INSERT INTO meetings.countries VALUES ('TN', 'Tunisia');
INSERT INTO meetings.countries VALUES ('TO', 'Tonga');
INSERT INTO meetings.countries VALUES ('TR', 'Turkey');
INSERT INTO meetings.countries VALUES ('TT', 'Trinidad and Tobago');
INSERT INTO meetings.countries VALUES ('TV', 'Tuvalu');
INSERT INTO meetings.countries VALUES ('TW', 'Taiwan, Province of China');
INSERT INTO meetings.countries VALUES ('TZ', 'Tanzania, United Republic of');
INSERT INTO meetings.countries VALUES ('UA', 'Ukraine');
INSERT INTO meetings.countries VALUES ('UG', 'Uganda');
INSERT INTO meetings.countries VALUES ('UM', 'United States Minor Outlying Islands');
INSERT INTO meetings.countries VALUES ('US', 'United States');
INSERT INTO meetings.countries VALUES ('UY', 'Uruguay');
INSERT INTO meetings.countries VALUES ('UZ', 'Uzbekistan');
INSERT INTO meetings.countries VALUES ('VA', 'Holy See (Vatican City State)');
INSERT INTO meetings.countries VALUES ('VC', 'Saint Vincent and the Grenadines');
INSERT INTO meetings.countries VALUES ('VE', 'Venezuela');
INSERT INTO meetings.countries VALUES ('VG', 'Virgin Islands, British');
INSERT INTO meetings.countries VALUES ('VI', 'Virgin Islands, U.S.');
INSERT INTO meetings.countries VALUES ('VN', 'Viet Nam');
INSERT INTO meetings.countries VALUES ('VU', 'Vanuatu');
INSERT INTO meetings.countries VALUES ('WF', 'Wallis and Futuna');
INSERT INTO meetings.countries VALUES ('WS', 'Samoa');
INSERT INTO meetings.countries VALUES ('YE', 'Yemen');
INSERT INTO meetings.countries VALUES ('YT', 'Mayotte');
INSERT INTO meetings.countries VALUES ('ZA', 'South Africa');
INSERT INTO meetings.countries VALUES ('ZM', 'Zambia');
INSERT INTO meetings.countries VALUES ('ZW', 'Zimbabwe');
