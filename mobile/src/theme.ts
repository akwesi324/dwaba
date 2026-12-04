export const colors = {
  bg: '#FAF7F2',
  card: '#FFFFFF',
  border: '#E6DFD3',
  primary: '#1B4332',       // Deep harvest forest green
  primarySoft: '#E8F3EC',
  accent: '#D97706',        // Warm market gold
  accentSoft: '#FEF3C7',
  terracotta: '#B45309',
  danger: '#DC2626',
  dangerSoft: '#FEE2E2',
  text: '#1F2421',
  textMuted: '#6B7280',
  white: '#FFFFFF',
};

export const DEMO_ACCOUNTS = [
  { label: 'Demo Buyer', subtitle: 'Kejetia Wholesale', phone: '+233200000400', role: 'buyer' },
  { label: 'Demo Farmer', subtitle: 'Serwaa Farms', phone: '+233200000301', role: 'farmer' },
  { label: 'Demo Driver', subtitle: 'Ashanti Logistics', phone: '+233200000500', role: 'driver' },
] as const;

export const SEEDED_DRIVER_ID_NOTE = 'Use Demo Driver phone +233200000500 (or copy Driver UserId from Account tab).';
