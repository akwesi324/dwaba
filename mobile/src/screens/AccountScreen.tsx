import React, { useState } from 'react';
import {
  Alert,
  Image,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  TouchableOpacity,
  View,
} from 'react-native';
import { api, getApiBaseUrl, setApiBaseUrl, setAuthToken } from '../services/api';
import { colors, DEMO_ACCOUNTS } from '../theme';
import { MeDto } from '../types/api';

interface Props {
  me: MeDto | null;
  onAuthChange: (me: MeDto | null) => void;
}

export const AccountScreen: React.FC<Props> = ({ me, onAuthChange }) => {
  const [apiUrl, setApiUrl] = useState(getApiBaseUrl());
  const [phone, setPhone] = useState('+233200000400');
  const [role, setRole] = useState<'buyer' | 'farmer' | 'driver'>('buyer');
  const [otpCode, setOtpCode] = useState('');
  const [otpSent, setOtpSent] = useState(false);
  const [loading, setLoading] = useState(false);

  const [fullName, setFullName] = useState(me?.fullName || '');
  const [businessName, setBusinessName] = useState(me?.businessName || '');

  const saveServerUrl = () => {
    setApiBaseUrl(apiUrl.trim());
    Alert.alert('API URL Updated', `Now connecting to ${getApiBaseUrl()}`);
  };

  const handleRequestOtp = async (targetPhone = phone, targetRole = role) => {
    setLoading(true);
    try {
      const res = await api.requestOtp(targetPhone.trim(), targetRole, true);
      setOtpSent(true);
      if (res.devCode) {
        setOtpCode(res.devCode);
        Alert.alert('Dev OTP Code', `Code: ${res.devCode} (auto-filled for development)`);
      } else {
        Alert.alert('OTP Sent', 'Check your SMS for the 6-digit verification code.');
      }
    } catch (e: any) {
      Alert.alert('OTP Error', e?.message || 'Could not request code');
    } finally {
      setLoading(false);
    }
  };

  const handleVerifyOtp = async (targetPhone = phone, targetCode = otpCode) => {
    setLoading(true);
    try {
      const auth = await api.verifyOtp(targetPhone.trim(), targetCode.trim());
      setAuthToken(auth.token);
      const profile = await api.getMe();
      setFullName(profile.fullName || '');
      setBusinessName(profile.businessName || '');
      onAuthChange(profile);
      setOtpSent(false);
    } catch (e: any) {
      Alert.alert('Verification Failed', e?.message || 'Invalid code');
    } finally {
      setLoading(false);
    }
  };

  const quickDemoLogin = async (demoPhone: string, demoRole: string) => {
    setLoading(true);
    try {
      const res = await api.requestOtp(demoPhone, demoRole, true);
      if (!res.devCode) {
        setPhone(demoPhone);
        setRole(demoRole as any);
        setOtpSent(true);
        return;
      }
      const auth = await api.verifyOtp(demoPhone, res.devCode);
      setAuthToken(auth.token);
      const profile = await api.getMe();
      setFullName(profile.fullName || '');
      setBusinessName(profile.businessName || '');
      onAuthChange(profile);
    } catch (e: any) {
      Alert.alert('Demo Sign-In Failed', e?.message || 'Ensure the Dwaba API is running.');
    } finally {
      setLoading(false);
    }
  };

  const handleSaveProfile = async () => {
    try {
      const updated = await api.updateMe({
        fullName: fullName.trim() || undefined,
        businessName: businessName.trim() || undefined,
      });
      onAuthChange(updated);
      Alert.alert('Saved', 'Profile updated.');
    } catch (e: any) {
      Alert.alert('Update Failed', e?.message || 'Could not update profile');
    }
  };

  const handleSignOut = () => {
    setAuthToken(null);
    onAuthChange(null);
  };

  return (
    <ScrollView style={styles.container} contentContainerStyle={styles.content}>
      {/* Server Configuration */}
      <View style={styles.card}>
        <Text style={styles.sectionTitle}>Backend Connection</Text>
        <Text style={styles.muted}>
          For web/simulator use http://localhost:5080. For a physical phone on Expo Go, use your PC LAN IP (e.g. http://192.168.1.x:5080).
        </Text>
        <View style={styles.row}>
          <TextInput style={[styles.input, { flex: 1 }]} value={apiUrl} onChangeText={setApiUrl} autoCapitalize="none" />
          <TouchableOpacity style={styles.btnSmall} onPress={saveServerUrl}>
            <Text style={styles.btnText}>Save</Text>
          </TouchableOpacity>
        </View>
      </View>

      {me ? (
        <View style={styles.card}>
          <Text style={styles.sectionTitle}>Signed In</Text>
          <Text style={styles.profileName}>{me.fullName || me.phone}</Text>
          <Text style={styles.muted}>
            Role: {me.role} • Verification: {me.verificationStatus}
          </Text>
          <Text style={styles.muted}>Phone: {me.phone}</Text>
          <Text style={styles.userIdText} selectable>
            User ID: {me.userId}
          </Text>

          <Text style={styles.label}>Full Name</Text>
          <TextInput style={styles.input} value={fullName} onChangeText={setFullName} />

          <Text style={styles.label}>Business / Farm Name</Text>
          <TextInput style={styles.input} value={businessName} onChangeText={setBusinessName} />

          <View style={styles.btnRow}>
            <TouchableOpacity style={styles.btnPrimary} onPress={handleSaveProfile}>
              <Text style={styles.btnText}>Save Profile</Text>
            </TouchableOpacity>
            {(me.role === 'Farmer' || me.role === 'Driver') && me.verificationStatus === 'Unverified' && (
              <TouchableOpacity
                style={styles.btnAccent}
                onPress={async () => {
                  await api.requestVerification();
                  onAuthChange(await api.getMe());
                }}
              >
                <Text style={styles.btnText}>Request Verification</Text>
              </TouchableOpacity>
            )}
          </View>

          <TouchableOpacity style={styles.btnDanger} onPress={handleSignOut}>
            <Text style={styles.btnText}>Sign Out</Text>
          </TouchableOpacity>
        </View>
      ) : (
        <>
          <View style={styles.card}>
            <Text style={styles.sectionTitle}>Phone OTP Sign-In</Text>
            <View style={styles.roleRow}>
              {(['buyer', 'farmer', 'driver'] as const).map((r) => (
                <TouchableOpacity
                  key={r}
                  style={[styles.rolePill, role === r && styles.rolePillActive]}
                  onPress={() => setRole(r)}
                >
                  <Text style={[styles.roleText, role === r && styles.roleTextActive]}>
                    {r.toUpperCase()}
                  </Text>
                </TouchableOpacity>
              ))}
            </View>

            <Text style={styles.label}>Ghana Phone Number</Text>
            <TextInput
              style={styles.input}
              value={phone}
              onChangeText={setPhone}
              placeholder="+233200000400"
              keyboardType="phone-pad"
            />

            {!otpSent ? (
              <TouchableOpacity
                style={[styles.btnPrimary, loading && { opacity: 0.6 }]}
                disabled={loading}
                onPress={() => handleRequestOtp()}
              >
                <Text style={styles.btnText}>{loading ? 'Sending...' : 'Request OTP Code'}</Text>
              </TouchableOpacity>
            ) : (
              <>
                <Text style={styles.label}>6-Digit Code</Text>
                <TextInput
                  style={styles.input}
                  value={otpCode}
                  onChangeText={setOtpCode}
                  keyboardType="number-pad"
                />
                <TouchableOpacity
                  style={[styles.btnPrimary, loading && { opacity: 0.6 }]}
                  disabled={loading}
                  onPress={() => handleVerifyOtp()}
                >
                  <Text style={styles.btnText}>{loading ? 'Verifying...' : 'Verify & Sign In'}</Text>
                </TouchableOpacity>
              </>
            )}
          </View>

          <View style={styles.card}>
            <Text style={styles.sectionTitle}>Quick Demo Accounts (Ashanti Seed)</Text>
            {DEMO_ACCOUNTS.map((d) => (
              <TouchableOpacity
                key={d.phone}
                style={styles.demoBtn}
                disabled={loading}
                onPress={() => quickDemoLogin(d.phone, d.role)}
              >
                <View>
                  <Text style={styles.demoTitle}>{d.label}</Text>
                  <Text style={styles.muted}>
                    {d.subtitle} • {d.phone}
                  </Text>
                </View>
                <Text style={styles.demoGo}>Sign In →</Text>
              </TouchableOpacity>
            ))}
          </View>
        </>
      )}
      <View style={{ alignItems: 'center', gap: 6 }}>
        <Image source={require('../../assets/black-ninja.png')} style={{ width: 37, height: 40 }} accessible={false} />
        <Text style={styles.muted}>© 2026 Masked Group. All rights reserved.</Text>
      </View>
    </ScrollView>
  );
};

