/**
 * Irbidbook app theme
 * Shared light/dark colors, brand palette, fonts, and spacing.
 */

import '@/global.css';

import { Platform } from 'react-native';

export const IrbidbookColors = {
  paper: '#F5F4F0',
  surface: '#FFFEFA',
  white: '#FFFFFF',
  surfaceWarm: '#EEE8D6',
  field: '#F2F1ED',
  cameraSurface: '#222A28',
  applePay: '#050505',

  ink: '#202B2C',
  inkSoft: '#5D6968',
  inkMuted: '#A5A49E',
  inkFaint: 'rgba(32,43,44,0.48)',
  inkPlaceholder: 'rgba(32,43,44,0.35)',
  inkDisabled: 'rgba(32,43,44,0.28)',

  // Brand yellow/gold from the approved visual direction.
  primary: '#C9A227',
  primaryPressed: '#A98216',
  primarySoft: '#F3EBD0',
  olive: '#8D670D',
  oliveDeep: '#5C4818',

  border: '#D8D8CF',
  borderSoft: 'rgba(32,43,44,0.08)',
  borderCard: '#E7E5DE',
  inkOnDark: '#FFF9E9',
  whiteMuted: 'rgba(255,255,255,0.72)',
  whiteStrong: 'rgba(255,255,255,0.82)',
  whiteSubtle: 'rgba(255,255,255,0.16)',
  whiteSoft: 'rgba(255,255,255,0.68)',
  whiteDim: 'rgba(255,255,255,0.62)',
  whiteFaint: 'rgba(255,255,255,0.78)',
  whiteBorder: 'rgba(255,255,255,0.28)',
  whitePlaceholder: 'rgba(255,255,255,0.38)',
  whiteGlass: 'rgba(255,255,255,0.14)',
  whiteWash: 'rgba(255,255,255,0.08)',
  inkSoftOverlay: 'rgba(32,43,44,0.15)',
  inkLowOverlay: 'rgba(32,43,44,0.06)',
  inkOverlay: 'rgba(32,43,44,0.45)',
  heroOverlay: 'rgba(48,38,12,0.72)',
  darkShade: 'rgba(0,0,0,0.16)',
  darkShadeStrong: 'rgba(0,0,0,0.20)',
  deepTeal: '#315450',
  positiveDot: '#C5E3A2',
  shadow: '#30270F',
  success: '#42734A',
  clay: '#A8624D',
  claySoft: '#F0E4DD',
  errorOnDark: '#FFC2B2',

  overlay: 'rgba(32, 43, 44, 0.56)',
} as const;

export const IrbidbookButtonSizes = {
  compact: 40,
  standard: 48,
  icon: 40,
} as const;

export const BookCoverColors = {
  irbid: '#806018',
  restaurants: '#874A35',
  winter: '#485362',
  outings: '#8A681B',
  lifestyle: '#71634E',
} as const;

