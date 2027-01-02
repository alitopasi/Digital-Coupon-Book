import { useCallback, useState } from 'react';
import { CameraView, useCameraPermissions } from 'expo-camera';
import Ionicons from '@expo/vector-icons/Ionicons';
import { Pressable, StyleSheet, TextInput, View } from 'react-native';
import { useFocusEffect } from 'expo-router';
import { AppText as Text } from '@/components/app-text';
import { IrbidbookButtonSizes, IrbidbookColors as C, LayoutSpacing } from '@/constants/theme';
import { useLanguage } from '@/i18n/LanguageProvider';
import { ProviderScreenHeader } from '@/features/provider/components/provider-screen-header';
import { ProviderScanResult, type ProviderScanOutcome } from '@/features/provider/components/provider-scan-result';

export default function ProviderScanScreen() {
  const { language, isRTL } = useLanguage();
  const ar = language === 'ar';
  const [permission, requestPermission] = useCameraPermissions();
  const [manualCode, setManualCode] = useState('');
  const [scannedCode, setScannedCode] = useState('');
  const [outcome, setOutcome] = useState<ProviderScanOutcome | null>(null);
  const [cameraEnabled, setCameraEnabled] = useState(false);
  useFocusEffect(useCallback(() => () => {
    setCameraEnabled(false);
    setScannedCode('');
  }, []));
  const onScanned = useCallback(({ data }: { data: string }) => {
    setScannedCode(data);
    setOutcome({ status: 'service-unavailable' });
    setCameraEnabled(false);
  }, []);
  const startScanning = useCallback(async () => {
    if (permission?.granted) {
      setScannedCode('');
      setOutcome(null);
      setCameraEnabled(true);
      return;
    }
    const result = await requestPermission();
    if (result.granted) setCameraEnabled(true);
  }, [permission?.granted, requestPermission]);
  const labelStyle = { textAlign: isRTL ? 'right' as const : 'left' as const };
  return <View style={styles.safe}><View style={styles.page}>
    <ProviderScreenHeader title={ar ? 'مسح كوبون العميل' : 'Scan customer voucher'} />
    <Text style={[styles.sub, labelStyle]}>{ar ? 'وجّه الكاميرا نحو رمز QR لقراءة الكوبون.' : 'Point the camera at the QR code to read the voucher.'}</Text>
    {!scannedCode && cameraEnabled && <View style={styles.cameraFrame}>
      <CameraView style={StyleSheet.absoluteFill} facing="back" barcodeScannerSettings={{ barcodeTypes: ['qr'] }} onBarcodeScanned={onScanned} />
      <View pointerEvents="none" style={styles.scanTarget}><View style={styles.corner} /></View>
    </View>}
    {!scannedCode && !cameraEnabled && <Pressable onPress={startScanning} style={[styles.startScan, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}><Ionicons name="scan-outline" size={19} color={C.surface} /><Text style={styles.startScanText}>{ar ? 'ابدأ المسح' : 'Start scanning'}</Text></Pressable>}
    {!scannedCode && !cameraEnabled && permission && !permission.granted && permission.canAskAgain === false && <View style={styles.permissionMessage}>
      <Text style={[styles.permissionText, labelStyle]}>{ar ? 'إذن الكاميرا غير متاح. فعّله من إعدادات الجهاز.' : 'Camera access is unavailable. Enable it in device settings.'}</Text>
    </View>}
    {scannedCode && outcome ? <ProviderScanResult outcome={outcome} code={scannedCode} onRetry={() => { setScannedCode(''); setOutcome(null); setManualCode(''); }} /> : null}
    <View style={styles.divider}><View style={styles.line} /><Text style={styles.or}>{ar ? 'إذا لم يعمل المسح، أدخل الرمز يدويًا' : 'IF SCANNING FAILS, ENTER THE CODE MANUALLY'}</Text><View style={styles.line} /></View>
    <View style={[styles.manualRow, { flexDirection: isRTL ? 'row-reverse' : 'row' }]}>
      <View style={styles.inputWrap}>
        <TextInput value={manualCode} onChangeText={(value) => setManualCode(value.replace(/[^a-zA-Z0-9-]/g, '').slice(0, 32))} accessibilityLabel={ar ? 'رمز الاستخدام الظاهر للعميل' : 'Redemption code shown to the customer'} autoCapitalize="characters" autoCorrect={false} placeholder="" style={styles.input} textAlign="left" />
        {!manualCode && <Text pointerEvents="none" style={[styles.inputPlaceholder, { textAlign: isRTL ? 'right' : 'left' }]}>{ar ? 'أدخل الرمز الظاهر للعميل' : 'Enter the code shown to the customer'}</Text>}
      </View>
      <Pressable onPress={() => { const code = manualCode.trim(); setScannedCode(code); setOutcome({ status: 'service-unavailable' }); setCameraEnabled(false); }} disabled={!manualCode.trim()} style={[styles.submit, !manualCode.trim() && styles.disabled]}><Ionicons name={isRTL ? 'arrow-back' : 'arrow-forward'} size={18} color={C.surface} /></Pressable>
    </View>
  </View></View>;
}
const styles = StyleSheet.create({ safe: { flex: 1, backgroundColor: C.paper }, page: { flex: 1, paddingHorizontal: LayoutSpacing.page, paddingTop: LayoutSpacing.top }, sub: { marginTop: 5, color: C.inkSoft, fontSize: 12, lineHeight: 18 }, startScan: { minHeight: IrbidbookButtonSizes.standard, alignItems: 'center', justifyContent: 'center', gap: LayoutSpacing.item, marginTop: LayoutSpacing.group, borderRadius: 16, backgroundColor: C.primaryPressed }, startScanText: { color: C.surface, fontSize: 13, fontWeight: '700' }, permissionMessage: { marginTop: LayoutSpacing.item, padding: LayoutSpacing.control, borderRadius: 12, backgroundColor: C.primarySoft }, permissionText: { color: C.inkSoft, fontSize: 11 }, cameraFrame: { height: 250, marginTop: LayoutSpacing.group, overflow: 'hidden', alignItems: 'center', justifyContent: 'center', borderRadius: 18, backgroundColor: C.cameraSurface }, scanTarget: { width: 190, height: 190, borderWidth: 2, borderColor: C.inkOnDark, borderRadius: 18 }, corner: { flex: 1, margin: 10, borderWidth: 1, borderColor: C.primary, borderRadius: 12 }, codeCard: { marginTop: LayoutSpacing.group, padding: LayoutSpacing.compactCard, borderRadius: 16, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface }, codeLabel: { color: C.inkSoft, fontSize: 11 }, codeText: { marginTop: 3, color: C.ink, fontSize: 13, fontWeight: '700', textAlign: 'left', writingDirection: 'ltr' }, waitText: { marginTop: 7, color: C.inkSoft, fontSize: 11, lineHeight: 16 }, rescan: { minHeight: IrbidbookButtonSizes.compact, justifyContent: 'center', marginTop: 10 }, rescanText: { color: C.primaryPressed, fontSize: 12, fontWeight: '700' }, divider: { flexDirection: 'row', alignItems: 'center', gap: 10, marginTop: LayoutSpacing.section, marginBottom: LayoutSpacing.item + 3 }, line: { height: 1, flex: 1, backgroundColor: C.border }, or: { color: C.inkSoft, fontSize: 9, fontWeight: '800', textAlign: 'center' }, manualRow: { gap: 9 }, inputWrap: { flex: 1, minWidth: 0, position: 'relative', justifyContent: 'center' }, input: { minHeight: IrbidbookButtonSizes.standard, paddingHorizontal: 13, borderRadius: 16, borderWidth: 1, borderColor: C.border, backgroundColor: C.surface, color: C.ink, fontSize: 13, writingDirection: 'ltr' }, inputPlaceholder: { position: 'absolute', top: 14, left: 13, right: 13, color: C.inkSoft, fontSize: 13, lineHeight: 18 }, submit: { width: IrbidbookButtonSizes.standard, minHeight: IrbidbookButtonSizes.standard, alignItems: 'center', justifyContent: 'center', borderRadius: 16, backgroundColor: C.primaryPressed }, disabled: { opacity: 0.45 } });
