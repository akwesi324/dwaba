import React, { useState } from 'react';
import { SafeAreaView, StyleSheet, Text, TouchableOpacity, View } from 'react-native';
import { StatusBar } from 'expo-status-bar';
import { AccountScreen } from './src/screens/AccountScreen';
import { FarmerListingsScreen } from './src/screens/FarmerListingsScreen';
import { MarketScreen } from './src/screens/MarketScreen';
import { OrdersScreen } from './src/screens/OrdersScreen';
import { colors, darkColors, lightColors } from './src/theme';
import { StartingGuide, showStartingGuide } from './src/components/StartingGuide';
import { MeDto } from './src/types/api';

type Tab = 'market' | 'orders' | 'sell' | 'account';

export default function App() {
  const [tab, setTab] = useState<Tab>('market');
  const [darkMode, setDarkMode] = useState(true);
  const [me, setMe] = useState<MeDto | null>(null);
  const [ordersRefreshTick, setOrdersRefreshTick] = useState(0);
  const activePalette = darkMode ? darkColors : lightColors;

  return (
    <SafeAreaView style={[styles.safe, { backgroundColor: activePalette.bg }]}>
      <StatusBar style={darkMode ? 'light' : 'dark'} />
      <View style={[styles.header, { backgroundColor: '#14171A', borderBottomWidth: 1, borderBottomColor: '#10B981' }]}>
        <View>
          <Text style={styles.brand}>DWABA</Text>
          <Text style={styles.tagline}>Fresh Produce • Escrow • Logistics</Text>
        </View>
        <View style={{ flexDirection: 'row', gap: 8, alignItems: 'center' }}>
          <TouchableOpacity style={styles.roleBadge} onPress={() => setDarkMode((d) => !d)}>
            <Text style={styles.roleBadgeText}>{darkMode ? '☀' : '☾'}</Text>
          </TouchableOpacity>
          {me && <TouchableOpacity style={styles.roleBadge} onPress={showStartingGuide} accessibilityRole="button" accessibilityLabel="Starting guide">
            <Text style={styles.roleBadgeText}>?</Text>
          </TouchableOpacity>}
          <TouchableOpacity style={styles.roleBadge} onPress={() => setTab('account')}>
            <Text style={styles.roleBadgeText}>
              {me ? `${me.role}: ${me.fullName || me.phone}` : 'Sign In'}
            </Text>
          </TouchableOpacity>
        </View>
      </View>

      <View style={styles.body}>
        {tab === 'market' && (
          <MarketScreen
            me={me}
            onRequireLogin={() => setTab('account')}
            onOrderCreated={() => {
              setOrdersRefreshTick((t) => t + 1);
              setTab('orders');
            }}
          />
        )}
        {tab === 'orders' && (
          <OrdersScreen
            me={me}
            refreshTick={ordersRefreshTick}
            onRequireLogin={() => setTab('account')}
          />
        )}
        {tab === 'sell' && (
          <FarmerListingsScreen me={me} onRequireLogin={() => setTab('account')} />
        )}
        {tab === 'account' && <AccountScreen me={me} onAuthChange={setMe} />}
        <StartingGuide id={me ? `dwaba:${me.userId}` : null} accent="#1B4332" steps={[
          { title: `Welcome${me?.fullName ? `, ${me.fullName}` : ''}`, body: `Dwaba is a fresh produce marketplace for farmers, buyers and drivers. You are signed in as a ${(me?.role ?? '').toLowerCase()}.` },
          { title: 'Market', body: 'Browse harvests near you and order what you need.' },
          { title: 'Orders', body: 'Follow each order through delivery. Payment is held until the order is complete.' },
          ...(me?.role === 'Farmer' ? [{ title: 'Harvests', body: 'List what you have harvested so buyers can find it.' }] : []),
          { title: 'Account', body: 'Your profile and sign out. The ? button at the top opens this guide again.' },
        ]} />
      </View>

      <View style={styles.tabBar}>
        {(
          [
            { id: 'market', label: 'Market' },
            { id: 'orders', label: 'Orders' },
            { id: 'sell', label: 'Harvests' },
            { id: 'account', label: 'Account' },
          ] as const
        ).map((item) => {
          const active = tab === item.id;
          return (
            <TouchableOpacity
              key={item.id}
              style={[styles.tabItem, active && styles.tabItemActive]}
              onPress={() => setTab(item.id)}
            >
              <Text style={[styles.tabText, active && styles.tabTextActive]}>{item.label}</Text>
            </TouchableOpacity>
          );
        })}
      </View>
    </SafeAreaView>
  );
}

const styles = StyleSheet.create({
  safe: { flex: 1, backgroundColor: colors.primary },
  header: {
    backgroundColor: colors.primary,
    paddingHorizontal: 16,
    paddingVertical: 12,
    flexDirection: 'row',
    justifyContent: 'space-between',
    alignItems: 'center',
  },
  brand: { fontSize: 20, fontWeight: '900', color: colors.white, letterSpacing: 1 },
  tagline: { fontSize: 11, color: '#B7E4C7' },
  roleBadge: {
    backgroundColor: 'rgba(255,255,255,0.16)',
    paddingHorizontal: 12,
    paddingVertical: 6,
    borderRadius: 16,
  },
  roleBadgeText: { color: colors.white, fontSize: 12, fontWeight: '700' },
  body: { flex: 1, backgroundColor: colors.bg },
  tabBar: {
    flexDirection: 'row',
    backgroundColor: colors.card,
    borderTopWidth: 1,
    borderColor: colors.border,
  },
  tabItem: { flex: 1, paddingVertical: 12, alignItems: 'center' },
  tabItemActive: { borderTopWidth: 3, borderTopColor: colors.primary, backgroundColor: colors.primarySoft },
  tabText: { fontSize: 12, fontWeight: '700', color: colors.textMuted },
  tabTextActive: { color: colors.primary },
});
