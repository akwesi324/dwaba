export type UserRole = 'Buyer' | 'Farmer' | 'Driver' | 'Admin';
export type VerificationStatus = 'Unverified' | 'Pending' | 'Approved' | 'Rejected' | 'Suspended';
export type Unit = 'Crate' | 'Kilogram' | 'Bag' | 'Sack' | 'Bunch' | 'Piece';
export type ListingStatus = 'Active' | 'Reserved' | 'SoldOut' | 'Expired' | 'Removed';
export type OrderStatus =
  | 'Placed'
  | 'Accepted'
  | 'Rejected'
  | 'AwaitingPickup'
  | 'InTransit'
  | 'Delivered'
  | 'Completed'
  | 'Cancelled'
  | 'Disputed';
export type PaymentStatus = 'Pending' | 'Held' | 'Released' | 'Refunded';
export type DeliveryStatus = 'Unassigned' | 'Assigned' | 'PickedUp' | 'Delivered' | 'Failed';

export interface AuthResultDto {
  token: string;
  expiresAt: string;
  userId: string;
  role: UserRole;
  phone: string;
  fullName: string | null;
  verificationStatus: VerificationStatus;
  isNewUser: boolean;
}

export interface MeDto {
  userId: string;
  role: UserRole;
  phone: string;
  fullName: string | null;
  businessName: string | null;
  regionId: string | null;
  latitude: number | null;
  longitude: number | null;
  verificationStatus: VerificationStatus;
  averageRating: number;
  ratingCount: number;
}

export interface CropDto {
  id: string;
  name: string;
  slug: string;
  defaultUnit: Unit;
  perishable: boolean;
  defaultShelfLifeDays: number;
  active: boolean;
}

export interface RegionDto {
  id: string;
  name: string;
  district: string | null;
  latitude: number;
  longitude: number;
  active: boolean;
}

export interface ListingCardDto {
  id: string;
  crop: string;
  unit: string;
  quantityAvailable: number;
  pricePerUnitMinor: number;
  price: string;
  perishable: boolean;
  bestBefore: string;
  freshnessDaysLeft: number;
  farmerName: string;
  region: string;
  distanceKm: number | null;
  previewUrl: string | null;
  status: ListingStatus;
  estimatedRestockAt: string | null;
  estimatedRestockText: string | null;
}

export interface ListingDetailDto {
  id: string;
  crop: string;
  unit: string;
  quantityAvailable: number;
  pricePerUnitMinor: number;
  price: string;
  perishable: boolean;
  harvestDate: string;
  bestBefore: string;
  freshnessDaysLeft: number;
  description: string | null;
  farmerId: string;
  farmerName: string;
  farmerBusiness: string | null;
  farmerRating: number;
  farmerRatingCount: number;
  region: string;
  district: string | null;
  latitude: number;
  longitude: number;
  status: ListingStatus;
  distanceKm: number | null;
  estimatedRestockAt: string | null;
  estimatedRestockText: string | null;
}

export interface DeliveryDto {
  id: string;
  status: DeliveryStatus;
  driverId: string | null;
  driverName: string | null;
  feeMinor: number;
  dropoffAddress: string | null;
  assignedAt: string | null;
  pickedUpAt: string | null;
  deliveredAt: string | null;
}

export interface OrderDto {
  id: string;
  status: OrderStatus;
  paymentStatus: PaymentStatus;
  buyerId: string;
  buyerName: string;
  farmerId: string;
  farmerName: string;
  listingId: string;
  crop: string;
  unit: string;
  quantity: number;
  unitPriceMinor: number;
  totalAmountMinor: number;
  total: string;
  dropoffAddress: string | null;
  buyerNote: string | null;
  createdAt: string;
  acceptedAt: string | null;
  completedAt: string | null;
  delivery: DeliveryDto | null;
}

export interface VerificationItemDto {
  userId: string;
  phone: string;
  role: UserRole;
  fullName: string | null;
  businessName: string | null;
  region: string | null;
  createdAt: string;
}

export interface AdminUserRowDto {
  id: string;
  phone: string;
  role: UserRole;
  fullName: string | null;
  businessName: string | null;
  verificationStatus: VerificationStatus;
  averageRating: number;
  ratingCount: number;
  createdAt: string;
}

export interface AdminOrderRowDto {
  id: string;
  crop: string;
  quantity: number;
  totalAmountMinor: number;
  status: OrderStatus;
  paymentStatus: PaymentStatus;
  buyerName: string;
  farmerName: string;
  createdAt: string;
}

export interface MetricsDto {
  from: string;
  to: string;
  signups: number;
  farmers: number;
  buyers: number;
  drivers: number;
  activeListings: number;
  orders: number;
  completedOrders: number;
  gmvMinor: number;
  pendingVerifications: number;
}
