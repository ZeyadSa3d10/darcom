/**
 * Frontend configuration for the dedicated Admin authentication portal path.
 * Configured via VITE_ADMIN_LOGIN_PATH without exposing secrets in client code.
 */
function normalizeRoutePath(value) {
  if (!value || typeof value !== 'string') return '';
  const trimmed = value.trim();
  if (!trimmed) return '';
  const withLeadingSlash = trimmed.startsWith('/') ? trimmed : `/${trimmed}`;
  return withLeadingSlash.length > 1 ? withLeadingSlash.replace(/\/+$/, '') : withLeadingSlash;
}

export const ADMIN_LOGIN_PATH =
  normalizeRoutePath(import.meta.env.VITE_ADMIN_LOGIN_PATH) || '/darcom-ops-gate';

