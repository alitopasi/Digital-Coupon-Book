import { createContext, useContext } from 'react';
import { ar } from './ar';
import { en, reportEnglish } from './en';

export { ar } from './ar';
export { en, reportEnglish } from './en';

export type Language = 'ar' | 'en';

export const dictionaries: Record<Language, Record<string, string>> = { ar, en };

export function translateText(value: string, language: Language): string {
  if (language === 'ar') return ar[value] ?? value;
  return toEnglish(value);
}

export const toEnglish =(value:string)=>{if(en[value])return en[value];const tpl=(re:RegExp,fn:(m:RegExpExecArray)=>string)=>{const m=re.exec(value);if(m)return fn(m)};let hit=tpl(/^حذف التصنيف «(.+)»؟$/,m=>`Delete category “${m[1]}”?`);if(hit)return hit;hit=tpl(/^هل تريد حذف التاجر «(.+)» والقسائم المرتبطة به؟$/,m=>`Delete merchant “${m[1]}” and its linked vouchers?`);if(hit)return hit;hit=tpl(/^هل تريد حذف الكتاب «(.+)» وقسائمه المرتبطة؟$/,m=>`Delete book “${m[1]}” and its linked vouchers?`);if(hit)return hit;hit=tpl(/^تم تنزيل تقرير (.+) بصيغة إكسل$/,m=>`The ${reportEnglish[m[1]]||m[1]} report was downloaded as Excel`);if(hit)return hit;hit=tpl(/^تم تنزيل تقرير (.+) بصيغة CSV$/,m=>`The ${reportEnglish[m[1]]||m[1]} report was downloaded as CSV`);if(hit)return hit;hit=tpl(/^استخدام القسيمة المرتبط (.+): (.+)$/,m=>`Voucher use linked to ${m[1]}: ${m[2]}`);if(hit)return hit;hit=tpl(/^القسيمة: (.+)\nسبب عكس الاستخدام \(إلزامي\):$/,m=>`Voucher: ${m[1]}\nReason for reversing the use (required):`);if(hit)return hit;hit=tpl(/^تم إرسال رمز التحقق إلى رقم الهاتف (.+) \(تجريبي: (.+)\)$/,m=>`Verification code sent to phone ${m[1]} (demo: ${m[2]})`);if(hit)return hit;hit=tpl(/^تم التحقق من بيانات الحساب\. أدخل رمز التحقق المرسل إلى هاتف المدير \(تجريبي: (.+)\)$/,m=>`Account verified. Enter the code sent to the admin phone (demo: ${m[1]})`);if(hit)return hit;hit=tpl(/^(.+) — نسخة$/,m=>`${m[1]} — copy`);if(hit)return hit;let result=value;result=result.replace(/^تنزيل (.+) إكسل$/,(_,type)=>`Download ${reportEnglish[type]||type} Excel`);result=result.replace(/^تم تنزيل تقرير (.+) بصيغة إكسل$/,(_,type)=>`The ${reportEnglish[type]||type} report was downloaded as Excel`);result=result.replace(/^تم تنزيل تقرير (.+) بصيغة CSV$/,(_,type)=>`The ${reportEnglish[type]||type} report was downloaded as CSV`);result=result.replace(/(\d+)\s+طلبات/g,'$1 orders').replace(/من (\d+) حصة/g,'of $1 quota').replace(/(\d+) من (\d+) طلب/g,'$1 of $2 orders').replace(/(\d+) نتيجة مطابقة/g,'$1 matching results').replace(/(\d+) أشهر من الشراء/g,'$1 months from purchase').replace(/الصلاحية من (.+) إلى (.+)/g,'Valid from $1 to $2').replace(/تنبيه عند 80٪ ونفاد الحصة عند 100٪/g,'Alert at 80% and sold out at 100%');return en[result]||result};

const englishOriginals=new WeakMap<Text,string>();
const englishOptionOriginals=new WeakMap<HTMLOptionElement,string>();
const englishAttributeOriginals=new WeakMap<HTMLElement,Map<string,string>>();
function originalFor(current:string,cached:string|undefined):string {
  if(cached===undefined||current===cached||current===toEnglish(cached)) return cached??current;
  // React reused a DOM node for new source text. Replace the stale cached source.
  return current;
}
export function translateVisibleText(root:HTMLElement,english:boolean){
 const walker=document.createTreeWalker(root,NodeFilter.SHOW_TEXT);let node:Node|null;
 while(node=walker.nextNode()){
  const text=node as Text;const current=text.nodeValue??'';const raw=originalFor(current,englishOriginals.get(text));englishOriginals.set(text,raw);
  const value=raw.trim();if(!value)continue;const translated=toEnglish(value);
  const output=english&&translated!==value?raw.slice(0,raw.indexOf(value))+translated+raw.slice(raw.indexOf(value)+value.length):raw;
  if(current!==output)text.nodeValue=output;
 }
 root.querySelectorAll<HTMLOptionElement>('option').forEach(el=>{
  const current=el.textContent??'';const raw=originalFor(current,englishOptionOriginals.get(el));englishOptionOriginals.set(el,raw);
  const translated=english?toEnglish(raw):raw;if(current!==translated)el.textContent=translated;
 });
 root.querySelectorAll<HTMLElement>('[placeholder],[title],[aria-label]').forEach(el=>{
  let originals=englishAttributeOriginals.get(el);if(!originals){originals=new Map();englishAttributeOriginals.set(el,originals);}
  for(const attr of ['placeholder','title','aria-label']){const current=el.getAttribute(attr);if(current===null)continue;const raw=originalFor(current,originals.get(attr));originals.set(attr,raw);const translated=english?toEnglish(raw):raw;if(current!==translated)el.setAttribute(attr,translated);}
 });
}

export type LanguageContextValue = {
  language: Language;
  setLanguage: (language: Language) => void;
  t: (value: string) => string;
};

export const LanguageContext = createContext<LanguageContextValue>({
  language: 'ar',
  setLanguage: () => {},
  t: (value: string) => value,
});

export function useLanguage(): LanguageContextValue {
  return useContext(LanguageContext);
}
