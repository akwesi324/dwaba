import React, { useCallback, useEffect, useState } from 'react';
import {
  ActivityIndicator,
  Alert,
  FlatList,
  Modal,
  RefreshControl,
  StyleSheet,
  Text,
  TextInput,
  TouchableOpacity,
  View,
} from 'react-native';
import { api } from '../services/api';
import { colors } from '../theme';
import { MeDto, OrderDto } from '../types/api';

interface Props {
  me: MeDto | null;
  refreshTick: number;
  onRequireLogin: () => void;
}

export const OrdersScreen: React.FC<Props> = ({ me, refreshTick, onRequireLogin }) => {
  const [orders, setOrders] = useState<OrderDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [refreshing, setRefreshing] = useState(false);

  const [assignModalOrder, setAssignModalOrder] = useState<OrderDto | null>(null);
  const [driverIdInput, setDriverIdInput] = useState('');
  const [deliveryFeeGhs, setDeliveryFeeGhs] = useState('45');

  const [reviewOrder, setReviewOrder] = useState<OrderDto | null>(null);
  const [rating, setRating] = useState('5');
  const [comment, setComment] = useState('');

  const loadOrders = useCallback(async () => {
    if (!me) return;
    setLoading(true);
    try {
      const list = await api.getMyOrders();
      setOrders(list);
    } catch (e: any) {
      Alert.alert('Orders Error', e?.message || 'Failed to load orders');
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, [me]);

  useEffect(() => {
    loadOrders();
  }, [loadOrders, refreshTick]);

  const runAction = async (fn: () => Promise<any>, successMsg: string) => {
    try {
      await fn();
      Alert.alert('Updated', successMsg);
      loadOrders();
    } catch (e: any) {
      Alert.alert('Action Failed', e?.message || 'Operation failed');
    }
  };

  if (!me) {
    return (
      <View style={styles.center}>
        <Text style={styles.title}>Escrow & Delivery Tracking</Text>
        <Text style={styles.muted}>Sign in as a Buyer, Farmer, or Driver to manage orders.</Text>
        <TouchableOpacity style={styles.btnPrimary} onPress={onRequireLogin}>
          <Text style={styles.btnText}>Sign In with Phone OTP</Text>
        </TouchableOpacity>
      </View>
    );
  }

  return (
    <View style={styles.container}>
      {loading && orders.length === 0 ? (
        <View style={styles.center}>
          <ActivityIndicator size="large" color={colors.primary} />
        </View>
      ) : (
        <FlatList
          data={orders}
          keyExtractor={(o) => o.id}
          refreshControl={
            <RefreshControl
              refreshing={refreshing}
              onRefresh={() => {
                setRefreshing(true);
                loadOrders();
              }}
            />
          }
          contentContainerStyle={styles.list}
          ListEmptyComponent={
            <View style={styles.center}>
              <Text style={styles.muted}>No orders yet for this {me.role} account.</Text>
            </View>
          }
          renderItem={({ item }) => (
            <View style={styles.card}>
              <View style={styles.rowBetween}>
                <Text style={styles.cropTitle}>
                  {item.quantity} {item.unit}(s) • {item.crop}
                </Text>
                <Text style={styles.totalText}>{item.total}</Text>
              </View>

              <View style={[styles.rowBetween, { marginTop: 6 }]}>
                <View style={styles.badge}>
                  <Text style={styles.badgeText}>Order: {item.status}</Text>
                </View>
                <View style={[styles.badge, item.paymentStatus === 'Held' ? styles.badgeHold : item.paymentStatus === 'Released' ? styles.badgeOk : null]}>
                  <Text style={styles.badgeText}>Escrow: {item.paymentStatus}</Text>
                </View>
              </View>

              <Text style={styles.meta}>
                Buyer: {item.buyerName} • Farmer: {item.farmerName}
              </Text>
              {item.dropoffAddress ? <Text style={styles.meta}>Drop-off: {item.dropoffAddress}</Text> : null}
              {item.delivery?.driverName ? (
                <Text style={styles.meta}>
                  Driver: {item.delivery.driverName} ({item.delivery.status})
                </Text>
              ) : null}

              {/* Role-specific actions */}
              <View style={styles.actionsRow}>
                {me.role === 'Farmer' && item.status === 'Placed' && (
                  <>
                    <TouchableOpacity
                      style={styles.btnPrimary}
                      onPress={() => runAction(() => api.acceptOrder(item.id), 'Order accepted & buyer funds held in escrow.')}
                    >
                      <Text style={styles.btnText}>Accept (Hold Escrow)</Text>
                    </TouchableOpacity>
                    <TouchableOpacity
                      style={styles.btnDanger}
                      onPress={() => runAction(() => api.rejectOrder(item.id, 'Out of stock'), 'Order rejected & stock restored.')}
                    >
                      <Text style={styles.btnText}>Reject</Text>
                    </TouchableOpacity>
                  </>
                )}

                {me.role === 'Farmer' && (item.status === 'Accepted' || item.status === 'AwaitingPickup') && (
                  <TouchableOpacity
                    style={styles.btnAccent}
                    onPress={() => setAssignModalOrder(item)}
                  >
                    <Text style={styles.btnText}>Assign Driver</Text>
                  </TouchableOpacity>
                )}

                {me.role === 'Driver' && item.status === 'AwaitingPickup' && (
                  <TouchableOpacity
                    style={styles.btnPrimary}
                    onPress={() => runAction(() => api.pickupOrder(item.id), 'Marked as Picked Up / In Transit.')}
                  >
                    <Text style={styles.btnText}>Confirm Pickup</Text>
                  </TouchableOpacity>
                )}

                {me.role === 'Driver' && item.status === 'InTransit' && (
                  <TouchableOpacity
                    style={styles.btnPrimary}
                    onPress={() => runAction(() => api.deliverOrder(item.id), 'Marked as Delivered. Buyer can now confirm.')}
                  >
                    <Text style={styles.btnText}>Mark Delivered</Text>
                  </TouchableOpacity>
                )}

                {me.role === 'Buyer' && (item.status === 'Placed' || item.status === 'Accepted') && (
                  <TouchableOpacity
                    style={styles.btnDanger}
                    onPress={() => runAction(() => api.cancelOrder(item.id), 'Order cancelled.')}
                  >
                    <Text style={styles.btnText}>Cancel Order</Text>
                  </TouchableOpacity>
                )}

                {me.role === 'Buyer' && item.status === 'Delivered' && (
                  <TouchableOpacity
                    style={styles.btnPrimary}
                    onPress={() => runAction(() => api.confirmOrder(item.id), 'Delivery confirmed! Escrow released to farmer.')}
                  >
                    <Text style={styles.btnText}>Confirm Delivery & Release Escrow</Text>
                  </TouchableOpacity>
                )}

                {me.role === 'Buyer' && item.status === 'Completed' && (
                  <TouchableOpacity
                    style={styles.btnAccent}
                    onPress={() => setReviewOrder(item)}
                  >
                    <Text style={styles.btnText}>Rate Farmer ★</Text>
                  </TouchableOpacity>
                )}
              </View>
            </View>
          )}
        />
      )}

      {/* Assign Driver Modal */}
      <Modal visible={!!assignModalOrder} transparent animationType="fade" onRequestClose={() => setAssignModalOrder(null)}>
        <View style={styles.modalOverlay}>
          <View style={styles.modalCard}>
            <Text style={styles.title}>Assign Logistics Driver</Text>
            <Text style={styles.muted}>Enter Driver User ID (from Driver Account tab) & delivery fee (GHS).</Text>
            <TextInput
              style={styles.input}
              placeholder="Driver User GUID"
              value={driverIdInput}
              onChangeText={setDriverIdInput}
            />
            <TextInput
              style={styles.input}
              placeholder="Delivery Fee (GHS)"
              value={deliveryFeeGhs}
              onChangeText={setDeliveryFeeGhs}
              keyboardType="numeric"
            />
            <View style={styles.actionsRow}>
              <TouchableOpacity
                style={styles.btnPrimary}
                onPress={() => {
                  if (!assignModalOrder || !driverIdInput.trim()) return;
                  const feeMinor = Math.round((parseFloat(deliveryFeeGhs) || 0) * 100);
                  const orderId = assignModalOrder.id;
                  setAssignModalOrder(null);
                  runAction(() => api.assignDriver(orderId, driverIdInput.trim(), feeMinor), 'Driver assigned.');
                }}
              >
                <Text style={styles.btnText}>Assign</Text>
              </TouchableOpacity>
              <TouchableOpacity style={styles.btnDanger} onPress={() => setAssignModalOrder(null)}>
                <Text style={styles.btnText}>Cancel</Text>
              </TouchableOpacity>
            </View>
          </View>
        </View>
      </Modal>

      {/* Review Modal */}
      <Modal visible={!!reviewOrder} transparent animationType="fade" onRequestClose={() => setReviewOrder(null)}>
        <View style={styles.modalOverlay}>
          <View style={styles.modalCard}>
            <Text style={styles.title}>Rate Farmer</Text>
            <TextInput
              style={styles.input}
              placeholder="Rating (1 to 5)"
              value={rating}
              onChangeText={setRating}
              keyboardType="number-pad"
            />
            <TextInput
              style={styles.input}
              placeholder="Comment (e.g. Fresh produce, on time)"
              value={comment}
              onChangeText={setComment}
            />
            <View style={styles.actionsRow}>
              <TouchableOpacity
                style={styles.btnPrimary}
                onPress={() => {
                  if (!reviewOrder) return;
                  const r = Math.min(5, Math.max(1, parseInt(rating, 10) || 5));
                  const oid = reviewOrder.id;
                  setReviewOrder(null);
                  runAction(() => api.reviewOrder(oid, r, comment), 'Review submitted!');
                }}
              >
                <Text style={styles.btnText}>Submit Review</Text>
              </TouchableOpacity>
              <TouchableOpacity style={styles.btnDanger} onPress={() => setReviewOrder(null)}>
                <Text style={styles.btnText}>Cancel</Text>
              </TouchableOpacity>
            </View>
          </View>
        </View>
      </Modal>
    </View>
  );
};

const styles = StyleSheet.create({
  container: { flex: 1, backgroundColor: colors.bg },
  center: { flex: 1, justifyContent: 'center', alignItems: 'center', padding: 24, gap: 10 },
  list: { padding: 12, gap: 10 },
  card: { backgroundColor: colors.card, borderRadius: 12, padding: 14, borderWidth: 1, borderColor: colors.border },
  rowBetween: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  cropTitle: { fontSize: 16, fontWeight: '700', color: colors.text },
  totalText: { fontSize: 15, fontWeight: '800', color: colors.primary },
  badge: { backgroundColor: colors.bg, paddingHorizontal: 8, paddingVertical: 4, borderRadius: 6, borderWidth: 1, borderColor: colors.border },
  badgeHold: { backgroundColor: colors.accentSoft, borderColor: colors.accent },
  badgeOk: { backgroundColor: colors.primarySoft, borderColor: colors.primary },
  badgeText: { fontSize: 11, fontWeight: '700', color: colors.text },
  meta: { fontSize: 12, color: colors.textMuted, marginTop: 4 },
  actionsRow: { flexDirection: 'row', flexWrap: 'wrap', gap: 8, marginTop: 12 },
  btnPrimary: { backgroundColor: colors.primary, paddingHorizontal: 14, paddingVertical: 9, borderRadius: 8 },
  btnAccent: { backgroundColor: colors.accent, paddingHorizontal: 14, paddingVertical: 9, borderRadius: 8 },
  btnDanger: { backgroundColor: colors.danger, paddingHorizontal: 14, paddingVertical: 9, borderRadius: 8 },
  btnText: { color: colors.white, fontWeight: '700', fontSize: 12 },
  title: { fontSize: 18, fontWeight: '800', color: colors.primary },
  muted: { fontSize: 13, color: colors.textMuted, textAlign: 'center' },
  modalOverlay: { flex: 1, backgroundColor: 'rgba(0,0,0,0.45)', justifyContent: 'center', padding: 20 },
  modalCard: { backgroundColor: colors.card, borderRadius: 14, padding: 18, gap: 10 },
  input: { borderWidth: 1, borderColor: colors.border, borderRadius: 8, paddingHorizontal: 12, paddingVertical: 9, backgroundColor: colors.bg },
});
