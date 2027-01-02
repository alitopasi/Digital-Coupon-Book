import Ionicons from '@expo/vector-icons/Ionicons';
import { router } from 'expo-router';
import { useState } from 'react';
import { Modal, Pressable, ScrollView, StyleSheet, TextInput, View } from 'react-native';
import { AppFont } from '@/constants/app-fonts';
import { AppText as Text } from '@/components/app-text';
import { SafeAreaView } from 'react-native-safe-area-context';
import { IrbidbookButtonSizes, IrbidbookColors as C } from '../../../constants/theme';
import { useLanguage } from '../../../i18n/LanguageProvider';
import { useAuth } from '../../../providers/auth-provider';
import { useSound } from '../../../providers/sound-provider';
import { usePurchases } from '../../../providers/purchase-provider';
import { isValidEmail, normalizePersonName } from '@/utils/input-format';
import { formatDate } from '@/utils/date-format';
import { isProviderAccount } from '@/features/provider/provider-config';

type IconName = React.ComponentProps<typeof Ionicons>['name'];

export default function ProfileScreen() {
  const { language, isRTL, toggleLanguage } = useLanguage();
  const { phone, name, email, updateProfile, deleteAccount, signOut } = useAuth();
  const [editing, setEditing] = useState(false);
  const [draftName, setDraftName] = useState('');
  const [draftEmail, setDraftEmail] = useState('');
  const [emailError, setEmailError] = useState(false);
  const [deleteAlertVisible, setDeleteAlertVisible] = useState(false);
  const { soundOn, toggleSound } = useSound();
  const { purchases, deleteAccountPurchases } = usePurchases();
  const ownedBooksCount = purchases.filter((purchase) => purchase.intent !== 'gift').length;
  const ar = language === 'ar';
  const text = (arText: string, enText: string) => ar ? arText : enText;
  const localPhone = phone.startsWith('+962') ? `0${phone.slice(4)}` : phone;
  const recentUses = purchases.flatMap((purchase) => purchase.vouchers.flatMap((voucher) =>
    voucher.history.map((use) => ({
      key: `${voucher.key}-${use.at}`,
      bookTitle: purchase.title,
      branch: ar ? use.branch.ar : use.branch.en,
      at: use.at,
    })),
  )).sort((a, b) => new Date(b.at).getTime() - new Date(a.at).getTime()).slice(0, 6);
  const usesCount = purchases.reduce((count, purchase) =>
    count + purchase.vouchers.reduce((voucherCount, voucher) => voucherCount + voucher.history.length, 0), 0);
  const totalSaved = purchases.reduce((sum, purchase) =>
    sum + purchase.vouchers.reduce(
      (voucherSum, voucher) => voucherSum + voucher.history.reduce(
        (useSum, use) => useSum + (use.savedAmount ?? 0),
        0,
      ),
      0,
    ),
  0);
  const tornCount = purchases.reduce((count, purchase) =>
    count + purchase.vouchers.filter((voucher) => !!voucher.tornAt).length, 0);
  const stats = [
    { label: text('استخدامات', 'Uses'), value: usesCount },
    { label: text('كوبونات ممزقة', 'Torn coupons'), value: tornCount },
    { label: text('كتب', 'Books'), value: ownedBooksCount },
  ];
  const formatSavings = (amount: number) =>
    `${new Intl.NumberFormat(ar ? 'ar-JO' : 'en-JO', {
      minimumFractionDigits: 3,
      maximumFractionDigits: 3,
    }).format(amount)} ${text('د.أ', 'JOD')}`;
  const editProfile = () => {
    setDraftName(name); setDraftEmail(email); setEmailError(false); setEditing(true);
  };
  const saveProfile = () => {
    if (draftEmail.trim() && !isValidEmail(draftEmail)) {
      setEmailError(true); return;
    }
    updateProfile(draftName.trim(), draftEmail.trim()); setEditing(false);
  };
  const confirmDelete = () => setDeleteAlertVisible(true);
  const deleteProfile = () => {
    setDeleteAlertVisible(false);
    deleteAccountPurchases();
    deleteAccount();
    router.replace('/tabs');
  };
  const setting = (icon: IconName, label: string, value: string, onPress: () => void, danger = false) => (
    <Pressable onPress={onPress} style={[styles.setting, rowDirection(isRTL)]}>
      <View style={[styles.settingIcon, danger && styles.dangerIcon]}>
        <Ionicons name={icon} size={18} color={danger ? C.clay : C.primaryPressed} />
      </View>
      <View style={styles.settingCopy}>
        <Text style={[styles.settingTitle, aligned(isRTL)]}>{label}</Text>
        <Text style={[styles.settingValue, aligned(isRTL)]}>{value}</Text>
      </View>
      <Ionicons name={isRTL ? 'chevron-back' : 'chevron-forward'} size={16} color={C.inkMuted} />
    </Pressable>
  );

  return (
    <SafeAreaView style={styles.safe} edges={['top']}>
      <View style={styles.stickyHeader}>
        <View style={[styles.topBar, rowDirection(isRTL)]}>
          <View style={styles.topText}>
            <Text style={[styles.topTitle, aligned(isRTL)]}>{text('حسابي', 'My profile')}</Text>
          </View>
          <Pressable accessibilityRole="button" onPress={toggleSound} style={styles.soundButton}>
            <Ionicons name={soundOn ? 'volume-high' : 'volume-mute'} size={20} color={C.white} />
          </Pressable>
        </View>
      </View>
      <ScrollView showsVerticalScrollIndicator={false} contentContainerStyle={styles.content}>

        <View style={[styles.identityCard, rowDirection(isRTL)]}>
          <View style={styles.avatar}><Ionicons name="person-outline" size={34} color={C.white} /></View>
          <View style={styles.identityText}>
            <Text style={[styles.name, aligned(isRTL)]}>{name || text('حساب العميل', 'Customer account')}</Text>
            <Text style={[styles.phone, aligned(isRTL)]}>{localPhone || '—'}</Text>
            {!!email && <Text style={[styles.phone, aligned(isRTL)]}>{email}</Text>}
            <Text style={[styles.customerBadge, aligned(isRTL)]}>{text('أوفرات إربد', 'Irbid Offers')}</Text>
          </View>
        </View>

        <View style={styles.savingsCard}>
          <View style={[styles.savingsTop, rowDirection(isRTL)]}>
            <View style={styles.savingsCopy}>
              <View style={[styles.savingsLabelRow, rowDirection(isRTL)]}>
                <Ionicons name="pricetag-outline" size={13} color={C.whiteMuted} />
                <Text style={styles.savingsLabel}>{text('عدّاد التوفير', 'Savings counter')}</Text>
              </View>
              <Text style={[styles.savingsAmount, aligned(isRTL)]}>{formatSavings(totalSaved)}</Text>
              <Text style={[styles.savingsNote, aligned(isRTL)]}>
                {text('إجمالي ما وفّرته من استخدام الكوبونات', 'Total savings from coupon redemptions')}
              </Text>
            </View>
            <Ionicons name="ticket-outline" size={46} color={C.whiteSubtle} />
          </View>
          <View style={[styles.statsRow, rowDirection(isRTL)]}>
            {stats.map((stat) => (
              <View key={stat.label} style={styles.statBox}>
                <Text style={styles.statNumber}>{stat.value}</Text>
                <Text style={styles.statLabel}>{stat.label}</Text>
              </View>
            ))}
          </View>
        </View>

        <View style={[styles.sectionHeader, rowDirection(isRTL)]}>
          <View style={[styles.sectionTitleRow, rowDirection(isRTL)]}>
            <Ionicons name="time-outline" size={18} color={C.clay} />
            <Text style={styles.sectionTitle}>{text('آخر الاستخدامات', 'Recent uses')}</Text>
          </View>
          <Pressable onPress={() => router.push('/tabs/books')}>
            <Text style={styles.booksLink}>{text('كتبي', 'My books')}</Text>
          </Pressable>
        </View>
        {recentUses.length === 0 ? (
          <View style={styles.noUsesCard}>
            <Text style={[styles.noUsesText, aligned(isRTL)]}>{text('لم تستخدم أي كوبون بعد.', 'No coupons used yet.')}</Text>
          </View>
        ) : (
          <View style={styles.recentList}>
            {recentUses.map((use) => (
              <View key={use.key} style={[styles.recentUseCard, rowDirection(isRTL)]}>
                <View style={styles.recentIcon}><Ionicons name="ticket-outline" size={17} color={C.primaryPressed} /></View>
                <View style={styles.recentCopy}>
                  <Text numberOfLines={1} style={[styles.recentTitle, aligned(isRTL)]}>{use.bookTitle}</Text>
                      <Text numberOfLines={1} style={[styles.recentMeta, aligned(isRTL)]}>{formatDate(use.at, language)} · {use.branch}</Text>
                </View>
              </View>
            ))}
          </View>
        )}

        <View style={styles.settingsList}>
          {!!phone && setting('person-outline', text('بيانات الحساب', 'Account details'), text('تعديل الاسم والبريد الإلكتروني', 'Edit name and email'), editProfile)}
          {!!phone && isProviderAccount(phone) && setting('storefront-outline', text('حساب المزود', 'Provider account'), text('التبديل إلى واجهة الفرع', 'Switch to branch workspace'), () => router.replace('/provider'))}
          {setting('globe-outline', text('اللغة', 'Language'), ar ? 'العربية (RTL)' : 'English (LTR)', toggleLanguage)}
          {setting(soundOn ? 'volume-high-outline' : 'volume-mute-outline', text('أصوات الورق', 'Paper sounds'), soundOn ? text('مفعّلة', 'On') : text('مطفأة', 'Off'), toggleSound)}
        </View>

        <Pressable accessibilityRole="button" onPress={() => { signOut(); router.replace('/tabs'); }} style={[styles.logoutButton, rowDirection(isRTL)]}>
          <Ionicons name="log-out-outline" size={17} color={C.inkSoft} />
          <Text style={styles.logoutText}>{text('تسجيل الخروج', 'Log out')}</Text>
        </Pressable>
        {!!phone && <Pressable accessibilityRole="button" onPress={confirmDelete} style={styles.logoutButton}>
          <Text style={[styles.logoutText, { color: C.clay }]}>{text('حذف الحساب', 'Delete account')}</Text>
        </Pressable>}
        <Modal visible={editing} transparent animationType="fade" onRequestClose={() => setEditing(false)}>
          <View style={styles.modalBackdrop}>
            <View style={styles.modalCard}>
              <Text style={[styles.name, aligned(isRTL)]}>{text('بيانات الحساب', 'Account details')}</Text>
              <Text style={[styles.settingTitle, aligned(isRTL)]}>{text('الاسم', 'Name')}</Text>
              <TextInput value={draftName} onChangeText={(value) => setDraftName(normalizePersonName(value))} accessibilityLabel={text('الاسم', 'Name')} autoComplete="name" autoCapitalize="words" autoCorrect={false} maxLength={80} style={[styles.editInput, aligned(isRTL)]} />
              <Text style={[styles.settingTitle, aligned(isRTL)]}>{text('البريد الإلكتروني', 'Email')}</Text>
              <TextInput value={draftEmail} onChangeText={(value) => { setDraftEmail(value.replace(/\s/g, '').slice(0, 254)); setEmailError(false); }} accessibilityLabel={text('البريد الإلكتروني', 'Email')} autoComplete="email" autoCapitalize="none" autoCorrect={false} keyboardType="email-address" maxLength={254} placeholder="name@example.com" textAlign="left" style={[styles.editInput, { writingDirection: 'ltr' }]} />
              {emailError && <Text style={[styles.emailError, aligned(isRTL)]}>{text('أدخل بريدًا إلكترونيًا صحيحًا، مثل name@example.com.', 'Enter a valid email address, such as name@example.com.')}</Text>}
              <Pressable onPress={saveProfile} style={styles.logoutButton}><Text style={styles.logoutText}>{text('حفظ', 'Save')}</Text></Pressable>
              <Pressable onPress={() => setEditing(false)} style={styles.logoutButton}><Text style={styles.logoutText}>{text('إلغاء', 'Cancel')}</Text></Pressable>
            </View>
          </View>
        </Modal>
        <Modal visible={deleteAlertVisible} transparent animationType="fade" onRequestClose={() => setDeleteAlertVisible(false)}>
          <View style={styles.alertBackdrop}>
            <View style={styles.alertCard}>
              <View style={styles.alertIcon}><Ionicons name="trash-outline" size={23} color={C.clay} /></View>
              <Text style={[styles.alertTitle, aligned(isRTL)]}>{text('حذف الحساب', 'Delete account')}</Text>
              <Text style={[styles.alertMessage, aligned(isRTL)]}>{text('هل تريد حذف بيانات الحساب من هذا الجهاز؟', 'Delete this account’s data from this device?')}</Text>
              <View style={[styles.alertActions, rowDirection(isRTL)]}>
                <Pressable accessibilityRole="button" onPress={() => setDeleteAlertVisible(false)} style={styles.alertCancel}>
                  <Text style={styles.alertCancelText}>{text('إلغاء', 'Cancel')}</Text>
                </Pressable>
                <Pressable accessibilityRole="button" onPress={deleteProfile} style={styles.alertDelete}>
                  <Text style={styles.alertDeleteText}>{text('حذف الحساب', 'Delete account')}</Text>
                </Pressable>
              </View>
            </View>
          </View>
        </Modal>
      </ScrollView>
    </SafeAreaView>
  );
}

