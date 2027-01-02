import { useState } from 'react';
import { StyleSheet, TextInput, View } from 'react-native';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookColors as C } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';
import { PROVIDER_BRANCH } from '@/features/provider/provider-config';

function toDateKey(value: string) {
  const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(value);
  if (!match) return null;
  const day = Number(match[1]);
  const month = Number(match[2]);
  const year = Number(match[3]);
  const date = new Date(year, month - 1, day);
  if (date.getFullYear() !== year || date.getMonth() !== month - 1 || date.getDate() !== day) return null;
  return `${year}-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}`;
}

function formatDigits(value: string) {
  const digits = value
    .replace(/[٠-٩]/g, (digit) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(digit)))
    .replace(/[۰-۹]/g, (digit) => String('۰۱۲۳۴۵۶۷۸۹'.indexOf(digit)))
    .replace(/\D/g, '')
    .slice(0, 8);
  if (digits.length <= 2) return digits;
  if (digits.length <= 4) return `${digits.slice(0, 2)}/${digits.slice(2)}`;
  return `${digits.slice(0, 2)}/${digits.slice(2, 4)}/${digits.slice(4)}`;
}

export function ProviderDateRangeFields() {
  const { language, isRTL } = useLanguage();
  const ar = language === 'ar';
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [errors, setErrors] = useState<{ from: string; to: string }>({ from: '', to: '' });
  const earliest = PROVIDER_BRANCH.assignedAt;
  const today = new Date();
  const latest = `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}-${String(today.getDate()).padStart(2, '0')}`;
  const validate = (value: string, kind: 'from' | 'to') => {
    if (!value) {
      setErrors((current) => ({ ...current, [kind]: ar ? 'أدخل التاريخ بهذا الحقل.' : 'Enter a date in this field.' }));
      return;
    }
    const dateKey = toDateKey(value);
    const fromKey = kind === 'to' && from ? toDateKey(from) : null;
    if (!dateKey) {
      setErrors((current) => ({ ...current, [kind]: ar ? 'التاريخ غير صحيح. استخدم يوم/شهر/سنة.' : 'Invalid date. Use DD/MM/YYYY.' }));
      return;
    }
    if (dateKey < earliest) {
      setErrors((current) => ({ ...current, [kind]: ar ? 'اختر تاريخًا يوافق تاريخ إضافة حساب الفرع أو يأتي بعده.' : 'Choose a date on or after the branch account was added.' }));
      return;
    }
    if (dateKey > latest) {
      setErrors((current) => ({ ...current, [kind]: ar ? 'لا يمكن اختيار تاريخ بعد اليوم.' : 'Choose a date no later than today.' }));
      return;
    }
    if (kind === 'to' && fromKey && dateKey < fromKey) {
      setErrors((current) => ({ ...current, to: ar ? 'تاريخ «إلى» لازم يكون نفس تاريخ البداية أو بعده.' : 'The end date must be the start date or later.' }));
      return;
    }
    if (kind === 'from' && to) {
      const toKey = toDateKey(to);
      if (toKey && toKey < dateKey) {
        setErrors((current) => ({ ...current, from: '', to: ar ? 'تاريخ «إلى» لازم يكون نفس تاريخ البداية أو بعده.' : 'The end date must be the start date or later.' }));
        return;
      }
    }
    setErrors((current) => ({ ...current, [kind]: '' }));
  };
  return <View style={styles.wrap}>
    <View style={styles.row}>
      <View style={styles.field}>
        <View style={[styles.controlRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><Text style={styles.label}>{ar ? 'من:' : 'From:'}</Text><TextInput value={from} onChangeText={(value) => { setFrom(formatDigits(value)); setErrors((current) => ({ ...current, from: '' })); }} onEndEditing={({ nativeEvent }) => validate(nativeEvent.text, 'from')} keyboardType="number-pad" maxLength={10} placeholder={ar ? 'يوم/شهر/سنة' : 'DD/MM/YYYY'} placeholderTextColor={C.inkSoft} style={[styles.input, errors.from && styles.inputError]} textAlign={isRTL ? 'right' : 'left'} /></View>
        {!!errors.from && <Text accessibilityRole="alert" style={[styles.error, { textAlign: isRTL ? 'right' : 'left' }]}>{errors.from}</Text>}
      </View>
      <View style={styles.field}>
        <View style={[styles.controlRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><Text style={styles.label}>{ar ? 'إلى:' : 'To:'}</Text><TextInput value={to} onChangeText={(value) => { setTo(formatDigits(value)); setErrors((current) => ({ ...current, to: '' })); }} onEndEditing={({ nativeEvent }) => validate(nativeEvent.text, 'to')} keyboardType="number-pad" maxLength={10} placeholder={ar ? 'يوم/شهر/سنة' : 'DD/MM/YYYY'} placeholderTextColor={C.inkSoft} style={[styles.input, errors.to && styles.inputError]} textAlign={isRTL ? 'right' : 'left'} /></View>
        {!!errors.to && <Text accessibilityRole="alert" style={[styles.error, { textAlign: isRTL ? 'right' : 'left' }]}>{errors.to}</Text>}
      </View>
    </View>
  </View>;
}

const styles = StyleSheet.create({ wrap: { marginBottom: 10 }, row: { gap: 9 }, field: { gap: 3 }, controlRow: { alignItems: 'center', gap: 8 }, label: { width: 42, color: C.inkSoft, fontSize: 11, fontWeight: '600' }, input: { flex: 1, minWidth: 0, minHeight: 36, paddingHorizontal: 9, borderWidth: 1, borderColor: C.border, borderRadius: 10, backgroundColor: C.surface, color: C.ink, fontSize: 10, writingDirection: 'ltr' }, inputError: { borderColor: C.clay }, error: { color: C.clay, fontSize: 10, lineHeight: 15 } });
