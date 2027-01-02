import type { DualDateDto, EthiopianDateDto } from '../../api';

export type { DualDateDto, EthiopianDateDto };

export type MembershipStatus = 'Active' | 'Inactive' | 'Transferred' | 'Deceased';
export type SacramentType = 'Baptism' | 'Marriage' | 'Funeral' | 'AdultConvertBaptism' | 'CatechumenEntry';
export type HouseholdRelationship = 'Head' | 'Spouse' | 'Child' | 'Parent' | 'Other';

export type CountItem = { label: string; count: number };

export type PendingTask = {
  key: string;
  title: string;
  description: string;
  count: number;
  targetSection: string;
};

export type RecentRegistration = {
  membershipId: string;
  personId: string;
  memberNumber: string;
  fullName: string;
  fullNameAm: string | null;
  status: MembershipStatus;
  joinedDate: string;
  recordedAtUtc: string;
};

export type RecentStatusChange = {
  membershipId: string;
  personId: string;
  memberNumber: string;
  fullName: string;
  status: MembershipStatus;
  effectiveDate: string;
  reason: string | null;
  recordedAtUtc: string;
};

export type ParishDashboard = {
  totalMembers: number;
  activeMembers: number;
  inactiveMembers: number;
  transferredMembers: number;
  deceasedMembers: number;
  newRegistrationsLast30Days: number;
  maleMembers: number;
  femaleMembers: number;
  unknownGenderMembers: number;
  ageGroups: CountItem[];
  totalHouseholds: number;
  activeHouseholds: number;
  membersWithoutHousehold: number;
  sacramentEntries: number;
  sacramentsByType: CountItem[];
  statusDistribution: CountItem[];
  recentRegistrations: RecentRegistration[];
  recentStatusChanges: RecentStatusChange[];
  pendingTasks: PendingTask[];
};

export type MemberDirectoryItem = {
  membershipId: string;
  personId: string;
  memberNumber: string;
  fullName: string;
  fullNameAm: string | null;
  gender: string | null;
  dateOfBirth: string | null;
  phone: string | null;
  email: string | null;
  status: MembershipStatus;
  joinedDate: string;
  joinedDateDual: DualDateDto;
  endedDate: string | null;
  endedDateDual: DualDateDto | null;
  householdId: string | null;
  householdNumber: string | null;
  householdName: string | null;
  ageYears: number | null;
  ageGroup: string;
  hasOpenUnitTerm: boolean;
  notes: string | null;
};

export type MemberDirectoryPage = {
  total: number;
  page: number;
  pageSize: number;
  items: MemberDirectoryItem[];
};

export type PersonDetail = {
  id: string;
  code: string;
  fullName: string;
  fullNameAm: string | null;
  gender: string | null;
  dateOfBirth: string | null;
  phone: string | null;
  email: string | null;
  nationalId: string | null;
  isActive: boolean;
  ageYears: number | null;
  ageGroup: string;
};

export type MemberProfile = {
  id: string;
  personId: string;
  christianName: string | null;
  maritalStatus: string;
  confessorPersonId: string | null;
  confessorName: string | null;
  educationLevel: string | null;
  fieldOfStudy: string | null;
  occupation: string | null;
  city: string | null;
  subCity: string | null;
  kebele: string | null;
  secondaryPhone: string | null;
  legacyFamilySize: number | null;
  modifiedAtUtc: string | null;
};

export type HouseholdDetail = {
  id: string;
  householdNumber: string;
  name: string;
  headOfHouseholdPersonId: string | null;
  headName: string | null;
  address: string | null;
  city: string | null;
  subCity: string | null;
  kebele: string | null;
  phone: string | null;
  isActive: boolean;
};

export type HouseholdSummary = {
  id: string;
  householdNumber: string;
  name: string;
  headOfHouseholdPersonId: string | null;
  address: string | null;
  city: string | null;
  subCity: string | null;
  kebele: string | null;
  phone: string | null;
  isActive: boolean;
  memberCount: number;
  headName: string | null;
};

export type HouseholdMemberSummary = {
  id: string;
  personId: string;
  fullName: string;
  fullNameAm: string | null;
  phone: string | null;
  relationship: HouseholdRelationship;
  isHead: boolean;
  memberNumber: string | null;
  membershipStatus: MembershipStatus | null;
};

export type HouseholdDetailResponse = {
  household: HouseholdDetail;
  members: HouseholdMemberSummary[];
};

export type ConfessorSummary = {
  personId: string | null;
  name: string | null;
  phone: string | null;
};

export type MemberStatusHistory = {
  id: string;
  status: MembershipStatus;
  effectiveDate: string;
  effectiveDateDual: DualDateDto;
  reason: string | null;
  recordedAtUtc: string;
};

