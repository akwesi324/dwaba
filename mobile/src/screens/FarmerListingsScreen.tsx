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
import { CropDto, ListingCardDto, MeDto, RegionDto } from '../types/api';

interface Props {
  me: MeDto | null;
  onRequireLogin: () => void;
}

export const FarmerListingsScreen: React.FC<Props> = ({ me, onRequireLogin }) => {
  const [listings, setListings] = useState<ListingCardDto[]>([]);
  const [crops, setCrops] = useState<CropDto[]>([]);
  const [regions, setRegions] = useState<RegionDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [showCreate, setShowCreate] = useState(false);

  const [cropId, setCropId] = useState('');
  const [regionId, setRegionId] = useState('');
  const [qty, setQty] = useState('25');
  const [priceGhs, setPriceGhs] = useState('120');
  const [description, setDescription] = useState('');

  const load = useCallback(async () => {
    if (!me || me.role !== 'Farmer') return;
    setLoading(true);
    try {
      const [mine, c, r] = await Promise.all([api.getMyListings(), api.getCrops(), api.getRegions()]);
      setListings(mine);
      setCrops(c);
      setRegions(r);
      if (c.length > 0 && !cropId) setCropId(c[0].id);
      if (r.length > 0 && !regionId) setRegionId(r[0].id);
    } catch (e: any) {
      Alert.alert('Error', e?.message || 'Failed to load farmer listings');
    } finally {
      setLoading(false);
    }
  }, [me, cropId, regionId]);

  useEffect(() => {
    load();
  }, [load]);

  const handleCreate = async () => {
    const reg = regions.find((r) => r.id === regionId);
    if (!cropId || !reg) return;
    const quantityAvailable = parseInt(qty, 10) || 1;
    const pricePerUnitMinor = Math.round((parseFloat(priceGhs) || 1) * 100);
    try {
      await api.createListing({
        cropId,
        regionId: reg.id,
        quantityAvailable,
        pricePerUnitMinor,
        latitude: reg.latitude,
        longitude: reg.longitude,
        description: description.trim() || undefined,
      });
      setShowCreate(false);
      setDescription('');
      Alert.alert('Published', 'Your harvest listing is now live on the Dwaba marketplace.');
      load();
    } catch (e: any) {
      Alert.alert('Publish Failed', e?.message || 'Ensure your farmer account is Approved.');
    }
  };

  if (!me || me.role !== 'Farmer') {
    return (
      <View style={styles.center}>
        <Text style={styles.title}>Farmer Harvest Portal</Text>
        <Text style={styles.muted}>Sign in with a Farmer account (e.g. Demo Farmer +233200000301) to post produce.</Text>
        <TouchableOpacity style={styles.btnPrimary} onPress={onRequireLogin}>
          <Text style={styles.btnText}>Go to Account</Text>
        </TouchableOpacity>
      </View>
    );
  }

  return (
    <View style={styles.container}>
      <View style={styles.headerBar}>
        <Text style={styles.headerTitle}>My Harvest Listings</Text>
        <TouchableOpacity style={styles.btnPrimary} onPress={() => setShowCreate(true)}>
          <Text style={styles.btnText}>+ New Listing</Text>
        </TouchableOpacity>
      </View>

      {loading && listings.length === 0 ? (
        <View style={styles.center}>
          <ActivityIndicator size="large" color={colors.primary} />
        </View>
      ) : (
        <FlatList
          data={listings}
          keyExtractor={(i) => i.id}
          refreshControl={<RefreshControl refreshing={loading} onRefresh={load} />}
          contentContainerStyle={{ padding: 12, gap: 10 }}
          renderItem={({ item }) => (
            <View style={styles.card}>
              <View style={styles.rowBetween}>
                <Text style={styles.cropTitle}>{item.crop}</Text>
                <Text style={styles.price}>{item.price} / {item.unit}</Text>
              </View>
              <Text style={styles.mutedLeft}>
                {item.quantityAvailable} {item.unit}(s) available • {item.region} • {item.status}
              </Text>
              <TouchableOpacity
                style={[styles.btnPrimary, { marginTop: 8, alignSelf: 'flex-start' }]}
                onPress={async () => {
                  await api.restockListing(item.id, 20);
                  Alert.alert('Restocked', `Added +20 ${item.unit}(s) of ${item.crop}.`);
                  load();
                }}
              >
                <Text style={styles.btnText}>+ Restock (+20)</Text>
              </TouchableOpacity>
            </View>
          )}
        />
      )}

      <Modal visible={showCreate} animationType="slide" transparent onRequestClose={() => setShowCreate(false)}>
        <View style={styles.modalOverlay}>
          <View style={styles.modalSheet}>
            <ScrollView>
              <Text style={styles.title}>Publish Harvest Listing</Text>
              <Text style={styles.label}>Crop</Text>
              <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.chipRow}>
                {crops.map((c) => (
                  <TouchableOpacity
                    key={c.id}
                    style={[styles.chip, cropId === c.id && styles.chipActive]}
                    onPress={() => setCropId(c.id)}
                  >
                    <Text style={[styles.chipText, cropId === c.id && styles.chipTextActive]}>{c.name}</Text>
                  </TouchableOpacity>
                ))}
              </ScrollView>

              <Text style={styles.label}>Region</Text>
              <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.chipRow}>
                {regions.map((r) => (
                  <TouchableOpacity
                    key={r.id}
                    style={[styles.chip, regionId === r.id && styles.chipActive]}
                    onPress={() => setRegionId(r.id)}
                  >
                    <Text style={[styles.chipText, regionId === r.id && styles.chipTextActive]}>{r.name}</Text>
                  </TouchableOpacity>
                ))}
              </ScrollView>

              <Text style={styles.label}>Quantity Available</Text>
              <TextInput style={styles.input} value={qty} onChangeText={setQty} keyboardType="number-pad" />

              <Text style={styles.label}>Price per Unit (GHS)</Text>
              <TextInput style={styles.input} value={priceGhs} onChangeText={setPriceGhs} keyboardType="decimal-pad" />

              <Text style={styles.label}>Notes</Text>
              <TextInput
                style={styles.input}
                value={description}
                onChangeText={setDescription}
                placeholder="Fresh morning harvest"
              />

              <View style={styles.btnRow}>
                <TouchableOpacity style={styles.btnPrimary} onPress={handleCreate}>
                  <Text style={styles.btnText}>Publish Listing</Text>
                </TouchableOpacity>
                <TouchableOpacity style={styles.btnCancel} onPress={() => setShowCreate(false)}>
                  <Text style={styles.btnCancelText}>Cancel</Text>
                </TouchableOpacity>
              </View>
            </ScrollView>
          </View>
        </View>
      </Modal>
    </View>
  );
};