export const NotebookColors = {
  paper: {
    cream: '#FDF9EF',
    warm: '#FFF8E8',
    pale: '#FBF6E9',
    parchment: '#F5ECD8',
    layer: '#E9DCC4',
    fold: '#E6DAC2',
    tan: '#EADBBD',
    edge: '#D0BF95',
  },
  binding: {
    deepOlive: '#58420F',
    shadowOlive: '#30250C',
  },
  accents: {
    goldSpine: '#D9AD35',
    blackShadow: '#000000',
  },
  alpha: {
    black22: 'rgba(0,0,0,0.22)',
    darkOlive25: 'rgba(59,46,18,0.25)',
    darkOlive75: 'rgba(61,48,19,0.75)',
    warmOlive52: 'rgba(20,18,12,0.52)',
    white03: 'rgba(255,255,255,0.03)',
    white08: 'rgba(255,255,255,0.08)',
    white09: 'rgba(255,255,255,0.09)',
    white10: 'rgba(255,255,255,0.10)',
    white12: 'rgba(255,255,255,0.12)',
    white15: 'rgba(255,255,255,0.15)',
    white25: 'rgba(255,255,255,0.25)',
    white43: 'rgba(255,255,255,0.43)',
    white46: 'rgba(255,255,255,0.46)',
    white48: 'rgba(255,255,255,0.48)',
    white58: 'rgba(255,255,255,0.58)',
    white82: 'rgba(255,255,255,0.82)',
    white86: 'rgba(255,255,255,0.86)',
    white92: 'rgba(255,255,255,0.92)',
    paper10: 'rgba(245,244,240,0.10)',
    paper15: 'rgba(245,244,240,0.15)',
    paper20: 'rgba(245,244,240,0.20)',
    paper30: 'rgba(245,244,240,0.30)',
    paper40: 'rgba(245,244,240,0.40)',
    paper55: 'rgba(245,244,240,0.55)',
    paper60: 'rgba(245,244,240,0.60)',
    paper80: 'rgba(245,244,240,0.80)',
    paper95: 'rgba(245,244,240,0.95)',
    ink05: 'rgba(32,43,44,0.05)',
    ink10: 'rgba(32,43,44,0.10)',
    ink15: 'rgba(32,43,44,0.15)',
    ink20: 'rgba(32,43,44,0.20)',
    ink40: 'rgba(32,43,44,0.40)',
    ink48: 'rgba(32,43,44,0.48)',
    ink50: 'rgba(32,43,44,0.50)',
    ink55: 'rgba(32,43,44,0.55)',
    ink72: 'rgba(32,43,44,0.72)',
    warmInk08: 'rgba(38,43,44,0.08)',
    warmInk22: 'rgba(38,43,44,0.22)',
    warmInk42: 'rgba(38,43,44,0.42)',
    warmInk50: 'rgba(38,43,44,0.50)',
    teal08: 'rgba(49,84,80,0.08)',
    teal48: 'rgba(49,84,80,0.48)',
    olive68: 'rgba(138,104,27,0.68)',
    sepia20: 'rgba(151,120,70,0.2)',
    sepia22: 'rgba(151,120,70,0.22)',
    sepia48: 'rgba(151,120,70,0.48)',
    sepia36: 'rgba(154,130,92,0.36)',
    clay45: 'rgba(168,98,77,0.45)',
    clay55: 'rgba(168,98,77,0.55)',
    gold65: 'rgba(177,138,36,0.65)',
    parchment60: 'rgba(188,167,125,0.6)',
    edge38: 'rgba(221,198,151,0.38)',
    fold34: 'rgba(224,203,163,0.34)',
    cream82: 'rgba(251,246,233,0.82)',
  },
} as const;

export const Colors = {
  light: {
    text: IrbidbookColors.ink,
    background: IrbidbookColors.paper,
    backgroundElement: IrbidbookColors.surface,
    backgroundSelected: IrbidbookColors.primarySoft,
    textSecondary: IrbidbookColors.inkSoft,
  },
  dark: {
    text: '#F5F4F0',
    background: '#20201C',
    backgroundElement: '#2B2A25',
    backgroundSelected: '#40391F',
    textSecondary: '#C5C1B5',
  },
} as const;

export type ThemeColor = keyof typeof Colors.light & keyof typeof Colors.dark;

export const Fonts = Platform.select({
  ios: {
    sans: 'system-ui',
    serif: 'ui-serif',
    rounded: 'ui-rounded',
    mono: 'ui-monospace',
  },
  default: {
    sans: 'normal',
    serif: 'serif',
    rounded: 'normal',
    mono: 'monospace',
  },
  web: {
    sans: 'var(--font-display)',
    serif: 'var(--font-serif)',
    rounded: 'var(--font-rounded)',
    mono: 'var(--font-mono)',
  },
});

export const Spacing = {
  half: 2,
  one: 4,
  two: 8,
  three: 16,
  four: 24,
  five: 32,
  six: 64,
} as const;

export const LayoutSpacing = {
  page: 16,
  top: 16,
  bottom: 24,
  section: 20,
  card: 16,
  compactCard: 14,
  group: 12,
  control: 10,
  item: 8,
  inset: 12,
  tight: 4,
} as const;

export const BottomTabInset = Platform.select({
  ios: 50,
  android: 80,
}) ?? 0;

export const MaxContentWidth = 800;
