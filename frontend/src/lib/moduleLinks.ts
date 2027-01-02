// Human readable browser links for workspace modules.
const moduleSlugs: Record<string, string> = {
  dashboard: 'dashboard',
  platform: 'platform',
  organization: 'organization',
  identity: 'identity-and-access',
  audit: 'audit',
  governance: 'governance-and-administration',
  workforce: 'workforce',
  workflow: 'workflow',
  finance: 'finance',
  procurement: 'procurement',
  inventory: 'inventory',
  assets: 'property-and-assets',
  parishregistry: 'parish-registry',
  education: 'education-and-formation',
  operations: 'church-operations',
};
export function moduleLink(code: string) {
  return '#' + (moduleSlugs[code] ?? encodeURIComponent(code));
}
export function moduleFromHash(hash: string): string | null {
  const fragment = hash.replace(/^#/, '');
  if (!fragment) return null;
  if (fragment.startsWith('module=')) return new URLSearchParams(fragment).get('module');
  const match = Object.entries(moduleSlugs).find(([, slug]) => slug === fragment);
  if (match) return match[0];
  try { return decodeURIComponent(fragment); } catch { return null; }
}
