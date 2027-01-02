export type Merchant = { id: number; name: string; logo: string; category: string; contact: string; phone: string; hours: string; address: string; mapLink: string; status: 'نشط' | 'موقوف'; quota: number; sold: number };
export type Category = { id: number; name: string; icon: string; iconImage?: string; merchants: number; status?: 'نشط'|'موقوف' };
export type City = { id: number; name: string; status: string };
export type Book = { id: number; name: string; cover: string; description: string; city: string; price: number; validityMonths: number; saleStart: string; saleEnd: string; status: 'مسودة'|'منشور'|'نفد'; voucherIds: number[] };
export type Voucher = { id: number; bookId: number; title: string; description: string; merchantId: number; type: string; faceValue: number; usageLimit: number; quota: number; terms: string; order: number; logo: string; background: string; offerImage: string };
export type Customer = { id: number; name: string; phone: string; books: number; uses: number; gifts: number; joined: string; status: 'نشط'|'محظور'; details?: { books: string[]; vouchers: string[]; uses: string[]; gifts: string[] } };
export type Order = { id: string; customer: string; book: string; amount: number; date: string; paymentStatus: string; reference: string; method: string; recipient: string; claimStatus: string; issue: boolean; reversed: boolean; voucherId?: number; merchant?: string };
export type Promo = { id: number; code: string; type: string; value: number; start: string; end: string; totalLimit: number; perCustomer: number; books: string[]; uses: number; discount: number; status: string };
export type Activity = { id: number; action: string; entity: string; user: string; time: string };
export const demoCities: City[] = [{id:1,name:'إربد',status:'نشطة'}];
export const demoCategories: Category[] = [
 {id:1,name:'مطاعم ومقاهي',icon:'coffee',merchants:18,status:'نشط'},{id:2,name:'أزياء',icon:'shirt',merchants:12,status:'نشط'},{id:3,name:'صحة وجمال',icon:'heart',merchants:9,status:'نشط'},{id:4,name:'متاجر',icon:'bag',merchants:14,status:'نشط'},{id:5,name:'ترفيه',icon:'sparkles',merchants:7,status:'نشط'}
];
export const demoMerchants: Merchant[] = [
 {id:1,name:'محمصة البن الشمالي',logo:'',category:'مطاعم ومقاهي',contact:'ليان العزام',phone:'079 123 4567',hours:'09:00 ص – 11:00 م',address:'شارع الجامعة، إربد',mapLink:'32.5354, 35.8515',status:'نشط',quota:500,sold:412},
 {id:2,name:'دار الأناقة',logo:'',category:'أزياء',contact:'عمر بني ياسين',phone:'078 234 5678',hours:'10:00 ص – 10:00 م',address:'شارع وصفي التل، إربد',mapLink:'',status:'نشط',quota:350,sold:224},
 {id:3,name:'عيادات الحياة',logo:'',category:'صحة وجمال',contact:'سارة الشريدة',phone:'077 345 6789',hours:'08:00 ص – 08:00 م',address:'شارع الملك عبدالله، إربد',mapLink:'',status:'موقوف',quota:200,sold:200},
 {id:4,name:'مكتبة الورّاق',logo:'',category:'متاجر',contact:'فادي الخطيب',phone:'079 456 7890',hours:'09:00 ص – 09:00 م',address:'شارع فلسطين، إربد',mapLink:'',status:'نشط',quota:250,sold:95}
];
export const demoBooks: Book[] = [
 {id:1,name:'كتاب إربد الصيفي',cover:'',description:'أفضل عروض إربد لفصل الصيف',city:'إربد',price:7,validityMonths:6,saleStart:'2026-05-01',saleEnd:'2026-06-30',status:'منشور',voucherIds:[1,2]},
 {id:2,name:'كتاب إربد الربيعي',cover:'',description:'عروض مختارة لفصل الربيع',city:'إربد',price:5,validityMonths:6,saleStart:'2026-03-01',saleEnd:'2026-04-30',status:'منشور',voucherIds:[3]},
 {id:3,name:'كتاب إربد الشتوي',cover:'',description:'مسودة موسم الشتاء',city:'إربد',price:7,validityMonths:6,saleStart:'2026-11-01',saleEnd:'2026-12-31',status:'مسودة',voucherIds:[]}
];
export const demoVouchers: Voucher[] = [
 {id:1,bookId:1,title:'خصم 20٪ على المشروبات',description:'خصم على جميع المشروبات الساخنة والباردة',merchantId:1,type:'نسبة مئوية',faceValue:3,usageLimit:2,quota:500,terms:'لا يشمل العروض الأخرى',order:1,logo:'',background:'',offerImage:''},
 {id:2,bookId:1,title:'خصم 15٪ على التشكيلة الجديدة',description:'خصم على منتجات الموسم الجديد',merchantId:2,type:'نسبة مئوية',faceValue:8,usageLimit:1,quota:350,terms:'صالحة في المتجر',order:2,logo:'',background:'',offerImage:''},
 {id:3,bookId:2,title:'فحص واستشارة مجانية',description:'موعد واحد لكل قسيمة',merchantId:3,type:'عنصر مجاني',faceValue:12,usageLimit:1,quota:200,terms:'بحجز مسبق',order:1,logo:'',background:'',offerImage:''}
];
export const demoCustomers: Customer[] = [
 {id:1,name:'نور الحسن',phone:'079 ••• 2401',books:3,uses:8,gifts:1,joined:'12 مايو 2026',status:'نشط',details:{books:['كتاب إربد الصيفي · مشتَرى 12 مايو','كتاب إربد الربيعي · مشتَرى 03 أبريل','كتاب إربد الشتوي · مشتَرى 14 نوفمبر'],vouchers:['خصم 20٪ على المشروبات','خصم 15٪ على التشكيلة الجديدة'],uses:['IB-2084 · قسيمة مشروبات · 09 يونيو','استخدامان آخران في يونيو'],gifts:['أهدت كتاب إربد الصيفي إلى هبة الشبول · لم تُطالب']}},
 {id:2,name:'محمد عبيدات',phone:'078 ••• 1894',books:2,uses:5,gifts:0,joined:'08 مايو 2026',status:'نشط',details:{books:['كتاب إربد الصيفي · مشتَرى 08 مايو','كتاب إربد الربيعي · مشتَرى 03 أبريل'],vouchers:['خصم 20٪ على المشروبات'],uses:['5 استخدامات في المتاجر المرتبطة بالكتب'],gifts:[]}},
 {id:3,name:'رند الشبول',phone:'077 ••• 6720',books:1,uses:2,gifts:1,joined:'02 مايو 2026',status:'نشط',details:{books:['كتاب إربد الصيفي · مشتَرى 02 مايو'],vouchers:['فحص واستشارة مجانية'],uses:['استخدامان في 08 يونيو'],gifts:['استلمت كتابًا من نور الحسن · لم تُطالب']}},
 {id:4,name:'يزن العمري',phone:'079 ••• 5019',books:0,uses:0,gifts:0,joined:'29 أبريل 2026',status:'محظور',details:{books:[],vouchers:[],uses:[],gifts:[]}}
];
export const demoOrders: Order[] = [
 {id:'IB-2084',customer:'نور الحسن',book:'كتاب إربد الصيفي',amount:7,date:'2026-06-09 10:32',paymentStatus:'مدفوع',reference:'pi_demo_2084',method:'بطاقة',recipient:'—',claimStatus:'—',issue:false,reversed:false,voucherId:1,merchant:'محمصة البن الشمالي'},
 {id:'IB-2083',customer:'محمد عبيدات',book:'كتاب إربد الصيفي',amount:5,date:'2026-06-09 09:18',paymentStatus:'مدفوع',reference:'pi_demo_2083',method:'Apple Pay',recipient:'—',claimStatus:'—',issue:false,reversed:false,voucherId:2,merchant:'دار الأناقة'},
 {id:'IB-2082',customer:'رند الشبول',book:'كتاب إربد',amount:7,date:'2026-06-08 20:44',paymentStatus:'مدفوع',reference:'pi_demo_2082',method:'بطاقة',recipient:'هبة الشبول',claimStatus:'لم تُطالب',issue:false,reversed:false,voucherId:3,merchant:'عيادات الحياة'},
 {id:'IB-2081',customer:'يزن العمري',book:'كتاب إربد الربيعي',amount:5,date:'2026-06-08 18:21',paymentStatus:'فشل',reference:'pi_demo_2081',method:'بطاقة',recipient:'—',claimStatus:'—',issue:true,reversed:false,voucherId:3,merchant:'عيادات الحياة'}
];
export const demoPromos: Promo[] = [
 {id:1,code:'IRBID10',type:'نسبة مئوية',value:10,start:'2026-05-01',end:'2026-12-31',totalLimit:500,perCustomer:1,books:['كل الكتب'],uses:128,discount:89,status:'نشط'},
 {id:2,code:'WELCOME2',type:'مبلغ ثابت',value:2,start:'2026-06-01',end:'2026-08-31',totalLimit:200,perCustomer:1,books:['كتاب إربد الصيفي'],uses:42,discount:84,status:'نشط'}
];
export const demoActivity: Activity[] = [
 {id:1,action:'بيع كتاب',entity:'IB-2084 · كتاب إربد الصيفي',user:'مدير النظام',time:'اليوم، 10:32 ص'},
 {id:2,action:'استخدام قسيمة',entity:'خصم 20٪ · محمصة البن الشمالي',user:'أحمد الخطيب',time:'اليوم، 09:54 ص'},
 {id:3,action:'تحديث تاجر',entity:'دار الأناقة · تحديث ساعات العمل',user:'مدير النظام',time:'أمس، 04:17 م'},
 {id:4,action:'هدية مرسلة',entity:'كتاب إربد · هبة الشبول',user:'النظام',time:'أمس، 08:44 م'}
];
export const demoBanners = ['عروض الصيف في إربد','اكتشف عروض منطقتك'];
export const demoFaqs = ['كيف أستخدم القسيمة؟','هل يمكن إهداء كتاب العروض؟','ما مدة صلاحية الكتاب؟'];
