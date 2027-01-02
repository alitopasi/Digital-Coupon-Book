const ARABIC_DIGITS = '٠١٢٣٤٥٦٧٨٩';
const PERSIAN_DIGITS = '۰۱۲۳۴۵۶۷۸۹';

function latinizeDigits(value: string) {
  return value
    .replace(/[٠-٩]/g, (digit) => String(ARABIC_DIGITS.indexOf(digit)))
    .replace(/[۰-۹]/g, (digit) => String(PERSIAN_DIGITS.indexOf(digit)));
}

export function normalizePersonName(value: string) {
  return value
    .replace(/[^A-Za-z\u00C0-\u024F\u1E00-\u1EFF\u0621-\u064A\u064B-\u065F\u066E-\u06D3\u06FA-\u06FC\u0750-\u077F\u08A0-\u08FF\s.'’\-]/g, '')
    .replace(/\s+/g, ' ')
    .slice(0, 80);
}

export function normalizePromoCode(value: string) {
  return latinizeDigits(value)
    .toUpperCase()
    .replace(/[^A-Z0-9_\-\u0621-\u064A\u066E-\u06D3\u06FA-\u06FC\u0750-\u077F\u08A0-\u08FF]/g, '')
    .slice(0, 32);
}

export function isValidEmail(value: string) {
  const email = value.trim();
  if (email.length > 254) return false;
  return /^[A-Z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Z0-9](?:[A-Z0-9-]{0,61}[A-Z0-9])?(?:\.[A-Z0-9](?:[A-Z0-9-]{0,61}[A-Z0-9])?)+$/i.test(email);
}
