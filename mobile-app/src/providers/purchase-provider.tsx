import {
  createContext,
  useCallback,
  useContext,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { useAuth } from './auth-provider';

export type CouponUse = {
  at: string;
  branch: { ar: string; en: string };
  staff: string;
  savedAmount?: number;
};

export type PurchasedVoucher = {
  key: string;
  voucherId: string;
  usesTotal: number;
  usesLeft: number;
  history: CouponUse[];
  tornAt: string | null;
};

export type VoucherDefinition = {
  voucherId: string;
  usesTotal: number;
};

export type Purchase = {
  id: string;
  bookId: string;
  title: string;
  amount: number;
  savedAmount?: number;
  boughtAt: string;
  expiresAt: string;
  giftTo?: string;
  giftClaimedAt?: string | null;
  buyerPhone?: string;
  senderName?: string;
  giftMessage?: string;
  paymentMethod: string;
  intent?: 'buy' | 'gift';
  discountCode?: string;
  vouchers: PurchasedVoucher[];
};

type NewPurchase = Omit<Purchase, 'vouchers'> & {
  vouchers: VoucherDefinition[];
};

type Ctx = {
  purchases: Purchase[];
  addPurchase: (purchase: NewPurchase) => void;
  deleteAccountPurchases: () => void;
  claimGift: (purchaseId: string) => void;
  redeemVoucher: (
    purchaseId: string,
    voucherKey: string,
    details?: Partial<CouponUse>,
  ) => void;
  tearVoucher: (purchaseId: string, voucherKey: string) => void;
};

const Context = createContext<Ctx | undefined>(undefined);

export function PurchaseProvider({ children }: { children: ReactNode }) {
  const [purchases, setPurchases] = useState<Purchase[]>([]);
  const { phone, name } = useAuth();

  const addPurchase = useCallback((purchase: NewPurchase) => {
    const created: Purchase = {
      ...purchase,
      buyerPhone: phone,
      senderName: name || undefined,
      vouchers: purchase.vouchers.map((voucher) => ({
        key: `${purchase.id}-${voucher.voucherId}`,
        voucherId: voucher.voucherId,
        usesTotal: voucher.usesTotal,
        usesLeft: voucher.usesTotal,
        history: [],
        tornAt: null,
      })),
    };
    setPurchases((current) =>
      current.some((item) => item.id === created.id)
        ? current
        : [created, ...current],
    );
  }, [phone, name]);

  const redeemVoucher = useCallback(
    (purchaseId: string, voucherKey: string, details?: Partial<CouponUse>) => {
      setPurchases((current) =>
        current.map((purchase) => {
          if (purchase.id !== purchaseId || Date.now() >= new Date(purchase.expiresAt).getTime()) {
            return purchase;
          }
          return {
            ...purchase,
            vouchers: purchase.vouchers.map((voucher) => {
              if (
                voucher.key !== voucherKey ||
                voucher.usesLeft <= 0 ||
                voucher.tornAt
              ) {
                return voucher;
              }
              return {
                ...voucher,
                usesLeft: voucher.usesLeft - 1,
                history: [
                  ...voucher.history,
                  {
                    at: details?.at ?? new Date().toISOString(),
                    branch: details?.branch ?? {
                      ar: 'الفرع الرئيسي',
                      en: 'Main branch',
                    },
                    staff: details?.staff ?? '',
                    savedAmount: details?.savedAmount,
                  },
                ],
              };
            }),
          };
        }),
      );
    },
    [],
  );

  const tearVoucher = useCallback((purchaseId: string, voucherKey: string) => {
    setPurchases((current) =>
      current.map((purchase) => {
        if (purchase.id !== purchaseId) return purchase;
        const expired = Date.now() >= new Date(purchase.expiresAt).getTime();
        return {
          ...purchase,
          vouchers: purchase.vouchers.map((voucher) => {
            if (
              voucher.key !== voucherKey ||
              voucher.tornAt ||
              (voucher.usesLeft > 0 && !expired)
            ) {
              return voucher;
            }
            return { ...voucher, tornAt: new Date().toISOString() };
          }),
        };
      }),
    );
  }, []);

  const claimGift = useCallback((purchaseId: string) => {
    setPurchases((current) => current.map((purchase) =>
      purchase.id === purchaseId &&
      purchase.intent === 'gift' &&
      purchase.giftTo === phone &&
      !purchase.giftClaimedAt
        ? { ...purchase, giftClaimedAt: new Date().toISOString() }
        : purchase,
    ));
  }, [phone]);

  const deleteAccountPurchases = useCallback(() => {
    setPurchases((current) => current.filter((purchase) =>
      purchase.buyerPhone !== phone && purchase.giftTo !== phone));
  }, [phone]);

  const visiblePurchases = useMemo(() => phone
    ? purchases.filter((purchase) => purchase.buyerPhone === phone || purchase.giftTo === phone)
      .map((purchase): Purchase => purchase.intent === 'gift' && purchase.giftTo === phone
        ? { ...purchase, intent: 'buy' } : purchase)
    : [], [phone, purchases]);
  const value = useMemo(
    () => ({ purchases: visiblePurchases, addPurchase, redeemVoucher, tearVoucher, deleteAccountPurchases, claimGift }),
    [visiblePurchases, addPurchase, redeemVoucher, tearVoucher, deleteAccountPurchases, claimGift],
  );

  return <Context.Provider value={value}>{children}</Context.Provider>;
}

export function usePurchases() {
  const value = useContext(Context);
  if (!value) throw new Error('usePurchases requires PurchaseProvider');
  return value;
}
