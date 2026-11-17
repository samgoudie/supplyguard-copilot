export const workspacePages = [
  { id: 'overview', label: 'Executive overview', path: '/' },
  { id: 'outlook', label: 'Supply outlook', path: '/outlook' },
  { id: 'cases', label: 'Case review', path: '/cases' },
  { id: 'simulations', label: 'Simulations', path: '/simulations' },
  { id: 'news', label: 'News', path: '/news' },
] as const;

export type WorkspacePage = typeof workspacePages[number]['id'];

export function readWorkspaceLocation(url: URL) {
  const path = url.pathname.replace(/\/+$/, '') || '/';
  let page: WorkspacePage | 'not-found' = workspacePages.find(item => item.path === path)?.id ?? 'not-found';
  if (path === '/') {
    if (url.hash === '#availability-title') page = 'outlook';
    if (url.hash === '#case-review') page = 'cases';
  }
  return { page, medicineId: url.searchParams.get('medicine'), caseId: url.searchParams.get('case') };
}

export function workspacePageHref(page: WorkspacePage, medicineId?: string | null, caseId?: string | null) {
  const target = workspacePages.find(item => item.id === page);
  if (!target) throw new Error('Unknown workspace page.');
  const query = new URLSearchParams();
  if (medicineId) query.set('medicine', medicineId);
  if (caseId) query.set('case', caseId);
  return target.path + (query.size ? `?${query}` : '');
}

export function shouldHandleNavigation(event: Pick<MouseEvent, 'button' | 'defaultPrevented' | 'ctrlKey' | 'metaKey' | 'shiftKey' | 'altKey'>) {
  return event.button === 0 && !event.defaultPrevented && !event.ctrlKey && !event.metaKey && !event.shiftKey && !event.altKey;
}