const rowDirection = (rtl: boolean) => ({ flexDirection: (rtl ? 'row-reverse' : 'row') as 'row' | 'row-reverse' });
const aligned = (rtl: boolean) => ({ textAlign: (rtl ? 'right' : 'left') as 'right' | 'left' });
const styles = StyleSheet.create({
  modalBackdrop: { flex: 1, justifyContent: 'center', padding: 20, backgroundColor: C.overlay },
  modalCard: { padding: 20, gap: 9, borderRadius: 18, backgroundColor: C.surface },
  alertBackdrop: { flex: 1, alignItems: 'center', justifyContent: 'center', padding: 24, backgroundColor: C.overlay },
  alertCard: { width: '100%', maxWidth: 360, alignItems: 'center', padding: 22, borderWidth: 1, borderColor: C.borderSoft, borderRadius: 22, backgroundColor: C.surface },
  alertIcon: { width: 54, height: 54, alignItems: 'center', justifyContent: 'center', borderRadius: 18, backgroundColor: C.claySoft },
  alertTitle: { alignSelf: 'stretch', marginTop: 14, color: C.ink, fontSize: 17, fontWeight: '800' },
  alertMessage: { alignSelf: 'stretch', marginTop: 5, color: C.inkSoft, fontSize: 12, lineHeight: 18 },
  alertActions: { alignSelf: 'stretch', gap: 9, marginTop: 20 },
  alertCancel: { flex: 1, minHeight: IrbidbookButtonSizes.standard, alignItems: 'center', justifyContent: 'center', borderRadius: 14, backgroundColor: C.paper },
  alertCancelText: { color: C.inkSoft, fontSize: 12, fontWeight: '700' },
  alertDelete: { flex: 1, minHeight: IrbidbookButtonSizes.standard, alignItems: 'center', justifyContent: 'center', borderRadius: 14, backgroundColor: C.clay },
  alertDeleteText: { color: C.white, fontSize: 12, fontWeight: '800' },
  editInput: { minHeight: 44, borderWidth: 1, borderColor: C.border, borderRadius: 10, paddingHorizontal: 12, color: C.ink, fontFamily: AppFont.regular },
  emailError: { color: C.clay, fontSize: 11, lineHeight: 16 },
  safe: { flex: 1, backgroundColor: C.paper },
  content: { paddingHorizontal: 16, paddingBottom: 20 },
  stickyHeader:{paddingHorizontal:16,backgroundColor:C.paper,elevation:3,zIndex:2},
  topBar: { minHeight: 72, paddingHorizontal: 4, alignItems: 'center', justifyContent: 'space-between', borderBottomWidth: 1, borderBottomColor: C.borderCard },
  topText: { flex: 1 },
  topTitle: { color: C.ink, fontSize: 20, fontWeight: '900' },
  soundButton: { width: IrbidbookButtonSizes.icon, height: IrbidbookButtonSizes.icon, borderRadius: 20, alignItems: 'center', justifyContent: 'center', backgroundColor: C.olive },
  identityCard: { minHeight: 124, marginTop: 28, marginBottom: 20, padding: 18, alignItems: 'center', gap: 14, borderRadius: 18, backgroundColor: C.surface },
  avatar: { width: 82, height: 82, borderRadius: 42, alignItems: 'center', justifyContent: 'center', backgroundColor: C.olive },
  identityText: { flex: 1 },
  name: { color: C.ink, fontSize: 17, fontWeight: '900' },
  phone: { marginTop: 3, color: C.inkMuted, fontSize: 11, writingDirection: 'ltr' },
  customerBadge: { marginTop: 5, overflow: 'hidden', paddingHorizontal: 8, paddingVertical: 3, borderRadius: 12, backgroundColor: C.primarySoft, color: C.primaryPressed, fontSize: 9, fontWeight: '700' },
  savingsCard: { marginTop: 0, minHeight: 196, padding: 18, borderRadius: 18, backgroundColor: C.olive },
  savingsTop: { alignItems: 'center', justifyContent: 'space-between' },
  savingsCopy: { flex: 1 },
  savingsLabelRow: { alignItems: 'center', gap: 4 },
  savingsLabel: { color: C.whiteMuted, fontSize: 10 },
  savingsAmount: { marginTop: 2, color: C.white, fontSize: 34, fontWeight: '900' },
  savingsNote: { marginTop: 2, color: C.whiteDim, fontSize: 10 },
  statsRow: { flexDirection: 'row', gap: 8, marginTop: 14 },
  statBox: { flex: 1, minHeight: 60, alignItems: 'center', justifyContent: 'center', borderRadius: 15, backgroundColor: C.whiteWash },
  statNumber: { color: C.white, fontSize: 16, fontWeight: '800' },
  statLabel: { marginTop: 2, color: C.whiteMuted, fontSize: 9 },
  sectionHeader: { marginTop: 20, marginBottom: 9, alignItems: 'center', justifyContent: 'space-between' },
  sectionTitleRow: { alignItems: 'center', gap: 6 },
  sectionTitle: { color: C.ink, fontSize: 14, fontWeight: '800' },
  booksLink: { color: C.primaryPressed, fontSize: 10 },
  noUsesCard: { minHeight: 52, justifyContent: 'center', paddingHorizontal: 14, borderRadius: 15, backgroundColor: C.surface },
  noUsesText: { color: C.inkMuted, fontSize: 11 },
  recentList: { gap: 8 },
  recentUseCard: { minHeight: 58, alignItems: 'center', gap: 10, paddingHorizontal: 11, paddingVertical: 9, borderRadius: 15, backgroundColor: C.surface },
  recentIcon: { width: 34, height: 34, alignItems: 'center', justifyContent: 'center', borderRadius: 17, backgroundColor: C.primarySoft },
  recentCopy: { flex: 1 },
  recentTitle: { color: C.ink, fontSize: 11, fontWeight: '700' },
  recentMeta: { marginTop: 3, color: C.inkSoft, fontSize: 9 },
  settingsList: { marginTop: 18, gap: 9 },
  setting: { minHeight: 78, alignItems: 'center', gap: 11, paddingHorizontal: 13, borderRadius: 20, borderWidth: 1, borderColor: C.borderCard, backgroundColor: C.surface },
  settingIcon: { width: 46, height: 46, borderRadius: 24, alignItems: 'center', justifyContent: 'center', backgroundColor: C.primarySoft },
  dangerIcon: { backgroundColor: C.claySoft },
  settingCopy: { flex: 1 },
  settingTitle: { color: C.ink, fontSize: 12, fontWeight: '700' },
  settingValue: { marginTop: 2, color: C.inkMuted, fontSize: 10 },
  logoutButton: { minHeight: IrbidbookButtonSizes.standard, marginTop: 16, flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: 8, borderRadius: 16, borderWidth: 1, borderColor: C.borderCard, backgroundColor: C.whiteMuted },
  logoutText: { color: C.inkSoft, fontSize: 12, fontWeight: '700' },
  footerNote: { marginTop: 14, marginHorizontal: 8, paddingBottom: 8, color: C.inkMuted, textAlign: 'center', fontSize: 9, lineHeight: 15 },
});
