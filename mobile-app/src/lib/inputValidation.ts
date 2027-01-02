export const digitsOnly = (value: string) => value.replace(/[^0-9]/g, '');

export const isJordanianMobile = (value: string) => /^07[789][0-9]{7}$/.test(digitsOnly(value));
