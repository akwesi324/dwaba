import {
  AuthResultDto,
  CropDto,
  ListingCardDto,
  ListingDetailDto,
  MeDto,
  OrderDto,
  RegionDto,
  Unit,
} from '../types/api';

let baseUrl = 'http://localhost:5080';
let authToken: string | null = null;

export function setApiBaseUrl(url: string) {
  baseUrl = url.replace(/\/+$/, '');
}

export function getApiBaseUrl(): string {
  return baseUrl;
}

export function setAuthToken(token: string | null) {
  authToken = token;
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(init.headers as Record<string, string> | undefined),
  };
  if (authToken) {
    headers.Authorization = `Bearer ${authToken}`;
  }

  const res = await fetch(`${baseUrl}${path}`, { ...init, headers });
  const text = await res.text();
  let data: any = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = { raw: text };
    }
  }

  if (!res.ok) {
    const msg = data?.error || data?.title || `Request failed (${res.status})`;
    throw new Error(msg);
  }
  return data as T;
}

export const api = {
  health: () => request<{ status: string; service: string }>('/health'),

  // Auth
  requestOtp: (phone: string, role: string, acceptPrivacyPolicy = true) =>
    request<{ message: string; devCode?: string }>('/api/auth/request-otp', {
      method: 'POST',
      body: JSON.stringify({ phone, role, acceptPrivacyPolicy }),
    }),

  verifyOtp: (phone: string, code: string) =>
    request<AuthResultDto>('/api/auth/verify-otp', {
      method: 'POST',
      body: JSON.stringify({ phone, code }),
    }),

  getMe: () => request<MeDto>('/api/auth/me'),

  updateMe: (payload: {
    fullName?: string;
    businessName?: string;
    regionId?: string;
    latitude?: number;
    longitude?: number;
  }) =>
    request<MeDto>('/api/me', {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),

  requestVerification: () =>
    request<{ status: string }>('/api/me/request-verification', { method: 'POST' }),

  // Catalog
  getCrops: () => request<CropDto[]>('/api/crops'),
  getRegions: () => request<RegionDto[]>('/api/regions'),

  // Listings
  searchListings: (params: {
    crop?: string;
    regionId?: string;
    lat?: number;
    lng?: number;
    perishableOnly?: boolean;
    sort?: 'distance' | 'price' | 'freshness';
  } = {}) => {
    const q = new URLSearchParams();
    if (params.crop) q.set('crop', params.crop);
    if (params.regionId) q.set('regionId', params.regionId);
    if (params.lat !== undefined) q.set('lat', String(params.lat));
    if (params.lng !== undefined) q.set('lng', String(params.lng));
    if (params.perishableOnly) q.set('perishableOnly', 'true');
    if (params.sort) q.set('sort', params.sort);
    const qs = q.toString();
    return request<{ total: number; page: number; pageSize: number; items: ListingCardDto[] }>(
      `/api/listings${qs ? `?${qs}` : ''}`
    );
  },

  getListingDetail: (id: string) => request<ListingDetailDto>(`/api/listings/${id}`),

  getMyListings: () => request<ListingCardDto[]>('/api/me/listings'),

  createListing: (payload: {
    cropId: string;
    unit?: Unit;
    quantityAvailable: number;
    pricePerUnitMinor: number;
    shelfLifeDays?: number;
    description?: string;
    regionId: string;
    latitude: number;
    longitude: number;
  }) =>
    request<ListingCardDto>('/api/listings', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  restockListing: (id: string, quantityToAdd: number) =>
    request<ListingCardDto>(`/api/listings/${id}/restock`, {
      method: 'POST',
      body: JSON.stringify({ quantityToAdd }),
    }),

  // Orders & Escrow
  createOrder: (payload: {
    listingId: string;
    quantity: number;
    dropoffAddress?: string;
    dropoffLatitude?: number;
    dropoffLongitude?: number;
    buyerNote?: string;
  }) =>
    request<OrderDto>('/api/orders', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  getMyOrders: () => request<OrderDto[]>('/api/me/orders'),
  acceptOrder: (id: string) => request<OrderDto>(`/api/orders/${id}/accept`, { method: 'POST' }),
  rejectOrder: (id: string, reason?: string) =>
    request<OrderDto>(`/api/orders/${id}/reject`, {
      method: 'POST',
      body: JSON.stringify({ reason }),
    }),
  cancelOrder: (id: string) => request<OrderDto>(`/api/orders/${id}/cancel`, { method: 'POST' }),
  assignDriver: (id: string, driverId: string, feeMinor: number) =>
    request<OrderDto>(`/api/orders/${id}/assign-driver`, {
      method: 'POST',
      body: JSON.stringify({ driverId, feeMinor }),
    }),
  pickupOrder: (id: string) => request<OrderDto>(`/api/orders/${id}/pickup`, { method: 'POST' }),
  deliverOrder: (id: string) => request<OrderDto>(`/api/orders/${id}/deliver`, { method: 'POST' }),
  confirmOrder: (id: string) => request<OrderDto>(`/api/orders/${id}/confirm`, { method: 'POST' }),
  reviewOrder: (id: string, rating: number, comment?: string) =>
    request<{ message: string }>(`/api/orders/${id}/review`, {
      method: 'POST',
      body: JSON.stringify({ rating, comment }),
    }),
};
