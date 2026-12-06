export const lightColors = {
  bg: '#FAF7F2',
  card: '#FFFFFF',
  border: '#E6DFD3',
  primary: '#1B4332',
  primarySoft: '#E8F3EC',
  accent: '#10B981',
  accentSoft: '#D1FAE5',
  terracotta: '#059669',
  danger: '#DC2626',
  dangerSoft: '#FEE2E2',
  text: '#1F2421',
  textMuted: '#6B7280',
  white: '#FFFFFF',
};

export const darkColors = {
  bg: '#14171A',          // Evened-out charcoal black
  card: '#1B1F24',        // Evened-out charcoal surface
  border: '#2A3038',
  primary: '#10B981',     // Aurora green
  primarySoft: '#102A22',
  accent: '#00E676',      // Bright aurora green
  accentSoft: '#0D3326',
  terracotta: '#34D399',
  danger: '#EF4444',
  dangerSoft: '#3B1818',
  text: '#FFFFFF',        // Crisp white for writings
  textMuted: '#CBD5E1',
  white: '#FFFFFF',
};

export const colors = darkColors;

export const DEMO_ACCOUNTS = [
  { label: 'Demo Buyer', subtitle: 'Kejetia Wholesale', phone: '+233200000400', role: 'buyer' },
  { label: 'Demo Farmer', subtitle: 'Serwaa Farms', phone: '+233200000301', role: 'farmer' },
  { label: 'Demo Driver', subtitle: 'Ashanti Logistics', phone: '+233200000500', role: 'driver' },
] as const;

export const SEEDED_DRIVER_ID_NOTE = 'Use Demo Driver phone +233200000500 (or copy Driver UserId from Account tab).';
