"use client";

import { useEffect, useState } from "react";

const API = process.env.NEXT_PUBLIC_API_URL ?? (process.env.NODE_ENV === "development" ? "http://localhost:5080" : "");
type Notification = { id: string; orderNumber: string; notificationType: string; attempts: number; lastError?: string | null; createdAt: string; nextAttemptAt: string; sentAt?: string | null; failedAt?: string | null };
type DeliveryStatus = { providerMessageId: string; status: string; recipientLastFour?: string | null; providerTimestamp?: string | null; errorCode?: string | null; errorTitle?: string | null; receivedAt: string };
type Order = {
  id: string; orderNumber: string; customerFirstName: string; customerLastName: string;
  phone: string; address: string; postalCode: string; claimedAmountRial: number;
  status: string; createdAt: string; sellerMessage?: string | null;
};

export default function AdminPage() {
  const [key, setKey] = useState("");
  const [orders, setOrders] = useState<Order[]>([]);
  const [notifications, setNotifications] = useState<Notification[]>([]);
  const [deliveryStatuses, setDeliveryStatuses] = useState<DeliveryStatus[]>([]);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [selected, setSelected] = useState<string | null>(null);
  const [authenticated, setAuthenticated] = useState(false);

  useEffect(() => {
    fetch(`${API}/api/admin/session`, { credentials: "include", cache: "no-store" })
      .then(r => r.ok ? r.json() : { authenticated: false })
      .then(data => { if (data.authenticated) { setAuthenticated(true); void loadOrders(); } })
      .catch(() => setAuthenticated(false));
  }, []);

  async function login() {
    setBusy(true); setError("");
    try {
      const r = await fetch(`${API}/api/admin/session/login`, { method: "POST", credentials: "include", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ apiKey: key }) });
      if (!r.ok) throw new Error("کلید مدیر معتبر نیست یا ورود انجام نشد.");
      setAuthenticated(true); setKey(""); await loadOrders();
    } catch (e) { setError(e instanceof Error ? e.message : "ورود ناموفق بود."); }
    finally { setBusy(false); }
  }

  async function logout() {
    await fetch(`${API}/api/admin/session/logout`, { method: "POST", credentials: "include" });
    setAuthenticated(false); setOrders([]); setNotifications([]); setMessage("");
  }

  async function loadOrders() {
    setBusy(true); setError("");
    try {
      const [ordersResponse, notificationsResponse, deliveryResponse] = await Promise.all([
        fetch(`${API}/api/admin/orders`, { credentials: "include", cache: "no-store" }),
        fetch(`${API}/api/admin/notifications`, { credentials: "include", cache: "no-store" }),
        fetch(`${API}/api/admin/delivery-statuses`, { credentials: "include", cache: "no-store" })
      ]);
      if (!ordersResponse.ok || !notificationsResponse.ok || !deliveryResponse.ok) throw new Error("دریافت اطلاعات پنل ناموفق بود؛ ممکن است نشست مدیر منقضی شده باشد.");
      setOrders(await ordersResponse.json());
      setNotifications(await notificationsResponse.json());
      setDeliveryStatuses(await deliveryResponse.json());
    } catch (e) { setError(e instanceof Error ? e.message : "خطای نامشخص"); }
    finally { setBusy(false); }
  }

  async function decide(id: string, status: "PaymentApproved" | "PaymentRejected") {
    const order = orders.find(x => x.id === id);
    if (!order) return;
    setBusy(true); setError("");
    try {
      const r = await fetch(`${API}/api/admin/orders/${id}/decision`, {
        method: "POST",
        credentials: "include", headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ status, message })
      });
      if (!r.ok) throw new Error((await r.json()).error ?? "ثبت تصمیم ناموفق بود.");
      setMessage(""); setSelected(null); await loadOrders();
    } catch (e) { setError(e instanceof Error ? e.message : "خطای نامشخص"); }
    finally { setBusy(false); }
  }

  async function retryNotification(id: string) {
    setBusy(true); setError("");
    try {
      const r = await fetch(`${API}/api/admin/notifications/${id}/retry`, { method: "POST", credentials: "include" });
      if (!r.ok) throw new Error("ثبت درخواست ارسال مجدد ناموفق بود.");
      await loadOrders();
    } catch (e) { setError(e instanceof Error ? e.message : "خطای نامشخص"); }
    finally { setBusy(false); }
  }

  async function openImage(id: string, kind: "product" | "receipt") {
    const preview = window.open("about:blank", "_blank");
    if (!preview) { setError("مرورگر اجازه باز کردن پنجره جدید را نداد."); return; }
    try {
      const r = await fetch(`${API}/api/admin/orders/${id}/images/${kind}`, { credentials: "include" });
      if (!r.ok) { preview.close(); setError("دریافت تصویر ناموفق بود."); return; }
      const url = URL.createObjectURL(await r.blob());
      preview.location.href = url;
      window.setTimeout(() => URL.revokeObjectURL(url), 60000);
    } catch {
      preview.close();
      setError("ارتباط با سرور برای دریافت تصویر برقرار نشد.");
    }
  }

  return <main className="page"><div className="shell"><header className="brand"><h1>LinaKids</h1><p>پنل مدیریت سفارش‌ها</p></header>
    <section className="card"><h2>{authenticated ? "نشست مدیر فعال است" : "ورود مدیر"}</h2>{!authenticated ? <><div className="field"><label htmlFor="adminKey">کلید دسترسی مدیر</label><input id="adminKey" type="password" value={key} onChange={e => setKey(e.target.value)} autoComplete="current-password" /></div><button className="primary" disabled={!key || busy} onClick={login}>{busy ? "در حال ورود..." : "ورود و مشاهده سفارش‌ها"}</button></> : <button className="primary" onClick={logout}>خروج امن</button>}</section>
    {error && <p className="error">{error}</p>}
    {authenticated && <section style={{ marginTop: 22 }}><h2>سفارش‌های اخیر ({orders.length})</h2>
      {orders.map(o => <article className="card" key={o.id} style={{ marginBottom: 14 }}>
        <div style={{ display: "flex", justifyContent: "space-between", gap: 12, flexWrap: "wrap" }}><strong>{o.orderNumber}</strong><span className="note">{statusFa(o.status)}</span></div>
        <p>{o.customerFirstName} {o.customerLastName} · {o.phone}</p>
        <p className="note">{o.address} · کدپستی: {o.postalCode}</p>
        <p><strong>{o.claimedAmountRial.toLocaleString("fa-IR")} ریال</strong></p>
        <div className="grid"><button className="primary" onClick={() => openImage(o.id, "product")}>مشاهده عکس محصول</button><button className="primary" onClick={() => openImage(o.id, "receipt")}>مشاهده رسید پرداخت</button></div>
        {o.status === "PendingReview" && <><div className="field"><label htmlFor={`message-${o.id}`}>پیام برای مشتری (اختیاری)</label><textarea id={`message-${o.id}`} rows={2} value={selected === o.id ? message : ""} onFocus={() => setSelected(o.id)} onChange={e => { setSelected(o.id); setMessage(e.target.value); }} placeholder="مثلاً پرداخت شما تأیید شد؛ سفارش به‌زودی ارسال می‌شود."/></div><div className="grid"><button className="primary" disabled={busy} onClick={() => decide(o.id, "PaymentApproved")}>تأیید پرداخت</button><button className="primary" disabled={busy} style={{ background: "#9f354b" }} onClick={() => decide(o.id, "PaymentRejected")}>رد پرداخت</button></div></>}
        {o.sellerMessage && <p className="note">پیام ثبت‌شده: {o.sellerMessage}</p>}
      </article>)}
      {orders.length === 0 && <p className="note">هنوز سفارشی ثبت نشده است.</p>}
    </section>}
    {authenticated && <section className="card" style={{ marginTop: 22 }}>
      <h2>وضعیت تحویل WhatsApp ({deliveryStatuses.length})</h2>
      {deliveryStatuses.map(d => <article key={d.providerMessageId + d.status} style={{ borderTop: "1px solid #e5e5e5", padding: "12px 0" }}>
        <strong>{deliveryFa(d.status)}</strong>
        <p className="note">شناسه پیام: {d.providerMessageId}</p>
        <p className="note">شماره مقصد: {d.recipientLastFour ? "•••• " + d.recipientLastFour : "نامشخص"} · {d.providerTimestamp ? new Date(d.providerTimestamp).toLocaleString("fa-IR") : new Date(d.receivedAt).toLocaleString("fa-IR")}</p>
        {d.errorCode && <p className="error">{d.errorCode}: {d.errorTitle}</p>}
      </article>)}
      {deliveryStatuses.length === 0 && <p className="note">هنوز Callback تحویلی از Meta دریافت نشده است.</p>}
    </section>}
    {authenticated && <section className="card" style={{ marginTop: 22 }}>
      <h2>صف اعلان‌ها ({notifications.length})</h2>
      {notifications.map(n => <article key={n.id} style={{ borderTop: "1px solid #e5e5e5", padding: "12px 0" }}>
        <strong>{n.orderNumber}</strong>
        <p className="note">{n.notificationType === "SellerNewOrder" ? "اعلان سفارش جدید به فروشنده" : n.notificationType === "CustomerPush" ? "اعلان مرورگری مشتری" : "اعلان وضعیت WhatsApp به مشتری"}</p>
        <p className="note">{n.sentAt ? (n.notificationType === "CustomerPush" ? "ارسال Push پذیرفته شد" : "پذیرفته‌شده توسط WhatsApp") : n.failedAt ? "ارسال ناموفق پس از پایان تلاش‌ها" : `در صف ارسال · تلاش‌ها: ${n.attempts}`}</p>
        {n.lastError && <p className="error">{n.lastError}</p>}
        {n.failedAt && <button className="primary" disabled={busy} onClick={() => retryNotification(n.id)}>تلاش مجدد</button>}
      </article>)}
      {notifications.length === 0 && <p className="note">هنوز اعلانی ثبت نشده است.</p>}
    </section>}
  </div></main>;
}

function deliveryFa(status: string) { const map: Record<string, string> = { sent: "پذیرفته‌شده توسط Meta", delivered: "تحویل به دستگاه", read: "خوانده‌شده", failed: "ناموفق" }; return map[status] ?? status; }

function statusFa(status: string) {
  const map: Record<string, string> = { PendingReview: "در انتظار بررسی", PaymentApproved: "پرداخت تأیید شد", PaymentRejected: "پرداخت رد شد", Processing: "در حال آماده‌سازی", Shipped: "ارسال شد", Completed: "تکمیل شد" };
  return map[status] ?? status;
}