export type MemberUnitAssignment = {
  id: string;
  organizationUnitId: string;
  unitCode: string;
  unitName: string;
  unitNameAm: string | null;
  startDate: string;
  endDate: string | null;
  isActive: boolean;
};

export type MemberRecord = {
  membershipId: string;
  memberNumber: string;
  status: MembershipStatus;
  joinedDate: string;
  endedDate: string | null;
};

export type MemberActivity = {
  id: string;
  action: string;
  entityName: string;
  actorUserName: string | null;
  summary: string | null;
  occurredAtUtc: string;
};

export type ConfessorHistoryItem = {
  id: string;
  action: string;
  fromConfessorName: string | null;
  fromConfessorPersonId: string | null;
  toConfessorName: string | null;
  toConfessorPersonId: string | null;
  actorUserName: string | null;
  occurredAtUtc: string;
};

export type BaptismDetail = {
  id?: string;
  birthDate: string | null;
  motherPersonId: string | null;
  motherName: string | null;
  birthCertificateNumber: string | null;
};

export type ConvertBaptismDetail = {
  id?: string;
  ageAtBaptism: number | null;
  previousDenomination: string | null;
  city: string | null;
  subCity: string | null;
  kebele: string | null;
};

export type MarriageDetail = {
  id?: string;
  groomChristianName: string | null;
  brideChristianName: string | null;
  marriageCertificateNumber: string | null;
};

export type DeathBurialDetail = {
  id?: string;
  ageAtDeath: number | null;
  deathDate: string | null;
  burialDate: string | null;
  causeOfDeath: string | null;
  nextOfKinName: string | null;
  nextOfKinRelationship: string | null;
  nextOfKinPhone: string | null;
};

export type SacramentEntry = {
  id: string;
  entryNumber: string;
  type: SacramentType | string;
  personId: string;
  relatedPersonId: string | null;
  householdId: string | null;
  eventDate: string;
  eventDateDual: DualDateDto;
  location: string | null;
  officiant: string | null;
  christianName: string | null;
  confessorPersonId: string | null;
  confessorName: string | null;
  contactPhone: string | null;
  legacySerialNumber: string | null;
  correctsEntryId: string | null;
  correctionReason: string | null;
  notes: string | null;
  createdAtUtc: string;
  baptismDetail: BaptismDetail | null;
  convertBaptismDetail: ConvertBaptismDetail | null;
  marriageDetail: MarriageDetail | null;
  deathBurialDetail: DeathBurialDetail | null;
  personName?: string | null;
  relatedPersonName?: string | null;
};

export type SacramentDetail = {
  entry: SacramentEntry;
  originalEntry: SacramentEntry | null;
  corrections: SacramentEntry[];
};

export type MemberOverview = {
  member: MemberDirectoryItem;
  person: PersonDetail | null;
  profile: MemberProfile | null;
  household: HouseholdDetail | null;
  householdMembers: HouseholdMemberSummary[];
  confessor: ConfessorSummary | null;
  sacraments: SacramentEntry[];
  membershipHistory: MemberStatusHistory[];
  unitAssignments: MemberUnitAssignment[];
  otherMemberships: MemberRecord[];
  activity: MemberActivity[];
  confessorHistory: ConfessorHistoryItem[];
};

export type ConfessorDirectory = {
  confessors: { personId: string | null; name: string; phone: string | null; assignedMemberCount: number }[];
  assignments: {
    membershipId: string;
    memberPersonId: string;
    memberName: string;
    memberNumber: string;
    status: MembershipStatus;
    confessorPersonId: string | null;
    confessorName: string | null;
    assignedAtUtc: string | null;
  }[];
  unassignedMembers: {
    membershipId: string;
    personId: string;
    memberNumber: string;
    memberName: string;
    joinedDate: string;
  }[];
};

export type OrganizationUnitRow = {
  id: string;
  code: string;
  name: string;
  nameAm?: string | null;
  isActive?: boolean;
};

export type PersonListRow = {
  id: string;
  code?: string;
  fullName: string;
  fullNameAm?: string | null;
  phone?: string | null;
  email?: string | null;
  isActive?: boolean;
};

export type ReportMetric = { label: string; value: string };

export type ParishReport = {
  report: string;
  title: string;
  description: string;
  periodLabel: string;
  columns: string[];
  rows: string[][];
  metrics: ReportMetric[];
  generatedAtUtc: string;
};

export type SectionId = 'dashboard' | 'members' | 'memberships' | 'households' | 'sacraments' | 'confessors' | 'reports' | 'imports';
