// Sidebar navigation entries and page <-> route mapping.
import type { IconName } from '../components/ui';
import type { Page } from './types';

export const routeForPage =(page:Page)=>page==='login'?'/login':`/${page}`;
export const pageForPath =(path:string):Page=>{const key=path.replace(/^\//,'').split('/')[0] as Page;return ['dashboard','login','admins','cities','categories','providers','books','vouchers','quotas','customers','orders','promos','reports','notifications','content','activity'].includes(key)?key:'login'};

export const nav:{id:Page;label:string;icon:IconName;group:string}[]=[{id:'dashboard',label:'لوحة المعلومات',icon:'grid',group:'الرئيسية'},{id:'admins',label:'إضافة أدمن',icon:'shield',group:'الإعدادات'},{id:'cities',label:'المدن',icon:'pin',group:'الإدارة'},{id:'categories',label:'التصنيفات',icon:'tag',group:'الإدارة'},{id:'providers',label:'التجار',icon:'store',group:'الإدارة'},{id:'books',label:'الكتب',icon:'book',group:'الكتالوج'},{id:'vouchers',label:'القسائم والعروض',icon:'ticket',group:'الكتالوج'},{id:'quotas',label:'الحصص',icon:'chart',group:'الكتالوج'},{id:'orders',label:'الطلبات والهدايا',icon:'cart',group:'المبيعات'},{id:'customers',label:'العملاء',icon:'users',group:'المبيعات'},{id:'promos',label:'أكواد الخصم',icon:'gift',group:'المبيعات'},{id:'reports',label:'التقارير',icon:'chart',group:'المتابعة'},{id:'notifications',label:'الإشعارات',icon:'bell',group:'المتابعة'},{id:'content',label:'محتوى التطبيق',icon:'book',group:'المتابعة'},{id:'activity',label:'سجل النشاط',icon:'clock',group:'المتابعة'}];
