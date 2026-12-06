import React, { useCallback, useEffect, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  FlatList,
  Modal,
  RefreshControl,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  TouchableOpacity,
  View,
} from 'react-native';
import { api } from '../services/api';
import { colors } from '../theme';
import { CropDto, ListingCardDto, ListingDetailDto, MeDto, RegionDto } from '../types/api';

interface Props {
  me: MeDto | null;
  onRequireLogin: () => void;
  onOrderCreated: () => void;
}

export const MarketScreen: React.FC<Props> = ({ me, onRequireLogin, onOrderCreated }) => {
  const [crops, setCrops] = useState<CropDto[]>([]);
  const [regions, setRegions] = useState<RegionDto[]>([]);
  const [listings, setListings] = useState<ListingCardDto[]>([]);
  const [selectedCrop, setSelectedCrop] = useState<string>('');
  const [selectedRegion, setSelectedRegion] = useState<string>('');
  const [sort, setSort] = useState<'distance' | 'price' | 'freshness'>('distance');
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [detail, setDetail] = useState<ListingDetailDto | null>(null);
  const [orderQty, setOrderQty] = useState('5');
  const [dropoffAddress, setDropoffAddress] = useState('Kejetia Market, Kumasi');
  const [buyerNote, setBuyerNote] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const loadCatalogAndListings = useCallback(async () => {
    try {
      setError(null);
      const [c, r] = await Promise.all([api.getCrops(), api.getRegions()]);
      setCrops(c);
      setRegions(r);
      const reg = r.find((x) => x.id === selectedRegion);
      const res = await api.searchListings({
        crop: selectedCrop || undefined,
        regionId: selectedRegion || undefined,
        lat: reg?.latitude ?? 6.6906,
        lng: reg?.longitude ?? -1.6244,
        sort,
      });
      setListings(res.items);
    } catch (e: any) {
      setError(e?.message || 'Unable to reach Dwaba API.');
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, [selectedCrop, selectedRegion, sort]);

  useEffect(() => {
    loadCatalogAndListings();
  }, [loadCatalogAndListings]);

  const openDetail = async (id: string) => {
    try {
      const d = await api.getListingDetail(id);
      setDetail(d);
      setOrderQty('5');
    } catch (e: any) {
      Alert.alert('Error', e?.message || 'Could not load listing');
    }
  };

  const handlePlaceOrder = async () => {
    if (!detail) return;
    if (!me) {
      setDetail(null);
      onRequireLogin();
      return;
    }
    if (me.role !== 'Buyer') {
      Alert.alert('Buyer Role Required', `You are signed in as ${me.role}. Switch to a Buyer account to place orders.`);
      return;
    }
    const qty = parseInt(orderQty, 10);
    if (!qty || qty <= 0 || qty > detail.quantityAvailable) {
      Alert.alert('Invalid Quantity', `Enter a quantity between 1 and ${detail.quantityAvailable}.`);
      return;
    }

    setSubmitting(true);
    try {
      await api.createOrder({
        listingId: detail.id,
        quantity: qty,
        dropoffAddress: dropoffAddress.trim() || undefined,
        dropoffLatitude: 6.6906,
        dropoffLongitude: -1.6244,
        buyerNote: buyerNote.trim() || undefined,
      });
      setDetail(null);
      Alert.alert('Order Placed', 'Your order is placed! Funds enter escrow once the farmer accepts.');
      onOrderCreated();
      loadCatalogAndListings();
    } catch (e: any) {
      Alert.alert('Order Failed', e?.message || 'Could not place order');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <View style={styles.container}>
      <View style={styles.filterSection}>
        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.chipRow}>
          <TouchableOpacity
            style={[styles.chip, !selectedCrop && styles.chipActive]}
            onPress={() => setSelectedCrop('')}
          >
            <Text style={[styles.chipText, !selectedCrop && styles.chipTextActive]}>All Crops</Text>
          </TouchableOpacity>
          {crops.map((c) => (
            <TouchableOpacity
              key={c.id}
              style={[styles.chip, selectedCrop === c.slug && styles.chipActive]}
              onPress={() => setSelectedCrop(selectedCrop === c.slug ? '' : c.slug)}
            >
              <Text style={[styles.chipText, selectedCrop === c.slug && styles.chipTextActive]}>
                {c.name}
              </Text>
            </TouchableOpacity>
          ))}
        </ScrollView>

        <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.chipRow}>
          <TouchableOpacity
            style={[styles.chip, !selectedRegion && styles.chipActive]}
            onPress={() => setSelectedRegion('')}
          >
            <Text style={[styles.chipText, !selectedRegion && styles.chipTextActive]}>All 16 Regions</Text>
          </TouchableOpacity>
          {regions.map((r) => (
            <TouchableOpacity
              key={r.id}
              style={[styles.chip, selectedRegion === r.id && styles.chipActive]}
              onPress={() => setSelectedRegion(selectedRegion === r.id ? '' : r.id)}
            >
              <Text style={[styles.chipText, selectedRegion === r.id && styles.chipTextActive]}>
                {r.name}
              </Text>
            </TouchableOpacity>
          ))}
        </ScrollView>

        <View style={styles.sortRow}>
          {(['distance', 'price', 'freshness'] as const).map((s) => (
            <TouchableOpacity
              key={s}
              style={[styles.sortPill, sort === s && styles.sortPillActive]}
              onPress={() => setSort(s)}
            >
              <Text style={[styles.sortText, sort === s && styles.sortTextActive]}>
                Sort: {s.charAt(0).toUpperCase() + s.slice(1)}
              </Text>
            </TouchableOpacity>
          ))}
        </View>
      </View>

      {loading ? (
        <View style={styles.center}>
          <ActivityIndicator size="large" color={colors.primary} />
          <Text style={styles.muted}>Loading Ghana fresh produce...</Text>
        </View>
      ) : error ? (
        <View style={styles.center}>
          <Text style={styles.errorText}>{error}</Text>
          <TouchableOpacity style={styles.retryBtn} onPress={loadCatalogAndListings}>
            <Text style={styles.retryText}>Retry Connection</Text>
          </TouchableOpacity>
        </View>
      ) : (
        <FlatList
          data={listings}
          keyExtractor={(item) => item.id}
          refreshControl={
            <RefreshControl
              refreshing={refreshing}
              onRefresh={() => {
                setRefreshing(true);
                loadCatalogAndListings();
              }}
            />
          }
          contentContainerStyle={styles.listContent}
          ListEmptyComponent={
            <View style={styles.center}>
              <Text style={styles.muted}>No active listings match your filter.</Text>
            </View>
          }
          renderItem={({ item }) => {
            const isOut = item.quantityAvailable <= 0 || item.status === 'SoldOut';
            return (
              <TouchableOpacity
                style={[styles.card, isOut && styles.cardOutOfStock]}
                disabled={isOut}
                onPress={() => openDetail(item.id)}
              >
                {isOut && (
                  <View style={styles.oosRibbon}>
                    <Text style={styles.oosRibbonText}>OUT OF STOCK</Text>
                  </View>
                )}
                <View style={styles.cardTop}>
                  <View>
                    <Text style={styles.cropTitle}>{item.crop}</Text>
                    <Text style={styles.farmerText}>
                      {item.farmerName} • {item.region}
                      {item.distanceKm !== null ? ` (${item.distanceKm.toFixed(1)} km)` : ''}
                    </Text>
                  </View>
                  <View style={styles.priceBadge}>
                    <Text style={styles.priceText}>{item.price}</Text>
                    <Text style={styles.unitText}>per {item.unit}</Text>
                  </View>
                </View>

                <View style={styles.cardBottom}>
                  <View style={[styles.pill, item.perishable ? styles.pillWarn : styles.pillOk]}>
                    <Text style={styles.pillText}>
                      {item.freshnessDaysLeft > 0
                        ? `${item.freshnessDaysLeft}d freshness left`
                        : 'Harvested today'}
                    </Text>
                  </View>
                  <Text style={styles.qtyText}>
                    {isOut ? '0 left' : `${item.quantityAvailable} ${item.unit}(s) left`}
                  </Text>
                </View>

                {isOut && (
                  <View style={styles.restockPill}>
                    <Text style={styles.restockPillText}>
                      {item.estimatedRestockText || 'ML Estimate: Back in stock soon'}
                    </Text>
                  </View>
                )}
              </TouchableOpacity>
            );
          }}
        />
      )}

      <Modal visible={!!detail} animationType="slide" transparent onRequestClose={() => setDetail(null)}>
        <View style={styles.modalOverlay}>
          <View style={styles.modalSheet}>
            {detail && (
              <ScrollView>
                <View style={styles.modalHeader}>
                  <Text style={styles.modalTitle}>{detail.crop}</Text>
                  <TouchableOpacity onPress={() => setDetail(null)}>
                    <Text style={styles.closeText}>Close</Text>
                  </TouchableOpacity>
                </View>

                <Text style={styles.modalPrice}>
                  {detail.price} / {detail.unit} • {detail.quantityAvailable} available
                </Text>
                <Text style={styles.modalMeta}>
                  Farmer: {detail.farmerName} {detail.farmerBusiness ? `(${detail.farmerBusiness})` : ''}
                </Text>
                <Text style={styles.modalMeta}>
                  Rating: {detail.farmerRating > 0 ? `★ ${detail.farmerRating} (${detail.farmerRatingCount})` : 'New verified farmer'}
                </Text>
                <Text style={styles.modalMeta}>
                  Origin: {detail.region}{detail.district ? `, ${detail.district}` : ''}
                </Text>
                {detail.description ? <Text style={styles.desc}>{detail.description}</Text> : null}

                <View style={styles.escrowBox}>
                  <Text style={styles.escrowTitle}>Escrow Protection</Text>
                  <Text style={styles.escrowBody}>
                    Your payment is held safely when the farmer accepts and is only released after you confirm delivery.
                  </Text>
                </View>

                <Text style={styles.inputLabel}>Order Quantity ({detail.unit}s)</Text>
                <TextInput
                  style={styles.input}
                  value={orderQty}
                  onChangeText={setOrderQty}
                  keyboardType="number-pad"
                />

                <Text style={styles.inputLabel}>Drop-off Address</Text>
                <TextInput
                  style={styles.input}
                  value={dropoffAddress}
                  onChangeText={setDropoffAddress}
                  placeholder="Market stall / warehouse address"
                />

                <Text style={styles.inputLabel}>Note for Farmer (optional)</Text>
                <TextInput
                  style={styles.input}
                  value={buyerNote}
                  onChangeText={setBuyerNote}
                  placeholder="e.g. Pack in ventilated crates"
                />

                <TouchableOpacity
                  style={[styles.primaryBtn, submitting && { opacity: 0.6 }]}
                  disabled={submitting}
                  onPress={handlePlaceOrder}
                >
                  <Text style={styles.primaryBtnText}>
                    {submitting
                      ? 'Placing Order...'
                      : `Place Order (GHS ${(((parseInt(orderQty, 10) || 0) * detail.pricePerUnitMinor) / 100).toFixed(2)})`}
                  </Text>
                </TouchableOpacity>
              </ScrollView>
            )}
          </View>
        </View>
      </Modal>
    </View>
  );
};

const styles = StyleSheet.create({
  container: { flex: 1, backgroundColor: colors.bg },
  filterSection: { backgroundColor: colors.card, paddingVertical: 8, borderBottomWidth: 1, borderColor: colors.border },
  chipRow: { paddingHorizontal: 12, paddingVertical: 4, gap: 8 },
  chip: {
    paddingHorizontal: 12, paddingVertical: 6, borderRadius: 16,
    backgroundColor: colors.bg, borderWidth: 1, borderColor: colors.border,
  },
  chipActive: { backgroundColor: colors.primary, borderColor: colors.primary },
  chipText: { fontSize: 12, fontWeight: '600', color: colors.text },
  chipTextActive: { color: colors.white },
  sortRow: { flexDirection: 'row', paddingHorizontal: 12, paddingTop: 6, gap: 8 },
  sortPill: { paddingHorizontal: 10, paddingVertical: 4, borderRadius: 8, backgroundColor: colors.primarySoft },
  sortPillActive: { backgroundColor: colors.accent },
  sortText: { fontSize: 11, fontWeight: '600', color: colors.primary },
  sortTextActive: { color: colors.white },
  listContent: { padding: 12, gap: 10 },
  card: {
    position: 'relative',
    overflow: 'hidden',
    backgroundColor: colors.card,
    borderRadius: 12,
    padding: 14,
    borderWidth: 1,
    borderColor: colors.border,
  },
  cardOutOfStock: {
    opacity: 0.85,
    borderColor: colors.danger,
  },
  oosRibbon: {
    position: 'absolute',
    top: 16,
    right: -32,
    width: 140,
    backgroundColor: colors.danger,
    paddingVertical: 4,
    alignItems: 'center',
    transform: [{ rotate: '35deg' }],
    zIndex: 5,
  },
  oosRibbonText: {
    color: colors.white,
    fontSize: 10,
    fontWeight: '900',
    letterSpacing: 1,
  },
  restockPill: {
    marginTop: 8,
    backgroundColor: colors.primarySoft,
    borderRadius: 8,
    paddingHorizontal: 10,
    paddingVertical: 6,
    borderWidth: 1,
    borderColor: colors.primary,
  },
  restockPillText: {
    color: colors.accent,
    fontSize: 11,
    fontWeight: '700',
  },
  cardTop: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'flex-start' },
  cropTitle: { fontSize: 17, fontWeight: '700', color: colors.text },
  farmerText: { fontSize: 12, color: colors.textMuted, marginTop: 2 },
  priceBadge: { alignItems: 'flex-end' },
  priceText: { fontSize: 16, fontWeight: '800', color: colors.primary },
  unitText: { fontSize: 11, color: colors.textMuted },
  cardBottom: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', marginTop: 10 },
  pill: { paddingHorizontal: 8, paddingVertical: 3, borderRadius: 6 },
  pillWarn: { backgroundColor: colors.accentSoft },
  pillOk: { backgroundColor: colors.primarySoft },
  pillText: { fontSize: 11, fontWeight: '600', color: colors.text },
  qtyText: { fontSize: 12, fontWeight: '600', color: colors.textMuted },
  center: { flex: 1, justifyContent: 'center', alignItems: 'center', padding: 24, gap: 10 },
  muted: { color: colors.textMuted, fontSize: 13 },
  errorText: { color: colors.danger, textAlign: 'center', fontSize: 13 },
  retryBtn: { backgroundColor: colors.primary, paddingHorizontal: 16, paddingVertical: 10, borderRadius: 8 },
  retryText: { color: colors.white, fontWeight: '700' },
  modalOverlay: { flex: 1, backgroundColor: 'rgba(0,0,0,0.45)', justifyContent: 'flex-end' },
  modalSheet: {
    backgroundColor: colors.card, borderTopLeftRadius: 20, borderTopRightRadius: 20,
    padding: 20, maxHeight: '88%',
  },
  modalHeader: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 },
  modalTitle: { fontSize: 22, fontWeight: '800', color: colors.primary },
  closeText: { color: colors.terracotta, fontWeight: '700', fontSize: 14 },
  modalPrice: { fontSize: 16, fontWeight: '700', color: colors.accent, marginBottom: 8 },
  modalMeta: { fontSize: 13, color: colors.textMuted, marginBottom: 3 },
  desc: { fontSize: 13, color: colors.text, marginTop: 8, lineHeight: 19 },
  escrowBox: {
    backgroundColor: colors.primarySoft, borderRadius: 10, padding: 12, marginVertical: 12,
    borderLeftWidth: 4, borderLeftColor: colors.primary,
  },
  escrowTitle: { fontSize: 12, fontWeight: '800', color: colors.primary },
  escrowBody: { fontSize: 12, color: colors.text, marginTop: 2 },
  inputLabel: { fontSize: 12, fontWeight: '700', color: colors.text, marginTop: 8, marginBottom: 4 },
  input: {
    borderWidth: 1, borderColor: colors.border, borderRadius: 8,
    paddingHorizontal: 12, paddingVertical: 9, backgroundColor: colors.bg, fontSize: 14,
  },
  primaryBtn: {
    backgroundColor: colors.primary, paddingVertical: 14, borderRadius: 10,
    alignItems: 'center', marginTop: 16, marginBottom: 10,
  },
  primaryBtnText: { color: colors.white, fontWeight: '800', fontSize: 15 },
});