const styles = StyleSheet.create({
  container: { flex: 1, backgroundColor: colors.bg },
  headerBar: {
    flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center',
    padding: 14, backgroundColor: colors.card, borderBottomWidth: 1, borderColor: colors.border,
  },
  headerTitle: { fontSize: 16, fontWeight: '800', color: colors.text },
  center: { flex: 1, justifyContent: 'center', alignItems: 'center', padding: 24, gap: 10 },
  title: { fontSize: 18, fontWeight: '800', color: colors.primary, marginBottom: 6 },
  muted: { fontSize: 13, color: colors.textMuted, textAlign: 'center' },
  mutedLeft: { fontSize: 12, color: colors.textMuted, marginTop: 4 },
  card: { backgroundColor: colors.card, borderRadius: 12, padding: 14, borderWidth: 1, borderColor: colors.border },
  rowBetween: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center' },
  cropTitle: { fontSize: 16, fontWeight: '700', color: colors.text },
  price: { fontSize: 15, fontWeight: '800', color: colors.primary },
  btnPrimary: { backgroundColor: colors.primary, paddingHorizontal: 14, paddingVertical: 10, borderRadius: 8 },
  btnText: { color: colors.white, fontWeight: '700', fontSize: 13 },
  modalOverlay: { flex: 1, backgroundColor: 'rgba(0,0,0,0.45)', justifyContent: 'flex-end' },
  modalSheet: { backgroundColor: colors.card, borderTopLeftRadius: 20, borderTopRightRadius: 20, padding: 20, maxHeight: '85%' },
  label: { fontSize: 12, fontWeight: '700', color: colors.text, marginTop: 10, marginBottom: 4 },
  chipRow: { gap: 8, paddingVertical: 4 },
  chip: { paddingHorizontal: 12, paddingVertical: 6, borderRadius: 16, backgroundColor: colors.bg, borderWidth: 1, borderColor: colors.border },
  chipActive: { backgroundColor: colors.primary, borderColor: colors.primary },
  chipText: { fontSize: 12, fontWeight: '600', color: colors.text },
  chipTextActive: { color: colors.white },
  input: { borderWidth: 1, borderColor: colors.border, borderRadius: 8, paddingHorizontal: 12, paddingVertical: 9, backgroundColor: colors.bg },
  btnRow: { flexDirection: 'row', gap: 10, marginTop: 16 },
  btnCancel: { backgroundColor: colors.bg, paddingHorizontal: 14, paddingVertical: 10, borderRadius: 8, borderWidth: 1, borderColor: colors.border },
  btnCancelText: { color: colors.text, fontWeight: '700' },
});
