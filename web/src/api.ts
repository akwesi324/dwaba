import {
  AdminOrderRowDto,
  AdminUserRowDto,
  AuthResultDto,
  CropDto,
  ListingCardDto,
  ListingDetailDto,
  MeDto,
  MetricsDto,
  OrderDto,
  RegionDto,
  Unit,
  VerificationItemDto,
} from './types';

// Hosted, the site and the API share one address. In development the API is a separate server.
let baseUrl = import.meta.env.DEV ? 'http://localhost:5080' : '';
let token: string | null = null;

export function setApiBaseUrl(url: string) {
  baseUrl = url.replace(/\/+$/, '');
}
export function getApiBaseUrl() {
  return baseUrl;
}
export function setAuthToken(t: string | null) {
  token = t;
}

async function req<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(init.headers as Record<string, string> | undefined),
  };
  if (token) headers.Authorization = `Bearer ${token}`;
  const res = await fetch(`${baseUrl}${path}`, { ...init, headers });
  const text = await res.text();
  const data = text ? JSON.parse(text) : null;
  if (!res.ok) throw new Error(data?.error || data?.title || `HTTP ${res.status}`);
  return data as T;
}

export const api = {
  requestOtp: (phone: string, role: string) =>
    req<{ message: string; devCode?: string }>('/api/auth/request-otp', {
      method: 'POST',
      body: JSON.stringify({ phone, role, acceptPrivacyPolicy: true }),
    }),
  verifyOtp: (phone: string, code: string) =>
    req<AuthResultDto>('/api/auth/verify-otp', {
      method: 'POST',
      body: JSON.stringify({ phone, code }),
    }),
  getMe: () => req<MeDto>('/api/auth/me'),
  updateMe: (payload: { fullName?: string; businessName?: string }) =>
    req<MeDto>('/api/me', { method: 'PUT', body: JSON.stringify(payload) }),
  requestVerification: () =>
    req<{ status: string }>('/api/me/request-verification', { method: 'POST' }),

  getCrops: () => req<CropDto[]>('/api/crops'),
  getRegions: () => req<RegionDto[]>('/api/regions'),

  searchListings: (params: { crop?: string; regionId?: string; sort?: string } = {}) => {
    const q = new URLSearchParams();
    if (params.crop) q.set('crop', params.crop);
    if (params.regionId) q.set('regionId', params.regionId);
    if (params.sort) q.set('sort', params.sort);
    const qs = q.toString();
    return req<{ total: number; items: ListingCardDto[] }>(`/api/listings${qs ? `?${qs}` : ''}`);
  },
  getListingDetail: (id: string) => req<ListingDetailDto>(`/api/listings/${id}`),
  getMyListings: () => req<ListingCardDto[]>('/api/me/listings'),
  createListing: (payload: {
    cropId: string;
    unit?: Unit;
    quantityAvailable: number;
    pricePerUnitMinor: number;
    description?: string;
    regionId: string;
    latitude: number;
    longitude: number;
  }) => req<ListingCardDto>('/api/listings', { method: 'POST', body: JSON.stringify(payload) }),
  restockListing: (id: string, quantityToAdd: number) =>
    req<ListingCardDto>(`/api/listings/${id}/restock`, {
      method: 'POST',
      body: JSON.stringify({ quantityToAdd }),
    }),

  createOrder: (payload: {
    listingId: string;
    quantity: number;
    dropoffAddress?: string;
    buyerNote?: string;
  }) => req<OrderDto>('/api/orders', { method: 'POST', body: JSON.stringify(payload) }),
  getMyOrders: () => req<OrderDto[]>('/api/me/orders'),
  acceptOrder: (id: string) => req<OrderDto>(`/api/orders/${id}/accept`, { method: 'POST' }),
  rejectOrder: (id: string, reason?: string) =>
    req<OrderDto>(`/api/orders/${id}/reject`, { method: 'POST', body: JSON.stringify({ reason }) }),
  cancelOrder: (id: string) => req<OrderDto>(`/api/orders/${id}/cancel`, { method: 'POST' }),
  assignDriver: (id: string, driverId: string, feeMinor: number) =>
    req<OrderDto>(`/api/orders/${id}/assign-driver`, {
      method: 'POST',
      body: JSON.stringify({ driverId, feeMinor }),
    }),
  pickupOrder: (id: string) => req<OrderDto>(`/api/orders/${id}/pickup`, { method: 'POST' }),
  deliverOrder: (id: string) => req<OrderDto>(`/api/orders/${id}/deliver`, { method: 'POST' }),
  confirmOrder: (id: string) => req<OrderDto>(`/api/orders/${id}/confirm`, { method: 'POST' }),
  reviewOrder: (id: string, rating: number, comment?: string) =>
    req<{ message: string }>(`/api/orders/${id}/review`, {
      method: 'POST',
      body: JSON.stringify({ rating, comment }),
    }),

  // Admin
  adminMetrics: () => req<MetricsDto>('/api/admin/metrics'),
  adminVerifications: () => req<VerificationItemDto[]>('/api/admin/verifications'),
  adminApproveUser: (id: string) => req(`/api/admin/users/${id}/approve`, { method: 'POST' }),
  adminRejectUser: (id: string, reason: string) =>
    req(`/api/admin/users/${id}/reject`, { method: 'POST', body: JSON.stringify({ reason }) }),
  adminUsers: () => req<AdminUserRowDto[]>('/api/admin/users'),
  adminOrders: () => req<AdminOrderRowDto[]>('/api/admin/orders'),
};
