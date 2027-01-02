import Ionicons from '@expo/vector-icons/Ionicons';
import { Pressable, StyleSheet } from 'react-native';

import { IrbidbookButtonSizes, IrbidbookColors } from '../constants/theme';
import { useLanguage } from '../i18n/LanguageProvider';
import { useSound } from '../providers/sound-provider';

export function SoundToggle({ variant = 'brand' }: { variant?: 'brand' | 'paper' }) {
  const { soundOn, toggleSound } = useSound();
  const { t } = useLanguage();

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={t(soundOn ? 'common.soundOff' : 'common.soundOn')}
      onPress={toggleSound}
      style={[
        styles.button,
        variant === 'paper' && styles.paperButton,
        soundOn ? (variant === 'paper' ? styles.paperOn : styles.on) : styles.off,
      ]}
    >
      <Ionicons
        name={soundOn ? 'volume-high-outline' : 'volume-mute-outline'}
        size={19}
        color={soundOn
          ? variant === 'paper' ? IrbidbookColors.primaryPressed : IrbidbookColors.ink
          : IrbidbookColors.whiteDim}
      />
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: {
    width: IrbidbookButtonSizes.icon,
    height: IrbidbookButtonSizes.icon,
    alignItems: 'center',
    justifyContent: 'center',
    borderRadius: 18,
    borderWidth: 1,
  },
  on: {
    backgroundColor: IrbidbookColors.primary,
    borderColor: IrbidbookColors.whiteBorder,
  },
  paperButton: {
    backgroundColor: IrbidbookColors.whiteWash,
    borderColor: IrbidbookColors.whiteSubtle,
  },
  paperOn: {
    backgroundColor: IrbidbookColors.surface,
    borderColor: IrbidbookColors.whiteSubtle,
  },
  off: {
    backgroundColor: IrbidbookColors.whiteGlass,
    borderColor: IrbidbookColors.whiteBorder,
  },
});
