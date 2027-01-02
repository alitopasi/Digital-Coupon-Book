// Shared app-level types.

export type Page ='dashboard'|'login'|'admins'|'cities'|'categories'|'providers'|'books'|'vouchers'|'quotas'|'customers'|'orders'|'promos'|'reports'|'notifications'|'content'|'activity';
export type ModalKind ='city'|'category'|'merchant'|'book'|'voucher'|'promo'|null;

export type AdminAccount = {
  id: number | string;
  email: string;
  phone: string;
  password: string;
  role: string;
  status: 'نشط' | 'موقوف';
  createdAt: string;
  isPrimary?: boolean;
};