const styles = StyleSheet.create({
  container: { flex: 1, backgroundColor: colors.bg },
  content: { padding: 14, gap: 14 },
  card: {
    backgroundColor: colors.card, borderRadius: 12, padding: 16,
    borderWidth: 1, borderColor: colors.border, gap: 8,
  },
  sectionTitle: { fontSize: 16, fontWeight: '800', color: colors.primary },
  profileName: { fontSize: 18, fontWeight: '800', color: colors.text },
  muted: { fontSize: 12, color: colors.textMuted },
  userIdText: { fontSize: 11, color: colors.terracotta, fontFamily: 'monospace' },
  row: { flexDirection: 'row', gap: 8, alignItems: 'center', marginTop: 4 },
  label: { fontSize: 12, fontWeight: '700', color: colors.text, marginTop: 4 },
  input: {
    borderWidth: 1, borderColor: colors.border, borderRadius: 8,
    paddingHorizontal: 12, paddingVertical: 9, backgroundColor: colors.bg,
  },
  roleRow: { flexDirection: 'row', gap: 8, marginVertical: 4 },
  rolePill: {
    flex: 1, paddingVertical: 8, borderRadius: 8, alignItems: 'center',
    backgroundColor: colors.bg, borderWidth: 1, borderColor: colors.border,
  },
  rolePillActive: { backgroundColor: colors.primary, borderColor: colors.primary },
  roleText: { fontSize: 11, fontWeight: '800', color: colors.text },
  roleTextActive: { color: colors.white },
  btnRow: { flexDirection: 'row', gap: 8, marginTop: 6 },
  btnPrimary: {
    backgroundColor: colors.primary, paddingVertical: 12, paddingHorizontal: 16,
    borderRadius: 8, alignItems: 'center', marginTop: 4,
  },
  btnAccent: {
    backgroundColor: colors.accent, paddingVertical: 12, paddingHorizontal: 16,
    borderRadius: 8, alignItems: 'center', marginTop: 4,
  },
  btnDanger: {
    backgroundColor: colors.danger, paddingVertical: 11, borderRadius: 8,
    alignItems: 'center', marginTop: 8,
  },
  btnSmall: { backgroundColor: colors.primary, paddingHorizontal: 14, paddingVertical: 10, borderRadius: 8 },
  btnText: { color: colors.white, fontWeight: '700', fontSize: 13 },
  demoBtn: {
    flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center',
    padding: 12, borderRadius: 10, backgroundColor: colors.primarySoft, marginTop: 4,
  },
  demoTitle: { fontSize: 14, fontWeight: '800', color: colors.primary },
  demoGo: { fontSize: 13, fontWeight: '800', color: colors.primary },
});
