export type AuthResult = {
  userId: string;
  userName: string;
  churchId: string;
  accessToken: string;
  accessTokenExpiresAtUtc: string;
  refreshToken: string;
};

export type CurrentUser = {
  userId: string;
  userName: string;
  churchId: string;
  isChurchWideReader: boolean;
  permissions: string[];
  enabledModules: string[];
};

async function request(path: string, init: RequestInit = {}, accessToken?: string): Promise<Response> {
  const headers = new Headers(init.headers);
  if (init.body && !(init.body instanceof FormData) && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }
  if (accessToken) {
    headers.set('Authorization', `Bearer ${accessToken}`);
  }

  const url = path.startsWith('/api/') ? path : `/api${path}`;
  const response = await fetch(url, { ...init, headers });
  if (!response.ok) {
    if (response.status >= 500) {
      throw new Error('The server could not complete the request. Please try again later.');
    }
    if (response.status === 403) {
      throw new Error('This request is not available with your current access.');
    }
    const body = await response.text();
    let message = `Request failed with status ${response.status}.`;

    if (body) {
      try {
        const problem: unknown = JSON.parse(body);
        if (typeof problem === 'object' && problem !== null) {
          const detail = 'detail' in problem ? problem.detail : undefined;
          const title = 'title' in problem ? problem.title : undefined;
          const errors = 'errors' in problem ? problem.errors : undefined;
          const validationMessages = errors && typeof errors === 'object'
            ? Object.values(errors).flatMap((entry: unknown) =>
              Array.isArray(entry) ? entry.filter((item): item is string => typeof item === 'string') : [],
            )
            : [];
          if (validationMessages.length > 0) {
            message = validationMessages.join(' ');
          } else if (typeof detail === 'string') {
            message = detail;
          } else if (typeof title === 'string') {
            message = title;
          }
        }
      } catch {
        // Non-JSON server responses use the status message.
      }
    }

    throw new Error(message);
  }
  return response;
}

async function requestJson<T>(path: string, init: RequestInit = {}, accessToken?: string): Promise<T> {
  const response = await request(path, init, accessToken);
  return await response.json() as T;
}

export function signIn(userName: string, password: string): Promise<AuthResult> {
  return requestJson<AuthResult>('/auth/login', {
    method: 'POST',
    body: JSON.stringify({ userName, password, churchId: null }),
  });
}

export function getCurrentUser(accessToken: string): Promise<CurrentUser> {
  return requestJson<CurrentUser>('/auth/me', {}, accessToken);
}

export function getOrganizationData<T>(section: string, accessToken: string): Promise<T> {
  return requestJson<T>(`/organization/${section}`, {}, accessToken);
}

export function createOrganizationUnit(
  unit: { organizationTypeId: string; parentId: string | null; code: string; name: string; nameAm: string | null; sortOrder: number; description?: string | null },
  accessToken: string,
): Promise<{ id: string; code: string; name: string }> {
  return requestJson('/organization/units', { method: 'POST', body: JSON.stringify(unit) }, accessToken);
}

export async function updateOrganizationUnit(
  id: string,
  unit: { code: string; name: string; nameAm: string | null; description: string | null; parentId: string | null; sortOrder: number },
  accessToken: string,
): Promise<void> {
  await request(`/organization/units/${id}`, { method: 'PUT', body: JSON.stringify(unit) }, accessToken);
}

export async function setOrganizationActive(
  section: 'units' | 'positions', id: string, isActive: boolean, accessToken: string,
): Promise<void> {
  await request(`/organization/${section}/${id}/status`, {
    method: 'PUT', body: JSON.stringify({ isActive }),
  }, accessToken);
}

export function getPeople(accessToken: string): Promise<{ id: string; fullName: string; isActive: boolean }[]> {
  return requestJson('/identity/people', {}, accessToken);
}

export async function addOrganizationTerm(path: string, body: object, accessToken: string): Promise<void> {
  await request(`/organization/${path}`, { method: 'POST', body: JSON.stringify(body) }, accessToken);
}

export async function endOrganizationTerm(path: string, endDate: string, accessToken: string): Promise<void> {
  await request(`/organization/${path}/end`, { method: 'PUT', body: JSON.stringify({ endDate }) }, accessToken);
}

export function getGovernanceData<T>(path: string, accessToken: string): Promise<T> {
  return requestJson<T>(path, {}, accessToken);
}

export async function createGovernanceItem(
  path: string,
  body: object,
  accessToken: string,
): Promise<void> {
  await request(path, { method: 'POST', body: JSON.stringify(body) }, accessToken);
}

export async function updateGovernanceItem(
  path: string,
  body: object,
  accessToken: string,
): Promise<void> {
  await request(path, { method: 'PUT', body: JSON.stringify(body) }, accessToken);
}

export async function runGovernanceAction(path: string, accessToken: string): Promise<void> {
  await request(path, { method: 'POST' }, accessToken);
}

