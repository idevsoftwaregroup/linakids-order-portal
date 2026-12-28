"use client";

import { FormEvent, useState } from "react";

const API = process.env.NEXT_PUBLIC_API_URL ?? (process.env.NODE_ENV === "development" ? "http://localhost:5080" : "");

export default function Home() {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [result, setResult] = useState<{ orderNumber: string; trackingToken: string; message: string } | null>(null);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true); setError(""); setResult(null);
    const form = event.currentTarget;
    const data = new FormData(form);
    try {
      const response = await fetch(`${API}/api/orders`, { method: "POST", body: data });
      const responseText = await response.text();
      let payload: any = null;
      if (responseText.trim()) {
        try {
          payload = JSON.parse(responseText);
        } catch {
          payload = null;
        }
      }
      if (!response.ok) {
        const detail = payload?.error ?? payload?.title ?? payload?.detail;
        throw new Error(
          detail
            ? `ثبت سفارش انجام نشد (HTTP ${response.status}): ${detail}`
            : `سرور درخواست ثبت سفارش را نپذیرفت (HTTP ${response.status}). لطفاً تنظیمات اتصال پایگاه داده و گزارش خطای برنامه را بررسی کنید.`
        );
      }
      if (!payload || typeof payload.orderNumber !== "string" || typeof payload.trackingToken !== "string") {
        throw new Error("پاسخ سرور برای ثبت سفارش معتبر نیست. لطفاً وضعیت سرویس ثبت سفارش را بررسی کنید.");
      }
      setResult(payload);
      form.reset();
    } catch (e) {
      setError(e instanceof Error ? e.message : "خطای نامشخص");
    } finally { setBusy(false); }
  }

  if (result) return <main className="page"><div className="shell"><header className="brand"><h1>LinaKids</h1><p>ثبت سفارش شما دریافت شد 🌸</p></header><section className="card"><div className="success"><h2>سفارش با موفقیت ثبت شد</h2><p>کد سفارش: <strong>{result.orderNumber}</strong></p><p>پرداخت شما پس از بررسی فروشنده تأیید خواهد شد.</p></div><div className="field"><label>لینک امن پیگیری سفارش</label><input readOnly value={`${location.origin}/track/?token=${encodeURIComponent(result.trackingToken)}`} onFocus={e => e.currentTarget.select()} /></div><p className="note">این لینک را نگه دارید. هر فردی که به آن دسترسی داشته باشد می‌تواند وضعیت سفارش را ببیند؛ آن را عمومی منتشر نکنید.</p><button className="primary" onClick={() => navigator.clipboard.writeText(`${location.origin}/track/?token=${encodeURIComponent(result.trackingToken)}`)}>کپی لینک پیگیری</button></section></div></main>;

  return <main className="page"><div className="shell"><header className="brand"><h1>LinaKids</h1><p>فرم ثبت سفارش و ارسال رسید پرداخت</p></header><form className="card" onSubmit={submit}><h2>اطلاعات سفارش</h2><p className="note">لطفاً تصویر محصولی را که از اینستاگرام انتخاب کرده‌اید و تصویر رسید پرداخت را بارگذاری کنید.</p>
    <div className="field"><label htmlFor="productImage">عکس محصول *</label><input id="productImage" name="productImage" type="file" accept="image/jpeg,image/png,image/webp" required /></div>
    <div className="field"><label htmlFor="paymentReceipt">عکس رسید پرداخت *</label><input id="paymentReceipt" name="paymentReceipt" type="file" accept="image/jpeg,image/png,image/webp" required /></div>
    <div className="grid"><div className="field"><label htmlFor="firstName">نام *</label><input id="firstName" name="firstName" autoComplete="given-name" required minLength={2} maxLength={80}/></div><div className="field"><label htmlFor="lastName">نام خانوادگی *</label><input id="lastName" name="lastName" autoComplete="family-name" required minLength={2} maxLength={100}/></div></div>
    <div className="field"><label htmlFor="phone">شماره تماس *</label><input id="phone" name="phone" type="tel" autoComplete="tel" required minLength={8} maxLength={24} placeholder="09xxxxxxxxx"/></div>
    <div className="field"><label htmlFor="address">آدرس کامل *</label><textarea id="address" name="address" rows={3} autoComplete="street-address" required minLength={8} maxLength={1000}/></div>
    <div className="grid"><div className="field"><label htmlFor="postalCode">کد پستی *</label><input id="postalCode" name="postalCode" required minLength={5} maxLength={20}/></div><div className="field"><label htmlFor="claimedAmountRial">مبلغ واریزی (ریال) *</label><input id="claimedAmountRial" name="claimedAmountRial" type="number" min="1" step="1" required/></div></div>
    {error && <p className="error" role="alert">{error}</p>}
    <p className="note">ثبت فرم به معنی تأیید پرداخت نیست. فروشگاه پس از بررسی تراکنش بانکی وضعیت را اعلام می‌کند.</p>
    <button className="primary" type="submit" disabled={busy}>{busy ? "در حال ثبت سفارش..." : "ثبت نهایی سفارش"}</button>
  </form></div></main>;
}