export async function archiveGovernanceItem(path: string, accessToken: string): Promise<void> {
  await request(path, { method: 'DELETE' }, accessToken);
}

export async function signOut(refreshToken: string): Promise<void> {
  await request('/auth/logout', {
    method: 'POST',
    body: JSON.stringify({ refreshToken }),
  });
}

export type EthiopianDateDto = {
  year: number;
  month: number;
  day: number;
  formattedAm?: string | null;
};

export type DualDateInput = {
  gregorian?: string | null;
  ethiopian?: EthiopianDateDto | null;
};

export type DualDateDto = {
  gregorian: string;
  ethiopian: EthiopianDateDto;
};

export type ImportRowDiagnostic = {
  rowNumber: number;
  column: string;
  code: string;
  message: string;
};

export type ParishImportResult = {
  registerType: string;
  dryRun: boolean;
  totalRows: number;
  validRows: number;
  errorCount: number;
  createdCount: number;
  skippedDuplicateCount: number;
  errors: ImportRowDiagnostic[];
  warnings: ImportRowDiagnostic[];
};

export function getParishData<T>(path: string, accessToken: string): Promise<T> {
  return requestJson<T>(`/parish-registry/${path}`, {}, accessToken);
}

export async function saveParishData(path: string, method: 'POST' | 'PUT', body: object, accessToken: string): Promise<void> {
  await request(`/parish-registry/${path}`, { method, body: JSON.stringify(body) }, accessToken);
}

export type WorkbookSheetSummary = {
  sheetName: string;
  detectedRegisterType: string | null;
  dataRowCount: number;
};

export type WorkbookInspectionDto = {
  fileName: string;
  sheets: WorkbookSheetSummary[];
};

export function inspectParishWorkbook(file: File, accessToken: string): Promise<WorkbookInspectionDto> {
  const form = new FormData();
  form.append('file', file);
  return requestJson<WorkbookInspectionDto>('/parish-registry/imports/inspect-workbook', { method: 'POST', body: form }, accessToken);
}

export function uploadParishWorkbook(
  registerType: string,
  file: File,
  options: { dryRun: boolean; calendar: 'ethiopian' | 'gregorian'; sheetName?: string | null },
  accessToken: string,
): Promise<ParishImportResult> {
  const form = new FormData();
  form.append('file', file);
  const params = new URLSearchParams({
    dryRun: options.dryRun ? 'true' : 'false',
    calendar: options.calendar,
  });
  if (options.sheetName) params.set('sheetName', options.sheetName);
  return requestJson<ParishImportResult>(
    `/parish-registry/imports/${encodeURIComponent(registerType)}/upload?${params.toString()}`,
    { method: 'POST', body: form },
    accessToken,
  );
}

export function saveParishResult<T>(path: string, method: 'POST' | 'PUT', body: object, accessToken: string): Promise<T> {
  return requestJson<T>(`/parish-registry/${path}`, { method, body: JSON.stringify(body) }, accessToken);
}

export function getBusinessData<T>(path: string, accessToken: string): Promise<T> {
  return requestJson<T>(`/${path}`, {}, accessToken);
}

export async function saveBusinessData(path: string, method: 'POST' | 'PUT' | 'DELETE', body: object | null, accessToken: string): Promise<void> {
  await request(`/${path}`, { method, ...(body === null ? {} : { body: JSON.stringify(body) }) }, accessToken);
}

export async function updatePersonProfile(
  id: string,
  profile: { fullName: string; fullNameAm: string | null; phone: string | null; email: string | null },
  accessToken: string,
): Promise<void> {
  await request(`/identity/people/${encodeURIComponent(id)}`, {
    method: 'PATCH', body: JSON.stringify(profile),
  }, accessToken);
}

export function postBusinessResult<T>(path: string, body: object | null, accessToken: string): Promise<T> {
  return requestJson<T>(`/${path}`, { method: 'POST', ...(body === null ? {} : { body: JSON.stringify(body) }) }, accessToken);
}

export function getWorkforceData<T>(path: string, accessToken: string): Promise<T> {
  return requestJson<T>(`/workforce/${path}`, {}, accessToken);
}

export async function saveWorkforceData(
  path: string,
  method: 'POST' | 'PUT' | 'DELETE',
  body: object | null,
  accessToken: string,
): Promise<void> {
  await request(`/workforce/${path}`, { method, ...(body === null ? {} : { body: JSON.stringify(body) }) }, accessToken);
}

export function getFinanceData<T>(path: string, accessToken: string): Promise<T> {
  return requestJson<T>(`/finance/${path}`, {}, accessToken);
}

export async function saveFinanceData(
  path: string,
  method: 'POST' | 'PUT' | 'DELETE',
  body: object | null,
  accessToken: string,
): Promise<void> {
  await request(`/finance/${path}`, { method, ...(body === null ? {} : { body: JSON.stringify(body) }) }, accessToken);
}
